using System;
using System.Reflection;
using HarmonyLib;
using Kingmaker;
using UnityEngine;
using UnityModManagerNet;

namespace SingingBlade
{
    public static class Main
    {
        public static Harmony HarmonyInstance;
        public static bool Enabled;
        public static Settings Settings = new Settings();

        // Подробный лог (хранится в Settings.xml). Обёртка-свойство оставлена для
        // совместимости с вызовами Main.Verbose по коду мода.
        public static bool Verbose
        {
            get => Settings?.Verbose ?? false;
            set
            {
                if (Settings != null) Settings.Verbose = value;
            }
        }

        // Не удалось применить патчи Harmony (например, игра обновилась и метода больше
        // нет). Мод при этом не должен падать целиком — он просто ничего не делает, а в
        // окне настроек видно, что случилось.
        public static bool PatchesFailed;

        // Взводится, если сборка блюпринтов упала на старте игры (см.
        // StartGameLoader_LoadPackTOC_Patch). Игра при этом запускается, но мода в ней
        // фактически нет — сообщаем об этом прямо в окне настроек, а не только в логе.
        public static bool BlueprintsFailed;

        private static UnityModManager.ModEntry _modEntry;

        private static string _grantStatus = "";

        // точка входа, указана в Info.json
        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            _modEntry = modEntry;
            SingingBladeTelemetry.Initialize(modEntry?.Info?.Version ?? "0.0.1");

            try
            {
                Settings = UnityModManager.ModSettings.Load<Settings>(modEntry) ?? new Settings();
                Settings.SongMobilityDC = Settings.GetClampedSongMobilityDC();
            }
            catch (Exception e)
            {
                Settings = new Settings();
                LogError("ModSettings.Load", e);
            }

            HarmonyInstance = new Harmony(modEntry.Info.Id);

            // PatchAll бросает, если целевого метода нет (обновление игры, конфликт с
            // другим модом). Без обёртки такое исключение уходит в UMM и мод не грузится
            // вовсе — вместе с безобидными частями вроде локализации.
            try
            {
                HarmonyInstance.PatchAll(Assembly.GetExecutingAssembly());
            }
            catch (Exception e)
            {
                PatchesFailed = true;
                LogError("Harmony.PatchAll", e);
            }

            modEntry.OnToggle = OnToggle;
            modEntry.OnGUI = OnGUI;
            modEntry.OnSaveGUI = OnSaveGUI;
            Enabled = true;

            return true;
        }

        private static void OnSaveGUI(UnityModManager.ModEntry modEntry)
        {
            Settings?.Save(modEntry);
            SingingBladeBlueprints.ApplySettings();
        }

        // Пишет в лог UMM (и в Player.log). Нужен коду, который вмешивается в боевой
        // конвейер: там любое необработанное исключение ломает игроку ход, поэтому
        // мы ловим его, откатываемся на ванильное поведение и оставляем след в логе.
        public static void LogError(string where, Exception e)
        {
            SingingBladeTelemetry.Error("Mod", where, e);
            _modEntry?.Logger?.Error($"{where}: {e}");
        }

        // Обычная строка в лог UMM (и в Player.log). Нужна там, где поведение зависит от
        // состояния пошагового боя, которое снаружи не видно: без такой строки разбирать
        // "почему персонаж не дошёл" можно только гаданием.
        public static void Log(string message)
        {
            SingingBladeTelemetry.Info("Mod", message);
            _modEntry?.Logger?.Log(message);
        }

        // Трассировка для разбора пошагового боя. Пишется только при включённой галке
        // "Подробный лог" — см. Verbose.
        public static void LogVerbose(string message)
        {
            SingingBladeTelemetry.Verbose("Mod", message);
            if (!Verbose) return;
            _modEntry?.Logger?.Log(message);
        }

        // Включение/выключение мода в окне UMM. Важно не только поднять флаг: выданные
        // персонажу факты (способность, фича «Грозы Элизиума»), бафф режима и растяжка
        // досягаемости живут на юните и сами никуда не денутся. Выключенный мод должен
        // переставать влиять на игру целиком, иначе игрок выключает его, сохраняется — и
        // уносит в сейв то, чего уже некому обслуживать.
        private static bool OnToggle(UnityModManager.ModEntry modEntry, bool value)
        {
            Enabled = value;
            SingingBladeTelemetry.Info("Mod", "OnToggle: Enabled=" + value);
            ReachForStars.OnModToggled(value);
            PlantedSwordShrine.OnModToggled(value);
            if (!value && Game.Instance?.Player?.Party != null)
            {
                foreach (var unit in Game.Instance.Player.Party)
                {
                    ReachForStarsBladeVfxComponent.DetachFromWielder(unit, "ModDisabled");
                }
            }
            return true;
        }

