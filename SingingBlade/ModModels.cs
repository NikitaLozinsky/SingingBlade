using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.View.Equipment;
using UnityEngine;

namespace SingingBlade
{
    public enum WeaponModelVariant
    {
        CustomA = 0,
        CustomB = 1,
        Vanilla = 2
    }

    // Рантайм-инъектор 3D-моделей «Поющего клинка» и его ножен (Карточка 10).
    //
    // Работает без Unity AssetBundle: клонирует ванильные префабы Faith Bearer
    // (сохраняя родной шейдер Owlcat, EquipmentOffsets, WeaponEquipLinks и
    // WeaponParticlesSnapMap), подменяет MeshFilter.sharedMesh на наш .obj из
    // Assets/Models/ и при наличии PBR-текстур подставляет их в клон материала.
    // Если файл модели не найден или выбран ванильный вариант — тихо отдаёт
    // оригинальный префаб Faith Bearer.
    internal static class ModModels
    {
        private const string WeaponAFile = "SingingBladeWeaponA.obj";
        private const string WeaponBFile = "SingingBladeWeaponB.obj";
        private const string BeltHiltFile = "SingingBladeBeltHilt.obj";
        private const string SheathFile = "SingingBladeSheath.obj";
        private const string ShrineRocksFile = "SingingBladeShrineRocks.obj";

        private static readonly Dictionary<string, GameObject> PrefabCache = new Dictionary<string, GameObject>();
        private static GameObject _templateHolder;

        private static readonly string[] AlbedoProps = { "_BaseMap", "_MainTex", "_AlbedoMap" };
        private static readonly string[] NormalProps = { "_BumpMap", "_NormalMap" };
        private static readonly string[] MaskProps = { "_MasksMap", "_MetallicGlossMap", "_MaskMap", "_RoughnessMap" };

        public static bool TryResolveWeapon(out GameObject prefab)
        {
            return TryResolveInternal("weapon", out prefab);
        }

        public static bool TryResolveSheath(out GameObject prefab)
        {
            return TryResolveInternal("sheath", out prefab);
        }

        public static bool TryResolveBelt(out GameObject prefab)
        {
            return TryResolveInternal("belt", out prefab);
        }

        // Декоративное основание из вулканического базальта для воткнутого меча в Колифире (Карточка 14).
        // Грузится независимо от выбранного варианта модели оружия.
        public static bool TryResolveShrineRocks(out GameObject prefab)
        {
            const string cacheKey = "shrine_rocks";
            if (PrefabCache.TryGetValue(cacheKey, out var cached) && cached != null)
            {
                prefab = cached;
                return true;
            }

            prefab = null;
            try
            {
                prefab = BuildCustomShrineRocksPrefab();
            }
            catch (Exception e)
            {
                Main.LogError("ModModels.TryResolveShrineRocks", e);
                prefab = null;
            }

            if (prefab == null) return false;
            PrefabCache[cacheKey] = prefab;
            return true;
        }

        private static bool TryResolveInternal(string kind, out GameObject prefab)
        {
            prefab = null;
            var variant = Main.Settings?.ModelVariant ?? WeaponModelVariant.CustomA;
            if (variant == WeaponModelVariant.Vanilla)
            {
                return false;
            }

            var cacheKey = kind + ":" + variant;
            if (PrefabCache.TryGetValue(cacheKey, out var cached) && cached != null)
            {
                prefab = cached;
                return true;
            }

            try
            {
                if (kind == "sheath") prefab = BuildCustomSheathPrefab(variant);
                else if (kind == "belt") prefab = BuildCustomBeltHiltPrefab(variant);
                else prefab = BuildCustomWeaponPrefab(variant);
            }
            catch (Exception e)
            {
                Main.LogError("ModModels.TryResolveInternal(" + cacheKey + ")", e);
                prefab = null;
            }

            if (prefab == null)
            {
                return false;
            }

            PrefabCache[cacheKey] = prefab;
            return true;
        }

