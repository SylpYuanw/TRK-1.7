using UnityEngine;

namespace XIYUNTE
{
    public static class DeathBowVfxGeometry
    {
        // 局部原点为手持图中心，箭心和弓侧风纹在握柄侧共用一个发射点。
        private const float TipBeyondGrip = 0.831f;
        private const float LineSideOffset = -0.15f;

        public static float MirrorSign(float aimAngle)
        {
            float angle = Mathf.Repeat(aimAngle, 360f);
            return angle > 180f && angle < 360f ? -1f : 1f;
        }

        public static float Rotation(float aimAngle) => aimAngle - 90f;

        // 与 PawnRenderUtility.DrawEquipmentAiming 选用 plane10Flip 的区间同步。
        public static float WeaponMirrorSign(float aimAngle) => aimAngle > 200f && aimAngle < 340f ? -1f : 1f;

        // 从射手原点沿瞄准方向加上持握距离，箭心和弓侧风纹共用局部偏移。
        public static Vector3 ArrowOffset(float distance, float aimAngle)
        {
            var local = new Vector3(distance + TipBeyondGrip, 0f, LineSideOffset * WeaponMirrorSign(aimAngle));
            return Quaternion.AngleAxis(Rotation(aimAngle), Vector3.up) * local;
        }

        // 从当前箭尖沿流线退回持握处，保留完整的侧移和手持绘制偏移。
        internal static Vector3 StreakCenter(Vector3 tip, float rotation)
        {
            return tip - Quaternion.AngleAxis(rotation, Vector3.up) * new Vector3(TipBeyondGrip, 0f, 0f);
        }
    }
}
