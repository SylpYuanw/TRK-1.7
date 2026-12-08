#version 450
layout(binding = 1, set = 2)
uniform sampler2D _MainTex; // @default = white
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


#line 15 0
struct RU_CameraData_0
{
    mat4 ViewProj_0;
};


#line 16
layout(binding = 0, std140) uniform block_RU_CameraData_0
{
    mat4 ViewProj_0;
}RU_Camera_0;

#line 17
struct RU_ObjectData_0
{
    mat4 model_0;
};


#line 18
layout(push_constant, std430) uniform block_RU_ObjectData_0
{
    mat4 model_0;
}RU_Object_0;
vec4 UnityObjectToClipPos_0(vec4 p_0)
{

#line 23
    return ((((((p_0) * (transpose(RU_Object_0.model_0))))) * (transpose(RU_Camera_0.ViewProj_0))));
}


#line 127
layout(location = 1)
out vec2 entryPointParam_vert_uv_0;


#line 127
layout(location = 0) in vec4 v_vertex_0; // @vertex Position required


#line 127
layout(location = 1) in vec2 v_uv_0; // @vertex TexCoord0 optional


#line 127
struct v2f_0
{
    vec4 pos_0;
    vec2 uv_0;
};


#line 127
void main()
{

#line 127
    v2f_0 o_0;

#line 127
    o_0.pos_0 = UnityObjectToClipPos_0(v_vertex_0);

#line 127
    o_0.uv_0 = v_uv_0;

#line 127
    v2f_0 _S1 = o_0;

#line 127
    gl_Position = o_0.pos_0;

#line 127
    entryPointParam_vert_uv_0 = _S1.uv_0;

#line 127
    return;
}


// @rimunity-host-matrices 1
