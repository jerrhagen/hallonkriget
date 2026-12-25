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
uniform float laga = 0.0;    // var i sin gång husets lågor är, så att inte alla hus darrar i takt
global uniform float vind_tid;

varying vec4 ton;
varying vec4 plats;
varying float moln;

// Hur starkt en fotogenlåga brinner just nu. Samma formel som HouseLight.Flame.
float laga_nu(float fas) {
	float drag = pow(0.5 + 0.5 * sin(vind_tid * 0.43 + fas * 3.1), 10.0);
	return 0.955 + 0.03 * sin(vind_tid * 1.7 + fas) + (0.012 + 0.075 * drag) * sin(vind_tid * 9.1 + 1.5 * sin(vind_tid * 2.3 + fas)) - 0.08 * drag;
}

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
		float brinner = laga_nu(laga + float(i) * 2.4);
		sken += tant[i] * brinner * exp(-max(avst, 0.0) / (har.y > f.w ? 16.0 : 9.0)) * step(0.0, avst);
		if (avst > 1.0) continue;
		float inne = smoothstep(1.0, -0.5, avst) * tant[i];
		float ljust = dot(col.rgb, vec3(0.30, 0.59, 0.11));
		float ruta = smoothstep(0.02, 0.07, col.b - col.r);
		// Nerifrån och upp: lampan står på bordet innanför
		float ner = clamp((har.y - f.y) / (f.w - f.y), 0.0, 1.0);
		vec3 glas = mix(vec3(0.98, 0.66, 0.27), vec3(1.0, 0.89, 0.55), ner * 0.7 + ljust * 0.5);
		vec3 tyg = malad * vec3(1.12, 0.90, 0.58) * mix(0.62, 0.98, smoothstep(0.35, 0.75, ljust));
		vec3 lyst = mix(mix(malad, tyg, smoothstep(0.12, 0.30, ljust)), glas, ruta);
		// När lågan sjunker blir den rödare, och högt upp i rutan mörknar det först
		float mot = brinner * 1.035;
		lyst *= pow(vec3(mot), vec3(0.8, 1.5, 2.2) * (1.4 - 0.6 * ner));
		ute = mix(ute, lyst, inne);
	}
	ute += malad * vec3(0.95, 0.62, 0.26) * min(sken, 1.0) * 0.55;
	COLOR = vec4(ute, col.a * ton.a);
}
