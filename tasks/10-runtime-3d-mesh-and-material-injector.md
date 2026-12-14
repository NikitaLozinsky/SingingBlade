# Карточка 10 — Рантайм-инъектор 3D-моделей (Mesh + Material) и тест на прокси из Sculta

- **Статус:** `Done`
- **Приоритет:** Высокий
- **Область:** Рантайм-загрузка ассетов и Harmony (`SingingBlade/ModModels.cs`, `SingingBlade/ObjMeshLoader.cs`, `SingingBlade/SingingBladePatches.cs`, `SingingBlade/SingingBladeBlueprints.Item.cs`, `SingingBlade/Guids.cs`)

## Проблема / Задача
У нас в системе установлены все нужные инструменты под WotR (`Unity 2020.3.48f1` по пути `C:\Program Files\Unity 2020.3.48f1\Editor\Unity.exe` — точное совпадение с версией движка игры; `Blender 5.3.1` в `C:\Program Files (x86)\Steam\steamapps\common\Blender\blender.exe`; `Sculta` в `C:\Users\decop\sculta`).

Нужен надёжный загрузчик 3D-моделей с поддержкой **двух параллельных вариантов скимитара** (Вариант A — классический гравированный, Вариант B — струнный скимитар-арфа) и общих звёздных ножен (с возможностью выбора варианта в настройках UMM).

Доступны два совместимых способа упаковки, оба опираются на один и тот же Harmony-хук `ResourcesLibrary` и клонирование префаба *Faith Bearer* (чтобы наследовать родной шейдер Owlcat, `EquipmentOffsets`, `WeaponEquipLinks` и `WeaponParticlesSnapMap`):
1. **Рантайм-инъекция (`.obj` + PNG PBR)** — быстрые итерации без пересборки бандла, минимальный вес.
2. **Unity `2020.3.48f1` AssetBundle** — нативный импорт `.fbx`, автоматические тангенты, мипмапы и сжатие DXT5nm для normal map (в рантайме просто подставляем родной шейдер Owlcat).

На этом шаге собираем сам рантайм-модуль инъекции и проверяем его в игре на быстром прокси-меше из **Sculta**.

## Что должно получиться в итоге
- Работающий в рантайме загрузчик `ModModels.cs` + легковесный парсер `.obj` (с расчётом тангентов для normal map).
- Два новых GUID в `Guids.cs` (для модели меча и модели ножен) и Harmony-хук на `ResourcesLibrary.TryGetResource` / `PreloadResource` (плюс защита от выгрузки в `CleanupLoadedResources`).
- Сквозная проверка пайплайна в игре с помощью быстрого **прокси-скимитара и прокси-ножен**, сгенерированных через установленный локально **Sculta** (`C:\Users\decop\sculta`) строго по осям и габаритам из Карточки 09.

## Подзадачи
- [x] Сгенерировать через **Sculta** (`sculta-mcp` / CLI) простой тестовый прокси-скимитар и прокси-ножны в формате `.obj` (автовыравнивание по `Bounds` *Faith Bearer* до снятия дампа из Карточки 09).
- [x] Написать минимальный парсер `.obj` (`ObjMeshLoader.cs`) с поддержкой `v`, `vt`, `vn`, `f` (триангуляция квадов, пересчёт тангентов для normal mapping, конвертация правых/левых координат под Unity).
- [x] Реализовать `ModModels.cs`: ленивое клонирование префабов *Faith Bearer*, подмена `Mesh` и текстур `Material` (Albedo/Normal/Mask через `Texture2D.LoadImage`), корректная связка `WeaponEquipLinks.SheathModel` и фолбэк при отсутствии файлов.
- [x] Добавить новые `AssetId` в `Guids.cs`, подключить их в `BuildItem()` (`m_WeaponModel`, `m_WeaponSheathModelOverride`) и добавить Harmony-перехват в `SingingBladePatches.cs`.
- [x] Проверить в игре: меч отображается в руках (инвентарь, бой, смена слотов), ножны висят на поясе, переключение Вариант A / Ванильный работает без ошибок в `Player.log` (исправлен generic-патч: перенесено на `WeaponVisualParameters.get_Model` / `get_SheathModel`).
- [x] Проверить сборку `dotnet build SingingBlade.sln` (0 ошибок).

## Нюансы по архитектуре и выполнению
- **Normal map в Unity:** при загрузке PNG через `Texture2D.LoadImage` нужно учитывать формат нормалей (линейное цветовое пространство `linear: true` в конструкторе `Texture2D` и, при необходимости, упаковку DXT5nm / каналы шейдера Owlcat — сверить с дампом из Карточки 09).
- **Жизненный цикл клонированного префаба:** шаблонный префаб должен быть выключен (`SetActive(false)`) и защищён `HideFlags.HideAndDontSave` / `DontDestroyOnLoad`, чтобы движок мог безопасно делать `Instantiate` при каждой экипировке, не теряя ссылку при смене локации.
- **Память и переходы между локациями:** проверить, что `ResourcesLibrary.CleanupLoadedResources` не удаляет наши кастомные префабы из кэша.
