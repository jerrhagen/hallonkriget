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
	// grå och blå in i natten (tools/lasbarhet.py mäter det). Mest lyfts mellantonerna: en grå byxa är annars precis lika
	// ljus som marken i skymningen.
	float ljust = dot(col, vec3(0.30, 0.59, 0.11));
	float mellan = smoothstep(0.20, 0.32, ljust) * (1.0 - smoothstep(0.40, 0.56, ljust));
	col = mix(vec3(ljust), col, 1.0 + 0.20 * dag_folk.a) * (1.0 + 0.30 * dag_folk.a * smoothstep(0.12, 0.45, ljust) + 0.42 * sqrt(dag_folk.a) * mellan);
	COLOR.rgb = col * dag_folk.rgb;
}
