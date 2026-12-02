# Седмица (MealApp) — бележки за продължаване на работата

Последно обновяване: 2026-12-02

## Състояние
- Пакет: `com.sedmica.mealapp`. MAUI Blazor за Android (`Maui/`), общ код в `Shared/`, уеб версия в `Blazor/`.
- Версия 4 (`ApplicationVersion` в `Maui/MealApp.Maui.csproj`, показвано име 1.0) е качена в Play Console, канал **Затворено тестване - Alpha**, име на версията „1.0.1 - Бета“. Изпратена е за преглед на Google. Преди това на тестърите е версия 3.
- Всяка нова версия за Play трябва да има по-голям `ApplicationVersion` от последната качена.

## Paywall
- Превключвател: `AppState.PaywallEnabled` в `Shared/Services/AppState.cs`. Сега е `false`, така че всички домакинства имат пълен достъп и екранът с 4,99 €/месец не се показва.
- При `true` се връща старото поведение: 30 дни безплатно от създаването на домакинството, после paywall.
- Не връщай `true`, докато не е решен въпросът с плащането (по-долу).

## Нерешено: плащане
- Абонаментът минава през Stripe в браузъра (Edge функции `create-checkout-session` и `stripe-webhook`, таблица `subscriptions`).
- Политиката на Google Play за дигитални абонаменти по подразбиране изисква Google Play Billing. Алтернативно или външно плащане е възможно само чрез записване в програма на Google и с такси. Проверката е правена на 2026-12-02 по Play Console Help. Източниците се разминават, затова провери актуалните условия.
- Оценка за Play Billing: приблизително 2 до 4 работни дни. Най-сложна е сървърната проверка на покупката (нова Edge функция, Google Play Developer API, service account), плюс известията за подновяване и отказ.
- Уеб версията може да остане със Stripe, а статусът да се пази в същата таблица `subscriptions`.

## Билд на подписан AAB
```powershell
dotnet publish Maui/MealApp.Maui.csproj -f net9.0-android36.0 -c Release
```
Резултат: `Maui/bin/Release/net9.0-android36.0/publish/com.sedmica.mealapp-Signed.aab`.

## Ключ за подписване (не е в git)
- `Maui/sedmica-upload.keystore` и `Maui/keystore.local.props` са в `.gitignore`. Пренасят се ръчно (флашка или криптиран облак), никога през GitHub.
- Паролите не са записани тук.
- `keystore.local.props` сочи към ключа с относителен път, затова работи на всеки компютър, ако двата файла са в `Maui/`.

## Нова машина (например MacBook)
1. `git clone` на репото, двата файла от горе в `Maui/`.
2. .NET 9 SDK, `dotnet workload install maui-android`, JDK 17 и Android SDK (най-лесно през Android Studio).
3. За Edge функциите: Supabase CLI и `supabase login`. Тайните на Stripe и Supabase са в техните табла.

## Reddit и тестване
- Затвореният тест е 14 дни, пробният период е 30, така че тестърите не стигат до paywall дори със стария билд.
- Групата: https://groups.google.com/g/sedmitsa-testers
- Линк за тест: https://play.google.com/apps/testing/com.sedmica.mealapp
