Shader "Trk/DeliveryBoxChargeEnd"
{
    Properties
    {
        _MainTex ("Slash 09", 2D) = "black" {}
        _FireTex ("Fire 2x2", 2D) = "black" {}
        _SmokeTex ("Smoke 06", 2D) = "black" {}
        _DissolveTex ("Noise 15", 2D) = "gray" {}
        _NoiseTex ("Noise 08", 2D) = "gray" {}
        _SmokeDissolve ("Noise 12", 2D) = "gray" {}
        _SmokeNoise ("Noise 20", 2D) = "gray" {}
        _StarTex ("Star", 2D) = "black" {}
        _DotTex ("Ember", 2D) = "black" {}
        _Fx ("Seconds, seed, intensity, reserved", Vector) = (0,0,1,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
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

            sampler2D _MainTex, _FireTex, _SmokeTex, _DissolveTex, _NoiseTex;
            sampler2D _SmokeDissolve, _SmokeNoise, _StarTex, _DotTex;
            float4 _Fx;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float2 slot : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 state : TEXCOORD1; float localHeight : TEXCOORD2; };

            float hash(float n)
            {
                float k = frac(n * 0.1031);
                k *= k + 33.33;
                return frac(k * (k + k));
            }

            float2 spin(float2 p, float angle)
            {
                float s = sin(angle);
                float c = cos(angle);
                return float2(p.x * c - p.y * s, p.x * s + p.y * c);
            }

            v2f vert(appdata v)
            {
                // 槽号对应 Fire1 (2)、两路 Trail_Smoke1、Wind_Main1、Fire1 (1)、Star1、Spark1。
                float kind = v.slot.x;
                float rate = kind < 3.5 ? 2.0 : (kind < 4.5 ? 3.0 : 5.0);
                float slots = kind < 0.5 ? 8.0 : (kind < 2.5 ? 4.0 : (kind < 3.5 ? 5.0 : (kind < 4.5 ? 8.0 : 5.0)));
                float frame = ((_Fx.x + 4.0) * rate - v.slot.y) / slots;
                float age = frac(frame) * slots / rate;
                float id = floor(frame) * slots + v.slot.y + kind * 19.4 + _Fx.y * 83.0;
                float a = hash(id + 0.37);
                float b = hash(id + 5.41);
                float c = hash(id + 9.47);
                float life = kind < 0.5 ? 2.0 + 2.0 * a : (kind < 2.5 ? 1.0 + a : (kind < 4.5 ? 1.5 + a : 0.3 + 0.6 * a));
                float t = saturate(age / life);
                // 速度曲线 (1-t)^2 的积分同时控制减速位移和风带旋转。
                float travel = age * (1.0 - t + t * t / 3.0);
                float grow = 0.66 + 0.34 * (t + t * t * (1.0 - t));
                float d = hash(id + 2.86);
                float e = hash(id + 8.73);
                float2 xy = v.vertex.xy;
                float2 p;
                // 5.5° 正交参考相机。以脚底为原点，屏幕纵向分别投影高度和纵深。
                const float pitchSin = 0.095846;
                const float pitchCos = 0.995396;
                if (kind < 0.5)
                {
                    // Fire1 (2) 使用水平面片。角度在出生时确定，扩张曲线为 2t-t²。
                    float2 disk = spin(xy, b * 6.283185) * (8.0 + 4.0 * c) * t * (2.0 - t);
                    p = float2(disk.x, pitchSin * disk.y);
                }
                else if (kind < 2.5)
                {
                    // 两路侧烟来自半径 0.75、开角 60° 的圆锥边缘，各覆盖 90°。
                    float side = kind < 1.5 ? -1.0 : 1.0;
                    float move = (1.5 + b) * travel;
                    float2 rim = spin(float2(0.75 + 0.866025 * move, 0), (c - 0.5) * 1.570796);
                    float size = (3.0 + d) * (0.33 + t * (2.0 + t * (-1.99 + 0.66 * t)));
                    p = float2(side * rim.x, 0.5 * move * pitchCos + rim.y * pitchSin);
                    p += spin(xy, e * 6.283185) * size;
                }
                else if (kind < 3.5)
                {
                    // Helix_04 的局部 Y 轴翻转 180°，父级绕 X 轴转 90°。
                    float angle = b * 6.283185 + 1.745329 * travel;
                    float2 q = spin(xy * (1.5 + 1.5 * float2(c, d)), angle);
                    p = float2(-q.x, pitchSin * q.y + pitchCos * v.vertex.z * (0.5 + e)) * grow;
                }
                else if (kind < 4.5)
                {
                    // 环片节点局部 Z 缩放为 0.1，俯视方向与螺旋风带相反。
                    float2 q = spin(xy, 2.356194 * (1.0 + d) + age * (c - 0.5) * 1.745329);
                    p = float2(q.x, -pitchSin * q.y + pitchCos * v.vertex.z * 0.1) * (1.0 + 0.5 * e) * grow;
                }
                else
                {
                    // 星和火星由同一圆盘发射，星光绕中心转动，火星沿速度方向收窄。
                    float angle = b * 6.283185;
                    float speed = 1.0 + 4.0 * d;
                    if (kind < 5.5) angle += (0.1 + 0.9 * e) * travel;
                    float2 ring = spin(float2(1.5 * sqrt(c), 0), angle);
                    p = float2(ring.x, speed * travel * pitchCos + ring.y * pitchSin);
                    float shrink = (1.0 - t) * (1.0 - t);
                    if (kind < 5.5)
                    {
                        float turn = 6.283185 * c + age * (b - 0.5) * 1.745329;
                        p += spin(xy, turn) * (0.3 + 0.6 * e) * shrink;
                    }
                    else
                    {
                        float2 size = float2((0.03 + 0.03 * e) * (1.0 - t * t), (0.1 + 0.9 * b) * shrink);
                        p += xy * size;
                    }
                }

                float localHeight = p.y;
                p = p * 0.66 + float2(0, -0.74);
                if (t >= 1.0) p = float2(0, 0);
                v2f o;
                o.pos = UnityObjectToClipPos(float4(p.x, 0, p.y, 1));
                o.uv = v.uv;
                o.state = float4(kind, t, b, p.x);
                o.localHeight = localHeight;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float kind = i.state.x;
                float t = i.state.y;
                float seed = i.state.z;
                float2 uv = i.uv;
                float clock = _Fx.x;
                float3 tint;
                float alpha;
                if (kind > 0.5 && kind < 2.5)
                {
                    float2 offset = float2(seed, frac(seed * 7.83));
                    float2 noiseUV = (uv + offset + float2(0, clock * 0.2)) * 0.5;
                    float2 n = (tex2D(_SmokeNoise, noiseUV).rg - 0.5) * 0.1;
                    float2 st = uv + (uv - 0.5) * n;
                    float erosion = tex2D(_SmokeDissolve, st + offset).r;
                    float mask = tex2D(_SmokeTex, st).r;
                    float fade = min(t / 0.17, (1.0 - t) / 0.83);
                    alpha = mask * smoothstep(0.5, 1.0, erosion * mask + 0.75 - t * t) * fade * 0.588;
                    tint = lerp(float3(1.0,0.2,0.0), float3(0.5,0.25,0.25), saturate(t * 2.0));
                    tint *= mask * saturate(2.0 - 2.0 * t);
                    // Compact 的深度淡化以地面为零点，避免侧烟透出脚下平面。
                    alpha *= saturate(i.localHeight * 2.0);
                }
                else if (kind < 4.5)
                {
                    // 三路 AuraFire 共用噪声和溶解。火环从四格图选取固定子图。
                    float2 tileUV = uv;
                    if (kind > 3.5)
                    {
                        float tile = floor(seed * 4.0);
                        float2 corner = float2(tile - 2.0 * floor(tile * 0.5), 1.0 - floor(tile * 0.5));
                        tileUV = (clamp(uv, 0.002, 0.998) + corner) * 0.5;
                    }
                    float2 n = tex2D(_NoiseTex, tileUV * 5.0 + float2(-0.33,-0.15) * clock).rg - 0.5;
                    float strength = 0.1 + 0.9 * t * t * (2.0 - t);
                    if (kind < 0.5) strength *= 0.33;
                    else if (kind < 3.5) strength = 0.5;
                    float d = tex2D(_DissolveTex, (tileUV + n * strength) * float2(0.5,0.25)).r;
                    float mask;
                    float limit;
                    float curve = t + t * t * (1.0 - t);
                    if (kind < 0.5)
                    {
                        mask = tex2D(_SmokeTex, uv).r;
                        limit = lerp(0.8, 0.4, curve);
                        tint = lerp(float3(1.0, 0.15, 0.0), float3(0.5, 0.25, 0.25), saturate((t - 0.333) / 0.667));
                        alpha = saturate(t / 0.333);
                    }
                    else if (kind < 3.5)
                    {
                        mask = tex2D(_MainTex, uv).r;
                        limit = lerp(0.75, 0.37, curve);
                        tint = float3(1.0, 0.10, 0.0);
                        alpha = saturate(t / 0.333);
                    }
                    else
                    {
                        mask = tex2D(_FireTex, tileUV).r;
                        limit = lerp(0.60, 0.35, curve);
                        tint = lerp(float3(1.0, 0.15, 0.0), float3(0.25, 0.1, 0.1), saturate(t * 2.0));
                        alpha = saturate(t / 0.17);
                    }
                    float edge = mask * (mask * d + 2.0 * limit - 1.0) + limit - 1.0;
                    alpha *= smoothstep(0.0, 0.5, edge) * (1.0 - smoothstep(0.93, 1.0, t));
                    // 常规透明缓冲中补偿高亮截断造成的橙色损失。
                    tint *= float3(4.5, 6.1, 6.0);
                }
                else if (kind < 5.5)
                {
                    float star = tex2D(_StarTex, uv).r;
                    float limit = lerp(0.7, 0.35, smoothstep(0.0, 1.0, t));
                    alpha = star * smoothstep(0.5, 1.0, star + limit);
                    tint = lerp(float3(1.0, 0.7, 0.4), float3(0.25, 0.05, 0.05), saturate(t / 0.17)) * (1.0 + 4.0 * star);
                }
                else
                {
                    alpha = tex2D(_DotTex, uv).r;
                    tint = lerp(float3(1.0, 0.75, 0.5), float3(1.0, 0.0, 0.0), saturate(t / 0.333)) * 10.0;
                }
                // 将 HDR 亮度转成标准透明混合的覆盖率，边缘渐隐以限制影响范围。
                alpha *= _Fx.z * (1.0 - smoothstep(1.38, 1.55, abs(i.state.w)));
                float coverage = saturate(alpha * max(1.0, max(tint.r, max(tint.g, tint.b))));
                float3 rgb = saturate(tint * alpha / max(coverage, 0.00001));
                // 仅压缩火焰绿通道的亮端，细火星保留原有的白色高光。
                if (kind < 4.5) rgb.g -= max(0.0, rgb.g - 0.68) * 0.70;
                return float4(rgb, coverage);
            }
            ENDCG
        }
    }
    Fallback Off
}
