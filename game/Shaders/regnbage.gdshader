// Regnbågen, målad med vattenfärg: sju toner som har runnit in i varandra, med ojämna kanter och korn i pigmentet, och ljusare
// luft innanför. Så tunn att folk och hus syns rakt igenom. Måtten är i fönstrets höjder.
shader_type canvas_item;
render_mode unshaded;

#include "dygn.gdshaderinc"

uniform sampler2D brus : repeat_enable, filter_linear_mipmap;
uniform float styrka = 0.0;
uniform float bredd = 1.778;          // fönstrets bredd genom dess höjd
uniform vec2 mitt = vec2(1.18, 1.14); // cirkelns mitt

const float RADIE = 1.02;
const float BAND = 0.115;

// Tonerna utifrån och in: rosa, orange, ockra, saftgrönt, ljusblått, indigo och viol.
vec3 ton(float t) {
	vec3 c = mix(vec3(0.93, 0.47, 0.45), vec3(0.97, 0.66, 0.40), smoothstep(0.08, 0.26, t));
	c = mix(c, vec3(0.98, 0.87, 0.48), smoothstep(0.22, 0.42, t));
	c = mix(c, vec3(0.62, 0.82, 0.52), smoothstep(0.40, 0.58, t));
	c = mix(c, vec3(0.48, 0.74, 0.86), smoothstep(0.55, 0.74, t));
	c = mix(c, vec3(0.50, 0.55, 0.82), smoothstep(0.72, 0.86, t));
	return mix(c, vec3(0.68, 0.51, 0.76), smoothstep(0.84, 0.97, t));
}

void fragment() {
	vec2 p = vec2(UV.x * bredd, UV.y);
	vec2 v = p - mitt;
	float r = length(v);
	vec3 grovt = textureLod(brus, p * vec2(0.55, 0.75) + 0.13, 0.0).rgb - 0.5;
	vec3 fint = textureLod(brus, p * 2.9 + 0.41, 0.0).rgb - 0.5;
	float skev = grovt.r * 0.022 + fint.g * 0.009;
	// 0 vid bågens yttre kant, 1 vid den inre
	float t = (RADIE - r + skev) / BAND;
	float inne = smoothstep(-0.10, 0.10, t) * smoothstep(1.16, 0.84, t);
	// Färgen samlas i kanterna när den torkar, och är tunnare där penseln hade mindre vatten
	float kant = 1.0 + 0.35 * smoothstep(0.16, 0.02, abs(t - 0.05)) + 0.22 * smoothstep(0.14, 0.02, abs(t - 0.95));
	float korn = 0.86 + 0.70 * fint.b + 1.30 * grovt.g;
	// Stark i toppen, borta innan den når marken
	float topp = smoothstep(0.36, 0.90, -v.y);
	float a = inne * kant * korn * topp * 0.33;
	vec3 farg = ton(clamp(t + fint.r * 0.16, 0.0, 1.0));
	// Luften innanför är ljusare än den utanför
	float luft = smoothstep(RADIE - BAND * 0.6, RADIE - BAND * 1.7, r) * smoothstep(RADIE * 0.45, RADIE * 0.92, r) * topp * 0.06;
	// Den andra bågen, utanför och svagare, med tonerna åt andra hållet
	float t2 = (r - RADIE * 1.20 + skev * 1.4) / (BAND * 1.25);
	float b = smoothstep(-0.12, 0.22, t2) * smoothstep(1.12, 0.78, t2) * korn * topp * 0.075;
	vec3 lager = vec3(0.96, 0.96, 0.90) * luft + farg * a + ton(clamp(t2, 0.0, 1.0)) * b;
	float tackt = luft + a + b;
	COLOR = vec4(lager / max(tackt, 0.0001), clamp(tackt, 0.0, 0.55) * styrka);
}
