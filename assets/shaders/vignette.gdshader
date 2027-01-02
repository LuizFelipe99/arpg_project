shader_type canvas_item;
render_mode unshaded;

uniform float opacity : hint_range(0.0, 1.0) = 0.3;

void fragment() {
    vec2 offset = (UV - 0.5) * 2.0;
    float edge = smoothstep(0.55, 1.45, length(offset * vec2(1.0, 0.92)));
    COLOR = vec4(0.015, 0.012, 0.03, edge * opacity);
}
