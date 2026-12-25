// Ett färdigt hus, sakerna på tomten och stenfoten (HouseStand). CUSTOM0 är var i husets hela bild punkten sitter, från övre
// vänstra hörnet i världspixlar, hur högt över sin fot den är, och var i sidled den är, som i solsida. Fönstren målas om till tända när någon har ljus därinne: rutan, som är blå i bilden, lyser gult, och
// gardinen och spröjsen får ljuset bakom sig. Skenet lägger sig på väggen runt om.
shader_type canvas_item;
render_mode unshaded;

#include "dygn.gdshaderinc"

const int FLEST = 10;
uniform vec4 fonster[FLEST]; // vänster, överkant, höger, underkant i världspixlar från bildens övre vänstra hörn
uniform float tant[FLEST];   // hur tänt vart och ett är, 0 till 1
uniform int antal = 0;

varying vec4 ton;
varying vec4 plats;
varying float moln;

void vertex() {
	ton = COLOR;
	plats = CUSTOM0;
	moln = moln_i((MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xy);
}

void fragment() {
	vec4 col = texture(TEXTURE, UV);
	vec2 har = plats.xy;
	vec3 malad = col.rgb * ton.rgb;
	vec3 ute = staende(malad, plats.w, plats.z, moln);
	float sken = 0.0;
	for (int i = 0; i < antal; i++) {
		if (tant[i] <= 0.0) continue;
		vec4 f = fonster[i];
		vec2 ut = max(f.xy - har, har - f.zw);
		float avst = length(max(ut, 0.0)) + min(max(ut.x, ut.y), 0.0);
		// Ljuset utanför rutan, mest nedåt
		sken += tant[i] * exp(-max(avst, 0.0) / (har.y > f.w ? 16.0 : 9.0)) * step(0.0, avst);
		if (avst > 1.0) continue;
		float inne = smoothstep(1.0, -0.5, avst) * tant[i];
		float ljust = dot(col.rgb, vec3(0.30, 0.59, 0.11));
		float ruta = smoothstep(0.02, 0.07, col.b - col.r);
		// Nerifrån och upp: lampan står på bordet innanför
		float ner = clamp((har.y - f.y) / (f.w - f.y), 0.0, 1.0);
		vec3 glas = mix(vec3(0.98, 0.66, 0.27), vec3(1.0, 0.89, 0.55), ner * 0.7 + ljust * 0.5);
		vec3 tyg = malad * vec3(1.12, 0.90, 0.58) * mix(0.62, 0.98, smoothstep(0.35, 0.75, ljust));
		vec3 lyst = mix(mix(malad, tyg, smoothstep(0.12, 0.30, ljust)), glas, ruta);
		ute = mix(ute, lyst, inne);
	}
	ute += malad * vec3(0.95, 0.62, 0.26) * min(sken, 1.0) * 0.55;
	COLOR = vec4(ute, col.a * ton.a);
}
