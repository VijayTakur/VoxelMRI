Shader "VoxelMRI/VectorLatticeField"
{
    Properties
    {
        _Color ("Base Color", Color) = (1.0, 1.0, 1.0, 1.0)
        _PhaseTint ("Phase Tint", Color) = (0.2, 0.8, 0.6, 1.0)
        _Emission ("Emission Intensity", Range(0.0, 2.0)) = 0.5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 150

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float3 normal : TEXCOORD0;
                float4 color : COLOR;
                float3 worldPos : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            fixed4 _Color;
            fixed4 _PhaseTint;
            float _Emission;

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.vertex = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float3 lightDir = normalize(float3(0.4, 0.8, -0.4));
                float diff = max(0.2, dot(normalize(i.normal), lightDir));

                fixed4 c = i.color * _Color * diff;
                c.rgb += i.color.rgb * _PhaseTint.rgb * _Emission;
                return c;
            }
            ENDCG
        }
    }
}
