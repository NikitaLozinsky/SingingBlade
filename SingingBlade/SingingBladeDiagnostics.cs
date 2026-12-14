using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.DialogSystem.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.View.Equipment;
using Kingmaker.Visual.Particles;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SingingBlade
{
    // Диагностика состояния мода по кнопке в окне настроек UMM.
    //
    // Появилась потому, что переключатель «Дотянуться до звёзд» не доехал до панели
    // способностей, при этом в логах не было НИ ОДНОГО исключения нашего мода —
    // то есть цепочка выдачи рвалась молча. Именно этот отчёт и показал, что
    // блюпринты зарегистрированы и оба компонента на зачаровании есть, а до
    // персонажа не доезжает ничего: после этого штатная цепочка блюпринтов была
    // заменена на прямую выдачу из кода (ReachForStarsGrant).
    internal static class SingingBladeDiagnostics
    {
        // Отчёт показывается в окне UMM и ДУБЛИРУЕТСЯ в лог: раньше он жил только в окне,
        // и когда игрок присылал логи, в них не было ни строчки из того, что он видел.
        public static string Report()
        {
            var report = BuildReport();
            Main.Log(Ui("Диагностика:\n", "Diagnostics:\n") + report);
            return report;
        }

        // Карточка 09: снимает полную спецификацию ванильных префабов Faith Bearer
        // (иерархия, оси/габариты меша, EquipmentOffsets, WeaponEquipLinks,
        // WeaponParticlesSnapMap, шейдер Owlcat и все текстурные слоты материала).
        // Сохраняет отчёт в FaithBearerPrefabDump.txt рядом с SingingBlade.dll и
        // дублирует в Player.log.
        public static string DumpFaithBearerPrefabs()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== SingingBlade: Faith Bearer Prefab Dump ===");
            sb.AppendLine("Unity: " + Application.unityVersion);
            sb.AppendLine();

            var weaponPrefab = DumpWeaponPrefab(sb, Guids.FaithBearerWeaponModel, "FaithBearerWeaponModel");
            DumpWeaponPrefab(sb, Guids.FaithBearerWeaponSheathModel, "FaithBearerWeaponSheathModel");

            if (weaponPrefab != null)
            {
                var links = weaponPrefab.GetComponent<WeaponEquipLinks>();
                if (links != null)
                {
                    if (links.SheathModel != null)
                    {
                        sb.AppendLine("--- Linked WeaponEquipLinks.SheathModel ---");
                        DumpGameObject(sb, links.SheathModel);
                    }
                    if (links.BeltModel != null)
                    {
                        sb.AppendLine("--- Linked WeaponEquipLinks.BeltModel ---");
                        DumpGameObject(sb, links.BeltModel);
                    }
                }
            }

            var text = sb.ToString();
            Main.Log(text);

            string dumpPath = null;
            try
            {
                var dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? ".";
                dumpPath = Path.Combine(dir, "FaithBearerPrefabDump.txt");
                File.WriteAllText(dumpPath, text, Encoding.UTF8);
            }
            catch (Exception e)
            {
                Main.LogError("DumpFaithBearerPrefabs.WriteAllText", e);
                dumpPath = null;
            }

            return dumpPath != null
                ? Ui(
                    "Дамп префабов Faith Bearer сохранён в:\n" + dumpPath + "\n(и продублирован в Player.log)",
                    "Faith Bearer prefab dump saved to:\n" + dumpPath + "\n(also written to Player.log)")
                : Ui(
                    "Дамп префабов Faith Bearer записан в Player.log (не удалось сохранить файл).",
                    "Faith Bearer prefab dump written to Player.log (file write failed).");
        }

        // Карточка 05: снимает точную точку в мире игры (текущая BlueprintArea /
        // BlueprintAreaPart, глава, загруженные Unity-сцены, координаты и поворот ГГ,
        // ближайшие интерактивные объекты и NPC в радиусе 25 м), чтобы точно разместить
        // меч или сюжетный триггер-диалог в выбранном игроком месте.
        public static string DumpCurrentLocation()
        {
            if (Game.Instance?.Player == null || Game.Instance.Player.MainCharacter.Value == null)
            {
                return Ui(
                    "Нет активной игровой сессии — загрузите сохранение и подойдите к нужному месту.",
                    "No active game session — load a save and walk to the desired spot first.");
            }

            var sb = new StringBuilder();
            var area = Game.Instance.CurrentlyLoadedArea;
            var areaPart = Game.Instance.CurrentlyLoadedAreaPart;
            var mc = Game.Instance.Player.MainCharacter.Value;
            var pos = mc.Position;

            sb.AppendLine("=== SingingBlade: Current Location & Spot Dump ===");
            sb.AppendLine("Timestamp: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            sb.AppendLine("Chapter: " + Game.Instance.Player.Chapter);
            sb.AppendLine($"Area: {(area != null ? area.name : "<null>")} | Guid={(area != null ? area.AssetGuid.ToString() : "<null>")} | DisplayName='{(area != null ? (string)area.AreaName : "")}'");
            sb.AppendLine($"AreaPart: {(areaPart != null ? areaPart.name : "<null>")} | Guid={(areaPart != null ? areaPart.AssetGuid.ToString() : "<null>")}");

            var sceneNames = new System.Collections.Generic.List<string>();
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var sc = SceneManager.GetSceneAt(i);
                sceneNames.Add($"{sc.name} (loaded={sc.isLoaded})");
            }
            sb.AppendLine("Scenes: " + string.Join(", ", sceneNames));
            sb.AppendLine($"MainCharacter: '{mc.CharacterName}' | Position={Fmt(pos)} | Orientation={mc.Orientation.ToString("0.00", CultureInfo.InvariantCulture)} deg");

            sb.AppendLine();
            sb.AppendLine("--- Nearby MapObjects (<= 25m) ---");
            if (Game.Instance.State?.MapObjects != null)
            {
                var nearbyObjects = Game.Instance.State.MapObjects
                    .Where(mo => mo != null)
                    .Select(mo => new { Obj = mo, Dist = Vector3.Distance(pos, mo.Position) })
                    .Where(x => x.Dist <= 25f)
                    .OrderBy(x => x.Dist)
                    .Take(35);

                foreach (var item in nearbyObjects)
                {
                    var mo = item.Obj;
                    var viewName = mo.View != null ? mo.View.name : "<no-view>";
                    var interactions = mo.Interactions != null && mo.Interactions.Count > 0
                        ? string.Join(", ", mo.Interactions.Select(ip => ip.GetType().Name))
                        : "none";
                    sb.AppendLine(string.Format(
                        CultureInfo.InvariantCulture,
                        "  [{0:0.0}m] view='{1}' | uid={2} | pos={3} | interactions=[{4}]",
                        item.Dist, viewName, mo.UniqueId, Fmt(mo.Position), interactions));
                }
            }

            sb.AppendLine();
            sb.AppendLine("--- Nearby Units / NPCs (<= 25m) ---");
            if (Game.Instance.State?.Units != null)
            {
                var nearbyUnits = Game.Instance.State.Units
                    .Where(u => u != null && u != mc)
                    .Select(u => new { Unit = u, Dist = Vector3.Distance(pos, u.Position) })
                    .Where(x => x.Dist <= 25f)
                    .OrderBy(x => x.Dist)
                    .Take(25);

                foreach (var item in nearbyUnits)
                {
                    var u = item.Unit;
                    sb.AppendLine(string.Format(
                        CultureInfo.InvariantCulture,
                        "  [{0:0.0}m] '{1}' | bp={2} ({3}) | uid={4} | pos={5}",
                        item.Dist, u.CharacterName, u.Blueprint?.name ?? "<null>",
                        u.Blueprint != null ? u.Blueprint.AssetGuid.ToString() : "<null>",
                        u.UniqueId, Fmt(u.Position)));
                }
            }

            var text = sb.ToString();
            Main.Log(text);

            string dumpPath = null;
            try
            {
                var dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? ".";
                dumpPath = Path.Combine(dir, "LocationSpotDump.txt");
                File.WriteAllText(dumpPath, text, Encoding.UTF8);
            }
            catch (Exception e)
            {
                Main.LogError("DumpCurrentLocation.WriteAllText", e);
                dumpPath = null;
            }

            var areaLabel = area != null ? area.name : "<unknown>";
            return dumpPath != null
                ? Ui(
                    $"Локация записана: {areaLabel}, pos={Fmt(pos)}\nФайл: {dumpPath}",
                    $"Location dumped: {areaLabel}, pos={Fmt(pos)}\nFile: {dumpPath}")
                : Ui(
                    $"Локация записана в Player.log: {areaLabel}, pos={Fmt(pos)}",
                    $"Location dumped to Player.log: {areaLabel}, pos={Fmt(pos)}");
        }

        private static GameObject DumpWeaponPrefab(StringBuilder sb, string assetId, string label)
        {
            sb.AppendLine("============================================================");
            sb.AppendLine($"PREFAB: {label} (AssetId={assetId})");
            sb.AppendLine("============================================================");

            GameObject prefab = null;
            try
            {
                prefab = ResourcesLibrary.TryGetResource<GameObject>(assetId, ignorePreloadWarning: true);
            }
            catch (Exception e)
            {
                sb.AppendLine("ERROR loading prefab: " + e);
                sb.AppendLine();
                return null;
            }

            if (prefab == null)
            {
                sb.AppendLine("NOT FOUND (TryGetResource returned null)");
                sb.AppendLine();
                return null;
            }

            DumpGameObject(sb, prefab);
            sb.AppendLine();
            return prefab;
        }

        private static void DumpGameObject(StringBuilder sb, GameObject root)
        {
            DumpTransformRecursive(sb, root.transform, 0);
        }

        private static void DumpTransformRecursive(StringBuilder sb, Transform t, int depth)
        {
            var indent = new string(' ', depth * 2);
            sb.AppendLine($"{indent}[GO] {t.name} (active={t.gameObject.activeSelf}, layer={t.gameObject.layer}:{LayerMask.LayerToName(t.gameObject.layer)})");
            sb.AppendLine($"{indent}  pos={Fmt(t.localPosition)} rot={Fmt(t.localEulerAngles)} scale={Fmt(t.localScale)}");

            var components = t.GetComponents<Component>();
            var compNames = components.Select(c => c == null ? "<null>" : c.GetType().Name);
            sb.AppendLine($"{indent}  components: {string.Join(", ", compNames)}");

            foreach (var comp in components)
            {
                if (comp == null) continue;

                if (comp is EquipmentOffsets offsets)
                {
                    DumpEquipmentOffsets(sb, offsets, indent + "  ");
                }
                else if (comp is WeaponEquipLinks links)
                {
                    sb.AppendLine($"{indent}  WeaponEquipLinks: SheathModel={(links.SheathModel ? links.SheathModel.name : "null")}, BeltModel={(links.BeltModel ? links.BeltModel.name : "null")}");
                }
                else if (comp is WeaponParticlesSnapMap snap)
                {
                    sb.AppendLine($"{indent}  WeaponParticlesSnapMap: Slot={snap.Slot}, DefaultTrailPrefab={(snap.DefaultTrailPrefab ? snap.DefaultTrailPrefab.name : "null")}, Alignment={snap.Alignment}");
                    if (snap.TrailBones != null)
                    {
                        for (var i = 0; i < snap.TrailBones.Count; i++)
                        {
                            var pair = snap.TrailBones[i];
                            sb.AppendLine($"{indent}    TrailBone[{i}]: Start='{pair?.Start?.Name}', End='{pair?.End?.Name}'");
                        }
                    }
                }
                else if (comp is MeshFilter mf)
                {
                    DumpMesh(sb, mf.sharedMesh, indent + "  ");
                }
                else if (comp is SkinnedMeshRenderer smr)
                {
                    DumpMesh(sb, smr.sharedMesh, indent + "  ");
                    DumpRenderer(sb, smr, indent + "  ");
                }
                else if (comp is MeshRenderer mr)
                {
                    DumpRenderer(sb, mr, indent + "  ");
                }
            }

            for (var i = 0; i < t.childCount; i++)
            {
                DumpTransformRecursive(sb, t.GetChild(i), depth + 1);
            }
        }

        private static void DumpEquipmentOffsets(StringBuilder sb, EquipmentOffsets offsets, string indent)
        {
            sb.AppendLine($"{indent}EquipmentOffsets: BackpackOffsets={offsets.BackpackOffsets}, JointsParent={(offsets.JointsParent ? offsets.JointsParent.name : "null")}");
            AppendOffset(sb, indent + "  ", "m_MainHand", offsets.m_MainHand);
            AppendOffset(sb, indent + "  ", "m_OffHand", offsets.m_OffHand);
            AppendOffset(sb, indent + "  ", "m_DollRoomMainHand", offsets.m_DollRoomMainHand);
            AppendOffset(sb, indent + "  ", "m_DollRoomOffHand", offsets.m_DollRoomOffHand);
            if (offsets.m_SlotOffsets != null)
            {
                for (var i = 0; i < offsets.m_SlotOffsets.Length; i++)
                {
                    var slot = offsets.m_SlotOffsets[i];
                    if (slot == null) continue;
                    if (slot.Position == Vector3.zero && slot.Rotation == Vector3.zero) continue;
                    AppendOffset(sb, indent + "  ", $"m_SlotOffsets[{i}]", slot);
                }
            }
        }

        private static void AppendOffset(StringBuilder sb, string indent, string name, EquipmentOffsets.Offsets o)
        {
            if (o == null) return;
            sb.AppendLine($"{indent}{name}: pos={Fmt(o.Position)} rot={Fmt(o.Rotation)}");
        }

        private static void DumpMesh(StringBuilder sb, Mesh mesh, string indent)
        {
            if (mesh == null)
            {
                sb.AppendLine($"{indent}Mesh: <null>");
                return;
            }

            var b = mesh.bounds;
            var tris = mesh.isReadable ? (mesh.triangles.Length / 3).ToString(CultureInfo.InvariantCulture) : "non-readable";
            var hasNormals = mesh.isReadable ? (mesh.normals != null && mesh.normals.Length > 0).ToString() : "?";
            var hasTangents = mesh.isReadable ? (mesh.tangents != null && mesh.tangents.Length > 0).ToString() : "?";
            var hasUv = mesh.isReadable ? (mesh.uv != null && mesh.uv.Length > 0).ToString() : "?";
            sb.AppendLine($"{indent}Mesh '{mesh.name}': verts={mesh.vertexCount}, tris={tris}, subMeshes={mesh.subMeshCount}, readable={mesh.isReadable}, normals={hasNormals}, tangents={hasTangents}, uv={hasUv}");
            sb.AppendLine($"{indent}  bounds.min={Fmt(b.min)} bounds.max={Fmt(b.max)}");
            sb.AppendLine($"{indent}  bounds.center={Fmt(b.center)} bounds.size={Fmt(b.size)}");
        }

        private static void DumpRenderer(StringBuilder sb, Renderer renderer, string indent)
        {
            sb.AppendLine($"{indent}Renderer ({renderer.GetType().Name}): shadowCasting={renderer.shadowCastingMode}, receiveShadows={renderer.receiveShadows}");
            var mats = renderer.sharedMaterials;
            if (mats == null) return;

            for (var m = 0; m < mats.Length; m++)
            {
                var mat = mats[m];
                if (mat == null)
                {
                    sb.AppendLine($"{indent}  Material[{m}]: <null>");
                    continue;
                }

                var shader = mat.shader;
                var keywords = mat.shaderKeywords != null ? string.Join(", ", mat.shaderKeywords) : "";
                sb.AppendLine($"{indent}  Material[{m}] '{mat.name}': shader='{(shader ? shader.name : "<null>")}', renderQueue={mat.renderQueue}, keywords=[{keywords}]");

                if (shader == null) continue;
                var propCount = shader.GetPropertyCount();
                for (var p = 0; p < propCount; p++)
                {
                    var propName = shader.GetPropertyName(p);
                    var propType = shader.GetPropertyType(p);
                    switch (propType)
                    {
                        case ShaderPropertyType.Texture:
                            var tex = mat.GetTexture(propName);
                            if (tex != null)
                            {
                                var t2d = tex as Texture2D;
                                var extra = t2d != null ? $" ({t2d.width}x{t2d.height}, fmt={t2d.format}, mips={t2d.mipmapCount})" : $" ({tex.GetType().Name})";
                                sb.AppendLine($"{indent}    [Tex]   {propName} = '{tex.name}'{extra}");
                            }
                            else
                            {
                                sb.AppendLine($"{indent}    [Tex]   {propName} = <null>");
                            }
                            break;
                        case ShaderPropertyType.Color:
                            var c = mat.GetColor(propName);
                            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0}    [Color] {1} = ({2:0.###}, {3:0.###}, {4:0.###}, {5:0.###})", indent, propName, c.r, c.g, c.b, c.a));
                            break;
                        case ShaderPropertyType.Float:
                        case ShaderPropertyType.Range:
                            var f = mat.GetFloat(propName);
                            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0}    [Float] {1} = {2:0.###}", indent, propName, f));
                            break;
                        case ShaderPropertyType.Vector:
                            var v = mat.GetVector(propName);
                            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0}    [Vec]   {1} = ({2:0.###}, {3:0.###}, {4:0.###}, {5:0.###})", indent, propName, v.x, v.y, v.z, v.w));
                            break;
                    }
                }
            }
        }

        private static string Fmt(Vector3 v)
        {
            return string.Format(CultureInfo.InvariantCulture, "({0:0.####}, {1:0.####}, {2:0.####})", v.x, v.y, v.z);
        }

        private static string BuildReport()
        {
            if (Game.Instance?.Player == null)
            {
                return Ui(
                    "Нет активной игровой сессии — загрузите сохранение.",
                    "No active game session — load a save first.");
            }

            // Заодно приводим факт-переключатель в соответствие с экипировкой: если
            // DLL обновили посреди сессии, событие смены экипировки уже не придёт,
            // а перезагружать игру ради этого незачем.
            ReachForStars.RefreshParty();

            var sb = new StringBuilder();
            sb.AppendLine(Ui(
                "(выданные факты синхронизированы с экипировкой)",
                "(granted facts synchronized with equipment)"));
            sb.AppendLine(Ui(
                $"Настройки: AllowAnyRaySpell={Main.Settings?.AllowAnyRaySpell == true}, SongMobilityDC={Main.Settings?.GetClampedSongMobilityDC() ?? Settings.DefaultSongMobilityDC}, Verbose={Main.Verbose}",
                $"Settings: AllowAnyRaySpell={Main.Settings?.AllowAnyRaySpell == true}, SongMobilityDC={Main.Settings?.GetClampedSongMobilityDC() ?? Settings.DefaultSongMobilityDC}, Verbose={Main.Verbose}"));
            sb.AppendLine();

            // 1. Зарегистрированы ли блюпринты вообще.
            //
            // Строка со СПОСОБНОСТЬЮ тут появилась не сразу — и зря: ровно её блюпринт
            // однажды забыли зарегистрировать в SingingBladeBlueprints.Create(), выдача
            // молча не состоялась, а отчёт об этом не говорил ничего.
            sb.AppendLine(Ui("Блюпринты:", "Blueprints:"));
            sb.AppendLine(Ui("  предмет: ", "  item: ") + Found<BlueprintItemWeapon>(Guids.ItemGuid));
            sb.AppendLine(Ui("  способность (резерв Магуса): ", "  ability (Arcane Pool): ") + Found<BlueprintAbility>(Guids.ReachForStarsAbilityGuid));
            sb.AppendLine(Ui("  способность (резерв Наследника): ", "  ability (Eldritch Pool): ") + Found<BlueprintAbility>(Guids.ReachForStarsAbilityEldritchGuid));
            sb.AppendLine(Ui("  бафф режима: ", "  mode buff: ") + Found<BlueprintBuff>(Guids.ReachForStarsBuffGuid));
            sb.AppendLine(Ui("  бафф ауреоли: ", "  aureole buff: ") + Found<BlueprintBuff>(Guids.SongAureoleGuid));
            sb.AppendLine(Ui("  бафф растяжки досягаемости: ", "  reach stretch buff: ") + Found<BlueprintBuff>(Guids.ReachStretchBuffGuid));

            // Самопроверка ровно на ту поломку, из-за которой игра не сохранялась:
            // безымянный компонент блюпринта роняет сериализацию факта
            // (EntityFact.ComponentsDictionary строит словарь по component.name).
            // Снаружи это выглядит как окно SAVINGERROR без объяснений, поэтому пусть
            // будет видно кнопкой.
            sb.AppendLine("  " + CheckComponentNames());
            sb.AppendLine(Ui("  зачарование «Гроза Элизиума»: ", "  Storm of Elysium enchantment: ") + Found<BlueprintWeaponEnchantment>(Guids.StormEnchantmentGuid));
            sb.AppendLine(Ui("  фича грозы (носитель): ", "  storm feature (wielder): ") + Found<BlueprintFeature>(Guids.StormFeatureGuid));
            sb.AppendLine(Ui("  фича грозы (дракон): ", "  storm feature (dragon): ") + Found<BlueprintFeature>(Guids.StormPetFeatureGuid));

            // Статус сцен мира, диалогов и FX (Карточки 05, 07, 14, 15, 16)
            sb.AppendLine();
            sb.AppendLine(Ui("Мир, диалоги и FX:", "World, dialogues & FX:"));
            sb.AppendLine(Ui("  святилище в Колифире: ", "  Colyphyr shrine: ") + PlantedSwordShrine.GetDiagnosticStatus());
            sb.AppendLine(Ui("  трактирщик Бургаз (хук): ", "  Burgaz innkeeper hook: ") + YesNo(HasInjectedAnswer(Guids.BadLuckInnkeeperMainAnswersList, Guids.InnkeeperAnswerAskRumorGuid)));
            sb.AppendLine(Ui("  Сказитель (хук реликвий): ", "  Storyteller relics hook: ") + YesNo(HasInjectedAnswer(Guids.StorytellerRelicsAnswersList, Guids.StorytellerAnswerShowBladeGuid)));
            var reachBuff = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(Guids.ReachForStarsBuffGuid);
            var hasCustomVfx = reachBuff?.ComponentsArray != null
                && reachBuff.ComponentsArray.Any(c => c is ReachForStarsBladeVfxComponent);
            sb.AppendLine(Ui("  FX клинка «Дотянуться до звёзд»: ", "  Reach for the Stars blade FX: ")
                + (hasCustomVfx ? Ui("уникальное звёздное созвездие (StarlightBladeVfx)", "custom constellation VFX (StarlightBladeVfx)") : Ui("НЕТ", "NONE")));
            sb.AppendLine();
            sb.AppendLine(SingingBladeTelemetry.BuildMetricsSummary());

            // 2. Кто держит клинок. Ищем по всей партии, а не только у ГГ —
            // предмет мог перекочевать к компаньону.
            var itemBlueprint = ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(Guids.ItemGuid);
            UnitEntityData wielder = null;
            foreach (var unit in Game.Instance.Player.Party)
            {
                var hands = unit.Body?.PrimaryHand?.MaybeWeapon;
                var offHand = unit.Body?.SecondaryHand?.MaybeWeapon;
                if ((hands != null && hands.Blueprint == itemBlueprint) ||
                    (offHand != null && offHand.Blueprint == itemBlueprint))
                {
                    wielder = unit;
                    break;
                }
            }

            sb.AppendLine();
            if (wielder == null)
            {
                var inInventory = Game.Instance.Player.Party.Any(
                    u => u.Inventory.Contains(Reflect.Ref<BlueprintItemReference>(Guids.ItemGuid)));
                sb.AppendLine(inInventory
                    ? Ui(
                        "Клинок есть в инвентаре, но НИ У КОГО НЕ В РУКАХ — экипируйте его.",
                        "The blade is in inventory, but NOBODY HAS IT EQUIPPED — equip it first.")
                    : Ui(
                        "Клинка нет ни у кого в партии — выдайте его кнопкой выше.",
                        "Nobody in the party has the blade — grant it using the button above."));
                return sb.ToString();
            }

            sb.AppendLine(Ui("Клинок в руках у: ", "Wielded by: ") + wielder.CharacterName);

            // 3. Доехало ли до носителя то, что должно — в ТЕКУЩЕМ режиме.
            //
            // Печатаем ОБА варианта способности: так видно и то, что выдалось, и то, что
            // осталось от прошлой сборки, если резерв персонажа определился иначе.
            var abilityMagus = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(Guids.ReachForStarsAbilityGuid);
            var abilityEldritch = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(Guids.ReachForStarsAbilityEldritchGuid);
            sb.AppendLine(Ui("  способность (вариант Магуса): ", "  ability (Magus variant): ") + AbilityState(wielder, abilityMagus));
            sb.AppendLine(Ui("  способность (вариант Наследника): ", "  ability (Eldritch Scion variant): ") + AbilityState(wielder, abilityEldritch));

            // Какой вариант положен, решает резерв. Метод AppendResource был написан ровно
            // для этого, но в отчёт так и не попал — выбор варианта снаружи было не проверить.
            sb.AppendLine(Ui("Мистический резерв:", "Arcane Pool:"));
            AppendResource(sb, wielder, Guids.ArcanePoolResource, Ui("резерв Магуса", "Arcane Pool (Magus)"));
            AppendResource(sb, wielder, Guids.EldritchPoolResource, Ui("резерв Наследника", "Eldritch Pool (Eldritch Scion)"));

            var inAbilityList = wielder.Descriptor.Abilities?.Enumerable
                ?.Any(a => a.Blueprint == abilityMagus || a.Blueprint == abilityEldritch) == true;
            sb.AppendLine(Ui("  способность в списке способностей: ", "  ability in abilities list: ") + YesNo(inAbilityList));

            // «Гроза Элизиума»: фича носителя выдаётся из кода, а фича дракона — уже
            // компонентом AddFeatureToPet из неё. Печатаем обе, иначе разорванную цепочку
            // "фича есть, а у Айву нет" снаружи не увидеть никак.
            var stormFeature = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Guids.StormFeatureGuid);
            sb.AppendLine(Ui("  фича «Грозы Элизиума»: ", "  Storm of Elysium feature: ") +
                          YesNo(stormFeature != null && wielder.Descriptor.HasFact(stormFeature)));

            var stormPetFeature = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Guids.StormPetFeatureGuid);
            foreach (var pet in wielder.Pets)
            {
                var petUnit = pet.Entity;
                if (petUnit == null) continue;
                sb.AppendLine(Ui("    питомец ", "    pet ") + petUnit.CharacterName +
                              Ui(": фича грозы — ", ": storm feature — ") +
                              YesNo(stormPetFeature != null && petUnit.Descriptor.HasFact(stormPetFeature)));
            }

            // 4. Зачарования на самом клинке — если нашего тут нет, вопрос к предмету.
            var weapon = wielder.Body?.PrimaryHand?.MaybeWeapon;
            if (weapon != null && weapon.Blueprint != itemBlueprint)
            {
                weapon = wielder.Body?.SecondaryHand?.MaybeWeapon;
            }
            sb.AppendLine();
            sb.AppendLine(Ui("Зачарования на клинке:", "Weapon enchantments:"));
            if (weapon?.Enchantments != null)
            {
                foreach (var ench in weapon.Enchantments)
                {
                    sb.AppendLine("  " + ench.Blueprint.name +
                                  Ui(" (компонентов: ", " (components: ") + ench.Blueprint.ComponentsArray.Length + ")");
                }
            }

            // 5. Состояние песни — чтобы отличить "режим не включается" от
            // "песнь не звучит".
            sb.AppendLine();
            sb.AppendLine(Ui("Песнь сейчас звучит на носителе: ", "Song active on wielder: ") + YesNo(HasBuff(wielder, Guids.SongAureoleGuid)));
            sb.AppendLine(Ui("Режим «Дотянуться до звёзд» активен: ", "Reach for the Stars active: ") + YesNo(ReachForStars.IsModeActive(wielder)));

            // 6. Наши баффы с остатком времени. Нужно для разбора случая "крит был,
            // а песня не продлилась": единственное, что может не дать песне зазвучать
            // при успешной проверке навыка, — маркер "уже спели в этом раунде"
            // (SungThisRoundFlag). Если после неудавшегося продления он всё ещё висит,
            // значит гейт держится дольше, чем должен, и чинить надо именно его.
            sb.AppendLine();
            sb.AppendLine(Ui("Наши баффы на носителе (осталось, сек):", "Mod buffs on wielder (time left, sec):"));
            AppendBuff(sb, wielder, Guids.SungThisRoundFlagGuid, Ui("маркер 'уже спели в этом раунде'", "flag 'already sung this round'"));
            AppendBuff(sb, wielder, Guids.SongBuffGuid, Ui("Песнь клинка", "Blade's Song"));
            AppendBuff(sb, wielder, Guids.SongBuffEmpoweredGuid, Ui("Песнь клинка (усиленная)", "Blade's Song (Empowered)"));
            AppendBuff(sb, wielder, Guids.SongAureoleGuid, Ui("ауреоль", "aureole"));
            AppendBuff(sb, wielder, Guids.ReachForStarsBuffGuid, Ui("режим «Дотянуться до звёзд»", "Reach for the Stars mode"));
            AppendBuff(sb, wielder, Guids.ReachStretchBuffGuid, Ui("растяжка досягаемости", "reach stretch"));

            // Досягаемость клинка — ГЛАВНЫЙ признак того, работает ли дистанционный удар.
            // Весь режим держится на одном бонусе к стату Reach, и когда компонент этого
            // бонуса однажды забыли положить в бафф, снаружи это выглядело как "способность
            // тратится, а поведение обычное" — по этим двум числам было бы видно сразу.
            // Движок считает так: AttackRange оружия = базовая дальность + max(Reach - 5, 0).
            sb.AppendLine();
            var reach = wielder.Stats?.GetStat(StatType.Reach)?.ModifiedValue ?? 0;
            sb.AppendLine(Ui(
                "Досягаемость: стат Reach = " + reach +
                " (у среднего существа без бонусов 5), дальность удара клинком = " +
                (weapon != null ? weapon.AttackRange.Value + " футов" : "клинок не найден"),
                "Reach: Reach stat = " + reach +
                " (Medium creature base is 5), blade AttackRange = " +
                (weapon != null ? weapon.AttackRange.Value + " ft" : "weapon not found")));

            return sb.ToString();
        }

        // Проверяет, что у всех компонентов всех блюпринтов мода задано имя.
        //
        // Имя компонента — это ключ, по которому игра сохраняет данные факта
        // (EntityFact.ComponentsDictionary). Пустое имя = исключение при сохранении и
        // окно SAVINGERROR. Имена раздаёт SingingBladeBlueprints.NameElements, а эта
        // строка подтверждает, что раздача действительно случилась.
        private static string CheckComponentNames()
        {
            var guids = new[]
            {
                Guids.ItemGuid, Guids.EnchantmentGuid, Guids.StormEnchantmentGuid,
                Guids.AbilityGuid, Guids.ReachForStarsAbilityGuid, Guids.ReachForStarsAbilityEldritchGuid,
                Guids.SongBuffGuid, Guids.SongBuffEmpoweredGuid, Guids.SongAureoleGuid,
                Guids.SungThisRoundFlagGuid, Guids.ReachForStarsBuffGuid, Guids.ReachStretchBuffGuid,
                Guids.SongAreaGuid, Guids.StormFeatureGuid, Guids.StormPetFeatureGuid
            };

            var checkedComponents = 0;
            var unnamed = 0;
            var missing = 0;

            foreach (var guid in guids)
            {
                var blueprint = ResourcesLibrary.TryGetBlueprint<BlueprintScriptableObject>(guid);
                if (blueprint == null) { missing++; continue; }

                foreach (var component in blueprint.ComponentsArray ?? new BlueprintComponent[0])
                {
                    if (component == null) continue;
                    checkedComponents++;
                    if (string.IsNullOrEmpty(component.name)) unnamed++;
                }
            }

            if (missing > 0)
                return Ui(
                    "имена компонентов: не найдено блюпринтов — " + missing + " (мод собрался не полностью)",
                    "component names: missing blueprints — " + missing + " (mod initialized partially)");

            return unnamed == 0
                ? Ui(
                    "имена компонентов: в порядке (проверено " + checkedComponents + ")",
                    "component names: OK (checked " + checkedComponents + ")")
                : Ui(
                    "имена компонентов: БЕЗ ИМЕНИ " + unnamed + " из " + checkedComponents + " — игра НЕ СОХРАНИТСЯ, см. NameElements",
                    "component names: UNNAMED " + unnamed + " of " + checkedComponents + " — saving WILL FAIL, check NameElements");
        }

        // Есть ли у персонажа такой резерв и сколько в нём очков.
        //
        // Отличать "резерва нет вовсе" от "резерв пуст" важно: в первом случае способность
        // просто не тот вариант (у Наследника свой блюпринт резерва), во втором — всё верно,
        // надо отдохнуть. Снаружи оба случая выглядят одинаково: счётчик 0 и "нет ресурсов".
        private static void AppendResource(StringBuilder sb, UnitEntityData unit, string guid, string label)
        {
            var resource = ResourcesLibrary.TryGetBlueprint<BlueprintAbilityResource>(guid);
            if (resource == null)
            {
                sb.AppendLine("  " + label + Ui(": блюпринт ресурса не найден", ": resource blueprint not found"));
                return;
            }

            var has = false;
            foreach (var owned in unit.Descriptor.Resources)
            {
                if (owned == resource) { has = true; break; }
            }

            sb.AppendLine("  " + label + ": " +
                          (has
                              ? Ui("есть, очков ", "present, points ") + unit.Descriptor.Resources.GetResourceAmount(resource)
                              : Ui("нет", "none")));
        }

        private static void AppendBuff(StringBuilder sb, UnitEntityData unit, string guid, string label)
        {
            var blueprint = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(guid);
            var buff = blueprint == null ? null : unit.Descriptor.Buffs.GetBuff(blueprint);
            if (buff == null)
            {
                sb.AppendLine("  " + label + Ui(": нет", ": none"));
                return;
            }

            var left = buff.IsPermanent ? Ui("ПОСТОЯННЫЙ", "PERMANENT") : buff.TimeLeft.TotalSeconds.ToString("0.0");
            sb.AppendLine("  " + label + Ui(": есть, осталось ", ": active, left ") + left);
        }

        private static bool HasBuff(UnitEntityData unit, string guid)
        {
            var buff = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(guid);
            return buff != null && unit.Descriptor.Buffs.GetBuff(buff) != null;
        }

        // Три состояния, а не два: способность на панели быстрого доступа при снятии
        // остаётся фактом, но отключается (TemporarilyDisabled) — см.
        // ReachForStars.HasUsableFact. Кнопка при этом серая, и игра пишет "Недоступно".
        private static string AbilityState(UnitEntityData unit, BlueprintAbility blueprint)
        {
            if (blueprint == null) return Ui("блюпринт НЕ НАЙДЕН", "blueprint NOT FOUND");

            var owned = unit.Descriptor.Abilities.GetAbility(blueprint);
            if (owned == null) return Ui("нет", "none");

            return owned.Data.TemporarilyDisabled
                ? Ui("есть, но ОТКЛЮЧЕНА движком (серая кнопка, \"Недоступно\")", "present, but DISABLED by engine (grey button)")
                : Ui("есть, рабочая", "present, active");
        }

        private static string Found<T>(string guid) where T : BlueprintScriptableObject
        {
            return ResourcesLibrary.TryGetBlueprint<T>(guid) != null
                ? Ui("есть", "OK")
                : Ui("НЕТ", "MISSING");
        }

        private static bool HasInjectedAnswer(string answersListGuid, string answerGuid)
        {
            try
            {
                var list = ResourcesLibrary.TryGetBlueprint<BlueprintAnswersList>(answersListGuid);
                if (list?.Answers == null) return false;
                var target = BlueprintGuid.Parse(answerGuid);
                foreach (var a in list.Answers)
                {
                    if (a != null && a.Guid == target) return true;
                }
            }
            catch
            {
                // ignore
            }
            return false;
        }

        private static string YesNo(bool value)
        {
            return value ? Ui("да", "yes") : Ui("НЕТ", "NO");
        }

        private static string Ui(string ru, string en)
        {
            return SingingBladeLocalization.Ui(ru, en);
        }
    }
}
