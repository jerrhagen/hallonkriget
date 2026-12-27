// Skuggan över det som ingen av de egna ser just nu (View/Unseen.cs): en tunn grå lavering ovanpå det målade, så att marken, stigarna och
// husen under den går att läsa. Den tar mest färgen och bara lite av ljuset, annars ser den ut som skuggan av ett moln. Tonen följer
// dygnet: på natten är den mörkare än marken, annars hade den lyst upp den.
shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;

#include "dygn.gdshaderinc"

uniform sampler2D osett : repeat_disable, filter_linear; // en bildpunkt per ruta: 0 syns, 1 syns inte
uniform sampler2D brus : repeat_enable, filter_linear_mipmap;
uniform vec2 karta = vec2(64.0); // kartans bredd och höjd i rutor
uniform float malat = 2.0;       // så långt utanför kartan är marken målad, i rutor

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
	float hur = mjukt(ruta + grovt * 1.6);
	float over = smoothstep(0.22, 0.78, hur);
	// Pigmentet samlas i laveringens kant
	float kant = smoothstep(0.22, 0.42, hur) * (1.0 - smoothstep(0.42, 0.85, hur));
	// Utanför det målade ligger papperet, och det ska vara orört
	vec2 ut = max(max(-ruta, ruta - karta), 0.0);
	float inne = 1.0 - smoothstep(malat - 1.2, malat - 0.2, max(ut.x, ut.y) + grovt.x);
	vec3 ton = mix(vec3(0.35, 0.37, 0.40), vec3(0.13, 0.17, 0.22), dag_mark.a);
	float tackt = 0.47 * over + 0.06 * kant + 0.06 * grovt.y * over;
	COLOR = vec4(ton, 1.0) * clamp(tackt, 0.0, 1.0) * inne;
}
