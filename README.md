# Седмица (MealApp)

Приложение за домакинства, което планира седмичното меню, събира автоматично пазарския списък, следи какво има в килера и смята хранителните стойности. Рецептите, менюто и килерът се споделят между всички членове на едно домакинство и работят и без интернет.

- Android пакет: `com.sedmica.mealapp` (Google Play, в момента затворено тестване)
- Технологии: C# / .NET 9, Blazor (в .NET MAUI Hybrid за Android и в WebAssembly за уеб), Supabase (Postgres, Auth, Edge функции), Stripe (само за уеб плащане)
- Езици в приложението: български (основен), английски, немски, руски, френски, испански, италиански

Подробно какво е правено, защо и какво предстои: [NOTES.md](NOTES.md). Правила за работа с Claude Code в това репо: [CLAUDE.md](CLAUDE.md). План за iOS версията: [IOS_PLAN.md](IOS_PLAN.md).

---

## 1. Бърз старт на Mac (клониране и пускане)

Репото съдържа всичко нужно за билд. Не са нужни ключове или `.env` файлове, защото публичният ключ на Supabase е вграден в кода по замисъл (виж раздел 7). Не са в репото само ключът за подписване на Play версии и паролите му (раздел 6).

```bash
# 1. Инструменти (еднократно)
# .NET 9 SDK (НЕ най-новия, проектът е за 9). Свали го от https://dotnet.microsoft.com/download/dotnet/9.0
# или с официалния скрипт (слага го в ~/.dotnet, без да пипа други версии):
#   curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 9.0
# После добави ~/.dotnet в PATH (виж "Постоянни променливи" по-долу). Проверка: dotnet --version (трябва 9.x)
brew install --cask temurin@17          # JDK 17
brew install --cask android-commandlinetools   # или инсталирай Android Studio
dotnet workload install maui-android

# 2. Клониране
git clone https://github.com/AtanasAngelovCSharp/sedmica-meal-planner.git
cd sedmica-meal-planner

# 3. Android SDK (ако нямаш; инсталира платформа 36 и build-tools)
export JAVA_HOME=$(/usr/libexec/java_home -v 17)
dotnet build Maui/MealApp.Maui.csproj -f net9.0-android36.0 \
  -t:InstallAndroidDependencies \
  -p:AndroidSdkDirectory="$HOME/Library/Android/sdk" \
  -p:AcceptAndroidSDKLicenses=True

# 4. Проверка, че се компилира
dotnet build Maui/MealApp.Maui.csproj -f net9.0-android36.0
```

Ако предпочиташ Android Studio: инсталирай я, от SDK Manager добави **Android 16 (API 36)** и Build-Tools, и задай `ANDROID_HOME=$HOME/Library/Android/sdk`.

Забележки:
- Не е нужен Xcode. Проектът се билдва само за Android (`net9.0-android36.0`).
- На Apple Silicon Mac Android емулаторът върви с arm64 образ. Реален телефон по USB е по-лесен (виж 3.2).
- Debug билдът не изисква ключ за подписване.
- Файлът `global.json` в корена на репото фиксира .NET 9. Ако на машината има и по-нов SDK (например 11), в папката на репото `dotnet` пак ще ползва 9, стига 9 да е инсталиран.

### Постоянни променливи (еднократно)
За да не се задават наново във всеки прозорец, добави ги в `~/.zshrc` (при ръчно писане внимавай да не изпуснеш знака `$`):

```bash
echo 'export DOTNET_ROOT="$HOME/.dotnet"' >> ~/.zshrc
echo 'export PATH=~/.dotnet:$PATH' >> ~/.zshrc
echo 'export ANDROID_HOME=~/Library/Android/sdk' >> ~/.zshrc
echo 'export JAVA_HOME=$(/usr/libexec/java_home -v 17)' >> ~/.zshrc
```
Първите два реда са нужни само ако си инсталирал .NET 9 със скрипта (в `~/.dotnet`). После отвори нов прозорец на Terminal.

### Проверка, че всичко е готово
```bash
bash scripts/check-mac.sh
```
Скриптът само чете и показва какво липсва: .NET 9, MAUI workload, Java 17, Android SDK платформа 36, ключа за подписване и състоянието на git.

---

## 2. Структура на репото

