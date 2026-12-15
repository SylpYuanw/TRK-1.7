using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace XIYUNTE
{
    // 每个槽包含一份基础几何，UV1 保存发射器编号和槽号。每帧只提交时间、随机种子和强度。
    internal static class DeliveryBoxFxGeometry
    {
        internal static Mesh CreateShin()
        {
            var batch = new Batch();
            batch.Emit(Quad, 0, 4);
            batch.Emit(Quad, 1, 10);
            return batch.Build("DeliveryBox.Shin");
        }

        internal static Mesh CreateChargeEnd(Stream stream)
        {
            using (var reader = new BinaryReader(stream))
            {
                var helix = new Shape(reader);
                var fire = new Shape(reader);
                if (stream.Position != stream.Length)
                    throw new InvalidDataException("Unexpected ChargeEnd mesh data.");

                var batch = new Batch();
                batch.Emit(Quad, 0, 8);
                batch.Emit(Quad, 1, 4);
                batch.Emit(Quad, 2, 4);
                batch.Emit(helix, 3, 5);
                batch.Emit(fire, 4, 8);
                batch.Emit(Quad, 5, 5);
                batch.Emit(Quad, 6, 5);
                return batch.Build("DeliveryBox.ChargeEnd");
            }
        }

        private static readonly Shape Quad = new Shape();

        private sealed class Shape
        {
            internal readonly Vector3[] Positions;
            internal readonly Vector2[] UV;
            internal readonly int[] Indices;

            internal Shape()
            {
                Positions = new[] { new Vector3(-.5f, -.5f, 0), new Vector3(-.5f, .5f, 0),
                    new Vector3(.5f, .5f, 0), new Vector3(.5f, -.5f, 0) };
                UV = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
                Indices = new[] { 0, 1, 2, 0, 2, 3 };
            }

            // 各网格按顶点数、索引数、交错的 XYZ/UV 单精度浮点数、16 位三角形索引依次存储。
            internal Shape(BinaryReader reader)
            {
                int count = reader.ReadInt32();
                Indices = new int[reader.ReadInt32()];
                Positions = new Vector3[count];
                UV = new Vector2[count];
                for (int i = 0; i < count; i++)
                {
                    Positions[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    UV[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                }
                for (int i = 0; i < Indices.Length; i++)
                    Indices[i] = reader.ReadUInt16();
            }
        }

        private sealed class Batch
        {
            private readonly List<Vector3> positions = new List<Vector3>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<Vector2> slots = new List<Vector2>();
            private readonly List<int> indices = new List<int>();

            internal void Emit(Shape shape, int kind, int count)
            {
                for (int slot = 0; slot < count; slot++)
                {
                    int offset = positions.Count;
                    positions.AddRange(shape.Positions);
                    uv.AddRange(shape.UV);
                    for (int i = 0; i < shape.Positions.Length; i++)
                        slots.Add(new Vector2(kind, slot));
                    foreach (int index in shape.Indices)
                        indices.Add(offset + index);
                }
            }

            internal Mesh Build(string name)
            {
                return new Mesh
                {
                    name = name,
                    vertices = positions.ToArray(),
                    uv = uv.ToArray(),
                    uv2 = slots.ToArray(),
                    triangles = indices.ToArray(),
                    bounds = new Bounds(Vector3.zero, new Vector3(5f, 0.3f, 6f))
                };
            }
        }

        internal static void BindShin(Material mat, Func<string, Texture2D> texture)
        {
            mat.SetTexture("_MainTex", texture("Fx_T_Shape_Blur_01_Clamp"));
            mat.SetTexture("_DissolveTex", texture("Fx_T_Noise_41"));
            mat.SetTexture("_NoiseTex", texture("fx_t_noise_03"));
            mat.SetTexture("_DotTex", texture("Fx_T_Shape_Dot_01_hw"));
        }

        internal static void BindChargeEnd(Material mat, Func<string, Texture2D> texture)
        {
            mat.SetTexture("_MainTex", texture("Fx_T_Shape_Slash_09_hw"));
            mat.SetTexture("_FireTex", texture("Fx_T_Shape_Fire_01_2x2"));
            mat.SetTexture("_SmokeTex", texture("Fx_T_Shape_Smoke_06"));
            mat.SetTexture("_DissolveTex", texture("fx_t_noise_15_hw"));
            mat.SetTexture("_NoiseTex", texture("fx_t_noise_08"));
            mat.SetTexture("_SmokeDissolve", texture("fx_t_noise_12"));
            mat.SetTexture("_SmokeNoise", texture("fx_t_noise_20_hw"));
            mat.SetTexture("_StarTex", texture("Fx_T_Shape_Dia_01_hw"));
            mat.SetTexture("_DotTex", texture("Fx_T_Shape_Dot_01_hw"));
        }
    }
}
