// Slagskuggan av hus och murar: ett nät där varje hörn står på marken och UV.x är hur högt över den punkten av huset sitter.
// Skuggan av hela huset är alla väggars och takets skuggor lagda på varandra.
shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;

uniform vec2 langd; // var skuggan av något som är en pixel högt faller

void vertex() {
	VERTEX += langd * UV.x;
}

void fragment() {
	COLOR = vec4(1.0, 0.0, 0.0, 0.0);
}
