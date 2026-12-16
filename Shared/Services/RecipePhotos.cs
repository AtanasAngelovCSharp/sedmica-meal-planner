using System.Text.Json;
using System.Text.RegularExpressions;
using MealApp.Models;

namespace MealApp.Services;

// Who took a photo and under which licence, shown next to the photo and in
// Profile → "Photos: authors and licences". CC BY / CC BY-SA require naming
// the author, the licence and linking the source; CC0 / public domain don't,
// but we credit them anyway.
public record PhotoCredit(string Author, string License, string LicenseUrl, string SourceUrl);

// Photos for the 21 built-in library recipes (household_id null). They ship
// inside the app (Shared/wwwroot/img/recipes, resized to max 640px) so they
// work offline and no request goes to a third party. The database is not
// touched: a built-in recipe without its own photo_url gets its photo here,
// keyed by the Bulgarian name, the same key RecipeContentTranslations uses.
public static class RecipePhotos
{
    private const string BasePath = "_content/MealApp.Shared/img/recipes/";
    private const string Commons = "https://commons.wikimedia.org/wiki/File:";
    private const string CcBy25 = "https://creativecommons.org/licenses/by/2.5/";
    private const string CcBy30 = "https://creativecommons.org/licenses/by/3.0/";
    private const string CcBy40 = "https://creativecommons.org/licenses/by/4.0/";
    private const string CcBySa20 = "https://creativecommons.org/licenses/by-sa/2.0/";
    private const string CcBySa30 = "https://creativecommons.org/licenses/by-sa/3.0/";
    private const string CcBySa40 = "https://creativecommons.org/licenses/by-sa/4.0/";
    private const string Cc0 = "https://creativecommons.org/publicdomain/zero/1.0/";

    public static readonly IReadOnlyList<(string Recipe, string File, PhotoCredit Credit)> BuiltIn = new List<(string, string, PhotoCredit)>
    {
        ("Шкембе чорба с прясно мляко", "shkembe-chorba.jpg", new("Kiril Kapustin", "CC BY 2.5", CcBy25, Commons + "Shkembe-chorba.jpg")),
        ("Шопска Салата Оригинал", "shopska-salata.jpg", new("Biser Todorov", "CC BY-SA 2.0", CcBySa20, Commons + "Sopska_salata_(1).jpg")),
        ("Класически пържени кюфтета", "kyufteta.jpg", new("Kiril Kapustin", "CC BY 2.5", CcBy25, Commons + "Kyufte.jpg")),
        ("Класическа мусака с картофи и кайма", "musaka.jpg", new("EvelinaRibarova", "CC BY-SA 4.0", CcBySa40, Commons + "Bulgarian_cuisine_Moussaka.jpg")),
        ("Класическа овчарска салата", "ovcharska-salata.jpg", new("Biso", "CC BY-SA 4.0", CcBySa40, Commons + "Meshana_salata.jpg")),
        ("Пилешка супа с фиде и застройка", "pileshka-supa.jpg", new("Mariuszjbie", "CC BY-SA 3.0", CcBySa30, Commons + "Broth.jpg")),
        ("Пълнени чушки с кайма, ориз и бял сос", "palneni-chushki.jpg", new("Zserghei", "Public domain", "", Commons + "Farshirovannyi_peretz.jpg")),
        ("Класически Български Таратор", "tarator.jpg", new("Ikonact", "CC BY-SA 3.0", CcBySa30, Commons + "TaratorBg.jpg")),
        ("Кебапчета", "kebapcheta.jpg", new("Ikonact", "CC BY-SA 3.0", CcBySa30, Commons + "Kebapche_bg.jpg")),
        ("Боб яхнията на баба", "bob-yahnia.jpg", new("Gillgaramond", "CC BY-SA 4.0", CcBySa40, Commons + "Bean_soup_with_tomatoes_and_red_peppers.jpeg")),
        ("Свински пържоли на тиган", "svinski-parzholi.jpg", new("Alex Munsell", "CC0", Cc0, Commons + "Alex_Munsell_2015-05-20_(Unsplash_Yr4n8O_3UPc).jpg")),
        ("Лек зеленчуков гювеч", "zelenchukov-gyuvech.jpg", new("Rainer Zenz", "CC BY-SA 3.0", CcBySa30, Commons + "Djuvec.jpg")),
        ("Вкусна леща яхния", "leshta-yahnia.jpg", new("Mx. Granger", "CC0", Cc0, Commons + "Amy%27s_lentil_vegetable_soup.jpg")),
        ("Пиле с картофи на фурна по селски", "pile-s-kartofi.jpg", new("Biser Todorov", "CC BY 4.0", CcBy40, Commons + "Chicken_and_potatoes.jpg")),
        ("Зелеви сарми с кайма и ориз", "zelevi-sarmi.jpg", new("Biso", "CC BY 3.0", CcBy30, Commons + "Sarma_and_yugourt.JPG")),
        ("Перфектната скумрия на скара", "skumria.jpg", new("E4024", "CC BY-SA 4.0", CcBySa40, Commons + "Uskumru_(grilled).jpg")),
        ("Салата Снежанка", "snezhanka.jpg", new("ShockD", "CC BY-SA 4.0", CcBySa40, Commons + "Snezhanka.jpg")),
        ("Ориз със спанак", "oriz-sas-spanak.jpg", new("El Mono Español", "CC BY-SA 4.0", CcBySa40, Commons + "%CE%A3%CF%80%CE%B1%CE%BD%CE%B1%CE%BA%CF%8C%CF%81%CF%85%CE%B6%CE%BF_Spanakorizo_(Las_Siete_Orillas_project)_(2).jpg")),
        ("Класическа зеле и моркови салата", "zele-s-morkovi.jpg", new("Anagoria", "CC BY 3.0", CcBy30, Commons + "2015-12-20_Spitzkohlsalat_mit_M%C3%B6hren_anagoria.JPG")),
        ("Салата от печено цвекло", "salata-tsveklo.jpg", new("MOs810", "CC BY-SA 3.0", CcBySa30, Commons + "Bar_Mleczny_Santos_in_Poznan._Salad_with_beets..jpg")),
        ("Пиле с ориз - класическа рецепта", "pile-s-oriz.jpg", new("Biso", "CC BY 3.0", CcBy30, Commons + "Rice_and_chicken.JPG")),
    };