```
MealApp/                          (корен на репото)
├── Shared/                       Общият код, ползван от уеб и Android (Razor Class Library, net8.0)
│   ├── Pages/Home.razor          Главният екран: избор на език → вход → домакинство → табове
│   ├── Components/               Табовете и диалозите (меню, пазарски списък, килер, рецепти, профил...)
│   ├── Services/
│   │   ├── AppState.cs           Цялата логика и състояние на приложението (меню, рецепти, килер, списък)
│   │   ├── AuthService.cs        Вход/регистрация/възстановяване на парола през Supabase Auth (GoTrue)
│   │   ├── SupabaseRestClient.cs REST клиент към Supabase + класът SupabaseConfig (URL и публичен ключ)
│   │   ├── LocalStorageService.cs  Локален кеш (localStorage в браузъра и в MAUI WebView)
│   │   ├── LocalizationService.cs  Избор на език; резервен език е българският
│   │   ├── Translations.cs       Всички текстове на 7 езика
│   │   └── NutritionEstimator.cs Оценка на калории/белтък/въглехидрати/мазнини от съставките
│   ├── Models/                   AppModels.cs (UI модели) и SupabaseDtos.cs (редове от базата)
│   └── wwwroot/                  style.css, interop.js, data/recipes-demo.json (вградени рецепти), privacy.html
├── Maui/                         Android приложението (.NET MAUI Blazor Hybrid, net9.0-android36.0)
│   ├── MealApp.Maui.csproj       Версия, пакет, подписване, AAB формат
│   ├── MauiProgram.cs            Регистрация на услугите
│   └── Platforms/Android/        Манифест (само INTERNET и ACCESS_NETWORK_STATE) и MainActivity
├── Blazor/                       Уеб версията (Blazor WebAssembly, net8.0); хоства се в Netlify
├── supabase/functions/           Edge функции (Deno/TypeScript)
│   ├── create-checkout-session/  Създава Stripe Checkout сесия за домакинството
│   ├── stripe-webhook/           Приема събития от Stripe и обновява таблицата subscriptions
│   ├── sync-prices/              Дърпа промоции от магазините и пълни price_data (всеки ден)
│   └── upload-recipe-photo/      Качва снимка на рецепта в Storage
├── schema_and_seed.sql           Цялата база: таблици, права (RLS), функции, график и 21 вградени рецепти
├── docs/                         Публични страници за Google Play (политика за поверителност, изтриване на акаунт)
├── index.html, css/, js/app.js   СТАР прототип на чист JavaScript. Запазен само за справка, не се ползва
└── NOTES.md                      Подробни бележки за проекта
```

Трите проекта: `Shared` не е самостоятелно приложение. И `Maui`, и `Blazor` го реферират, така че **почти всяка промяна се прави в `Shared/`** и важи за Android и за уеб.

---

## 3. Пускане и тестване

### 3.1 Уеб версия (най-бързо за разработка)
```bash
dotnet run --project Blazor
```
Отваряш адреса, който се изписва. Промените в `Shared/` се виждат след презареждане.

### 3.2 Android на телефон или емулатор
1. Включи на телефона Developer options и USB debugging, свържи го. Провери с `adb devices` (adb е в `$ANDROID_HOME/platform-tools`).
2. Билд и стартиране:
```bash
dotnet build Maui/MealApp.Maui.csproj -f net9.0-android36.0 -t:Run
```
В Debug се получава директно инсталируем `.apk`.

### 3.3 Подписан пакет за Google Play (AAB)
Нужни са ключът за качване и файлът с паролите (раздел 6).
```bash
dotnet publish Maui/MealApp.Maui.csproj -f net9.0-android36.0 -c Release
```
Резултат: `Maui/bin/Release/net9.0-android36.0/publish/com.sedmica.mealapp-Signed.aab`. Release билдът прави `.aab`, а Debug прави `.apk`.

**Преди всяко качване в Play увеличи `ApplicationVersion`** в [Maui/MealApp.Maui.csproj](Maui/MealApp.Maui.csproj). Google не приема един и същ номер два пъти. Последно качената версия е 4.

### 3.4 Публикуване на уеб версията
```bash
dotnet publish Blazor/MealApp.csproj -c Release -o publish_out
```
Съдържанието на `publish_out/wwwroot` се качва в Netlify. Файлът `_redirects` пренасочва всички пътища към `index.html`, както изисква едностраничното приложение.

**Внимание за Mac:** след публикуване `Blazor/MealApp.csproj` изпълнява команда `powershell`, която слага времеви печат в `index.html` (против стар кеш). На Mac тази стъпка се проваля, ако няма PowerShell. Решение: `brew install --cask powershell` и `sudo ln -s "$(which pwsh)" /usr/local/bin/powershell`. Файловете се създават и преди тази стъпка, но без печата браузърите може да държат стар кеш.

---

## 4. Как работи приложението

