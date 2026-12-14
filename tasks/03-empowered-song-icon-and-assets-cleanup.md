# Карточка 03 — Отдельная иконка для усиленной песни и очистка Assets

- **Статус:** `Done`
- **Приоритет:** Высокий
- **Область:** Ассеты и баффы (`SingingBlade/ModIcons.cs`, `SingingBlade/SingingBladeBlueprints.Song.cs`, `SingingBlade/SingingBlade.csproj`, `SingingBlade/Assets/`)

## Проблема / Задача
1. В `SingingBladeBlueprints.Song.cs` оба баффа — обычная «Песнь клинка» (`SongBuffGuid`) и усиленная «Песнь клинка (усиленная)» (`SongBuffEmpoweredGuid`) — используют одну и ту же иконку `ModIcons.Song` (`BladeSong.png`). Во время боя в панели баффов союзников визуально невозможно мгновенно отличить, звучит обычная песнь или усиленная (от Боевого заклинания / Заклинательного удара).
2. В папке `SingingBlade/Assets/` сейчас лежит 8 PNG-файлов (`BladeReticle.png`, `BladeSong.png`, `BladeSongChoir.png`, `FlySword.png`, `FlySword0.png`, `SpellOnEdge.png`, `SustainedNote.png`, `SustainedNoteAlt.png`), но код (`ModIcons.cs`) использует только 2 (`BladeSong.png` и `FlySword.png`). При этом `SingingBlade.csproj` (`Assets\*.png`) копирует в билд все 8 файлов (~3 МБ лишнего веса).

## Что должно получиться в итоге
- Усиленный бафф `SongBuffEmpoweredGuid` получает собственную выразительную иконку — например, уже готовую `BladeSongChoir.png` (или переименованную `BladeSongEmpowered.png` после согласования).
- В `SingingBlade/Assets/` и в таргете `DeployMod` остаются только реально используемые иконки мода (либо явно отделена папка запасных черновиков вне деплоя).
- `README.md` обновлён новой строкой в таблице иконок.

## Подзадачи
- [x] Обновить `BladeSong.png` на чистую версию без вотермарки Gemini и добавить `BladeSongEmpowered.png` (с магическим кругом на фоне) для усиленной песни.
- [x] Добавить константу `public const string SongEmpowered = "BladeSongEmpowered.png";` в `SingingBlade/ModIcons.cs`.
- [x] В `SingingBladeBlueprints.Song.cs` (`BuildSongBuff`) выбирать `empowered ? ModIcons.SongEmpowered : ModIcons.Song` при вызове `FactIcon(...)`.
- [x] Остальные запасные черновые PNG в `SingingBlade/Assets/` намеренно оставлены без удаления по просьбе пользователя (в релизный архив `scripts/package-release.ps1` всё равно попадают только используемые константы из `ModIcons.cs`).
- [x] Добавить новую иконку в таблицу «Mod Icons / Иконки мода» в `README.md`.
- [x] Собрать `dotnet build SingingBlade.sln` (0 ошибок).

## Как сделать
1. В `SingingBlade/ModIcons.cs`: добавить `public const string SongEmpowered = "BladeSongChoir.png";` (обновить комментарий со списком используемых иконок).
2. В `SingingBlade/SingingBladeBlueprints.Song.cs`: строка 153
   `Reflect.Set(buff, "m_Icon", FactIcon(Guids.InspireCourageToggleAbility, empowered ? ModIcons.SongEmpowered : ModIcons.Song));`
3. В `SingingBlade/SingingBlade.csproj`: либо перечислить нужные `SingingBladeAssets` явно, либо удалить неиспользуемые PNG из `SingingBlade/Assets/` после подтверждения пользователя (проверить, что `BladeSong.png` остаётся на `AbilityGuid` и `SungThisRoundFlagGuid`, а `FlySword.png` — на `ReachForStars*`).

## Нюансы по архитектуре и выполнению
- **Взаимоисключение баффов не ломать:** `SongBuff` и `SongBuffEmpowered` задаются компонентами `AbilityAreaEffectBuff` в `BuildSongArea()` (`SingingBladeBlueprints.Song.cs`). Смена `m_Icon` на `SongBuffEmpowered` чисто визуальная и никак не затрагивает сохранения (имена блюпринтов `SingingBladeSongBuff` и `SingingBladeSongBuffEmpowered` менять нельзя).
- `ModIcons.Load()` уже кэширует спрайты по имени файла и безопасно откатывается на ванильную иконку при ошибке загрузки файла.
- Перед удалением каких-либо файлов из `SingingBlade/Assets/` желательно убедиться, что пользователь не хочет сохранить их как архив вне папки деплоя (например, перенести в `art_backup/` или удалить из репо).
