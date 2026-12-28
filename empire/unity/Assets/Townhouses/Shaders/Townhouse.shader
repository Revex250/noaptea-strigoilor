// Standard (metallic) lighting. Vertex colour holds the paint colour and the baked contact shadows, stored in linear space.
Shader "Townhouses/Lit"
{
    Properties
    {
        _MainTex ("Albedo (mid grey = neutral)", 2D) = "grey" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Normal strength", Float) = 1
        _Glossiness ("Smoothness", Range(0,1)) = 0.15
        _Metallic ("Metallic", Range(0,1)) = 0
        _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma multi_compile_instancing
        #pragma target 3.0
        #include "UnityStandardUtils.cginc"
        sampler2D _MainTex, _BumpMap;
        half _Glossiness, _Metallic, _BumpScale;
        fixed4 _Color;
        struct Input { float2 uv_MainTex; float4 color : COLOR; };
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed3 paint = IN.color.rgb;
            #ifdef UNITY_COLORSPACE_GAMMA
            paint = LinearToGammaSpace(paint);
            #endif
            o.Albedo = tex2D(_MainTex, IN.uv_MainTex).rgb * unity_ColorSpaceDouble.rgb * paint * _Color.rgb;
            o.Normal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
