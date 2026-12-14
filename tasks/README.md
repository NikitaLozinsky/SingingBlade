# Система карточек задач (`tasks/`)

Каждая карточка в этом каталоге — отдельный Markdown-файл с одной самостоятельной задачей по развитию модификации **SingingBlade**.

## Как пользоваться
Чтобы запустить работу над задачей, достаточно написать ассистенту:
> *«Выполняем карточку 01 — Синхронизация описаний и README с новым лором»* (или просто указать номер/имя файла).

При выполнении карточки агент обязан:
1. Прочитать саму карточку и перечисленные в ней файлы проекта.
2. Выполнить все подзадачи, соблюдая архитектурные ограничения из раздела нюансов и `CLAUDE.md`.
3. Проверить сборку через `dotnet build SingingBlade.sln` (0 ошибок).
4. Отметить выполненные подзадачи `[x]` и обновить статус карточки на `Done` (или перенести остаток в новую карточку).

---

## Реестр карточек

| № | Файл | Название | Приоритет | Статус |
|---|---|---|---|---|
| 01 | [01-sync-descriptions-and-readme.md](01-sync-descriptions-and-readme.md) | Синхронизация описаний и README с новым лором | Высокий | Done |
| 02 | [02-bilingual-umm-ui.md](02-bilingual-umm-ui.md) | Двуязычный интерфейс окна настроек UMM | Средний | Done |
| 03 | [03-empowered-song-icon-and-assets-cleanup.md](03-empowered-song-icon-and-assets-cleanup.md) | Отдельная иконка для усиленной песни и очистка Assets | Высокий | Done |
| 04 | [04-custom-sword-item-icon.md](04-custom-sword-item-icon.md) | Собственная иконка для скимитара «Поющий клинок» | Средний | Done |
| 05 | [05-in-game-item-placement.md](05-in-game-item-placement.md) | Естественное получение клинка в мире игры (4-й акт) | Высокий | Done |
| 06 | [06-umm-settings-and-build-options.md](06-umm-settings-and-build-options.md) | Сохраняемые настройки мода в UMM (лучи и сложность песни) | Средний | Done |
| 07 | [07-reach-for-stars-visual-fx-and-combat-log.md](07-reach-for-stars-visual-fx-and-combat-log.md) | Визуальный FX для «Дотянуться до звёзд» и лог подавления грозы | Низкий | In Progress |
| 08 | [08-release-packaging-and-ci.md](08-release-packaging-and-ci.md) | Автоматическая сборка релизного архива `SingingBlade.zip` | Средний | Done |
| 09 | [09-prefab-diagnostics-and-faith-bearer-dump.md](09-prefab-diagnostics-and-faith-bearer-dump.md) | Диагностика префабов Faith Bearer (меч, ножны, шейдеры и оси) | Высокий | Done |
| 10 | [10-runtime-3d-mesh-and-material-injector.md](10-runtime-3d-mesh-and-material-injector.md) | Рантайм-инъектор 3D-моделей и тест на прокси из Sculta | Высокий | Done |
| 11 | [11-3d-model-creation-and-pbr-textures.md](11-3d-model-creation-and-pbr-textures.md) | Создание финальной 3D-модели и PBR-текстур по концепту | Средний | Done |
| 12 | [12-in-game-integration-vfx-and-sheath-tuning.md](12-in-game-integration-vfx-and-sheath-tuning.md) | Интеграция финальной модели в игру, подгонка VFX и релиз | Средний | Done |
| 13 | [13-two-handed-grip-ik-tuning.md](13-two-handed-grip-ik-tuning.md) | Поправка двуручного хвата (`IK_LeftHand` и поза левой руки) | Низкий | Todo |
| 14 | [14-planted-sword-ground-decor-and-aura.md](14-planted-sword-ground-decor-and-aura.md) | Декор основания воткнутого меча в Колифире (камни/аура, опционально) | Низкий | Done |
| 15 | [15-bad-luck-tavern-innkeeper-dialogue.md](15-bad-luck-tavern-innkeeper-dialogue.md) | Реплика о «Поющем клинке» у трактирщика в Нижнем городе | Средний | Done |
| 16 | [16-storyteller-irven-pov-lore-dialogue.md](16-storyteller-irven-pov-lore-dialogue.md) | История «Поющего клинка» от лица капитана Ирвен у Сказителя | Высокий | In Progress |