        // Сбрасывает кэш связанных моделей (SheathModel/BeltModel) на блюпринте предмета,
        // чтобы переключение варианта в окне UMM подхватывалось при следующей экипировке.
        public static void InvalidateVisualCache()
        {
            try
            {
                var item = ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(Guids.ItemGuid);
                var vp = item?.VisualParameters;
                if (vp != null)
                {
                    Reflect.Set(vp, "m_CachedEquipLinksUpToDate", false);
                    Reflect.Set(vp, "m_CachedSheathModel", null);
                    Reflect.Set(vp, "m_CachedBeltModel", null);
                }
            }
            catch (Exception e)
            {
                Main.LogError("ModModels.InvalidateVisualCache", e);
            }
        }

        private static GameObject BuildCustomWeaponPrefab(WeaponModelVariant variant)
        {
            var modelsDir = GetModelsDir();
            var primaryFile = variant == WeaponModelVariant.CustomB ? WeaponBFile : WeaponAFile;
            var objPath = Path.Combine(modelsDir, primaryFile);
            if (!File.Exists(objPath) && variant == WeaponModelVariant.CustomB)
            {
                // Пока модель B ещё не сгенерирована — аккуратно используем A как прокси.
                objPath = Path.Combine(modelsDir, WeaponAFile);
            }

            if (!File.Exists(objPath))
            {
                Main.Log("ModModels: weapon model not found (" + objPath + "), falling back to Faith Bearer.");
                return null;
            }

            var source = ResourcesLibrary.TryGetResource<GameObject>(Guids.FaithBearerWeaponModel, ignorePreloadWarning: true);
            if (source == null) return null;

            var clone = CloneTemplatePrefab(source, "SingingBlade_Weapon_" + variant);
            if (!ApplyMeshAndTextures(clone, objPath, modelsDir))
            {
                UnityEngine.Object.Destroy(clone);
                return null;
            }

            // Подравниваем боевой хват m_MainHand и двуручный IK_LeftHand под нашу бордовую рукоять:
            // правая кисть ложится в центр-верх рукояти чуть ниже гарды, левая (IK_LeftHand) — на
            // нижнюю часть рукояти без ухода в сторону.
            var offsets = clone.GetComponent<EquipmentOffsets>();
            if (offsets?.m_MainHand != null)
            {
                offsets.m_MainHand.Position = new Vector3(0.000f, -0.008f, 0.004f);
            }
            var ikLeft = clone.transform.Find("IK_LeftHand");
            if (ikLeft != null)
            {
                ikLeft.localPosition = new Vector3(0.018f, -0.078f, 0.0f);
            }

            // WeaponVisualParameters.CacheLinkedModels() берёт SheathModel и BeltModel в первую
            // очередь из WeaponEquipLinks на самом префабе оружия — обновляем оба!
            var links = clone.GetComponent<WeaponEquipLinks>();
            if (links != null)
            {
                if (TryResolveSheath(out var customSheath) && customSheath != null)
                {
                    links.SheathModel = customSheath;
                }
                if (TryResolveBelt(out var customBelt) && customBelt != null)
                {
                    links.BeltModel = customBelt;
                }
            }

            Main.Log("ModModels: built custom weapon prefab from " + Path.GetFileName(objPath));
            return clone;
        }

        // BeltModel (рукоять + крылатая гарда БЕЗ клинка и струн) — отображается движком на поясе
        // вместе с SheathModel, когда меч убран (!IsInHand). Гарантирует, что ни лезвие, ни струны
        // Варианта B никогда не торчат сквозь ножны.
        private static GameObject BuildCustomBeltHiltPrefab(WeaponModelVariant variant)
        {
            var modelsDir = GetModelsDir();
            var objPath = Path.Combine(modelsDir, BeltHiltFile);
            if (!File.Exists(objPath)) return null;

            var source = ResourcesLibrary.TryGetResource<GameObject>(Guids.FaithBearerWeaponModel, ignorePreloadWarning: true);
            if (source == null) return null;

            var clone = CloneTemplatePrefab(source, "SingingBlade_BeltHilt_" + variant);
            // Рукоять использует ту же UV-развёртку и текстуры, что и SingingBladeWeaponA.
            if (!ApplyMeshAndTextures(clone, objPath, modelsDir, textureBaseNameOverride: "SingingBladeWeaponA"))
            {
                UnityEngine.Object.Destroy(clone);
                return null;
            }

            Main.Log("ModModels: built custom belt-hilt prefab from " + BeltHiltFile);
            return clone;
        }

