#version 450


#line 66 0
layout(binding = 1, set = 2)
uniform sampler2D _MainTex; // @default = white


#line 68



#line 56
struct RU_MaterialData_0
{
    vec4 _Color; // @default = vec4(1, 1, 1, 1) @color
    float _PreviewClockEnabled; // @default = 0
    float _PreviewSeconds; // @default = 0
};


#line 61
layout(binding = 0, set = 2, std140) uniform block_RU_MaterialData_0
{
    vec4 _Color; // @default = vec4(1, 1, 1, 1) @color
}RU_Material_0;

#line 73
vec4 RU_tex2Dlod_MainTex_0(vec4 uv_0)
{

#line 73
    return (textureLod(_MainTex, (vec2(uv_0.x, 1.0 - uv_0.y)), (uv_0.w)));
}


#line 73
layout(location = 0)
out vec4 entryPointParam_frag_0;


#line 73
layout(location = 1) in vec2 i_uv_0; // @vertex TexCoord0 optional




void main()
{

#line 79
    vec4 source_0 = RU_tex2Dlod_MainTex_0(vec4(i_uv_0, 0.0, 0.0));

#line 79
    entryPointParam_frag_0 = vec4(source_0.xyz * RU_Material_0._Color.xyz, source_0.w * (step(0.02999999932944775, i_uv_0.x) * step(0.02999999932944775, i_uv_0.y) * step(i_uv_0.x, 0.97000002861022949) * step(i_uv_0.y, 0.97000002861022949)) * RU_Material_0._Color.w);

#line 79
    return;
}


// @rimunity-host-matrices 1
