using System;
using System.Collections.Generic;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.DialogSystem.Blueprints;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.View.MapObjects;
using UnityEngine;

namespace SingingBlade
{
    // Размещение «Поющего клинка» в мире игры (Карточки 05 и 14):
    // Шахты Колифира (4-й акт, нижний уровень ColyphyrDungeon_LowerLevels у Выжигателя душ).
    //
    // ВАЖНЫЕ УРОКИ ДВИЖКА WotR (подтверждены по Player.log и GameLogFull.txt):
    //  1. При сохранении игры динамически созданный MapObject попадает в сейв без сценового
    //     GameObject ("failed to create a view on load"). Если не вычистить его синхронно через
    //     HoldingState.RemoveEntityData() и переиспользовать тот же UniqueId, EntityService
    //     отклоняет спавн как duplicate id.
    //  2. InteractionDialog имеет [RequireComponent(typeof(MapObjectView))], поэтому вызов
    //     root.AddComponent<InteractionDialog>() АВТОМАТИЧЕСКИ добавляет MapObjectView!
    //     Повторный AddComponent<MapObjectView>() возвращает null (и давал NullReferenceException).
    //     Нужно: собрать root при SetActive(false) -> AddComponent<InteractionDialog>() ->
    //     настроить Settings -> взять GetComponent<MapObjectView>() -> задать UniqueId -> SetActive(true).
    //  3. Спавнить нужно в SceneEntitiesState активной AreaPart (ColyphyrDungeon_LowerLevels_Mechanics),
    //     после активации локации (OnAreaLoadingComplete / OnAreaPartChanged).
    internal static class PlantedSwordShrine
    {
        public const string ShrineUniqueIdPrefix = "singing-blade-colyphyr-shrine";

        // Точка, снятая пользователем через LocationSpotDump.txt в ColyphyrDungeon_LowerLevels:
        private static readonly Vector3 ShrinePosition = new Vector3(-197.0004f, 27.9795f, -4.2753f);
        private const float ShrineYawDeg = 110.2f;

        private static AreaSubscriber _subscriber;
        private static bool _subscribed;
        private static MapObjectEntityData _currentEntity;

        public static void Subscribe()
        {
            if (_subscribed) return;
            _subscriber = new AreaSubscriber();
            EventBus.Subscribe(_subscriber);
            _subscribed = true;
            SingingBladeTelemetry.Info("Shrine", "Subscribed to IAreaHandler, IAreaLoadingStagesHandler, IAreaPartHandler.");
        }

        public static void OnModToggled(bool enabled)
        {
            SingingBladeTelemetry.Info("Shrine", "OnModToggled: enabled=" + enabled);
            if (!enabled)
            {
                RemoveExistingShrine();
            }
            else
            {
                TryEnsureShrineInCurrentArea(forceForTest: false, reason: "OnModToggled");
            }
        }

        // Вызывается из UMM для ручной проверки сцены (даже на другой локации или если
        // меч уже был вытащен на этом сохранении).
        public static string SpawnForTest()
        {
            if (Game.Instance?.Player == null || Game.Instance.CurrentlyLoadedArea == null)
            {
                return SingingBladeLocalization.Ui(
                    "Сначала загрузите сохранение.",
                    "Load a save first.");
            }

            var isColyphyrLower = IsColyphyrArea() && IsLowerLevelsActive();
            var targetPos = isColyphyrLower
                ? ShrinePosition
                : (Game.Instance.Player.MainCharacter.Value != null
                    ? Game.Instance.Player.MainCharacter.Value.Position + new Vector3(1.2f, 0f, 0.4f)
                    : ShrinePosition);

            SingingBladeTelemetry.Info("Shrine", $"SpawnForTest invoked: isColyphyrLower={isColyphyrLower}, targetPos={targetPos}");
            var ok = SpawnAt(targetPos, isColyphyrLower ? ShrineYawDeg : 0f, forceRespawn: true, reason: "SpawnForTest");
            if (!ok)
            {
                return SingingBladeLocalization.Ui(
                    "Не удалось поставить меч в камне — смотрите SingingBladeDebug.log и Player.log.",
                    "Failed to spawn planted sword — check SingingBladeDebug.log and Player.log.");
            }

            return isColyphyrLower
                ? SingingBladeLocalization.Ui(
                    "Меч воткнут в камень на точке в Шахтах Колифира! Нажмите Tab, чтобы увидеть подсветку и лупу.",
                    "Sword planted in stone at the Colyphyr Mines spot! Press Tab to see the highlight and magnifying glass.")
                : SingingBladeLocalization.Ui(
                    "Меч временно воткнут в камень рядом с вами для теста (в штатной игре он появляется автоматически на нижнем уровне Колифира).",
                    "Sword planted nearby for testing (in normal play it spawns automatically in Colyphyr Lower Levels).");
        }

