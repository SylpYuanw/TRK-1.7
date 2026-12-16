using UnityEngine;
using Verse;

namespace XIYUNTE
{
    // 三个 Mote 由同一射手的时钟驱动。停瞄后保留最后姿态，按各 Def 的维护时限结束。
    public abstract class Mote_DeathBowAimVfxBase : MoteAttached
    {
        protected float AimAngle { get; private set; }
        protected virtual bool FollowWeapon => true;
        private Vector3 weaponTip;
        internal bool HasPose { get; private set; }
        private int phase;

        internal int Frame => (Find.TickManager.TicksGame + phase) % ShiBowGeometry.CycleTicks;
        internal abstract Mesh MeshFor(ShiBowGeometry geometry);

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            Pawn pawn = (Pawn)link1.Target.Thing;
            phase = (pawn.thingIDNumber & 1023) * 137 % ShiBowGeometry.CycleTicks;
            AimAngle = pawn.Rotation.AsAngle;
            HasPose = !FollowWeapon;
            exactRotation = 0f;
            UpdateAim(pawn);
            Graphic_DeathBowWindMote.Bind(Graphic.MatSingle);
        }

        protected override void TimeInterval(float deltaTime)
        {
            Pawn pawn = link1.Target.Thing as Pawn;
            if (pawn != null && pawn.Spawned && !pawn.Dead && UpdateAim(pawn))
                Maintain();
            base.TimeInterval(deltaTime);
        }

        private bool UpdateAim(Pawn pawn)
        {
            var warmup = pawn.stances?.curStance as Stance_Warmup;
            bool aiming = warmup != null && warmup.verb is Verb_DeathBowShot && warmup.verb.WarmingUp;
            if (!FollowWeapon && aiming && warmup.focusTarg.IsValid)
            {
                Vector3 delta = warmup.focusTarg.CenterVector3 - pawn.DrawPos;
                delta.y = 0f;
                if (delta.sqrMagnitude >= 0.01f) AimAngle = delta.AngleFlat();
            }
            return aiming;
        }

        internal void SetWeaponPose(Vector3 tip, float angle)
        {
            weaponTip = tip;
            AimAngle = angle;
            exactRotation = DeathBowVfxGeometry.Rotation(angle);
            HasPose = true;
        }

        // 仅接管平面坐标，绘制高度仍由各 Mote 的 altitudeLayer 决定。
        public override Vector3 DrawPos => FollowWeapon && HasPose
            ? new Vector3(weaponTip.x, base.DrawPos.y, weaponTip.z) : base.DrawPos;

        internal Vector3 DrawScale
        {
            get
            {
                var scale = ExactScale;
                if (FollowWeapon) scale.z *= DeathBowVfxGeometry.WeaponMirrorSign(AimAngle);
                else scale.x *= DeathBowVfxGeometry.MirrorSign(AimAngle);
                return scale;
            }
        }

        internal Vector4 Parameters => new Vector4(Frame, ShiBowGeometry.WorldScale,
            FollowWeapon ? ShiBowGeometry.OriginX : 0f, ShiBowGeometry.OriginY);
    }

    public class Mote_DeathBowAimVfx : Mote_DeathBowAimVfxBase
    {
        protected override bool FollowWeapon => false;
        internal override Mesh MeshFor(ShiBowGeometry geometry) => geometry.Body;
    }

    public class Mote_DeathBowAimStreakVfx : Mote_DeathBowAimVfxBase
    {
        internal override Mesh MeshFor(ShiBowGeometry geometry) => geometry.Core;
    }

    public class Mote_DeathBowAimChargeVfx : Mote_DeathBowAimVfxBase
    {
        internal override Mesh MeshFor(ShiBowGeometry geometry) => geometry.Head;
    }
}
