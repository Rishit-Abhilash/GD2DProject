Shader "Custom/CartoonToon3D"
{
    Properties
    {
        _BaseMap ("Base Texture", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _ShadowTint ("Shadow Tint", Color) = (0.58,0.64,0.82,1)
        _SpecularColor ("Specular Color", Color) = (1,1,1,1)
        _SpecularStrength ("Specular Strength", Range(0, 1)) = 0.18
        _SpecularSmoothness ("Specular Size", Range(8, 128)) = 48
        _EmissionColor ("Emission Color", Color) = (0,0,0,1)
        _OutlineColor ("Outline Color", Color) = (0.09,0.10,0.14,1)
        _OutlineWidth ("Outline Pixels", Range(0, 8)) = 1.9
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

        // Driven live by ToonLightingController & DayNightCycle
        float3 _GlobalSunDir;
        half4  _GlobalSunColor;
        half4  _GlobalAmbientColor;
        half4  _GlobalShadowTint;
        float  _GlobalShadowStrength;
        float  _GlobalHighlightBoost;
        float  _GlobalOutlineScale;
        half4  _GlobalOutlineColor;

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
            float4 screenPos   : TEXCOORD3;
        };

        Varyings ToonVert(Attributes IN)
        {
            Varyings OUT;
            VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
            OUT.positionHCS = posInputs.positionCS;
            OUT.posWS = posInputs.positionWS;
            OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
            OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
            OUT.screenPos = ComputeScreenPos(posInputs.positionCS);
            return OUT;
        }

        half3 ComputeCelSurface(Varyings IN, out half outAlpha)
        {
            half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
            half3 albedo = tex.rgb * _BaseColor.rgb;
            outAlpha = _BaseColor.a * tex.a;

            float3 sunDir = length(_GlobalSunDir) > 0.01 ? normalize(_GlobalSunDir) : normalize(float3(0.55, 0.72, -0.42));
            half3 sunCol = (_GlobalSunColor.a > 0.01) ? _GlobalSunColor.rgb : half3(1.0, 0.96, 0.88);
            half3 ambCol = (_GlobalAmbientColor.a > 0.01) ? _GlobalAmbientColor.rgb : half3(0.62, 0.68, 0.80);
            half3 shadowCol = (_GlobalShadowTint.a > 0.01) ? _GlobalShadowTint.rgb : _ShadowTint.rgb;
            float shadowStr = (_GlobalShadowStrength > 0.001) ? _GlobalShadowStrength : 0.48;
            float highBoost = (_GlobalHighlightBoost > 0.001) ? _GlobalHighlightBoost : 0.14;

            float3 n = normalize(IN.normalWS);
            float3 viewDir = normalize(_WorldSpaceCameraPos - IN.posWS);

            // Distinct 3-band cartoon cel shading (Shadow / Mid / Sunlit Top)
            float ndotl = dot(n, sunDir);
            float stepMid  = smoothstep(-0.02, 0.03, ndotl);
            float stepHigh = smoothstep(0.58, 0.64, ndotl);

            half3 darkMul = lerp(half3(1.0, 1.0, 1.0), shadowCol * ambCol * 1.18, shadowStr);
            half3 shadowBand = albedo * darkMul;
            half3 midBand    = albedo * lerp(half3(0.90, 0.92, 0.96), sunCol, 0.72);
            half3 highBand   = albedo * sunCol * (1.0 + highBoost);

            half3 color = lerp(shadowBand, midBand, stepMid);
            color = lerp(color, highBand, stepHigh);

            if (_SpecularStrength > 0.005)
            {
                float3 halfVec = normalize(sunDir + viewDir);
                float ndoth = saturate(dot(n, halfVec));
                float spec = smoothstep(0.48, 0.52, pow(ndoth, _SpecularSmoothness)) * stepMid;
                color += _SpecularColor.rgb * sunCol * (spec * _SpecularStrength);
            }

            return color;
        }

        Varyings OutlineVert(Attributes IN)
        {
            Varyings OUT;
            VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
            float4 clipPos = posInputs.positionCS;

            float scaleMul = (_GlobalOutlineScale > 0.001) ? _GlobalOutlineScale : 1.0;
            float pxWidth = _OutlineWidth * scaleMul;

            if (pxWidth > 0.01)
            {
                float3 objDir = length(IN.positionOS.xyz) > 0.001 ? normalize(IN.positionOS.xyz) : normalize(IN.normalOS);
                float3 blendedN = normalize(lerp(normalize(IN.normalOS), objDir, 0.25));
                float3 normalWS = normalize(TransformObjectToWorldNormal(blendedN));
                float2 dir2D = mul((float3x3)UNITY_MATRIX_VP, normalWS).xy;
                float len2D = length(dir2D);
                if (len2D > 0.0001)
                {
                    dir2D /= len2D;
                    float2 pixelOffset = dir2D * (pxWidth * 2.0 / _ScreenParams.xy) * clipPos.w;
                    clipPos.xy += pixelOffset;
                }
            }

            OUT.positionHCS = clipPos;
            OUT.posWS = posInputs.positionWS;
            OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
            OUT.uv = IN.uv;
            OUT.screenPos = ComputeScreenPos(clipPos);
            return OUT;
        }

        half4 OutlineFrag(Varyings IN) : SV_Target
        {
            float scaleMul = (_GlobalOutlineScale > 0.001) ? _GlobalOutlineScale : 1.0;
            if (_OutlineWidth * scaleMul <= 0.01) discard;
            half3 ink = (_GlobalOutlineColor.a > 0.01) ? lerp(_OutlineColor.rgb, _GlobalOutlineColor.rgb, _GlobalOutlineColor.a) : _OutlineColor.rgb;
            return half4(ink, 1.0);
        }
        ENDHLSL

        // Main Cel-Shaded Pass for URP 2D Renderer — natively receives Global Light 2D & Point/Spot Light 2D!
        Pass
        {
            Name "Toon2D"
            Tags { "LightMode" = "Universal2D" }
            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex ToonVert
            #pragma fragment ToonFrag2D
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/SurfaceData2D.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/InputData2D.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

            half4 ToonFrag2D(Varyings IN) : SV_Target
            {
                half alpha;
                half3 celColor = ComputeCelSurface(IN, alpha);

                // Sample URP 2D Lighting (Global Light 2D + any Spot/Point/Freeform 2D Lights)
                half2 lightingUV = half2(IN.screenPos.xy / max(IN.screenPos.w, 0.0001));
                SurfaceData2D surfaceData;
                InputData2D inputData;
                InitializeSurfaceData(celColor, alpha, half4(1, 1, 1, 1), half3(0, 0, 1), surfaceData);
                InitializeInputData(IN.uv, lightingUV, inputData);

                half4 lit = CombinedShapeLightShared(surfaceData, inputData);
                // Keep emissive accents (lit skyscraper windows, magnet core, warning beacons) glowing!
                lit.rgb += _EmissionColor.rgb;
                return lit;
            }
            ENDHLSL
        }

        // Fallback Cel-Shaded Pass for URP 3D Forward Renderer
        Pass
        {
            Name "ToonForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex ToonVert
            #pragma fragment ToonFragForward

            half4 ToonFragForward(Varyings IN) : SV_Target
            {
                half alpha;
                half3 celColor = ComputeCelSurface(IN, alpha);
                return half4(celColor + _EmissionColor.rgb, alpha);
            }
            ENDHLSL
        }

        // Screen-space Crisp Cartoon Ink Outline Pass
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
