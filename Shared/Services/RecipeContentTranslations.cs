using System.Globalization;
using System.Text.RegularExpressions;

namespace MealApp.Services;

// Display-only translations of the built-in recipe library (the 21 global
// recipes in recipes-demo.json / the Supabase seed): recipe names,
// ingredient names and ingredient amounts. The Bulgarian strings stay the
// real keys everywhere (RecipesDb, meal plan, favorites, shopping-list
// categories, pantry matching) — this only changes what is shown on screen.
// Recipes a household writes itself are shown as written; an ingredient or
// amount that isn't known here is also shown unchanged.
//
// Every array is in the order of Langs below. Keep it in sync if a new
// built-in recipe is added to recipes-demo.json and the Supabase seed.
public static class RecipeContentTranslations
{
    private static readonly string[] Langs = { "en", "de", "ru", "fr", "es", "it" };

    private static int LangIndex(string lang) => Array.IndexOf(Langs, lang);

    public static string RecipeName(string name, string lang)
    {
        var i = LangIndex(lang);
        if (i < 0 || string.IsNullOrEmpty(name)) return name;
        return RecipeNames.TryGetValue(name.Trim(), out var t) ? t[i] : name;
    }

    public static string Ingredient(string name, string lang)
    {
        var i = LangIndex(lang);
        if (i < 0 || string.IsNullOrEmpty(name)) return name;
        return Ingredients.TryGetValue(name.Trim(), out var t) ? t[i] : name;
    }

    public static string Amount(string amount, string lang)
    {
        var i = LangIndex(lang);
        if (i < 0 || string.IsNullOrWhiteSpace(amount)) return amount;
        var a = amount.Trim();

        if (AmountPhrases.TryGetValue(a, out var phrase)) return phrase[i];

        var m = AmountPattern.Match(a);
        if (!m.Success) return amount;

        var number = m.Groups["num"].Value;
        var unitKey = m.Groups["unit"].Value;
        var rest = m.Groups["rest"].Value.Trim();

        var restText = "";
        if (rest.Length > 0)
        {
            if (Qualifiers.TryGetValue(rest, out var q)) restText = q[i];
            else if (rest.StartsWith('(') && rest.EndsWith(')'))
                restText = "(" + Amount(rest[1..^1], lang) + ")";
            else return amount; // unknown wording: show the original rather than half-translate
        }

        var sb = m.Groups["tilde"].Value + LocalizeNumber(number, lang);
        if (unitKey.Length > 0)
        {
            var form = PickForm(Units[unitKey][i], number, lang);
            if (form.Length > 0) sb += " " + form;
        }
        if (restText.Length > 0)
            sb += restText.StartsWith('(') ? " " + restText : ", " + restText;
        return sb;
    }

    // ~ + number (1, 1.5, 1/2, 1 1/2, 4-5) + optional unit + optional rest.
    private static readonly Regex AmountPattern = new(
        @"^(?<tilde>~)?(?<num>\d+(?:[.,]\d+)?(?:\s\d+/\d+)?(?:/\d+)?(?:-\d+(?:[.,]\d+)?)?)\s*" +
        @"(?<unit>бр\.|кг|г|мл|литра|литър|с\.л\.|ч\.л\.|ч\.ч\.|скилидки|скилидка|стръка|щипки|щипка|филийки|шепи|глави|глава|връзка|зърна|риби)?" +
        @"(?:\s+(?<rest>.+))?$",
        RegexOptions.CultureInvariant);

    private static string LocalizeNumber(string number, string lang) =>
        lang == "en" ? number : number.Replace('.', ',');

    // forms: [singular, few, many]. Only Russian distinguishes "few" (2–4,
    // and fractions) from "many" (5+); the others use few == many == plural.
    private static string PickForm(string[] forms, string number, string lang)
    {
        var last = number.Contains('-') ? number[(number.LastIndexOf('-') + 1)..] : number;
        var isFraction = last.Contains('/') || last.Contains('.') || last.Contains(',') || last.Contains(' ');
        double value = ParseValue(last);

        if (lang == "ru")
        {
            if (isFraction) return forms[1];
            var n = (long)value;
            if (n % 10 == 1 && n % 100 != 11) return forms[0];
            if (n % 10 is >= 2 and <= 4 && (n % 100 < 12 || n % 100 > 14)) return forms[1];
            return forms[2];
        }
        if (lang == "fr") return value < 2 ? forms[0] : forms[2];
        return value <= 1 ? forms[0] : forms[2];
    }

