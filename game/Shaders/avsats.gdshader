// Stödmuren, slänten och gräskanten kring ett hus i en backe (Terrace): samma skugga, lampsken och ton som marken intill.
shader_type canvas_item;
render_mode unshaded;

#include "dygn.gdshaderinc"

uniform vec2 horn; // tomtens nedre vänstra hörn på marken, i världspixlar: noden själv är lyft efter höjden

varying vec4 ton;
varying vec2 ruta;

void vertex() {
	ton = COLOR;
	ruta = (horn + VERTEX) / 128.0;
}

void fragment() {
	vec4 t = texture(TEXTURE, UV) * ton;
	COLOR = vec4(pa_marken(t.rgb, ruta), t.a);
}
