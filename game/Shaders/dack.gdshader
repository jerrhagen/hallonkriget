// Ett golv i det fria vid en plats: dansbanans och bryggan i dammen (Landmark). Som ett hus (hus.gdshader), men solen kastar
// skuggor på det som på marken: lyktorna, stolparna, vimpeln och den som står där. CUSTOM0 som i husets skuggare.
shader_type canvas_item;
render_mode unshaded;

#include "dygn.gdshaderinc"

uniform vec2 horn;     // bildens övre vänstra hörn på marken, i världspixlar
uniform float upp;     // så högt över marken golvet är
uniform vec2 langd;    // var skuggan av något som är en pixel högt faller (Sun.Cast)

varying vec4 ton;
varying vec4 plats;
varying float moln;

void vertex() {
	ton = COLOR;
	plats = CUSTOM0;
	moln = moln_i((MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xy);
}

void fragment() {
	vec4 col = texture(TEXTURE, UV);
	vec3 ute = staende(col.rgb * ton.rgb, plats.w, plats.z, moln);
	// Strålen som når golvet här fortsätter till marken lite längre bort. Där ligger samma skugga på ljuskartan
	vec2 mark = horn + plats.xy + vec2(0.0, upp) + langd * upp;
	float slag = smoothstep(0.3, 0.7, kast_i(mark / 128.0).r) * min(1.0, dag_sol.w * 1.1) * 0.8;
	ute *= mix(vec3(1.0), dag_skugga.rgb, slag * (1.0 - moln * MOLNSKUGGA));
	COLOR = vec4(ute, col.a * ton.a);
}
