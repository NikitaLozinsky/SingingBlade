using System;
using System.Collections.Generic;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.View.Equipment;
using UnityEngine;
using UnityEngine.Rendering;

namespace SingingBlade
{
    // Собственный уникальный визуальный эффект на самом «Поющем клинке» на время действия
    // способности «Дотянуться до звёзд» (Карточка 07).
    //
    // Вместо переиспользования ванильного жёлтого «Святого/Сияющего» зачарования рисует
    // прямо вдоль изогнутого лезвия собственную 4-слойную звёздную композицию Элизиума:
    //  1. 16 парящих 3D-кристаллов 4-лучевых звёзд (ледяно-белых, небесно-голубых и аметистовых),
    //     плавно поднимающихся по спирали вдоль реальной кривизны клинка и мерцающих в разнофазе.
    //  2. Две тонкие светящиеся нити-спирали созвездий, обвивающие лезвие (отсылка к вышивке
    //     созвездий на ножнах и струнам клинка).
    //  3. Тонкую звёздную дугу вдоль режущей кромки с мягким дыханием яркости.
    //  4. Прохладный небесно-аметистовый точечный свет в центре клинка.
    //
    // Использует родной шейдер Owlcat/Lit с HDR-эмиссией (_Emission = 1, _EmissionColorScale),
    // поэтому гарантированно работает в Owlcat SRP с нативным Bloom без «розовых» материалов
    // и без добавления новых HintPath-зависимостей в .csproj.
    public class ReachForStarsBladeVfxComponent : UnitBuffComponentDelegate,
        IUnitActiveEquipmentSetHandler,
        IUnitEquipmentHandler
    {
        protected override void OnTurnOn()
        {
            SingingBladeTelemetry.ReachForStarsActivations++;
            AttachToWielder(Owner, "OnTurnOn");
        }

        protected override void OnActivate()
        {
            AttachToWielder(Owner, "OnActivate");
        }

        protected override void OnDeactivate()
        {
            DetachFromWielder(Owner, "OnDeactivate");
        }

        public void HandleUnitChangeActiveEquipmentSet(UnitDescriptor unit)
        {
            if (unit?.Unit != Owner) return;
            AttachToWielder(Owner, "ChangeEquipmentSet");
        }

        public void HandleEquipmentSlotUpdated(ItemSlot slot, ItemEntity previousItem)
        {
            if (slot?.Owner?.Unit != Owner) return;
            AttachToWielder(Owner, "EquipmentSlotUpdated");
        }

        internal static void AttachToWielder(UnitEntityData unit, string reason)
        {
            try
            {
                if (unit?.View?.HandsEquipment == null) return;

                var bladeBlueprint = ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(Guids.ItemGuid);
                if (bladeBlueprint == null) return;

                var activeSet = unit.View.HandsEquipment.GetSelectedWeaponSet();
                if (activeSet == null) return;

                // Не пересоздаём эффект впустую, если он уже висит на актуальной модели клинка в руке
                // (например, когда OnActivate и OnTurnOn идут подряд в один кадр).
                if (AlreadyAttachedToActiveHand(activeSet.MainHand, bladeBlueprint)
                    || AlreadyAttachedToActiveHand(activeSet.OffHand, bladeBlueprint))
                {
                    return;
                }

                DetachFromWielder(unit, "ReattachCleanup:" + reason);

                var attachedCount = 0;
                if (TryAttachToSlot(activeSet.MainHand, bladeBlueprint, unit, "MainHand", reason)) attachedCount++;
                if (TryAttachToSlot(activeSet.OffHand, bladeBlueprint, unit, "OffHand", reason)) attachedCount++;

                if (attachedCount == 0)
                {
                    SingingBladeTelemetry.Info("StarlightVfx", $"No in-hand Singing Blade VisualModel found on '{unit.CharacterName}' during {reason}.");
                }
            }
            catch (Exception e)
            {
                SingingBladeTelemetry.StarlightVfxErrors++;
                Main.LogError("ReachForStarsBladeVfxComponent.AttachToWielder", e);
            }
        }

        private static bool AlreadyAttachedToActiveHand(UnitViewHandSlotData slotData, BlueprintItemWeapon bladeBlueprint)
        {
            if (slotData == null || slotData.VisualModel == null) return false;
            var item = slotData.VisibleItem as ItemEntityWeapon;
            if (item == null || item.Blueprint != bladeBlueprint) return false;
            if (IsBeltHiltProxy(slotData)) return false;
            return slotData.VisualModel.GetComponentInChildren<StarlightBladeVfxBehaviour>(includeInactive: true) != null;
        }

        private static bool IsBeltHiltProxy(UnitViewHandSlotData slotData)
        {
            return !slotData.IsInHand
                || (slotData.VisualModel != null && slotData.VisualModel.name.IndexOf("BeltHilt", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        internal static void DetachFromWielder(UnitEntityData unit, string reason)
        {
            try
            {
                if (unit?.View == null) return;
                var existing = unit.View.GetComponentsInChildren<StarlightBladeVfxBehaviour>(includeInactive: true);
                if (existing == null || existing.Length == 0) return;

                for (var i = 0; i < existing.Length; i++)
                {
                    if (existing[i] == null) continue;
                    UnityEngine.Object.Destroy(existing[i].gameObject);
                    SingingBladeTelemetry.StarlightVfxDetached++;
                }

                SingingBladeTelemetry.Info("StarlightVfx", $"Detached {existing.Length} blade VFX instance(s) from '{unit.CharacterName}' ({reason}).");
            }
            catch (Exception e)
            {
                SingingBladeTelemetry.StarlightVfxErrors++;
                Main.LogError("ReachForStarsBladeVfxComponent.DetachFromWielder", e);
            }
        }

        private static bool TryAttachToSlot(
            UnitViewHandSlotData slotData,
            BlueprintItemWeapon bladeBlueprint,
            UnitEntityData unit,
            string handName,
            string reason)
        {
            if (slotData == null || slotData.VisualModel == null) return false;
            var item = slotData.VisibleItem as ItemEntityWeapon;
            if (item == null || item.Blueprint != bladeBlueprint) return false;
            // Не вешаем звёздное созвездие на пустую рукоять в ножнах на поясе (BeltHilt) —
            // эффект рисуется именно на вытащенном лезвии клинка.
            if (IsBeltHiltProxy(slotData)) return false;

            var visualModel = slotData.VisualModel;
            var vfxRoot = new GameObject("SingingBlade_StarlightVfx");
            vfxRoot.transform.SetParent(visualModel.transform, worldPositionStays: false);
            vfxRoot.transform.localPosition = Vector3.zero;
            vfxRoot.transform.localRotation = Quaternion.identity;
            vfxRoot.transform.localScale = Vector3.one;

            var behaviour = vfxRoot.AddComponent<StarlightBladeVfxBehaviour>();
            behaviour.Initialize(visualModel);

            SingingBladeTelemetry.StarlightVfxAttached++;
            var info = $"unit='{unit.CharacterName}', hand={handName}, model='{visualModel.name}', shader='{behaviour.ResolvedShaderName}', reason={reason}";
            SingingBladeTelemetry.LastStarlightVfxInfo = info;
            SingingBladeTelemetry.Info("StarlightVfx", "Attached custom starlight constellation VFX: " + info);
            return true;
        }
    }

    // Рантайм-контроллер анимации звёздного созвездия на клинке.
    // Все созданные Mesh / Material / Texture2D освобождаются в OnDestroy().
    internal sealed class StarlightBladeVfxBehaviour : MonoBehaviour
    {
        private sealed class StarOrbit
        {
            public Transform Transform;
            public float BaseT;          // 0..1 вдоль длины клинка
            public float SpeedT;         // скорость плавного подъёма к острию
            public float AngleOffset;    // начальный угол вокруг оси клинка
            public float AngularSpeed;   // скорость вращения
            public float Radius;         // дистанция от оси клинка
            public float BaseScale;      // базовый размер звезды
            public float PulseFreq;      // частота мерцания
            public float PulsePhase;     // фаза мерцания
            public float SpinSpeed;      // собственное вращение кристалла
        }

        private const int StarCount = 16;
        private const int CurveSamples = 20;

        private readonly List<UnityEngine.Object> _ownedResources = new List<UnityEngine.Object>();
        private readonly List<StarOrbit> _stars = new List<StarOrbit>();
        private readonly float[] _curveX = new float[CurveSamples];

        private float _bladeMinY = 0.13f;
        private float _bladeMaxY = 0.89f;
        private Transform _spiralA;
        private Transform _spiralB;
        private Transform _edgeArc;
        private Light _glowLight;
        private Material _matCyan;
        private Material _matAmethyst;
        private Material _matWhite;
        private float _elapsed;

        public string ResolvedShaderName { get; private set; } = "<none>";

        public void Initialize(GameObject weaponVisualModel)
        {
            SampleBladeCurve(weaponVisualModel);

            var shader = ResolveOwlcatShader(weaponVisualModel);
            ResolvedShaderName = shader != null ? shader.name : "<null>";

            var whiteTex = CreateSolidTexture(Color.white);
            _matWhite = CreateStarlightMaterial(shader, whiteTex, new Color(0.92f, 0.98f, 1.00f, 1f), emissionScale: 5.5f);
            _matCyan = CreateStarlightMaterial(shader, whiteTex, new Color(0.32f, 0.78f, 1.00f, 1f), emissionScale: 4.8f);
            _matAmethyst = CreateStarlightMaterial(shader, whiteTex, new Color(0.72f, 0.36f, 1.00f, 1f), emissionScale: 4.5f);

            var starMesh = BuildFourPointStarMesh();
            var spiralMeshA = BuildHelixFilamentMesh(turns: 1.65f, radius: 0.048f, thickness: 0.0045f, phaseRad: 0f);
            var spiralMeshB = BuildHelixFilamentMesh(turns: 1.65f, radius: 0.042f, thickness: 0.0038f, phaseRad: Mathf.PI);
            var edgeArcMesh = BuildEdgeCrescentMesh(offsetX: 0.018f, thickness: 0.0075f);

            // 1. Светящаяся звёздная дуга вдоль режущей кромки клинка.
            _edgeArc = CreateMeshChild("StarlightEdgeArc", edgeArcMesh, _matCyan).transform;

            // 2. Две тонкие светящиеся нити-спирали созвездий (голубая + аметистовая).
            _spiralA = CreateMeshChild("ConstellationSpiralA", spiralMeshA, _matWhite).transform;
            _spiralB = CreateMeshChild("ConstellationSpiralB", spiralMeshB, _matAmethyst).transform;

            // 3. 16 четырёхлучевых звёздных кристаллов разного цвета и фазы мерцания.
            var rng = new System.Random(7731);
            for (var i = 0; i < StarCount; i++)
            {
                var mat = (i % 3 == 0) ? _matWhite : ((i % 3 == 1) ? _matCyan : _matAmethyst);
                var starGo = CreateMeshChild($"StarCrystal_{i:00}", starMesh, mat);

                var orbit = new StarOrbit
                {
                    Transform = starGo.transform,
                    BaseT = (float)i / StarCount,
                    SpeedT = 0.22f + (float)rng.NextDouble() * 0.20f,
                    AngleOffset = (float)(rng.NextDouble() * Math.PI * 2.0),
                    AngularSpeed = (i % 2 == 0 ? 1f : -1f) * (1.2f + (float)rng.NextDouble() * 1.4f),
                    Radius = 0.032f + (float)rng.NextDouble() * 0.046f,
                    BaseScale = 0.014f + (float)rng.NextDouble() * 0.015f,
                    PulseFreq = 3.2f + (float)rng.NextDouble() * 3.8f,
                    PulsePhase = (float)(rng.NextDouble() * Math.PI * 2.0),
                    SpinSpeed = 90f + (float)rng.NextDouble() * 140f
                };
                _stars.Add(orbit);
            }

            // 4. Прохладный небесно-аметистовый свет в центре лезвия.
            var lightGo = new GameObject("StarlightBladeGlow");
            lightGo.transform.SetParent(transform, worldPositionStays: false);
            var midY = Mathf.Lerp(_bladeMinY, _bladeMaxY, 0.52f);
            lightGo.transform.localPosition = new Vector3(EvalCurveX(0.52f), midY, 0f);
            _glowLight = lightGo.AddComponent<Light>();
            _glowLight.type = LightType.Point;
            _glowLight.color = new Color(0.55f, 0.72f, 1.0f);
            _glowLight.intensity = 1.85f;
            _glowLight.range = 2.6f;
            _glowLight.shadows = LightShadows.None;

            UpdateVisuals(0f);
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            UpdateVisuals(_elapsed);
        }

        private void UpdateVisuals(float t)
        {
            // Плавный подъём и мерцание всех 16 четырёхлучевых звёзд вдоль реальной кривизны клинка.
            for (var i = 0; i < _stars.Count; i++)
            {
                var s = _stars[i];
                if (s.Transform == null) continue;

                var frac = (s.BaseT + t * s.SpeedT) % 1.0f;
                var y = Mathf.Lerp(_bladeMinY, _bladeMaxY, frac);
                var cx = EvalCurveX(frac);

                // Плавное затухание размера у самой гарды и у самого острия, чтобы звёзды
                // рождались из гарды и таяли в звёздной пыли за остриём.
                var envelope = Mathf.Sin(frac * Mathf.PI);
                var twinkle = 0.65f + 0.35f * Mathf.Sin(t * s.PulseFreq + s.PulsePhase);
                var scale = s.BaseScale * (0.35f + 0.95f * envelope) * twinkle;

                var ang = s.AngleOffset + t * s.AngularSpeed;
                var radius = s.Radius * (0.65f + 0.55f * envelope);
                var lx = cx + Mathf.Cos(ang) * radius * 0.85f;
                var lz = Mathf.Sin(ang) * radius;

                s.Transform.localPosition = new Vector3(lx, y, lz);
                s.Transform.localRotation = Quaternion.Euler(t * s.SpinSpeed * 0.4f, t * s.SpinSpeed, ang * Mathf.Rad2Deg * 0.5f);
                s.Transform.localScale = Vector3.one * scale;
            }

            // Мягкое «дыхание» звёздной дуги и нитей созвездий.
            var breathe = 1.0f + 0.14f * Mathf.Sin(t * 4.2f);
            if (_edgeArc != null)
            {
                _edgeArc.localScale = new Vector3(1f, 1f, breathe);
            }
            if (_spiralA != null)
            {
                _spiralA.localScale = new Vector3(1f, 1f, 0.92f + 0.16f * Mathf.Sin(t * 3.1f));
            }
            if (_spiralB != null)
            {
                _spiralB.localScale = new Vector3(1f, 1f, 0.92f + 0.16f * Mathf.Cos(t * 2.7f));
            }
            if (_glowLight != null)
            {
                _glowLight.intensity = 1.65f + 0.45f * Mathf.Sin(t * 4.8f);
            }
        }

        private void OnDestroy()
        {
            for (var i = 0; i < _ownedResources.Count; i++)
            {
                if (_ownedResources[i] != null)
                {
                    Destroy(_ownedResources[i]);
                }
            }
            _ownedResources.Clear();
            _stars.Clear();
        }

        private void SampleBladeCurve(GameObject weaponVisualModel)
        {
            // По умолчанию — точная кривая нашего скимитара SingingBlade.
            for (var i = 0; i < CurveSamples; i++)
            {
                var frac = (float)i / (CurveSamples - 1);
                _curveX[i] = 0.045f * Mathf.Pow(frac, 1.8f);
            }

            if (weaponVisualModel == null) return;
            var mf = weaponVisualModel.GetComponentInChildren<MeshFilter>(includeInactive: true);
            var mesh = mf != null ? mf.sharedMesh : null;
            if (mesh == null || !mesh.isReadable) return;

            var verts = mesh.vertices;
            if (verts == null || verts.Length == 0) return;

            var b = mesh.bounds;
            _bladeMinY = Mathf.Max(0.11f, b.min.y + b.size.y * 0.28f);
            _bladeMaxY = Mathf.Max(_bladeMinY + 0.25f, b.max.y - 0.01f);

            for (var i = 0; i < CurveSamples; i++)
            {
                var frac = (float)i / (CurveSamples - 1);
                var targetY = Mathf.Lerp(_bladeMinY, _bladeMaxY, frac);
                var sumX = 0f;
                var count = 0;
                for (var v = 0; v < verts.Length; v++)
                {
                    if (Mathf.Abs(verts[v].y - targetY) <= 0.035f)
                    {
                        sumX += verts[v].x;
                        count++;
                    }
                }
                if (count > 0)
                {
                    _curveX[i] = sumX / count;
                }
            }
        }

        private float EvalCurveX(float frac)
        {
            var clamped = Mathf.Clamp01(frac) * (CurveSamples - 1);
            var idx = Mathf.Clamp(Mathf.FloorToInt(clamped), 0, CurveSamples - 2);
            var t = clamped - idx;
            return Mathf.Lerp(_curveX[idx], _curveX[idx + 1], t);
        }

        private Shader ResolveOwlcatShader(GameObject weaponVisualModel)
        {
            if (weaponVisualModel != null)
            {
                var mr = weaponVisualModel.GetComponentInChildren<MeshRenderer>(includeInactive: true);
                if (mr?.sharedMaterial?.shader != null)
                {
                    return mr.sharedMaterial.shader;
                }
            }

            return Shader.Find("Owlcat/Lit")
                ?? Shader.Find("Sprites/Default")
                ?? Shader.Find("Standard");
        }

        private Texture2D CreateSolidTexture(Color color)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
            tex.SetPixels(new[] { color, color, color, color });
            tex.Apply();
            tex.hideFlags = HideFlags.HideAndDontSave;
            _ownedResources.Add(tex);
            return tex;
        }

        private Material CreateStarlightMaterial(Shader shader, Texture2D whiteTex, Color color, float emissionScale)
        {
            var mat = new Material(shader)
            {
                name = "SingingBlade_StarlightVfxMat",
                hideFlags = HideFlags.HideAndDontSave
            };

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", whiteTex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", whiteTex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Roughness")) mat.SetFloat("_Roughness", 0.05f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_DoubleSided")) mat.SetFloat("_DoubleSided", 1f);
            if (mat.HasProperty("_Emission")) mat.SetFloat("_Emission", 1f);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", color * emissionScale);
            if (mat.HasProperty("_EmissionColorFactor")) mat.SetFloat("_EmissionColorFactor", 1f);
            if (mat.HasProperty("_EmissionColorScale")) mat.SetFloat("_EmissionColorScale", emissionScale);

            mat.DisableKeyword("_NORMALMAP");
            mat.DisableKeyword("_MASKSMAP");
            mat.EnableKeyword("_EMISSION");
            mat.EnableKeyword("_DOUBLESIDED_ON");

            _ownedResources.Add(mat);
            return mat;
        }

        private GameObject CreateMeshChild(string childName, Mesh mesh, Material mat)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, worldPositionStays: false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            go.layer = gameObject.layer;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        // Настоящая 3D-звезда с 6 острыми лучами (вытянутые по X/Y, тонкая по Z — читается
        // с любого ракурса камеры как острая сияющая 4-лучевая звезда созвездия).
        private Mesh BuildFourPointStarMesh()
        {
            var mesh = new Mesh { name = "SingingBlade_FourPointStar", hideFlags = HideFlags.HideAndDontSave };

            const float outer = 1.0f;
            const float inner = 0.24f;
            const float depth = 0.28f;

            var verts = new List<Vector3>
            {
                new Vector3(0f, 0f, depth),   // 0: front center
                new Vector3(0f, 0f, -depth),  // 1: back center
            };

            // 8 точек звёздного контура (чередование острых лучей и внутренних впадин)
            for (var i = 0; i < 8; i++)
            {
                var ang = i * Mathf.PI * 0.25f;
                var r = (i % 2 == 0) ? outer : inner;
                verts.Add(new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r, 0f));
            }

            var tris = new List<int>();
            for (var i = 0; i < 8; i++)
            {
                var cur = 2 + i;
                var next = 2 + ((i + 1) % 8);
                // Передняя грань
                tris.Add(0); tris.Add(cur); tris.Add(next);
                // Задняя грань
                tris.Add(1); tris.Add(next); tris.Add(cur);
            }

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _ownedResources.Add(mesh);
            return mesh;
        }

