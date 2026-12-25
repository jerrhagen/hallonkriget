// Träd och buskar i vinden. Med SKISS kan färgen lyftas bort, så att bara tuschen blir kvar.
#include "vind.gdshaderinc"
#include "dygn.gdshaderinc"

uniform float bojer = 0.05;  // så många pixlar i sidled per pixel höjd, i full vind
uniform float takt = 2.2;    // hur fort saken gungar för egen del
uniform float lov = 0.0;     // lövens eget sus, i bildpunkter

varying float upp;
varying vec4 ton;
varying float moln;
varying float vid;
varying vec3 bojd; // hur långt trädet lutar i den här punkten, hur långt hörnet flyttades och hur mycket det blåser

void vertex() {
	ton = COLOR;
	vec2 fot = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xy;
	upp = max(0.0, -VERTEX.y);
	moln = moln_i(fot);
	vid = VERTEX.x / 120.0;
	// Stammen står och kronan rör sig. Bilden har bara fyra hörn, så skillnaden mellan dem rättas i fragment().
	float g = gung(fot, takt) * bojer;
	bojd = vec3(g, krona(upp) * g, vind(fot));
	VERTEX.x += bojd.y;
	VERTEX.y += bojd.y * g * 0.5;
}

void fragment() {
	vec2 uv = UV;
	vec2 px = uv / TEXTURE_PIXEL_SIZE;
	uv.x -= (krona(upp) * bojd.x - bojd.y) * TEXTURE_PIXEL_SIZE.x;
	float v = lov * smoothstep(20.0, 160.0, upp) * (0.12 + 1.15 * bojd.z);
	uv += vec2(sin(px.y * 0.11 + vind_tid * 4.1), sin(px.x * 0.13 + vind_tid * 3.3)) * v * TEXTURE_PIXEL_SIZE;
	vec4 col = texture(TEXTURE, uv);
#ifdef SKISS
	// Någon står bakom (Undergrowth.cs byter till vaxt_skiss och sätter alfa): bara tuschen är kvar, konturen och de mörkaste strecken
	float omalad = 1.0 - ton.a;
	if (omalad > 0.0) {
		vec2 ut = 3.0 * TEXTURE_PIXEL_SIZE;
		float runt = min(min(texture(TEXTURE, uv + vec2(ut.x, 0.0)).a, texture(TEXTURE, uv - vec2(ut.x, 0.0)).a),
			min(texture(TEXTURE, uv + vec2(0.0, ut.y)).a, texture(TEXTURE, uv - vec2(0.0, ut.y)).a));
		float kontur = clamp((col.a - runt) * 1.6, 0.0, 1.0);
		float streck = (1.0 - smoothstep(0.10, 0.24, dot(col.rgb, vec3(0.30, 0.59, 0.11)))) * col.a * 0.55;
		float tusch = max(kontur, streck);
		vec4 skiss = vec4(mix(col.rgb, vec3(0.17, 0.13, 0.10), tusch), max(col.a * 0.16, tusch * 0.8));
		col = mix(col, skiss, omalad);
	}
#endif
	COLOR = vec4(ton.rgb, 1.0) * col;
	COLOR.rgb = staende(COLOR.rgb, vid, upp * 0.5, moln);
#ifndef SKISS
	COLOR.a *= ton.a;
#endif
}
