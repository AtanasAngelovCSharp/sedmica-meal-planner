namespace MealApp.Services;

// Drives the app's UI language. Bulgarian ("bg") is the fallback for any
// missing key, so a partially-translated future addition never shows a raw
// key instead of text. LanguageChosen gates the first-launch language
// picker — false until the user picks one (or we restore a saved choice),
// so Home.razor can show the picker before anything else, even the auth
// screen.
public class LocalizationService
{
    public event Action? OnChange;

    private readonly LocalStorageService _storage;
    private const string StorageKey = "appLanguage";

    public string CurrentLanguage { get; private set; } = "bg";
    public bool LanguageChosen { get; private set; }

    public static readonly (string Code, string NativeName)[] SupportedLanguages =
    {
        ("bg", "Български"),
        ("en", "English"),
        ("de", "Deutsch"),
        ("ru", "Русский"),
        ("fr", "Français"),
        ("es", "Español"),
        ("it", "Italiano"),
    };

    public LocalizationService(LocalStorageService storage)
    {
        _storage = storage;
    }

    public async Task InitializeAsync()
    {
        var saved = await _storage.GetAsync(StorageKey);
        if (!string.IsNullOrEmpty(saved) && Translations.Data.ContainsKey(saved))
        {
            CurrentLanguage = saved;
            LanguageChosen = true;
        }
    }

    public async Task SetLanguageAsync(string code)
    {
        if (!Translations.Data.ContainsKey(code)) code = "bg";
        CurrentLanguage = code;
        LanguageChosen = true;
        await _storage.SetAsync(StorageKey, code);
        OnChange?.Invoke();
    }

    public string T(string key)
    {
        if (Translations.Data.TryGetValue(CurrentLanguage, out var dict) && dict.TryGetValue(key, out var value))
            return value;
        // Fall back to Bulgarian (the source language) so a missing
        // translation shows real text instead of a raw "some.key" string.
        if (Translations.Data["bg"].TryGetValue(key, out var fallback))
            return fallback;
        return key;
    }

    public string T(string key, params object[] args) => string.Format(T(key), args);

    // Count-aware text: picks "key.one" / "key.few" (Russian 2–4) for the
    // current language when that variant exists there, otherwise "key"
    // (the plural form). Variants are looked up only in the current
    // language, never via the Bulgarian fallback, so a language without a
    // variant keeps its own plural text instead of showing Bulgarian.
    public string TN(string key, int count, params object[] args)
    {
        var variant = PluralCategory(CurrentLanguage, count);
        if (variant != null && Translations.Data.TryGetValue(CurrentLanguage, out var dict) &&
            dict.TryGetValue($"{key}.{variant}", out var text))
            return string.Format(text, args);
        return T(key, args);
    }

    private static string? PluralCategory(string lang, int n)
    {
        n = Math.Abs(n);
        switch (lang)
        {
            case "ru":
                if (n % 10 == 1 && n % 100 != 11) return "one";
                if (n % 10 is >= 2 and <= 4 && (n % 100 < 12 || n % 100 > 14)) return "few";
                return null;
            case "fr":
                return n < 2 ? "one" : null;
            default:
                return n == 1 ? "one" : null;
        }
    }

    // Display-only translation of built-in recipe content (see
    // RecipeContentTranslations). Unknown names/amounts come back unchanged,
    // so a household's own recipes are shown exactly as written.
    public string RecipeName(string name) => RecipeContentTranslations.RecipeName(name, CurrentLanguage);
    public string Ingredient(string name) => RecipeContentTranslations.Ingredient(name, CurrentLanguage);
    public string Amount(string amount) => RecipeContentTranslations.Amount(amount, CurrentLanguage);

    // Translates a raw error string coming straight from a Postgres RPC
    // (RAISE EXCEPTION, always English in the SQL) or Supabase Auth/GoTrue.
    // Unmapped messages pass through untranslated rather than being hidden.
    public string TranslateServerError(string raw) =>
        Translations.ServerErrorKeys.TryGetValue(raw, out var key) ? T(key) : raw;
}
