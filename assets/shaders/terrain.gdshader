shader_type canvas_item;

const float CELL_SIZE = 48.0;
const float TEXTURE_SPAN = 384.0;
const float NOISE_SPAN = 512.0;
const float CLIFF_HEIGHT = 36.0;
const vec2 SHADOW_OFFSET = vec2(-15.0, -20.0);

uniform vec2 area_origin;
uniform vec2 area_size;
uniform sampler2D border_noise : repeat_enable, filter_linear_mipmap;
uniform sampler2D floor_tones : repeat_enable, filter_linear_mipmap;
uniform sampler2D wild_tones : repeat_enable, filter_linear_mipmap;
uniform sampler2D cliff_tones : repeat_enable, filter_linear_mipmap;
uniform sampler2D paved_tones : repeat_enable, filter_linear_mipmap;
uniform vec4 floor_colors[5] : source_color;
uniform vec4 wild_colors[5] : source_color;
uniform vec4 cliff_colors[5] : source_color;
uniform vec4 paved_colors[5] : source_color;

vec3 paint(vec3 tones, vec4 colors[5]) {
    vec3 painted = tones.r < 0.5
        ? mix(colors[0].rgb, colors[1].rgb, tones.r * 2.0)
        : mix(colors[1].rgb, colors[2].rgb, tones.r * 2.0 - 1.0);
    painted = mix(painted, colors[3].rgb, tones.g * colors[3].a);
    return mix(painted, colors[4].rgb, tones.b * colors[4].a);
}

float wobble(vec2 world) {
    float broad = texture(border_noise, world / NOISE_SPAN).r - 0.5;
    float fine = texture(border_noise, world / NOISE_SPAN).g - 0.5;
    return broad * 0.55 + fine * 0.22;
}

void fragment() {
    vec2 world = area_origin + UV * area_size;
    vec2 texture_position = world / TEXTURE_SPAN;
    float border = wobble(world);
    vec4 cells = texture(TEXTURE, UV);
    float wild = cells.r + border * smoothstep(0.0, 0.25, cells.r);
    float paved = cells.g + border;
    float wild_below = texture(TEXTURE, UV + vec2(0.0, CLIFF_HEIGHT) / area_size).r + wobble(world + vec2(0.0, CLIFF_HEIGHT));
    float wall_shadow = texture(TEXTURE, UV + SHADOW_OFFSET / area_size).r;
    float softness = max(fwidth(wild), 0.004);

    vec3 ground = paint(texture(floor_tones, texture_position).rgb, floor_colors);
    float overgrown = smoothstep(0.32, 0.5, paved);
    ground *= 1.0 - 0.22 * overgrown * step(paved, 0.5);
    vec3 pavement = paint(texture(paved_tones, texture_position).rgb, paved_colors);
    pavement *= 1.0 - 0.4 * (1.0 - smoothstep(0.5, 0.66, paved));
    ground = mix(ground, pavement, smoothstep(0.5 - softness, 0.5 + softness, paved));
    ground *= 1.0 - 0.42 * smoothstep(0.2, 0.62, max(wall_shadow, cells.r));

    vec3 top = paint(texture(wild_tones, texture_position).rgb, wild_colors);
    top = mix(top, wild_colors[2].rgb, 0.35 * (1.0 - smoothstep(0.52, 0.62, min(wild, wild_below))));
    vec3 cliff = paint(texture(cliff_tones, texture_position).rgb, cliff_colors);
    cliff *= mix(0.62, 1.05, smoothstep(0.5, 0.95, wild));
    cliff *= 1.0 - 0.5 * smoothstep(0.3, 0.5, wild_below);
    vec3 outline = wild_colors[0].rgb * 0.38;
    float is_top = smoothstep(0.5 - softness, 0.5 + softness, wild_below);
    vec3 wall = mix(cliff, top, is_top);
    float lip = smoothstep(0.455, 0.47, wild_below) * (1.0 - smoothstep(0.5, 0.515, wild_below));
    wall = mix(wall, outline, lip);
    wall = mix(outline, wall, smoothstep(0.525, 0.545, wild));

    COLOR = vec4(mix(ground, wall, smoothstep(0.5 - softness, 0.5 + softness, wild)), 1.0);
}
