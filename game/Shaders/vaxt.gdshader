// Träd, säd, vass och gräs som står på sin fot i nodens origo: ju högre upp, desto mer rör de sig.
shader_type canvas_item;
render_mode unshaded;

#include "vind.gdshaderinc"
#include "dygn.gdshaderinc"

uniform float bojer = 0.05;  // så många pixlar i sidled per pixel höjd, i full vind
uniform float takt = 2.2;    // hur fort saken gungar för egen del
uniform float glans = 0.0;   // hur mycket ljusare det blir där vågen lägger stråna (säd och gräs)

varying vec4 ton;
varying float moln;
varying vec2 har;
varying vec2 vagen; // hur stark vågen är här, och krusningens läge

void vertex() {
	vec2 fot = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xy;
	float upp = max(0.0, -VERTEX.y);
	ton = COLOR;
	moln = moln_i(fot);
	har = VERTEX;
	// Vågen räknas i varje hörn, så att den går rakt igenom från det ena bandet i åkern till nästa
	vec2 vid = vec2(fot.x + VERTEX.x * MODEL_MATRIX[0].x, fot.y);
	vagen = vec2(0.12 * vind_nu.z + 0.88 * bolja(vid), krusning(vid));
	float g = stra(vid, takt) * bojer;
	VERTEX.x += upp * g;
	VERTEX.y += upp * (g * g * 0.5 + abs(g) * vind_nu.y * 0.25);
}

void fragment() {
	COLOR = texture(TEXTURE, UV) * ton;
	if (glans > 0.0) {
		// Där vågen går fram vänder stråna den blanka sidan upp, och bakom den är det en skugga
		float vag = sin(vagen.y - 0.5);
		COLOR.rgb *= 1.0 + glans * vagen.x * (vag > 0.0 ? vag : 0.55 * vag) * smoothstep(0.0, 60.0, -har.y);
	}
	COLOR.rgb = staende(COLOR.rgb, har.x / 120.0, max(0.0, -har.y) * 0.5, moln);
}
