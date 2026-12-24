// De vilda djuren hör till landskapet och inte till dem man räknar: de tar åt sig mer av kvällens och nattens ton än
// folket gör (folk.gdshader), men inte så mycket som träden, så att rådjuren fortfarande syns i skymningen.
shader_type canvas_item;
render_mode unshaded;

#include "dygn.gdshaderinc"

varying vec4 ton;

void vertex() {
	ton = COLOR;
}

void fragment() {
	COLOR = texture(TEXTURE, UV) * ton;
	COLOR.rgb = skumt(COLOR.rgb, 0.22) * mix(dag_folk.rgb, dag_sak.rgb, 0.6);
}
