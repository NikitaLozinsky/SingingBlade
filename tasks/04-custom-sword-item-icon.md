# Карточка 04 — Собственная иконка для скимитара «Поющий клинок»

- **Статус:** `Done`
- **Приоритет:** Средний
- **Область:** Ассеты и предмет (`SingingBlade/ModIcons.cs`, `SingingBlade/SingingBladeBlueprints.Item.cs`, `SingingBlade/Assets/`)
- **Канонические референсы (2 параллельных варианта):**
  - Вариант A (классический гравированный): [singing-blade-concept.jpg](references/singing-blade-concept.jpg)
  - Вариант B (струнный скимитар-арфа): [singing-blade-concept-harp.jpg](references/singing-blade-concept-harp.jpg)
  (связана с цепочкой карточек 3D-модели `09`–`12`)

## Проблема / Задача
Сейчас сам предмет `SingingBladeItem` (`BuildItem()` в `SingingBladeBlueprints.Item.cs`) переиспользует и модель, и иконку ванильного скимитара *Faith Bearer* (`ItemIcon(Guids.FaithBearerItem)`). В новой версии лора важную роль играют проклятый скимитар и **вышитые цветными нитями ножны**, поэтому собственная иконка меча в инвентаре отделит его визуально от *Faith Bearer* и подчеркнёт уникальность артефакта.

## Что должно получиться в итоге
- В инвентаре и тултипе «Поющего клинка» отображается собственная иконка PNG (размер/композиция под слоты предметов WotR), с безопасным фолбэком на иконку *Faith Bearer*, если файл отсутствует.
- Новая иконка добавлена в `README.md`.

## Подзадачи
- [x] Подготовить PNG-иконки предмета в стиле ванильных мечей WotR (`512x512`, `RGBA32`, прозрачный фон, рукоять в правом верхнем углу): `SingingBladeItem.png` (Вариант A) и `SingingBladeItemHarp.png` (Вариант B со струнами).
- [x] Добавить константы `Item` и `ItemHarp` в `SingingBlade/ModIcons.cs`.
- [x] Реализовать динамический выбор иконки под текущий вариант 3D-модели в `SingingBladeBlueprints.Item.cs` (с фолбэком на *Faith Bearer*).
- [x] Обновить таблицу иконок в `README.md`.
- [x] Проверить отображение иконок в игре (инвентарь, панель оружия, переключение вариантов).

## Как сделать
1. Сгенерировать/нарисовать PNG-иконку оружия на прозрачном фоне (для иконок предметов в WotR оптимально `256x256` или `512x512` с прозрачной областью вокруг клинка, чтобы она не выглядела как «квадратная карточка способности»).
2. В `SingingBladeBlueprints.Helpers.cs` метод `ItemIcon(string blueprintGuid, string assetFile = null)` уже поддерживает загрузку собственного PNG с откатом на ванильный `BlueprintItem.Icon`. Достаточно в `BuildItem()` заменить `ItemIcon(Guids.FaithBearerItem)` на `ItemIcon(Guids.FaithBearerItem, ModIcons.Item)`.
3. 3D-модель в руках (`m_WeaponModel`, `m_WeaponSheathModelOverride`) остаётся от *Faith Bearer*, так как полноценный 3D-префаб требует Unity AssetBundle.

## Нюансы по архитектуре и выполнению
- **Важно про формат иконки предмета vs способности:** у способностей (`BladeSong.png`, `FlySword.png`) в WotR иконка заполняет весь квадрат с рамкой; у **оружия в инвентаре** (`m_Icon` на `BlueprintItemWeapon`) фон обязан быть **полностью прозрачным (RGBA32 с альфа-каналом)**, иначе в ячейке инвентаря появится непрозрачный квадрат поверх фона слота!
- Проверить в `ModIcons.Load()`, что `TextureFormat.RGBA32` и `LoadImage` корректно сохраняют альфа-канал PNG.
