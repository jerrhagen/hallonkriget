// Tuvor, blommor och strån som ligger i markens bitar (GroundView): många i samma nät. Hur mycket ett hörn
// rör sig står i hörnets färg (röd), noll vid foten.
shader_type canvas_item;
render_mode unshaded;

#include "vind.gdshaderinc"

void vertex() {
	if (COLOR.r > 0.0) VERTEX.x += COLOR.r * 14.0 * gung(VERTEX, 2.9);
	COLOR = vec4(1.0);
}

void fragment() {
	COLOR = texture(TEXTURE, UV);
}
