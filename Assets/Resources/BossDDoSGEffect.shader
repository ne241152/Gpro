Shader "Gpro/BossDDoSGEffect"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _WavePattern ("Wave Pattern", 2D) = "white" {}
        _HasPattern ("Has Pattern", Float) = 0
        _AttackPhase ("Phase and Progress", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_WavePattern);
            SAMPLER(sampler_WavePattern);

            CBUFFER_START(UnityPerMaterial)
                float4 _AttackPhase;
                float _HasPattern;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // 元画像の輪郭を使い、光の模様だけを粗いドットで描く。
                float mask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                float2 pixelUv = (floor(input.uv * 96.0) + 0.5) / 96.0;
                float progress = _AttackPhase.y;
                float active = _AttackPhase.x;

                float charge = smoothstep(0.78, 1.0, progress);
                float scan = 1.0 - smoothstep(0.015, 0.075, abs(pixelUv.y - frac(progress * 2.0)));
                float3 warning = lerp(float3(0.45, 0.015, 0.14), float3(1.0, 0.22, 0.41),
                    saturate(charge * 0.70 + scan * 0.5));

                float2 patternUv = float2(frac((pixelUv.x + pixelUv.y) * 2.0),
                    frac(pixelUv.y * 1.5 - progress * 1.8));
                float4 pattern = SAMPLE_TEXTURE2D(_WavePattern, sampler_WavePattern, patternUv);
                float3 hotPink = float3(1.0, 0.05, 0.32);
                float3 pixels = lerp(hotPink, pattern.rgb, pattern.a * _HasPattern);
                float strike = 1.0 - smoothstep(0.0, 0.18, progress);
                float3 impact = lerp(pixels, float3(1.0, 0.90, 0.97), strike * 0.86);

                float warningAlpha = 0.38 + charge * 0.26 + scan * 0.13;
                float impactAlpha = lerp(1.0, 0.76, smoothstep(0.63, 1.0, progress));
                return half4(lerp(warning, impact, active), mask * lerp(warningAlpha, impactAlpha, active));
            }
            ENDHLSL
        }
    }
}
