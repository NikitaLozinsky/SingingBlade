# Карточка 09 — Диагностика префабов Faith Bearer (меч, ножны, шейдеры и оси)

- **Статус:** `Done`
- **Приоритет:** Высокий
- **Область:** Диагностика и реверс-инжиниринг ассетов (`SingingBlade/SingingBladeDiagnostics.cs`, `SingingBlade/Main.cs`)

## Проблема / Задача
Чтобы наша 3D-модель «Поющего клинка» и его ножен села в руку и на пояс персонажа в *Pathfinder: Wrath of the Righteous* без смещений, переворота, «розовых» материалов и сломанных эффектов зачарования (*Грохочущий взрыв*, *Оружие магуса*), нужно снять точные параметры с живого ванильного префаба *Faith Bearer* (`Guids.FaithBearerWeaponModel` и `Guids.FaithBearerWeaponSheathModel`) прямо внутри запущенной игры.

## Что должно получиться в итоге
- В окне UMM (или в `SingingBladeDiagnostics`) добавлена диагностическая кнопка/секция «Дамп префаба Faith Bearer».
- В `Player.log` (и/или отдельный текстовый отчёт) сняты и зафиксированы:
  - полная иерархия `Transform` и список компонентов на префабе меча и ножен (`EquipmentOffsets`, `WeaponEquipLinks`, `WeaponParticlesSnapMap`, `MeshFilter`, `MeshRenderer`, `LODGroup` и др.);
  - локальные габариты `Mesh.bounds` (центр, размер, направление лезвия вдоль осей X/Y/Z, положение рукояти относительно `(0,0,0)`);
  - точное имя шейдера Owlcat (`material.shader.name`), список всех текстурных и скалярных свойств материала (например, `_BaseMap`/`_MainTex`, `_BumpMap`, `_MasksMap`, `_Metallic`, `_Smoothness`);
  - наличие и структура `WeaponEquipLinks` (переопределяет ли он `m_WeaponSheathModelOverride` в `WeaponVisualParameters.CacheLinkedModels()`).

## Подзадачи
- [x] Добавить в `SingingBladeDiagnostics.cs` метод `DumpWeaponPrefab(string assetId, string label)`, рекурсивно выводящий дерево `GameObject`, компоненты, `Mesh.bounds`, число вершин/треугольников и параметры материалов/шейдера.
- [x] Добавить в окно UMM (`Main.cs`) кнопку вызова дампа для `FaithBearerWeaponModel` и `FaithBearerWeaponSheathModel`.
- [x] Запустить игру, снять дамп и сохранить полученные спецификации (оси, масштаб, слоты текстур шейдера Owlcat) в [wotr-weapon-spec.md](references/wotr-weapon-spec.md).
- [x] Проверить сборку `dotnet build SingingBlade.sln` (0 ошибок).

## Нюансы по архитектуре и выполнению
- **Критично из декомпила `WeaponVisualParameters.cs`:** `CacheLinkedModels()` сначала проверяет компонент `WeaponEquipLinks` на префабе `Model`, и только если его нет — читает `m_WeaponSheathModelOverride`. Если у *Faith Bearer* есть `WeaponEquipLinks`, его нужно учитывать при клонировании префаба в Карточке 10.
- Не расширять список `HintPath`-сборок без необходимости — все нужные типы (`MeshFilter`, `MeshRenderer`, `Material`, `Shader`, `ResourcesLibrary`) уже доступны.
