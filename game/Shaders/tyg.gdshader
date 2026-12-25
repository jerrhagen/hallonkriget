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
	float sida = clamp(vind_nu.x * 6.0, -1.0, 1.0); // åt vilket håll det blåser (Wind.Side)
	ljus = 1.0;
	if (slag == 0) {
		float ner = max(0.0, VERTEX.y) / storlek.y;
		float vag = sin(VERTEX.x * 0.07 * sida - vind_tid * 3.4 + har.x) * (0.05 + 0.95 * v);
		VERTEX.x += styrka * ner * (v * vind_nu.x * 26.0 + vag * 3.8);
		VERTEX.y += styrka * ner * (vag * 2.8 - v * v * 9.0);
		ljus = 1.0 - 0.10 * vag * ner;
	} else if (slag == 1) {
		// Är det stilla hänger flaggan längs stången, i en by står den rakt ut och slår. Den svänger runt stången när vinden vänder.
		// Farten i vågen får inte bero på vinden: gånger en klocka som har gått länge blev det ett ryck i varje by.
		float ut = VERTEX.x / storlek.x;
		float spand = smoothstep(0.08, 0.58, v);
		float hang = mix(1.10, 0.05, spand);
		float lugn = ut * 7.0 - vind_tid * 3.0 + har.x, slar = ut * 8.5 - vind_tid * 8.0 + har.x;
		float vag = mix(sin(lugn), sin(slar), spand) * ut;
		VERTEX.x *= cos(hang) * sida * (1.0 - 0.03 * abs(vag));
		VERTEX.y += storlek.x * (ut * sin(hang) + vag * mix(0.012, 0.085, spand) * styrka);
		ljus = 1.0 - mix(0.09 * cos(lugn), 0.20 * cos(slar), spand) * smoothstep(0.0, 0.3, ut);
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