        // Тонкая 3D-нить созвездия, обвивающая клинок по спирали от гарды к острию.
        private Mesh BuildHelixFilamentMesh(float turns, float radius, float thickness, float phaseRad)
        {
            const int segments = 36;
            var points = new Vector3[segments + 1];
            for (var i = 0; i <= segments; i++)
            {
                var frac = (float)i / segments;
                var y = Mathf.Lerp(_bladeMinY, _bladeMaxY, frac);
                var cx = EvalCurveX(frac);
                var env = Mathf.Sin(frac * Mathf.PI);
                var r = radius * (0.35f + 0.75f * env);
                var ang = phaseRad + frac * turns * Mathf.PI * 2f;
                points[i] = new Vector3(cx + Mathf.Cos(ang) * r * 0.85f, y, Mathf.Sin(ang) * r);
            }

            return BuildTubeAlongPolyline("SingingBlade_StarHelix", points, thickness);
        }

        // Тонкая светящаяся дуга вдоль режущей кромки скимитара.
        private Mesh BuildEdgeCrescentMesh(float offsetX, float thickness)
        {
            const int segments = 24;
            var points = new Vector3[segments + 1];
            for (var i = 0; i <= segments; i++)
            {
                var frac = (float)i / segments;
                var y = Mathf.Lerp(_bladeMinY + 0.02f, _bladeMaxY + 0.015f, frac);
                var cx = EvalCurveX(frac);
                var flare = Mathf.Sin(frac * Mathf.PI);
                points[i] = new Vector3(cx + offsetX * (0.5f + 0.9f * flare), y, 0f);
            }

            return BuildTubeAlongPolyline("SingingBlade_StarEdgeArc", points, thickness);
        }

