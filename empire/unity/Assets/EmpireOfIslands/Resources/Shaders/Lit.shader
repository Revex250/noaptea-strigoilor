Shader "EmpireOfIslands/Lit"
{
    Properties
    {
        _MainTex ("Pattern", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Glossiness ("Smoothness", Range(0,1)) = 0.2
        _Metallic ("Metallic", Range(0,1)) = 0
        _Glow ("Night glow", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap;
        half _Glossiness, _Metallic;
        float _NightAmount;
        fixed4 _Glow;
        struct Input { float2 uv_MainTex; float4 color : COLOR; float3 worldPos; };
        UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
        UNITY_INSTANCING_BUFFER_END(Props)

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 t = tex2D(_MainTex, IN.uv_MainTex);
            float grime = 0.86 + 0.14 * saturate(IN.worldPos.y * 1.3);
            o.Albedo = t.rgb * unity_ColorSpaceDouble.rgb * IN.color.rgb * UNITY_ACCESS_INSTANCED_PROP(Props, _Color).rgb * grime;
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            float pane = frac(sin(dot(floor(IN.worldPos * 1.7), float3(12.9, 78.2, 37.7))) * 43758.5);
            o.Emission = _Glow.rgb * _NightAmount * (pane > 0.35 ? 1.0 : 0.05);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
