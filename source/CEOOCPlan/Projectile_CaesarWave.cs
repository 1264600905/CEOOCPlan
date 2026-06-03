using Verse;

namespace CEOOCPlan
{
    public class Projectile_CaesarWave : Projectile
    {
        protected override void Impact(Thing hitThing, bool blockedByShield = false)
        {
            Map map = Map;
            base.Impact(hitThing, blockedByShield);
            if (map == null)
            {
                return;
            }

            IntVec3 position = Position;
            GenExplosion.DoExplosion(
                position,
                map,
                def.projectile.explosionRadius,
                DamageDef,
                launcher,
                DamageAmount,
                ArmorPenetration,
                null,
                equipmentDef,
                def,
                intendedTarget.Thing,
                null,
                0f,
                1,
                null,
                null,
                255,
                applyDamageToExplosionCellsNeighbors: false,
                null,
                0f,
                1,
                def.projectile.explosionChanceToStartFire,
                damageFalloff: false,
                null,
                null,
                null,
                doVisualEffects: true,
                DamageDef.expolosionPropagationSpeed,
                0f,
                doSoundEffects: true,
                null,
                def.projectile.screenShakeFactor);
        }
    }
}
