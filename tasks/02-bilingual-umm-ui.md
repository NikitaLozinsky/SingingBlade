# Карточка 02 — Двуязычный интерфейс окна настроек UMM

- **Статус:** `Done`
- **Приоритет:** Средний
- **Область:** UI мода (`SingingBlade/Main.cs`, `SingingBlade/SingingBladeGrant.cs`, `SingingBlade/SingingBladeDiagnostics.cs`, `SingingBlade/Localization.json`)

## Проблема / Задача
В `Localization.json` все игровые тексты уже двуязычные (`ruRU` и `enGB`), но окно настроек Unity Mod Manager (`Ctrl + F10`) в `Main.OnGUI`, сообщения статуса выдачи предмета в `SingingBladeGrant.cs` и отчёт в `SingingBladeDiagnostics.cs` жёстко захардкожены только на русском языке. Англоязычный пользователь увидит кракозябры смысла в меню UMM, не поймёт, какая кнопка выдаёт меч, и не прочитает диагностику.

## Что должно получиться в итоге
- При английской локали игры интерфейс UMM (`OnGUI`), статусы выдачи/пересоздания предмета и отчёт диагностики отображаются на английском языке; при русской локали — на русском.
- Смена языка в настройках игры корректно отражается в окне UMM без перезапуска (или при открытии окна).

## Подзадачи
- [x] Определить способ получения активной локали в игре (`LocalizationManager.CurrentLocale` или аналогичный API `Kingmaker.Localization`).
- [x] Вынести UI-строки UMM (`Main.cs`, `SingingBladeGrant.cs`, при необходимости заголовки `SingingBladeDiagnostics.cs`) либо в `Localization.json` с отдельными ключами, либо в компактный локальный словарь `ruRU` / `enGB` с фолбэком на `enGB` (или `ruRU`).
- [x] Перевести кнопки, чекбокс подробного лога, предупреждения об ошибках инициализации (`BlueprintsFailed`, `PatchesFailed`) и статусы выдачи/пересоздания клинка.
- [x] Проверить сборку через `dotnet build SingingBlade.sln`.

## Как сделать
1. Посмотреть в декомпиле (`C:\Users\decop\Documents\WOTR mods\src`) актуальное свойство текущей локали у `LocalizationManager` (в WotR это `LocalizationManager.CurrentLocale`, тип `Locale`, где `Locale.ruRU` — русский).
2. Расширить `SingingBladeLocalization.cs` методом вроде `GetUiText(string key)` / `IsRussian()` (или добавить ключи `SingingBlade.UI.*` в `Localization.json` и читать их из `_stringsByLocale`, учитывая фолбэк `enGB` для нерусских языков).
3. В `Main.OnGUI` и `SingingBladeGrant` заменить захардкоженные строковые литералы на вызовы локализации.
4. Для `SingingBladeDiagnostics.Report()` помнить, что отчёт пишется и в `Player.log` через `Main.Log(...)` — в лог лучше писать нейтрально или на выбранном языке, сохраняя все технические маркеры (`GUID`, `Reach`, названия блюпринтов).

## Нюансы по архитектуре и выполнению
- **Важно про момент вызова `OnGUI`:** окно UMM может быть открыто в главном меню ещё до загрузки сохранения или до полной инициализации `LocalizationManager`. Любое обращение к `LocalizationManager` нужно защищать от `null` и исключений (безопасный фолбэк по умолчанию).
- Не расширять список `HintPath`-сборок в `SingingBlade.csproj` без необходимости: `Kingmaker.Localization` уже доступна через `Assembly-CSharp.dll`.
- Проверить ширину кнопок `GUILayout.Button(..., GUILayout.ExpandWidth(false))` при английских названиях.
