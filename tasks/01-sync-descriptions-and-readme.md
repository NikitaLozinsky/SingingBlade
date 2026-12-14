# Карточка 01 — Синхронизация описаний и README с новым лором

- **Статус:** `Done`
- **Приоритет:** Высокий
- **Область:** Локализация и документация (`SingingBlade/Localization.json`, `README.md`)

## Проблема / Задача
Финальная история клинка (`SingingBlade.Item.FlavorText`) в `SingingBlade/Localization.json` уже обновлена под канон кицунэ-азаты из Элизиума и финал на острове в океане Ишиар, но смежные тексты остались от старых редакций:
1. В `SingingBlade.Item.Description` (`ruRU`) осталась опечатка (*«и воля хозяйки, та её часть, сияла ярче тысячи звёзд»* — пропущено слово перед *«сияла»*, плюс старая формулировка).
2. В `SingingBlade.Enchantment.Description` (`ruRU` и `enGB`) утверждается, что голос вплетён *«на палубе, где кончилось дыхание Ирвен»* (*«on the deck where Irven's breathing ended»*), тогда как по новой истории Ирвен умерла на берегу острова-свалки в Ишиаре, а сама исповедь вышита на ножнах.
3. В `README.md` в обоих языковых разделах история меча всё ещё отмечена как `*(Work in Progress)*` / `*(в процессе редактирования)*`.

## Что должно получиться в итоге
- Все внутриигровые описания (`Item.Description`, `Enchantment.Description`, при необходимости `ReachForStars.Description`) полностью согласованы с актуальным текстом `Item.FlavorText`, без опечаток и расхождений в лоре, на обоих языках (`ruRU` и `enGB`).
- В `README.md` убрана пометка о незавершённости истории (и в английском, и в русском блоках).
- `Localization.json` валиден по синтаксису и корректно собирается/деплоится.

## Подзадачи
- [x] Исправить опечатку и обновить художественную часть `SingingBlade.Item.Description` (`ruRU` и `enGB`), сохранив точную механическую суть и теги энциклопедии `{g|Encyclopedia:...}...{/g}`.
- [x] Обновить `SingingBlade.Enchantment.Description` (`ruRU` и `enGB`), убрав противоречие про «палубу, где кончилось дыхание Ирвен».
- [x] Проверить `SingingBlade.ReachForStars.Description` и `SingingBlade.Storm.Description` на отсутствие мелких нестыковок с новым каноном.
- [x] Обновить раздел про историю меча в `README.md` (убрать статус `Work in Progress` / `в процессе редактирования`).
- [x] Проверить сборку через `dotnet build SingingBlade.sln`.

## Как сделать
1. Открыть `SingingBlade/Localization.json` и проверить записи:
   - `SingingBlade.Item.Description`
   - `SingingBlade.Enchantment.Description`
   - `SingingBlade.ReachForStars.Description`
2. При правках сохранить существующие теги игры (`{g|Encyclopedia:Check}...{/g}`, `{g|Encyclopedia:Mobility}...{/g}`, `{g|Encyclopedia:DC}...{/g}`, `{g|Encyclopedia:Combat_Round}...{/g}`, `{g|Encyclopedia:Spell}...{/g}`), не нарушая JSON-экранирование и кодировку UTF-8.
3. Открыть `README.md` и обновить подраздел `2. In-Game Lore` / `2. История клинка`, кратко описав завершённую рамку истории (история Ирвен и онемевшей лисички-азаты из Элизиума, вышитая на ножнах).
4. Запустить `dotnet build SingingBlade.sln` и убедиться, что ошибок нет.

## Нюансы по архитектуре и выполнению
- `SingingBlade/Localization.json` читается собственным парсером `MiniJson.cs` (внутри `SingingBladeLocalization.GetStrings()`) — проверять валидность JSON после правки обязательно, так как в проекте намеренно не используется `Newtonsoft.Json`.
- Внутри строк `Localization.json` для форматирования в игре работают теги Unity TextMeshPro (`<b>...</b>`) и игровые теги `{g|...}...{/g}`, но **не** Markdown (`**...**`).
- Не изменять `Key` и `SimpleName` существующих записей, так как на них завязаны константы класса `L` в `SingingBladeLocalization.cs`.
