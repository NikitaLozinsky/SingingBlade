# Карточка 06 — Сохраняемые настройки мода в UMM (лучи и сложность песни)

- **Статус:** `Done`
- **Приоритет:** Средний
- **Область:** Настройки и геймплей (`SingingBlade/Main.cs`, `SingingBlade/ReachForStars.Cast.cs`, `SingingBlade/SingingBladeBlueprints.Item.cs`)

## Проблема / Задача
1. Сейчас фильтр в `ReachForStars.Cast.cs` (`IsDeliverable`) жёстко ограничивает доставку клинком только списком заклинаний Магуса и *«Орудиями свободы»* (`ExtraDeliverableAbilities`). Игроки с мультиклассами, слиянием книг или другими мифическими/дополнительными лучами (Трикстер, Лич, Эон и т.п.) не могут проводить их через клинок без правки кода.
2. Порог проверки Подвижности для запуска «Песни клинка» (`CustomDC = 40` в `BuildEnchantment()`) жёстко зашит в код — для игры в 4-й главе он сбалансирован, но при более раннем получении или кастомных билдах игроку может хотеться гибкости (или строгого режима по умолчанию).
3. Сейчас галка `Main.Verbose` не сохраняется между перезапусками игры.

## Что должно получиться в итоге
- Появляется класс настроек мода на базе `UnityModManager.ModSettings` (сохраняется в `Settings.xml` рядом с модом).
- В настройках сохраняются:
  - `Verbose` (подробный лог);
  - `AllowAnyRaySpell` (по умолчанию `false` — строгий режим книги Магуса + «Орудия свободы»; если `true` — допускается любая способность/заклинание с `spell.IsRay == true`);
  - при необходимости — настройка DC проверки Подвижности для «Песни клинка» (по умолчанию `40`, с обновлением `ContextActionSkillCheck.CustomDC` или динамическим чтением).

## Подзадачи
- [x] Создать класс `Settings : UnityModManager.ModSettings` (с `Save(modEntry)`) и подключить загрузку/сохранение (`OnSaveGUI`) в `Main.cs`.
- [x] Перенести `Verbose` в `Settings` и добавить переключатель `AllowAnyRaySpell`.
- [x] В `ReachForStars.Cast.cs` (`IsDeliverable`) учитывать `Main.Settings.AllowAnyRaySpell` (проверка `spell.IsRay` и `caster.IsEnemy(target)` остаётся обязательной всегда).
- [x] Решить, стоит ли делать настраиваемым `DC` песни: если да, то пересчитывать/обновлять `CustomDC` у компонента `ContextActionSkillCheck` внутри `EnchantmentGuid` при изменении настройки (и проверить, не нужно ли отражать актуальный DC в тексте/логе).
- [x] Добавить отображение новых настроек в `Main.OnGUI` (с учётом двуязычности, если выполнена карточка 02).
- [x] Проверить сборку `dotnet build SingingBlade.sln`.

## Как сделать
1. В `Main.cs` добавить вложенный или отдельный класс `public class ModSettings : UnityModManager.ModSettings` с полями `public bool Verbose;` и `public bool AllowAnyRaySpell;` и переопределить `Save(UnityModManager.ModEntry modEntry)`.
2. В `Main.Load`: загружать настройки `Settings = UnityModManager.ModSettings.Load<ModSettings>(modEntry);` и вешать `modEntry.OnSaveGUI = OnSaveGUI;`.
3. В `ReachForStars.Cast.cs`: в `IsDeliverable(AbilityData spell)` добавить ранний `if (Main.Settings?.AllowAnyRaySpell == true) return true;`. Проверка `if (!spell.IsRay)` и `if (!caster.IsEnemy(target))` в `TryInterceptCast` идёт **до** или рядом и гарантирует, что через клинок не пройдут не-лучевые или дружественные заклинания.

## Нюансы по архитектуре и выполнению
- **Важно про `Localization.json` при смене DC:** в текстах `Item.Description`, `Ability.Description` и `Enchantment.Description` число `40` сейчас написано явно. Если делать DC настраиваемым, нужно либо честно указать в UI UMM, что тултип показывает базовый `DC 40`, либо ограничиться только `AllowAnyRaySpell` + `Verbose` в настройках (это безопаснее и не ломает баланс/тултипы).
- Не добавлять внешние сериализаторы — `UnityModManager.ModSettings` уже входит в `UnityModManager.dll` через `PackageReference`.
- Проверить в `ReachForStars.Cast.cs`: собственные способности режима (`IsOwnAbility(spell)`) отсекаются *до* `IsDeliverable`, так что `AllowAnyRaySpell = true` не сломает саму кнопку «Дотянуться до звёзд».