        private Mesh BuildTubeAlongPolyline(string meshName, Vector3[] points, float radius)
        {
            var mesh = new Mesh { name = meshName, hideFlags = HideFlags.HideAndDontSave };
            const int sides = 4; // 4-гранный ромбический профиль — суперлёгкий и чёткий
            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (var i = 0; i < points.Length; i++)
            {
                var frac = (float)i / (points.Length - 1);
                var taper = Mathf.Sin(frac * Mathf.PI);
                var r = radius * (0.25f + 0.95f * taper);

                Vector3 tangent;
                if (i == 0) tangent = (points[1] - points[0]).normalized;
                else if (i == points.Length - 1) tangent = (points[i] - points[i - 1]).normalized;
                else tangent = (points[i + 1] - points[i - 1]).normalized;

                var sideA = Vector3.Cross(tangent, Vector3.forward);
                if (sideA.sqrMagnitude < 0.001f) sideA = Vector3.Cross(tangent, Vector3.right);
                sideA.Normalize();
                var sideB = Vector3.Cross(tangent, sideA).normalized;

                for (var s = 0; s < sides; s++)
                {
                    var ang = s * Mathf.PI * 2f / sides;
                    var offset = (sideA * Mathf.Cos(ang) + sideB * Mathf.Sin(ang)) * r;
                    verts.Add(points[i] + offset);
                }
            }

            for (var i = 0; i < points.Length - 1; i++)
            {
                var rowA = i * sides;
                var rowB = (i + 1) * sides;
                for (var s = 0; s < sides; s++)
                {
                    var sn = (s + 1) % sides;
                    tris.Add(rowA + s); tris.Add(rowB + s); tris.Add(rowB + sn);
                    tris.Add(rowA + s); tris.Add(rowB + sn); tris.Add(rowA + sn);
                }
            }

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _ownedResources.Add(mesh);
            return mesh;
        }
    }
}
