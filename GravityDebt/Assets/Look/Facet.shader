// Low-poly surfaces with hand-made looking detail, worked out from world position, so no mesh needs UVs for it.
Shader "Gravity Debt/Facet"
{
    Properties
    {
        [MainColor] _BaseColor ("Colour", Color) = (1,1,1,1)
        [MainTexture] _BaseMap ("Facet tints", 2D) = "white" {}
        [HDR] _EmissionColor ("Glow", Color) = (0,0,0,0)
        // 0 plain, 1 stone blocks, 2 planks, 3 cobbles, 4 grass, 5 grain (sand, snow, earth), 6 shingles
        _Pattern ("Pattern", Float) = 0
        _Scale ("Pattern size, metres", Float) = 1
        _Strength ("Pattern strength", Range(0,1)) = 1
        _Smoothness ("Smoothness", Range(0,1)) = 0.05
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _BaseMap_ST, _EmissionColor;
            float _Pattern, _Scale, _Strength, _Smoothness;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float fog : TEXCOORD3; };

            V Vert(A i)
            {
                V o;
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }

            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float2 Hash2(float2 p) { return float2(Hash(p), Hash(p + 17.7)); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x), lerp(Hash(i + float2(0,1)), Hash(i + 1), f.x), f.y);
            }

            // A brick-like cell: x = shade, y = joint darkness, zw = which way the bevel leans.
            float4 Cell(float2 uv, float joint)
            {
                float row = floor(uv.y);
                uv.x += frac(row * 0.5) + (Hash(float2(row, 3)) - 0.5) * 0.3;
                float2 id = float2(floor(uv.x), row), f = frac(uv);
                float2 far = 0.5 - abs(f - 0.5);
                float2 lean = sign(f - 0.5) * (1 - smoothstep(joint, joint * 3, far));
                float gap = 1 - smoothstep(joint * 0.5, joint, min(far.x, far.y));
                return float4(Hash(id), gap, lean);
            }

            float4 Cobble(float2 uv)
            {
                float2 i = floor(uv), f = frac(uv), at = 0, id = 0; float d1 = 8, d2 = 8;
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
                {
                    float2 c = float2(x, y), r = c + 0.15 + 0.7 * Hash2(i + c) - f; float d = dot(r, r);
                    if (d < d1) { d2 = d1; d1 = d; at = r; id = i + c; } else d2 = min(d2, d);
                }
                float edge = sqrt(d2) - sqrt(d1);
                return float4(Hash(id), 1 - smoothstep(0.03, 0.12, edge), -at * smoothstep(0.35, 0.05, edge) * 1.6);
            }

            half4 Frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 side = abs(n.y) > 0.75 ? float3(1,0,0) : normalize(cross(float3(0,1,0), n));
                float3 rise = normalize(cross(n, side));
                float2 uv = float2(dot(i.ws, side), dot(i.ws, rise)) / max(_Scale, 0.01);

                float shade = 1, joint = 0; float2 lean = 0;
                float away = saturate(1 - distance(i.ws, _WorldSpaceCameraPos) / 70);   // no shimmer in the distance
                int kind = (int)round(_Pattern);
                if (kind == 1)
                {
                    float4 c = Cell(uv * float2(0.6, 1), 0.05);
                    shade = lerp(0.78, 1.14, c.x) * lerp(0.93, 1.05, Noise(uv * 7)); joint = c.y * 0.55; lean = c.zw * 0.45;
                }
                else if (kind == 2)
                {
                    float4 c = Cell(float2(uv.x * 0.22, uv.y), 0.035);
                    float grain = Noise(float2(uv.x * 2.2, uv.y * 16) + c.x * 40);
                    shade = lerp(0.76, 1.12, c.x) * lerp(0.84, 1.07, grain); joint = c.y * 0.65; lean = float2(0, c.w) * 0.35;
                }
                else if (kind == 3)
                {
                    float4 c = Cobble(uv);
                    shade = lerp(0.74, 1.16, c.x); joint = c.y * 0.5; lean = c.zw * 0.6;
                }
                else if (kind == 4)
                {
                    float patchy = Noise(uv * 0.35) * 0.6 + Noise(uv * 1.3) * 0.4;
                    float blade = Noise(float2(uv.x * 9, uv.y * 3)) * 0.5 + Noise(float2(uv.x * 4, uv.y * 12)) * 0.5;
                    shade = lerp(0.72, 1.18, floor(patchy * 6) / 5) * lerp(0.82, 1.12, blade);
                }
                else if (kind == 5)
                {
                    float drift = Noise(uv * 0.3) * 0.55 + Noise(uv * 1.1) * 0.3 + Noise(uv * 4) * 0.15;
                    float pebble = step(0.93, Hash(floor(uv * 5)));
                    shade = lerp(0.84, 1.12, drift) * lerp(1, 0.84, pebble * step(length(frac(uv * 5) - 0.5), 0.3));
                }
                else if (kind == 6)
                {
                    float4 c = Cell(uv * float2(1.5, 2.2), 0.05); float f = frac(uv.y * 2.2);
                    shade = lerp(0.76, 1.12, c.x) * lerp(1.08, 0.7, smoothstep(0.55, 1, 1 - f)); joint = c.y * 0.4;
                }
                float amount = _Strength * smoothstep(0, 0.35, away);
                shade = lerp(1, shade * (1 - joint), amount);
                n = normalize(n + (side * lean.x + rise * lean.y) * amount);

                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb * shade;

                InputData d = (InputData)0;
                d.positionWS = i.ws; d.positionCS = i.cs; d.normalWS = n;
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws);
                d.shadowCoord = TransformWorldToShadowCoord(i.ws);
                d.fogCoord = i.fog;
                d.bakedGI = SampleSH(n);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                d.shadowMask = half4(1,1,1,1);
                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo; s.smoothness = _Smoothness; s.occlusion = 1; s.alpha = 1; s.emission = _EmissionColor.rgb;
                half4 c4 = UniversalFragmentPBR(d, s);
                c4.rgb = MixFog(c4.rgb, i.fog);
                return half4(c4.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 Vert(float4 p : POSITION, float3 n : NORMAL) : SV_POSITION
            {
                float4 cs = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(p.xyz), TransformObjectToWorldNormal(n), _LightDirection));
                return ApplyShadowClamping(cs);
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; };
            V Vert(float4 p : POSITION, float3 n : NORMAL) { V o; o.cs = TransformObjectToHClip(p.xyz); o.n = TransformObjectToWorldNormal(n); return o; }
            half4 Frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
