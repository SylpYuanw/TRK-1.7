#version 450
float RU_CompatPow2(float x) {
    float result = float(1.0);
    x *= x;
    result *= x;
    return result;
}
float RU_CompatSmoothstep(float low, float high, float x) {
    if (low == high) return step(low, x);
    float t = clamp((x - low) / (high - low), 0.0, 1.0);
    return t * t * (3.0 - 2.0 * t);
}
vec2 RU_CompatPow2(vec2 x) {
    vec2 result = vec2(1.0);
    x *= x;
    result *= x;
    return result;
}
vec2 RU_CompatSmoothstep(vec2 low, vec2 high, vec2 x) {
    return vec2(RU_CompatSmoothstep(low.x, high.x, x.x), RU_CompatSmoothstep(low.y, high.y, x.y));
}
vec2 RU_CompatSmoothstep(float low, float high, vec2 x) { return RU_CompatSmoothstep(vec2(low), vec2(high), x); }
vec3 RU_CompatPow2(vec3 x) {
    vec3 result = vec3(1.0);
    x *= x;
    result *= x;
    return result;
}
vec3 RU_CompatSmoothstep(vec3 low, vec3 high, vec3 x) {
    return vec3(RU_CompatSmoothstep(low.x, high.x, x.x), RU_CompatSmoothstep(low.y, high.y, x.y), RU_CompatSmoothstep(low.z, high.z, x.z));
}
vec3 RU_CompatSmoothstep(float low, float high, vec3 x) { return RU_CompatSmoothstep(vec3(low), vec3(high), x); }
vec4 RU_CompatPow2(vec4 x) {
    vec4 result = vec4(1.0);
    x *= x;
    result *= x;
    return result;
}
vec4 RU_CompatSmoothstep(vec4 low, vec4 high, vec4 x) {
    return vec4(RU_CompatSmoothstep(low.x, high.x, x.x), RU_CompatSmoothstep(low.y, high.y, x.y), RU_CompatSmoothstep(low.z, high.z, x.z), RU_CompatSmoothstep(low.w, high.w, x.w));
}
vec4 RU_CompatSmoothstep(float low, float high, vec4 x) { return RU_CompatSmoothstep(vec4(low), vec4(high), x); }


#line 56 0
struct RU_MaterialData_0
{
    vec4 _Color; // @default = vec4(1, 1, 1, 1) @color
    vec4 _CoreColor; // @default = vec4(1, 0.55, 0.45, 1) @color
    float _CoreStrength; // @default = 1
    float _FlameCut; // @default = 0.06
    float _FlameErosion; // @default = 0.45
    float _FlameFlicker; // @default = 0.35
    float _FlameScroll; // @default = 0.55
    float _FlameSoft; // @default = 0.07
    float _FlameStrength; // @default = 1
    float _GlowAspect; // @default = 1.3
    float _GlowBrightness; // @default = 1.5
    vec4 _GlowColor; // @default = vec4(1, 0.08, 0.06, 1) @color
    float _GlowFalloff; // @default = 2
    float _GlowRadius; // @default = 0.24
    float _PreviewClockEnabled; // @default = 0
    float _PreviewSeconds; // @default = 0
    vec4 _Time;
    float _TurbulenceScale; // @default = 3.2
    float _TurbulenceSpeed; // @default = 0.45
    float _UseRealTime; // @default = 1
};


#line 78
layout(binding = 0, set = 2, std140) uniform block_RU_MaterialData_0
{
    vec4 _Color; // @default = vec4(1, 1, 1, 1) @color
    vec4 _CoreColor; // @default = vec4(1, 0.55, 0.45, 1) @color
    float _CoreStrength; // @default = 1
    float _FlameCut; // @default = 0.06
    float _FlameErosion; // @default = 0.45
    float _FlameFlicker; // @default = 0.35
    float _FlameScroll; // @default = 0.55
    float _FlameSoft; // @default = 0.07
    float _FlameStrength; // @default = 1
    float _GlowAspect; // @default = 1.3
    float _GlowBrightness; // @default = 1.5
    vec4 _GlowColor; // @default = vec4(1, 0.08, 0.06, 1) @color
    float _GlowFalloff; // @default = 2
    float _GlowRadius; // @default = 0.24
    float _PreviewClockEnabled; // @default = 0
    float _PreviewSeconds; // @default = 0
    vec4 _Time;
    float _TurbulenceScale; // @default = 3.2
    float _UseRealTime; // @default = 1
}RU_Material_0;

#line 100
layout(binding = 1, set = 2)
uniform sampler2D _MainTex; // @default = white


#line 102



#line 14946 1
float saturate_0(float x_0)
{

#line 14954
    return clamp(x_0, 0.0, 1.0);
}


