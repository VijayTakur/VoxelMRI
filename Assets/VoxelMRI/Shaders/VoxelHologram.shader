Shader "VoxelMRI/HologramSlice"
{
    Properties
    {
        _Color ("Main Color", Color) = (0.2, 0.7, 1.0, 0.4)
        _RimColor ("Rim Color", Color) = (0.5, 0.9, 1.0, 0.8)
        _RimPower ("Rim Power", Range(0.5, 8.0)) = 2.5
        _ScanSpeed ("Scanline Speed", Float) = 2.0
        _ScanTiling ("Scanline Density", Float) = 80.0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 100

        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Back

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
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float3 viewDir : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            fixed4 _Color;
            fixed4 _RimColor;
            float _RimPower;
            float _ScanSpeed;
            float _ScanTiling;

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.vertex = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.viewDir = normalize(UnityWorldSpaceViewDir(o.worldPos));
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float NdotV = max(0.0, dot(normalize(i.normal), normalize(i.viewDir)));
                float rim = pow(1.0 - NdotV, _RimPower);

                // Animated scanline across slice height
                float scan = sin(i.worldPos.y * _ScanTiling - _Time.y * _ScanSpeed) * 0.5 + 0.5;
                scan = pow(scan, 3.0) * 0.3;

                fixed4 col = _Color + _RimColor * rim + scan * _RimColor;
                col.a = saturate(_Color.a + rim * 0.6 + scan * 0.3);
                return col;
            }
            ENDCG
        }
    }
}
