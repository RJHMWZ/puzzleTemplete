// Native HLSL port of the extracted reference fragment equations.
Shader "Christmas/FlowLight" { Properties {
_MainTex ("Sprite", 2D) = "white" {}
u_FlowTime ("u_FlowTime", Float) = 0.0
u_Size ("u_Size", Vector) = (720, 1280,0,0)
u_Density ("u_Density", Float) = 2.8
u_Width ("u_Width", Float) = 0.01
u_Intensity ("u_Intensity", Float) = 0.7
u_Speed ("u_Speed", Float) = 0.35
u_Color ("u_Color", Vector) = (1, 1, 1, 1.0)
u_Glow ("u_Glow", Float) = 0.7
u_Grain ("u_Grain", Float) = 0.55
u_GlowColor ("u_GlowColor", Vector) = (0.8, 0.9, 1.0, 1.0)
u_TapUV ("u_TapUV", Vector) = (0.5, 0.5,0,0)
u_PushAmp ("u_PushAmp", Float) = 0.0
u_RippleRadius ("u_RippleRadius", Float) = 500
u_RippleStrength ("u_RippleStrength", Float) = 200
}
SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
Pass { CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
sampler2D _MainTex;
float u_FlowTime;
float2 u_Size;
float u_Density;
float u_Width;
float u_Intensity;
float u_Speed;
float4 u_Color;
float u_Glow;
float u_Grain;
float4 u_GlowColor;
float2 u_TapUV;
float u_PushAmp;
float u_RippleRadius;
float u_RippleStrength;
struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; float4 screen:TEXCOORD1; };
v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; o.screen=ComputeScreenPos(o.vertex); return o; }
    /** 2D 值噪声哈希：输入坐标返回 0~1 伪随机值 */
    float hash21(float2 p) {
        p = frac(p * float2(123.34, 345.45));
        p += dot(p, p + 34.345);
        return frac(p.x * p.y);
    }

    /** 平滑插值的 2D 值噪声，用于溶解碎裂形状（与 Dissolve 同一套，保证视觉风格一致） */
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
        
        // 片元归一化坐标（0~1 覆盖整层区域）
        float2 uv = i.screen.xy / i.screen.w;
        // 片元像素坐标（推力按像素计算距离，保持正圆）
        float2 px = uv * u_Size;

        // 点击推力：以触点为中心把采样点向里收拢，画面白线表现为"从点击处被向外推开"
        float2 rippleOff = float2(0.0,0.0);
        if (u_PushAmp > 0.001) {
            float2 tapPx = u_TapUV * u_Size;
            float2 toTap = px - tapPx;
            float dist = length(toTap);
            if (dist > 2.0) {
                // 推力幅值：中心为 0、触点外一小圈最明显，随后随距离高斯衰减（远处归零，避免整屏位移）
                float ramp = dist / (dist + u_RippleRadius * 0.4);
                float fall = exp(-pow(dist / u_RippleRadius, 2.0));
                float amp = u_PushAmp * ramp * fall * u_RippleStrength;
                // 向里采样 → 画面上的线条向外推开（amp 恒小于 dist，不会越过触点产生折叠）
                rippleOff = -(toTap / dist) * amp;
            }
        }
        // 推力位移后的采样坐标（像素→归一化）
        float2 puv = (px + rippleOff) / u_Size;

        // 多层噪声随时间朝不同方向流动（域扭曲），形成不规则的白色波纹
        float t = u_FlowTime * u_Speed;
        float2 st = puv * u_Density;
        // 域扭曲：两层低频率噪声偏移采样点，让波纹不规律地弯曲流动
        float2 flow = float2(
            noise21(st * 0.35 + float2(t * 0.5, -t * 0.35)),
            noise21(st * 0.35 + float2(-t * 0.4, t * 0.45))
        );
        float2 p = st + (flow - 0.5) * 1.15;
        // 主噪声 + 次噪声混合，制造"溶解"般的随机波面
        float n = noise21(p + float2(t * 0.4, 0.0));
        // 次噪声刻意弱化（低权重 + 低频）：避免在高频处形成孤立小凸起，从而减少等值线闭合出"小圈"
        n = lerp(n, noise21(p * 2.0 - float2(0.0, t * 0.5)), 0.3);

        // 等值线阈值带缓慢游动：残留的闭合环会不断开/合，不会长时间定格成小圈
        float lv = 0.5 + 0.045 * noise21(st * 0.3 + float2(t * 0.5, t * 0.3));
        // 取噪声等值线：细亮线芯 + 更宽的柔光晕（类似溶解边缘烧灼光）
        float d = abs(n - lv) / max(u_Width, 0.001);
        float core = exp(-d * d * 8.0);
        float halo = exp(-d * d * 1.6);

        // 沿线质感调制（溶解风格）：
        // 低频：整条线的明暗起伏；高频：把线条局部蚀刻掉，形成断续颗粒的碎线感
        float warp = noise21(p * 0.9 + float2(t * 0.5, 0.0));
        float wisp = 0.68 + 0.32 * warp;
        float chip = noise21(p * 5.0 + float2(0.0, t * 0.6));
        float erode = 1.0 - u_Grain * smoothstep(0.55, 0.88, chip);
        float flowLine = core * wisp * erode;
        float glow = halo * u_Glow;

        // 强度向屏幕边缘轻微衰减，避免四角过亮
        float edge = 1.0 - length(uv - float2(0.5,0.5)) * 0.35;
        float alpha = (flowLine + glow) * edge * u_Color.a * u_Intensity;
        if (alpha < 0.02) {
            discard;
        }
        // 线芯主色 + 边缘光晕色（低透明度时呈淡彩柔光）
        float3 rgb = u_Color.rgb * flowLine + u_GlowColor.rgb * glow;
        return float4(clamp(rgb, 0.0, 1.0), alpha);
    }


ENDCG
} } }

