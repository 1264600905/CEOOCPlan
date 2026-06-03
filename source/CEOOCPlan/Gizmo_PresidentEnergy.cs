using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace CEOOCPlan
{
    public class Gizmo_PresidentEnergy : Gizmo
    {
        private const float GizmoWidth = 236f;

        private static readonly Texture2D EmptyBarTex = SolidColorMaterials.NewSolidColorTexture(new Color(0.04f, 0.04f, 0.04f));
        private static readonly Texture2D FullBarTex = SolidColorMaterials.NewSolidColorTexture(new Color(0.66f, 0.13f, 0.11f));
        private static readonly Color OuterTopLineColor = new Color(1f, 1f, 1f, 0.05f);
        private static readonly Color OuterBottomLineColor = new Color(0.18f, 0.18f, 0.18f, 0.2f);
        private static readonly Color HeaderAccentColor = new Color(0.7f, 0.18f, 0.16f);
        private static readonly Color HeaderRuleColor = new Color(0.42f, 0.39f, 0.34f, 0.72f);
        private static readonly Color HeaderRuleShadowColor = new Color(0f, 0f, 0f, 0.18f);
        private static readonly Color BarPlateColor = new Color(0.09f, 0.09f, 0.09f, 0.95f);
        private static readonly Color BarPlateOutlineColor = new Color(0.28f, 0.26f, 0.23f);
        private static readonly Color BarHighlightColor = new Color(1f, 0.5f, 0.43f, 0.18f);
        private static readonly Color DividerDarkColor = new Color(0.12f, 0.11f, 0.1f, 0.42f);
        private static readonly Color DividerLightColor = new Color(0.86f, 0.83f, 0.76f, 0.06f);
        private static readonly Color FooterRuleColor = new Color(0.3f, 0.28f, 0.24f, 0.42f);

        private readonly Pawn pawn;

        public override bool Visible => pawn != null && PresidentExtendedAbilityUtility.ShouldUseExtendedAbilities(pawn);

        public Gizmo_PresidentEnergy(Pawn pawn)
        {
            this.pawn = pawn;
            Order = -100f;
        }

        public override float GetWidth(float maxWidth)
        {
            return GizmoWidth;
        }

        public override GizmoResult GizmoOnGUI(Vector2 topLeft, float maxWidth, GizmoRenderParms parms)
        {
            Rect rect = new Rect(topLeft.x, topLeft.y, GetWidth(maxWidth), Height);
            Rect innerRect = rect.ContractedBy(8f);
            MouseoverSounds.DoRegion(rect);
            Widgets.DrawWindowBackground(rect);

            HediffComp_PresidentEnergy comp = PresidentExtendedAbilityUtility.GetEnergyComp(pawn);
            int current = comp?.CurrentEnergy ?? 0;
            int max = comp?.MaxEnergy ?? 1000;
            float fillPercent = max <= 0 ? 0f : Mathf.Clamp01((float)current / max);

            DrawPanelBevel(rect);
            DrawHeader(innerRect, current, max);

            Rect plateRect = new Rect(innerRect.x, innerRect.y + 31f, innerRect.width, 22f);
            DrawBarPlate(plateRect);

            Rect barRect = plateRect.ContractedBy(3f);
            Widgets.FillableBar(barRect, fillPercent, FullBarTex, EmptyBarTex, doBorder: false);
            DrawBarHighlight(barRect, fillPercent);
            DrawSegmentDividers(barRect);
            DrawFooterRule(innerRect, plateRect);

            TooltipHandler.TipRegion(rect, "CEO_PresidentEnergyTip".Translate(current, max));
            return new GizmoResult(GizmoState.Clear);
        }

        private static void DrawPanelBevel(Rect rect)
        {
            Widgets.DrawLineHorizontal(rect.x + 1f, rect.y + 1f, rect.width - 2f, OuterTopLineColor);
            Widgets.DrawLineHorizontal(rect.x + 1f, rect.yMax - 2f, rect.width - 2f, OuterBottomLineColor);
        }

        private static void DrawHeader(Rect innerRect, int current, int max)
        {
            Rect headerRect = new Rect(innerRect.x, innerRect.y, innerRect.width, 15f);
            GUI.DrawTexture(headerRect, TexUI.TitleBGTex);

            Rect accentRect = new Rect(headerRect.x, headerRect.y + 2f, 4f, headerRect.height - 4f);
            Widgets.DrawBoxSolid(accentRect, HeaderAccentColor);

            Text.Font = GameFont.Tiny;
            Rect titleRect = new Rect(headerRect.x + 9f, headerRect.y - 1f, headerRect.width - 80f, Text.LineHeight);
            Widgets.Label(titleRect, "CEO_PresidentEnergyBarLabel".Translate());

            string valueText = current + "/" + max;
            float badgeWidth = Mathf.Max(56f, Text.CalcSize(valueText).x + 10f);
            Rect valueBgRect = new Rect(headerRect.xMax - badgeWidth - 2f, headerRect.y, badgeWidth + 2f, headerRect.height);
            GUI.DrawTexture(valueBgRect, TexUI.GrayTextBG);

            Rect valueRect = new Rect(valueBgRect.x + 4f, headerRect.y - 1f, valueBgRect.width - 8f, Text.LineHeight);
            Text.Anchor = TextAnchor.UpperRight;
            Widgets.Label(valueRect, valueText);
            Text.Anchor = TextAnchor.UpperLeft;

            float ruleY = headerRect.yMax + 5f;
            Widgets.DrawLineHorizontal(innerRect.x, ruleY, innerRect.width, HeaderRuleColor);
            Widgets.DrawLineHorizontal(innerRect.x, ruleY + 1f, innerRect.width, HeaderRuleShadowColor);
        }

        private static void DrawBarPlate(Rect plateRect)
        {
            Widgets.DrawBoxSolidWithOutline(plateRect, BarPlateColor, BarPlateOutlineColor);
            GUI.DrawTexture(plateRect.ContractedBy(1f), TexUI.TitleBGTex);
        }

        private static void DrawBarHighlight(Rect barRect, float fillPercent)
        {
            if (fillPercent <= 0f)
            {
                return;
            }

            float filledWidth = barRect.width * fillPercent;
            Rect topHighlightRect = new Rect(barRect.x, barRect.y, filledWidth, 5f);
            Widgets.DrawBoxSolid(topHighlightRect, BarHighlightColor);

            if (fillPercent < 1f)
            {
                Rect edgeRect = new Rect(barRect.x + filledWidth - 1f, barRect.y + 1f, 1f, barRect.height - 2f);
                Widgets.DrawBoxSolid(edgeRect, new Color(1f, 0.62f, 0.56f, 0.12f));
            }
        }

        private static void DrawSegmentDividers(Rect barRect)
        {
            float firstX = barRect.x + barRect.width / 3f;
            float secondX = barRect.x + barRect.width * 2f / 3f;
            DrawDivider(firstX, barRect);
            DrawDivider(secondX, barRect);
        }

        private static void DrawDivider(float x, Rect barRect)
        {
            Rect darkRect = new Rect(x - 1f, barRect.y, 1f, barRect.height);
            Rect lightRect = new Rect(x, barRect.y, 1f, barRect.height);
            Widgets.DrawBoxSolid(darkRect, DividerDarkColor);
            Widgets.DrawBoxSolid(lightRect, DividerLightColor);
        }

        private static void DrawFooterRule(Rect innerRect, Rect plateRect)
        {
            float footerY = plateRect.yMax + 8f;
            Widgets.DrawLineHorizontal(innerRect.x + 22f, footerY, innerRect.width - 44f, FooterRuleColor);
        }
    }
}
