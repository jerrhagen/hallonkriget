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
	COLOR.rgb *= dag_folk.rgb;
}
