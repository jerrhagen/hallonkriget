// Röken ur en skorsten som ett band längs pelaren (Smoke.cs, utförande c och d). UV.x går tvärs över bandet och UV.y följer röken
// uppåt, så att mönstret stiger med den. Hörnets färg: rött hur gammal röken är, grönt vilket band, blått hur mörk den är.
shader_type canvas_item;
render_mode unshaded;

#include "dygn.gdshaderinc"

uniform sampler2D brus : repeat_enable, filter_linear_mipmap;
uniform bool drag = false; // penseldrag i stället för lavering

varying vec4 hur;

void vertex() {
	hur = COLOR;
}

void fragment() {
	float tvars = abs(UV.x * 2.0 - 1.0);
	float t = hur.r;
	vec3 ljus = mix(vec3(0.95, 0.92, 0.86), vec3(0.50, 0.44, 0.40), hur.b), mork = mix(vec3(0.52, 0.49, 0.50), vec3(0.20, 0.15, 0.13), hur.b);
	vec3 col;
	float a;
	if (drag) {
		// En halvtorr pensel: håren drar strimmor längs draget, och ju äldre röken är desto mindre färg finns det kvar
		float har = texture(brus, vec2(UV.x * 0.34 + hur.g, UV.y * 0.03125)).r;
		float flack = texture(brus, vec2(UV.x * 0.10 + hur.g, UV.y * 0.09375 + 0.3)).g;
		float d = 1.0 - tvars * tvars * 0.9 + (har - 0.5) * 1.5 * (0.35 + t) + (flack - 0.5) * 1.3 * t - 0.12 - 1.25 * smoothstep(0.42, 1.0, t);
		a = smoothstep(0.0, 0.22, d);
		col = mix(ljus, mork, (1.0 - smoothstep(0.1, 0.55, d)) * 0.55);
	} else {
		// Vått i vått: kanten vandrar, pigmentet samlas i den när den torkar, och högre upp spricker laveringen i öar
		float stort = texture(brus, vec2(UV.x * 0.13 + hur.g, UV.y * 0.03125)).r;
		float smatt = texture(brus, vec2(UV.x * 0.20 + hur.g, UV.y * 0.046875 + 0.4)).g;
		float d = 0.72 - tvars + (stort - 0.5) * 1.5 + (smatt - 0.5) * 0.9 - 1.3 * smoothstep(0.40, 1.0, t);
		a = smoothstep(0.0, 0.10, d);
		float kant = 1.0 - smoothstep(0.05, 0.20, d);
		float skugga = smoothstep(0.35, 0.65, stort * 0.55 + smatt * 0.35 + (UV.x - 0.5) * 0.35);
		col = mix(ljus, mork, max(kant * 0.72, skugga * 0.50));
		a *= mix(0.96, 0.80, smoothstep(0.1, 0.8, t));
	}
	// Nere vid mynningen börjar den spetsigt
	a *= smoothstep(0.0, 0.03, t) * hur.a;
	COLOR = vec4(skumt(col, 0.15) * dag_sak.rgb, a);
}
