// UI-картинка, которая «растекается» по карте раскрытия (пролог: как росло королевство).
// _RevealTex — для каждого пикселя время, когда он закрашивается (0..1); шагов до четырёх, по каналам R, G, B, A.
// _Channel выбирает канал шага, _Progress двигает фронт (меньше 0 — ничего не видно, больше 1 — видно всё).
// У фронта — тонкая полоса «влажных чернил» (_EdgeColor).
// Основа — стандартный UI/Default: работает в Canvas, с масками и RectMask2D.
Shader "UI/MapReveal"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _RevealTex ("Reveal Map", 2D) = "black" {}
        _Channel ("Channel", Vector) = (1,0,0,0)
        _Progress ("Progress", Float) = -1
        _Softness ("Softness", Float) = 0.035
        _EdgeWidth ("Edge Width", Float) = 0.05
        _EdgeColor ("Edge Color", Color) = (0.92,0.35,0.22,0.55)

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float2 texcoord      : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            sampler2D _RevealTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _Channel;
            float _Progress;
            float _Softness;
            float _EdgeWidth;
            fixed4 _EdgeColor;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(o.worldPosition);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = (tex2D(_MainTex, i.texcoord) + _TextureSampleAdd) * i.color;

                float r = dot(tex2D(_RevealTex, i.texcoord), _Channel);
                float d = _Progress - r;                                   // > 0 — фронт уже прошёл
                float a = saturate(d / max(_Softness, 0.0001));
                float edge = saturate(1.0 - d / max(_EdgeWidth, 0.0001)) * a;

                col.rgb = lerp(col.rgb, _EdgeColor.rgb, edge * _EdgeColor.a);
                col.a *= a;

                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                return col;
            }
            ENDCG
        }
    }
}