        private static GameObject BuildCustomSheathPrefab(WeaponModelVariant variant)
        {
            var modelsDir = GetModelsDir();
            var objPath = Path.Combine(modelsDir, SheathFile);
            if (!File.Exists(objPath))
            {
                Main.Log("ModModels: sheath model not found (" + objPath + "), falling back to Faith Bearer.");
                return null;
            }

            var source = ResourcesLibrary.TryGetResource<GameObject>(Guids.FaithBearerWeaponSheathModel, ignorePreloadWarning: true);
            if (source == null) return null;

            var clone = CloneTemplatePrefab(source, "SingingBlade_Sheath_" + variant);
            if (!ApplyMeshAndTextures(clone, objPath, modelsDir))
            {
                UnityEngine.Object.Destroy(clone);
                return null;
            }

            Main.Log("ModModels: built custom sheath prefab from " + Path.GetFileName(objPath));
            return clone;
        }

        private static GameObject BuildCustomShrineRocksPrefab()
        {
            var modelsDir = GetModelsDir();
            var objPath = Path.Combine(modelsDir, ShrineRocksFile);
            if (!File.Exists(objPath))
            {
                Main.Log("ModModels: shrine rocks model not found (" + objPath + ").");
                return null;
            }

            var source = ResourcesLibrary.TryGetResource<GameObject>(Guids.FaithBearerWeaponSheathModel, ignorePreloadWarning: true);
            if (source == null) return null;

            var clone = CloneTemplatePrefab(source, "SingingBlade_ShrineRocks");
            if (!ApplyMeshAndTextures(clone, objPath, modelsDir, skipAutoAlign: true))
            {
                UnityEngine.Object.Destroy(clone);
                return null;
            }

            Main.Log("ModModels: built custom shrine rocks prefab from " + ShrineRocksFile);
            return clone;
        }

        private static GameObject CloneTemplatePrefab(GameObject source, string name)
        {
            // Держим шаблоны под неактивным скрытым родителем: сами шаблоны остаются
            // activeSelf == true (поэтому Instantiate в руке/на поясе сразу видим), но
            // в сцене не рендерятся и не запускают Start/Update.
            if (_templateHolder == null)
            {
                _templateHolder = new GameObject("SingingBlade_ModelTemplates");
                _templateHolder.SetActive(false);
                _templateHolder.hideFlags = HideFlags.HideAndDontSave;
                UnityEngine.Object.DontDestroyOnLoad(_templateHolder);
            }

            var clone = UnityEngine.Object.Instantiate(source, _templateHolder.transform, worldPositionStays: false);
            clone.name = name;
            clone.SetActive(true);
            clone.hideFlags = HideFlags.HideAndDontSave;
            return clone;
        }

