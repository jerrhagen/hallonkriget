// Tuschstrecken och tuvorna i backarna (SlopeMarks): samma skugga, lampsken och ton som marken intill.
shader_type canvas_item;
render_mode unshaded;

#include "dygn.gdshaderinc"

varying vec4 ton;
varying vec2 ruta;

void vertex() {
	ton = COLOR;
	ruta = VERTEX / 128.0;
}

void fragment() {
	vec4 t = texture(TEXTURE, UV) * ton;
	COLOR = vec4(pa_marken(t.rgb, ruta), t.a);
}
