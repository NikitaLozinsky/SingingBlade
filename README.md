# Singing Blade

> **[English](#english)** | **[Русский](#русский)**

---

## English

**Singing Blade** is a Harmony / [Unity Mod Manager](https://www.nexusmods.com/site/mods/21) mod for **Pathfinder: Wrath of the Righteous** that adds a unique scimitar of the same name designed for the **Magus** class (including **Eldritch Scion**) with **Azata** mythic synergy.

### What the Mod Adds

#### 1. Singing Blade (`+5 Thundering Burst Scimitar`)
A unique **+5 Thundering Burst** scimitar with its own custom **3D weapon & starry-scabbard models** (switchable in UMM between Classic Engraved, Harp-Stringed, and vanilla *Faith Bearer*) and custom inventory icon, featuring three custom properties:

- **Echo of Song / Blade's Song**
  - Whenever the wielder confirms a critical hit with the scimitar, they attempt a **Mobility check (DC 40)** (up to one successful trigger per round).
  - On success, allies within **50 feet** gain **Blade's Song** for **1 round** — a Magus-scaled variant of *Inspire Courage* granting a **competence bonus** to attack and damage rolls and a **morale bonus** on saving throws against charm and fear (`+1` at level 1, increasing by `+1` every 6 Magus / Eldritch Scion levels).
  - If the Magus wove a spell into combat that round via **Spell Combat** or **Spellstrike**, the aura becomes **Blade's Song (Empowered)**, adding an extra **+1** untyped bonus to attack and damage rolls.
  - Sustaining the song on subsequent rounds requires another critical hit and successful Mobility check.

- **Reach for the Stars**
  - While wielding the Singing Blade, a Magus / Eldritch Scion gains an extraordinary **Swift action** ability costing **1 Arcane Pool** (or **Eldritch Pool**) point for **1 round**, surrounding the blade with a custom 3D starlight constellation VFX.
  - Extends the scimitar's strike reach to **25 feet** without expanding threat range or enabling attacks of opportunity at that distance.
  - Allows delivering **ranged touch attack (ray) spells** from the Magus spell list — as well as Azata's **Instruments of Freedom** — through a single scimitar strike instead of a ranged touch roll (stretching weapon reach to match the spell's range, up to 120 feet). Works like Spellstrike: the weapon's hit and critical hit apply to the spell.
  - While active, **Storm of Elysium**'s critical lightning is suppressed (with a combat-log notice) so the strike carries the spell cleanly.

- **Storm of Elysium**
  - Critical hits with the scimitar (or with the wielder's or their dragon's natural/unarmed attacks) strike the target with lightning as *Call Lightning Storm* (**5d6** electricity damage, **Reflex DC 24** halves; suppressed on the wielder's crits while *Reach for the Stars* is active).
  - Grants **Thundering** and **Shock** (**1d6** sonic + **1d6** electricity damage) to all natural and unarmed attacks of the wielder, upgrading to **1d10** each after the **Azata First Ascension**.
  - Grants the same properties to the wielder's **Azata havoc dragon (Aivu)**, always dealing **1d10** sonic and **1d10** electricity damage.

#### 2. In-Game Lore & Dialogues
- **Item Backstory:** An original bilingual confession embroidered thread by thread on the scabbard by a silenced azata-kitsune from Elysium, telling the story of pirate captain Irven and the price of the blade.
- **Natural World Placement (Act 4 — Colyphyr Mines):** The scimitar is planted upright in fractured volcanic basalt inside the lower levels of Colyphyr Mines (`Tab`-highlightable interaction with an interactive discovery dialogue, a one-time Knowledge: Arcana check, Kitsune racial reaction, and an Azata mythic line).
- **Bad Luck Tavern Rumor:** Ask innkeeper Burgaz in Alushinyrra's Lower City about rumors of a singing artifact on Abyssal islands.
- **Storyteller Vision (Captain Irven's POV):** Show the Singing Blade to the Storyteller in his relic menu to experience a full three-act interactive vision from Captain Irven's own perspective (with follow-up questions and an Azata mythic reply).

### Mod Icons

The scimitar and the mod's abilities/buffs use custom icons from [`SingingBlade/Assets/`](SingingBlade/Assets) (and custom 3D models + PBR textures from [`SingingBlade/Assets/Models/`](SingingBlade/Assets/Models)):

| Icon | Asset | Used For |
| :---: | --- | --- |
| <img src="SingingBlade/Assets/SingingBladeItem.png" width="128" alt="Singing Blade" /> | [`SingingBladeItem.png`](SingingBlade/Assets/SingingBladeItem.png) | **Singing Blade** scimitar inventory icon (Classic; [`SingingBladeItemHarp.png`](SingingBlade/Assets/SingingBladeItemHarp.png) for Harp variant) |
| <img src="SingingBlade/Assets/BladeSong.png" width="128" alt="Blade's Song" /> | [`BladeSong.png`](SingingBlade/Assets/BladeSong.png) | **Blade's Voice** / **Blade's Song** (normal) |
| <img src="SingingBlade/Assets/BladeSongEmpowered.png" width="128" alt="Blade's Song (Empowered)" /> | [`BladeSongEmpowered.png`](SingingBlade/Assets/BladeSongEmpowered.png) | **Blade's Song (Empowered)** (with Spell Combat / Spellstrike) |
| <img src="SingingBlade/Assets/FlySword.png" width="128" alt="Reach for the Stars" /> | [`FlySword.png`](SingingBlade/Assets/FlySword.png) | **Reach for the Stars** ability & active buff |

### Installation & How to Obtain

1. Install **Unity Mod Manager** (`0.32.4` or newer) for *Pathfinder: Wrath of the Righteous*.
2. Download the latest release or build from source, and install the `SingingBlade` archive/folder via UMM (or copy `SingingBlade.dll`, `Info.json`, `Localization.json`, and `Assets/` into `<WOTR_PATH>\Mods\SingingBlade\`).
3. Launch the game and either **find the scimitar naturally in Colyphyr Mines (Act 4)** (following the rumor from the Bad Luck Tavern innkeeper) or press **`Ctrl + F10`** to open the UMM overlay, expand **Singing Blade**, and click **"Grant Singing Blade to party inventory"**.
   - The UMM menu is bilingual (follows the game's language) and provides persistent settings (switch 3D model variant, allow any ray spell for *Reach for the Stars*, configurable Mobility DC for *Blade's Song*, verbose logging), plus buttons to recreate the blade and run diagnostics.

### Building from Source

1. Set the `WOTR_PATH` environment variable to your *Pathfinder: Wrath of the Righteous* installation folder.
2. Run:
   ```bash
   dotnet build SingingBlade.sln
   ```
   The `DeployMod` MSBuild target automatically copies `SingingBlade.dll`, `Info.json`, `Localization.json`, and `Assets/*.png` into `$(WOTR_PATH)\Mods\SingingBlade`.

### Packaging a Release

To build a clean Unity Mod Manager release archive (`dist/SingingBlade.zip`):

1. Bump `Version` in both [`SingingBlade/Info.json`](SingingBlade/Info.json) and [`Repository.json`](Repository.json).
2. Run:
   ```powershell
   powershell -ExecutionPolicy Bypass -File scripts/package-release.ps1
   ```
   The script verifies that the versions match, builds `Release`, collects only the runtime files (`SingingBlade.dll`, `Info.json`, `Localization.json`, and used `Assets/*.png` referenced by `ModIcons.cs`), and creates `dist/SingingBlade.zip` with the `SingingBlade/` root folder required by UMM (excluding `.pdb`, `0Harmony.dll`, and `UnityModManager.dll`).
3. Create a GitHub Release tagged `v<Version>` and attach `dist/SingingBlade.zip`.

---

## Русский

**Singing Blade** («Поющий клинок») — это модификация на базе Harmony / [Unity Mod Manager](https://www.nexusmods.com/site/mods/21) для игры **Pathfinder: Wrath of the Righteous**, добавляющая одноимённый уникальный скимитар для класса **Магус** (включая **Чародейского наследника**) с синергией мифического пути **Азаты**.

### Что добавляет мод

#### 1. Поющий клинок (`Скимитар +5, Грохочущий взрыв`)
Уникальный скимитар **+5** со свойством **«Грохочущий взрыв»**, собственной **3D-моделью клинка и звёздных ножен** (в окне UMM можно переключать между классическим гравированным, струнным вариантом и ванильным *«Несущим веру»*), собственной иконкой предмета и тремя уникальными механиками:

- **Отзвук песни / Песнь клинка**
  - При каждом подтверждённом критическом ударе скимитаром владелец совершает **проверку Подвижности (сложность 40)** (срабатывает не чаще одного раза за раунд).
  - При успехе союзники в радиусе **50 футов** на **1 раунд** получают эффект **«Песнь клинка»** — вариант бардовской *«Песни отваги»*, масштабируемый от уровня Магуса / Чародейского наследника: **бонус мастерства** к атаке и урону и **бонус боевого духа** к спасброскам против чар и страха (`+1` на 1-м уровне и `+1` каждые 6 уровней).
  - Если Магус в этом раунде применил **Боевое заклинание** или **Заклинательный удар**, аура усиливается до **«Песнь клинка (усиленная)»**, добавляя ещё **+1** к броскам атаки и урона.
  - Для продления песни в следующем раунде снова требуются критический удар и успешная проверка Подвижности.

- **Дотянуться до звёзд**
  - Пока клинок в руках, Магус / Чародейский наследник получает особую способность: **быстрое действие**, тратит **1 очко Мистического резерва** (или резерва Чародейского наследника), длится **1 раунд** и окутывает лезвие собственным 3D-эффектом звёздного созвездия.
  - Увеличивает досягаемость удара клинком до **25 футов**, не расширяя зону угрозы и не позволяя совершать внеочередные атаки на этой дистанции.
  - Позволяет доставлять **заклинания дистанционной атаки касанием (лучи)** из списка заклинаний Магуса — а также способность Азаты **«Орудия свободы»** — одиночным ударом скимитара вместо броска дистанционного касания (при необходимости удлиняя удар на дальность заклинания, до 120 футов). Работает по правилам Заклинательного удара: попадание и критический удар оружия переносятся на заклинание.
  - Пока способность активна, молния от **«Грозы Элизиума»** при критическом ударе подавляется (с записью в журнале боя), чтобы удар без помех донёс заклинание.

- **Гроза Элизиума**
  - Критический удар скимитаром (а также естественной или безоружной атакой владельца либо его дракона) поражает цель молнией, как заклинание *«Вызов грозы»* (**5d6** урона электричеством, **спасбросок Реакции DC 24** уменьшает урон вдвое; на критах владельца не срабатывает при активной способности *«Дотянуться до звёзд»*).
  - Все естественные и безоружные атаки владельца получают свойства **«Грохочущее»** и **«Грозовое»** (**1d6** звукового и **1d6** электрического урона), а после **Первого вознесения по пути Азаты** урон возрастает до **1d10** каждого типа.
  - Те же свойства получает **дракон Азаты (Айву)** — её атаки всегда наносят **1d10** звукового и **1d10** электрического урона.

#### 2. История клинка и диалоги
- **Лор предмета:** собственная двуязычная художественная история в сведениях о предмете — исповедь онемевшей лисички-азаты из Элизиума, вышитая нить за нитью на ножнах, о пиратском капитане Ирвен и цене этого клинка.
- **Естественное размещение в мире (Акт 4 — Колифирские копи):** скимитар воткнут в расколотый вулканический базальт на нижних уровнях Колифирских копей (подсвечивается по `Tab`, запускает диалог находки с одноразовой проверкой «Знания: магия», расовой реакцией кицунэ и репликой пути Азаты).
- **Слух в таверне «Не повезло»:** у трактирщика Бургаза в Нижнем городе Алушиньярры можно выкупить слух о поющем артефакте на островах Бездны.
- **Видение Сказителя (взгляд капитана Ирвен):** клинок можно показать Сказителю в меню реликвий и прожить полноценное трёхактное интерактивное видение глазами самой капитана Ирвен (с уточняющими вопросами и мифической репликой пути Азаты).

### Иконки мода

Сам скимитар, способности и баффы мода используют собственные иконки из папки [`SingingBlade/Assets/`](SingingBlade/Assets) (а 3D-модели и PBR-текстуры хранятся в [`SingingBlade/Assets/Models/`](SingingBlade/Assets/Models)):

| Иконка | Файл | Где используется |
| :---: | --- | --- |
| <img src="SingingBlade/Assets/SingingBladeItem.png" width="128" alt="Поющий клинок" /> | [`SingingBladeItem.png`](SingingBlade/Assets/SingingBladeItem.png) | Иконка предмета **«Поющий клинок»** (классический; [`SingingBladeItemHarp.png`](SingingBlade/Assets/SingingBladeItemHarp.png) для струнного варианта) |
| <img src="SingingBlade/Assets/BladeSong.png" width="128" alt="Песнь клинка" /> | [`BladeSong.png`](SingingBlade/Assets/BladeSong.png) | **Голос клинка** / **Песнь клинка** (обычная) |
| <img src="SingingBlade/Assets/BladeSongEmpowered.png" width="128" alt="Песнь клинка (усиленная)" /> | [`BladeSongEmpowered.png`](SingingBlade/Assets/BladeSongEmpowered.png) | **Песнь клинка (усиленная)** (при Боевом заклинании / Заклинательном ударе) |
| <img src="SingingBlade/Assets/FlySword.png" width="128" alt="Дотянуться до звёзд" /> | [`FlySword.png`](SingingBlade/Assets/FlySword.png) | Способность **«Дотянуться до звёзд»** и её бафф |

### Установка и получение в игре

1. Установите **Unity Mod Manager** (версия `0.32.4` или выше) для *Pathfinder: Wrath of the Righteous*.
2. Скачайте релиз или соберите мод из исходников и установите папку/архив `SingingBlade` через UMM (либо скопируйте `SingingBlade.dll`, `Info.json`, `Localization.json` и папку `Assets/` в `<WOTR_PATH>\Mods\SingingBlade\`).
3. Запустите игру и либо **найдите клинок в Колифирских копях (4-й акт)** (наводку можно получить у трактирщика в таверне «Не повезло»), либо нажмите **`Ctrl + F10`**, откройте настройки **Singing Blade** и нажмите кнопку **«Выдать Поющий клинок в инвентарь партии»**.
   - В окне UMM доступны сохраняемые настройки (переключение варианта 3D-модели, разрешение любых лучевых заклинаний для *«Дотянуться до звёзд»*, настройка DC проверки Подвижности для *«Песни клинка»*, подробный лог), а также кнопки пересоздания клинка и диагностики.

### Сборка из исходников

1. Укажите путь к установленной игре *Pathfinder: Wrath of the Righteous* в переменной окружения `WOTR_PATH`.
2. Выполните команду:
   ```bash
   dotnet build SingingBlade.sln
   ```
   Таргет `DeployMod` в `SingingBlade.csproj` автоматически скопирует `SingingBlade.dll`, `Info.json`, `Localization.json` и `Assets/*.png` в `$(WOTR_PATH)\Mods\SingingBlade`.

### Сборка релизного архива

Чтобы собрать чистый архив для Unity Mod Manager (`dist/SingingBlade.zip`):

1. Обновите поле `Version` одновременно в [`SingingBlade/Info.json`](SingingBlade/Info.json) и [`Repository.json`](Repository.json).
2. Выполните:
   ```powershell
   powershell -ExecutionPolicy Bypass -File scripts/package-release.ps1
   ```
   Скрипт проверит совпадение версий, выполнит сборку `Release`, скопирует только нужные файлы (`SingingBlade.dll`, `Info.json`, `Localization.json` и используемые иконки `Assets/*.png` из `ModIcons.cs`) и упакует `dist/SingingBlade.zip` с корневой папкой `SingingBlade/` (без `.pdb`, `0Harmony.dll` и `UnityModManager.dll`).
3. Создайте GitHub Release с тегом `v<Version>` и прикрепите `dist/SingingBlade.zip`.
