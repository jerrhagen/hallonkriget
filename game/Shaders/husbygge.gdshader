// Ett hus som byggs eller rivs. TEXTURE är stommen, fardig det färdiga huset och tid tidkartan (art/kit/liv.py):
// rött när bjälken reses, grönt när det råa huset syns, blått när bildpunkten är färdig, alfa under ett är golvet.
// skeden[0..7] är hur långt vart och ett av skedena har kommit, 0 till 1.
shader_type canvas_item;
render_mode unshaded;

#include "dygn.gdshaderinc"

uniform sampler2D fardig : filter_linear_mipmap;
uniform sampler2D tid : filter_nearest;
uniform float skeden[8];
uniform vec3 virke = vec3(0.90, 0.76, 0.55);
uniform vec3 vagg = vec3(0.86, 0.72, 0.51); // slät vägg bakom en sak som inte har ställts dit än

varying vec4 ton;

void vertex() {
	ton = COLOR;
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
	vec4 t = floor(texture(tid, UV) * 255.0 + 0.5);
	vec4 stomme = texture(TEXTURE, UV);
	vec4 hus = texture(fardig, UV);
	hus.a = dorrjord(hus.a, UV.x * 0.5 / TEXTURE_PIXEL_SIZE.x, (1.0 - UV.y) * 0.5 / TEXTURE_PIXEL_SIZE.y);
	vec4 col = vec4(0.0);
	float mark = smoothstep(0.0, 0.35, skeden[0]);
	if (t.a < 230.0) {
		// Avbanad jord, lite fläckig
		float flack = sin(UV.x * 61.0 + 3.0 * sin(UV.y * 47.0)) * sin(UV.y * 83.0 + UV.x * 19.0);
		col = vec4(vec3(0.60, 0.49, 0.35) * (1.0 + 0.025 * flack), mark);
	}
	if (t.r > 0.0) {
		// Takstolarna som sticker upp bakom nocken försvinner när taket är lagt
		stomme.a *= t.r > 160.0 ? 1.0 - smoothstep(0.0, 0.5, skeden[6]) : 1.0;
		if (framme(t.r, 0, 80.0)) col = over(col, stomme);
	} else {
		// Golvets egen färg kommer fram först när bjälkarna ligger där, annars syns deras avtryck
		float fram = t.a < 230.0 ? smoothstep(0.1, 0.4, skeden[1]) : mark;
		col = over(col, vec4(stomme.rgb, stomme.a * fram));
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
