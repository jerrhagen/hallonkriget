// Ljuskartans botten: molnens skuggor (blått) och morgonens dis (alfa), som driver över marken med vinden. Slagskuggorna
// (rött) och lampornas sken (grönt) läggs ovanpå (skuggkast, skuggbild och lampsken). UV är läget på marken i rutor.
shader_type canvas_item;
render_mode unshaded, blend_disabled;

#include "dygn.gdshaderinc"

global uniform float vind_tid;
uniform vec2 drev = vec2(0.0); // hur långt molnen har drivit med vinden, i rutor (Wind.Drifted)
uniform sampler2D brus : repeat_enable, filter_linear_mipmap;

varying vec2 ruta;

void vertex() {
	ruta = UV;
}

void fragment() {
	float stora = textureLod(brus, (ruta - drev) / 64.0, 0.0).r;
	float sma = textureLod(brus, (ruta - drev) / 23.0 + 0.4, 0.0).g;
	float moln = stora * 0.70 + sma * 0.30;
	// Hur stor del av himlen som är täckt. När det regnar är allt täckt, och då finns det inga skuggor att se. En vacker dag ligger
	// en tiondel av marken i skugga, med mjuka kanter: några moln på väg förbi, och inte ett mönster över ängen.
	float tackt = dag_skugga.a;
	float skugga = smoothstep(0.0, 0.18, moln - mix(0.72, 0.24, pow(tackt, 1.2)));

	// Vindens tid varvas efter 3600 sekunder. Därför går varje lager av diset ett helt antal varv på den tiden.
	float t = vind_tid / 3600.0;
	float dis = textureLod(brus, ruta / vec2(47.0, 19.0) - vec2(11.0, 4.0) * t, 0.0).b * 0.62
		+ textureLod(brus, ruta / vec2(21.0, 7.5) - vec2(-13.0, 7.0) * t + 0.7, 0.0).r * 0.38;
	COLOR = vec4(0.0, 0.0, skugga, dis);
}
