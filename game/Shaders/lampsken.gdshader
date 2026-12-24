// En lampas sken på marken, i ljuskartans gröna kanal: starkast närmast lampan. Bildens färg är styrkan (rött).
shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;

varying flat float styrka;

void vertex() {
	styrka = COLOR.r;
}

void fragment() {
	float r = length(UV - 0.5) * 2.0;
	float a = max(0.0, 1.0 - r);
	COLOR = vec4(0.0, a * a * (1.6 - 0.6 * a) * styrka, 0.0, 0.0);
}
