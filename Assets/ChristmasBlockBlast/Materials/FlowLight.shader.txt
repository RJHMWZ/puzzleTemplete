Shader3D Start
{
    type: Shader3D,
    name: FlowLight,
    enableInstancing: true,
    supportReflectionProbe: true,
    shaderType: D2_TextureSV,
    uniformMap:{
        // 流动时间（秒），由代码每帧驱动（替代引擎内置 u_Time，效果可控且不依赖注入行为）
        u_FlowTime: { type: Float, default: 0.0 },
        // 覆盖层尺寸（像素），用于把 UV 换算为像素距离（涟漪保持正圆）
        u_Size: { type: Vector2, default: [720, 1280] },
        // 波纹频率（噪声缩放，越大纹路越细碎）
        u_Density: { type: Float, default: 2.8 },
        // 波线宽度容差（0~1，越小线条越细；仅等值线附近显示）
        u_Width: { type: Float, default: 0.01 },
        // 波纹强度（亮度倍率）
        u_Intensity: { type: Float, default: 0.7 },
        // 流动速度（秒的倒数，越大动得越快）
        u_Speed: { type: Float, default: 0.35 },
        // 波光颜色（rgb + 强度 a）
        u_Color: { type: Vector4, default: [1, 1, 1, 1.0] },
        // 波线柔光强度（0~1）：线外一圈淡光，类似溶解边缘烧灼光，0 关闭
        u_Glow: { type: Float, default: 0.7 },
        // 沿线颗粒断续程度（0~1）：越大线条越像溶解那样被蚀刻成碎线
        u_Grain: { type: Float, default: 0.55 },
        // 柔光晕色（rgb + 强度 a）
        u_GlowColor: { type: Vector4, default: [0.8, 0.9, 1.0, 1.0] },
        // 点击位置（归一化 0~1），无点击默认 (0.5,0.5)
        u_TapUV: { type: Vector2, default: [0.5, 0.5] },
        // 推力幅度（0~1，由代码每帧积分驱动：上升减速到峰值、回归加速回原位，重复点击叠加不重置）
        u_PushAmp: { type: Float, default: 0.0 },
        // 推力影响半径（高斯衰减尺度，像素），越大被推开的范围越广
        u_RippleRadius: { type: Float, default: 500 },
        // 推开峰值位移（像素），越大线条被推得越明显
        u_RippleStrength: { type: Float, default: 200 },
    },
    attributeMap: {
        a_posuv: ["Vector4", 0],
        a_attribColor: ["Vector4", 1],
        a_attribFlags: ["Vector4", 2],
        a_customs: ["Vector4", 3],
    },
    defines: {
        TEXTUREVS: { type: bool, default: true }
    }
    shaderPass:[
        {
            pipeline: Forward,
            VS: textureVS,
            FS: texturePS
        }
    ]
}
Shader3D End

GLSL Start
#defineGLSL textureVS

    #define SHADER_NAME textureVS
    #include "Sprite2DVertex.glsl";

    void main() {
        vertexInfo info;
        getVertexInfo(info);

        v_texcoordAlpha = info.texcoordAlpha;
        v_useTex = info.useTex;
        v_useClip = info.useClip;
        v_customs = info.customs;
        v_color = info.color;

        gl_Position = getPosition(info.pos);
    }

#endGLSL

#defineGLSL texturePS
    #define SHADER_NAME texturePS
    #if defined(GL_FRAGMENT_PRECISION_HIGH)
        precision highp float;
    #else
        precision mediump float;
    #endif

    #include "Sprite2DFrag.glsl";

    /** 2D 值噪声哈希：输入坐标返回 0~1 伪随机值 */
    float hash21(vec2 p) {
        p = fract(p * vec2(123.34, 345.45));
        p += dot(p, p + 34.345);
        return fract(p.x * p.y);
    }

    /** 平滑插值的 2D 值噪声，用于溶解碎裂形状（与 Dissolve 同一套，保证视觉风格一致） */
    float noise21(vec2 p) {
        vec2 i = floor(p);
        vec2 f = fract(p);
        vec2 u = f * f * (3.0 - 2.0 * f);
        return mix(
            mix(hash21(i), hash21(i + vec2(1.0, 0.0)), u.x),
            mix(hash21(i + vec2(0.0, 1.0)), hash21(i + vec2(1.0, 1.0)), u.x),
            u.y
        );
    }

    void main()
    {
        clip();
        // 片元归一化坐标（0~1 覆盖整层区域）
        vec2 uv = v_texcoordAlpha.xy;
        // 片元像素坐标（推力按像素计算距离，保持正圆）
        vec2 px = uv * u_Size;

        // 点击推力：以触点为中心把采样点向里收拢，画面白线表现为"从点击处被向外推开"
        vec2 rippleOff = vec2(0.0);
        if (u_PushAmp > 0.001) {
            vec2 tapPx = u_TapUV * u_Size;
            vec2 toTap = px - tapPx;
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
        vec2 puv = (px + rippleOff) / u_Size;

        // 多层噪声随时间朝不同方向流动（域扭曲），形成不规则的白色波纹
        float t = u_FlowTime * u_Speed;
        vec2 st = puv * u_Density;
        // 域扭曲：两层低频率噪声偏移采样点，让波纹不规律地弯曲流动
        vec2 flow = vec2(
            noise21(st * 0.35 + vec2(t * 0.5, -t * 0.35)),
            noise21(st * 0.35 + vec2(-t * 0.4, t * 0.45))
        );
        vec2 p = st + (flow - 0.5) * 1.15;
        // 主噪声 + 次噪声混合，制造"溶解"般的随机波面
        float n = noise21(p + vec2(t * 0.4, 0.0));
        // 次噪声刻意弱化（低权重 + 低频）：避免在高频处形成孤立小凸起，从而减少等值线闭合出"小圈"
        n = mix(n, noise21(p * 2.0 - vec2(0.0, t * 0.5)), 0.3);

        // 等值线阈值带缓慢游动：残留的闭合环会不断开/合，不会长时间定格成小圈
        float lv = 0.5 + 0.045 * noise21(st * 0.3 + vec2(t * 0.5, t * 0.3));
        // 取噪声等值线：细亮线芯 + 更宽的柔光晕（类似溶解边缘烧灼光）
        float d = abs(n - lv) / max(u_Width, 0.001);
        float core = exp(-d * d * 8.0);
        float halo = exp(-d * d * 1.6);

        // 沿线质感调制（溶解风格）：
        // 低频：整条线的明暗起伏；高频：把线条局部蚀刻掉，形成断续颗粒的碎线感
        float warp = noise21(p * 0.9 + vec2(t * 0.5, 0.0));
        float wisp = 0.68 + 0.32 * warp;
        float chip = noise21(p * 5.0 + vec2(0.0, t * 0.6));
        float erode = 1.0 - u_Grain * smoothstep(0.55, 0.88, chip);
        float line = core * wisp * erode;
        float glow = halo * u_Glow;

        // 强度向屏幕边缘轻微衰减，避免四角过亮
        float edge = 1.0 - length(uv - vec2(0.5)) * 0.35;
        float alpha = (line + glow) * edge * u_Color.a * u_Intensity;
        if (alpha < 0.02) {
            discard;
        }
        // 线芯主色 + 边缘光晕色（低透明度时呈淡彩柔光）
        vec3 rgb = u_Color.rgb * line + u_GlowColor.rgb * glow;
        setglColor(vec4(clamp(rgb, 0.0, 1.0), alpha));
    }

#endGLSL
GLSL End
