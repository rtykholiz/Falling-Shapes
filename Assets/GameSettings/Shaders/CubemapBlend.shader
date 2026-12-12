// Небо з двох кубічних текстур, що плавно змішуються (_Blend), з обертанням навколо Y.
// Як вбудований Skybox/Cubemap, але з другою текстурою: Unity не вміє змішувати два матеріали неба
Shader "Skybox/CubemapBlend"
{
    Properties
    {
        _Tint ("Tint Color", Color) = (0.5, 0.5, 0.5, 0.5)
        [Gamma] _Exposure ("Exposure", Range(0, 8)) = 1.0
        _Rotation ("Rotation", Range(0, 360)) = 0
        _Blend ("Blend", Range(0, 1)) = 0
        [NoScaleOffset] _TexA ("Cubemap A (HDR)", Cube) = "grey" {}
        [NoScaleOffset] _TexB ("Cubemap B (HDR)", Cube) = "grey" {}
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            samplerCUBE _TexA;
            half4 _TexA_HDR;
            samplerCUBE _TexB;
            half4 _TexB_HDR;
            half4 _Tint;
            half _Exposure;
            float _Rotation;
            half _Blend;

            float3 RotateAroundYInDegrees(float3 vertex, float degrees)
            {
                float alpha = degrees * UNITY_PI / 180.0;
                float sina, cosa;
                sincos(alpha, sina, cosa);
                float2x2 m = float2x2(cosa, -sina, sina, cosa);
                return float3(mul(m, vertex.xz), vertex.y).xzy;
            }

            struct appdata_t
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float3 texcoord : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(RotateAroundYInDegrees(v.vertex.xyz, _Rotation));
                o.texcoord = v.vertex.xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                half3 a = DecodeHDR(texCUBE(_TexA, i.texcoord), _TexA_HDR);
                half3 b = DecodeHDR(texCUBE(_TexB, i.texcoord), _TexB_HDR);
                half3 color = lerp(a, b, _Blend) * _Tint.rgb * unity_ColorSpaceDouble.rgb * _Exposure;
                return half4(color, 1);
            }
            ENDCG
        }
    }

    Fallback Off
}
