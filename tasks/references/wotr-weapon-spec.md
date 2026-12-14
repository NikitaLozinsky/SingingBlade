# Спецификация 3D-оружия WotR (по дампу Faith Bearer)

Снято из живой игры *Pathfinder: Wrath of the Righteous* (Unity `2020.3.48f1`) через `FaithBearerPrefabDump.txt`.

## 1. Система координат и габариты (локальные координаты Unity, метры)

| Параметр | Меч (`OHW_ScimitarHolySarenrae_Blade`) | Ножны (`OHW_ScimitarHolySarenrae_Scabbard`) |
|---|---|---|
| Ось длины (клинок) | **`+Y`** (от навершия `-0.127` к острию `+0.907`) | **`+Y`** (от устья `+0.139` к наконечнику `+0.920`) |
| Ось ширины / изгиба и крыльев | **`X`** (`-0.115 .. +0.120`, ширина `0.235 м`, изгиб клинка к **`-X`**) | **`X`** (`-0.111 .. +0.050`, ширина `0.161 м`) |
| Ось толщины (плоскость лезвия) | **`Z`** (`-0.026 .. +0.026`, толщина `0.052 м`) | **`Z`** (`-0.018 .. +0.018`, толщина `0.036 м`) |
| Пивот `(0, 0, 0)` | Центр хвата ладони на рукояти | Совпадает с пивотом меча (устье ножен начинается с `Y = +0.139`) |
| Общая длина | `1.033 м` | `0.781 м` |
| Вершины ванили | `1046` (1 subMesh) | `212` (1 subMesh) |

## 2. Иерархия и компоненты префаба
- **Корень меча (`OHW_ScimitarHolySarenrae`):** `EquipmentOffsets`, `WeaponEquipLinks` (`SheathModel = SCW_ScimitarHolySarenrae`), `WeaponParticlesSnapMap` (`DefaultTrailPrefab = Common00_WeaponTrail`).
- **Локаторы трейла и VFX (наследуются от клона автоматически):**
  - `Locator_WeaponTrail00_Start`: `(0, 0.149, 0)` → `Locator_WeaponTrail00_End`: `(0.011, 0.903, 0)`
  - `Locator_WeaponSurface_00..13`: идут вдоль дуги клинка от `Y = 0.878` до `Y = -0.098`.
  - `IK_LeftHand`: `(0, -0.101, 0)`

## 3. Шейдер и PBR-текстуры
- **Шейдер:** `Owlcat/Lit` (ключевые слова `DYNAMIC_FX`, `_MASKSMAP`, `_NORMALMAP`, `renderQueue = 2000`).
- **Слоты текстур:**
  - `_BaseMap` (и `_MainTex`) — Albedo (sRGB, PNG/DXT5)
  - `_BumpMap` — Tangent-space Normal Map (`_BumpScale = 1`, linear)
  - `_MasksMap` — Owlcat Mask Map (`_Roughness = 1`, `_Metallic = 1`, linear)
- **Замечание по ножнам:** у `SCW_ScimitarHolySarenrae` свой меш `OHW_ScimitarHolySarenrae_Scabbard`, но использует тот же шейдер `Owlcat/Lit` с теми же слотами `_BaseMap`, `_BumpMap`, `_MasksMap`.
