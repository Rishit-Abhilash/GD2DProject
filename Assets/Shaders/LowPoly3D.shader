Shader "Custom/LowPoly3D"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _EmissionColor ("Emission Color", Color) = (0,0,0,1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        // Works in both URP 2D Renderer (Universal2D) and 3D Forward Renderer (UniversalForward)
        Pass
        {
            Name "Universal2D"
            Tags { "LightMode" = "Universal2D" }
            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS    : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _EmissionColor;
            CBUFFER_END

            float3 _GlobalSunDir;
            half4  _GlobalSunColor;
            half4  _GlobalAmbientColor;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 sunDir = length(_GlobalSunDir) > 0.01 ? normalize(_GlobalSunDir) : normalize(float3(0.45, 0.75, -0.5));
                half3 sunCol = (_GlobalSunColor.a > 0.01) ? _GlobalSunColor.rgb : half3(1.0, 0.96, 0.90);
                half3 ambCol = (_GlobalAmbientColor.a > 0.01) ? _GlobalAmbientColor.rgb : half3(0.38, 0.44, 0.54);

                float3 n = normalize(IN.normalWS);
                float ndotl = saturate(dot(n, sunDir));
                // Subtle wrap lighting for crisp low-poly readability
                float diffuse = ndotl * 0.85 + 0.15;

                half3 lit = _BaseColor.rgb * (ambCol + sunCol * diffuse) + _EmissionColor.rgb;
                return half4(lit, _BaseColor.a);
            }
            ENDHLSL
        }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS    : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _EmissionColor;
            CBUFFER_END

            float3 _GlobalSunDir;
            half4  _GlobalSunColor;
            half4  _GlobalAmbientColor;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 sunDir = length(_GlobalSunDir) > 0.01 ? normalize(_GlobalSunDir) : normalize(float3(0.45, 0.75, -0.5));
                half3 sunCol = (_GlobalSunColor.a > 0.01) ? _GlobalSunColor.rgb : half3(1.0, 0.96, 0.90);
                half3 ambCol = (_GlobalAmbientColor.a > 0.01) ? _GlobalAmbientColor.rgb : half3(0.38, 0.44, 0.54);

                float3 n = normalize(IN.normalWS);
                float ndotl = saturate(dot(n, sunDir));
                float diffuse = ndotl * 0.85 + 0.15;

                half3 lit = _BaseColor.rgb * (ambCol + sunCol * diffuse) + _EmissionColor.rgb;
                return half4(lit, _BaseColor.a);
            }
            ENDHLSL
        }
    }
}
