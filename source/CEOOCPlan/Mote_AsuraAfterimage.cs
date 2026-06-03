using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace CEOOCPlan
{
    public class Mote_AsuraAfterimage : Mote
    {
        private static readonly Color ShadowColor = new Color(0f, 0f, 0f, 1f);
        private static readonly Color CoreColorNear = new Color(0.18f, 0f, 0f, 1f);
        private static readonly Color CoreColorFar = new Color(0.82f, 0.05f, 0.05f, 1f);

        private const string PresidentHairFrontPath = "CEO/PresidentAppearance/Hair/president_hair";
        private const string PresidentHairBackPath = "CEO/PresidentAppearance/Hair/president_hair_bg";
        private const string PresidentLeftEarPath = "CEO/PresidentAppearance/EarLeft/president_ear_left";
        private const string PresidentRightEarPath = "CEO/PresidentAppearance/EarRight/president_ear_right";
        private const string WolfeinRaceDefName = "Wolfein_Race";
        private const float PresidentHairDrawSize = 1.42f;
        private const float PresidentEarDrawSize = 1f;
        private static readonly Vector2 WolfeinHeadDrawSize = new Vector2(0.75f, 0.75f);

        public Pawn SourcePawn;
        public float TrailProgress;
        public Rot4 FacingSnapshot;
        public float BodyAngleSnapshot;
        public float lifespanOverride = -1f;

        private float EffectiveSolidTime => solidTimeOverride >= 0f ? solidTimeOverride : def.mote.solidTime;
        private float EffectiveLifespan => lifespanOverride >= 0f ? lifespanOverride : def.mote.fadeInTime + EffectiveSolidTime + def.mote.fadeOutTime;
        private CEOAsuraAfterimageExtension Ext => def.GetModExtension<CEOAsuraAfterimageExtension>();

        protected override bool EndOfLife => AgeSecs >= EffectiveLifespan;

        public override float Alpha
        {
            get
            {
                float ageSecs = AgeSecs;
                if (def.mote.fadeOutUnmaintained)
                {
                    return base.Alpha;
                }

                if (ageSecs <= def.mote.fadeInTime)
                {
                    return def.mote.fadeInTime > 0f ? ageSecs / def.mote.fadeInTime : 1f;
                }

                if (ageSecs <= def.mote.fadeInTime + EffectiveSolidTime)
                {
                    return 1f;
                }

                float fadeOutTime = def.mote.fadeOutTime;
                if (fadeOutTime > 0f)
                {
                    return 1f - Mathf.InverseLerp(def.mote.fadeInTime + EffectiveSolidTime, def.mote.fadeInTime + EffectiveSolidTime + fadeOutTime, ageSecs);
                }

                return 0f;
            }
        }

        public void SetupFromPawn(Pawn pawn, Rot4 facing, float bodyAngle, float trailProgress)
        {
            SourcePawn = pawn;
            FacingSnapshot = facing;
            BodyAngleSnapshot = bodyAngle;
            TrailProgress = Mathf.Clamp01(trailProgress);
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            Pawn pawn = SourcePawn;
            PawnRenderer renderer = pawn?.Drawer?.renderer;
            if (pawn == null || renderer?.BodyGraphic == null)
            {
                return;
            }

            float alpha = Alpha * instanceColor.a;
            if (alpha <= 0f)
            {
                return;
            }

            PawnPosture posture = pawn.GetPosture();
            Rot4 facing = FacingSnapshot.IsValid ? FacingSnapshot : (posture == PawnPosture.Standing ? pawn.Rotation : renderer.LayingFacing());
            Quaternion bodyRotation = Quaternion.AngleAxis(BodyAngleSnapshot, Vector3.up);
            Vector3 rootPos = drawLoc;
            rootPos.y = def.altitudeLayer.AltitudeFor();

            Mesh bodyMesh = pawn.RaceProps.Humanlike
                ? HumanlikeMeshPoolUtility.GetHumanlikeBodySetForPawn(pawn, ExactScale.x, ExactScale.z).MeshAt(facing)
                : renderer.BodyGraphic.MeshAt(facing);
            DrawGraphic(renderer.BodyGraphic, bodyMesh, facing, rootPos, bodyRotation, Vector3.one, alpha);

            DrawBodyApparel(pawn, facing, rootPos, bodyRotation, alpha);

            Vector3 headAnchor = GetHeadAnchor(pawn, renderer, facing, rootPos, bodyRotation);
            if (HarHeadOverrideUtility.IsPresidentPawn(pawn))
            {
                DrawPresidentBackHair(pawn, facing, headAnchor, bodyRotation, alpha);
            }

            if (renderer.HeadGraphic != null)
            {
                Mesh headMesh = pawn.RaceProps.Humanlike
                    ? GetHumanlikeHeadMesh(pawn, facing)
                    : renderer.HeadGraphic.MeshAt(facing);
                DrawGraphic(renderer.HeadGraphic, headMesh, facing, headAnchor + new Vector3(0f, 0.0011f, 0f), bodyRotation, Vector3.one, alpha);
            }

            DrawHair(pawn, facing, headAnchor + new Vector3(0f, 0.00255f, 0f), bodyRotation, alpha);
            DrawBeard(pawn, facing, headAnchor + new Vector3(0f, 0.00265f, 0f), bodyRotation, alpha);

            if (HarHeadOverrideUtility.IsPresidentPawn(pawn))
            {
                DrawPresidentEars(pawn, facing, headAnchor, bodyRotation, alpha);
                DrawPresidentFrontHair(pawn, facing, headAnchor, bodyRotation, alpha);
            }

            DrawHeadgear(pawn, facing, headAnchor, bodyRotation, alpha);
            DrawWeapon(pawn, facing, rootPos, alpha);
        }

        private void DrawHair(Pawn pawn, Rot4 facing, Vector3 drawPos, Quaternion bodyRotation, float alpha)
        {
            if (HarHeadOverrideUtility.IsPresidentPawn(pawn))
            {
                return;
            }

            if (!pawn.RaceProps.Humanlike || pawn.story?.hairDef == null || pawn.story.hairDef.noGraphic)
            {
                return;
            }

            Graphic hairGraphic = pawn.story.hairDef.GraphicFor(pawn, pawn.story.HairColor);
            Mesh hairMesh = GetHumanlikeHairMesh(pawn, facing);
            DrawGraphic(hairGraphic, hairMesh, facing, drawPos, bodyRotation, Vector3.one, alpha);
        }

        private void DrawBeard(Pawn pawn, Rot4 facing, Vector3 drawPos, Quaternion bodyRotation, float alpha)
        {
            if (!pawn.RaceProps.Humanlike || pawn.style?.beardDef == null || pawn.style.beardDef.noGraphic || pawn.story?.headType == null)
            {
                return;
            }

            Graphic beardGraphic = pawn.style.beardDef.GraphicFor(pawn, pawn.story.HairColor);
            Mesh beardMesh = GetHumanlikeBeardMesh(pawn, facing);
            Vector3 beardOffset = pawn.style.beardDef.GetOffset(pawn.story.headType, facing);
            DrawGraphic(beardGraphic, beardMesh, facing, drawPos + bodyRotation * beardOffset, bodyRotation, Vector3.one, alpha);
        }

        private void DrawBodyApparel(Pawn pawn, Rot4 facing, Vector3 rootPos, Quaternion bodyRotation, float alpha)
        {
            List<Apparel> apparels = pawn?.apparel?.WornApparel;
            if (apparels == null || apparels.Count == 0)
            {
                return;
            }

            BodyTypeDef bodyType = pawn.story?.bodyType ?? BodyTypeDefOf.Female;
            Mesh bodyMesh = HumanlikeMeshPoolUtility.GetHumanlikeBodySetForPawn(pawn, ExactScale.x, ExactScale.z).MeshAt(facing);
            Mesh headMesh = GetHumanlikeHeadMesh(pawn, facing);
            int layerIndex = 0;
            for (int i = 0; i < apparels.Count; i++)
            {
                Apparel apparel = apparels[i];
                if (apparel?.def?.apparel == null || IsHeadgear(apparel))
                {
                    continue;
                }

                if (!ApparelGraphicRecordGetter.TryGetGraphicApparel(apparel, bodyType, false, out ApparelGraphicRecord record) || record.graphic == null)
                {
                    continue;
                }

                Vector3 drawPos = rootPos + new Vector3(0f, 0.0013f + layerIndex * 0.0002f, 0f);
                Mesh mesh = UsesHeadMesh(apparel) ? headMesh : bodyMesh;
                DrawGraphic(record.graphic, mesh, facing, drawPos, bodyRotation, Vector3.one, alpha);
                layerIndex++;
            }
        }

        private void DrawHeadgear(Pawn pawn, Rot4 facing, Vector3 headAnchor, Quaternion bodyRotation, float alpha)
        {
            List<Apparel> apparels = pawn?.apparel?.WornApparel;
            if (apparels == null || apparels.Count == 0)
            {
                return;
            }

            BodyTypeDef bodyType = pawn.story?.bodyType ?? BodyTypeDefOf.Female;
            Mesh headMesh = GetHumanlikeHeadMesh(pawn, facing);
            int layerIndex = 0;
            for (int i = 0; i < apparels.Count; i++)
            {
                Apparel apparel = apparels[i];
                if (apparel?.def?.apparel == null || !IsHeadgear(apparel))
                {
                    continue;
                }

                if (!ApparelGraphicRecordGetter.TryGetGraphicApparel(apparel, bodyType, false, out ApparelGraphicRecord record) || record.graphic == null)
                {
                    continue;
                }

                Vector3 drawPos = headAnchor + new Vector3(0f, 0.00315f + layerIndex * 0.0002f, 0f);
                DrawGraphic(record.graphic, headMesh, facing, drawPos, bodyRotation, Vector3.one, alpha);
                layerIndex++;
            }
        }

        private void DrawWeapon(Pawn pawn, Rot4 facing, Vector3 rootPos, float alpha)
        {
            ThingWithComps weapon = pawn?.equipment?.Primary;
            Graphic graphic = weapon?.Graphic;
            if (weapon == null || graphic == null || pawn.CurJob?.def?.neverShowWeapon == true)
            {
                return;
            }

            float equipmentDrawDistanceFactor = pawn.ageTracker?.CurLifeStage?.equipmentDrawDistanceFactor ?? 1f;
            float aimAngle = facing == Rot4.North ? 0f : facing == Rot4.West ? 217f : 143f;
            Vector3 drawPos = rootPos;

            switch (facing.AsInt)
            {
                case 0:
                    drawPos += new Vector3(0f, 0f, -0.11f) * equipmentDrawDistanceFactor;
                    break;
                case 1:
                    drawPos += new Vector3(0.22f, 0f, -0.22f) * equipmentDrawDistanceFactor;
                    break;
                case 2:
                    drawPos += new Vector3(0f, 0f, -0.22f) * equipmentDrawDistanceFactor;
                    break;
                case 3:
                    drawPos += new Vector3(-0.22f, 0f, -0.22f) * equipmentDrawDistanceFactor;
                    break;
            }

            float weaponAngle = aimAngle - 90f;
            Mesh mesh;
            if (aimAngle > 20f && aimAngle < 160f)
            {
                mesh = MeshPool.plane10;
                weaponAngle += weapon.def.equippedAngleOffset;
            }
            else if (aimAngle > 200f && aimAngle < 340f)
            {
                mesh = MeshPool.plane10Flip;
                weaponAngle -= 180f;
                weaponAngle -= weapon.def.equippedAngleOffset;
            }
            else
            {
                mesh = MeshPool.plane10;
                weaponAngle += weapon.def.equippedAngleOffset;
            }

            Material sourceMaterial;
            Vector2 drawSize;
            if (graphic is Graphic_StackCount graphicStackCount)
            {
                Graphic subGraphic = graphicStackCount.SubGraphicForStackCount(1, weapon.def);
                sourceMaterial = subGraphic?.MatSingleFor(weapon);
                drawSize = subGraphic?.drawSize ?? graphic.drawSize;
            }
            else
            {
                sourceMaterial = graphic.MatSingleFor(weapon);
                drawSize = graphic.drawSize;
            }

            if (sourceMaterial?.mainTexture == null)
            {
                return;
            }

            Quaternion rotation = Quaternion.AngleAxis(weaponAngle % 360f, Vector3.up);
            Vector3 scale = new Vector3(drawSize.x * ExactScale.x, 1f, drawSize.y * ExactScale.z);
            DrawSilhouetteMesh(mesh, sourceMaterial.mainTexture as Texture2D, drawPos + new Vector3(0f, 0.0028f, 0f), rotation, scale, alpha);
        }

        private void DrawPresidentBackHair(Pawn pawn, Rot4 facing, Vector3 headAnchor, Quaternion bodyRotation, float alpha)
        {
            DrawPresidentAddon(pawn, PresidentHairBackPath, PresidentHairDrawSize, facing, headAnchor, bodyRotation, GetPresidentHairOffset(facing, backLayer: true), 0.00095f, alpha);
        }

        private void DrawPresidentFrontHair(Pawn pawn, Rot4 facing, Vector3 headAnchor, Quaternion bodyRotation, float alpha)
        {
            DrawPresidentAddon(pawn, PresidentHairFrontPath, PresidentHairDrawSize, facing, headAnchor, bodyRotation, GetPresidentHairOffset(facing, backLayer: false), 0.00305f, alpha);
        }

        private void DrawPresidentEars(Pawn pawn, Rot4 facing, Vector3 headAnchor, Quaternion bodyRotation, float alpha)
        {
            if (facing == Rot4.East || facing == Rot4.South || facing == Rot4.North)
            {
                DrawPresidentAddon(pawn, PresidentLeftEarPath, PresidentEarDrawSize, facing, headAnchor, bodyRotation, Vector3.zero, 0.0018f, alpha);
            }

            if (facing == Rot4.West || facing == Rot4.South || facing == Rot4.North)
            {
                DrawPresidentAddon(pawn, PresidentRightEarPath, PresidentEarDrawSize, facing, headAnchor, bodyRotation, Vector3.zero, 0.00182f, alpha);
            }
        }

        private void DrawPresidentAddon(Pawn pawn, string path, float drawSize, Rot4 facing, Vector3 anchor, Quaternion bodyRotation, Vector3 localOffset, float layerY, float alpha)
        {
            Graphic graphic = GraphicDatabase.Get<Graphic_Multi>(path, ShaderDatabase.Cutout, new Vector2(drawSize, drawSize), Color.white);
            if (graphic == null)
            {
                return;
            }

            Mesh mesh = graphic.MeshAt(facing);
            Material material = graphic.MatAt(facing);
            if (mesh == null || material?.mainTexture == null)
            {
                return;
            }

            Vector3 drawPos = anchor + bodyRotation * localOffset + new Vector3(0f, layerY, 0f);
            Vector3 scale = GetHeadAddonScale(pawn);
            DrawSilhouetteMesh(mesh, material.mainTexture as Texture2D, drawPos, bodyRotation, scale, alpha);
        }

        private void DrawGraphic(Graphic graphic, Mesh mesh, Rot4 facing, Vector3 drawPos, Quaternion bodyRotation, Vector3 scale, float alpha)
        {
            if (graphic == null || mesh == null)
            {
                return;
            }

            Material sourceMaterial = graphic.MatAt(facing);
            if (sourceMaterial?.mainTexture == null)
            {
                return;
            }

            DrawSilhouetteMesh(mesh, sourceMaterial.mainTexture as Texture2D, drawPos, bodyRotation, scale, alpha);
        }

        private void DrawSilhouetteMesh(Mesh mesh, Texture2D texture, Vector3 drawPos, Quaternion rotation, Vector3 scale, float alpha)
        {
            if (mesh == null || texture == null)
            {
                return;
            }

            float redShift = 1f - Mathf.Clamp01(alpha / Mathf.Max(0.001f, instanceColor.a));
            float shadowAlpha = alpha * 0.92f;
            float coreAlpha = alpha * 0.88f;

            Color shadowTint = ShadowColor;
            shadowTint.a = shadowAlpha;

            Color coreTint = Color.Lerp(new Color(0f, 0f, 0f, alpha), CoreColorFar, redShift);
            coreTint.a = coreAlpha;

            Material shadowMaterial = MaterialPool.MatFrom(texture, ShaderDatabase.Transparent, shadowTint);
            Material coreMaterial = MaterialPool.MatFrom(texture, ShaderDatabase.Transparent, coreTint);
            if (shadowMaterial == null || coreMaterial == null)
            {
                return;
            }

            Vector3 shadowOffset = rotation * new Vector3(0f, 0f, -0.012f);
            Matrix4x4 shadowMatrix = Matrix4x4.TRS(drawPos + shadowOffset + new Vector3(0f, 0.00005f, 0f), rotation, scale);
            Matrix4x4 coreMatrix = Matrix4x4.TRS(drawPos + new Vector3(0f, 0.0001f, 0f), rotation, scale);
            Graphics.DrawMesh(mesh, shadowMatrix, shadowMaterial, 0);
            Graphics.DrawMesh(mesh, coreMatrix, coreMaterial, 0);
        }

        private Vector3 GetPresidentHairOffset(Rot4 facing, bool backLayer)
        {
            CEOAsuraAfterimageExtension ext = Ext;
            if (ext != null)
            {
                switch (facing.AsInt)
                {
                    case 0:
                        return backLayer ? ext.presidentHairBackNorth : ext.presidentHairFrontNorth;
                    case 1:
                        return backLayer ? ext.presidentHairBackEast : ext.presidentHairFrontEast;
                    case 2:
                        return backLayer ? ext.presidentHairBackSouth : ext.presidentHairFrontSouth;
                    case 3:
                        return backLayer ? ext.presidentHairBackWest : ext.presidentHairFrontWest;
                }
            }

            switch (facing.AsInt)
            {
                case 0:
                    return backLayer ? new Vector3(0f, 0f, -0.3f) : new Vector3(0f, 0f, -0.258f);
                case 1:
                    return backLayer ? new Vector3(0f, 0f, -0.3f) : new Vector3(-0.083f, 0f, -0.31f);
                case 2:
                    return backLayer ? new Vector3(0f, 0f, -0.3f) : new Vector3(0.042f, 0f, -0.258f);
                case 3:
                    return backLayer ? new Vector3(0f, 0f, -0.3f) : new Vector3(0.083f, 0f, -0.31f);
                default:
                    return new Vector3(0f, 0f, -0.3f);
            }
        }

        private Vector3 GetHeadAnchor(Pawn pawn, PawnRenderer renderer, Rot4 facing, Vector3 rootPos, Quaternion bodyRotation)
        {
            return rootPos + bodyRotation * ResolveSafeHeadOffset(pawn, renderer, facing);
        }

        private Vector3 ResolveSafeHeadOffset(Pawn pawn, PawnRenderer renderer, Rot4 facing)
        {
            if (renderer == null)
            {
                return GetFallbackHeadOffset(facing);
            }

            try
            {
                return renderer.BaseHeadOffsetAt(facing);
            }
            catch (System.Exception ex)
            {
                LogUtil.Warning("AsuraAfterimage", $"Falling back to safe head offset for {pawn?.LabelShortCap ?? "unknown pawn"} facing={facing}: {ex.GetType().Name}");
                return GetFallbackHeadOffset(facing);
            }
        }

        private Vector3 GetFallbackHeadOffset(Rot4 facing)
        {
            switch (facing.AsInt)
            {
                case 0:
                    return new Vector3(0f, 0f, -0.235f);
                case 1:
                    return new Vector3(0.095f, 0f, -0.205f);
                case 2:
                    return new Vector3(0f, 0f, -0.16f);
                case 3:
                    return new Vector3(-0.095f, 0f, -0.205f);
                default:
                    return new Vector3(0f, 0f, -0.2f);
            }
        }

        private Mesh GetHumanlikeHeadMesh(Pawn pawn, Rot4 facing)
        {
            Vector2 meshFactors = GetHeadMeshFactors(pawn);
            return HumanlikeMeshPoolUtility.GetHumanlikeHeadSetForPawn(pawn, meshFactors.x, meshFactors.y).MeshAt(facing);
        }

        private Mesh GetHumanlikeHairMesh(Pawn pawn, Rot4 facing)
        {
            Vector2 meshFactors = GetHeadMeshFactors(pawn);
            return HumanlikeMeshPoolUtility.GetHumanlikeHairSetForPawn(pawn, meshFactors.x, meshFactors.y).MeshAt(facing);
        }

        private Mesh GetHumanlikeBeardMesh(Pawn pawn, Rot4 facing)
        {
            Vector2 meshFactors = GetHeadMeshFactors(pawn);
            return HumanlikeMeshPoolUtility.GetHumanlikeBeardSetForPawn(pawn, meshFactors.x, meshFactors.y).MeshAt(facing);
        }

        private Vector3 GetHeadAddonScale(Pawn pawn)
        {
            float headWidth = HumanlikeMeshPoolUtility.HumanlikeHeadWidthForPawn(pawn);
            Vector2 meshFactors = GetHeadMeshFactors(pawn);
            return new Vector3(headWidth * meshFactors.x, 1f, headWidth * meshFactors.y);
        }

        private Vector2 GetHeadMeshFactors(Pawn pawn)
        {
            Vector2 headDrawSize = UsesWolfeinHeadSettings(pawn) ? WolfeinHeadDrawSize : Vector2.one;
            return new Vector2(ExactScale.x * headDrawSize.x, ExactScale.z * headDrawSize.y);
        }

        private static bool UsesWolfeinHeadSettings(Pawn pawn)
        {
            return pawn?.def?.defName == WolfeinRaceDefName;
        }

        private static bool IsHeadgear(Apparel apparel)
        {
            List<BodyPartGroupDef> groups = apparel?.def?.apparel?.bodyPartGroups;
            if (groups == null)
            {
                return false;
            }

            return groups.Contains(BodyPartGroupDefOf.UpperHead)
                || groups.Contains(BodyPartGroupDefOf.FullHead)
                || groups.Contains(BodyPartGroupDefOf.Eyes);
        }

        private static bool UsesHeadMesh(Apparel apparel)
        {
            ApparelLayerDef lastLayer = apparel?.def?.apparel?.LastLayer;
            if (lastLayer == null)
            {
                return false;
            }

            return lastLayer == ApparelLayerDefOf.Overhead || lastLayer == ApparelLayerDefOf.EyeCover;
        }
    }
}
