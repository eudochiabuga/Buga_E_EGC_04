#version 330 core

layout (location = 0) in vec3 aPosition;
layout (location = 1) in vec3 aColor;
layout (location = 2) in vec2 aUV;
layout (location = 3) in vec3 aNormal;

uniform mat4 uModel;
uniform mat4 uView;
uniform mat4 uProjection;
uniform mat3 uNormalMatrix;
uniform vec4 uTint;

out vec3 vWorldPos;
out vec3 vNormal;
out vec3 vBase;

void main()
{
    vec4 world = uModel * vec4(aPosition, 1.0);
    vWorldPos = vec3(world);
    vNormal = normalize(uNormalMatrix * aNormal);
    vBase = aColor * uTint.rgb;

    gl_Position = uProjection * uView * world;
}