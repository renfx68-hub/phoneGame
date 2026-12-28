// Pipeline-agnostic low-poly shader (works in Built-in RP and URP).
// Lighting comes from global values set by DayNightCycle, not from Unity lights.
Shader "PhoneGame/VertexColorLit"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Emission ("Emission", Float) = 0
        [HideInInspector] _SrcBlend ("SrcBlend", Float) = 1
        [HideInInspector] _DstBlend ("DstBlend", Float) = 0
        [HideInInspector] _ZWrite ("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Color;
            float _Emission;
            float4 _PG_SunDir;
            float4 _PG_SunColor;
            float4 _PG_Ambient;
            float4 _PG_FogColor;
            float4 _PG_FogParams;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color  : COLOR;
            };

            struct v2f
            {
                float4 pos   : SV_POSITION;
                float4 color : COLOR;
                float3 wn    : TEXCOORD0;
                float3 wp    : TEXCOORD1;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wn = UnityObjectToWorldNormal(v.normal);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.color = v.color * _Color;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.wn);
                float3 l = normalize(_PG_SunDir.xyz + float3(0, 0.0001, 0));
                float ndl = saturate(dot(n, l));
                float3 light = _PG_Ambient.rgb + _PG_SunColor.rgb * ndl;
                float3 col = i.color.rgb * light + i.color.rgb * _Emission;
                float dist = distance(_WorldSpaceCameraPos.xyz, i.wp);
                float f = saturate((dist - _PG_FogParams.x) / max(0.001, _PG_FogParams.y - _PG_FogParams.x));
                col = lerp(col, _PG_FogColor.rgb, f);
                return float4(col, i.color.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
