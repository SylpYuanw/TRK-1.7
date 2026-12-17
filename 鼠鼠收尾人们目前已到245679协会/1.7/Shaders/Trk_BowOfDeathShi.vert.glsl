#version 450
layout(binding = 11, set = 2)
uniform sampler2D _Trail; // @default = black
layout(binding = 13, set = 2)
uniform sampler2D _Warp; // @default = gray
layout(binding = 1, set = 2)
uniform sampler2D _Erode; // @default = gray
layout(binding = 3, set = 2)
uniform sampler2D _Flow; // @default = gray
layout(binding = 9, set = 2)
uniform sampler2D _Slash; // @default = black
layout(binding = 5, set = 2)
uniform sampler2D _MainTex; // @default = black


#line 56 0
struct RU_MaterialData_0
{
    vec4 _Color; // @default = vec4(1, 1, 1, 1) @color
    vec4 _Fx; // @default = vec4(0, 1, 0, 0)
};


#line 60
layout(binding = 0, set = 2, std140) uniform block_RU_MaterialData_0
{
    vec4 _Color; // @default = vec4(1, 1, 1, 1) @color
    vec4 _Fx; // @default = vec4(0, 1, 0, 0)
}RU_Material_0;

#line 97
layout(binding = 7, set = 2)
uniform sampler2D _Motion; // @default = black


#line 99



#line 15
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

#line 104
vec4 RU_tex2Dlod_Motion_0(vec4 uv_0)
{

#line 104
    return (textureLod(_Motion, (vec2(uv_0.x, 1.0 - uv_0.y)), (uv_0.w)));
}


#line 23
vec4 UnityObjectToClipPos_0(vec4 p_0)
{

#line 23
    return ((((((p_0) * (transpose(RU_Object_0.model_0))))) * (transpose(RU_Camera_0.ViewProj_0))));
}


#line 23
layout(location = 1)
out vec2 entryPointParam_vert_uv_0;


#line 23
layout(location = 5)
out vec4 entryPointParam_vert_params0_0;


#line 23
layout(location = 6)
out float entryPointParam_vert_height_0;


#line 23
layout(location = 0) in vec4 v_vertex_0; // @vertex Position required


#line 23
layout(location = 1) in vec2 v_uv_0; // @vertex TexCoord0 optional


#line 23
layout(location = 5) in vec2 v_layer_0; // @vertex TexCoord1 optional


#line 149
struct OutputData_0
{
    vec4 pos_0;
    vec2 uv_1;
    vec4 params0_0;
    float height_0;
};


#line 149
void main()
{

#line 149
    float kind_0 = v_layer_0.x;

#line 149
    vec2 xy_0 = v_vertex_0.xy;

#line 149
    float _S1 = v_vertex_0.z;

#line 149
    float _S2 = v_layer_0.y;

#line 149
    bool _S3 = kind_0 < 0.5;

#line 149
    bool _S4;

#line 149
    if(_S3)
    {

#line 149
        _S4 = true;

#line 149
    }
    else
    {

#line 149
        if(kind_0 > 2.5)
        {

#line 149
            _S4 = kind_0 < 4.5;

#line 149
        }
        else
        {

#line 149
            _S4 = false;

#line 149
        }

#line 149
    }

#line 149
    float red_0;

#line 149
    float alpha_0;

#line 149
    float cutoff_0;

#line 149
    if(_S4)
    {

#line 149
        float row_0 = (RU_Material_0._Fx.x + 0.5) / 600.0;

#line 149
        vec4 bits_0 = RU_tex2Dlod_Motion_0(vec4(v_vertex_0.z, row_0, 0.0, 0.0));

#line 149
        xy_0 = (bits_0.xz + bits_0.yw * 256.0) * 0.2490234375 - 32.0;

#line 149
        if(kind_0 > 2.5)
        {

#line 149
            _S4 = kind_0 < 3.5;

#line 149
        }
        else
        {

#line 149
            _S4 = false;

#line 149
        }

#line 149
        if(_S4)
        {

#line 149
            xy_0[1] = (bits_0.z + bits_0.w * 256.0) * 0.0038909912109375 + 2.75;

#line 149
        }

#line 149
        vec4 state_0 = RU_tex2Dlod_Motion_0(vec4(v_layer_0.y, row_0, 0.0, 0.0));

#line 149
        float _S5 = state_0.x;

#line 149
        float _S6 = state_0.y;

#line 149
        float alpha_1 = state_0.w;

#line 149
        xy_0 = xy_0 * alpha_1;

#line 149
        red_0 = _S5;

#line 149
        alpha_0 = alpha_1;

#line 149
        cutoff_0 = _S6;

#line 149
    }
    else
    {

#line 149
        red_0 = _S1;

#line 149
        alpha_0 = _S2;

#line 149
        cutoff_0 = 1.0;

#line 149
    }

#line 149
    OutputData_0 o_0;

#line 149
    vec2 _S7 = (xy_0 - RU_Material_0._Fx.zw) * RU_Material_0._Fx.y;

#line 149
    vec2 p_1;

#line 149
    if(kind_0 < 2.5)
    {

#line 149
        vec2 raw_0 = xy_0 * RU_Material_0._Fx.y;

#line 149
        if(kind_0 > 1.5)
        {

#line 149
            float _S8 = raw_0.y;

#line 149
            p_1 = vec2((raw_0.x - (-0.18000000715255737 - 0.23999999463558197 * _S8)) * 0.54000002145767212, -0.2800000011920929 + _S8 * 0.72000002861022949 - 0.31000000238418579);

#line 149
        }
        else
        {

#line 149
            float center_0;

#line 149
            if(_S3)
            {

#line 149
                center_0 = 0.05000000074505806 - 0.62000000476837158 * raw_0.y;

#line 149
            }
            else
            {

#line 149
                center_0 = 0.31999999284744263 - 0.72000002861022949 * raw_0.y;

#line 149
            }

#line 149
            float rise_0 = raw_0.y * 0.92000001668930054 - 0.18000000715255737;

#line 149
            p_1 = vec2((raw_0.x - center_0) * 0.69999998807907104 - RU_Material_0._Fx.z * rise_0, -0.2800000011920929 + rise_0);

#line 149
        }

#line 149
        p_1 = mix(vec2(raw_0.x, (xy_0.y - RU_Material_0._Fx.w) * RU_Material_0._Fx.y), p_1, vec2(0.5));

#line 149
    }
    else
    {

#line 149
        p_1 = _S7;

#line 149
    }

#line 149
    o_0.pos_0 = UnityObjectToClipPos_0(vec4(p_1.x, 0.0, p_1.y, 1.0));

#line 149
    o_0.uv_1 = v_uv_0;

#line 149
    o_0.params0_0 = vec4(kind_0, red_0, alpha_0, cutoff_0);

#line 149
    o_0.height_0 = xy_0.y;

#line 149
    OutputData_0 _S9 = o_0;

#line 149
    gl_Position = o_0.pos_0;

#line 149
    entryPointParam_vert_uv_0 = _S9.uv_1;

#line 149
    entryPointParam_vert_params0_0 = _S9.params0_0;

#line 149
    entryPointParam_vert_height_0 = _S9.height_0;

#line 149
    return;
}


// @rimunity-host-matrices 1
