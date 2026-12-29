// Slagskuggan av allt som står för sig: träd, buskar, stenblock, folk och djur. Alla är samma fyrkant (MultiMesh), utlagd från
// foten åt det håll solen inte står. Trädet lånar sin egen bild som schablon. Folket är för smått för det: en kropp, ett
// huvud och ben som går.
// Bildens färg är bredd och höjd i världspixlar, slag och steg. Ett träd har slag 0, och upp mot 0,49 medan det bleknar bort (FallingTree). Det egna talet är schablonens plats i arket. Ett träds steg är hur
// mycket det böjer sig i vinden, under noll för ett barrträd: skuggan gungar med trädet.
shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;

#include "vind.gdshaderinc"
#include "trad.gdshaderinc"

uniform vec2 langd;
uniform float takt = 1.35; // som träden

varying flat vec4 plats;
varying flat vec2 slag;

void vertex() {
	plats = INSTANCE_CUSTOM;
	slag = COLOR.ba;
	vec2 bort = length(langd) > 0.001 ? normalize(langd) : vec2(0.0, -1.0);
	vec2 bred = vec2(-bort.y, bort.x) * COLOR.r;
	vec2 fot = vec2(0.0);
	if (slag.x > 1.5 && slag.x < 3.5) {
		// Ett djur, en maskin och ett stenblock är bredare än djupa. Annars stack halva skuggan ut nedanför dem när solen
		// stod i sidan, och de såg ut att sväva.
		bred.y *= 0.42;
		fot.y = -COLOR.r * (slag.x > 2.5 ? 0.16 : 0.06);
	}
	VERTEX = fot + bred * (UV.x - 0.5) + langd * COLOR.g * (1.0 - UV.y);
	if (slag.x < 0.5 && slag.y != 0.0) {
		vec2 star = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xy;
		VERTEX.x += (1.0 - UV.y) * krona(COLOR.g * 2.0) * 0.5 * abs(slag.y) * trad(star, takt * (slag.y < 0.0 ? 0.75 : 1.0));
	}
}

float kapsel(vec2 p, vec2 a, vec2 b, float ra, float rb) {
	vec2 ab = b - a;
	float t = clamp(dot(p - a, ab) / dot(ab, ab), 0.0, 1.0);
	return length(p - a - ab * t) - mix(ra, rb, t);
}

void fragment() {
	float a;
	if (slag.x < 0.5) {
		a = texture(TEXTURE, plats.xy + UV * plats.zw).a * (1.0 - slag.x / 0.49);
	} else {
		vec2 p = vec2(UV.x - 0.5, 1.0 - UV.y);
		float d;
		if (slag.x < 1.5) {
			// Folk: ben, kropp och huvud, i en ruta som är hälften så bred som den är hög
			p.x *= 0.5;
			float steg = sin(slag.y * 6.2832) * 0.085;
			d = min(kapsel(p, vec2(steg, 0.02), vec2(0.0, 0.42), 0.032, 0.05), kapsel(p, vec2(-steg, 0.02), vec2(0.0, 0.42), 0.032, 0.05));
			d = min(d, kapsel(p, vec2(0.0, 0.40), vec2(0.0, 0.66), 0.105, 0.085));
			d = min(d, kapsel(p, vec2(0.0, 0.84), vec2(0.0, 0.90), 0.082, 0.082));
		} else if (slag.x > 2.5) {
			// Stenblock och högar: en puckel
			d = slag.x < 3.5 ? length(vec2(p.x, p.y * 0.5)) - 0.46 : 1.0;
			if (slag.x > 3.5) {
				// Ett lövträd: stam och krona
				d = min(kapsel(p, vec2(0.0), vec2(0.0, 0.5), 0.04, 0.05), length((p - vec2(0.0, 0.68)) * vec2(1.0, 1.35)) - 0.43);
			}
		} else {
			// Djur och maskiner: en låg, bred kropp på fyra ben
			d = kapsel(p, vec2(-0.24, 0.62), vec2(0.24, 0.62), 0.24, 0.24);
			float steg = sin(slag.y * 6.2832) * 0.05;
			d = min(d, min(kapsel(p, vec2(-0.30 + steg, 0.0), vec2(-0.28, 0.5), 0.05, 0.07), kapsel(p, vec2(0.30 - steg, 0.0), vec2(0.28, 0.5), 0.05, 0.07)));
		}
		a = 1.0 - smoothstep(-0.012, 0.012, d);
	}
	COLOR = vec4(a, 0.0, 0.0, 0.0);
}
