#version 330 core

in vec2 vUV;
out vec4 FragColor;

uniform float uTime;
uniform bool  uShowUV;

uniform float uAmount;
uniform float uFlash;
uniform float uBands;
uniform float uSpeed;
uniform float uBase;
uniform float uBandStrength;
uniform vec3  uColor;

void main() {
    if (uShowUV) { FragColor = vec4(vUV, 0.0, 1.0); return; }

    float band  = 0.5 + 0.5 * sin(6.2831853 * (vUV.y * uBands - uTime * uSpeed));
    float sharp = smoothstep(0.55, 0.95, band);

    float a   = uAmount * (uBase + uBandStrength * sharp + 0.6 * uFlash);
    vec3  col = mix(uColor, vec3(1.0), clamp(uFlash, 0.0, 1.0));

    FragColor = vec4(col, clamp(a, 0.0, 1.0));
}