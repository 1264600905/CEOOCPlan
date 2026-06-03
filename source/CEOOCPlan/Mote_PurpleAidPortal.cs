using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace CEOOCPlan
{
    public class Mote_PurpleAidPortal : Mote
    {
        private const float OpenDuration = 0.28f;
        private const float HoldDuration = 0.22f;
        private const float CloseDuration = 0.28f;
        private const float TotalDuration = OpenDuration + HoldDuration + CloseDuration;

        private const int EyeSegments = 128;
        private const int CircleSegments = 96;
        private const int FeatherLayers = 3;

        private static readonly Color EyeColor = Color.black;
        private static readonly Color EyeFeatherColor = new Color(0f, 0f, 0f, 0.16f);
        private static readonly Color IrisColor = new Color(0.78f, 0.08f, 0.12f, 1f);
        private static readonly Color IrisFeatherColor = new Color(0.78f, 0.08f, 0.12f, 1f);
        private static readonly Color SlitColor = Color.black;
        private static readonly Color SlitFeatherColor = Color.black;

        private static Mesh eyeMesh;
        private static readonly Dictionary<int, Mesh> CircleMeshCache = new Dictionary<int, Mesh>();
        private static Mesh slitMesh;
        private static Material eyeMaterial;
        private static Material eyeFeatherMaterial;
        private static Material irisMaterial;
        private static Material irisFeatherMaterial;
        private static Material slitMaterial;
        private static Material slitFeatherMaterial;

        public Pawn Caster;
        public IntVec3 MineCell;

        private float age;
        private bool mineSpawned;

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);

            if (eyeMaterial == null)
            {
                eyeMaterial = SolidColorMaterials.NewSolidColorMaterial(EyeColor, ShaderDatabase.Mote);
                eyeFeatherMaterial = SolidColorMaterials.NewSolidColorMaterial(EyeFeatherColor, ShaderDatabase.Mote);
                irisMaterial = SolidColorMaterials.NewSolidColorMaterial(IrisColor, ShaderDatabase.Mote);
                irisFeatherMaterial = SolidColorMaterials.NewSolidColorMaterial(IrisFeatherColor, ShaderDatabase.Mote);
                slitMaterial = SolidColorMaterials.NewSolidColorMaterial(SlitColor, ShaderDatabase.Mote);
                slitFeatherMaterial = SolidColorMaterials.NewSolidColorMaterial(SlitFeatherColor, ShaderDatabase.Mote);
            }

            if (eyeMesh == null)
            {
                eyeMesh = BuildEyeMesh(EyeSegments);
            }

            if (slitMesh == null)
            {
                slitMesh = BuildSlitMesh(28);
            }
        }

        protected override void Tick()
        {
            base.Tick();
            if (Destroyed)
            {
                return;
            }

            age += 1f / 60f;

            if (!mineSpawned && age >= OpenDuration)
            {
                SpawnMine();
                mineSpawned = true;
            }

            if (age >= TotalDuration)
            {
                Destroy();
            }
        }

        private void SpawnMine()
        {
            if (Caster == null || Map == null)
            {
                return;
            }

            ThingDef mineDef = DefDatabase<ThingDef>.GetNamedSilentFail("CEO_PurpleAidMine");
            if (mineDef == null)
            {
                return;
            }

            IntVec3 cell = MineCell.IsValid ? MineCell : Position;
            if (!cell.InBounds(Map) || !cell.Standable(Map))
            {
                cell = CellFinder.RandomClosewalkCellNear(cell, Map, 2);
            }

            Building_PurpleAidMine mine = (Building_PurpleAidMine)ThingMaker.MakeThing(mineDef);
            mine.SetOwner(Caster);
            GenSpawn.Spawn(mine, cell, Map);
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            if (eyeMaterial == null || irisMaterial == null || slitMaterial == null || eyeMesh == null || slitMesh == null)
            {
                return;
            }

            float openness = GetOpenness();
            if (openness <= 0.001f)
            {
                return;
            }

            float alpha = Mathf.Clamp01(openness * 1.12f);
            float pulse = 1f + Mathf.Sin(age * 13f) * 0.012f;
            float irisReveal = Mathf.InverseLerp(0.02f, 0.14f, openness);
            float slitReveal = Mathf.InverseLerp(0.05f, 0.18f, openness);

            Vector3 pos = drawLoc;
            pos.y = def.altitudeLayer.AltitudeFor();

            float baseSize = Mathf.Max(ExactScale.x, 0.1f);
            float eyeWidth = baseSize * 2.44f;
            float eyeHeight = baseSize * 0.96f * openness * pulse;

            if (eyeHeight <= 0.01f)
            {
                return;
            }

            DrawFeatheredMesh(
                eyeMesh,
                pos + new Vector3(0f, 0.0010f, 0f),
                eyeWidth,
                eyeHeight,
                eyeMaterial,
                eyeFeatherMaterial,
                alpha);

            if (irisReveal > 0.001f)
            {
                float eyeHalfWidth = eyeWidth * 0.5f;
                float eyeHalfHeight = eyeHeight * 0.5f;
                float circleRadiusLimit = Mathf.Min(baseSize * 0.22f, eyeHalfHeight * 0.62f);

                for (int i = 1; i <= 8; i++)
                {
                    float sample = i / 9f;
                    float sampleX = circleRadiusLimit * sample;
                    float eyeLimit = eyeHalfHeight * EvaluateEyeProfile(sampleX / eyeHalfWidth);
                    float circleFactor = Mathf.Sqrt(Mathf.Max(0.001f, 1f - sample * sample));
                    circleRadiusLimit = Mathf.Min(circleRadiusLimit, eyeLimit / circleFactor);
                }

                float irisDiameter = circleRadiusLimit * 2f * Mathf.Lerp(0.9f, 1f, irisReveal);
                DrawFeatheredMesh(
                    GetCircleMesh(CircleSegments),
                    pos + new Vector3(0f, 0.0022f, 0f),
                    irisDiameter,
                    irisDiameter,
                    irisMaterial,
                    irisFeatherMaterial,
                    alpha * irisReveal);
            }

            if (slitReveal > 0.001f)
            {
                float pupilDiameter = Mathf.Min(baseSize * 0.14f, Mathf.Min(eyeWidth, eyeHeight) * 0.18f) * Mathf.Lerp(0.92f, 1f, slitReveal);
                DrawFeatheredMesh(
                    GetCircleMesh(CircleSegments),
                    pos + new Vector3(0f, 0.0034f, 0f),
                    pupilDiameter,
                    pupilDiameter,
                    slitMaterial,
                    slitFeatherMaterial,
                    alpha * slitReveal);
            }
        }

        private float GetOpenness()
        {
            if (age < OpenDuration)
            {
                return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / OpenDuration));
            }

            if (age < OpenDuration + HoldDuration)
            {
                return 1f;
            }

            return Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((age - OpenDuration - HoldDuration) / CloseDuration));
        }

        private static void DrawFeatheredMesh(Mesh mesh, Vector3 center, float width, float height, Material coreMaterial, Material featherMaterial, float alpha)
        {
            if (mesh == null || coreMaterial == null || featherMaterial == null || width <= 0.001f || height <= 0.001f || alpha <= 0.001f)
            {
                return;
            }

            for (int i = FeatherLayers; i >= 1; i--)
            {
                float scale = 1f + i * 0.014f;
                float layerAlpha = alpha * 0.12f * (1f - (i - 1f) / FeatherLayers);
                if (layerAlpha <= 0.001f)
                {
                    continue;
                }

                DrawMesh(mesh, featherMaterial, center + new Vector3(0f, i * 0.00006f, 0f), width * scale, height * scale, layerAlpha);
            }

            DrawMesh(mesh, coreMaterial, center + new Vector3(0f, 0.00025f, 0f), width, height, alpha);
        }

        private static void DrawMesh(Mesh mesh, Material material, Vector3 center, float width, float height, float alpha)
        {
            if (mesh == null || material == null || alpha <= 0.001f)
            {
                return;
            }

            Matrix4x4 matrix = default;
            matrix.SetTRS(center, Quaternion.identity, new Vector3(width, 1f, height));
            Graphics.DrawMesh(mesh, matrix, FadedMaterialPool.FadedVersionOf(material, alpha), 0);
        }

        private static Mesh BuildEyeMesh(int segments)
        {
            Mesh mesh = new Mesh
            {
                name = "CEO_PurpleAid_EyeMesh"
            };

            List<Vector3> vertices = new List<Vector3>(segments * 2 + 2);
            List<int> triangles = new List<int>(segments * 6);

            for (int i = 0; i <= segments; i++)
            {
                float t = -1f + 2f * i / segments;
                float profile = EvaluateEyeProfile(Mathf.Abs(t));
                vertices.Add(new Vector3(t * 0.5f, 0f, profile * 0.5f));
                vertices.Add(new Vector3(t * 0.5f, 0f, -profile * 0.5f));
            }

            for (int i = 0; i < segments; i++)
            {
                int topLeft = i * 2;
                int bottomLeft = topLeft + 1;
                int topRight = topLeft + 2;
                int bottomRight = topLeft + 3;

                AddTriangleDoubleSided(triangles, topLeft, topRight, bottomLeft);
                AddTriangleDoubleSided(triangles, bottomLeft, topRight, bottomRight);
            }

            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Mesh BuildCircleMesh(int segments)
        {
            Mesh mesh = new Mesh
            {
                name = "CEO_PurpleAid_CircleMesh_" + segments
            };

            List<Vector3> vertices = new List<Vector3>(segments + 2)
            {
                Vector3.zero
            };
            List<int> triangles = new List<int>(segments * 3);

            for (int i = 0; i <= segments; i++)
            {
                float angle = i / (float)segments * Mathf.PI * 2f;
                vertices.Add(new Vector3(Mathf.Cos(angle) * 0.5f, 0f, Mathf.Sin(angle) * 0.5f));
            }

            for (int i = 1; i <= segments; i++)
            {
                AddTriangleDoubleSided(triangles, 0, i, i + 1);
            }

            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Mesh BuildSlitMesh(int segments)
        {
            Mesh mesh = new Mesh
            {
                name = "CEO_PurpleAid_SlitMesh"
            };

            List<Vector3> vertices = new List<Vector3>(segments * 2 + 2);
            List<int> triangles = new List<int>(segments * 6);

            for (int i = 0; i <= segments; i++)
            {
                float t = -1f + 2f * i / segments;
                float width = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Abs(t)), 1.35f) * 0.5f;
                vertices.Add(new Vector3(-width * 0.5f, 0f, t * 0.5f));
                vertices.Add(new Vector3(width * 0.5f, 0f, t * 0.5f));
            }

            for (int i = 0; i < segments; i++)
            {
                int leftBottom = i * 2;
                int rightBottom = leftBottom + 1;
                int leftTop = leftBottom + 2;
                int rightTop = leftBottom + 3;

                AddTriangleDoubleSided(triangles, leftBottom, rightBottom, leftTop);
                AddTriangleDoubleSided(triangles, leftTop, rightBottom, rightTop);
            }

            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Mesh GetCircleMesh(int segments)
        {
            if (!CircleMeshCache.TryGetValue(segments, out Mesh mesh) || mesh == null)
            {
                mesh = BuildCircleMesh(segments);
                CircleMeshCache[segments] = mesh;
            }

            return mesh;
        }

        private static float EvaluateEyeProfile(float normalized)
        {
            normalized = Mathf.Clamp01(normalized);
            float centerBulge = Mathf.Pow(Mathf.Max(0f, 1f - normalized * normalized), 0.72f);
            float tipTaper = Mathf.Lerp(1f, 0.26f, normalized * normalized * normalized);
            return centerBulge * tipTaper;
        }

        private static void AddTriangleDoubleSided(List<int> triangles, int a, int b, int c)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);

            triangles.Add(a);
            triangles.Add(c);
            triangles.Add(b);
        }
    }
}