        // Вызывается действием ClaimPlantedSwordAction, когда игрок в диалоге
        // вытаскивает «Поющий клинок» из камня.
        public static void ClaimFromShrine()
        {
            SingingBladeTelemetry.ShrineClaimedCount++;
            SingingBladeTelemetry.Info("Shrine", "ClaimFromShrine triggered by dialog action.");
            try
            {
                var itemBlueprint = ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(Guids.ItemGuid);
                if (itemBlueprint != null && Game.Instance?.Player?.Inventory != null)
                {
                    if (!PartyOrStashHasBlade())
                    {
                        Game.Instance.Player.Inventory.Add(itemBlueprint, 1);
                        Main.Log("PlantedSwordShrine: Singing Blade granted to player inventory.");
                    }
                    else
                    {
                        Main.Log("PlantedSwordShrine: player already owns Singing Blade (skipping duplicate add).");
                    }
                }
            }
            catch (Exception e)
            {
                Main.LogError("PlantedSwordShrine.ClaimFromShrine.Grant", e);
            }

            RemoveExistingShrine();
        }

        public static void TryEnsureShrineInCurrentArea(bool forceForTest, string reason = "manual")
        {
            var area = Game.Instance?.CurrentlyLoadedArea;
            var part = Game.Instance?.CurrentlyLoadedAreaPart;
            var areaLabel = area != null ? $"{area.name}({area.AssetGuid})" : "<null>";
            var partLabel = part != null ? $"{part.name}({part.AssetGuid})" : "<null>";

            if (!Main.Enabled)
            {
                RecordDecision(reason, "skip: mod disabled");
                return;
            }
            if (Game.Instance?.Player == null || area == null)
            {
                RecordDecision(reason, $"skip: no active session/area (area={areaLabel})");
                return;
            }
            if (!IsColyphyrArea())
            {
                RecordDecision(reason, $"skip: not Colyphyr (area={areaLabel}, part={partLabel})");
                return;
            }
            if (!forceForTest && IsAlreadyClaimed())
            {
                RecordDecision(reason, "skip: already claimed (FindCueClaimGuid in ShownCues) -> ensuring removed");
                RemoveExistingShrine();
                return;
            }
            if (!forceForTest && !IsLowerLevelsActive())
            {
                RecordDecision(reason, $"skip: not on Colyphyr LowerLevels yet (part={partLabel})");
                return;
            }
            if (!forceForTest && IsLiveShrinePresent())
            {
                RecordDecision(reason, $"skip: live shrine already present on scene (part={partLabel})");
                return;
            }

            RecordDecision(reason, $"proceeding to spawn at {ShrinePosition} (area={areaLabel}, part={partLabel})");
            SpawnAt(ShrinePosition, ShrineYawDeg, forceRespawn: false, reason: reason);
        }

        public static string GetDiagnosticStatus()
        {
            var inColyphyr = IsColyphyrArea();
            var lowerLevels = IsLowerLevelsActive();
            var claimed = IsAlreadyClaimed();
            var liveEntity = FindLiveEntity();
            var live = liveEntity != null;
            var highlighter = HasHighlighter(liveEntity?.View);
            var interactions = liveEntity?.Interactions?.Count ?? 0;
            var revealed = liveEntity?.IsRevealed ?? false;
            var rocksReady = ModModels.TryResolveShrineRocks(out _);
            var sceneName = liveEntity?.HoldingState?.SceneName ?? "-";

            return SingingBladeLocalization.Ui(
                $"Колифир={inColyphyr}, НижниеУровни={lowerLevels}, вытащен={claimed}, сценаАктивна={live} (Highlighter={highlighter}, Interactions={interactions}, Revealed={revealed}, State={sceneName}), камни={rocksReady}",
                $"inColyphyr={inColyphyr}, lowerLevels={lowerLevels}, claimed={claimed}, liveOnScene={live} (Highlighter={highlighter}, Interactions={interactions}, Revealed={revealed}, State={sceneName}), rocks={rocksReady}");
        }

