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
            var bow = equipment?.TryGetComp<CompEquippable_DeathBow>();
            Vector3 tip = bow?.ShotOrigin(launcher, origin) ?? origin;
            visualOffset = tip - origin;
            Vector3 release = origin + visualOffset * 0.5f;
            if (release.ShouldSpawnMotesAt(Map, drawOffscreen: false))
                Emit(Map, DeathBowDefOf.BowOfDeath_Release, release, ExactRotation.eulerAngles.y);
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
            if (hitThing == null || blockedByShield)
            {
                base.Impact(hitThing, blockedByShield);
                return;
            }

            // 父类会销毁弹丸，结算前保存实际命中物的位置和入射方向。
            Map map = Map;
            Vector3 pos = hitThing is Pawn ? hitThing.DrawPos : ExactPosition;
            float angle = ExactRotation.eulerAngles.y;
            base.Impact(hitThing, blockedByShield);
            if (!pos.ShouldSpawnMotesAt(map, drawOffscreen: false)) return;
            Emit(map, DeathBowDefOf.BowOfDeath_Embers, pos, angle);
            Emit(map, DeathBowDefOf.BowOfDeath_Impact, pos, angle);
        }

        private static void Emit(Map map, FleckDef def, Vector3 pos, float angle)
        {
            var data = FleckMaker.GetDataStatic(pos, map, def);
            data.rotation = DeathBowVfxGeometry.Rotation(angle);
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
