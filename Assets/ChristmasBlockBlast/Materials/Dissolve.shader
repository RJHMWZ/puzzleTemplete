// Native HLSL port of the extracted reference fragment equations.
Shader "Christmas/Dissolve" { Properties {
_MainTex ("Sprite", 2D) = "white" {}
u_DissolveProgress ("u_DissolveProgress", Float) = 0.0
u_DissolveEdge ("u_DissolveEdge", Float) = 0.15
u_DissolveColor ("u_DissolveColor", Vector) = (1, 1, 1, 0.8)
u_DissolveScale ("u_DissolveScale", Float) = 0.0125
u_DissolveSeed ("u_DissolveSeed", Float) = 0.0
}
SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
Pass { CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
sampler2D _MainTex;
float u_DissolveProgress;
float u_DissolveEdge;
float4 u_DissolveColor;
float u_DissolveScale;
float u_DissolveSeed;
struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; float4 screen:TEXCOORD1; };
v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; o.screen=ComputeScreenPos(o.vertex); return o; }
    /** 2D 值噪声哈希：输入坐标返回 0~1 伪随机值 */
    float hash21(float2 p) {
        p = frac(p * float2(123.34, 345.45));
        p += dot(p, p + 34.345);
        return frac(p.x * p.y);
    }

    /** 平滑插值的 2D 值噪声，用于溶解碎裂形状 */
    float noise21(float2 p) {
        float2 i = floor(p);
        float2 f = frac(p);
        float2 u = f * f * (3.0 - 2.0 * f);
        return lerp(
            lerp(hash21(i), hash21(i + float2(1.0, 0.0)), u.x),
            lerp(hash21(i + float2(0.0, 1.0)), hash21(i + float2(1.0, 1.0)), u.x),
            u.y
        );
    }

    fixed4 frag(v2f i) : SV_Target
    {
        
        float4 color = tex2D(_MainTex,i.uv)*i.color;

        // 溶解：基于屏幕像素坐标生成噪声（跨格连续，整块碎裂图案连贯）；值低于进度则镂空
        // 随机种子扰动噪声采样域：每次溶解形状不同（同一次溶解内仍跨格连续）
        float2 seedOff = float2(frac(u_DissolveSeed * 127.1), frac(u_DissolveSeed * 311.7));
        float n = noise21((i.screen.xy / i.screen.w * _ScreenParams.xy) * u_DissolveScale + seedOff * 1024.0);
        float d = n - u_DissolveProgress;
        if (d < 0.0) {
            discard;
        }

        // 溶解边缘烧蚀发光：越接近边界越亮
        float edge = 1.0 - smoothstep(0.0, u_DissolveEdge, d);
        color.rgb += u_DissolveColor.rgb * u_DissolveColor.a * edge;

        return color;
    }
    

ENDCG
} } }
