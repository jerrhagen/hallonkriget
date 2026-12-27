// Skuggan över det som ingen av de egna ser just nu (View/Unseen.cs): en tunn grå lavering ovanpå det målade, så att marken, stigarna och
// husen under den går att läsa. Var den slutar ska synas i alla ljus och aldrig gå att ta för skuggan av ett moln: därför har den en
// skarp kant. tools/siktkant.py mäter det. Tonen följer dygnet: på natten är den mörkare än marken, annars hade den lyst upp den.
shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;

#include "dygn.gdshaderinc"

uniform sampler2D osett : repeat_disable, filter_linear; // en bildpunkt per ruta: 0 syns, 1 syns inte
uniform sampler2D brus : repeat_enable, filter_linear_mipmap;
uniform vec2 karta = vec2(64.0); // kartans bredd och höjd i rutor
uniform float malat = 2.0;       // så långt utanför kartan är marken målad, i rutor

uniform float styrka = 0.5;      // hur mycket laveringen täcker (shade_percent i data/sikt.json). Strecket i kanten är detsamma
uniform float punkter = 1.0;     // skärmens punkter per enhet i gränssnittet: kanten är lika bred på en telefon

varying vec2 ruta;

void vertex() {
	ruta = UV;
}

// Jämnt utsmetat över ett par rutor, så att rutornas trappsteg inte syns: fyra uppslag i stället för sexton.
float mjukt(vec2 p) {
	p -= 0.5;
	vec2 i = floor(p), f = p - i;
	vec2 a = (1.0 - f) * (1.0 - f) * (1.0 - f) / 6.0, d = f * f * f / 6.0;
	vec2 b = 2.0 / 3.0 - 0.5 * f * f * (2.0 - f), c = 1.0 - a - b - d;
	vec2 s0 = a + b, s1 = c + d;
	vec2 t0 = (i + 0.5 - 1.0 + b / s0) / karta, t1 = (i + 0.5 + 1.0 + d / s1) / karta;
	return mix(mix(textureLod(osett, vec2(t0.x, t0.y), 0.0).r, textureLod(osett, vec2(t1.x, t0.y), 0.0).r, s1.x),
		mix(textureLod(osett, vec2(t0.x, t1.y), 0.0).r, textureLod(osett, vec2(t1.x, t1.y), 0.0).r, s1.x), s1.y);
}

void fragment() {
	vec2 grovt = textureLod(brus, ruta * 0.07, 0.0).rg - 0.5;
	// Hur långt det är in från kanten, i rutor. Utsmetningen lutar ungefär så mycket där. Lutningen mäts inte i bilden: på nära håll är
	// skillnaden från punkt till punkt mindre än texturens steg, och då blir kanten hackig.
	float in_ = (mjukt(ruta + grovt * 0.6) - 0.5) / 0.65;
	float punkt = length(vec2(dFdx(ruta.x), dFdy(ruta.y))) * 0.7071 * punkter;
	float over = smoothstep(-0.5, 0.5, in_ / max(0.03, 1.2 * punkt));
	// Pigmentet samlas i laveringens kant, som när akvarellen torkar: ett smalt streck, och ett svagt band innanför. Varken molnens
	// skuggor eller markens egna fläckar har en sådan kant, och den ligger stilla när de driver.
	float bredd = max(0.05, 1.7 * punkt) * (1.0 + 1.2 * grovt.x);
	float kant = min(1.0, 1.0 - smoothstep(0.6 * bredd, 1.4 * bredd, in_) + 0.22 * (1.0 - smoothstep(0.0, 0.8, in_)));
	// Utanför det målade ligger papperet, och det ska vara orört
	vec2 ut = max(max(-ruta, ruta - karta), 0.0);
	float inne = 1.0 - smoothstep(malat - 1.2, malat - 0.2, max(ut.x, ut.y) + grovt.x);
	// Tonen är blek och tar mest färgen, inte ljuset: ett moln gör tvärtom. Den är grå och inte blå, annars ser skuggan ut som en sjö med en
	// strand, och kanten är nästan jämn av samma skäl: det är bågen runt den som ser.
	vec3 ton = mix(vec3(0.47, 0.47, 0.49), vec3(0.15, 0.18, 0.23), dag_mark.a);
	vec3 pigment = mix(vec3(0.20, 0.20, 0.24), vec3(0.05, 0.07, 0.11), dag_mark.a);
	float tackt = mix(max(0.0, styrka + 0.06 * grovt.y), 0.62, kant) * over;
	COLOR = vec4(mix(ton, pigment, 0.7 * kant), 1.0) * tackt * inne;
}
