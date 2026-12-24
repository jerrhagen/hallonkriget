// Tuvor, blommor och strån som ligger i markens bitar (GroundView): många i samma nät. Hörnets färg säger hur mycket det
// rör sig (rött, noll vid foten) och hur långt det är lyft från sin plats på marken (grönt, i 255:e världspixlar).
shader_type canvas_item;
render_mode unshaded;

#include "vind.gdshaderinc"
#include "dygn.gdshaderinc"

varying vec2 ruta;

void vertex() {
	ruta = vec2(VERTEX.x, VERTEX.y + COLOR.g * 255.0) / 128.0;
	if (COLOR.r > 0.0) VERTEX.x += COLOR.r * 14.0 * gung(VERTEX, 2.9);
	COLOR = vec4(1.0);
}

void fragment() {
	COLOR = texture(TEXTURE, UV);
	COLOR.rgb = pa_marken(COLOR.rgb, ruta);
}
