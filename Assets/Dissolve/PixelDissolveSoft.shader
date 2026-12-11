Shader "GameDevBox/PixelDissolveSoft"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _NoiseTex ("Noise", 2D) = "white" {}
        _Threshold ("Threshold", Range(0, 1)) = 0
        _EdgeWidth ("Edge Width", Range(0, 0.2)) = 0.06
        [HDR] _EdgeColor ("Edge Color", Color) = (1, 0.45, 0.1, 1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);  SAMPLER(sampler_MainTex);
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _MainTex_TexelSize;
                float  _Threshold;
                float  _EdgeWidth;
                float4 _EdgeColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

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
                half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                sprite *= input.color;

                // One noise value per sprite pixel: snap the lookup to the sprite's pixel grid.
                float2 pixel = floor(input.uv * _MainTex_TexelSize.zw);
                float2 snappedUV = (pixel + 0.5) * _MainTex_TexelSize.xy;
                half noise = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, input.uv).r;

                clip(noise - _Threshold);

                // Pixels just above the threshold are the burning edge.
                half edge = step(noise - _Threshold, _EdgeWidth) * step(0.001, _Threshold);
                sprite.rgb = lerp(sprite.rgb, _EdgeColor.rgb, edge);

                return sprite;
            }
            ENDHLSL
        }
    }
}
