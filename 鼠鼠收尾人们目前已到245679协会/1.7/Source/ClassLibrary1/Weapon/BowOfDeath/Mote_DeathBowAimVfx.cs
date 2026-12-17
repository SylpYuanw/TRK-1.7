using UnityEngine;
using Verse;

namespace XIYUNTE
{
    // 三个 Mote 由同一射手的时钟驱动。停瞄后保留最后姿态，按各 Def 的维护时限结束。
    public abstract class Mote_DeathBowAimVfxBase : MoteAttached
    {
        internal float AimAngle { get; private set; }
        protected virtual bool FollowWeapon => true;
        protected virtual float AxialOffset => 0f;
        private Vector3 tipOffset;
        private int phase;

        internal int Frame => (Find.TickManager.TicksGame + phase) % ShiBowGeometry.CycleTicks;
        internal abstract Mesh MeshFor(ShiBowGeometry geometry);

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            Pawn pawn = (Pawn)link1.Target.Thing;
            phase = ShiBowGeometry.Phase(pawn.thingIDNumber);
            AimAngle = pawn.Rotation.AsAngle;
            tipOffset = Vector3.zero;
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
            if (!aiming) return false;
            if (warmup.focusTarg.IsValid)
            {
                Vector3 delta = warmup.focusTarg.CenterVector3 - pawn.DrawPos;
                delta.y = 0f;
                if (delta.sqrMagnitude >= 0.01f) AimAngle = delta.AngleFlat();
            }
            // 两个弓前网格在预热期间独立定位，停瞄时保留最后的局部偏移。
            if (FollowWeapon && pawn.equipment?.Primary is Thing_DeathBow bow)
            {
                float distance = (0.4f + bow.def.equippedDistanceOffset) * pawn.ageTracker.CurLifeStage.equipmentDrawDistanceFactor;
                tipOffset = DeathBowVfxGeometry.ArrowOffset(distance + AxialOffset, AimAngle)
                    + bow.GetComp<CompEquippable_DeathBow>().AppliedAimOffset;
                exactRotation = DeathBowVfxGeometry.Rotation(AimAngle);
            }
            return true;
        }

        public override Vector3 DrawPos => FollowWeapon ? base.DrawPos + tipOffset : base.DrawPos;

        internal Vector3 DrawScale
        {
            get
            {
                var scale = ExactScale;
                if (FollowWeapon) scale.z *= DeathBowVfxGeometry.WeaponMirrorSign(AimAngle);
                return scale;
            }
        }

        internal Vector4 Parameters => new Vector4(Frame, ShiBowGeometry.WorldScale,
            FollowWeapon ? ShiBowGeometry.OriginX : 0f, ShiBowGeometry.OriginY);
    }

    public class Mote_DeathBowAimVfx : Mote_DeathBowAimVfxBase
    {
        public override float Alpha => base.Alpha * 0.85f;
        protected override bool FollowWeapon => false;
        internal override Mesh MeshFor(ShiBowGeometry geometry) => geometry.Body;
    }

    public class Mote_DeathBowAimStreakVfx : Mote_DeathBowAimVfxBase
    {
        protected override float AxialOffset => -0.1f;
        internal override Mesh MeshFor(ShiBowGeometry geometry) => geometry.Core;
    }

    public class Mote_DeathBowAimChargeVfx : Mote_DeathBowAimVfxBase
    {
        internal override Mesh MeshFor(ShiBowGeometry geometry) => geometry.Head;
    }
}
