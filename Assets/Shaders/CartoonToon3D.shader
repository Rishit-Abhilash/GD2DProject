Shader "Custom/CartoonToon3D"
{
    Properties
    {
        _BaseMap ("Base Texture", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _ShadowTint ("Shadow Tint", Color) = (0.76,0.80,0.92,1)
        _SpecularColor ("Specular Color", Color) = (1,1,1,1)
        _SpecularStrength ("Specular Strength", Range(0, 1)) = 0.14
        _SpecularSmoothness ("Specular Size", Range(8, 128)) = 64
        _EmissionColor ("Emission Color", Color) = (0,0,0,1)
        _OutlineColor ("Outline Color", Color) = (0.12,0.13,0.18,1)
        _OutlineWidth ("Outline Pixels", Range(0, 6)) = 1.25
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _ShadowTint;
            half4 _SpecularColor;
            half  _SpecularStrength;
            half  _SpecularSmoothness;
            half4 _EmissionColor;
            half4 _OutlineColor;
            float _OutlineWidth;
        CBUFFER_END

        float3 _GlobalSunDir;
        half4  _GlobalSunColor;
        half4  _GlobalAmbientColor;
        half4  _GlobalShadowTint;

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS   : NORMAL;
            float2 uv         : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionHCS : SV_POSITION;
            float3 normalWS    : TEXCOORD0;
            float3 posWS       : TEXCOORD1;
            float2 uv          : TEXCOORD2;
        };

        Varyings ToonVert(Attributes IN)
        {
            Varyings OUT;
            VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
            OUT.positionHCS = posInputs.positionCS;
            OUT.posWS = posInputs.positionWS;
            OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
            OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
            return OUT;
        }

        half4 ToonFrag(Varyings IN) : SV_Target
        {
            half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
            half3 albedo = tex.rgb * _BaseColor.rgb;

            float3 sunDir = length(_GlobalSunDir) > 0.01 ? normalize(_GlobalSunDir) : normalize(float3(0.45, 0.78, -0.52));
            half3 sunCol = (_GlobalSunColor.a > 0.01) ? _GlobalSunColor.rgb : half3(1.0, 0.98, 0.94);
            half3 ambCol = (_GlobalAmbientColor.a > 0.01) ? _GlobalAmbientColor.rgb : half3(0.68, 0.74, 0.84);
            half3 globalShadow = (_GlobalShadowTint.a > 0.01) ? _GlobalShadowTint.rgb : _ShadowTint.rgb;

            float3 n = normalize(IN.normalWS);
            float3 viewDir = normalize(_WorldSpaceCameraPos - IN.posWS);

            // Clean, flat, bright pastel 3-step cel shading (matches hand-painted comic/cartoon look)
            float ndotl = dot(n, sunDir);
            float stepMid  = smoothstep(-0.04, 0.01, ndotl);
            float stepHigh = smoothstep(0.62, 0.67, ndotl);

            // Keep shadows airy & colored (never muddy black) and lit areas clean & vibrant
            half3 shadowBand = albedo * lerp(half3(0.66, 0.70, 0.82), globalShadow, 0.55) * lerp(half3(0.45, 0.48, 0.58), ambCol, 0.75) * 1.38;
            half3 midBand    = albedo * lerp(half3(0.85, 0.88, 0.94), sunCol, 0.72);
            half3 highBand   = albedo * sunCol * 1.07;

            half3 color = lerp(shadowBand, midBand, stepMid);
            color = lerp(color, highBand, stepHigh * 0.65);

            // Crisp hard-edged cartoon specular glint (subtle on matte, snappy on glass)
            if (_SpecularStrength > 0.005)
            {
                float3 halfVec = normalize(sunDir + viewDir);
                float ndoth = saturate(dot(n, halfVec));
                float spec = smoothstep(0.50, 0.53, pow(ndoth, _SpecularSmoothness)) * stepMid;
                color += _SpecularColor.rgb * sunCol * (spec * _SpecularStrength);
            }

            color += _EmissionColor.rgb;
            return half4(color, _BaseColor.a * tex.a);
        }

        Varyings OutlineVert(Attributes IN)
        {
            Varyings OUT;
            VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
            float4 clipPos = posInputs.positionCS;

            if (_OutlineWidth > 0.01)
            {
                // Screen-space constant pixel thickness — stays razor-thin and uniform regardless of object scale!
                float3 normalWS = normalize(TransformObjectToWorldNormal(IN.normalOS));
                float2 dir2D = mul((float3x3)UNITY_MATRIX_VP, normalWS).xy;
                float len2D = length(dir2D);
                if (len2D > 0.0001)
                {
                    dir2D /= len2D;
                    // Convert pixel width to clip-space NDC offset (2 / screenDim * w)
                    float2 pixelOffset = dir2D * (_OutlineWidth * 2.0 / _ScreenParams.xy) * clipPos.w;
                    clipPos.xy += pixelOffset;
                }
            }

            OUT.positionHCS = clipPos;
            OUT.posWS = posInputs.positionWS;
            OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
            OUT.uv = IN.uv;
            return OUT;
        }

        half4 OutlineFrag(Varyings IN) : SV_Target
        {
            if (_OutlineWidth <= 0.01) discard;
            return half4(_OutlineColor.rgb, 1.0);
        }
        ENDHLSL

        // Main Cel-Shaded Pass for URP 2D Renderer
        Pass
        {
            Name "Toon2D"
            Tags { "LightMode" = "Universal2D" }
            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex ToonVert
            #pragma fragment ToonFrag
            ENDHLSL
        }

        // Main Cel-Shaded Pass for URP 3D Forward Renderer
        Pass
        {
            Name "ToonForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex ToonVert
            #pragma fragment ToonFrag
            ENDHLSL
        }

        // Screen-space Thin Cartoon Ink Outline Pass
        Pass
        {
            Name "CartoonOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            ENDHLSL
        }
    }
}
