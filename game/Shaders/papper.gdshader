// Pappret: hela skärmen multipliceras med en papperstextur och ett svagt pigmentbrus.
// Ligger på en ColorRect i ett CanvasLayer över allt annat. Fast mot skärmen, som en boksida.
shader_type canvas_item;
render_mode blend_mul, unshaded;

#include "papper.gdshaderinc"

void fragment() {
	COLOR = vec4(papper(FRAGCOORD.xy, SCREEN_UV), 1.0);
}
