using UnityEngine;

namespace XIYUNTE
{
    public static class DeathBowVfxGeometry
    {
        // 局部原点为手持图中心，箭心和弓侧风纹在握柄侧共用一个发射点。
        private const float TipBeyondGrip = 0.831f;
        private const float LineSideOffset = -0.2f;

        public static float MirrorSign(float aimAngle)
        {
            float angle = Mathf.Repeat(aimAngle, 360f);
            return angle > 180f && angle < 360f ? -1f : 1f;
        }

        public static float Rotation(float aimAngle) => aimAngle - 90f;

        // 与 PawnRenderUtility.DrawEquipmentAiming 选用 plane10Flip 的区间同步。
        public static float WeaponMirrorSign(float aimAngle) => aimAngle > 200f && aimAngle < 340f ? -1f : 1f;

        // 运行时的 drawLoc 已含持握距离。独立预览从人物原点开始时传入手持距离。
        public static Vector3 ArrowOffset(float distance, float aimAngle)
        {
            var local = new Vector3(distance + TipBeyondGrip, 0f, LineSideOffset * WeaponMirrorSign(aimAngle));
            return Quaternion.AngleAxis(Rotation(aimAngle), Vector3.up) * local;
        }
    }
}