    private static double ParseValue(string s)
    {
        s = s.Trim().Replace(',', '.');
        double total = 0;
        foreach (var part in s.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (part.Contains('/'))
            {
                var ab = part.Split('/');
                if (double.TryParse(ab[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) &&
                    double.TryParse(ab[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var y) && y != 0)
                    total += x / y;
            }
            else if (double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out var v)) total += v;
        }
        return total;
    }

    private static string[] Same(string s) => new[] { s, s, s };

    // unit -> per language (en, de, ru, fr, es, it) -> [singular, few, many]
    private static readonly Dictionary<string, string[][]> Units = new()
    {
        ["бр."] = new[] { Same(""), Same("Stk."), Same("шт."), new[] { "pièce", "pièces", "pièces" }, new[] { "ud.", "uds.", "uds." }, Same("pz.") },
        ["кг"] = new[] { Same("kg"), Same("kg"), Same("кг"), Same("kg"), Same("kg"), Same("kg") },
        ["г"] = new[] { Same("g"), Same("g"), Same("г"), Same("g"), Same("g"), Same("g") },
        ["мл"] = new[] { Same("ml"), Same("ml"), Same("мл"), Same("ml"), Same("ml"), Same("ml") },
        ["литър"] = new[] { new[] { "liter", "liters", "liters" }, Same("Liter"), new[] { "литр", "литра", "литров" }, new[] { "litre", "litres", "litres" }, new[] { "litro", "litros", "litros" }, new[] { "litro", "litri", "litri" } },
        ["литра"] = new[] { new[] { "liter", "liters", "liters" }, Same("Liter"), new[] { "литр", "литра", "литров" }, new[] { "litre", "litres", "litres" }, new[] { "litro", "litros", "litros" }, new[] { "litro", "litri", "litri" } },
        ["с.л."] = new[] { Same("tbsp"), Same("EL"), Same("ст. л."), Same("c. à s."), new[] { "cda.", "cdas.", "cdas." }, new[] { "cucchiaio", "cucchiai", "cucchiai" } },
        ["ч.л."] = new[] { Same("tsp"), Same("TL"), Same("ч. л."), Same("c. à c."), new[] { "cdta.", "cdtas.", "cdtas." }, new[] { "cucchiaino", "cucchiaini", "cucchiaini" } },
        ["ч.ч."] = new[] { new[] { "cup", "cups", "cups" }, new[] { "Tasse", "Tassen", "Tassen" }, new[] { "стакан", "стакана", "стаканов" }, new[] { "tasse", "tasses", "tasses" }, new[] { "taza", "tazas", "tazas" }, new[] { "tazza", "tazze", "tazze" } },
        ["скилидки"] = new[] { new[] { "clove", "cloves", "cloves" }, new[] { "Zehe", "Zehen", "Zehen" }, new[] { "зубчик", "зубчика", "зубчиков" }, new[] { "gousse", "gousses", "gousses" }, new[] { "diente", "dientes", "dientes" }, new[] { "spicchio", "spicchi", "spicchi" } },
        ["скилидка"] = new[] { new[] { "clove", "cloves", "cloves" }, new[] { "Zehe", "Zehen", "Zehen" }, new[] { "зубчик", "зубчика", "зубчиков" }, new[] { "gousse", "gousses", "gousses" }, new[] { "diente", "dientes", "dientes" }, new[] { "spicchio", "spicchi", "spicchi" } },
        ["стръка"] = new[] { new[] { "sprig", "sprigs", "sprigs" }, Same("Stängel"), new[] { "веточка", "веточки", "веточек" }, new[] { "brin", "brins", "brins" }, new[] { "rama", "ramas", "ramas" }, new[] { "rametto", "rametti", "rametti" } },
        ["щипка"] = new[] { new[] { "pinch", "pinches", "pinches" }, new[] { "Prise", "Prisen", "Prisen" }, new[] { "щепотка", "щепотки", "щепоток" }, new[] { "pincée", "pincées", "pincées" }, new[] { "pizca", "pizcas", "pizcas" }, new[] { "pizzico", "pizzichi", "pizzichi" } },
        ["щипки"] = new[] { new[] { "pinch", "pinches", "pinches" }, new[] { "Prise", "Prisen", "Prisen" }, new[] { "щепотка", "щепотки", "щепоток" }, new[] { "pincée", "pincées", "pincées" }, new[] { "pizca", "pizcas", "pizcas" }, new[] { "pizzico", "pizzichi", "pizzichi" } },
        ["филийки"] = new[] { new[] { "slice", "slices", "slices" }, new[] { "Scheibe", "Scheiben", "Scheiben" }, new[] { "ломтик", "ломтика", "ломтиков" }, new[] { "tranche", "tranches", "tranches" }, new[] { "rebanada", "rebanadas", "rebanadas" }, new[] { "fetta", "fette", "fette" } },
        ["шепи"] = new[] { new[] { "handful", "handfuls", "handfuls" }, Same("Handvoll"), new[] { "горсть", "горсти", "горстей" }, new[] { "poignée", "poignées", "poignées" }, new[] { "puñado", "puñados", "puñados" }, new[] { "manciata", "manciate", "manciate" } },
        ["глава"] = new[] { Same(""), Same(""), new[] { "головка", "головки", "головок" }, Same(""), Same(""), Same("") }, // onions: "1 onion", not "1 head"
        ["глави"] = new[] { Same(""), Same(""), new[] { "головка", "головки", "головок" }, Same(""), Same(""), Same("") }, // onions: "1 onion", not "1 head"
        ["връзка"] = new[] { new[] { "bunch", "bunches", "bunches" }, Same("Bund"), new[] { "пучок", "пучка", "пучков" }, new[] { "botte", "bottes", "bottes" }, new[] { "manojo", "manojos", "manojos" }, new[] { "mazzetto", "mazzetti", "mazzetti" } },
        ["зърна"] = new[] { new[] { "peppercorn", "peppercorns", "peppercorns" }, Same("Körner"), new[] { "горошина", "горошины", "горошин" }, new[] { "grain", "grains", "grains" }, new[] { "grano", "granos", "granos" }, new[] { "grano", "grani", "grani" } },
        ["риби"] = new[] { new[] { "fish", "fish", "fish" }, new[] { "Fisch", "Fische", "Fische" }, new[] { "рыба", "рыбы", "рыб" }, new[] { "poisson", "poissons", "poissons" }, new[] { "pescado", "pescados", "pescados" }, new[] { "pesce", "pesci", "pesci" } },
    };

    // Words that follow the unit ("3 бр. печени", "1 бр. (застройка)").
    private static readonly Dictionary<string, string[]> Qualifiers = new()
    {
        ["(застройка)"] = new[] { "(for thickening)", "(zum Binden)", "(для заправки)", "(pour la liaison)", "(para espesar)", "(per addensare)" },
        ["(сос)"] = new[] { "(for the sauce)", "(für die Soße)", "(для соуса)", "(pour la sauce)", "(para la salsa)", "(per la salsa)" },
        ["(заливка)"] = new[] { "(for the topping)", "(für den Guss)", "(для заливки)", "(pour le nappage)", "(para la cobertura)", "(per la copertura)" },
        ["печени"] = new[] { "roasted", "geröstet", "печёные", "grillés", "asados", "arrostiti" },
        ["смес"] = new[] { "pork and beef mix", "gemischt (Schwein und Rind)", "свино-говяжий", "mélange porc-bœuf", "mezcla de cerdo y ternera", "misto maiale e manzo" },
        ["от консерва"] = new[] { "canned", "aus der Dose", "консервированные", "en conserve", "en conserva", "in scatola" },
        ["консервирани"] = new[] { "canned", "aus der Dose", "консервированные", "en conserve", "en conserva", "in scatola" },
    };

    // Whole amounts that don't follow the "number unit" shape.
    private static readonly Dictionary<string, string[]> AmountPhrases = new()
    {
        ["за овалване"] = new[] { "for coating", "zum Wälzen", "для обваливания", "pour enrober", "para rebozar", "per infarinare" },
        ["за сервиране"] = new[] { "for serving", "zum Servieren", "для подачи", "pour servir", "para servir", "per servire" },
        ["или зехтин"] = new[] { "or olive oil", "oder Olivenöl", "или оливковое масло", "ou huile d'olive", "o aceite de oliva", "o olio d'oliva" },
        ["на вкус"] = new[] { "to taste", "nach Geschmack", "по вкусу", "au goût", "al gusto", "q.b." },
        ["по желание"] = new[] { "optional", "nach Belieben", "по желанию", "facultatif", "opcional", "a piacere" },
        ["щипка"] = new[] { "a pinch", "eine Prise", "щепотка", "une pincée", "una pizca", "un pizzico" },
        ["1 кубче"] = new[] { "1 stock cube", "1 Brühwürfel", "1 кубик бульона", "1 cube de bouillon", "1 pastilla de caldo", "1 dado da brodo" },
        ["1 купичка"] = new[] { "1 small bowl", "1 Schälchen", "1 мисочка", "1 petit bol", "1 cuenco pequeño", "1 ciotolina" },
        ["1 малка кутийка"] = new[] { "1 small can", "1 kleine Dose", "1 маленькая банка", "1 petite boîte", "1 lata pequeña", "1 scatoletta" },
        ["1 червена"] = new[] { "1 red", "1 rote", "1 красный", "1 rouge", "1 rojo", "1 rosso" },
        ["2 стръка"] = new[] { "2 stalks", "2 Stangen", "2 стебля", "2 tiges", "2 tallos", "2 steli" }, // green garlic
        ["1 голям"] = new[] { "1 large", "1 große", "1 крупная", "1 grosse", "1 grande", "1 grande" },
        ["2 големи"] = new[] { "2 large", "2 große", "2 крупные", "2 grosses", "2 grandes", "2 grandi" },
        ["1 голяма глава"] = new[] { "1 large", "1 große", "1 крупная головка", "1 gros", "1 grande", "1 grande" },
        ["3 големи глави"] = new[] { "3 large", "3 große", "3 крупные головки", "3 gros", "3 grandes", "3 grandi" },
        ["4-5 големи скилидки"] = new[] { "4-5 large cloves", "4-5 große Zehen", "4-5 крупных зубчиков", "4-5 grosses gousses", "4-5 dientes grandes", "4-5 spicchi grandi" },
        ["1/2 буркан мариновани"] = new[] { "1/2 jar, pickled", "1/2 Glas, eingelegt", "1/2 банки маринованных", "1/2 bocal, marinés", "1/2 tarro, encurtidos", "1/2 barattolo, sott'aceto" },
    };

    private static readonly Dictionary<string, string[]> RecipeNames = new()
    {
        ["Шкембе чорба с прясно мляко"] = new[] { "Tripe soup with milk", "Kuttelsuppe mit Milch", "Суп из рубца с молоком (шкембе-чорба)", "Soupe de tripes au lait", "Sopa de callos con leche", "Zuppa di trippa con latte" },
        ["Шопска Салата Оригинал"] = new[] { "Original Shopska salad", "Original Schopska-Salat", "Оригинальный шопский салат", "Salade chopska originale", "Ensalada shopska original", "Insalata shopska originale" },
        ["Класически пържени кюфтета"] = new[] { "Classic fried meatballs", "Klassische gebratene Frikadellen", "Классические жареные котлетки", "Boulettes de viande frites classiques", "Albóndigas fritas clásicas", "Polpette fritte classiche" },
        ["Класическа мусака с картофи и кайма"] = new[] { "Classic moussaka with potatoes and minced meat", "Klassische Moussaka mit Kartoffeln und Hackfleisch", "Классическая мусака с картофелем и фаршем", "Moussaka classique aux pommes de terre et viande hachée", "Musaka clásica con patatas y carne picada", "Moussaka classica con patate e carne macinata" },
        ["Класическа овчарска салата"] = new[] { "Classic shepherd's salad", "Klassischer Hirtensalat", "Классический пастушеский салат", "Salade du berger classique", "Ensalada del pastor clásica", "Insalata del pastore classica" },
        ["Пилешка супа с фиде и застройка"] = new[] { "Chicken noodle soup with egg-yogurt thickening", "Hühnersuppe mit Fadennudeln und Ei-Joghurt-Bindung", "Куриный суп с вермишелью и яично-йогуртовой заправкой", "Soupe de poulet aux vermicelles, liée à l'œuf et au yaourt", "Sopa de pollo con fideos, ligada con huevo y yogur", "Zuppa di pollo con vermicelli, legata con uovo e yogurt" },
        ["Пълнени чушки с кайма, ориз и бял сос"] = new[] { "Stuffed peppers with minced meat, rice and white sauce", "Gefüllte Paprika mit Hackfleisch, Reis und weißer Soße", "Перцы, фаршированные мясом и рисом, с белым соусом", "Poivrons farcis à la viande hachée et au riz, sauce blanche", "Pimientos rellenos de carne picada y arroz con salsa blanca", "Peperoni ripieni di carne macinata e riso con salsa bianca" },
        ["Класически Български Таратор"] = new[] { "Classic Bulgarian tarator (cold cucumber soup)", "Klassischer bulgarischer Tarator (kalte Gurkensuppe)", "Классический болгарский таратор (холодный огуречный суп)", "Tarator bulgare classique (soupe froide au concombre)", "Tarator búlgaro clásico (sopa fría de pepino)", "Tarator bulgaro classico (zuppa fredda di cetrioli)" },
        ["Кебапчета"] = new[] { "Kebapcheta (grilled minced-meat rolls)", "Kebaptscheta (gegrillte Hackfleischröllchen)", "Кебапчета (колбаски из фарша на гриле)", "Kebapcheta (rouleaux de viande hachée grillés)", "Kebapcheta (rollitos de carne picada a la parrilla)", "Kebapcheta (rotolini di carne macinata alla griglia)" },
        ["Боб яхнията на баба"] = new[] { "Grandma's bean stew", "Omas Bohneneintopf", "Бабушкино рагу из фасоли", "Ragoût de haricots de grand-mère", "Guiso de alubias de la abuela", "Stufato di fagioli della nonna" },
        ["Свински пържоли на тиган"] = new[] { "Pan-fried pork chops", "Schweinekoteletts aus der Pfanne", "Свиные отбивные на сковороде", "Côtelettes de porc à la poêle", "Chuletas de cerdo a la sartén", "Braciole di maiale in padella" },
        ["Лек зеленчуков гювеч"] = new[] { "Light vegetable stew (gyuvech)", "Leichter Gemüseeintopf (Gjuwetsch)", "Лёгкий овощной гювеч", "Ragoût de légumes léger (guvetch)", "Guiso ligero de verduras (guvech)", "Stufato leggero di verdure (guvech)" },
        ["Вкусна леща яхния"] = new[] { "Tasty lentil stew", "Leckerer Linseneintopf", "Вкусное рагу из чечевицы", "Délicieux ragoût de lentilles", "Sabroso guiso de lentejas", "Gustoso stufato di lenticchie" },
        ["Пиле с картофи на фурна по селски"] = new[] { "Country-style oven-baked chicken with potatoes", "Ofenhähnchen mit Kartoffeln nach Landart", "Курица с картофелем в духовке по-деревенски", "Poulet aux pommes de terre au four à la campagnarde", "Pollo al horno con patatas a la campesina", "Pollo al forno con patate alla contadina" },
        ["Зелеви сарми с кайма и ориз"] = new[] { "Sour cabbage rolls (sarmi) with minced meat and rice", "Sauerkrautrouladen (Sarmi) mit Hackfleisch und Reis", "Голубцы из квашеной капусты с фаршем и рисом", "Feuilles de chou aigre farcies (sarmi) à la viande hachée et au riz", "Rollitos de col fermentada (sarmi) con carne picada y arroz", "Involtini di cavolo fermentato (sarmi) con carne macinata e riso" },
        ["Перфектната скумрия на скара"] = new[] { "Perfect grilled mackerel", "Perfekte gegrillte Makrele", "Идеальная скумбрия на гриле", "Maquereau grillé parfait", "Caballa a la parrilla perfecta", "Sgombro alla griglia perfetto" },
        ["Салата Снежанка"] = new[] { "Snezhanka salad (yogurt with pickles)", "Salat Sneschanka (Joghurt mit Gewürzgurken)", "Салат «Снежанка» (йогурт с огурчиками)", "Salade Snejanka (yaourt et cornichons)", "Ensalada Snezhanka (yogur con pepinillos)", "Insalata Snezhanka (yogurt e cetriolini)" },
        ["Ориз със спанак"] = new[] { "Rice with spinach", "Reis mit Spinat", "Рис со шпинатом", "Riz aux épinards", "Arroz con espinacas", "Riso con spinaci" },
        ["Класическа зеле и моркови салата"] = new[] { "Classic cabbage and carrot salad", "Klassischer Kraut-Karotten-Salat", "Классический салат из капусты и моркови", "Salade classique de chou et carottes", "Ensalada clásica de col y zanahoria", "Insalata classica di cavolo e carote" },
        ["Салата от печено цвекло"] = new[] { "Roasted beetroot salad", "Salat aus gerösteter Roter Bete", "Салат из запечённой свёклы", "Salade de betteraves rôties", "Ensalada de remolacha asada", "Insalata di barbabietole arrosto" },
        ["Пиле с ориз - класическа рецепта"] = new[] { "Chicken with rice – classic recipe", "Hähnchen mit Reis – klassisches Rezept", "Курица с рисом – классический рецепт", "Poulet au riz – recette classique", "Pollo con arroz – receta clásica", "Pollo con riso – ricetta classica" },
    };

    private static readonly Dictionary<string, string[]> Ingredients = new(StringComparer.OrdinalIgnoreCase)
    {
        ["балсамов оцет"] = new[] { "balsamic vinegar", "Balsamico-Essig", "бальзамический уксус", "vinaigre balsamique", "vinagre balsámico", "aceto balsamico" },
        ["боб"] = new[] { "dried white beans", "weiße Bohnen", "фасоль", "haricots blancs secs", "alubias", "fagioli secchi" },
        ["брашно"] = new[] { "flour", "Mehl", "мука", "farine", "harina", "farina" },
        ["бульон"] = new[] { "broth", "Brühe", "бульон", "bouillon", "caldo", "brodo" },
        ["бял пипер"] = new[] { "white pepper", "weißer Pfeffer", "белый перец", "poivre blanc", "pimienta blanca", "pepe bianco" },
        ["вода"] = new[] { "water", "Wasser", "вода", "eau", "agua", "acqua" },
        ["грах"] = new[] { "peas", "Erbsen", "зелёный горошек", "petits pois", "guisantes", "piselli" },
        ["гъби"] = new[] { "mushrooms", "Pilze", "грибы", "champignons", "champiñones", "funghi" },
        ["девесил"] = new[] { "lovage", "Liebstöckel", "любисток", "livèche", "levístico", "levistico" },
        ["джоджен"] = new[] { "spearmint", "Grüne Minze", "мята", "menthe verte", "hierbabuena", "menta" },
        ["доматена паста"] = new[] { "tomato paste", "Tomatenmark", "томатная паста", "concentré de tomate", "concentrado de tomate", "concentrato di pomodoro" },
        ["домати"] = new[] { "tomatoes", "Tomaten", "помидоры", "tomates", "tomates", "pomodori" },
        ["жълтъци"] = new[] { "egg yolks", "Eigelb", "желтки", "jaunes d'œufs", "yemas de huevo", "tuorli" },
        ["захар"] = new[] { "sugar", "Zucker", "сахар", "sucre", "azúcar", "zucchero" },
        ["зеле"] = new[] { "cabbage", "Weißkohl", "капуста", "chou", "col", "cavolo cappuccio" },
        ["зелена чушка"] = new[] { "green pepper", "grüne Paprika", "зелёный перец", "poivron vert", "pimiento verde", "peperone verde" },
        ["зехтин"] = new[] { "olive oil", "Olivenöl", "оливковое масло", "huile d'olive", "aceite de oliva", "olio d'oliva" },
        ["кайма"] = new[] { "minced meat", "Hackfleisch", "фарш", "viande hachée", "carne picada", "carne macinata" },
        ["картофи"] = new[] { "potatoes", "Kartoffeln", "картофель", "pommes de terre", "patatas", "patate" },
        ["кашкавал"] = new[] { "kashkaval (yellow cheese)", "Kaschkawal (Hartkäse)", "кашкавал (твёрдый сыр)", "kachkaval (fromage à pâte dure)", "queso kashkaval", "formaggio kashkaval" },
        ["кимион"] = new[] { "cumin", "Kreuzkümmel", "зира (кумин)", "cumin", "comino", "cumino" },
        ["кисели краставички"] = new[] { "pickled gherkins", "Gewürzgurken", "маринованные огурчики", "cornichons", "pepinillos encurtidos", "cetriolini sott'aceto" },
        ["кисело зеле"] = new[] { "pickled cabbage (whole head)", "eingelegter Weißkohl (ganzer Kopf)", "квашеная капуста (кочан)", "chou aigre (pomme entière)", "col fermentada (entera)", "cavolo fermentato (intero)" },
        ["кисело мляко"] = new[] { "yogurt", "Joghurt", "йогурт", "yaourt", "yogur", "yogurt" },
        ["копър"] = new[] { "dill", "Dill", "укроп", "aneth", "eneldo", "aneto" },
        ["краве масло"] = new[] { "butter", "Butter", "сливочное масло", "beurre", "mantequilla", "burro" },
        ["краве сирене"] = new[] { "white brined cheese (feta-style)", "Weißkäse (Feta-Art)", "брынза", "fromage blanc en saumure (type feta)", "queso blanco (tipo feta)", "formaggio bianco (tipo feta)" },
        ["краставици"] = new[] { "cucumbers", "Gurken", "огурцы", "concombres", "pepinos", "cetrioli" },
        ["кромид лук"] = new[] { "onions", "Zwiebeln", "репчатый лук", "oignons", "cebollas", "cipolle" },
        ["леща"] = new[] { "lentils", "Linsen", "чечевица", "lentilles", "lentejas", "lenticchie" },
        ["лимон"] = new[] { "lemon", "Zitrone", "лимон", "citron", "limón", "limone" },
        ["лимонов сок"] = new[] { "lemon juice", "Zitronensaft", "лимонный сок", "jus de citron", "zumo de limón", "succo di limone" },
        ["лук"] = new[] { "onions", "Zwiebeln", "лук", "oignons", "cebollas", "cipolle" },
        ["лют червен пипер"] = new[] { "hot paprika", "scharfes Paprikapulver", "острая паприка", "paprika fort", "pimentón picante", "paprika piccante" },
        ["магданоз"] = new[] { "parsley", "Petersilie", "петрушка", "persil", "perejil", "prezzemolo" },
        ["маслини"] = new[] { "olives", "Oliven", "маслины", "olives", "aceitunas", "olive" },
        ["масло"] = new[] { "butter", "Butter", "сливочное масло", "beurre", "mantequilla", "burro" },
        ["мащерка"] = new[] { "thyme", "Thymian", "тимьян", "thym", "tomillo", "timo" },
        ["моркови"] = new[] { "carrots", "Karotten", "морковь", "carottes", "zanahorias", "carote" },
        ["олио"] = new[] { "sunflower oil", "Sonnenblumenöl", "подсолнечное масло", "huile de tournesol", "aceite de girasol", "olio di semi di girasole" },
        ["орехи"] = new[] { "walnuts", "Walnüsse", "грецкие орехи", "noix", "nueces", "noci" },
        ["ориз"] = new[] { "rice", "Reis", "рис", "riz", "arroz", "riso" },
        ["оцет"] = new[] { "vinegar", "Essig", "уксус", "vinaigre", "vinagre", "aceto" },
        ["печени чушки"] = new[] { "roasted peppers", "geröstete Paprika", "печёный перец", "poivrons grillés", "pimientos asados", "peperoni arrostiti" },
        ["пиле"] = new[] { "chicken", "Hähnchen", "курица", "poulet", "pollo", "pollo" },
        ["пилешко филе"] = new[] { "chicken breast", "Hähnchenbrustfilet", "куриное филе", "filet de poulet", "pechuga de pollo", "petto di pollo" },
        ["пресен чесън"] = new[] { "fresh garlic", "frischer Knoblauch", "молодой чеснок", "ail frais", "ajo tierno", "aglio fresco" },
        ["прясно мляко"] = new[] { "milk", "Milch", "молоко", "lait", "leche", "latte" },
        ["риган"] = new[] { "oregano", "Oregano", "орегано", "origan", "orégano", "origano" },
        ["розов пипер"] = new[] { "pink peppercorns", "rosa Pfeffer", "розовый перец", "baies roses", "pimienta rosa", "pepe rosa" },
        ["свински пържоли"] = new[] { "pork chops", "Schweinekoteletts", "свиные отбивные", "côtelettes de porc", "chuletas de cerdo", "braciole di maiale" },
        ["сирене"] = new[] { "white brined cheese (feta-style)", "Weißkäse (Feta-Art)", "брынза", "fromage blanc en saumure (type feta)", "queso blanco (tipo feta)", "formaggio bianco (tipo feta)" },
        ["скумрия"] = new[] { "mackerel", "Makrele", "скумбрия", "maquereau", "caballa", "sgombro" },
        ["сол"] = new[] { "salt", "Salz", "соль", "sel", "sal", "sale" },
        ["спанак"] = new[] { "spinach", "Spinat", "шпинат", "épinards", "espinacas", "spinaci" },
        ["стар хляб"] = new[] { "stale bread", "altbackenes Brot", "чёрствый хлеб", "pain rassis", "pan duro", "pane raffermo" },
        ["телешко шкембе"] = new[] { "beef tripe", "Rinderkutteln", "говяжий рубец", "tripes de bœuf", "callos de ternera", "trippa di manzo" },
        ["универсална подправка"] = new[] { "all-purpose seasoning", "Allzweckgewürz", "универсальная приправа", "assaisonnement universel", "sazonador universal", "condimento universale" },
        ["фиде"] = new[] { "vermicelli", "Fadennudeln", "вермишель", "vermicelles", "fideos", "vermicelli" },
        ["царевица"] = new[] { "sweetcorn", "Mais", "кукуруза", "maïs", "maíz", "mais" },
        ["червен пипер"] = new[] { "sweet paprika", "edelsüßes Paprikapulver", "сладкая паприка", "paprika doux", "pimentón dulce", "paprika dolce" },
        ["червена чушка"] = new[] { "red pepper", "rote Paprika", "красный перец", "poivron rouge", "pimiento rojo", "peperone rosso" },
        ["червено цвекло"] = new[] { "beetroot", "Rote Bete", "свёкла", "betterave rouge", "remolacha", "barbabietola rossa" },
        ["черен пипер"] = new[] { "black pepper", "schwarzer Pfeffer", "чёрный перец", "poivre noir", "pimienta negra", "pepe nero" },
        ["чесън"] = new[] { "garlic", "Knoblauch", "чеснок", "ail", "ajo", "aglio" },
        ["чубрица"] = new[] { "savory", "Bohnenkraut", "чабер", "sarriette", "ajedrea", "santoreggia" },
        ["чушки"] = new[] { "peppers", "Paprika", "перцы", "poivrons", "pimientos", "peperoni" },
        ["шунка"] = new[] { "ham", "Schinken", "ветчина", "jambon", "jamón", "prosciutto cotto" },
        ["яйца"] = new[] { "eggs", "Eier", "яйца", "œufs", "huevos", "uova" },
    };
}
