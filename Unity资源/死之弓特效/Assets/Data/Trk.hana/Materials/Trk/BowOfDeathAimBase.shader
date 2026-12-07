// 死之弓四阶蓄力基底层：贴图火苗形体 + 高斯光团。
// 光团亮度按 exp(-(r/半径)^指数) 连续衰减；火苗用向上移动的噪声场侵蚀贴图 alpha 并叠加明暗闪烁。
Shader "Trk/BowOfDeathAimBase"
{
    Properties
    {
        _MainTex ("Fire source texture", 2D) = "white" {}
        _Color ("Layer tint and alpha", Color) = (1,1,1,1)
        _GlowRadius ("Gaussian glow radius", Range(0.05,0.6)) = 0.24
        _GlowFalloff ("Gaussian falloff exponent", Range(1,4)) = 2
        _GlowAspect ("Glow X/Z aspect", Range(0.4,2.5)) = 1.3
        _GlowBrightness ("Glow brightness", Range(0,4)) = 1.5
        _GlowColor ("Glow and flame tint", Color) = (1,0.08,0.06,1)
        _CoreColor ("Hot core color", Color) = (1,0.55,0.45,1)
        _CoreStrength ("Hot core strength", Range(0,3)) = 1
        _FlameStrength ("Flame body strength", Range(0,2)) = 1
        _FlameScroll ("Flame upward transport", Range(0,2)) = 0.55
        _FlameErosion ("Flame noise erosion", Range(0,1)) = 0.45
        _FlameFlicker ("Flame flicker", Range(0,1)) = 0.35
        _FlameCut ("Source alpha cutoff", Range(0,0.3)) = 0.06
        _FlameSoft ("Source alpha softness", Range(0.01,0.3)) = 0.07
        _TurbulenceScale ("Flame turbulence scale", Range(0.5,8)) = 3.2
        _TurbulenceSpeed ("Flame turbulence speed", Range(0,2)) = 0.45
        [Toggle] _UseRealTime ("Animate while game paused", Float) = 1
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
            float4 _Color, _GlowColor, _CoreColor;
            float _GlowRadius, _GlowFalloff, _GlowAspect, _GlowBrightness, _CoreStrength;
            float _FlameStrength, _FlameScroll, _FlameErosion, _FlameFlicker, _FlameCut, _FlameSoft;
            float _TurbulenceScale, _TurbulenceSpeed, _UseRealTime, _PreviewClockEnabled, _PreviewSeconds;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float Hash(float2 p)
            {
                float3 q = frac(float3(p.x, p.y, p.x) * .1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise(float2 p)
            {
                float2 c = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(c), Hash(c + float2(1, 0)), f.x),
                    lerp(Hash(c + float2(0, 1)), Hash(c + 1.0), f.x), f.y);
            }

            float Fbm(float2 p)
            {
                return Noise(p) * .57 + Noise(p * 2.03 + 7.1) * .28 + Noise(p * 4.11 + 19.4) * .15;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float seconds = _PreviewClockEnabled > .5 ? _PreviewSeconds : (_UseRealTime > .5 ? _Time.y : 0.0);
                float2 uv = i.uv;

                // 高斯光团：以画布中心为原点，_GlowAspect 修正 Z 方向椭率，_GlowFalloff=2 时即为标准高斯。
                float2 offset = (uv - 0.5) * float2(1.0, _GlowAspect);
                float radius = length(offset) / max(_GlowRadius, 0.001);
                float glow = exp(-pow(radius, _GlowFalloff));
                float core = exp(-pow(radius * 2.4, 2.0));

                // 火苗：噪声场随 _FlameScroll 向上输送，用于侵蚀贴图 alpha 并产生明暗闪烁。
                float2 turbulent = uv * _TurbulenceScale;
                // 噪声场向上输送：2.5 倍系数让 _FlameScroll=0.55 时约每 3 秒越过一个噪声特征，火焰变化肉眼可辨。
                float rise = seconds * _FlameScroll * 2.5;
                float2 warp = (float2(Fbm(turbulent + float2(0.0, -rise)), Fbm(turbulent + float2(17.3, -rise * 0.83))) - 0.5)
                    * (_FlameErosion * 0.35);
                float4 source = tex2D(_MainTex, uv + warp);
                float shape = smoothstep(_FlameCut, _FlameCut + max(_FlameSoft, 0.001), source.a);
                float burn = Fbm(turbulent * float2(1.0, 0.55) + float2(3.7, -rise * 1.35));
                float flicker = 1.0 - _FlameFlicker * 0.5 * (1.0 - Fbm(turbulent * 0.7 + float2(11.0, -rise * 1.9)));
                float flame = shape * saturate(1.0 - _FlameErosion * burn) * flicker;

                // 画布边缘柔化：避免贴图内容触到四边形边界时出现直线切口。
                float edge = smoothstep(0.0, 0.04, uv.x) * smoothstep(1.0, 0.96, uv.x)
                    * smoothstep(0.0, 0.04, uv.y) * smoothstep(1.0, 0.96, uv.y);
                flame *= edge;

                // 光团与火焰按 Alpha 叠加而不是相加饱和：核心区不会长期顶到 1.0，火焰变化才不会被削平。
                float glowAlpha = glow * 0.85;
                float flameAlpha = saturate(flame * _FlameStrength);
                float alpha = 1.0 - (1.0 - glowAlpha) * (1.0 - flameAlpha);
                float3 rgb = _GlowColor.rgb * glow * _GlowBrightness
                    + _CoreColor.rgb * core * _CoreStrength
                    + source.rgb * flame * _FlameStrength * 1.6;
                return float4(rgb * _Color.rgb, alpha * _Color.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
