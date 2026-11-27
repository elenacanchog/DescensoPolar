Shader "Custom/AuroraBorealis"
{
    Properties
    {
        _BottomColor ("Color Base (Verde Esmeralda)", Color) = (0.08, 1.0, 0.52, 1)
        _MidColor ("Color Medio (Turquesa)", Color) = (0.10, 0.85, 0.96, 1)
        _TopColor ("Color Alto (Violeta)", Color) = (0.65, 0.24, 1.0, 1)
        _Intensity ("Intensidad Luminosa", Range(0.5, 4.0)) = 2.1
        _Speed ("Velocidad Movimiento", Range(0.05, 2.0)) = 0.42
        _RayFrequency ("Densidad Rayos Verticales", Range(4.0, 40.0)) = 18.0
        _WaveScale ("Ondulacion Cortina", Range(1.0, 12.0)) = 4.5
        _Opacity ("Opacidad General", Range(0.1, 1.5)) = 0.85
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite Off
        // Mezcla aditiva suave: las auroras brillan sobre el cielo sin tapar las estrellas
        Blend SrcAlpha One

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BottomColor;
                half4 _MidColor;
                half4 _TopColor;
                float _Intensity;
                float _Speed;
                float _RayFrequency;
                float _WaveScale;
                float _Opacity;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float t = _Time.y * _Speed;

                // Ondulación horizontal suave de la cortina de luz
                float wave1 = ValueNoise(float2(uv.x * _WaveScale + t * 0.65, t * 0.25));
                float wave2 = ValueNoise(float2(uv.x * (_WaveScale * 2.1) - t * 0.45, uv.y * 1.5 + t * 0.2));
                float distortedX = uv.x + (wave1 - 0.5) * 0.14 + (wave2 - 0.5) * 0.06;

                // Rayos verticales característicos de la aurora boreal
                float rays1 = ValueNoise(float2(distortedX * _RayFrequency + t * 0.8, uv.y * 0.7 - t * 0.3));
                float rays2 = ValueNoise(float2(distortedX * (_RayFrequency * 1.9) - t * 0.55, uv.y * 1.1));
                float curtainPattern = saturate(pow(rays1 * 0.65 + rays2 * 0.35, 1.35) * 1.65);

                // Difuminado suave en los 4 bordes para evitar cortes rectangulares
                float horizontalFade = smoothstep(0.0, 0.22, uv.x) * smoothstep(1.0, 0.78, uv.x);
                float bottomFade = smoothstep(0.0, 0.18, uv.y);
                // El borde superior se desvanece de forma irregular siguiendo los rayos
                float topLimit = 0.65 + 0.32 * rays1;
                float topFade = 1.0 - smoothstep(0.28, topLimit, uv.y);

                float alpha = curtainPattern * horizontalFade * bottomFade * topFade * _Opacity * input.color.a;

                // Degradado de color: verde esmeralda abajo -> turquesa en el centro -> violeta arriba
                float colorShift = sin(uv.x * 6.2831 + t * 1.1) * 0.12;
                float h = saturate(uv.y + colorShift);

                half3 auroraCol = lerp(_BottomColor.rgb, _MidColor.rgb, smoothstep(0.08, 0.52, h));
                auroraCol = lerp(auroraCol, _TopColor.rgb, smoothstep(0.48, 0.92, h));

                return half4(auroraCol * _Intensity * input.color.rgb, saturate(alpha));
            }
            ENDHLSL
        }
    }
}