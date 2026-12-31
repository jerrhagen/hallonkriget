// Dygnets ljus, lika för alla skuggare. Talen sätts av Daylight.cs när klockan går, och kast är ljuskartan
// (LightMap.cs): en bild av marken uppifrån, i rutor, med det som faller på den.
//
// Marken, växterna, husen och folket får var sin ton och inte en gemensam hinna: folket behåller nästan sin färg
// också på natten, och det är därför de syns.
global uniform vec4 dag_mark;    // rgb vad ljuset gör med markens färg, a hur mörkt det är (0 dag, 1 natt)
global uniform vec4 dag_mark2;   // rgb samma i de andra fläckarna: två laveringar som flyter ihop, a hur det regnar
global uniform vec4 dag_sak;     // rgb hus, träd och annat som står på marken, a hur blött det är
global uniform vec4 dag_folk;    // rgb folk, husdjur, vimplar och det som flyger, a hur mycket de lyfts mot en mörk mark
global uniform vec4 dag_sol;     // xyz riktningen mot ljuset (x höger, y nedåt på kartan, z upp), w hur skarpa skuggorna är
global uniform vec4 dag_skugga;  // rgb vad skuggan gör med färgen, a hur mycket moln
global uniform vec4 dag_himmel;  // rgb himlens färg i vattnet och diset, a hur mycket dis
global uniform vec4 dag_lampa;   // rgb färgen där en lampa lyser, a hur starkt lamporna lyser
global uniform float dag_blixt;  // en blixt just nu (Storm.cs), 0 till 1: molnen skymmer inget då
global uniform vec4 kastkarta;   // ljuskartans övre vänstra hörn i rutor, och ett genom hur många rutor den är bred och hög
// Så stor del av en slagskugga är ett molns skugga, lika på marken, det som ligger på den och det som står där.
const float MOLNSKUGGA = 0.32;

global uniform sampler2D kast : repeat_disable, filter_linear; // r slagskugga, g lampsken, b molnskugga, a dis

vec4 kast_i(vec2 ruta) {
	return textureLod(kast, (ruta - kastkarta.xy) * kastkarta.zw, 0.0) * vec4(1.0, 1.0, 1.0 - dag_blixt, 1.0);
}

// I skymningen går färgerna ur det gröna och det drar åt blått, som ögat ser det. Folket behåller sina.
vec3 skumt(vec3 col, float hur) {
	return mix(col, dot(col, vec3(0.30, 0.56, 0.14)) * vec3(0.77, 0.98, 1.27), dag_mark.a * hur);
}

// Den sida av något stående som vetter mot solen är varm, den andra sval. vid går från -1 i dess vänstra kant till 1 i den högra.
vec3 solsida(float vid) {
	float mot = clamp(vid * dag_sol.x + dag_sol.y * 0.35, -1.0, 1.0) * dag_sol.w;
	return mix(vec3(1.0), mot > 0.0 ? vec3(1.09, 1.04, 0.93) : vec3(0.83, 0.88, 0.99), abs(mot));
}

// Något som står på marken: ton efter klockan, solsidan, molnet som drar över och diset kring foten. fot är var det står i
// världen, vid som i solsida, och upp hur högt över foten punkten sitter, i världspixlar.
vec3 staende(vec3 col, float vid, float upp, float moln) {
	vec3 ton = dag_sak.rgb * mix(solsida(vid), vec3(1.0), 0.75 * moln);
	// När solen står lågt når den bara topparna
	float lagt = dag_sol.w * (1.0 - smoothstep(0.52, 0.75, dag_sol.z));
	ton *= mix(vec3(1.0), mix(vec3(0.90, 0.92, 1.0), vec3(1.07, 1.03, 0.95), smoothstep(10.0, 130.0, upp)), lagt);
	ton *= mix(vec3(1.0), dag_skugga.rgb, moln * MOLNSKUGGA * dag_sol.w) * (1.0 - 0.10 * dag_sak.a);
	col = skumt(col, 0.30) * ton;
	return mix(col, dag_himmel.rgb * mix(vec3(1.0), ton, 0.5), dag_himmel.a * 0.34 * (1.0 - smoothstep(0.0, 70.0, upp)));
}

// Molnets skugga där något står. fot är lyft efter marken, men molnen är stora.
float moln_i(vec2 fot) {
	return kast_i(fot / 128.0).b;
}

// Något litet som ligger eller växer på marken: samma skugga, moln, lampsken och ton som marken under det.
// k är ljuskartan där (kast_i, eller kast_mjukt för det som är stort).
vec3 pa_marken_i(vec3 col, vec4 k) {
	float skugga = max(smoothstep(0.3, 0.7, k.r) * min(1.0, dag_sol.w * 1.1) * 0.9, k.b * MOLNSKUGGA * dag_sol.w);
	col *= mix(vec3(1.0), dag_skugga.rgb, skugga);
	vec3 ton = (dag_mark.rgb + dag_mark2.rgb) * 0.5;
	// Det som är grått eller vitt på dagen är det om natten också. Annars lyste stenar och prästkragar klarblå.
	float gratt = (1.0 - smoothstep(0.08, 0.26, max(col.r, max(col.g, col.b)) - min(col.r, min(col.g, col.b)))) * dag_mark.a;
	ton = mix(ton, dot(ton, vec3(0.30, 0.56, 0.14)) * vec3(0.93, 0.97, 1.03), gratt * 0.75);
	ton = mix(ton, dag_lampa.rgb, clamp(k.g, 0.0, 1.0) * dag_lampa.a * 0.8);
	return skumt(col, 0.42 * (1.0 - 0.6 * gratt)) * ton * (1.0 - 0.14 * dag_sak.a);
}

vec3 pa_marken(vec3 col, vec2 ruta) {
	return pa_marken_i(col, kast_i(ruta));
}

// Ljuskartan med mjuk kant, för en stor yta: en damm eller en gårdsplan. På långt håll är kartan grov, och utan det här får slagskuggan
// en kant som en trappa.
vec4 kast_mjukt(vec2 ruta) {
	vec2 steg = 1.0 / (vec2(textureSize(kast, 0)) * kastkarta.zw);
	ruta += steg * 0.9 * vec2(sin(ruta.y * 23.0 + ruta.x * 9.0), sin(ruta.x * 19.0 - ruta.y * 7.0)); // penselns darr, som på marken
	vec4 nara = kast_i(ruta + steg * vec2(0.8, 0.8)) + kast_i(ruta + steg * vec2(-0.8, 0.8)) + kast_i(ruta + steg * vec2(0.8, -0.8)) + kast_i(ruta - steg * vec2(0.8, 0.8));
	vec4 runt = kast_i(ruta + vec2(steg.x * 2.0, 0.0)) + kast_i(ruta - vec2(steg.x * 2.0, 0.0)) + kast_i(ruta + vec2(0.0, steg.y * 2.0)) + kast_i(ruta - vec2(0.0, steg.y * 2.0));
	return (kast_i(ruta) + nara + runt * 0.5) / 7.0;
}

// Den nötta jorden framför en dörr är halvgenomskinlig och slutar tvärt i husbildens underkant, som ett rakt streck över stigen.
// Här tonas den ut i en ojämn kant. x och kvar är världspixlar i bilden: från vänster, och upp från underkanten.
float dorrjord(float alfa, float x, float kvar) {
	float tunn = smoothstep(2.0, 24.0, kvar + 4.0 * sin(x * 0.19) + 3.0 * sin(x * 0.47 + 1.3));
	return alfa * mix(tunn, 1.0, smoothstep(0.60, 0.80, alfa));
}
