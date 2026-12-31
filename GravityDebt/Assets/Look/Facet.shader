// Low-poly surfaces with hand-made looking detail, worked out from world position, so no mesh needs UVs for it.
Shader "Gravity Debt/Facet"
{
    Properties
    {
        [MainColor] _BaseColor ("Colour", Color) = (1,1,1,1)
        [MainTexture] _BaseMap ("Facet tints", 2D) = "white" {}
        [NoScaleOffset] _EmissionMap ("Glow map", 2D) = "white" {}
        [HDR] _EmissionColor ("Glow", Color) = (0,0,0,0)
        // 0 plain, 1 stone blocks, 2 planks, 3 cobbles, 4 grass, 5 grain (sand, earth), 6 shingles, 7 water, 8 leaves, 9 thatch,
        // 10 plaster, 11 trodden earth, 12 snow, 13 rock layers, 14 metal plates, 15 wood grain, 16 bark, 17 needles, 18 hedge
        _Pattern ("Pattern", Float) = 0
        _Scale ("Pattern size, metres", Float) = 1
        _Strength ("Pattern strength", Range(0,1)) = 1
        // Where a mesh has vertex alpha below 1, this second ground shows through with a ragged edge.
        _Second ("Second ground", Color) = (0.5,0.4,0.3,1)
        _SecondPattern ("Second pattern", Float) = 11
        _Smoothness ("Smoothness", Range(0,1)) = 0.05
        // Thin things such as rails dissolve this close to the lens, so they never hide the rider. 0 = never.
        _NearFade ("Dissolve within, metres", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _BaseMap_ST, _EmissionColor, _Second;
            float _Pattern, _Scale, _Strength, _Smoothness, _SecondPattern, _NearFade;
        CBUFFER_END
        // w is the depth in metres. Every pass seen by the camera must drop the same pixels.
        void Dissolve(float4 cs)
        {
            if (_NearFade <= 0) return;
            float dither = frac(52.9829189 * frac(dot(floor(cs.xy), float2(0.06711056, 0.00583715))));
            clip(saturate((cs.w - _NearFade * 0.6) / (_NearFade * 0.4)) - dither * 0.99 - 0.005);
        }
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
            TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);

            // Colour multiplies, its alpha is how much of the first ground is left. uv1 = (pattern, size) overrides the material's.
            // Patterns there count from 100, since a mesh without uv1 reads some small number, not zero. A missing colour reads white.
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float2 kind : TEXCOORD1; float4 tint : COLOR; };
            struct V
            {
                float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float fog : TEXCOORD3;
                nointerpolation float2 kind : TEXCOORD4; float4 tint : TEXCOORD5;
            };

            V Vert(A i)
            {
                V o;
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.cs.z);
                o.kind = i.kind;
                o.tint = i.tint;
                return o;
            }

            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float2 Hash2(float2 p) { return float2(Hash(p), Hash(p + 17.7)); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x), lerp(Hash(i + float2(0,1)), Hash(i + 1), f.x), f.y);
            }

            /// One number per small crooked triangle, so big flat ground still reads as facets.
            float Shard(float2 p)
            {
                p += (float2(Noise(p * 0.7), Noise(p * 0.7 + 31.3)) - 0.5) * 0.9;
                float2 s = float2(p.x + p.y * 0.57735, p.y * 1.1547), i = floor(s), f = s - i;
                return Hash(i * 2.13 + step(1, f.x + f.y) * 7.7);
            }

            // A brick-like cell: x = shade, y = joint darkness, zw = which way the bevel leans.
            float4 Cell(float2 uv, float2 joint)
            {
                float row = floor(uv.y);
                uv.x += frac(row * 0.5) + (Hash(float2(row, 3)) - 0.5) * 0.3;
                float2 id = float2(floor(uv.x), row), f = frac(uv);
                float2 far = 0.5 - abs(f - 0.5);
                float2 lean = sign(f - 0.5) * (1 - smoothstep(joint, joint * 3, far));
                float2 seam = smoothstep(joint * 0.5, joint, far); float gap = 1 - min(seam.x, seam.y);
                return float4(Hash(id), gap, lean);
            }

            float4 Cobble(float2 uv, float loose)
            {
                float2 i = floor(uv), f = frac(uv), at = 0, id = 0; float d1 = 8, d2 = 8;
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
                {
                    float2 c = float2(x, y), r = c + 0.5 + loose * (Hash2(i + c) - 0.5) - f; float d = dot(r, r);
                    if (d < d1) { d2 = d1; d1 = d; at = r; id = i + c; } else d2 = min(d2, d);
                }
                float edge = sqrt(d2) - sqrt(d1);
                return float4(Hash(id), 1 - smoothstep(0.03, 0.13, edge), -at * smoothstep(0.35, 0.05, edge) * 1.6);
            }

            struct Look { float3 tint; float joint; float2 lean; };

            // uv is in metres along and up the surface, size the pattern's own size.
            Look Draw(int kind, float2 m, float size, float3 ws)
            {
                Look o; o.tint = 1; o.joint = 0; o.lean = 0;
                float2 uv = m / max(size, 0.01);
                [branch] switch (kind)
                {
                    case 1:
                    {
                        float4 c = Cell(uv * float2(0.6, 1), float2(0.03, 0.05));
                        float mottled = Noise(uv * 7) * 0.6 + Noise(uv * 2.3) * 0.4;
                        o.tint = lerp(0.72, 1.16, c.x) * lerp(0.86, 1.1, mottled) * lerp(1, float3(1.05, 0.99, 0.9), frac(c.x * 7.3));
                        o.joint = c.y * 0.6; o.lean = c.zw * 0.5; break;
                    }
                    case 2:
                    {
                        float4 c = Cell(float2(uv.x * 0.16, uv.y), float2(0.006, 0.035));
                        float grain = Noise(float2(uv.x * 2.2, uv.y * 16) + c.x * 40), knot = smoothstep(0.86, 0.95, Noise(uv * float2(0.9, 2.6) + c.x * 9));
                        o.tint = lerp(0.74, 1.14, c.x) * lerp(0.82, 1.08, grain) * lerp(1, 0.72, knot) * lerp(1, float3(1.06, 0.98, 0.88), frac(c.x * 5.1));
                        o.joint = c.y * 0.7; o.lean = float2(0, c.w) * 0.35; break;
                    }
                    case 3:
                    {
                        float4 c = Cobble(uv, 0.62);
                        o.tint = lerp(0.72, 1.16, c.x) * lerp(0.9, 1.06, Noise(uv * 5)) * lerp(float3(0.97, 0.99, 1.04), float3(1.05, 1, 0.92), frac(c.x * 9.7));
                        o.tint *= lerp(0.88, 1.06, Noise(uv * 0.16)); o.joint = c.y * 0.55; o.lean = c.zw * 0.55; break;
                    }
                    case 4:
                    {
                        float shard = Shard(uv * 1.1), broad = Noise(uv * 0.21) * 0.6 + Noise(uv * 0.6 + 9) * 0.4;
                        float blade = Noise(float2(uv.x * 14, uv.y * 5)) * 0.5 + Noise(float2(uv.x * 6, uv.y * 17)) * 0.5;
                        float tuft = smoothstep(0.62, 0.8, Noise(uv * 3.1)) * smoothstep(0.3, 0.7, blade);
                        o.tint = lerp(0.86, 1.1, shard) * lerp(0.84, 1.12, blade) * lerp(1, 0.8, tuft);
                        o.tint *= lerp(float3(0.84, 0.95, 0.86), float3(1.14, 1.05, 0.88), broad); break;
                    }
                    case 5:
                    {
                        float shard = Shard(uv * 0.9), broad = Noise(uv * 0.18) * 0.65 + Noise(uv * 0.7) * 0.35;
                        float ripple = sin((uv.y * 5.2 + uv.x * 1.3 + Noise(uv * 0.8) * 5));
                        float2 cell = floor(uv * 4); float pebble = step(0.965, Hash(cell)) * step(length(frac(uv * 4) - 0.5), 0.26);
                        o.tint = lerp(0.93, 1.06, shard) * lerp(float3(0.93, 0.9, 0.87), float3(1.07, 1.05, 1.0), broad) * (1 + ripple * 0.035) * lerp(1, 0.78, pebble);
                        o.lean = float2(0.1, 0.4) * ripple * 0.16; break;
                    }
                    case 6:
                    {
                        float4 c = Cell(uv * float2(1.5, 2.2), 0.05); float f = frac(uv.y * 2.2);
                        o.tint = lerp(0.72, 1.16, c.x) * lerp(1.1, 0.66, smoothstep(0.5, 1, 1 - f)) * lerp(1, float3(1.08, 0.96, 0.86), frac(c.x * 6.1)); o.joint = c.y * 0.45; break;
                    }
                    case 7:
                    {
                        float t = _Time.y; float2 drift = uv + float2(t * 0.05, t * 0.08);
                        float shard = Shard(drift * 0.55), wave = Noise(drift * 0.9) + Noise(drift * 2.1 - t * 0.12) * 0.5;
                        float crest = smoothstep(1.08, 1.2, wave) * 0.55;
                        o.tint = lerp(0.82, 1.16, shard) * lerp(0.88, 1.08, Noise(uv * 0.2)) + crest;
                        o.lean = (float2(shard, frac(shard * 7.1)) - 0.5) * 0.35; break;
                    }
                    case 8:
                    {
                        float4 c = Cobble(uv * 1.7, 0.95); float broad = Noise(uv * 0.5);
                        o.tint = lerp(0.72, 1.2, c.x) * lerp(0.86, 1.1, broad) * lerp(float3(0.92, 1.0, 0.9), float3(1.12, 1.03, 0.82), frac(c.x * 5.3));
                        o.joint = c.y * 0.3; o.lean = c.zw * 0.9; break;
                    }
                    case 9:
                    {
                        float straw = Noise(float2(uv.x * 22, uv.y * 1.6)) * 0.6 + Noise(float2(uv.x * 9, uv.y * 0.8 + 5)) * 0.4, f = frac(uv.y * 0.9 + Noise(float2(uv.x * 2.4, 2)) * 0.22);
                        o.tint = lerp(0.68, 1.18, straw) * lerp(1.06, 0.72, smoothstep(0.72, 1, 1 - f)); o.lean = float2(straw - 0.5, 0) * 0.5; break;
                    }
                    case 10:
                    {
                        float blot = Noise(uv * 0.9) * 0.5 + Noise(uv * 2.7) * 0.3 + Noise(uv * 9) * 0.2;
                        float bare = smoothstep(0.7, 0.76, Noise(uv * 0.75 + 40)); float4 brick = Cell(uv * float2(1.9, 3.6), 0.07);
                        o.tint = lerp(0.86, 1.07, blot) * lerp(1, lerp(0.62, 0.86, brick.x) * float3(1.05, 0.86, 0.74) * (1 - brick.y * 0.3), bare); break;
                    }
                    case 11:
                    {
                        float shard = Shard(uv * 1.2), broad = Noise(uv * 0.45) * 0.6 + Noise(uv * 1.6) * 0.4;
                        float4 stone = Cobble(uv * 5.2, 1); float up = step(0.84, stone.x) * (1 - stone.y);
                        o.tint = lerp(0.88, 1.08, shard) * lerp(0.84, 1.1, broad) * lerp(1, 1.24, up); o.lean = stone.zw * up * 0.7; break;
                    }
                    case 12:
                    {
                        float shard = Shard(uv * 0.65), broad = Noise(uv * 0.16) * 0.6 + Noise(uv * 0.5) * 0.4;
                        float spark = step(0.988, Hash(floor(uv * 26))) * 0.35;
                        o.tint = lerp(0.965, 1.02, shard) * lerp(float3(0.88, 0.93, 1.02), float3(1.03, 1.02, 1.0), smoothstep(0.25, 0.7, broad)) + spark;
                        o.lean = (float2(Noise(uv * 0.9), Noise(uv * 0.9 + 7)) - 0.5) * 0.35; break;
                    }
                    case 13:
                    {
                        float wobble = Noise(ws.xz * 0.12) * 2.4 + Noise(m * 0.55) * 0.5, band = (ws.y + wobble) / max(size, 0.01), id = floor(band), f = frac(band);
                        float4 c = Cobble(float2(m.x * 0.4 + id * 3.7, band * 0.8), 0.9);
                        o.tint = lerp(0.76, 1.14, Hash(float2(id, 5))) * lerp(0.86, 1.1, c.x) * lerp(0.86, 1.05, smoothstep(0, 0.25, f));
                        o.tint *= lerp(1, float3(1.07, 0.98, 0.9), Hash(float2(id, 9))); o.joint = c.y * 0.32; o.lean = c.zw * 0.6 + float2(0, (1 - smoothstep(0, 0.2, f)) * -0.5); break;
                    }
                    case 14:
                    {
                        float4 c = Cell(uv * float2(0.5, 1), float2(0.01, 0.02)); float2 f = frac(uv * float2(0.5, 1));
                        float scuff = Noise(uv * float2(1.2, 9)) * 0.5 + Noise(uv * 0.5) * 0.5;
                        o.tint = lerp(0.84, 1.08, c.x) * lerp(0.9, 1.05, scuff); o.joint = c.y * 0.6; o.lean = c.zw * 0.25; break;
                    }
                    case 15:
                        o.tint = lerp(0.78, 1.12, Noise(float2(uv.x * 15, uv.y * 1.6)) * 0.6 + Noise(uv * 1.3) * 0.4); break;
                    case 16:
                    {
                        float ridge = Noise(float2(uv.x * 7 + Noise(uv * 1.5) * 1.6, uv.y * 1.3));
                        o.tint = lerp(0.66, 1.18, ridge) * lerp(0.9, 1.06, Noise(uv * 0.8)); o.lean = float2(ridge - 0.5, 0) * 0.8; break;
                    }
                    case 17:
                    {
                        float comb = Noise(float2(uv.x * 11, uv.y * 2.2)), f = frac(uv.y * 1.5 + Noise(float2(uv.x * 2.2, 1)) * 0.5);
                        o.tint = lerp(0.72, 1.16, comb) * lerp(0.74, 1.12, f); break;
                    }
                    case 18:
                    {
                        float4 c = Cobble(uv * 4.2, 1);
                        o.tint = lerp(0.68, 1.2, c.x) * lerp(0.9, 1.08, Noise(uv)); o.joint = c.y * 0.35; o.lean = c.zw; break;
                    }
                }
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                Dissolve(i.cs);
                float3 n = normalize(i.n);
                float3 side = abs(n.y) > 0.75 ? float3(1,0,0) : normalize(cross(float3(0,1,0), n));
                float3 rise = normalize(cross(n, side));
                float2 m = float2(dot(i.ws, side), dot(i.ws, rise));
                float away = saturate(1 - distance(i.ws, _WorldSpaceCameraPos) / 85);   // no shimmer in the distance
                float amount = _Strength * smoothstep(0, 0.4, away);

                bool own = i.kind.x > 99;
                int kind = (int)round(own ? i.kind.x - 100 : _Pattern);
                // Horizontal bands need the upright wall's own height, which rise gives; flat ground uses both level axes.
                Look a = Draw(kind, m, own ? i.kind.y : _Scale, i.ws);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb * i.tint.rgb;
                float3 tint = lerp(1, a.tint * (1 - a.joint), amount);
                float2 lean = a.lean * amount;

                [branch] if (i.tint.a < 0.995)
                {
                    float ragged = Noise(i.ws.xz * 1.1) * 0.5 + Noise(i.ws.xz * 4.3) * 0.35 + Noise(i.ws.xz * 11) * 0.15;
                    float b = smoothstep(0.44, 0.56, (1 - i.tint.a) + (ragged - 0.5) * 0.85 - (kind == 3 ? (1 - a.joint) * 0.22 - 0.08 : 0));
                    Look c = Draw((int)round(_SecondPattern), m, 1, i.ws);
                    albedo = lerp(albedo, _Second.rgb, b);
                    tint = lerp(tint, lerp(1, c.tint * (1 - c.joint), amount), b);
                    lean = lerp(lean, c.lean * amount, b);
                }
                albedo *= tint;
                n = normalize(n + side * lean.x + rise * lean.y);

                InputData d = (InputData)0;
                d.positionWS = i.ws; d.positionCS = i.cs; d.normalWS = n;
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws);
                d.shadowCoord = TransformWorldToShadowCoord(i.ws);
                d.fogCoord = i.fog;
                d.bakedGI = SampleSH(n);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                d.shadowMask = half4(1,1,1,1);
                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo; s.smoothness = _Smoothness; s.occlusion = 1; s.alpha = 1;
                s.emission = _EmissionColor.rgb * SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv).rgb;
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
            half Frag(float4 p : SV_POSITION) : SV_Target { Dissolve(p); return p.z; }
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
            half4 Frag(V i) : SV_Target { Dissolve(i.cs); return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
