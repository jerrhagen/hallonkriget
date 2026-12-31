// Marken ur en mindre bild av sig själv (View/GroundCopy.cs): ett enda prov i stället för hela mark.gdshader i varje punkt.
shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;

uniform sampler2D bild : repeat_disable, filter_linear;
uniform vec4 lage = vec4(1.0, 1.0, 0.0, 0.0); // xy från världens mått till bilden, zw dess hörn

varying vec2 plats;

void vertex() {
	plats = VERTEX * lage.xy + lage.zw;
}

void fragment() {
	COLOR = texture(bild, plats);
}
