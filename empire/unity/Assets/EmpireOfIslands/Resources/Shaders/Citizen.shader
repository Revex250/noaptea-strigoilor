// Animates arms and legs on the GPU. UV2.x = limb (1-4), UV2.y = pivot height, vertex alpha = 0 where the cloth colour applies.
Shader "EmpireOfIslands/Citizen"
{
    Properties { _Color ("Cloth", Color) = (1,1,1,1) _Phase ("Phase", Float) = 0 _Horse ("Horse", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert addshadow vertex:vert
        #pragma target 3.0
        float _Horse;
        struct Input { float4 color : COLOR; };
        UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
            UNITY_DEFINE_INSTANCED_PROP(float, _Phase)
        UNITY_INSTANCING_BUFFER_END(Props)
        void vert (inout appdata_full v)
        {
            float limb = v.texcoord1.x, pivot = v.texcoord1.y, phase = UNITY_ACCESS_INSTANCED_PROP(Props, _Phase);
            if (limb > 0.5)
            {
                float side = (limb < 1.5 || limb > 3.5) ? 1 : -1;
                float a = sin(phase) * side * 0.6, c = cos(a), s = sin(a);
                float z0 = _Horse > 0.5 ? (v.vertex.z > 0.36 ? 0.50 : 0.22) : 0;
                float y = v.vertex.y - pivot, z = v.vertex.z - z0;
                v.vertex.y = pivot + y * c - z * s;
                v.vertex.z = z0 + y * s + z * c;
            }
            v.vertex.y += abs(cos(phase)) * 0.012;
        }
        void surf (Input IN, inout SurfaceOutput o)
        {
            o.Albedo = IN.color.rgb * lerp(UNITY_ACCESS_INSTANCED_PROP(Props, _Color).rgb, fixed3(1,1,1), IN.color.a);
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
