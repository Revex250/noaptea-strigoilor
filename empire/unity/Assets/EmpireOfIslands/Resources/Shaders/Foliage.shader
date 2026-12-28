Shader "EmpireOfIslands/Foliage"
{
    Properties { _MainTex ("Leaves", 2D) = "white" {} _Color ("Tint", Color) = (1,1,1,1) _Cutoff ("Cutoff", Range(0,1)) = 0.4 _Sway ("Sway", Float) = 0.02 }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert alphatest:_Cutoff addshadow vertex:vert
        #pragma target 3.0
        sampler2D _MainTex; float _Sway;
        struct Input { float2 uv_MainTex; float4 color : COLOR; };
        UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
        UNITY_INSTANCING_BUFFER_END(Props)
        void vert (inout appdata_full v)
        {
            float3 w = mul(unity_ObjectToWorld, float4(0,0,0,1)).xyz;
            float s = _Sway * v.vertex.y;
            v.vertex.x += sin(_Time.y * 1.5 + w.x * 1.3 + w.z + v.vertex.y * 2) * s;
            v.vertex.z += cos(_Time.y * 1.2 + w.z * 1.1 + v.vertex.x * 3) * s * 0.7;
        }
        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 t = tex2D(_MainTex, IN.uv_MainTex);
            o.Albedo = t.rgb * unity_ColorSpaceDouble.rgb * IN.color.rgb * UNITY_ACCESS_INSTANCED_PROP(Props, _Color).rgb;
            o.Alpha = t.a;
        }
        ENDCG
    }
    FallBack "Legacy Shaders/Transparent/Cutout/VertexLit"
}
