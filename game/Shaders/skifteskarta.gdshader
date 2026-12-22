// Skifteskartan: laverad färg på papper, som på en karta från laga skiftet. Används av MapSheet.cs till
// minikartan och till kartbilden i menyn. Två små texturer (en bildpunkt per ruta) säger vad som finns
// var; de utjämnas kubiskt och skakas med samma brus som marken, så att rutorna blir penseldrag.
shader_type canvas_item;
render_mode unshaded;

uniform sampler2D falt_a : repeat_disable, filter_linear; // r skog, g äng, b vatten, a myr
uniform sampler2D falt_b : repeat_disable, filter_linear; // r stenig mark, g hallonsnår, b åker, a landsväg
uniform sampler2D brus : repeat_enable, filter_linear_mipmap;
uniform sampler2D papper : repeat_enable, filter_linear_mipmap;
uniform vec2 karta = vec2(96.0, 48.0);   // rutor
uniform vec2 storlek = vec2(264.0, 132.0); // enheter på skärmen

const vec3 PAPPER = vec3(0.925, 0.875, 0.755);
const vec3 BLACK = vec3(0.20, 0.15, 0.11);

vec4 cubic(sampler2D t, vec2 p) {
	vec2 c = p - 0.5;
	vec2 i = floor(c);
	vec2 f = c - i;
	vec2 f2 = f * f;
	vec2 f3 = f2 * f;
	vec2 w0 = (1.0 - 3.0 * f + 3.0 * f2 - f3) / 6.0;
	vec2 w1 = (4.0 - 6.0 * f2 + 3.0 * f3) / 6.0;
	vec2 w3 = f3 / 6.0;
	vec2 g0 = w0 + w1;
	vec2 g1 = 1.0 - g0;
	vec2 h0 = (i - 0.5 + w1 / g0) / karta;
	vec2 h1 = (i + 1.5 + w3 / g1) / karta;
	return (textureLod(t, h0, 0.0) * g0.x + textureLod(t, vec2(h1.x, h0.y), 0.0) * g1.x) * g0.y
		+ (textureLod(t, vec2(h0.x, h1.y), 0.0) * g0.x + textureLod(t, h1, 0.0) * g1.x) * g1.y;
}

// En lavering: genomskinlig färg på det som redan ligger där, med mjuk kant och en mörkare rand där
// pigmentet har samlats. soft är kantens halva bredd i fältets mått.
vec3 lavering(vec3 col, vec3 farg, float falt, float soft, float flamma, float rand) {
	float d = falt - 0.44;
	float m = smoothstep(-soft, soft, d);
	float kant = smoothstep(-soft, soft * 0.4, d) * (1.0 - smoothstep(soft * 0.4, soft * 0.4 + 0.22, d));
	return col * mix(vec3(1.0), farg, m * (0.80 + flamma * 0.45 + kant * rand));
}

void fragment() {
	vec2 plats = UV * storlek;
	vec2 ruta = UV * karta;
	vec3 stort = textureLod(brus, plats / 150.0, 0.0).rgb - 0.5;
	float fint = texture(brus, plats / 46.0 + 0.3).b - 0.5;
	float flamma = (texture(brus, plats / 95.0 + 0.6).r - 0.5) * 1.5 + fint * 0.7;
	// Handen darrar lika mycket på pappret hur stor kartan än är.
	vec2 q = ruta + (stort.rg * 9.0 + (texture(brus, plats / 37.0).rg - 0.5) * 2.6) * karta.x / storlek.x;
	vec4 a = cubic(falt_a, q);
	vec4 b = cubic(falt_b, q);
	// Vägen är dragen med linjal och lugn hand.
	float vag = cubic(falt_b, ruta + stort.rg * 5.0 * karta.x / storlek.x).a;

	vec3 col = PAPPER * (1.0 + (texture(papper, plats / 180.0).rgb - 0.92) * 0.6);
	// Gläntan är nästan bara papper, med en tunn grön ton som inte är lika överallt.
	col *= mix(vec3(1.0), vec3(0.925, 0.965, 0.850), 0.55 + flamma * 0.8);

	col = lavering(col, vec3(0.93, 0.89, 0.60), a.g, 0.16, flamma, 0.55);
	col = lavering(col, vec3(0.90, 0.76, 0.56), b.b, 0.12, flamma, 0.45);
	col = lavering(col, vec3(0.84, 0.83, 0.82), b.r, 0.16, flamma, 0.55);
	col = lavering(col, vec3(0.80, 0.76, 0.60), a.a, 0.16, flamma, 0.55);
	col = lavering(col, vec3(0.64, 0.74, 0.60), a.r, 0.13, flamma, 0.55);
	col = lavering(col, vec3(0.90, 0.63, 0.61), b.g, 0.14, flamma, 0.50);

	// Vatten: ljust i mitten, blått mot stranden och en bläcklinje runt.
	float vatten = a.b;
	col = mix(col, PAPPER, smoothstep(0.34, 0.50, vatten) * 0.8);
	col *= mix(vec3(1.0), vec3(0.60, 0.76, 0.82), smoothstep(0.40, 0.48, vatten) * (0.62 + flamma * 0.3 + 0.55 * (1.0 - smoothstep(0.46, 0.80, vatten))));
	float w = max(fwidth(vatten), 0.0001);
	col = mix(col, BLACK, (1.0 - smoothstep(0.35, 1.15, abs(vatten - 0.44) / w)) * 0.62);

	// Landsvägen: en ljus strimma mellan två tunna bläcklinjer.
	w = max(fwidth(vag), 0.0001);
	col = mix(col, PAPPER * 0.985, smoothstep(0.28, 0.36, vag) * 0.85);
	col = mix(col, BLACK, (1.0 - smoothstep(0.30, 1.05, abs(vag - 0.31) / w)) * 0.55);

	// Pappret är vikt i fyra och lite mörkare i kanten.
	vec2 fram = abs(UV - 0.5);
	vec2 vik = fram * storlek;
	col *= 1.0 - 0.055 * (1.0 - smoothstep(0.0, 1.6, min(vik.x, vik.y)));
	col *= 1.0 - 0.10 * smoothstep(0.40, 0.52, max(fram.x, fram.y) + fint * 0.03);
	COLOR = vec4(col, 1.0);
}
