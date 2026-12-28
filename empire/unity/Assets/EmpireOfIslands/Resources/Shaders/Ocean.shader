Shader "EmpireOfIslands/Ocean"
{
    Properties { _DepthTex ("Sea floor", 2D) = "black" {} _MapSize ("Map size", Float) = 256 _Rough ("Waves", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            sampler2D _DepthTex; float _MapSize, _Rough, _NightAmount; float4 _SkyTint;
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; UNITY_FOG_COORDS(1) };

            float hash (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise (float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x), lerp(hash(i + float2(0,1)), hash(i + float2(1,1)), f.x), f.y); }
            float waves (float2 p)
            {
                float t = _Time.y;
                return (sin(dot(p, float2(0.71, 0.32)) + t * 1.1) * 0.35 + sin(dot(p, float2(-0.42, 1.07)) + t * 1.5) * 0.25
                     + noise(p * 0.9 + float2(t * 0.35, t * 0.2)) * 0.6 + noise(p * 2.1 - float2(t * 0.3, -t * 0.45)) * 0.3) * _Rough;
            }
            v2f vert (appdata_base v)
            {
                v2f o; float3 w = mul(unity_ObjectToWorld, v.vertex).xyz; w.y += sin(w.x * 0.35 + _Time.y) * 0.03 * _Rough;
                o.world = w; o.pos = mul(UNITY_MATRIX_VP, float4(w, 1)); UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = i.world.xz, uv = p / _MapSize;
                float inside = step(0, uv.x) * step(uv.x, 1) * step(0, uv.y) * step(uv.y, 1);
                float floorY = lerp(-3, tex2D(_DepthTex, uv).r * 4 - 3, inside), depth = saturate(-floorY / 2.6);
                float e = 0.15, h = waves(p);
                float3 n = normalize(float3((h - waves(p + float2(e, 0))) * 0.9, 1, (h - waves(p + float2(0, e))) * 0.9));
                float3 view = normalize(_WorldSpaceCameraPos - i.world), sun = normalize(_WorldSpaceLightPos0.xyz);
                float3 body = lerp(float3(0.10, 0.36, 0.34), float3(0.012, 0.09, 0.14), smoothstep(0, 0.85, depth)) * (0.25 + _LightColor0.rgb * saturate(sun.y + 0.15));
                float fresnel = 0.03 + 0.97 * pow(1 - saturate(dot(n, view)), 5);
                float3 col = lerp(body, _SkyTint.rgb, fresnel);
                col += _LightColor0.rgb * pow(saturate(dot(n, normalize(view + sun))), 240) * 1.6;
                float f = noise(p * 2.4 + _Time.y * 0.25), band = sin(depth * 38 - _Time.y * 1.4 + f * 5);
                float foam = smoothstep(0.32, 0.02, depth) * smoothstep(0.5, 0.95, band * 0.5 + f * 0.95) + smoothstep(0.07, 0, depth) * f;
                foam = saturate(foam) * lerp(1, 0.35, _NightAmount);
                col = lerp(col, float3(0.88, 0.92, 0.9) * (0.35 + _LightColor0.rgb * 0.65), foam * 0.8);
                fixed4 c = fixed4(col, max(lerp(0.45, 0.98, smoothstep(0, 0.45, depth)), foam));
                UNITY_APPLY_FOG(i.fogCoord, c); return c;
            }
            ENDCG
        }
    }
}
