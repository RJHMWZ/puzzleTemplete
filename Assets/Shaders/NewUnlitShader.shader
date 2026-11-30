Shader "Custom/LayaSprite_LighterGlow"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        
        // Glow Filter Properties
        _GlowColor ("Glow Color", Color) = (1,1,1,1)
        _GlowBlur ("Glow Blur", Range(0, 10)) = 2.0
        _GlowIntensity ("Glow Intensity", Range(0, 5)) = 1.0

        // 新增：控制是否使用图片原始颜色
        [Toggle]_UseTextureColor ("Use Texture Color", Float) = 0
        
        // Blend properties
        _BlendSrcFactor ("Blend Src Factor", Float) = 1
        _BlendDstFactor ("Blend Dst Factor", Float) = 1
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

        Cull Off
        Lighting Off
        ZWrite Off
        // Lighter Blend Mode (One One)
        Blend [_BlendSrcFactor] [_BlendDstFactor]

        Pass
        {
            Name "SPRITE_GLOW"
            
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ PIXELSNAP_ON
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #pragma shader_feature _USETEXTURECOLOR_ON

            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _MainTex_TexelSize;
            
            fixed4 _Color;
            fixed4 _GlowColor;
            float _GlowBlur;
            float _GlowIntensity;

            v2f vert(appdata_t IN)
            {
                v2f OUT;

                UNITY_SETUP_INSTANCE_ID (IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = TRANSFORM_TEX(IN.texcoord, _MainTex);
                OUT.color = IN.color;
                OUT.screenPos = ComputeScreenPos(OUT.vertex);

                #ifdef PIXELSNAP_ON
                OUT.vertex = UnityPixelSnap (OUT.vertex);
                #endif

                return OUT;
            }

            // Sample texture with blur effect
            fixed4 SampleBlur(sampler2D tex, float2 uv, float blur)
            {
                fixed4 result = fixed4(0,0,0,0);
                float totalWeight = 0.0;
                
                // Gaussian blur sampling
                int samples = (int)(blur * 3) + 1;
                float sigma = blur * 0.5;
                
                for(int x = -samples; x <= samples; x++)
                {
                    for(int y = -samples; y <= samples; y++)
                    {
                        float2 offset = float2(x, y) * _MainTex_TexelSize.xy;
                        float distance = length(float2(x, y));
                        float weight = exp(-(distance * distance) / (2.0 * sigma * sigma));
                        
                        result += tex2D(tex, uv + offset) * weight;
                        totalWeight += weight;
                    }
                }
                
                return result / totalWeight;
            }

            fixed4 SampleSpriteTexture(float2 uv)
            {
                fixed4 color = tex2D(_MainTex, uv);

                // #if ETC1_EXTERNAL_ALPHA
                // // get the color from an external texture (usecase: Alpha support for ETC1 on android)
                // fixed4 alpha = tex2D(_AlphaTex, uv);
                // color.a = lerp(color.a, alpha.r, _EnableExternalAlpha);
                // #endif

                return color;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                // 采样原始纹理
                fixed4 texColor = SampleSpriteTexture(IN.texcoord);
                
                // 决定使用什么颜色作为基础颜色
                fixed4 baseColor;
                
                #ifdef _USETEXTURECOLOR_ON
                    // 使用纹理颜色（如果图片本身是彩色的）
                    baseColor = texColor * _Color * IN.color;
                #else
                    // 忽略纹理颜色，只使用设置的_Color和顶点颜色
                    // 使用纹理的alpha，但颜色完全由_Color和顶点颜色控制
                    baseColor = fixed4(1, 1, 1, texColor.a) * _Color * IN.color;
                #endif
                
                // 采样模糊效果用于发光
                fixed4 glowSample = SampleBlur(_MainTex, IN.texcoord, _GlowBlur);
                
                // 创建发光效果
                // 使用glowSample的alpha作为发光强度，但颜色使用_GlowColor
                fixed4 glow = fixed4(_GlowColor.rgb, glowSample.a) * _GlowIntensity;
                glow.rgb *= glow.a; // Pre-multiply alpha for glow
                
                // 组合原图和发光
                fixed4 result;
                result.rgb = baseColor.rgb + glow.rgb;
                result.a = max(baseColor.a, glow.a * 0.5);
                
                // Pre-multiply alpha for proper blending
                result.rgb *= result.a;
                
                return result;
            }
            ENDCG
        }
    }

    // Fallback for older hardware
    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One One // Lighter blend mode

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float2 texcoord : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 texcoord : TEXCOORD0;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.texcoord) * i.color;
                return c;
            }
            ENDCG
        }
    }
}