### 4.1 Потребителски път
1. **Избор на език** при първо отваряне (запомня се локално).
2. **Вход или регистрация** (имейл и парола през Supabase Auth). Възстановяването на парола винаги води към уеб версията.
3. **Домакинство:** потребителят или създава ново, или се присъединява с **код за покана**. Всичко останало е споделено между членовете.
4. **Табове:** Меню, Пазарски списък, Килер, Рецепти, Профил. Табът „Промоции“ е изключен (виж 4.4).

### 4.2 Основни функции
- **Седмично меню:** по ден, без фиксирани закуска/обяд/вечеря, добавяш колкото ястия искаш. Седмиците се сменят със стрелки.
- **Рецепти:** вградена библиотека (21 рецепти) плюс собствени рецепти на домакинството със снимка и инструкции. Рецепта се споделя с **код** и се внася от друго домакинство. Любими рецепти за бързо добавяне.
- **Пазарски списък:** генерира се автоматично от менюто, групиран по категории, като отчита какво вече има в килера.
- **Килер:** какво има у дома; приложението предлага рецепти, за които най-много съставки вече имаш.
- **Хранителни стойности:** вградените рецепти носят ръчно въведени данни, а за собствените [NutritionEstimator.cs](Shared/Services/NutritionEstimator.cs) смята оценка от таблица на съставките и български мерки (чаена чаша, супена лъжица и т.н.). Това е оценка, не лабораторно измерване.
- **Роли в домакинството:** собственик и член. Само собственикът може да премахва членове.

### 4.3 Логика „първо локално“ (local-first)
Всичко се показва веднага от вграденото или кешираното, а после се подновява от Supabase във фонов режим. Така интерфейсът никога не чака мрежата и работи без интернет. Виж `InitializeAsync()` в [AppState.cs](Shared/Services/AppState.cs). Ако статусът на абонамента не може да се прочете (няма мрежа), домакинството **не** се заключва.

### 4.4 Флагове за функции (в кода)
| Флаг | Къде | Сега | Ефект |
|---|---|---|---|
| `AppState.PaywallEnabled` | `Shared/Services/AppState.cs` | `false` | При `false` всички домакинства имат пълен достъп и екранът за абонамент не се показва. При `true` важат 30 дни безплатно, после платен абонамент |
| `PromotionsEnabled` | `Shared/Pages/Home.razor` | `false` | Показва таба „Промоции“. Скрит, докато поне 3-4 вериги нямат реални цени в източника |

---

## 5. Бекенд (Supabase)

Проектът в Supabase е един и същ за уеб и Android. Адресът и публичният ключ са в `SupabaseConfig` в [SupabaseRestClient.cs](Shared/Services/SupabaseRestClient.cs).

### 5.1 База данни
[schema_and_seed.sql](schema_and_seed.sql) пресъздава цялата база. Пуска се веднъж в Supabase → SQL Editor. Съдържа:
- Таблици: `households`, `household_members`, `recipes`, `recipe_ingredients`, `pantry_items`, `meal_plan_entries`, `favorite_recipes`, `subscriptions`, `price_data`, `rpc_rate_limits`.
- **Row Level Security** върху всяка таблица със `is_household_member()` като единствен източник на истина: потребителят вижда само данните на своето домакинство.
- Функции (RPC): `create_household_for_user`, `join_household_by_code`, `share_recipe`, `import_recipe_by_code`, `leave_household`, `remove_household_member`.
- Ограничаване на опитите (15 минути) за двете функции с код, които иначе могат да се налучкват, със защита от едновременни заявки.
- Публичен Storage контейнер за снимки на рецепти.
- Дневен график (pg_cron, 06:15) за `sync-prices`.
- 21 вградени рецепти (`household_id` е `null`, видими за всички).

> **Преди да пуснеш скрипта в нов проект:** секция 9 (графикът) съдържа твърдо вписани адрес и таен ключ. Замени ги със стойностите на новия проект и **не комитвай реална тайна**. Виж „Сигурност“ в [NOTES.md](NOTES.md).

