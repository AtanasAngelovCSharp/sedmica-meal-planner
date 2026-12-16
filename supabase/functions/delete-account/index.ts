// Deletes the calling user's account, from inside the app (App Store
// guideline 5.1.1(v): an app that lets people create an account must let
// them delete it in the app too, not only by e-mail).
//
// What happens:
//   1. Resolve the caller via /auth/v1/user (the default verify-jwt gate also
//      accepts the public anon key, so we check for a real session ourselves,
//      same as upload-recipe-photo and create-checkout-session).
//   2. If the caller is the ONLY member of their household, the household and
//      all its data go too: a running Stripe subscription is cancelled first
//      (so nobody keeps being charged for a deleted account), then the
//      household's recipe photos are removed from Storage (unless another
//      household still uses the same photo via import_recipe_by_code), then
//      the households row (everything else cascades from it).
//   3. If other members remain, the household and its shared data stay with
//      them; if the caller was the owner, ownership passes to the longest
//      member (same rule as leave_household()).
//   4. Finally the auth user is deleted via the Admin API; household_members
//      cascades from auth.users.
//
// Needs SUPABASE_SERVICE_ROLE_KEY (always present in Edge Functions) and
// STRIPE_SECRET_KEY (already set for create-checkout-session).

const SUPABASE_URL = Deno.env.get("SUPABASE_URL")!;
const SERVICE_ROLE_KEY = Deno.env.get("SUPABASE_SERVICE_ROLE_KEY")!;
const STRIPE_SECRET_KEY = Deno.env.get("STRIPE_SECRET_KEY") ?? "";
const BUCKET = "recipe-photos";
const PHOTO_PREFIX = `${SUPABASE_URL}/storage/v1/object/public/${BUCKET}/`;

const CORS_HEADERS = {
  "Access-Control-Allow-Origin": "*",
  "Access-Control-Allow-Headers": "authorization, apikey, content-type",
  "Access-Control-Allow-Methods": "POST, OPTIONS",
};

const ADMIN_HEADERS = {
  apikey: SERVICE_ROLE_KEY,
  Authorization: `Bearer ${SERVICE_ROLE_KEY}`,
  "Content-Type": "application/json",
};

function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json", ...CORS_HEADERS },
  });
}

async function rest(method: string, path: string, body?: unknown): Promise<any> {
  const res = await fetch(`${SUPABASE_URL}/rest/v1/${path}`, {
    method,
    headers: { ...ADMIN_HEADERS, Prefer: "return=representation" },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const text = await res.text();
  if (!res.ok) throw new Error(`${method} ${path.split("?")[0]} failed: ${res.status} ${text}`);
  return text ? JSON.parse(text) : null;
}

Deno.serve(async (req: Request) => {
  if (req.method === "OPTIONS") return new Response("ok", { headers: CORS_HEADERS });
  if (req.method !== "POST") return json({ ok: false, error: "Method not allowed" }, 405);

  try {
    // 1. Who is calling?
    const userRes = await fetch(`${SUPABASE_URL}/auth/v1/user`, {
      headers: { apikey: req.headers.get("apikey") ?? "", Authorization: req.headers.get("Authorization") ?? "" },
    });
    if (!userRes.ok) return json({ ok: false, error: "NOT_LOGGED_IN" }, 401);
    const user = await userRes.json();
    const userId: string = user.id;
    if (!userId) return json({ ok: false, error: "NOT_LOGGED_IN" }, 401);

    const memberships: { household_id: number; role: string }[] =
      await rest("GET", `household_members?user_id=eq.${userId}&select=household_id,role`);

    for (const m of memberships) {
      const hid = m.household_id;
      const members: { user_id: string; role: string }[] =
        await rest("GET", `household_members?household_id=eq.${hid}&select=user_id,role&order=joined_at.asc`);
      const others = members.filter((x) => x.user_id !== userId);

      if (others.length > 0) {
        // 3. Household stays with the remaining members.
        await rest("DELETE", `household_members?household_id=eq.${hid}&user_id=eq.${userId}`);
        if (m.role === "owner" && !others.some((x) => x.role === "owner")) {
          await rest("PATCH", `household_members?household_id=eq.${hid}&user_id=eq.${others[0].user_id}`, { role: "owner" });
        }
        continue;
      }

      // 2a. Last member: cancel a live Stripe subscription first.
      const subs: { stripe_subscription_id: string | null; status: string }[] =
        await rest("GET", `subscriptions?household_id=eq.${hid}&select=stripe_subscription_id,status`);
      for (const s of subs) {
        if (s.stripe_subscription_id && (s.status === "active" || s.status === "past_due")) {
          if (!STRIPE_SECRET_KEY) throw new Error("STRIPE_SECRET_KEY missing, cannot cancel subscription");
          const stripeRes = await fetch(`https://api.stripe.com/v1/subscriptions/${s.stripe_subscription_id}`, {
            method: "DELETE",
            headers: { Authorization: `Bearer ${STRIPE_SECRET_KEY}` },
          });
          // 404 = already gone at Stripe, fine.
          if (!stripeRes.ok && stripeRes.status !== 404) {
            throw new Error(`Stripe cancel failed: ${stripeRes.status} ${await stripeRes.text()}`);
          }
        }
      }

      // 2b. Recipe photos no other household still points at.
      const recipes: { photo_url: string | null }[] =
        await rest("GET", `recipes?household_id=eq.${hid}&photo_url=not.is.null&select=photo_url`);
      const paths: string[] = [];
      for (const url of new Set(recipes.map((r) => r.photo_url!))) {
        if (!url.startsWith(PHOTO_PREFIX)) continue;
        const usedElsewhere: unknown[] = await rest(
          "GET",
          `recipes?photo_url=eq.${encodeURIComponent(url)}&household_id=neq.${hid}&select=id&limit=1`,
        );
        if (usedElsewhere.length === 0) paths.push(url.slice(PHOTO_PREFIX.length));
      }
      if (paths.length > 0) {
        const delRes = await fetch(`${SUPABASE_URL}/storage/v1/object/${BUCKET}`, {
          method: "DELETE",
          headers: ADMIN_HEADERS,
          body: JSON.stringify({ prefixes: paths }),
        });
        // A leftover photo is not worth blocking the account deletion on.
        if (!delRes.ok) console.error("photo cleanup failed", delRes.status, await delRes.text());
      }

      // 2c. The household itself; recipes, pantry, menu, subscriptions... cascade.
      await rest("DELETE", `households?id=eq.${hid}`);
    }

    // 4. The login itself.
    const delUser = await fetch(`${SUPABASE_URL}/auth/v1/admin/users/${userId}`, {
      method: "DELETE",
      headers: ADMIN_HEADERS,
    });
    if (!delUser.ok) throw new Error(`Auth user delete failed: ${delUser.status} ${await delUser.text()}`);

    return json({ ok: true });
  } catch (err) {
    console.error(err);
    return json({ ok: false, error: String(err) }, 500);
  }
});
