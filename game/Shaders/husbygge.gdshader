// Ett hus som byggs eller rivs. Stommen, det färdiga huset och tidkartan ligger i var sitt ark, och för varje ark säger _ark var
// huset ligger (vänster, överkant, bredd, höjd) och _vid var det hör hemma i husets hela bild, i världspixlar. _matt är
// arkets mått, som inte är bildens när bilderna är lätta (LightPictures). CUSTOM0 är var i den bilden punkten sitter (HouseStand).
// Tidkartan (art/kit/liv.py):
// rött när bjälken reses, grönt när det råa huset syns, blått när bildpunkten är färdig, alfa under ett är golvet.
// skeden[0..7] är hur långt vart och ett av skedena har kommit, 0 till 1.
shader_type canvas_item;
render_mode unshaded;

#include "dygn.gdshaderinc"

uniform sampler2D stomme : filter_linear_mipmap;
uniform vec2 stomme_matt = vec2(1.0);
uniform vec4 stomme_ark;
uniform vec2 stomme_vid;
uniform sampler2D fardig : filter_linear_mipmap;
uniform vec2 fardig_matt = vec2(1.0);
uniform vec4 fardig_ark;
uniform vec2 fardig_vid;
uniform sampler2D tid : filter_nearest;
uniform vec2 tid_matt = vec2(1.0);
uniform vec4 tid_ark;
uniform vec2 tid_vid;
uniform float golv = 1.0; // marken innanför väggarna, som läggs när grunden är klar
uniform float skeden[8];
uniform vec3 virke = vec3(0.90, 0.76, 0.55);
uniform vec3 vagg = vec3(0.86, 0.72, 0.51); // slät vägg bakom en sak som inte har ställts dit än

varying vec4 ton;
varying vec4 plats;

void vertex() {
	ton = COLOR;
	plats = CUSTOM0;
}

// Var i ett ark punkten ligger, och om den är inom husets del av det: i arket ligger andra saker intill.
vec3 hitta(vec4 ark, vec2 vid, float skala, vec2 matt) {
	vec2 q = plats.xy - vid;
	return vec3((ark.xy + clamp(q, vec2(0.0), ark.zw)) * skala / matt, step(0.0, min(min(q.x, q.y), min(ark.z - q.x, ark.w - q.y))));
}

bool framme(float tal, int forsta, float langd) {
	int k = int(floor((tal - 1.0) / langd));
	float lokal = (tal - 1.0 - float(k) * langd) / (langd - 1.0);
	return skeden[forsta + k] >= max(lokal, 0.004);
}

vec4 over(vec4 under, vec4 pa) {
	float a = pa.a + under.a * (1.0 - pa.a);
	return vec4(a > 0.0 ? (pa.rgb * pa.a + under.rgb * under.a * (1.0 - pa.a)) / a : pa.rgb, a);
}

void fragment() {
	vec3 var_t = hitta(tid_ark, tid_vid, 1.0, tid_matt);
	vec3 var_b = hitta(stomme_ark, stomme_vid, 2.0, stomme_matt);
	vec3 var_h = hitta(fardig_ark, fardig_vid, 2.0, fardig_matt);
	vec4 t = floor(texture(tid, var_t.xy) * var_t.z * 255.0 + 0.5);
	vec4 bar = texture(stomme, var_b.xy) * var_b.z;
	vec4 hus = texture(fardig, var_h.xy) * var_h.z;
	vec4 col = vec4(0.0);
	if (t.a > 0.0 && t.a < 230.0) {
		// Avbanad jord, lite fläckig
		float flack = sin(plats.x * 0.22 + 3.0 * sin(plats.y * 0.17)) * sin(plats.y * 0.30 + plats.x * 0.07);
		col = vec4(vec3(0.60, 0.49, 0.35) * (1.0 + 0.025 * flack), golv);
	}
	if (t.r > 0.0) {
		// Takstolarna som sticker upp bakom nocken försvinner när taket är lagt
		bar.a *= t.r > 160.0 ? 1.0 - smoothstep(0.0, 0.5, skeden[6]) : 1.0;
		if (framme(t.r, 0, 80.0)) col = over(col, bar);
	} else {
		// Golvets egen färg kommer fram först när bjälkarna ligger där, annars syns deras avtryck
		float fram = t.a < 230.0 ? smoothstep(0.1, 0.4, skeden[1]) : golv;
		col = over(col, vec4(bar.rgb, bar.a * fram));
	}
	if (t.g > 0.0) {
		float k = floor((t.g - 1.0) / 84.0);
		if (skeden[3] >= max((t.g - 1.0 - k * 84.0) / 79.0, 0.004)) {
			float ljus = dot(hus.rgb, vec3(0.30, 0.59, 0.11));
			vec3 ra = k < 0.5 ? virke * clamp(0.35 + ljus * 1.5, 0.0, 1.08) : k < 1.5 ? vec3(0.235, 0.18, 0.15) : vagg;
			col = vec4(ra, 1.0);
		}
	}
	if (t.b > 0.0) {
		if (framme(t.b, 3, 50.0)) col = t.g > 0.0 ? over(col, hus) : hus.a > 0.9 ? hus : over(col, hus);
	} else {
		col = over(col, vec4(hus.rgb, hus.a * smoothstep(0.75, 1.0, skeden[7])));
	}
	COLOR = col * ton;
	COLOR.rgb *= dag_sak.rgb;
}