        private static void RecordDecision(string reason, string decision)
        {
            var msg = $"[{reason}] {decision}";
            SingingBladeTelemetry.LastShrineDecision = msg;
            SingingBladeTelemetry.Info("Shrine", msg);
        }

        private static bool IsColyphyrArea()
        {
            var area = Game.Instance?.CurrentlyLoadedArea;
            if (area == null) return false;
            return string.Equals(area.AssetGuid.ToString(), Guids.ColyphyrDungeonArea, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsLowerLevelsActive()
        {
            var part = Game.Instance?.CurrentlyLoadedAreaPart;
            if (part == null) return true;
            return string.Equals(part.AssetGuid.ToString(), Guids.ColyphyrLowerLevelsAreaPart, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsShrineEntity(EntityDataBase entity)
        {
            return entity != null
                && !string.IsNullOrEmpty(entity.UniqueId)
                && entity.UniqueId.StartsWith(ShrineUniqueIdPrefix, StringComparison.Ordinal);
        }

        private static MapObjectEntityData FindLiveEntity()
        {
            if (_currentEntity != null
                && !_currentEntity.IsDisposed
                && _currentEntity.IsInGame
                && _currentEntity.HoldingState != null
                && _currentEntity.View != null
                && _currentEntity.View.gameObject != null)
            {
                return _currentEntity;
            }

            if (Game.Instance?.State?.MapObjects != null)
            {
                foreach (var mo in Game.Instance.State.MapObjects)
                {
                    if (IsShrineEntity(mo)
                        && !mo.IsDisposed
                        && mo.IsInGame
                        && mo.HoldingState != null
                        && mo.View != null
                        && mo.View.gameObject != null)
                    {
                        _currentEntity = mo;
                        return mo;
                    }
                }
            }

            return null;
        }

        private static bool IsLiveShrinePresent()
        {
            if (FindLiveEntity() != null) return true;

            if (Game.Instance?.EntityCreator?.CreationQueue != null)
            {
                foreach (var entry in Game.Instance.EntityCreator.CreationQueue)
                {
                    if (entry.Entity is MapObjectEntityData mo
                        && IsShrineEntity(mo)
                        && mo.View != null
                        && mo.View.gameObject != null)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool IsAlreadyClaimed()
        {
            try
            {
                var claimCue = ResourcesLibrary.TryGetBlueprint<BlueprintCue>(Guids.FindCueClaimGuid);
                if (claimCue != null && Game.Instance?.Player?.Dialog?.ShownCues?.Contains(claimCue) == true)
                {
                    return true;
                }
            }
            catch
            {
                // ignore
            }

            return false;
        }

        private static bool PartyOrStashHasBlade()
        {
            try
            {
                var itemRef = Reflect.Ref<BlueprintItemReference>(Guids.ItemGuid);
                if (Game.Instance?.Player?.Inventory != null && Game.Instance.Player.Inventory.Contains(itemRef))
                {
                    return true;
                }
                if (Game.Instance?.Player?.SharedStash != null && Game.Instance.Player.SharedStash.Contains(itemRef))
                {
                    return true;
                }
                if (Game.Instance?.Player?.Party != null)
                {
                    foreach (var unit in Game.Instance.Player.Party)
                    {
                        if (unit?.Inventory != null && unit.Inventory.Contains(itemRef)) return true;
                    }
                }
            }
            catch
            {
                // ignore
            }

            return false;
        }

        private static SceneEntitiesState GetTargetSceneState()
        {
            var areaState = Game.Instance?.State?.LoadedAreaState;
            if (areaState == null) return null;

            var part = Game.Instance.CurrentlyLoadedAreaPart;
            if (part?.DynamicScene != null && !string.IsNullOrEmpty(part.DynamicScene.SceneName))
            {
                var partState = areaState.GetStateForScene(part.DynamicScene);
                if (partState != null)
                {
                    return partState;
                }
            }

            return areaState.MainState;
        }

        private static void CollectShrineEntities(SceneEntitiesState state, List<EntityDataBase> result)
        {
            if (state?.AllEntityData == null) return;
            for (var i = 0; i < state.AllEntityData.Count; i++)
            {
                var e = state.AllEntityData[i];
                if (IsShrineEntity(e) && !result.Contains(e))
                {
                    result.Add(e);
                }
            }
        }

        private static void RemoveExistingShrine()
        {
            try
            {
                var toRemove = new List<EntityDataBase>();

                var areaState = Game.Instance?.State?.LoadedAreaState;
                if (areaState != null)
                {
                    CollectShrineEntities(areaState.MainState, toRemove);
                    var addStates = areaState.GetAdditionalSceneStates();
                    if (addStates != null)
                    {
                        for (var i = 0; i < addStates.Count; i++)
                        {
                            CollectShrineEntities(addStates[i], toRemove);
                        }
                    }
                }

                if (Game.Instance?.EntityCreator?.CreationQueue != null)
                {
                    foreach (var entry in Game.Instance.EntityCreator.CreationQueue)
                    {
                        if (IsShrineEntity(entry.Entity) && !toRemove.Contains(entry.Entity))
                        {
                            toRemove.Add(entry.Entity);
                        }
                    }
                }

                if (Game.Instance?.State?.MapObjects != null)
                {
                    foreach (var mo in Game.Instance.State.MapObjects)
                    {
                        if (IsShrineEntity(mo) && !toRemove.Contains(mo))
                        {
                            toRemove.Add(mo);
                        }
                    }
                }

                if (_currentEntity != null && !toRemove.Contains(_currentEntity))
                {
                    toRemove.Add(_currentEntity);
                }

                if (toRemove.Count > 0)
                {
                    SingingBladeTelemetry.Info("Shrine", $"RemoveExistingShrine sweeping {toRemove.Count} existing/ghost entity(ies).");
                }

                for (var i = 0; i < toRemove.Count; i++)
                {
                    var entity = toRemove[i];
                    try
                    {
                        Game.Instance?.EntityCreator?.RemoveEntity(entity);
                        var viewGo = entity.View != null ? entity.View.gameObject : null;
                        if (entity.HoldingState != null)
                        {
                            // Синхронно вычищает сущность из m_EntityData И вызывает Dispose()
                            // (мгновенная отписка из EntityService, без гонки с EntityDestroyer).
                            entity.HoldingState.RemoveEntityData(entity);
                        }
                        else if (!entity.IsDisposed)
                        {
                            entity.IsInGame = false;
                            entity.MarkForDestroy();
                        }

                        if (viewGo != null)
                        {
                            viewGo.name = "SingingBlade_PlantedShrine_Destroyed";
                            UnityEngine.Object.Destroy(viewGo);
                        }
                    }
                    catch (Exception inner)
                    {
                        Main.LogError("PlantedSwordShrine.RemoveExistingShrine.Item", inner);
                    }
                }

                // Сметаем любые «висячие» GameObject'ы без сущности.
                var guard = 0;
                GameObject stray;
                while ((stray = GameObject.Find("SingingBlade_PlantedShrine")) != null && guard++ < 16)
                {
                    stray.name = "SingingBlade_PlantedShrine_Destroyed";
                    UnityEngine.Object.Destroy(stray);
                }

                _currentEntity = null;
            }
            catch (Exception e)
            {
                Main.LogError("PlantedSwordShrine.RemoveExistingShrine", e);
            }
        }

        private static bool SpawnAt(Vector3 position, float yawDeg, bool forceRespawn, string reason)
        {
            SingingBladeTelemetry.ShrineSpawnAttempts++;
            GameObject root = null;
            try
            {
                var targetState = GetTargetSceneState();
                if (Game.Instance?.EntityCreator == null || targetState == null)
                {
                    SingingBladeTelemetry.ShrineSpawnFailures++;
                    SingingBladeTelemetry.Warn("Shrine", $"SpawnAt({reason}) aborted: EntityCreator={Game.Instance?.EntityCreator != null}, targetState={targetState != null}");
                    return false;
                }
                if ((bool)Game.Instance.EntityCreator.SuppressCreate)
                {
                    SingingBladeTelemetry.Warn("Shrine", $"SpawnAt({reason}) skipped: EntityCreator.SuppressCreate=true");
                    return false;
                }

                if (!forceRespawn && IsLiveShrinePresent())
                {
                    SingingBladeTelemetry.Info("Shrine", $"SpawnAt({reason}) skipped: live shrine already present.");
                    return true;
                }

                // Полностью и синхронно вычищаем любые старые сущности/призраки из сейва.
                RemoveExistingShrine();

                // Свежий уникальный ID на каждый спавн: коллизия duplicate id невозможна.
                var uniqueId = ShrineUniqueIdPrefix + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);

                // Собираем root НЕАКТИВНЫМ, чтобы MapObjectView.OnEnable() сработал только ПОСЛЕ
                // настройки InteractionDialog.settings (иначе IsClickable == false и Highlighter не создаётся!).
                root = new GameObject("SingingBlade_PlantedShrine");
                root.SetActive(false);
                root.transform.position = position;
                root.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
                root.layer = 10; // Selectable

                // 1. Визуал меча, воткнутого лезвием в расколотый камень, + лежащие рядом звёздные ножны.
                AttachPlantedSwordVisuals(root.transform);

                // 2. Декор основания: скульптурные базальтовые камни-осколки и мягкая звёздная аура (Карточка 14).
                AttachShrineBaseDecorAndAura(root.transform);

                // 3. Кликабельный BoxCollider на слое 10 (Selectable) — без расширения HintPath в .csproj!
                AddSelectableBoxCollider(root, new Vector3(0f, 0.45f, 0f), new Vector3(0.95f, 1.25f, 0.95f));

                // 4. ВАЖНО: InteractionDialog имеет [RequireComponent(typeof(MapObjectView))], поэтому
                //    AddComponent<InteractionDialog>() АВТОМАТИЧЕСКИ добавляет MapObjectView!
                //    Берём его через GetComponent<MapObjectView>() (повторный AddComponent возвращал null!).
                var interaction = root.AddComponent<InteractionDialog>();
                var settings = interaction.Settings ?? new InteractionSettings();
                settings.Type = InteractionType.Approach;
                settings.UIType = UIInteractionType.Info; // круглая лупа на Tab
                settings.ShowOvertip = true;
                settings.ShowHighlight = true;
                settings.NotInCombat = true;
                settings.ProximityRadius = 2.2f;
                Reflect.Set(settings, "m_Dialog", Reflect.Ref<BlueprintDialogReference>(Guids.FindDialogGuid));
                interaction.Settings = settings;

                var view = root.GetComponent<MapObjectView>() ?? root.AddComponent<MapObjectView>();
                if (view == null)
                {
                    throw new InvalidOperationException("Failed to obtain or add MapObjectView on SingingBlade_PlantedShrine.");
                }
                view.UniqueId = uniqueId;

                // Теперь активируем: OnEnable() видит IsClickable == true и создаёт Highlighter!
                root.SetActive(true);

                var entity = Game.Instance.EntityCreator.SpawnEntityWithView(view, targetState) as MapObjectEntityData;
                if (entity == null)
                {
                    UnityEngine.Object.Destroy(root);
                    SingingBladeTelemetry.ShrineSpawnFailures++;
                    SingingBladeTelemetry.Warn("Shrine", "SpawnAt: SpawnEntityWithView returned null.");
                    return false;
                }

                // Немедленно фиксируем сущность в SceneEntitiesState и рассылаем HandleMapObjectSpawned,
                // чтобы лупа и подсветка по Tab заработали в этот же кадр.
                Game.Instance.EntityCreator.Tick();
                entity.IsInGame = true;
                entity.IsRevealed = true;
                view.UpdateViewActive();
                view.UpdateHighlight();
                _currentEntity = entity;

                SingingBladeTelemetry.ShrineSpawnSuccesses++;
                var info = $"reason={reason}, pos={position}, state='{targetState.SceneName}', uid={uniqueId}, isInGame={entity.IsInGame}, isRevealed={entity.IsRevealed}, hasHighlighter={HasHighlighter(view)}, interactions={entity.Interactions?.Count ?? 0}, holdingState='{entity.HoldingState?.SceneName ?? "<null>"}'";
                SingingBladeTelemetry.LastShrineSpawnInfo = info;
                Main.Log("PlantedSwordShrine: spawned successfully (" + info + ").");
                return true;
            }
            catch (Exception e)
            {
                SingingBladeTelemetry.ShrineSpawnFailures++;
                if (root != null)
                {
                    root.name = "SingingBlade_PlantedShrine_Failed";
                    UnityEngine.Object.Destroy(root);
                }
                Main.LogError("PlantedSwordShrine.SpawnAt", e);
                return false;
            }
        }

        private static bool HasHighlighter(MapObjectView view)
        {
            if (view == null) return false;
            var prop = typeof(MapObjectView).GetProperty("Highlighter", BindingFlags.Instance | BindingFlags.Public);
            return prop?.GetValue(view, null) != null;
        }

        private static void AttachPlantedSwordVisuals(Transform parent)
        {
            GameObject weaponTemplate = null;
            if (!ModModels.TryResolveWeapon(out weaponTemplate) || weaponTemplate == null)
            {
                weaponTemplate = ResourcesLibrary.TryGetResource<GameObject>(Guids.FaithBearerWeaponModel, ignorePreloadWarning: true);
            }

            if (weaponTemplate != null)
            {
                var swordGo = UnityEngine.Object.Instantiate(weaponTemplate, parent, worldPositionStays: false);
                swordGo.name = "PlantedSwordMesh";
                swordGo.SetActive(true);
                StripRuntimeEquipmentComponents(swordGo);

                swordGo.transform.localPosition = new Vector3(0f, 0.58f, 0f);
                swordGo.transform.localRotation = Quaternion.Euler(8f, 15f, 170f);
                swordGo.transform.localScale = Vector3.one * 1.18f;
                SetLayerRecursive(swordGo, 10);
            }

            GameObject sheathTemplate = null;
            if (!ModModels.TryResolveSheath(out sheathTemplate) || sheathTemplate == null)
            {
                sheathTemplate = ResourcesLibrary.TryGetResource<GameObject>(Guids.FaithBearerWeaponSheathModel, ignorePreloadWarning: true);
            }

            if (sheathTemplate != null)
            {
                var sheathGo = UnityEngine.Object.Instantiate(sheathTemplate, parent, worldPositionStays: false);
                sheathGo.name = "RestingScabbardMesh";
                sheathGo.SetActive(true);
                StripRuntimeEquipmentComponents(sheathGo);

                sheathGo.transform.localPosition = new Vector3(0.36f, 0.04f, -0.38f);
                sheathGo.transform.localRotation = Quaternion.Euler(86f, 28f, 12f);
                sheathGo.transform.localScale = Vector3.one * 1.15f;
                SetLayerRecursive(sheathGo, 10);
            }
        }

        private static void AttachShrineBaseDecorAndAura(Transform parent)
        {
            try
            {
                if (ModModels.TryResolveShrineRocks(out var rocksTemplate) && rocksTemplate != null)
                {
                    var rocksGo = UnityEngine.Object.Instantiate(rocksTemplate, parent, worldPositionStays: false);
                    rocksGo.name = "ShrineBasaltRocks";
                    rocksGo.SetActive(true);
                    StripRuntimeEquipmentComponents(rocksGo);
                    rocksGo.transform.localPosition = Vector3.zero;
                    rocksGo.transform.localRotation = Quaternion.identity;
                    rocksGo.transform.localScale = Vector3.one;
                    SetLayerRecursive(rocksGo, 0);
                }
            }
            catch (Exception e)
            {
                Main.LogError("PlantedSwordShrine.AttachShrineBaseDecor.Rocks", e);
            }

            try
            {
                var lightGo = new GameObject("ShrineStarlightGlow");
                lightGo.transform.SetParent(parent, worldPositionStays: false);
                lightGo.transform.localPosition = new Vector3(0f, 0.36f, 0f);
                var pointLight = lightGo.AddComponent<Light>();
                pointLight.type = LightType.Point;
                pointLight.color = new Color(0.68f, 0.52f, 1.0f);
                pointLight.intensity = 1.35f;
                pointLight.range = 2.6f;
                pointLight.shadows = LightShadows.None;
            }
            catch (Exception e)
            {
                Main.LogError("PlantedSwordShrine.AttachShrineBaseDecor.Light", e);
            }

            try
            {
                var auraPrefab = ResourcesLibrary.TryGetResource<GameObject>(Guids.ShrineAmbientAuraFx, ignorePreloadWarning: true);
                if (auraPrefab != null)
                {
                    var auraGo = UnityEngine.Object.Instantiate(auraPrefab, parent, worldPositionStays: false);
                    auraGo.name = "ShrineAmbientStarlightFx";
                    auraGo.SetActive(true);
                    auraGo.transform.localPosition = new Vector3(0f, 0.12f, 0f);
                    auraGo.transform.localRotation = Quaternion.identity;
                    auraGo.transform.localScale = Vector3.one * 0.65f;
                }
            }
            catch (Exception e)
            {
                Main.LogError("PlantedSwordShrine.AttachShrineBaseDecor.AuraFx", e);
            }
        }

        private static void StripRuntimeEquipmentComponents(GameObject go)
        {
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(includeInactive: true))
            {
                if (mb == null) continue;
                var typeName = mb.GetType().Name;
                if (typeName == "EquipmentOffsets" || typeName == "WeaponEquipLinks" || typeName == "WeaponParticlesSnapMap")
                {
                    UnityEngine.Object.Destroy(mb);
                }
            }
        }

        private static void AddSelectableBoxCollider(GameObject go, Vector3 center, Vector3 size)
        {
            var boxType = Type.GetType("UnityEngine.BoxCollider, UnityEngine.PhysicsModule");
            if (boxType == null)
            {
                SingingBladeTelemetry.Warn("Shrine", "UnityEngine.BoxCollider type not found via reflection.");
                return;
            }

            var collider = go.AddComponent(boxType);
            boxType.GetProperty("center", BindingFlags.Instance | BindingFlags.Public)?.SetValue(collider, center, null);
            boxType.GetProperty("size", BindingFlags.Instance | BindingFlags.Public)?.SetValue(collider, size, null);
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            for (var i = 0; i < go.transform.childCount; i++)
            {
                SetLayerRecursive(go.transform.GetChild(i).gameObject, layer);
            }
        }

        private sealed class AreaSubscriber :
            IAreaHandler,
            IAreaLoadingStagesHandler,
            IAreaPartHandler
        {
            public void OnAreaBeginUnloading()
            {
                SingingBladeTelemetry.Info("Area", "OnAreaBeginUnloading: clearing shrine reference.");
                _currentEntity = null;
            }

            public void OnAreaDidLoad()
            {
                var area = Game.Instance?.CurrentlyLoadedArea;
                var part = Game.Instance?.CurrentlyLoadedAreaPart;
                SingingBladeTelemetry.Info("Area", $"OnAreaDidLoad: area={(area != null ? area.name : "<null>")}, part={(part != null ? part.name : "<null>")}");
            }

            public void OnAreaScenesLoaded()
            {
            }

            public void OnAreaLoadingComplete()
            {
                SafeEnsure("OnAreaLoadingComplete");
            }

            public void OnAreaPartChanged(BlueprintAreaPart previous)
            {
                var prevName = previous != null ? previous.name : "<null>";
                var currName = Game.Instance?.CurrentlyLoadedAreaPart?.name ?? "<null>";
                SingingBladeTelemetry.Info("Area", $"OnAreaPartChanged: {prevName} -> {currName}");
                SafeEnsure("OnAreaPartChanged");
            }

            private static void SafeEnsure(string stage)
            {
                try
                {
                    TryEnsureShrineInCurrentArea(forceForTest: false, reason: stage);
                }
                catch (Exception e)
                {
                    Main.LogError("PlantedSwordShrine." + stage, e);
                }
            }
        }
    }
}
