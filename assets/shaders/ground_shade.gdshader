shader_type canvas_item;
render_mode unshaded, blend_mul;

uniform vec3 shade_color : source_color = vec3(0.15, 0.15, 0.22);

void fragment() {
    float coverage = texture(TEXTURE, UV).r;
    COLOR = vec4(mix(vec3(1.0), shade_color, coverage), 1.0);
}