        private static bool ApplyMeshAndTextures(GameObject prefab, string objPath, string modelsDir, string textureBaseNameOverride = null, bool skipAutoAlign = false)
        {
            var meshFilters = prefab.GetComponentsInChildren<MeshFilter>(includeInactive: true);
            if (meshFilters == null || meshFilters.Length == 0)
            {
                Main.Log("ModModels: no MeshFilter found on cloned prefab " + prefab.name);
                return false;
            }

            var baseName = Path.GetFileNameWithoutExtension(objPath);
            var texBaseName = textureBaseNameOverride ?? baseName;
            var customMesh = ObjMeshLoader.LoadFromFile(objPath, "SingingBlade_" + baseName);
            if (customMesh == null)
            {
                Main.Log("ModModels: failed to parse OBJ " + objPath);
                return false;
            }

            // Если меш уже экспортирован в родных осях WotR (+Y длина, -X изгиб, Z толщина,
            // пивот хвата в (0,0,0)), автовыравнивание не трогает его вообще; иначе
            // подгоняем прокси-меш под эталонные Bounds Faith Bearer.
            // Для BeltHilt и ShrineRocks автовыравнивание пропускаем!
            var b = customMesh.bounds;
            var isBeltHilt = textureBaseNameOverride != null;
            var isNativeWotrAxes = skipAutoAlign || isBeltHilt || (b.size.y > b.size.x && b.size.y > b.size.z && b.size.y > 0.5f && b.size.y < 1.5f);
            if (!isNativeWotrAxes)
            {
                var primaryFilter = meshFilters[0];
                var refBounds = primaryFilter.sharedMesh != null
                    ? primaryFilter.sharedMesh.bounds
                    : new Bounds(Vector3.zero, new Vector3(0.15f, 1.0f, 0.15f));
                ObjMeshLoader.AutoAlignToReferenceBounds(customMesh, refBounds);
            }
            customMesh.hideFlags = HideFlags.HideAndDontSave;

            for (var i = 0; i < meshFilters.Length; i++)
            {
                meshFilters[i].sharedMesh = customMesh;
            }

            // Переставляем локаторы поверхностных эффектов зачарования (Locator_WeaponSurface_00..13,
            // WarheadFX, CenterFX и WeaponTrail) прямо по реальной дуге НАШЕГО клинка (у Faith Bearer
            // клинок загнут в -X и чуть длиннее, из-за чего ауры Магуса сползали вниз мимо острия).
            if (!skipAutoAlign && !isBeltHilt && !baseName.Contains("Sheath"))
            {
                AlignFxLocatorsToMesh(prefab, customMesh);
            }

            // Если рядом лежат PBR-текстуры (BaseName_Albedo.png, _Normal.png, _Mask.png),
            // клонируем родной материал Owlcat и подставляем их в подходящие слоты.
            var albedo = LoadTexture(Path.Combine(modelsDir, texBaseName + "_Albedo.png"), linear: false);
            var normal = LoadTexture(Path.Combine(modelsDir, texBaseName + "_Normal.png"), linear: true);
            var mask = LoadTexture(Path.Combine(modelsDir, texBaseName + "_Mask.png"), linear: true);

            if (albedo != null || normal != null || mask != null)
            {
                var renderers = prefab.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
                foreach (var renderer in renderers)
                {
                    var mats = renderer.sharedMaterials;
                    if (mats == null || mats.Length == 0) continue;

                    var clonedMats = new Material[mats.Length];
                    for (var m = 0; m < mats.Length; m++)
                    {
                        if (mats[m] == null) continue;
                        var mat = new Material(mats[m])
                        {
                            name = "SingingBlade_" + baseName + "_Mat" + m,
                            hideFlags = HideFlags.HideAndDontSave
                        };
                        BindTextureIfPresent(mat, AlbedoProps, albedo);
                        BindTextureIfPresent(mat, NormalProps, normal);
                        BindTextureIfPresent(mat, MaskProps, mask);
                        clonedMats[m] = mat;
                    }
                    renderer.sharedMaterials = clonedMats;
                }
            }

            return true;
        }

