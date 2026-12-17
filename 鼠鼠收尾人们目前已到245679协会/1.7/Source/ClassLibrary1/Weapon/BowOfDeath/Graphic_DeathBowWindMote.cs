using UnityEngine;
using UnityEngine.Rendering;
using Verse;

namespace XIYUNTE
{
    // 三组网格共用材质，实例时钟、原点和淡入淡出通过 PropertyBlock 提交。
    [StaticConstructorOnStartup]
    public class Graphic_DeathBowWindMote : Graphic_Mote
    {
        private static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int FxId = Shader.PropertyToID("_Fx");
        private static ShiBowGeometry geometry;
        private static Material bound;

        internal static void Bind(Material material)
        {
            if (geometry == null)
                geometry = new ShiBowGeometry(typeof(ShiBowGeometry).Assembly.GetManifestResourceStream("XIYUNTE.ShiBow.meshbytes"));
            if (bound == material) return;
            geometry.Bind(material, name => ContentFinder<Texture2D>.Get("Trk/ShiBow/" + name));
            bound = material;
        }

        public override void DrawWorker(Vector3 loc, Rot4 rot, ThingDef thingDef, Thing thing, float extraRotation)
        {
            var mote = (Mote_DeathBowAimVfxBase)thing;
            var color = Color * mote.instanceColor;
            color.a *= mote.Alpha;
            if (color.a <= 0f) return;
            if (mote is Mote_DeathBowAimVfx body)
            {
                DrawBody(body, color);
                return;
            }
            DrawPart(mote.MeshFor(geometry), MatSingle, mote.DrawPos, mote.exactRotation, mote.DrawScale, color, mote.Parameters);
        }

        private void DrawBody(Mote_DeathBowAimVfx body, Color color)
        {
            var fx = body.Parameters;
            DeathBowVfxGeometry.BodyWind(body.AimAngle, out fx.z, out float eastWeight);
            var position = body.DrawPos;
            var scale = body.DrawScale;
            // 固定混合顺序，跨过正南或正北时保持两面风纹的叠放关系。区间外只绘制一次。
            if (eastWeight > 0f)
            {
                var east = color;
                east.a *= eastWeight;
                DrawPart(geometry.Body, MatSingle, position, 0f, scale, east, fx);
            }
            if (eastWeight < 1f)
            {
                scale.x = -scale.x;
                color.a *= 1f - eastWeight;
                DrawPart(geometry.Body, MatSingle, position, 0f, scale, color, fx);
            }
        }

        internal static void DrawFlight(Material material, Vector3 tip, float angle, int frame)
        {
            Bind(material);
            var fx = new Vector4(frame, ShiBowGeometry.WorldScale, ShiBowGeometry.OriginX, ShiBowGeometry.OriginY);
            DrawPart(geometry.Core, material, tip, DeathBowVfxGeometry.Rotation(angle),
                new Vector3(1f, 1f, DeathBowVfxGeometry.WeaponMirrorSign(angle)), Color.white, fx);
        }

        private static void DrawPart(Mesh mesh, Material material, Vector3 position, float rotation, Vector3 scale, Color color, Vector4 fx)
        {
            Block.Clear();
            Block.SetColor(ColorId, color);
            Block.SetVector(FxId, fx);
            var matrix = Matrix4x4.TRS(position, Quaternion.AngleAxis(rotation, Vector3.up), scale);
            Graphics.DrawMesh(mesh, matrix, material, 0, null, 0, Block, ShadowCastingMode.Off, false);
        }
    }
}
