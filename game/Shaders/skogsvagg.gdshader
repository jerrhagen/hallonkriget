// Skogen utanför kartan (ForestWall.cs): många träd i samma nät. Närmast kartan är de målade. Längre ut har målaren inte
// kommit än och bara tuschen finns, och till sist är det tomt papper.
// Hörnets färg: rött är hur många världspixlar hörnet sitter över foten (av 256), grönt hur omålat trädet är, blått hur
// varm tonen är och alfa hur mycket som syns. CUSTOM0 är var hörnet sitter i trädet, i 2x-pixlar från foten (x åt höger, y uppåt), hur
// stort trädet är i världspixlar per sådan, och 1 om det är ett barrträd.
shader_type canvas_item;
render_mode unshaded;

#include "vind.gdshaderinc"
#include "trad.gdshaderinc"
#include "dygn.gdshaderinc"

uniform float bojer = 0.15; // som träden på kartan (Wind.PlantMaterial)
uniform float takt = 1.35;

varying vec4 hur;
varying float moln;
varying vec2 har;
varying flat vec4 rorelse; // som i vaxt_lov.gdshaderinc
varying float flyttat;

void vertex() {
	hur = COLOR;
	har = CUSTOM0.xy;
	float barr = CUSTOM0.w;
	vec2 fot = VERTEX + vec2(-CUSTOM0.x, CUSTOM0.y) * CUSTOM0.z;
	float g = trad(fot, takt * (1.0 - 0.25 * barr)) * bojer * mix(1.0, STYV, barr);
	rorelse = vec4(g, 0.22 * vind_nu.z + 0.78 * bolja(fot), barr, fot.x * 0.043 + fot.y * 0.071);
	flyttat = krona(har.y) * g;
	VERTEX.x += flyttat * CUSTOM0.z;
	moln = moln_i(fot);
	COLOR = vec4(1.0);
}

void fragment() {
	vec2 i_tradet = har - vec2(krona(har.y) * rorelse.x - flyttat, 0.0);
	vec2 flytt = i_kronan(i_tradet, rorelse.y, rorelse.z, rorelse.w);
	vec2 uv = UV + vec2(i_tradet.x - har.x + flytt.x, flytt.y) * TEXTURE_PIXEL_SIZE;
	vec4 col = texture(TEXTURE, uv);
	// Skärmpunktens storlek i arket, för uppslagen inne i villkoret: där vet grafikkortet inte hur stor en skärmpunkt är
	vec2 d = max(abs(dFdx(UV)), abs(dFdy(UV))) / TEXTURE_PIXEL_SIZE;
	float niva = log2(max(max(d.x, d.y), 0.0001));
	// Två tredjedelar av varje träds ruta är tom, och träden står många djupt
	if (col.a < 0.004) discard;
	col.rgb *= vander(i_tradet, col.rgb, rorelse.y, rorelse.z, rorelse.w);
	col.rgb *= mix(vec3(0.80, 0.87, 0.92), vec3(1.16, 1.10, 0.93), hur.b);
	if (hur.g > 0.0) {
		// Samma tusch som när ett träd viker undan för någon (vaxt_lov.gdshaderinc): konturen och de mörkaste strecken
		vec2 ut = 3.0 * TEXTURE_PIXEL_SIZE;
		float runt = min(min(textureLod(TEXTURE, uv + vec2(ut.x, 0.0), niva).a, textureLod(TEXTURE, uv - vec2(ut.x, 0.0), niva).a),
			min(textureLod(TEXTURE, uv + vec2(0.0, ut.y), niva).a, textureLod(TEXTURE, uv - vec2(0.0, ut.y), niva).a));
		float kontur = clamp((col.a - runt) * 1.6, 0.0, 1.0);
		float streck = (1.0 - smoothstep(0.08, 0.20, dot(col.rgb, vec3(0.30, 0.59, 0.11)))) * col.a * 0.45;
		float tusch = max(kontur, streck);
		vec4 skiss = vec4(mix(mix(col.rgb, vec3(0.86, 0.85, 0.74), 0.70), vec3(0.20, 0.15, 0.11), tusch), max(col.a * 0.42, tusch * 0.80));
		col = mix(col, skiss, hur.g);
	}
	// Samma ljus som träden på kartan. Solsidan syns inte: hörnen vet inte var i trädet de är
	col.rgb = staende(col.rgb, 0.0, hur.r * 256.0, moln);
	col.a *= hur.a;
	COLOR = col;
}
