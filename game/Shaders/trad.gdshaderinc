// Det som rör sig inne i ett träd när det blåser, utöver att det gungar i ett stycke (trad() i vind.gdshaderinc). Delas av träden på
// kartan (vaxt_lov) och skogen utanför den (skogsvagg). Ett lövträd rör sig i klungor, och bladen vänder den ljusa undersidan
// upp där byn går igenom kronan. En gran och en tall har styva grenar som gungar upp och ner, mest längst ut.
// p är punkten i trädet i 2x-pixlar, räknat från foten: x åt höger och y uppåt. b är byn (0 till 1), barr 1 för ett barrträd.

const float STYV = 0.62; // så mycket av ett lövträds gungning gör ett barrträd

// Hur långt bilden förskjuts i punkten, i 2x-pixlar.
vec2 i_kronan(vec2 p, float b, float barr, float fas) {
	float a = b * smoothstep(20.0, 170.0, p.y);
	vec2 sus = vec2(sin(p.y * 0.11 + vind_tid * 4.1), sin(p.x * 0.13 + vind_tid * 3.3)) * (0.08 + 1.1 * a) * (1.0 - 0.6 * barr);
	if (vind_by.y < 0.5) return sus;
	if (barr > 0.5) return sus + vec2(0.0, abs(p.x) * 0.055 * a * sin(vind_tid * 1.6 - p.y * 0.017 + fas + (p.x < 0.0 ? 0.0 : 0.9)));
	return sus + vec2(sin(p.y * 0.031 + p.x * 0.021 - vind_tid * 2.1 + fas), 0.6 * sin(p.x * 0.039 - p.y * 0.017 + vind_tid * 1.7 + fas * 1.7)) * 5.5 * a;
}

// Bladen som vänder sig: hur mycket ljusare det blir. Stammen och barren gör det inte.
float vander(vec2 p, vec3 col, float b, float barr, float fas) {
	if (vind_by.y < 0.5 || barr > 0.5) return 1.0;
	float v = sin(p.x * 0.085 + p.y * 0.04 - vind_tid * 4.3 + fas) * sin(p.y * 0.10 - p.x * 0.045 - vind_tid * 2.9);
	return 1.0 + 0.24 * b * smoothstep(0.10, 0.70, v) * smoothstep(0.02, 0.14, col.g - col.b);
}
