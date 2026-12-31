// Det som ligger på marken på en tomt (HouseStand.Laid): nött jord, gyttja, och pinnarna och snöret. Samma skugga, lampsken och
// ton som marken intill. CUSTOM0 är platsen på marken i rutor, hur långt det är kvar till tomtens underkant i världspixlar, och
// hur långt från dess vänsterkant det är.
shader_type canvas_item;
render_mode unshaded;

#include "dygn.gdshaderinc"

varying vec4 ton;
varying vec4 plats;

void vertex() {
	ton = COLOR;
	plats = CUSTOM0;
}

void fragment() {
	vec4 t = texture(TEXTURE, UV) * ton;
	COLOR = vec4(pa_marken_i(t.rgb, kast_mjukt(plats.xy)), dorrjord(t.a, plats.w, plats.z));
}
