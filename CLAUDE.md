# CLAUDE.md — прочети това първо

Този файл се чете автоматично, когато стартираш Claude Code в папката на репото. Тук са правилата за работа с този проект и с този потребител. Подробности за проекта: [README.md](README.md) и [NOTES.md](NOTES.md). План за iOS: [IOS_PLAN.md](IOS_PLAN.md).

## 1. Кой е потребителят и как да му говориш
- Не е опитен програмист. Работи с терминал само по твои указания.
- Говори на **прост български**, на кратки стъпки. Обясни какво прави всяка команда и защо, с по едно изречение.
- Давай **една команда на блок** (за да се копира сама) и казвай какво трябва да види след нея.
- В чата знак `$` по двойки в един ред се губи (чатът го чете като формула). Пиши команди с най-много един `$` на ред или без `$` (например `~` вместо `$HOME`).
- Кажи честно какво не е тествано. Не твърди, че нещо работи, ако не си го пуснал.
- Преди нещо необратимо (триене, форсиран push, качване в магазин, смяна на тайни) питай първо.
- Потребителят често отваря нов прозорец на Terminal. Всеки път започва от домашната папка, затова напомняй `cd ~/Projects/sedmica-meal-planner`.

## 2. Проектът накратко
„Седмица“ (MealApp) е приложение за домакинства: седмично меню, пазарски списък от менюто, килер, рецепти и хранителни стойности, споделени в домакинство. Общият Blazor код в `Shared/` се ползва от Android (`Maui/`) и от уеб (`Blazor/`). Бекендът е Supabase (един и същ за всички платформи). Пакет: `com.sedmica.mealapp`. Виж README за структурата.

## 3. Две машини, две платформи
| Машина | Платформа | Папка |
|---|---|---|
| Windows | **Android** (Google Play) | `D:\MealApp\MealApp` |
| Mac | **iOS / Apple** (App Store) | `~/Projects/sedmica-meal-planner` |

Който и да си, преди да пипаш код:
1. `git pull`
2. Кажи на потребителя какво ще промениш.
3. След работа: малки комити с ясно съобщение, после `git push`.

**Разделяне на файловете, за да няма конфликти:**
- Windows (Android) пипа: `Maui/Platforms/Android/`, Android частта на `Maui/MealApp.Maui.csproj`.
- Mac (iOS) пипа: папка `Apple/` (отделен iOS проект на **.NET 10**, със собствен `Apple/global.json`). `Maui/` е само за Android и остава на .NET 9.
- `Apple/` е копие на обвивката от `Maui/` (App, MainPage, MauiProgram, wwwroot, Resources). Ако Windows промени някой от тези файлове в `Maui/`, на Mac трябва да се пренесе и в `Apple/`.
- `Shared/` е общо. Прави в него само малки промени и ги пускай веднага. Кажи на потребителя: „Има промяна в Shared, на другата машина направи git pull.“ Не прави големи пренареждания в `Shared/` без да питаш.
- `ApplicationVersion` в `Maui/MealApp.Maui.csproj` е общ. Последно качената в Google Play е **4**. Преди нова версия на която и да е платформа направи `git pull` и вземи число по-голямо от най-голямото досега.

## 4. Никога не комитвай тайни
Не са и не бива да са в git: `*.keystore`, `*.jks`, `Maui/keystore.local.props` (Android), `*.p12`, `*.cer`, `*.mobileprovision`, `*.p8` (Apple ключове и сертификати). Те са в `.gitignore`. Преди всеки комит направи `git status` и провери, че няма такива файлове. Паролите на ключове не се пишат в чата и в репото.

## 5. Правила за проекта
- `AppState.PaywallEnabled` е `false` (Shared/Services/AppState.cs). **Не го връщай на `true`** без изрично решение на потребителя. Платеният модел е нерешен: Google Play изисква Google Play Billing, а Apple изисква свой вътрешен механизъм (App Store In-App Purchase) за дигитални абонаменти. Виж NOTES.md, раздел 6.
- Базата и Edge функциите в Supabase са живи и общи за всички платформи. Не пускай SQL и не деплойвай функции без изрично питане.
- Не качвай нищо в Google Play или App Store без одобрение.
- Публичният ключ на Supabase в `SupabaseConfig` е по замисъл публичен. Тайни (service-role, Stripe) не са в репото и не трябва да попадат там.

## 6. Среда на Mac (вече подготвена)
- .NET SDK 9.0.321 в `~/.dotnet`, `global.json` го закрепва към 9.
- Workload `maui-android`, Java 17 (temurin), Android SDK платформа 36.
- .NET SDK 10.0.404 също в `~/.dotnet`, с workload `maui-ios` 10.0.405.2 (за `Apple/`). Xcode 27.3.
- Проверка: `bash scripts/check-mac.sh` (проверява и Android, и iOS частта).
- Ако след инсталиране на .NET `dotnet` изписва `zsh: killed`: `cp -p ~/.dotnet/dotnet ~/.dotnet/dotnet.new` и после `mv -f ~/.dotnet/dotnet.new ~/.dotnet/dotnet` (macOS пази стара проверка на подписа).

## 7. Полезни команди
```bash
dotnet run --project Blazor                                  # уеб версия
dotnet build Maui/MealApp.Maui.csproj -f net9.0-android36.0  # Android билд
bash scripts/check-mac.sh                                    # проверка на средата
cd Apple && dotnet build -r iossimulator-arm64              # iOS билд за симулатор (от папка Apple/)
rm -rf Apple/bin Apple/obj                                   # чист iOS билд, нужен след промяна в Info.plist
```
Android Release пакет: `dotnet publish Maui/MealApp.Maui.csproj -f net9.0-android36.0 -c Release` (иска ключа в `Maui/`).

## 8. Ако нещо не е ясно
Първо прочети NOTES.md (история и логика), после питай потребителя.
