// Spåren i marken (Traces.cs): nedtrampat gräs och hjulspår, i samma ljus som marken under dem.
// Färgen säger hur långt biten är lyft från sin plats på marken (grönt, i 255:e världspixlar) och hur mycket som syns (alfa).
shader_type canvas_item;
render_mode unshaded;

#include "dygn.gdshaderinc"

varying vec2 ruta;
varying float syns;

void vertex() {
	ruta = ((MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy + vec2(0.0, COLOR.g * 255.0)) / 128.0;
	syns = COLOR.a;
	COLOR = vec4(1.0);
}

void fragment() {
	COLOR = texture(TEXTURE, UV);
	COLOR.rgb = pa_marken(COLOR.rgb, ruta);
	COLOR.a *= syns;
}
