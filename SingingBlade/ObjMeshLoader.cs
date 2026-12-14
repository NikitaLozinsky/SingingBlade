using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace SingingBlade
{
    // Минималистичный рантайм-парсер Wavefront .obj -> UnityEngine.Mesh без внешних
    // зависимостей и без расширения HintPath-сборок.
    //
    // Поддерживает v / vt / vn / f (треугольники, квады и n-гоны через веерную
    // триангуляцию, положительные и отрицательные индексы). При импорте инвертирует
    // ось X и порядок обхода граней (правая система координат OBJ -> левая Unity),
    // а при отсутствии нормалей или тангентов пересчитывает их автоматически.
    internal static class ObjMeshLoader
    {
        public static Mesh LoadFromFile(string path, string meshName = null)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;

            var positions = new List<Vector3>();
            var uvs = new List<Vector2>();
            var normals = new List<Vector3>();

            var outVerts = new List<Vector3>();
            var outUvs = new List<Vector2>();
            var outNormals = new List<Vector3>();
            var outTris = new List<int>();
            var vertexMap = new Dictionary<VertexKey, int>();

            var hasAnyUv = false;
            var hasAnyNormal = false;

            using (var reader = new StreamReader(path))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.Length < 2 || line[0] == '#') continue;

                    var trimmed = line.Trim();
                    if (trimmed.Length < 2) continue;

                    if (trimmed.StartsWith("v ", StringComparison.Ordinal))
                    {
                        var p = SplitWhitespace(trimmed);
                        if (p.Length >= 4)
                        {
                            // OBJ (правая СК) -> Unity (левая СК): инвертируем X.
                            positions.Add(new Vector3(
                                -ParseFloat(p[1]),
                                ParseFloat(p[2]),
                                ParseFloat(p[3])));
                        }
                    }
                    else if (trimmed.StartsWith("vt ", StringComparison.Ordinal))
                    {
                        var p = SplitWhitespace(trimmed);
                        if (p.Length >= 3)
                        {
                            uvs.Add(new Vector2(ParseFloat(p[1]), ParseFloat(p[2])));
                        }
                    }
                    else if (trimmed.StartsWith("vn ", StringComparison.Ordinal))
                    {
                        var p = SplitWhitespace(trimmed);
                        if (p.Length >= 4)
                        {
                            normals.Add(new Vector3(
                                -ParseFloat(p[1]),
                                ParseFloat(p[2]),
                                ParseFloat(p[3])));
                        }
                    }
                    else if (trimmed.StartsWith("f ", StringComparison.Ordinal))
                    {
                        var p = SplitWhitespace(trimmed);
                        if (p.Length < 4) continue;

                        var faceIndices = new int[p.Length - 1];
                        var valid = true;
                        for (var i = 1; i < p.Length; i++)
                        {
                            var key = ParseFaceVertex(p[i], positions.Count, uvs.Count, normals.Count);
                            if (key.V < 0 || key.V >= positions.Count)
                            {
                                valid = false;
                                break;
                            }

                            if (!vertexMap.TryGetValue(key, out var idx))
                            {
                                idx = outVerts.Count;
                                vertexMap[key] = idx;
                                outVerts.Add(positions[key.V]);

                                if (key.Vt >= 0 && key.Vt < uvs.Count)
                                {
                                    outUvs.Add(uvs[key.Vt]);
                                    hasAnyUv = true;
                                }
                                else
                                {
                                    outUvs.Add(Vector2.zero);
                                }

                                if (key.Vn >= 0 && key.Vn < normals.Count)
                                {
                                    outNormals.Add(normals[key.Vn]);
                                    hasAnyNormal = true;
                                }
                                else
                                {
                                    outNormals.Add(Vector3.up);
                                }
                            }

                            faceIndices[i - 1] = idx;
                        }

                        if (!valid) continue;

                        // Веерная триангуляция с обратным обходом (из-за инверсии X).
                        for (var i = 1; i + 1 < faceIndices.Length; i++)
                        {
                            outTris.Add(faceIndices[0]);
                            outTris.Add(faceIndices[i + 1]);
                            outTris.Add(faceIndices[i]);
                        }
                    }
                }
            }

            if (outVerts.Count == 0 || outTris.Count == 0) return null;

            var mesh = new Mesh
            {
                name = meshName ?? Path.GetFileNameWithoutExtension(path),
                indexFormat = outVerts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16
            };

            mesh.SetVertices(outVerts);
            if (hasAnyUv)
            {
                mesh.SetUVs(0, outUvs);
            }
            if (hasAnyNormal)
            {
                mesh.SetNormals(outNormals);
            }

            mesh.SetTriangles(outTris, 0);

            if (!hasAnyNormal)
            {
                mesh.RecalculateNormals();
            }

            if (hasAnyUv)
            {
                mesh.RecalculateTangents();
            }

            mesh.RecalculateBounds();
            return mesh;
        }

        // Выравнивает прокси-меш по доминирующей оси и масштабу эталонного Bounds
        // (пока не снят финальный дамп осей Faith Bearer). Для финальных ассетов,
        // экспортированных сразу в осях WotR, эту подгонку можно отключить.
        public static void AutoAlignToReferenceBounds(Mesh mesh, Bounds referenceBounds)
        {
            if (mesh == null) return;
            var src = mesh.bounds;
            var srcMax = MaxAxisLength(src.size, out var srcAxis);
            var dstMax = MaxAxisLength(referenceBounds.size, out var dstAxis);
            if (srcMax < 1e-4f || dstMax < 1e-4f) return;

            var srcDir = AxisDirection(src, srcAxis);
            var dstDir = AxisDirection(referenceBounds, dstAxis);
            var rot = Quaternion.FromToRotation(srcDir, dstDir);
            var scale = dstMax / srcMax;

            var verts = mesh.vertices;
            var norms = mesh.normals;
            for (var i = 0; i < verts.Length; i++)
            {
                verts[i] = rot * (verts[i] * scale);
                if (norms != null && i < norms.Length)
                {
                    norms[i] = (rot * norms[i]).normalized;
                }
            }

            // Мягко совмещаем центры по длинной оси, сохраняя хват около (0,0,0).
            mesh.vertices = verts;
            if (norms != null && norms.Length == verts.Length)
            {
                mesh.normals = norms;
            }
            mesh.RecalculateBounds();

            var aligned = mesh.bounds;
            var delta = referenceBounds.center - aligned.center;
            for (var i = 0; i < verts.Length; i++)
            {
                verts[i] += delta;
            }

            mesh.vertices = verts;
            mesh.RecalculateBounds();
        }

        private static float MaxAxisLength(Vector3 size, out int axis)
        {
            if (size.x >= size.y && size.x >= size.z) { axis = 0; return size.x; }
            if (size.y >= size.x && size.y >= size.z) { axis = 1; return size.y; }
            axis = 2;
            return size.z;
        }

        private static Vector3 AxisDirection(Bounds b, int axis)
        {
            switch (axis)
            {
                case 0: return b.center.x >= 0f ? Vector3.right : Vector3.left;
                case 1: return b.center.y >= 0f ? Vector3.up : Vector3.down;
                default: return b.center.z >= 0f ? Vector3.forward : Vector3.back;
            }
        }

        private static string[] SplitWhitespace(string s)
        {
            return s.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private static float ParseFloat(string s)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0f;
        }

        private static VertexKey ParseFaceVertex(string token, int vCount, int vtCount, int vnCount)
        {
            var parts = token.Split('/');
            var v = ResolveIndex(parts.Length > 0 ? parts[0] : "", vCount);
            var vt = ResolveIndex(parts.Length > 1 ? parts[1] : "", vtCount);
            var vn = ResolveIndex(parts.Length > 2 ? parts[2] : "", vnCount);
            return new VertexKey(v, vt, vn);
        }

        private static int ResolveIndex(string raw, int count)
        {
            if (string.IsNullOrEmpty(raw)) return -1;
            if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var idx)) return -1;
            return idx < 0 ? count + idx : idx - 1;
        }

        private readonly struct VertexKey : IEquatable<VertexKey>
        {
            public readonly int V;
            public readonly int Vt;
            public readonly int Vn;

            public VertexKey(int v, int vt, int vn)
            {
                V = v;
                Vt = vt;
                Vn = vn;
            }

            public bool Equals(VertexKey other) => V == other.V && Vt == other.Vt && Vn == other.Vn;
            public override bool Equals(object obj) => obj is VertexKey other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    var h = V;
                    h = (h * 397) ^ Vt;
                    h = (h * 397) ^ Vn;
                    return h;
                }
            }
        }
    }
}
