using System;
using System.IO;
using UnityEngine;

namespace XIYUNTE
{
    // 三个网格共用一份 60 Hz 粒子轨迹。在生成首个瞄准特效时读取一次。
    internal sealed class ShiBowGeometry
    {
        internal const int CycleTicks = 600;
        internal static int Phase(int shooterId) => (shooterId & 1023) * 137 % CycleTicks;
        internal const float OriginX = 4.454f;
        internal const float OriginY = 3.1f;
        internal const float WorldScale = 1.231f / OriginX;
        private const int Width = 160;
        private readonly Texture2D motion;
        internal readonly Mesh Body;
        internal readonly Mesh Core;
        internal readonly Mesh Head;

        internal ShiBowGeometry(Stream input)
        {
            using (var reader = new BinaryReader(input))
            {
                if (reader.ReadUInt32() != 0x31494853)
                    throw new InvalidDataException("Invalid ShiBow mesh header.");
                Body = ReadMesh(reader, "ShiBow.Body");
                Core = ReadMesh(reader, "ShiBow.Core");
                Head = ReadMesh(reader, "ShiBow.Head");
                var pixels = new Color32[Width * CycleTicks];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = new Color32(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
                if (input.Position != input.Length)
                    throw new InvalidDataException("Unexpected ShiBow trajectory data.");
                motion = new Texture2D(Width, CycleTicks, TextureFormat.RGBA32, false, true)
                {
                    name = "ShiBow.Motion",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                motion.SetPixels32(pixels);
                motion.Apply(false, true);
            }
        }

        private static Mesh ReadMesh(BinaryReader reader, string name)
        {
            int count = reader.ReadInt32();
            int[] indices = new int[reader.ReadInt32()];
            var positions = new Vector3[count];
            var uv = new Vector2[count];
            var layers = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                positions[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                layers[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            }
            for (int i = 0; i < indices.Length; i++)
                indices[i] = reader.ReadUInt16();
            return new Mesh
            {
                name = name,
                vertices = positions,
                uv = uv,
                uv2 = layers,
                triangles = indices,
                bounds = new Bounds(Vector3.zero, new Vector3(13f, 0.4f, 5f))
            };
        }

        internal void Bind(Material mat, Func<string, Texture2D> load)
        {
            mat.SetTexture("_MainTex", load("Fx_T_Shape_Dot_01_hw"));
            mat.SetTexture("_Trail", load("Fx_T_Shape_Trail_01"));
            mat.SetTexture("_Slash", load("Fx_T_Shape_Slash_20"));
            mat.SetTexture("_Flow", load("fx_t_noise_03"));
            mat.SetTexture("_Erode", load("fx_t_noise_21_hw"));
            mat.SetTexture("_Warp", load("fx_t_noise_12"));
            mat.SetTexture("_Motion", motion);
        }
    }
}
