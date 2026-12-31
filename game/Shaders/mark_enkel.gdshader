// Marken så billig som den går att göra: en färg för varje slag av mark ur samma fält som mark.gdshader läser, och ingenting
// annat. Den är till för att mäta med på en surfplatta (Ui/WeightTrials.cs), och får vara ful.
shader_type canvas_item;
render_mode unshaded;

uniform sampler2D falt_a : repeat_disable, filter_linear; // r äng, g stenig mark, b skog, a myr
uniform sampler2D falt_b : repeat_disable, filter_linear; // r skrothög, g landsväg, b brant, a vatten
uniform sampler2D falt_c : repeat_disable, filter_linear; // r hallonsnår och plommon, g åker, b hus, a slitet gräs
uniform sampler2D falt_stig : repeat_disable, filter_linear; // r stigen, g grusvägen
uniform vec2 karta = vec2(64.0, 48.0);
uniform float malat = 0.45;
global uniform vec4 dag_mark;

varying vec2 plats;

void vertex() {
	plats = UV / karta;
}

void fragment() {
	vec4 a = texture(falt_a, plats);
	vec4 b = texture(falt_b, plats);
	vec4 c = texture(falt_c, plats);
	vec2 vag = texture(falt_stig, plats).rg;
	vec3 col = mix(vec3(0.62, 0.67, 0.39), vec3(0.64, 0.65, 0.34), a.r);
	col = mix(col, vec3(0.61, 0.59, 0.46), a.g * 0.6);
	col = mix(col, vec3(0.41, 0.43, 0.25), a.b);
	col = mix(col, vec3(0.53, 0.49, 0.29), a.a);
	col = mix(col, vec3(0.62, 0.61, 0.57), b.b);
	col = mix(col, vec3(0.63, 0.49, 0.33), max(max(c.b * 0.5, c.g * 0.9), max(b.r * 0.6, step(0.55, vag.r) * 0.8)));
	col = mix(col, vec3(0.75, 0.67, 0.52), max(step(0.42, b.g), step(0.55, vag.g)));
	col = mix(col, vec3(0.47, 0.60, 0.64), step(0.44, b.a));
	COLOR = vec4(col * dag_mark.rgb, 1.0);
}
