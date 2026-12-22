// Ett hus som byggs. TEXTURE är stommen och fardig det färdiga huset, lika stora. Stommen växer upp
// ur marken till höjden stomme, sedan kläs den nerifrån till höjden hus. Kanten är ojämn, bräda för
// bräda. Nedanför väggens fot (fot) syns byggets egen bråte tills huset är klart. Höjder är 0..1 från
// bildens underkant.
shader_type canvas_item;

uniform sampler2D fardig : filter_linear_mipmap;
uniform float stomme = 1.0;
uniform float hus = 0.0;
uniform float fot = 0.2;
uniform vec2 storlek = vec2(256.0, 320.0); // i världspixlar

float slump(float n) {
	return fract(sin(n * 91.7 + 3.1) * 4375.5);
}

void fragment() {
	float upp = 1.0 - UV.y;
	float x = UV.x * storlek.x;
	float ojamn = (slump(floor(x / 7.0)) * 0.7 + slump(floor(x / 23.0)) * 0.6) * 20.0 / storlek.y;
	vec4 col = texture(TEXTURE, UV);
	col.a *= step(upp, max(fot * 0.9, stomme - ojamn * 0.5));
	float klatt = step(fot + 0.004, upp) * step(upp, hus - ojamn);
	COLOR = mix(col, texture(fardig, UV), klatt) * COLOR;
}
