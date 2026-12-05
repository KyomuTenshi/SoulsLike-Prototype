// Мягкий PSX-вид поверх кадра (по мотивам URP-PSX, переписано под Unity 6 / Render Graph):
// крупные «пиксели», урезанная палитра и мелкий дизеринг. Всё ослаблено: _Strength — доля урезанной палитры и дизеринга.
// Подключается полноэкранным проходом URP (Tools → SoulsLike → Setup PSX Look).
Shader "Hidden/SoulsLike/PSXRetro"
{
    Properties
    {
        _PixelHeight ("Virtual resolution (height)", Float) = 540
        _ColorSteps ("Color steps per channel", Float) = 40
        _Dither ("Dither amount", Range(0, 1)) = 0.3
        _Strength ("Palette and dither strength", Range(0, 1)) = 0.6
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        Pass
        {
            Name "PSXRetro"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _PixelHeight;
            float _ColorSteps;
            float _Dither;
            float _Strength;

            static const float Bayer4[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;

                // Виртуальное разрешение с тем же соотношением сторон
                float h = max(_PixelHeight, 64.0);
                float2 res = float2(h * _ScreenParams.x / _ScreenParams.y, h);
                float2 cell = floor(uv * res);
                float2 puv = (cell + 0.5) / res;
                half3 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, puv).rgb;

                // Урезанная палитра с упорядоченным дизерингом 4×4 (в пикселях виртуального экрана)
                int2 p = int2(cell) & 3;
                float d = (Bayer4[p.y * 4 + p.x] / 16.0 - 0.5) * _Dither;
                float steps = max(_ColorSteps, 2.0);
                half3 q = floor(c * steps + 0.5 + d) / steps;

                // Сила влияет только на палитру и дизеринг: смешивать «пиксельный» кадр с чётким — двоение краёв
                return half4(lerp(c, q, _Strength), 1.0);
            }
            ENDHLSL
        }
    }
}
