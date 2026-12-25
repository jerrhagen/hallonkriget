// Skogen utanför kartan (ForestWall.cs): många träd i samma nät. Närmast kartan är de målade. Längre ut har målaren inte
// kommit än och bara tuschen finns, och till sist är det tomt papper.
// Hörnets färg: rött är hur många världspixlar hörnet sitter över foten (av 256), grönt hur omålat trädet är, blått hur
// varm tonen är och alfa hur mycket som syns.
shader_type canvas_item;
render_mode unshaded;

#include "vind.gdshaderinc"
#include "dygn.gdshaderinc"

uniform float bojer = 0.05;
uniform float takt = 1.7;

varying vec4 hur;
varying float moln;
varying vec2 bojd; // som i vaxt_lov.gdshaderinc

void vertex() {
	hur = COLOR;
	float upp = COLOR.r * 256.0;
	// Höjden är i världspixlar här, och krona() räknar i halva
	float g = gung(VERTEX + vec2(0.0, upp), takt) * bojer;
	bojd = vec2(g, krona(upp * 2.0) * g);
	VERTEX.x += bojd.y * 0.5;
	moln = moln_i(VERTEX + vec2(0.0, upp));
	COLOR = vec4(1.0);
}

void fragment() {
	vec2 uv = UV - vec2((krona(hur.r * 512.0) * bojd.x - bojd.y) * TEXTURE_PIXEL_SIZE.x, 0.0);
	vec4 col = texture(TEXTURE, uv);
	// Skärmpunktens storlek i arket, för uppslagen inne i villkoret: där vet grafikkortet inte hur stor en skärmpunkt är
	vec2 d = max(abs(dFdx(UV)), abs(dFdy(UV))) / TEXTURE_PIXEL_SIZE;
	float niva = log2(max(max(d.x, d.y), 0.0001));
	// Två tredjedelar av varje träds ruta är tom, och träden står många djupt
	if (col.a < 0.004) discard;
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
