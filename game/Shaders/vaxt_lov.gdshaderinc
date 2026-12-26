// Träd och buskar i vinden. Med SKISS kan färgen lyftas bort, så att bara tuschen blir kvar.
#include "vind.gdshaderinc"
#include "trad.gdshaderinc"
#include "dygn.gdshaderinc"

uniform float bojer = 0.05;  // så många pixlar i sidled per pixel höjd, i full vind
uniform float takt = 2.2;    // hur fort saken gungar för egen del
uniform float lov = 1.0;     // hur mycket löven och grenarna rör sig för egen del, mot en björk

varying vec2 har;
varying vec4 ton;
varying float moln;
varying flat vec4 rorelse; // hur långt trädet lutar, hur mycket av byn som är här, om det är ett barrträd, och dess egen takt
varying float flyttat;     // hur långt hörnet flyttades

void vertex() {
	ton = COLOR;
	// Ett barrträds ton har alfa två (TerrainArt.Stand), så att det kan ritas i samma svep som löven intill
#ifdef SKISS
	float barr = barrtrad;
	ton.a /= 1.0 + barr;
#else
	float barr = step(1.5, ton.a);
	ton.a -= barr;
#endif
	vec2 fot = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xy;
	har = vec2(VERTEX.x, -VERTEX.y);
	moln = moln_i(fot);
	// Stammen står och kronan rör sig. Bilden har bara fyra hörn, så skillnaden mellan dem rättas i fragment().
	float g = trad(fot, takt * (1.0 - 0.25 * barr)) * bojer * mix(1.0, STYV, barr);
	rorelse = vec4(g, (0.22 * vind_nu.z + 0.78 * bolja(fot)) * lov, barr, fot.x * 0.043 + fot.y * 0.071);
	flyttat = krona(har.y) * g;
	VERTEX.x += flyttat;
	VERTEX.y += abs(flyttat * g) * 0.5;
}

void fragment() {
	vec2 i_tradet = har - vec2(krona(har.y) * rorelse.x - flyttat, 0.0);
	vec2 flytt = i_kronan(i_tradet, rorelse.y, rorelse.z, rorelse.w);
	vec2 uv = UV + vec2(i_tradet.x - har.x + flytt.x, flytt.y) * TEXTURE_PIXEL_SIZE;
	vec4 col = texture(TEXTURE, uv);
	col.rgb *= vander(i_tradet, col.rgb, rorelse.y, rorelse.z, rorelse.w);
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
	COLOR.rgb = staende(COLOR.rgb, har.x / 120.0, har.y * 0.5, moln);
#ifndef SKISS
	COLOR.a *= ton.a;
#endif
}
