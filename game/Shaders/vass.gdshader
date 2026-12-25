// Vassen och kaveldunet: står på sin fot i vattnet, som vaxt.gdshader, men varje strå svarar för sig. Vinden lutar hela ruggen
// i vågor, och ovanpå den går en stilla rörelse från krusningarna runt stråna, som aldrig tar slut också när det är lugnt.
shader_type canvas_item;
render_mode unshaded;

#include "vind.gdshaderinc"
#include "dygn.gdshaderinc"

uniform float bojer = 0.15;  // så många pixlar i sidled per pixel höjd, i full vind
uniform float takt = 1.9;    // hur fort ruggen gungar för egen del

varying vec4 ton;
varying float moln;
varying vec2 har;
varying float blast;
varying float fas;

void vertex() {
	vec2 fot = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xy;
	float upp = max(0.0, -VERTEX.y);
	ton = COLOR;
	moln = moln_i(fot);
	har = VERTEX;
	// Vågen i ruggen räknas i varje hörn, som i vaxt.gdshader, så att den går rakt igenom från den ena ruggen till nästa
	float luta = stra(vec2(fot.x + VERTEX.x * MODEL_MATRIX[0].x, fot.y), takt);
	blast = abs(luta);
	fas = fot.x * 0.021 + fot.y * 0.034;
	VERTEX.x += upp * luta * bojer;
	VERTEX.y += upp * luta * luta * bojer * bojer * 0.5;
}

void fragment() {
	// Stråna: var och en böjer sig mest upptill, i sin egen takt. Grannar följs nästan åt, så att de går in i varandra utan att gå av.
	float upp = max(0.0, -har.y);
	float vaj = sin(vind_tid * 1.35 + har.x * 0.115 + fas) + 0.6 * sin(vind_tid * 2.15 - har.x * 0.21 + fas * 2.3);
	float vid = vaj * upp * upp * 0.00022 * (1.0 + 1.2 * blast);
	COLOR = texture(TEXTURE, UV - vec2(vid, 0.0) * TEXTURE_PIXEL_SIZE) * ton;
	COLOR.rgb = staende(COLOR.rgb, har.x / 120.0, upp * 0.5, moln);
	// Längst ner är stråna blöta, och vattnet går upp och ner på dem
	COLOR.rgb *= mix(vec3(0.70, 0.78, 0.80), vec3(1.0), smoothstep(0.0, 9.0, upp - 5.0 - 3.0 * sin(vind_tid * 0.9 + har.x * 0.09 + fas)));
}