    private static readonly Dictionary<string, (string File, PhotoCredit Credit)> ByName =
        BuiltIn.ToDictionary(x => x.Recipe, x => (x.File, x.Credit));

    // The recipe's own photo if it has one; otherwise, for a built-in recipe,
    // the photo shipped with the app; otherwise null (the 🍽 placeholder).
    public static string? Url(string recipeName, RecipeData? data)
    {
        if (!string.IsNullOrEmpty(data?.PhotoUrl)) return data!.PhotoUrl;
        return IsBuiltIn(data) && ByName.TryGetValue(recipeName, out var b) ? BasePath + b.File : null;
    }

    // Credit for the built-in photo Url() picked, if it picked one.
    public static PhotoCredit? BuiltInCredit(string recipeName, RecipeData? data) =>
        string.IsNullOrEmpty(data?.PhotoUrl) && IsBuiltIn(data) && ByName.TryGetValue(recipeName, out var b) ? b.Credit : null;

    public static string PathFor(string file) => BasePath + file;

    // A meal-plan entry whose recipe isn't loaded yet comes in as null; it can
    // only match a built-in by name, so treat it like one.
    private static bool IsBuiltIn(RecipeData? data) => data == null || data.HouseholdId == null;
}

// Household recipes can point photo_url straight at a Wikimedia file (some do
// already). Those photos still need their author and licence shown, so we ask
// the Wikimedia API once per file and cache the answer for the session.
public static class WikimediaCredits
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };
    private static readonly Dictionary<string, Task<PhotoCredit?>> Cache = new();
    private static readonly object Gate = new();

    public static bool IsWikimedia(string? url) =>
        url != null && (url.Contains("upload.wikimedia.org/", StringComparison.OrdinalIgnoreCase)
                        || url.Contains("thumb.wikimedia.org/", StringComparison.OrdinalIgnoreCase));

    public static Task<PhotoCredit?> GetAsync(string url)
    {
        lock (Gate)
        {
            if (!Cache.TryGetValue(url, out var task))
            {
                task = FetchAsync(url);
                Cache[url] = task;
            }
            return task;
        }
    }

    // {upload,thumb}.wikimedia.org/wikipedia/<project>/[thumb/]a/ab/<File>[/<width>px-<File>]
    private static (string Host, string File)? Parse(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return null;
        var segs = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segs.Length < 5 || segs[0] != "wikipedia") return null;
        var project = segs[1];
        var thumb = segs[2] == "thumb";
        var fileIndex = thumb ? 5 : 4;
        if (segs.Length <= fileIndex) return null;
        var host = project == "commons" ? "commons.wikimedia.org" : $"{project}.wikipedia.org";
        return (host, Uri.UnescapeDataString(segs[fileIndex]));
    }

    private static async Task<PhotoCredit?> FetchAsync(string url)
    {
        var parsed = Parse(url);
        if (parsed == null) return null;
        var (host, file) = parsed.Value;
        var page = $"https://{host}/wiki/File:{Uri.EscapeDataString(file.Replace(' ', '_'))}";
        var fallback = new PhotoCredit("Wikimedia", "", "", page);
        try
        {
            var api = $"https://{host}/w/api.php?action=query&format=json&formatversion=2&origin=*" +
                      $"&prop=imageinfo&iiprop=extmetadata&titles={Uri.EscapeDataString("File:" + file)}";
            using var doc = JsonDocument.Parse(await Http.GetStringAsync(api));
            var md = doc.RootElement.GetProperty("query").GetProperty("pages")[0]
                .GetProperty("imageinfo")[0].GetProperty("extmetadata");
            string Meta(string key) =>
                md.TryGetProperty(key, out var v) && v.TryGetProperty("value", out var s) && s.ValueKind == JsonValueKind.String
                    ? StripHtml(s.GetString()!) : "";
            var author = Meta("Artist");
            if (author.StartsWith("No machine-readable author", StringComparison.OrdinalIgnoreCase)) author = "";
            return new PhotoCredit(author.Length > 0 ? author : "Wikimedia", Meta("LicenseShortName"), Meta("LicenseUrl"), page);
        }
        catch
        {
            return fallback;
        }
    }

    private static string StripHtml(string html) =>
        Regex.Replace(Regex.Replace(html, "<[^>]+>", ""), @"\s+", " ").Trim();
}
