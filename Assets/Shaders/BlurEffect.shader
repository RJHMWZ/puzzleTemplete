Shader "UI/BlurEffect"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _BlurSize ("Blur Size", Range(0, 50)) = 15
        _TintColor ("Tint Color", Color) = (0, 0, 0, 0.5)
        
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
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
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

        GrabPass { }

        Pass
        {
            Name "BLUR"
            
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float4 grabPos : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float4 color : COLOR;
            };

            sampler2D _MainTex;
            sampler2D _GrabTexture;
            float4 _GrabTexture_TexelSize;
            float _BlurSize;
            float4 _TintColor;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.grabPos = ComputeGrabScreenPos(o.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float2 grabUV = i.grabPos.xy / i.grabPos.w;
                float2 texelSize = _GrabTexture_TexelSize.xy * _BlurSize;
                
                half4 color = half4(0, 0, 0, 0);
                float totalWeight = 0;
                
                // Kawase Blur - 大范围模糊，采样点少但效果好
                // 使用多层不同偏移的采样
                
                // 第一层 - 中心和四角
                float w1 = 1.0;
                color += tex2D(_GrabTexture, grabUV) * w1;
                color += tex2D(_GrabTexture, grabUV + float2(texelSize.x, texelSize.y)) * w1;
                color += tex2D(_GrabTexture, grabUV + float2(-texelSize.x, texelSize.y)) * w1;
                color += tex2D(_GrabTexture, grabUV + float2(texelSize.x, -texelSize.y)) * w1;
                color += tex2D(_GrabTexture, grabUV + float2(-texelSize.x, -texelSize.y)) * w1;
                totalWeight += w1 * 5;
                
                // 第二层 - 更大范围
                float2 offset2 = texelSize * 2.0;
                float w2 = 0.75;
                color += tex2D(_GrabTexture, grabUV + float2(offset2.x, 0)) * w2;
                color += tex2D(_GrabTexture, grabUV + float2(-offset2.x, 0)) * w2;
                color += tex2D(_GrabTexture, grabUV + float2(0, offset2.y)) * w2;
                color += tex2D(_GrabTexture, grabUV + float2(0, -offset2.y)) * w2;
                color += tex2D(_GrabTexture, grabUV + float2(offset2.x, offset2.y)) * w2;
                color += tex2D(_GrabTexture, grabUV + float2(-offset2.x, offset2.y)) * w2;
                color += tex2D(_GrabTexture, grabUV + float2(offset2.x, -offset2.y)) * w2;
                color += tex2D(_GrabTexture, grabUV + float2(-offset2.x, -offset2.y)) * w2;
                totalWeight += w2 * 8;
                
                // 第三层 - 最大范围
                float2 offset3 = texelSize * 3.5;
                float w3 = 0.5;
                color += tex2D(_GrabTexture, grabUV + float2(offset3.x, 0)) * w3;
                color += tex2D(_GrabTexture, grabUV + float2(-offset3.x, 0)) * w3;
                color += tex2D(_GrabTexture, grabUV + float2(0, offset3.y)) * w3;
                color += tex2D(_GrabTexture, grabUV + float2(0, -offset3.y)) * w3;
                color += tex2D(_GrabTexture, grabUV + float2(offset3.x, offset3.y)) * w3;
                color += tex2D(_GrabTexture, grabUV + float2(-offset3.x, offset3.y)) * w3;
                color += tex2D(_GrabTexture, grabUV + float2(offset3.x, -offset3.y)) * w3;
                color += tex2D(_GrabTexture, grabUV + float2(-offset3.x, -offset3.y)) * w3;
                totalWeight += w3 * 8;
                
                // 第四层 - 超大范围
                float2 offset4 = texelSize * 5.0;
                float w4 = 0.25;
                color += tex2D(_GrabTexture, grabUV + float2(offset4.x, 0)) * w4;
                color += tex2D(_GrabTexture, grabUV + float2(-offset4.x, 0)) * w4;
                color += tex2D(_GrabTexture, grabUV + float2(0, offset4.y)) * w4;
                color += tex2D(_GrabTexture, grabUV + float2(0, -offset4.y)) * w4;
                color += tex2D(_GrabTexture, grabUV + float2(offset4.x, offset4.y)) * w4;
                color += tex2D(_GrabTexture, grabUV + float2(-offset4.x, offset4.y)) * w4;
                color += tex2D(_GrabTexture, grabUV + float2(offset4.x, -offset4.y)) * w4;
                color += tex2D(_GrabTexture, grabUV + float2(-offset4.x, -offset4.y)) * w4;
                totalWeight += w4 * 8;
                
                color /= totalWeight;
                
                // 叠加暗色遮罩
                color.rgb = lerp(color.rgb, _TintColor.rgb, _TintColor.a);
                color.a = i.color.a;
                
                return color;
            }
            ENDCG
        }
    }
    
    FallBack "UI/Default"
}