        private static void AlignFxLocatorsToMesh(GameObject prefab, Mesh mesh)
        {
            var verts = mesh.vertices;
            if (verts == null || verts.Length == 0) return;

            var b = mesh.bounds;
            var bladeMinY = 0.11f;
            var bladeMaxY = Mathf.Max(bladeMinY + 0.1f, b.max.y - 0.015f);

            // Находит реальный центр X нашего клинка на заданной высоте Y (по вершинам меша).
            float SampleBladeX(float targetY)
            {
                var sumX = 0f;
                var count = 0;
                const float band = 0.035f;
                for (var i = 0; i < verts.Length; i++)
                {
                    if (Mathf.Abs(verts[i].y - targetY) <= band)
                    {
                        sumX += verts[i].x;
                        count++;
                    }
                }
                return count > 0 ? sumX / count : 0f;
            }

            // У Faith Bearer локаторы 00..08 идут вдоль лезвия от острия (0.878) к гарде (0.156),
            // а 09..13 — по гарде и рукояти. Пересчитываем все точки под реальный контур нашего клинка.
            var surfaceBladeYs = new[]
            {
                bladeMaxY,
                Mathf.Lerp(bladeMinY, bladeMaxY, 0.88f),
                Mathf.Lerp(bladeMinY, bladeMaxY, 0.76f),
                Mathf.Lerp(bladeMinY, bladeMaxY, 0.64f),
                Mathf.Lerp(bladeMinY, bladeMaxY, 0.52f),
                Mathf.Lerp(bladeMinY, bladeMaxY, 0.40f),
                Mathf.Lerp(bladeMinY, bladeMaxY, 0.28f),
                Mathf.Lerp(bladeMinY, bladeMaxY, 0.16f),
                Mathf.Lerp(bladeMinY, bladeMaxY, 0.04f)
            };

            for (var i = 0; i < prefab.transform.childCount; i++)
            {
                var child = prefab.transform.GetChild(i);
                var n = child.name;

                if (n.StartsWith("Locator_WeaponSurface_", StringComparison.Ordinal))
                {
                    if (int.TryParse(n.Substring("Locator_WeaponSurface_".Length), out var idx))
                    {
                        if (idx >= 0 && idx < surfaceBladeYs.Length)
                        {
                            var y = surfaceBladeYs[idx];
                            child.localPosition = new Vector3(SampleBladeX(y), y, 0f);
                        }
                        else if (idx == 9)
                        {
                            child.localPosition = new Vector3(-0.075f, 0.095f, 0f);
                        }
                        else if (idx == 10)
                        {
                            child.localPosition = new Vector3(0.075f, 0.095f, 0f);
                        }
                        else if (idx >= 11)
                        {
                            // Убираем лишние локаторы с рукояти внутрь основания клинка, чтобы
                            // ауры стихий Магуса не заливали саму ладонь персонажа.
                            var y = bladeMinY + (idx - 11) * 0.04f;
                            child.localPosition = new Vector3(SampleBladeX(y), y, 0f);
                        }
                    }
                }
                else if (n == "Locator_WeaponWarheadFX_00")
                {
                    var y = Mathf.Lerp(bladeMinY, bladeMaxY, 0.58f);
                    child.localPosition = new Vector3(SampleBladeX(y), y, 0f);
                }
                else if (n == "Locator_WeaponCenterFX_00")
                {
                    var y = Mathf.Lerp(bladeMinY, bladeMaxY, 0.40f);
                    child.localPosition = new Vector3(SampleBladeX(y), y, 0f);
                }
                else if (n == "Locator_WeaponTrail00_Start" || n == "Locator_WeaponTrail00_StartOffset")
                {
                    child.localPosition = new Vector3(SampleBladeX(bladeMinY), bladeMinY, 0f);
                }
                else if (n == "Locator_WeaponTrail00_End")
                {
                    child.localPosition = new Vector3(SampleBladeX(bladeMaxY), bladeMaxY, 0f);
                }
                else if (n == "Locator_WeaponTrail00_EndOffset")
                {
                    var endOffY = bladeMaxY + 0.18f;
                    child.localPosition = new Vector3(SampleBladeX(bladeMaxY), endOffY, 0f);
                }
            }
        }

        private static void BindTextureIfPresent(Material mat, string[] propNames, Texture2D tex)
        {
            if (mat == null || tex == null) return;
            foreach (var prop in propNames)
            {
                if (mat.HasProperty(prop))
                {
                    mat.SetTexture(prop, tex);
                }
            }
        }

        private static Texture2D LoadTexture(string path, bool linear)
        {
            if (!File.Exists(path)) return null;
            try
            {
                var bytes = File.ReadAllBytes(path);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true, linear: linear);
                if (!tex.LoadImage(bytes))
                {
                    UnityEngine.Object.Destroy(tex);
                    return null;
                }
                tex.name = "SingingBlade_" + Path.GetFileNameWithoutExtension(path);
                tex.hideFlags = HideFlags.HideAndDontSave;
                return tex;
            }
            catch (Exception e)
            {
                Main.LogError("ModModels.LoadTexture(" + path + ")", e);
                return null;
            }
        }

        private static string GetModelsDir()
        {
            var dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? ".";
            return Path.Combine(Path.Combine(dir, "Assets"), "Models");
        }
    }
}