        // Окно настроек мода в UMM (Ctrl+F10 в игре) — единственная точка выдачи
        // предмета игроку, никакого автохука на загрузку сейва (см. SingingBladeGrant.cs).
        private static void OnGUI(UnityModManager.ModEntry modEntry)
        {
            GUILayout.Label(SingingBladeLocalization.Ui(
                "Поющий клинок — уникальный скимитар для Магуса.",
                "Singing Blade — a unique scimitar for the Magus class."));

            if (BlueprintsFailed)
            {
                GUILayout.Label(SingingBladeLocalization.Ui(
                    "ОШИБКА: блюпринты мода не собрались при запуске игры. Мод не работает, подробности — в Player.log (строка [SingingBlade]).",
                    "ERROR: Mod blueprints failed to initialize on game startup. The mod will not work — check Player.log ([SingingBlade])."));
            }

            if (PatchesFailed)
            {
                GUILayout.Label(SingingBladeLocalization.Ui(
                    "ОШИБКА: не применились патчи Harmony — механика клинка работать не будет. Подробности в Player.log (строка [SingingBlade]).",
                    "ERROR: Harmony patches failed to apply — blade mechanics will not work. Check Player.log ([SingingBlade])."));
            }

            if (Settings == null) Settings = new Settings();

            Settings.AllowAnyRaySpell = GUILayout.Toggle(
                Settings.AllowAnyRaySpell,
                SingingBladeLocalization.Ui(
                    "«Дотянуться до звёзд»: разрешить любые лучевые заклинания и способности (не только книга Магуса и «Орудия свободы»)",
                    "Reach for the Stars: allow any ray spell/ability (not limited to Magus spell list & Instruments of Freedom)"));

            GUILayout.BeginHorizontal();
            GUILayout.Label(
                SingingBladeLocalization.Ui(
                    $"Сложность (DC) проверки Подвижности для «Песни клинка»: {Settings.GetClampedSongMobilityDC()}",
                    $"Mobility check DC for Blade's Song: {Settings.GetClampedSongMobilityDC()}"),
                GUILayout.ExpandWidth(false));

            var dcChanged = false;
            if (GUILayout.Button("-5", GUILayout.ExpandWidth(false))) { Settings.SongMobilityDC -= 5; dcChanged = true; }
            if (GUILayout.Button("-1", GUILayout.ExpandWidth(false))) { Settings.SongMobilityDC -= 1; dcChanged = true; }
            if (GUILayout.Button("+1", GUILayout.ExpandWidth(false))) { Settings.SongMobilityDC += 1; dcChanged = true; }
            if (GUILayout.Button("+5", GUILayout.ExpandWidth(false))) { Settings.SongMobilityDC += 5; dcChanged = true; }
            if (GUILayout.Button(
                SingingBladeLocalization.Ui("Сброс (40)", "Reset (40)"),
                GUILayout.ExpandWidth(false)))
            {
                Settings.SongMobilityDC = Settings.DefaultSongMobilityDC;
                dcChanged = true;
            }
            GUILayout.EndHorizontal();

            if (dcChanged)
            {
                Settings.SongMobilityDC = Settings.GetClampedSongMobilityDC();
                SingingBladeBlueprints.ApplySettings();
            }

            GUILayout.Label(SingingBladeLocalization.Ui(
                "  (диапазон 10–60, по умолчанию 40; в описании предмета в игре всегда указано базовое значение 40)",
                "  (range 10–60, default 40; in-game item tooltips always display the base DC 40)"));

            Settings.Verbose = GUILayout.Toggle(
                Settings.Verbose,
                SingingBladeLocalization.Ui(
                    "Подробный лог (трассировка команд в Player.log)",
                    "Verbose logging (command trace to Player.log)"));

            GUILayout.BeginHorizontal();
            GUILayout.Label(
                SingingBladeLocalization.Ui("3D-модель клинка: ", "3D blade model: "),
                GUILayout.ExpandWidth(false));
            var prevVariant = Settings.ModelVariant;
            if (GUILayout.Toggle(Settings.ModelVariant == WeaponModelVariant.CustomA,
                    SingingBladeLocalization.Ui("Вариант A (классический)", "Variant A (Classic)"),
                    GUI.skin.button, GUILayout.ExpandWidth(false)))
            {
                Settings.ModelVariant = WeaponModelVariant.CustomA;
            }
            if (GUILayout.Toggle(Settings.ModelVariant == WeaponModelVariant.CustomB,
                    SingingBladeLocalization.Ui("Вариант B (струнный)", "Variant B (Harp)"),
                    GUI.skin.button, GUILayout.ExpandWidth(false)))
            {
                Settings.ModelVariant = WeaponModelVariant.CustomB;
            }
            if (GUILayout.Toggle(Settings.ModelVariant == WeaponModelVariant.Vanilla,
                    SingingBladeLocalization.Ui("Ванильный (Faith Bearer)", "Vanilla (Faith Bearer)"),
                    GUI.skin.button, GUILayout.ExpandWidth(false)))
            {
                Settings.ModelVariant = WeaponModelVariant.Vanilla;
            }
            GUILayout.EndHorizontal();

            if (Settings.ModelVariant != prevVariant)
            {
                ModModels.InvalidateVisualCache();
                SingingBladeBlueprints.ApplyVisualVariantIcon();
                _grantStatus = SingingBladeLocalization.Ui(
                    "Вариант 3D-модели и иконка переключены — переоденьте клинок (или переключите слот оружия) для обновления модели.",
                    "3D model variant & icon switched — re-equip the blade (or swap weapon set) to refresh the 3D model.");
            }

            GUILayout.Space(6f);

            if (GUILayout.Button(
                SingingBladeLocalization.Ui(
                    "Выдать Поющий клинок в инвентарь партии",
                    "Grant Singing Blade to party inventory"),
                GUILayout.ExpandWidth(false)))
            {
                _grantStatus = SingingBladeGrant.GrantToPlayer();
            }

            // Пересоздание предмета: факты-зачарования живут на конкретном экземпляре и
            // создаются вместе с ним, поэтому компоненты, добавленные в блюпринт позже,
            // на старом экземпляре могут не активироваться (см. SingingBladeGrant).
            if (GUILayout.Button(
                SingingBladeLocalization.Ui(
                    "Пересоздать клинок (убрать старый, выдать свежий)",
                    "Recreate Singing Blade (remove old, grant fresh copy)"),
                GUILayout.ExpandWidth(false)))
            {
                _grantStatus = SingingBladeGrant.RegrantToPlayer();
            }

            if (GUILayout.Button(
                SingingBladeLocalization.Ui(
                    "Диагностика: что доехало до персонажа",
                    "Diagnostics: inspect blade & character state"),
                GUILayout.ExpandWidth(false)))
            {
                _grantStatus = SingingBladeDiagnostics.Report();
            }

            if (GUILayout.Button(
                SingingBladeLocalization.Ui(
                    "Дамп 3D-префабов Faith Bearer (для своей модели)",
                    "Dump Faith Bearer 3D prefabs (for custom model)"),
                GUILayout.ExpandWidth(false)))
            {
                _grantStatus = SingingBladeDiagnostics.DumpFaithBearerPrefabs();
            }

            if (GUILayout.Button(
                SingingBladeLocalization.Ui(
                    "Записать текущую локацию и координаты (для размещения меча)",
                    "Dump current location & coordinates (for sword placement)"),
                GUILayout.ExpandWidth(false)))
            {
                _grantStatus = SingingBladeDiagnostics.DumpCurrentLocation();
            }

            if (GUILayout.Button(
                SingingBladeLocalization.Ui(
                    "Поставить меч в камне на точке в Колифире (тест сцены)",
                    "Spawn planted sword in stone at Colyphyr spot (scene test)"),
                GUILayout.ExpandWidth(false)))
            {
                _grantStatus = PlantedSwordShrine.SpawnForTest();
            }

            if (!string.IsNullOrEmpty(_grantStatus))
            {
                GUILayout.Label(_grantStatus);
            }
        }
    }
}