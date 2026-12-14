# Graph Report - SingingBlade  (2026-12-14)

## Corpus Check
- 0 files · ~0 words
- Verdict: corpus is large enough that graph structure adds value.

## Summary
- 524 nodes · 1577 edges · 18 communities (6 shown, 12 thin omitted)
- Extraction: 96% EXTRACTED · 4% INFERRED · 0% AMBIGUOUS · INFERRED: 69 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Community Hubs (Navigation)
- Community 0
- Community 1
- Community 2
- Community 3
- Community 4
- Community 5
- Community 6
- Community 8
- Community 9
- Community 12
- Community 13
- Community 15
- Community 16
- Community 17

## God Nodes (most connected - your core abstractions)
1. `SingingBladeBlueprints` - 62 edges
2. `ReachForStars` - 49 edges
3. `SingingBlade` - 28 edges
4. `SingingBladeDiagnostics` - 22 edges
5. `PlantedSwordShrine` - 21 edges
6. `ModModels` - 19 edges
7. `SingingBlade` - 17 edges
8. `AreaSubscriber` - 13 edges
9. `main()` - 12 edges
10. `Main` - 12 edges

## Surprising Connections (you probably didn't know these)
- `Settings` --references--> `WeaponModelVariant`  [EXTRACTED]
  SingingBlade/Settings.cs → SingingBlade/ModModels.cs
- `ReachForStars` --defines--> `HasSpellPending`  [EXTRACTED]
  SingingBlade/ReachForStars.Cast.cs → SingingBlade/ReachForStars.Delivery.cs
- `SingingBladeBlueprints` --defines--> `WeaponVisuals`  [EXTRACTED]
  SingingBlade/SingingBladeBlueprints.Dialog.cs → SingingBlade/SingingBladeBlueprints.Item.cs
- `Main` --references--> `Settings`  [EXTRACTED]
  SingingBlade/Main.cs → SingingBlade/Settings.cs
- `ReachForStars` --references--> `ReachForStarsCommands`  [EXTRACTED]
  SingingBlade/ReachForStars.Cast.cs → SingingBlade/ReachForStars.Subscribers.cs

## Import Cycles
- None detected.

## Communities (18 total, 12 thin omitted)

### Community 0 - "Community 0"
Cohesion: 0.07
Nodes (27): SingingBlade, SingingBlade, Singing Blade, Карточка 01 — Синхронизация описаний и README с новым лором, Карточка 02 — Двуязычный интерфейс окна настроек UMM, Карточка 03 — Отдельная иконка для усиленной песни и очистка Assets, Карточка 04 — Собственная иконка для скимитара «Поющий клинок», Карточка 05 — Естественное получение клинка в мире игры (4-й акт) (+19 more)

### Community 1 - "Community 1"
Cohesion: 0.06
Nodes (8): ReachForStars, HasSpellPending, ReachForStarsCommands, ReachForStarsDelivery, ReachForStarsGrant, ReachForStarsTurns, StartGameLoader_LoadPackTOC_Patch, UnitUseAbility_OnAction_Patch

### Community 2 - "Community 2"
Cohesion: 0.09
Nodes (6): ModModels, WeaponModelVariant, CustomA, CustomB, Vanilla, PlantedSwordShrine

### Community 3 - "Community 3"
Cohesion: 0.08
Nodes (22): build_inventory_icon(), build_volumetric_mesh_from_mask(), get_verts(), img_to_unity(), compute_distance_to_edge(), dilate_rgb(), export_obj(), extract_foreground_mask() (+14 more)

### Community 6 - "Community 6"
Cohesion: 0.19
Nodes (3): MiniJson, SingingBladeLocalization, LocalizationManager_LoadPack_Patch

### Community 8 - "Community 8"
Cohesion: 0.18
Nodes (4): Main, Verbose, Settings, SingingBladeGrant

## Knowledge Gaps
- **8 isolated node(s):** `Verbose`, `CustomA`, `CustomB`, `Vanilla`, `HasSpellPending` (+3 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 108 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **12 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SingingBladeBlueprints` connect `Community 15` to `Community 0`, `Community 2`, `Community 5`, `Community 7`, `Community 8`, `Community 10`, `Community 11`, `Community 13`, `Community 14`, `Community 16`, `Community 17`?**
  _High betweenness centrality (0.223) - this node is a cross-community bridge._
- **What connects `Verbose`, `CustomA`, `CustomB` to the rest of the system?**
  _8 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Community 0` be split into smaller, more focused modules?**
  _Cohesion score 0.06988795518207283 - nodes in this community are weakly interconnected._
- **Why does `Карточка 13 — Поправка двуручного хвата (`IK_LeftHand` и поза левой руки)` connect `Community 0` to `Community 3`?**
  _High betweenness centrality (0.130) - this node is a cross-community bridge._
- **Should `Community 1` be split into smaller, more focused modules?**
  _Cohesion score 0.057729138166894664 - nodes in this community are weakly interconnected._
- **Why does `ReachForStars` connect `Community 1` to `Community 0`, `Community 10`?**
  _High betweenness centrality (0.116) - this node is a cross-community bridge._
- **Should `Community 2` be split into smaller, more focused modules?**
  _Cohesion score 0.08521303258145363 - nodes in this community are weakly interconnected._