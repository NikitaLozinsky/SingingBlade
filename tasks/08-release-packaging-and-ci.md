# Карточка 08 — Автоматическая сборка релизного архива `SingingBlade.zip`

- **Статус:** `Done`
- **Приоритет:** Средний
- **Область:** Сборка и релиз (`Repository.json`, `SingingBlade/Info.json`, `SingingBlade/SingingBlade.csproj`, `.github/workflows/`)

## Проблема / Задача
В корне репозитория уже лежит `Repository.json`, настроенный на URL автообновления Unity Mod Manager:
`https://github.com/NikitaLozinsky/SingingBlade/releases/latest/download/SingingBlade.zip`
Однако сейчас в репозитории нет ни скрипта сборки чистого релизного архива (с вложенной папкой `SingingBlade/` внутри zip, только в Release-сборке, без `.pdb`, `0Harmony.dll` и лишних файлов), ни GitHub Actions workflow для автоматического выпуска релизов по тегу.

## Что должно получиться в итоге
- Локальный скрипт упаковки (или MSBuild target `-c Release`) И/ИЛИ GitHub Actions workflow, который при создании тега `v*` (например, `v0.0.2`) собирает проект и публикует GitHub Release с файлом `SingingBlade.zip`.
- Структура `SingingBlade.zip` строго соответствует требованиям Unity Mod Manager:
  ```text
  SingingBlade.zip
  └── SingingBlade/
      ├── SingingBlade.dll
      ├── Info.json
      ├── Localization.json
      └── Assets/
          └── *.png (только используемые иконки)
  ```
- Версии в `SingingBlade/Info.json` и `Repository.json` согласованы и задокументированы в чеклисте релиза.

## Подзадачи
- [x] Проверить, какие зависимости нельзя включать в `SingingBlade.zip` (UMM сам предоставляет `0Harmony.dll` и `UnityModManager.dll`, их не кладём в архив).
- [x] Сделать PowerShell-скрипт (например, `scripts/package-release.ps1`) или отдельный target в `.csproj` для сборки `Release` и упаковки чистого `SingingBlade.zip`.
- [x] Опционально: добавить `.github/workflows/release.yml` — *пропущено сознательно: на GitHub-раннере нет проприетарных DLL игры (`Assembly-CSharp.dll` и др.), поэтому сборка и упаковка выполняются локальным скриптом `scripts/package-release.ps1`*.
- [x] Обновить инструкции в `README.md` (если появится раздел про выпуск релизов / установку готового архива).

## Как сделать
1. Проверить содержимое `SingingBlade/bin/Release/` при сборке `dotnet build SingingBlade.sln -c Release` (убедиться, что `PackageReference` `Lib.Harmony` и `UnityModManager` не тащатся лишним мусором в выходной архив).
2. Написать скрипт `scripts/package-release.ps1`:
   - читает `Version` из `SingingBlade/Info.json` и проверяет совпадение с `Repository.json`;
   - собирает проект в `Release`;
   - копирует во временную папку `SingingBlade/` ровно: `SingingBlade.dll`, `Info.json`, `Localization.json` и нужные PNG из `SingingBlade/Assets/`;
   - упаковывает в `dist/SingingBlade.zip` через `Compress-Archive`.
3. Напомнить в скрипте/документации порядок выпуска релиза: обновить `Version` в `Info.json` и `Repository.json` → коммит/тег → запуск упаковки → загрузка `SingingBlade.zip` в GitHub Release.

## Нюансы по архитектуре и выполнению
- **Критично про GitHub Actions:** `SingingBlade.csproj` ссылается на 8 DLL игры из `$(WOTR_PATH)\Wrath_Data\Managed` (проприетарные сборки *Pathfinder: Wrath of the Righteous*, которых нет в публичном репозитории). Поэтому обычный GitHub-раннер **не сможет** выполнить `dotnet build` без этих сборок! Либо сборка и упаковка архива делаются **локальным скриптом** перед загрузкой в Release (`gh release create`), либо CI проверяет только структуру/валидность JSON. Это нужно явно учесть и не создавать сломанный CI-workflow.
- Не ломать существующий MSBuild target `DeployMod` в `SingingBlade.csproj`, который автоматически деплоит мод в `$(WOTR_PATH)\Mods\SingingBlade` при локальной сборке.
- Проверить совместимость `Info.json` (`"Id": "SingingBlade"`, `"EntryMethod": "SingingBlade.Main.Load"`) и `Repository.json` (`"DownloadUrl"`).