### 5.2 Edge функции
Инсталирай [Supabase CLI](https://supabase.com/docs/guides/cli) (`brew install supabase/tap/supabase`), после `supabase login` и `supabase link --project-ref <ref>`.

```bash
supabase functions deploy create-checkout-session
supabase functions deploy upload-recipe-photo
supabase functions deploy sync-prices
supabase functions deploy stripe-webhook --no-verify-jwt   # Stripe не праща Supabase токен
```

Тайни на функциите (`supabase secrets set ИМЕ=стойност`). Те живеят само в Supabase и не се пазят в репото:

| Тайна | За коя функция |
|---|---|
| `STRIPE_SECRET_KEY`, `STRIPE_PRICE_ID` | `create-checkout-session` |
| `STRIPE_WEBHOOK_SIGNING_SECRET` | `stripe-webhook` |
| `SYNC_PRICES_SECRET` | `sync-prices` (трябва да съвпада със секретa в графика) |
| `SUPABASE_URL`, `SUPABASE_SERVICE_ROLE_KEY` | всички; Supabase ги задава автоматично |

Защита: платформената проверка на JWT приема и публичния ключ, затова `upload-recipe-photo` и `create-checkout-session` сами проверяват кой е потребителят, а `sync-prices` изисква отделен таен хедър.

### 5.3 Плащане (Stripe)
Домакинството плаща 4,99 € на месец през Stripe Checkout. `stripe-webhook` е единственият, който пише в `subscriptions`; клиентът няма право да променя статуса си. Статуси: `trial`, `active`, `past_due`, `canceled`. **Важно:** Google Play изисква Google Play Billing за дигитални абонаменти в приложения. Затова платеният модел не е включен (виж NOTES.md).

---

## 6. Ключ за подписване на Android (НЕ е в репото)

Файловете `Maui/sedmica-upload.keystore` и `Maui/keystore.local.props` са в `.gitignore`. Занеси ги ръчно (флашка или криптиран облак), никога през GitHub. **Ако загубиш ключа, не можеш да публикуваш обновления** без процедура за подмяна през Google.

`Maui/keystore.local.props` е MSBuild файл със свойства (стойностите са твои):

```xml
<Project>
  <PropertyGroup>
    <AndroidKeyStore>true</AndroidKeyStore>
    <AndroidSigningKeyStore>$(MSBuildThisFileDirectory)sedmica-upload.keystore</AndroidSigningKeyStore>
    <AndroidSigningKeyAlias>...</AndroidSigningKeyAlias>
    <AndroidSigningStorePass>...</AndroidSigningStorePass>
    <AndroidSigningKeyPass>...</AndroidSigningKeyPass>
  </PropertyGroup>
</Project>
```

Пътят е относителен, така че работи на всеки компютър, ако двата файла са в `Maui/`. Без файла Release билдът излиза неподписан (подходящ само за локален тест, не и за Play).

---

## 7. Сигурност: какво е в репото и защо

- В `SupabaseConfig` са адресът и **публичният (publishable) ключ** на Supabase. Той е предвиден да е във всеки клиент и дава само това, което позволяват правилата за достъп на редовете (RLS). Не е тайна.
- Реални тайни (service-role ключ, Stripe ключове, парола на ключа за подписване) **не** трябва да се комитват. Виж `.gitignore`.
- Правилата са в базата, не в приложението: дори изменен клиент вижда само данните на своето домакинство.

---

## 8. Добавяне на нов език
1. В [LocalizationService.cs](Shared/Services/LocalizationService.cs) добави `("код", "Име")` към `SupportedLanguages`.
2. В [Translations.cs](Shared/Services/Translations.cs) добави речник със същите ключове. Липсващ ключ пада към български.

## 9. Версии и публикуване в Google Play
1. Увеличи `ApplicationVersion` в `Maui/MealApp.Maui.csproj`.
2. `dotnet publish ... -c Release` (раздел 3.3).
3. Play Console → Тестване и публикуване → канал (напр. Затворено тестване - Alpha) → Създаване на нова версия → качи `.aab` → име и бележки → Преглед → Запазване → Общ преглед на публикуването → Изпращане за преглед.
4. Google прави бързи проверки и ръчен преглед. След одобрение тестърите получават обновлението сами.

Публичните страници за магазина са в [docs/](docs/) (политика за поверителност и инструкции за изтриване на акаунт), публикувани през GitHub Pages.

## 10. Чести проблеми
| Проблем | Решение |
|---|---|
| `workload ... not installed` | `dotnet workload install maui-android` |
| `JAVA_HOME` или Java грешка | `export JAVA_HOME=$(/usr/libexec/java_home -v 17)` |
| Липсва Android SDK или платформа 36 | Команда `InstallAndroidDependencies` от раздел 1 или SDK Manager в Android Studio |
| Release билдът е неподписан | Липсват `keystore.local.props` и `.keystore` в `Maui/` |
| Play отхвърля качването | Номерът `ApplicationVersion` не е по-голям от последно качения |
| Уеб публикуването пада накрая | Няма команда `powershell` (виж 3.4) |
| Предупреждения CS0162 „unreachable code“ в `Home.razor` | Нормални: идват от флаговете `const bool` |
