// Folk, djur, vimplar och det som flyger. De lyses för sig och håller sig nära sin egen färg hela dygnet, så att den som
// spelar ser dem lika bra på natten som på dagen.
shader_type canvas_item;
render_mode unshaded;

#include "dygn.gdshaderinc"

varying vec4 ton;

void vertex() {
	ton = COLOR;
}

void fragment() {
	COLOR = texture(TEXTURE, UV) * ton;
	vec3 col = COLOR.rgb;
	// När marken mörknar blir de ljusa tygerna ljusare och färgerna mättare, men bläcket är lika svart: annars sjunker de
	// grå och blå in i natten (tools/lasbarhet.py mäter det).
	float ljust = dot(col, vec3(0.30, 0.59, 0.11));
	col = mix(vec3(ljust), col, 1.0 + 0.20 * dag_folk.a) * (1.0 + 0.30 * dag_folk.a * smoothstep(0.12, 0.45, ljust));
	COLOR.rgb = col * dag_folk.rgb;
}
