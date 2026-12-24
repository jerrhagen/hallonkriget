// Träd, säd, vass och gräs som står på sin fot i nodens origo: ju högre upp, desto mer rör de sig.
shader_type canvas_item;
render_mode unshaded;

#include "vind.gdshaderinc"
#include "dygn.gdshaderinc"

uniform float bojer = 0.05;  // så många pixlar i sidled per pixel höjd, i full vind
uniform float takt = 2.2;    // hur fort saken gungar för egen del

varying vec4 ton;
varying float moln;
varying vec2 har;

void vertex() {
	vec2 fot = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xy;
	float upp = max(0.0, -VERTEX.y);
	ton = COLOR;
	moln = moln_i(fot);
	har = VERTEX;
	float g = gung(fot, takt) * bojer;
	VERTEX.x += upp * g;
	VERTEX.y += upp * g * g * 0.5;
}

void fragment() {
	COLOR = texture(TEXTURE, UV) * ton;
	COLOR.rgb = staende(COLOR.rgb, har.x / 120.0, max(0.0, -har.y) * 0.5, moln);
}