#line 127 0
float Hash_0(vec2 p_0)
{

#line 127
    float _S1 = p_0.x;

#line 127
    vec3 q_0 = fract(vec3(_S1, p_0.y, _S1) * 0.1031000018119812);

#line 127
    vec3 q_1 = q_0 + dot(q_0, q_0.yzx + 33.3300018310546875);

#line 127
    return fract((q_1.x + q_1.y) * q_1.z);
}


#line 127
float Noise_0(vec2 p_1)
{

#line 127
    vec2 c_0 = floor(p_1);

#line 127
    vec2 f_0 = fract(p_1);

#line 127
    vec2 f_1 = f_0 * f_0 * (3.0 - 2.0 * f_0);

#line 127
    float _S2 = f_1.x;

#line 127
    return mix(mix(Hash_0(c_0), Hash_0(c_0 + vec2(1.0, 0.0)), _S2), mix(Hash_0(c_0 + vec2(0.0, 1.0)), Hash_0(c_0 + 1.0), _S2), f_1.y);
}


#line 127
float Fbm_0(vec2 p_2)
{

#line 127
    return Noise_0(p_2) * 0.56999999284744263 + Noise_0(p_2 * 2.02999997138977051 + 7.09999990463256836) * 0.2800000011920929 + Noise_0(p_2 * 4.1100001335144043 + 19.39999961853027344) * 0.15000000596046448;
}


#line 104
vec4 RU_tex2D_MainTex_0(vec2 uv_0)
{

#line 104
    return (texture(_MainTex, (vec2(uv_0.x, 1.0 - uv_0.y))));
}


#line 104
layout(location = 0)
out vec4 entryPointParam_frag_0;


#line 104
layout(location = 1) in vec2 i_uv_0; // @vertex TexCoord0 optional


#line 127
void main()
{

#line 127
    float seconds_0;

#line 127
    if((RU_Material_0._PreviewClockEnabled) > 0.5)
    {

#line 127
        seconds_0 = RU_Material_0._PreviewSeconds;

#line 127
    }
    else
    {

#line 127
        if((RU_Material_0._UseRealTime) > 0.5)
        {

#line 127
            seconds_0 = RU_Material_0._Time.y;

#line 127
        }
        else
        {

#line 127
            seconds_0 = 0.0;

#line 127
        }

#line 127
    }

#line 127
    float radius_0 = length((i_uv_0 - 0.5) * vec2(1.0, RU_Material_0._GlowAspect)) / max(RU_Material_0._GlowRadius, 0.00100000004749745);

#line 127
    float glow_0 = exp(- pow(radius_0, RU_Material_0._GlowFalloff));

#line 127
    vec2 turbulent_0 = i_uv_0 * RU_Material_0._TurbulenceScale;

#line 127
    float _S3 = - (seconds_0 * RU_Material_0._FlameScroll * 2.5);

#line 127
    vec4 source_0 = RU_tex2D_MainTex_0(i_uv_0 + (vec2(Fbm_0(turbulent_0 + vec2(0.0, _S3)), Fbm_0(turbulent_0 + vec2(17.29999923706054688, _S3 * 0.82999998331069946))) - 0.5) * (RU_Material_0._FlameErosion * 0.34999999403953552));

#line 127
    float _S4 = i_uv_0.x;

#line 127
    float _S5 = i_uv_0.y;

#line 127
    float flame_0 = RU_CompatSmoothstep(RU_Material_0._FlameCut, RU_Material_0._FlameCut + max(RU_Material_0._FlameSoft, 0.00100000004749745), source_0.w) * saturate_0(1.0 - RU_Material_0._FlameErosion * Fbm_0(turbulent_0 * vec2(1.0, 0.55000001192092896) + vec2(3.70000004768371582, _S3 * 1.35000002384185791))) * (1.0 - RU_Material_0._FlameFlicker * 0.5 * (1.0 - Fbm_0(turbulent_0 * 0.69999998807907104 + vec2(11.0, _S3 * 1.89999997615814209)))) * (RU_CompatSmoothstep(0.0, 0.03999999910593033, _S4) * RU_CompatSmoothstep(1.0, 0.95999997854232788, _S4) * RU_CompatSmoothstep(0.0, 0.03999999910593033, _S5) * RU_CompatSmoothstep(1.0, 0.95999997854232788, _S5));

#line 127
    entryPointParam_frag_0 = vec4((RU_Material_0._GlowColor.xyz * glow_0 * RU_Material_0._GlowBrightness + RU_Material_0._CoreColor.xyz * exp(- RU_CompatPow2(radius_0 * 2.40000009536743164)) * RU_Material_0._CoreStrength + source_0.xyz * flame_0 * RU_Material_0._FlameStrength * 1.60000002384185791) * RU_Material_0._Color.xyz, (1.0 - (1.0 - glow_0 * 0.85000002384185791) * (1.0 - saturate_0(flame_0 * RU_Material_0._FlameStrength))) * RU_Material_0._Color.w);

#line 127
    return;
}


// @rimunity-host-matrices 1
