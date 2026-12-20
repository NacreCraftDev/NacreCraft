#version 450

//entity vertex shader, vanilla ENTITY vertex format
//Position/Color/UV0/UV1/UV2/Normal at locations 0-5; UV1 is the packed overlay and UV2 the packed light map
layout(set = 0, binding = 0) uniform DynamicTransforms {
    mat4 ModelViewMat;
    vec4 ColorModulator;
    vec3 ModelOffset;
    mat4 TextureMat;
};

layout(set = 0, binding = 1) uniform Projection {
    mat4 ProjMat;
};

layout(location = 0) in vec3 Position;
layout(location = 1) in vec4 Color;
layout(location = 2) in vec2 UV0;
layout(location = 3) in ivec2 UV1;
layout(location = 4) in ivec2 UV2;
layout(location = 5) in vec4 Normal;

layout(location = 0) out vec2 fragUv;
layout(location = 1) out vec2 fragLightCoord;
layout(location = 2) out vec4 fragTint;

void main() {
    vec3 viewPos = Position + ModelOffset;
    gl_Position = ProjMat * ModelViewMat * vec4(viewPos, 1.0);
    fragUv = (TextureMat * vec4(UV0, 0.0, 1.0)).xy;
    //UV2 carries the block and sky light nibbles shifted into the low and high halves; +8 and /256 centers each texel
    fragLightCoord = (vec2(UV2) + 8.0) / 256.0;
    fragTint = Color * ColorModulator;
}
