// Tyg och annat mjukt som sitter fast i en kant: flaggan i sin stång, tvätten i linan, nätet mellan störarna.
// Delen är ett finmaskigt nät (HousePart), så att hörnen kan flyttas var för sig.
shader_type canvas_item;
render_mode unshaded;

#include "vind.gdshaderinc"
#include "dygn.gdshaderinc"
#include "bakom.gdshaderinc"

uniform int slag = 0;       // 0 hänger i överkanten, 1 flagga i en stång, 2 står på sin fot
uniform vec2 storlek = vec2(64.0);
uniform float styrka = 1.0;

varying float ljus;
varying vec4 ton;
varying vec2 plats;

void vertex() {
	ton = COLOR;
	vec2 har = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xy;
	float v = vind(har);
	ljus = 1.0;
	if (slag == 0) {
		float ner = max(0.0, VERTEX.y) / storlek.y;
		float vag = sin(VERTEX.x * 0.07 - vind_tid * 3.4 + har.x) * (0.25 + 0.75 * v);
		VERTEX.x += styrka * ner * (v * 9.0 + vag * 2.5);
		VERTEX.y += styrka * ner * (vag * 2.2 - v * v * 4.0);
		ljus = 1.0 - 0.10 * vag * ner;
	} else if (slag == 1) {
		// I svag vind hänger flaggan, i en by står den rakt ut och slår
		float ut = VERTEX.x / storlek.x;
		float spand = smoothstep(0.15, 0.75, v);
		float vag = sin(ut * 8.5 - vind_tid * (5.0 + 3.0 * spand) + har.x) * ut;
		VERTEX.x *= mix(0.72, 0.97, spand) - 0.03 * abs(vag);
		VERTEX.y += storlek.x * (1.0 - spand) * 0.62 * ut * ut + vag * storlek.x * mix(0.05, 0.085, spand) * styrka;
		ljus = 1.0 - 0.20 * cos(ut * 8.5 - vind_tid * (5.0 + 3.0 * spand) + har.x) * smoothstep(0.0, 0.3, ut);
	} else {
		float upp = max(0.0, -VERTEX.y);
		float g = gung(har, 2.0) * styrka;
		VERTEX.x += upp * g * 0.075 + sin(VERTEX.y * 0.06 + vind_tid * 2.6) * upp * 0.012 * v;
	}
	plats = bakom_plats(VERTEX);
}

void fragment() {
	COLOR = ton * texture(TEXTURE, UV);
	COLOR.rgb *= ljus * dag_sak.rgb;
	COLOR.a *= bakom_syns(plats);
}
