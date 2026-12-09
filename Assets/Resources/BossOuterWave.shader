Shader "Gpro/BossOuterWave"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        _WavePattern ("Wave Pattern", 2D) = "white" {}
        _HasPattern ("Has Pattern", Float) = 0
        _SafeCircle ("Safe Circle", Vector) = (0, 0, 20, 0)
        _WorldOrigin ("World Origin", Vector) = (0, 0, 0, 0)
        _WorldRight ("World Right", Vector) = (1, 0, 0, 0)
        _WorldUp ("World Up", Vector) = (0, 1, 0, 0)
        _Phase ("Phase and Progress", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_WavePattern);
            SAMPLER(sampler_WavePattern);

            CBUFFER_START(UnityPerMaterial)
                float4 _SafeCircle;
                float4 _WorldOrigin;
                float4 _WorldRight;
                float4 _WorldUp;
                float4 _Phase;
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
                float2 world = _WorldOrigin.xy +
                    input.uv.x * _WorldRight.xy + input.uv.y * _WorldUp.xy;
                float distanceToEdge = length(world - _SafeCircle.xy) - _SafeCircle.z;
                float outside = step(0.0001, distanceToEdge);
                // 地面に固定したマスで波を描き、輪郭にドットの段差を付ける。
                float2 pixelWorld = (floor(world / 0.18) + 0.5) * 0.18;
                float2 offset = pixelWorld - _SafeCircle.xy;
                float edgeDistance = max(0.0, length(offset) - _SafeCircle.z);
                float progress = _Phase.y;

                float3 danger = float3(0.61, 0.018, 0.20);
                float angle = atan2(offset.y, offset.x + 0.000001);
                float patternX = frac(angle * (18.0 / TWO_PI));
                float impact = _Phase.x;
                // 半径方向に太い帯を内側へ動かす。予告中は安全圏の縁だけに帯を出す。
                float band = frac(edgeDistance * 0.19 + progress * 2.0);
                float patternY = lerp(edgeDistance / 1.25, band, impact);
                float4 pattern = SAMPLE_TEXTURE2D(
                    _WavePattern, sampler_WavePattern, float2(patternX, saturate(patternY)));
                float fallbackBlock = step(0.24, patternY) * (1.0 - step(0.76, patternY));
                float fill = lerp(fallbackBlock, pattern.a, _HasPattern);
                fill *= lerp(1.0 - step(1.25, edgeDistance), 1.0, impact);

                float boundary = 1.0 - step(0.19, edgeDistance);
                float fade = 1.0 - impact * smoothstep(0.65, 1.0, progress);
                float alpha = lerp(0.16 + progress * 0.10, 0.22, impact);
                alpha += fill * lerp(0.35, 0.47, impact) + boundary * 0.23;
                float3 waveColor = lerp(float3(0.91, 0.02, 0.33), pattern.rgb, _HasPattern);
                float3 color = lerp(danger, waveColor, fill);
                color = lerp(color, float3(1.0, 0.28, 0.54), boundary * 0.64);

                return half4(color, saturate(alpha) * outside * fade);
            }
            ENDHLSL
        }
    }
}
