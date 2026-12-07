// 死之弓四阶蓄力流线层:自绘替代原版 MoteGlow,唯一的改动是画布最外 3% 的硬边界钳制。
// 原版 MoteGlow 画的是同一块 plane10,贴图内容之外若 alpha 非零,四边形的直边就会被显现;
// 这里 alpha 在最外圈恒为 0,加上 LOD0 采样,矩形边不可能出现。
Shader "Trk/BowOfDeathAimStreak"
{
    Properties
    {
        _MainTex ("Streak texture", 2D) = "white" {}
        _Color ("Layer tint and alpha", Color) = (1,1,1,1)
        _PreviewClockEnabled ("Preview clock enabled", Float) = 0
        _PreviewSeconds ("Preview seconds", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Lighting Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Color;
            float _PreviewClockEnabled, _PreviewSeconds;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                // LOD0:避免 mip 平均把透明区带上 alpha。
                float4 source = tex2Dlod(_MainTex, float4(i.uv, 0.0, 0.0));
                // 硬边界钳制:画布最外 3% 内 alpha 恒为 0。
                float borderClamp = step(0.03, i.uv.x) * step(0.03, i.uv.y) * step(i.uv.x, 0.97) * step(i.uv.y, 0.97);
                return float4(source.rgb * _Color.rgb, source.a * borderClamp * _Color.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
