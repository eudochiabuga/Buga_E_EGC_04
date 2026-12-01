#version 330 core
in vec2 vUV;
out vec4 FragColor;

uniform float uTime;
uniform bool  uShowUV;

uniform float uHealth;
uniform float uTrail;
uniform int   uSegments;
uniform float uFlash;
uniform float uAspect;
uniform float uCorner;
uniform float uPulseSpeed;
uniform vec3  uColorLow;
uniform vec3  uColorMid;
uniform vec3  uColorHigh;

float sdRoundBox(vec2 p, vec2 b, float r) {
    vec2 q = abs(p) - (b - vec2(r));
    return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
}

void main() {
    if (uShowUV) { FragColor = vec4(vUV, 0.0, 1.0); return; }

    vec2 p = (vUV - 0.5) * vec2(uAspect, 1.0);
    vec2 halfO = vec2(uAspect * 0.5, 0.5);
    float r = clamp(uCorner, 0.02, 0.5);

    float dO = sdRoundBox(p, halfO, r);
    float wO = max(fwidth(dO), 1e-5);
    float outerA = 1.0 - smoothstep(-wO, wO, dO);

    float t = 0.08;
    vec2 halfI = halfO - vec2(t);
    float dI = sdRoundBox(p, halfI, max(r - t, 0.01));
    float wI = max(fwidth(dI), 1e-5);
    float innerA = 1.0 - smoothstep(-wI, wI, dI);

    float u  = clamp((p.x + halfI.x) / (2.0 * halfI.x), 0.0, 1.0);
    float wU = max(fwidth(u), 1e-5);

    float n  = float(max(uSegments, 1));
    float f  = fract(u * n);
    float e  = min(f, 1.0 - f) * (2.0 * halfI.x / n);
    float wE = max(fwidth(e), 1e-5);
    float g  = 0.012;
    float segMask = smoothstep(g - wE, g + wE, e);

    float h = clamp(uHealth, 0.0, 1.0);
    float filled    = 1.0 - smoothstep(h - wU, h + wU, u);
    float trailF    = 1.0 - smoothstep(uTrail - wU, uTrail + wU, u);
    float trailOnly = clamp(trailF - filled, 0.0, 1.0);

    vec3 c = mix(uColorLow, uColorMid, smoothstep(0.20, 0.45, h));
    c = mix(c, uColorHigh, smoothstep(0.45, 0.70, h));
    float low   = 1.0 - smoothstep(0.22, 0.28, h);
    float pulse = 0.5 + 0.5 * sin(6.2831853 * uPulseSpeed * uTime);
    c *= 1.0 + 0.5 * low * pulse;
    c *= mix(0.80, 1.10, vUV.y);

    vec3 trailC = mix(c, vec3(1.0), 0.65);
    vec3 inner = vec3(0.10, 0.10, 0.12);
    inner = mix(inner, trailC, trailOnly);
    inner = mix(inner, c, filled);
    inner = mix(vec3(0.03), inner, segMask);

    vec3 frameC = vec3(0.82, 0.84, 0.90);
    vec3 col = mix(frameC, inner, innerA);
    col = mix(col, vec3(1.0), clamp(uFlash, 0.0, 1.0) * 0.8);

    FragColor = vec4(col, outerA);
}