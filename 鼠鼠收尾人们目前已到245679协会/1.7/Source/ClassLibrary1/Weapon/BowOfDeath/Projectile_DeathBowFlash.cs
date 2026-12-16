using RimWorld;
using UnityEngine;
using Verse;

namespace XIYUNTE
{
    // 四阶弹丸独立接入射出和命中回调。弹道、伤害及箭矢状态均由父类结算。
    public sealed class Projectile_DeathBowFlash : Projectile_DeathBowArrow
    {
        private Vector3 visualOffset;

        public override void Launch(Thing launcher, Vector3 origin, LocalTargetInfo usedTarget,
            LocalTargetInfo intendedTarget, ProjectileHitFlags hitFlags, bool preventFriendlyFire = false,
            Thing equipment = null, ThingDef targetCoverDef = null)
        {
            base.Launch(launcher, origin, usedTarget, intendedTarget, hitFlags, preventFriendlyFire, equipment, targetCoverDef);
            var streak = equipment?.TryGetComp<CompEquippable_DeathBow>()?.AimStreakFor(launcher);
            Vector3 tip = streak?.DrawPos ?? origin;
            tip.y = origin.y;
            visualOffset = tip - origin;

            // 射出风环沿用蓄力流线的中点和朝向，弹道散布只影响飞行与命中。
            float rotation = streak?.exactRotation ?? DeathBowVfxGeometry.Rotation(ExactRotation.eulerAngles.y);
            Vector3 release = streak != null ? DeathBowVfxGeometry.StreakCenter(tip, rotation) : origin;
            if (release.ShouldSpawnMotesAt(Map, drawOffscreen: false))
                Emit(Map, DeathBowDefOf.BowOfDeath_Release, release, rotation);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref visualOffset, "deathBowFlightOffset");
        }

        // 弓尖到弹道的衔接仅影响画面。最多六个 tick，且在前半程内完成。
        internal Vector3 VisualTip(Vector3 drawLoc)
        {
            int total = Mathf.CeilToInt(StartingTicksToImpact);
            int elapsed = total - ticksToImpact;
            if (elapsed >= 6 || ticksToImpact <= elapsed) return drawLoc;
            float blend = Mathf.Max(elapsed / 6f, 2f * elapsed / total);
            return drawLoc + visualOffset * Mathf.Clamp01(1f - blend);
        }

        internal int FlightFrame => (Find.TickManager.TicksGame + ShiBowGeometry.Phase(launcher?.thingIDNumber ?? 0))
            % ShiBowGeometry.CycleTicks;

        protected override void Impact(Thing hitThing, bool blockedByShield = false)
        {
            // 范围护盾在拦截点回调 Impact(null, true)。个人护盾仍按命中的 Pawn 处理。
            Vector3 pos;
            if (blockedByShield && hitThing == null)
                pos = ExactPosition;
            else if (hitThing is Pawn pawn && !pawn.Dead)
                pos = pawn.DrawPos;
            else
            {
                base.Impact(hitThing, blockedByShield);
                return;
            }

            // 结算前记录位置和朝向，使致命一箭仍能显示亮光与火星。
            Map map = Map;
            float rotation = DeathBowVfxGeometry.Rotation(ExactRotation.eulerAngles.y);
            base.Impact(hitThing, blockedByShield);
            if (!pos.ShouldSpawnMotesAt(map, drawOffscreen: false)) return;
            Emit(map, DeathBowDefOf.BowOfDeath_Embers, pos, rotation);
            Emit(map, DeathBowDefOf.BowOfDeath_Impact, pos, rotation);
        }

        private static void Emit(Map map, FleckDef def, Vector3 pos, float rotation)
        {
            var data = FleckMaker.GetDataStatic(pos, map, def);
            data.rotation = rotation;
            map.flecks.CreateFleck(data);
        }
    }

    // 原版 Projectile.DrawAt 已处理弧高、阴影和旋转。四阶只提交一次动态箭心网格。
    public sealed class Graphic_DeathBowFlight : Graphic_Single
    {
        public override void DrawWorker(Vector3 loc, Rot4 rot, ThingDef thingDef, Thing thing, float extraRotation)
        {
            var arrow = (Projectile_DeathBowFlash)thing;
            Graphic_DeathBowWindMote.DrawFlight(MatSingle, arrow.VisualTip(loc), extraRotation, arrow.FlightFrame);
        }
    }
}
