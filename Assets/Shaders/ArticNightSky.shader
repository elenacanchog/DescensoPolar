Shader "Custom/ArcticNightSky"
{
    Properties
    {
        _ZenithColor ("Color Cielo Alto", Color) = (0.015, 0.035, 0.095, 1)
        _HorizonColor ("Color Horizonte", Color) = (0.051, 0.122, 0.235, 1)
        _GroundColor ("Color Suelo Bajo", Color) = (0.035, 0.080, 0.160, 1)
        _HorizonExponent ("Suavidad Horizonte", Range(0.2, 3.0)) = 0.75
        _StarDensity ("Densidad Estrellas", Range(50, 300)) = 140
        _StarBrightness ("Brillo Estrellas", Range(0, 3)) = 1.4
        _TwinkleSpeed ("Velocidad Parpadeo", Range(0, 5)) = 1.8
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _HorizonColor;
                half4 _GroundColor;
                float _HorizonExponent;
                float _StarDensity;
                float _StarBrightness;
                float _TwinkleSpeed;
            CBUFFER_END

            float Hash13(float3 p3)
            {
                p3 = frac(p3 * 0.1031);
                p3 += dot(p3, p3.zyx + 31.32);
                return frac((p3.x + p3.y) * p3.z);
            }

            float3 Hash33(float3 p3)
            {
                p3 = frac(p3 * float3(0.1031, 0.1030, 0.0973));
                p3 += dot(p3, p3.yxz + 33.33);
                return frac((p3.xxy + p3.yxx) * p3.zyx);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.dir = input.positionOS.xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.dir);
                float up = dir.y;

                // Degradado base del cielo nocturno
                half3 skyColor;
                if (up >= 0.0)
                {
                    float t = pow(saturate(up), _HorizonExponent);
                    skyColor = lerp(_HorizonColor.rgb, _ZenithColor.rgb, t);
                }
                else
                {
                    float t = saturate(-up * 4.0);
                    skyColor = lerp(_HorizonColor.rgb, _GroundColor.rgb, t);
                }

                // Estrellas procedurales en la bóveda superior
                if (up > 0.04)
                {
                    float3 p = dir * _StarDensity;
                    float3 id = floor(p);
                    float3 f = frac(p) - 0.5;

                    float h = Hash13(id);
                    if (h > 0.965)
                    {
                        float3 jitter = (Hash33(id) - 0.5) * 0.55;
                        float d = length(f - jitter);
                        float star = smoothstep(0.16, 0.01, d);
                        float twinkle = 0.65 + 0.35 * sin(_Time.y * _TwinkleSpeed + h * 62.83);
                        float horizonMask = smoothstep(0.04, 0.25, up);
                        half3 starTint = lerp(half3(0.75, 0.88, 1.0), half3(1.0, 0.96, 0.85), frac(h * 17.3));

                        skyColor += star * twinkle * horizonMask * _StarBrightness * starTint;
                    }
                }

                return half4(skyColor, 1.0);
            }
            ENDHLSL
        }
    }
}