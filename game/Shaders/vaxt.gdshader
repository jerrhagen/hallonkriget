// Träd, säd, vass och gräs som står på sin fot i nodens origo: ju högre upp, desto mer rör de sig.
shader_type canvas_item;
render_mode unshaded;

#include "vind.gdshaderinc"

uniform float bojer = 0.05;  // så många pixlar i sidled per pixel höjd, i full vind
uniform float takt = 2.2;    // hur fort saken gungar för egen del
uniform float lov = 0.0;     // lövens eget sus, i bildpunkter

varying float upp;
varying vec4 ton;

void vertex() {
	ton = COLOR;
	vec2 fot = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xy;
	upp = max(0.0, -VERTEX.y);
	float g = gung(fot, takt) * bojer;
	VERTEX.x += upp * g;
	VERTEX.y += upp * g * g * 0.5;
}

void fragment() {
	vec2 uv = UV;
	if (lov > 0.0) {
		vec2 px = uv / TEXTURE_PIXEL_SIZE;
		float v = lov * smoothstep(20.0, 160.0, upp);
		uv += vec2(sin(px.y * 0.11 + vind_tid * 4.1), sin(px.x * 0.13 + vind_tid * 3.3)) * v * TEXTURE_PIXEL_SIZE;
	}
	COLOR = ton * texture(TEXTURE, uv);
}
