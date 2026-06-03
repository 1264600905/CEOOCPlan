using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace CEOOCPlan
{
    public static class CEOPawnPoseRenderer
    {
        private const string PresidentHairFrontPath = "CEO/PresidentAppearance/Hair/president_hair";
        private const string PresidentHairBackPath = "CEO/PresidentAppearance/Hair/president_hair_bg";
        private const string PresidentLeftEarPath = "CEO/PresidentAppearance/EarLeft/president_ear_left";
        private const string PresidentRightEarPath = "CEO/PresidentAppearance/EarRight/president_ear_right";
        private const string WolfeinRaceDefName = "Wolfein_Race";
        private const float PresidentHairDrawSize = 1.42f;
        private const float PresidentEarDrawSize = 1f;
        private static readonly Vector2 WolfeinHeadDrawSize = new Vector2(0.75f, 0.75f);

        public static bool DrawPawn(Pawn pawn, Vector3 drawLoc, Rot4? rotOverride, bool neverAimWeapon, float bodyAngle)
        {
            PawnRenderer renderer = pawn?.Drawer?.renderer;
            if (pawn == null || renderer?.BodyGraphic == null)
            {
                return false;
            }

            PawnPosture posture = pawn.GetPosture();
            Rot4 facing = rotOverride ?? (posture == PawnPosture.Standing ? pawn.Rotation : renderer.LayingFacing());
            Quaternion bodyRotation = Quaternion.AngleAxis(bodyAngle, Vector3.up);
            Vector3 rootPos = drawLoc;

            Mesh bodyMesh = pawn.RaceProps.Humanlike
                ? HumanlikeMeshPoolUtility.GetHumanlikeBodySetForPawn(pawn, 1f, 1f).MeshAt(facing)
                : renderer.BodyGraphic.MeshAt(facing);
            DrawGraphic(renderer.BodyGraphic, bodyMesh, facing, rootPos, bodyRotation, Vector3.one);

            DrawBodyApparel(pawn, facing, rootPos, bodyRotation);

            Vector3 headAnchor = rootPos + bodyRotation * ResolveSafeHeadOffset(pawn, renderer, facing);
            if (HarHeadOverrideUtility.IsPresidentPawn(pawn))
            {
                DrawPresidentBackHair(pawn, facing, headAnchor, bodyRotation);
            }

            if (renderer.HeadGraphic != null)
            {
                Mesh headMesh = pawn.RaceProps.Humanlike
                    ? GetHumanlikeHeadMesh(pawn, facing)
                    : renderer.HeadGraphic.MeshAt(facing);
                DrawGraphic(renderer.HeadGraphic, headMesh, facing, headAnchor + new Vector3(0f, 0.0011f, 0f), bodyRotation, Vector3.one);
            }

            DrawHair(pawn, facing, headAnchor + new Vector3(0f, 0.00275f, 0f), bodyRotation);
            DrawBeard(pawn, facing, headAnchor + new Vector3(0f, 0.00285f, 0f), bodyRotation);

            if (HarHeadOverrideUtility.IsPresidentPawn(pawn))
            {
                DrawPresidentEars(pawn, facing, headAnchor, bodyRotation);
                DrawPresidentFrontHair(pawn, facing, headAnchor, bodyRotation);
            }

            DrawHeadgear(pawn, facing, headAnchor, bodyRotation);
            if (!neverAimWeapon)
            {
                DrawWeapon(pawn, facing, rootPos);
            }

            return true;
        }

        private static void DrawHair(Pawn pawn, Rot4 facing, Vector3 drawPos, Quaternion bodyRotation)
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
            DrawGraphic(hairGraphic, hairMesh, facing, drawPos, bodyRotation, Vector3.one);
        }

        private static void DrawBeard(Pawn pawn, Rot4 facing, Vector3 drawPos, Quaternion bodyRotation)
        {
            if (!pawn.RaceProps.Humanlike || pawn.style?.beardDef == null || pawn.style.beardDef.noGraphic || pawn.story?.headType == null)
            {
                return;
            }

            Graphic beardGraphic = pawn.style.beardDef.GraphicFor(pawn, pawn.story.HairColor);
            Mesh beardMesh = GetHumanlikeBeardMesh(pawn, facing);
            Vector3 beardOffset = pawn.style.beardDef.GetOffset(pawn.story.headType, facing);
            DrawGraphic(beardGraphic, beardMesh, facing, drawPos + bodyRotation * beardOffset, bodyRotation, Vector3.one);
        }

        private static void DrawBodyApparel(Pawn pawn, Rot4 facing, Vector3 rootPos, Quaternion bodyRotation)
        {
            List<Apparel> apparels = pawn?.apparel?.WornApparel;
            if (apparels == null || apparels.Count == 0)
            {
                return;
            }

            BodyTypeDef bodyType = pawn.story?.bodyType ?? BodyTypeDefOf.Female;
            Mesh bodyMesh = HumanlikeMeshPoolUtility.GetHumanlikeBodySetForPawn(pawn, 1f, 1f).MeshAt(facing);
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
                DrawGraphic(record.graphic, mesh, facing, drawPos, bodyRotation, Vector3.one);
                layerIndex++;
            }
        }

        private static void DrawHeadgear(Pawn pawn, Rot4 facing, Vector3 headAnchor, Quaternion bodyRotation)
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
                DrawGraphic(record.graphic, headMesh, facing, drawPos, bodyRotation, Vector3.one);
                layerIndex++;
            }
        }

        private static void DrawWeapon(Pawn pawn, Rot4 facing, Vector3 rootPos)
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

            Material material;
            Vector2 drawSize;
            if (graphic is Graphic_StackCount graphicStackCount)
            {
                Graphic subGraphic = graphicStackCount.SubGraphicForStackCount(1, weapon.def);
                material = subGraphic?.MatSingleFor(weapon);
                drawSize = subGraphic?.drawSize ?? graphic.drawSize;
            }
            else
            {
                material = graphic.MatSingleFor(weapon);
                drawSize = graphic.drawSize;
            }

            if (material == null)
            {
                return;
            }

            Quaternion rotation = Quaternion.AngleAxis(weaponAngle % 360f, Vector3.up);
            Vector3 scale = new Vector3(drawSize.x, 1f, drawSize.y);
            Graphics.DrawMesh(mesh, Matrix4x4.TRS(drawPos + new Vector3(0f, 0.0028f, 0f), rotation, scale), material, 0);
        }

        private static void DrawPresidentBackHair(Pawn pawn, Rot4 facing, Vector3 headAnchor, Quaternion bodyRotation)
        {
            DrawPresidentAddon(pawn, PresidentHairBackPath, PresidentHairDrawSize, facing, headAnchor, bodyRotation, GetPresidentHairOffset(facing, backLayer: true), 0.00095f);
        }

        private static void DrawPresidentFrontHair(Pawn pawn, Rot4 facing, Vector3 headAnchor, Quaternion bodyRotation)
        {
            DrawPresidentAddon(pawn, PresidentHairFrontPath, PresidentHairDrawSize, facing, headAnchor, bodyRotation, GetPresidentHairOffset(facing, backLayer: false), 0.00305f);
        }

        private static void DrawPresidentEars(Pawn pawn, Rot4 facing, Vector3 headAnchor, Quaternion bodyRotation)
        {
            if (facing == Rot4.East || facing == Rot4.South || facing == Rot4.North)
            {
                DrawPresidentAddon(pawn, PresidentLeftEarPath, PresidentEarDrawSize, facing, headAnchor, bodyRotation, Vector3.zero, 0.0018f);
            }

            if (facing == Rot4.West || facing == Rot4.South || facing == Rot4.North)
            {
                DrawPresidentAddon(pawn, PresidentRightEarPath, PresidentEarDrawSize, facing, headAnchor, bodyRotation, Vector3.zero, 0.00182f);
            }
        }

        private static void DrawPresidentAddon(Pawn pawn, string path, float drawSize, Rot4 facing, Vector3 anchor, Quaternion bodyRotation, Vector3 localOffset, float layerY)
        {
            Graphic graphic = GraphicDatabase.Get<Graphic_Multi>(path, ShaderDatabase.Cutout, new Vector2(drawSize, drawSize), Color.white);
            if (graphic == null)
            {
                return;
            }

            Mesh mesh = graphic.MeshAt(facing);
            Material material = graphic.MatAt(facing);
            if (mesh == null || material == null)
            {
                return;
            }

            Vector3 drawPos = anchor + bodyRotation * localOffset + new Vector3(0f, layerY, 0f);
            Vector3 scale = GetHeadAddonScale(pawn);
            Graphics.DrawMesh(mesh, Matrix4x4.TRS(drawPos, bodyRotation, scale), material, 0);
        }

        private static void DrawGraphic(Graphic graphic, Mesh mesh, Rot4 facing, Vector3 drawPos, Quaternion bodyRotation, Vector3 scale)
        {
            if (graphic == null || mesh == null)
            {
                return;
            }

            Material sourceMaterial = graphic.MatAt(facing);
            if (sourceMaterial == null)
            {
                return;
            }

            Graphics.DrawMesh(mesh, Matrix4x4.TRS(drawPos, bodyRotation, scale), sourceMaterial, 0);
        }

        private static Vector3 GetPresidentHairOffset(Rot4 facing, bool backLayer)
        {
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

        private static Vector3 ResolveSafeHeadOffset(Pawn pawn, PawnRenderer renderer, Rot4 facing)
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
                LogUtil.Warning("PawnPoseRender", $"Falling back to safe head offset for {pawn?.LabelShortCap ?? "unknown pawn"} facing={facing}: {ex.GetType().Name}");
                return GetFallbackHeadOffset(facing);
            }
        }

        private static Vector3 GetFallbackHeadOffset(Rot4 facing)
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

        private static Mesh GetHumanlikeHeadMesh(Pawn pawn, Rot4 facing)
        {
            Vector2 meshFactors = GetHeadMeshFactors(pawn);
            return HumanlikeMeshPoolUtility.GetHumanlikeHeadSetForPawn(pawn, meshFactors.x, meshFactors.y).MeshAt(facing);
        }

        private static Mesh GetHumanlikeHairMesh(Pawn pawn, Rot4 facing)
        {
            Vector2 meshFactors = GetHeadMeshFactors(pawn);
            return HumanlikeMeshPoolUtility.GetHumanlikeHairSetForPawn(pawn, meshFactors.x, meshFactors.y).MeshAt(facing);
        }

        private static Mesh GetHumanlikeBeardMesh(Pawn pawn, Rot4 facing)
        {
            Vector2 meshFactors = GetHeadMeshFactors(pawn);
            return HumanlikeMeshPoolUtility.GetHumanlikeBeardSetForPawn(pawn, meshFactors.x, meshFactors.y).MeshAt(facing);
        }

        private static Vector3 GetHeadAddonScale(Pawn pawn)
        {
            float headWidth = HumanlikeMeshPoolUtility.HumanlikeHeadWidthForPawn(pawn);
            Vector2 meshFactors = GetHeadMeshFactors(pawn);
            return new Vector3(headWidth * meshFactors.x, 1f, headWidth * meshFactors.y);
        }

        private static Vector2 GetHeadMeshFactors(Pawn pawn)
        {
            Vector2 headDrawSize = UsesWolfeinHeadSettings(pawn) ? WolfeinHeadDrawSize : Vector2.one;
            return new Vector2(headDrawSize.x, headDrawSize.y);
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
