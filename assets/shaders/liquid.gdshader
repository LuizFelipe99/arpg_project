shader_type canvas_item;
render_mode unshaded;

const float TEXTURE_SPAN = 384.0;
const float NOISE_SPAN = 512.0;

uniform vec2 area_origin;
uniform vec2 area_size;
uniform sampler2D border_noise : repeat_enable, filter_linear_mipmap;
uniform sampler2D liquid_tones : repeat_enable, filter_linear_mipmap;
uniform vec4 liquid_colors[3] : source_color;
uniform vec4 crust_color : source_color;
global uniform float emission;

void fragment() {
    vec2 world = area_origin + UV * area_size;
    vec2 noise = texture(border_noise, world / NOISE_SPAN).rg - 0.5;
    float depth = texture(TEXTURE, UV).b + noise.r * 0.5 + noise.g * 0.18;
    vec2 drift = vec2(sin(TIME * 0.21 + world.y * 0.011), cos(TIME * 0.17 + world.x * 0.013)) * 0.018;
    float tone = texture(liquid_tones, world / TEXTURE_SPAN + drift + vec2(TIME * 0.006, TIME * 0.004)).r;
    tone = clamp(tone - 0.35 * (1.0 - smoothstep(0.6, 0.85, depth)), 0.0, 1.0);
    vec3 flow = tone < 0.5
        ? mix(liquid_colors[0].rgb, liquid_colors[1].rgb, tone * 2.0)
        : mix(liquid_colors[1].rgb, liquid_colors[2].rgb, tone * 2.0 - 1.0);
    vec3 crust = mix(crust_color.rgb * 0.35, crust_color.rgb, smoothstep(0.42, 0.5, depth) * (1.0 - smoothstep(0.52, 0.59, depth)));
    float softness = max(fwidth(depth), 0.004);
    COLOR.rgb = mix(crust, flow, smoothstep(0.59 - softness, 0.59 + softness, depth));
    float heat = max(flow.r - flow.b, 0.0) * smoothstep(0.59, 0.72, depth);
    COLOR.rgb *= 1.0 + (emission - 1.0) * heat;
    COLOR.a = smoothstep(0.41 - softness, 0.41 + softness, depth);
}
