// Removes a recipe photo from the public "recipe-photos" Storage bucket once
// no recipe points at it any more. The app calls this right after it deletes
// a recipe, so the photo doesn't stay behind as an orphan.
//
// The client can't write to storage.objects itself (see upload-recipe-photo),
// so this runs with the service-role key. Safety rules:
//   - only a real logged-in user may call it (the default verify-jwt gate
//     also accepts the public anon key, so we check /auth/v1/user ourselves);
//   - only URLs inside our own recipe-photos bucket are accepted;
//   - the file is deleted only if NO recipe in any household still uses it
//     (import_recipe_by_code copies photo_url, so another household's copy
//     may share the same file). If one does, we leave it and answer ok.

const SUPABASE_URL = Deno.env.get("SUPABASE_URL")!;
const SERVICE_ROLE_KEY = Deno.env.get("SUPABASE_SERVICE_ROLE_KEY")!;
const BUCKET = "recipe-photos";
const PREFIX = `${SUPABASE_URL}/storage/v1/object/public/${BUCKET}/`;
// upload-recipe-photo names files <uuid>.<ext>; accept nothing else.
const FILE_NAME = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\.(jpg|png|webp|gif)$/;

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

Deno.serve(async (req: Request) => {
  if (req.method === "OPTIONS") return new Response("ok", { headers: CORS_HEADERS });
  if (req.method !== "POST") return json({ ok: false, error: "Method not allowed" }, 405);

  try {
    const userRes = await fetch(`${SUPABASE_URL}/auth/v1/user`, {
      headers: { apikey: req.headers.get("apikey") ?? "", Authorization: req.headers.get("Authorization") ?? "" },
    });
    if (!userRes.ok) return json({ ok: false, error: "NOT_LOGGED_IN" }, 401);

    const body = await req.json().catch(() => ({}));
    const url = typeof body?.url === "string" ? body.url : "";
    const name = url.startsWith(PREFIX) ? url.slice(PREFIX.length) : "";
    if (!FILE_NAME.test(name)) return json({ ok: false, error: "BAD_URL" }, 400);

    const usedRes = await fetch(
      `${SUPABASE_URL}/rest/v1/recipes?photo_url=eq.${encodeURIComponent(url)}&select=id&limit=1`,
      { headers: ADMIN_HEADERS },
    );
    if (!usedRes.ok) throw new Error(`recipes lookup failed: ${usedRes.status} ${await usedRes.text()}`);
    const used: unknown[] = await usedRes.json();
    if (used.length > 0) return json({ ok: true, deleted: false });

    const delRes = await fetch(`${SUPABASE_URL}/storage/v1/object/${BUCKET}`, {
      method: "DELETE",
      headers: ADMIN_HEADERS,
      body: JSON.stringify({ prefixes: [name] }),
    });
    if (!delRes.ok) throw new Error(`storage delete failed: ${delRes.status} ${await delRes.text()}`);
    return json({ ok: true, deleted: true });
  } catch (err) {
    console.error(err);
    return json({ ok: false, error: String(err) }, 500);
  }
});
