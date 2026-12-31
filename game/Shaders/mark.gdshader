// Marken: hela kartan som en enda målning. Tre små texturer (en bildpunkt per ruta) säger vad som
// finns var; kubisk utjämning och brus gör om rutorna till mjuka former med trasiga akvarellkanter.
// Samma utjämning och samma brus räknas i C# av MarkField.cs, så att tuvor och vass hamnar rätt.
// Ändras WARP, cubic() eller forskjutning här ska MarkField ändras likadant.
//
// Filen är också den målade markens (PaintedGround.cs). Det som bara beror på kartan målas då en gång, i skärmens punkter, och läses
// sedan i varje bildruta. PaintedGround sätter ett av de här orden först i filen; utan något av dem räknas allt varje gång:
//     MALAR           målar en av bilderna, med ett ord till: FARG är färgen före ljuset, MASK maskerna och VADER det som behövs när det är
//                     blött eller disigt
//     LAGRAD          läser bilderna och lägger på ljuset, skuggorna, byn och vädret. Med VATTEN också vattnet, där det finns
//     RUTAD           räknar allt, men bara i de rutor som inte är målade än
// Det som räknas är samma rader i alla. Ett nytt lager i målningen ska ligga före raden "Hit är allt målat".
shader_type canvas_item;
#ifdef MALAR
render_mode unshaded, blend_disabled;
#else
render_mode unshaded;
#endif

#include "dygn.gdshaderinc"

#include "vind.gdshaderinc"

#if !defined(LAGRAD) || defined(VATTEN)
#define RAKNAR
#endif
#ifdef RAKNAR
uniform sampler2D falt_a : repeat_disable, filter_linear; // r äng, g stenig mark, b skog, a myr
uniform sampler2D falt_b : repeat_disable, filter_linear; // r skrothög, g landsväg, b brant, a vatten
uniform sampler2D falt_c : repeat_disable, filter_linear; // r hallonsnår och plommon, g åker, b hus, a slitet gräs
uniform sampler2D falt_stig : repeat_disable, filter_linear; // r stigen, g grusvägen, åtta punkter per ruta (PathNet.cs)
#endif
uniform sampler2D brus : repeat_enable, filter_linear_mipmap;
#ifdef RAKNAR
// Markens nio mönster är var sin bild. En surfplatta får läsa sexton bilder i en skuggare, och här blir det sjutton: där slår
// GroundPatterns.cs på STAPEL, och då är de nio lager i en enda.
#ifdef STAPEL
uniform sampler2DArray monster : repeat_enable, filter_linear_mipmap;
const int gras = 0;
const int ang = 1;
const int skog = 2;
const int myr = 3;
const int vatten = 4;
const int grus = 5;
const int sten = 6;
const int berg = 7;
const int jord = 8;
#define MONSTER int
#define MONSTRET(t, p, niva) textureLod(monster, vec3(p, float(t)), niva)
#define MONSTRETS_SIDA(t) float(textureSize(monster, 0).x)
#else
uniform sampler2D gras : repeat_enable, filter_linear_mipmap;
uniform sampler2D ang : repeat_enable, filter_linear_mipmap;
uniform sampler2D skog : repeat_enable, filter_linear_mipmap;
uniform sampler2D myr : repeat_enable, filter_linear_mipmap;
uniform sampler2D vatten : repeat_enable, filter_linear_mipmap;
uniform sampler2D grus : repeat_enable, filter_linear_mipmap;
uniform sampler2D sten : repeat_enable, filter_linear_mipmap;
uniform sampler2D berg : repeat_enable, filter_linear_mipmap;
uniform sampler2D jord : repeat_enable, filter_linear_mipmap;
#define MONSTER sampler2D
#define MONSTRET(t, p, niva) textureLod(t, p, niva)
#define MONSTRETS_SIDA(t) float(textureSize(t, 0).x)
#endif
#endif
uniform vec2 karta = vec2(64.0, 48.0);
uniform float malat = 0.45; // så många rutor utanför kartan är målade; mer än en halv är skogsmark (ForestWall.cs)
uniform vec2 forskjutning = vec2(0.0); // kartans egen plats i bruset, i rutor (TerrainProps.NoiseShift)
// Marken i varje hörn i rutnätet, en bildpunkt per hörn: lutning, krökning och höjd (Relief.cs), och ljuset (Sun.cs).
#ifdef LAGRAD
uniform sampler2D hojd_fin : repeat_disable, filter_linear; // detsamma, redan utjämnat som i hojd_i: FIN punkter per ruta (Relief.FineHeightImage)
#else
uniform sampler2D hojd : repeat_disable, filter_linear;
#endif
uniform vec3 ljus = vec3(-0.67, 0.32, 0.67);        // riktningen mot ljuset: x höger, y nedåt på kartan, z upp (sätts av Sun.cs)
uniform vec3 ljus_farg = vec3(1.16, 1.12, 0.94);    // där marken vetter mot ljuset
uniform vec3 skugg_farg = vec3(0.62, 0.68, 0.82);   // där den vetter bort
uniform float ljus_styrka = 1.0;
uniform float ljus_relief = 0.07;                   // lutning per steg höjd och ruta, som ljuset ser den

const float SKUGGA_I_SKUGGA = 0.62; // så mycket av husets skugga som syns där kullen redan skuggar
const float WARP = 1.25;
const float E_VIDD = 1.15; // så stort är e från minst till störst, för den som sparar det i en bild
const vec3 BLACK = vec3(0.17, 0.13, 0.10);

varying vec2 ruta;
varying vec2 blast; // vinden i gräset: byn som går fram här (0 i lä), och krusningens läge

#if defined(LAGRAD) || defined(RUTAD)
uniform vec2 skala = vec2(1.0);       // skärmpunkter per världspixel
uniform vec2 bildens = vec2(0.0);     // läggs till så att en skärmpunkt är en hel punkt i den målade bilden (PaintedGround.Prepare)
uniform ivec2 rutor = ivec2(1);       // så många rutor om RUTA punkter rymmer bilden. Den går runt: ruta 0 kommer efter den sista
uniform int malade[48];               // en bit per ruta: är den målad?
uniform bool delad = false;           // är några rutor i bild målade och andra inte?
const int RUTA = 128;
varying vec2 bildpunkt;

bool ar_malad(ivec2 punkt) {
	ivec2 r = punkt / RUTA;
	int i = r.y * rutor.x + r.x;
	return (malade[i / 32] >> (i % 32) & 1) != 0;
}
#endif
#ifdef LAGRAD
uniform sampler2D malad0 : repeat_disable, filter_nearest;
uniform sampler2D malad1 : repeat_disable, filter_nearest;
uniform sampler2D malad2 : repeat_disable, filter_nearest;
uniform vec4 fin_plats = vec4(0.0, 0.0, 1.0, 1.0); // var i hojd_fin en ruta ligger: flytta med xy, gånger zw
#endif

void vertex() {
#if defined(LAGRAD) || defined(RUTAD)
	bildpunkt = VERTEX * skala + bildens;
#endif
	// Nätets hörn är lyfta efter höjden; UV är läget på marken i rutor (Relief.Surface).
	ruta = UV;
	blast = vec2(bolja(UV * 128.0), krusning(UV * 128.0));
}

// Marken i en punkt, mjukt mellan hörnen: lutningen åt höger och nedåt (xy, i steg per ruta), hur den kröker sig (z) och höjden
// (w, i steg).
#ifdef LAGRAD
vec4 hojd_i(vec2 p) {
	return textureLod(hojd_fin, (p + fin_plats.xy) * fin_plats.zw, 0.0);
}
#else
vec4 hojd_i(vec2 p) {
	vec2 n = karta + 1.0;
	vec2 i = floor(p);
	vec2 f = p - i;
	vec2 f2 = f * f;
	vec2 f3 = f2 * f;
	vec2 w0 = (1.0 - 3.0 * f + 3.0 * f2 - f3) / 6.0;
	vec2 w1 = (4.0 - 6.0 * f2 + 3.0 * f3) / 6.0;
	vec2 w3 = f3 / 6.0;
	vec2 g0 = w0 + w1;
	vec2 g1 = 1.0 - g0;
	vec2 h0 = (i - 0.5 + w1 / g0) / n;
	vec2 h1 = (i + 1.5 + w3 / g1) / n;
	return (textureLod(hojd, h0, 0.0) * g0.x + textureLod(hojd, vec2(h1.x, h0.y), 0.0) * g1.x) * g0.y
		+ (textureLod(hojd, vec2(h0.x, h1.y), 0.0) * g0.x + textureLod(hojd, h1, 0.0) * g1.x) * g1.y;
}
#endif

// x: hur mycket ljusare (över noll) eller mörkare (under noll) marken är än plan mark, av sin lutning mot ljuset.
// y: över noll på ett krön, under noll i en sänka, i steg.
vec2 lutning(vec2 p) {
	vec4 mark = hojd_i(p);
	vec3 n = normalize(vec3(-mark.xy * ljus_relief, 1.0));
	return vec2(dot(n, ljus) / max(ljus.z, 0.05) - 1.0, mark.z);
}

// Kubisk utjämning med fyra prov: var de tas (h) och hur mycket de väger (g). Samma för alla fält i samma punkt.
void cubic(vec2 p, out vec4 h, out vec4 g) {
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
	g = vec4(g0, g1);
	h = vec4((i - 0.5 + w1 / g0) / karta, (i + 1.5 + w3 / g1) / karta);
}

vec4 falt(sampler2D t, vec4 h, vec4 g) {
	return (textureLod(t, h.xy, 0.0) * g.x + textureLod(t, h.zy, 0.0) * g.z) * g.y
		+ (textureLod(t, h.xw, 0.0) * g.x + textureLod(t, h.zw, 0.0) * g.z) * g.w;
}

// Två prov ur samma textur, olika stora och förskjutna, blandade i stora fläckar: då syns ingen upprepning.
// n är texturens nivå för de två. Den räknas ut en gång, för de flesta lagren slås bara upp där de syns, och inne i ett
// villkor vet grafikkortet inte hur stor en skärmpunkt är.
#ifdef RAKNAR
vec3 pigment(MONSTER t, vec2 p, float k, vec2 n) {
	if (k <= 0.0) return MONSTRET(t, p / 4.0, n.x).rgb;
	if (k >= 1.0) return MONSTRET(t, p / 5.3 + vec2(0.37, 0.61), n.y).rgb;
	return mix(MONSTRET(t, p / 4.0, n.x).rgb, MONSTRET(t, p / 5.3 + vec2(0.37, 0.61), n.y).rgb, k);
}
#endif

// Bruset i en storlek där kartan har en våg på s rutor. grov är nivån när s är 1.
vec3 korn(vec2 p, float s, vec2 flytt, float grov) {
	return textureLod(brus, p / s + flytt, grov - log2(s)).rgb;
}

// Skärmpixlar per världspixel. Sätts först i fragment() och används för att kanterna ska bli lagom
// skarpa. (Skärmderivator av själva fälten ger fyrkanter i de trasiga kanterna på långt håll.)
const float SLOPE = 0.007; // så mycket ändras ett fält per världspixel vid en kant

// 0 utanför, 1 innanför, med en kant som är lagom mjuk i alla zoomlägen.
float inside(float d, float soft, float px) {
	float w = max(SLOPE * 0.75 / px, soft);
	return smoothstep(-w, w, d);
}

// Pigmentet som samlas i kanten när färgen torkar.
float rim(float d, float width) {
	return smoothstep(0.0, width * 0.25, d) * (1.0 - smoothstep(width * 0.25, width, d));
}

// Ett bläckstreck där d är noll, thick världspixlar brett. På långt håll bleknar det i stället för att flimra.
float ink(float d, float px, float thick) {
	float dist = abs(d) / SLOPE;
	return (1.0 - smoothstep(thick * 0.5, thick * 0.5 + 0.9 / px, dist)) * smoothstep(0.15, 0.55, px);
}

// Ringen efter en droppe som slår i vattnet: högst en i varje liten ruta, på ett nytt ställe och olika stor varje gång. Raderna är
// förskjutna mot varandra, så att rutorna inte syns på långt håll.
float droppringar(vec2 q, float fas) {
	vec2 p = q * vec2(2.1, 3.6);
	p.x += fract(sin(floor(p.y) * 91.7) * 47.3);
	vec2 cell = floor(p);
	float t = vind_tid * 1.25 + fas + fract(sin(dot(cell, vec2(12.7, 78.2))) * 437.5);
	float gang = floor(t);
	vec4 h = fract(sin(vec4(dot(cell, vec2(127.1, 311.7)), dot(cell, vec2(269.5, 183.3)), dot(cell, vec2(419.2, 71.9)), dot(cell, vec2(93.4, 227.1))) + gang * vec4(3.1, 5.7, 9.2, 4.3)) * 4375.85);
	t -= gang;
	float stor = 0.12 + 0.20 * h.w;
	float avst = length(p - cell - stor - 0.05 - h.xy * (0.90 - 2.0 * stor));
	return step(h.z, dag_mark2.a * 0.62) * smoothstep(0.045, 0.012, abs(avst - 0.03 - t * stor)) * (1.0 - t);
}

void fragment() {
#if defined(LAGRAD) || defined(RUTAD)
	ivec2 plats = ivec2(floor(bildpunkt)) % (rutor * RUTA);
#endif
	float punkt = max(fwidth(ruta.x), 0.000001); // rutor per skärmpixel
#ifdef RUTAD
	if (ar_malad(plats)) discard;
#endif
#ifdef LAGRAD
	if (delad && !ar_malad(plats)) discard;
#endif
	float px = 1.0 / (punkt * 128.0); // skärmpixlar per världspixel
#ifdef RAKNAR
	vec2 n = log2(punkt * MONSTRETS_SIDA(gras) / vec2(4.0, 5.3)); // pigmentens nivå
#endif
	float grov = log2(punkt * float(textureSize(brus, 0).x));
	float smal = SLOPE * 0.75 / px; // en kants minsta bredd, som i inside()
	vec2 har = ruta + forskjutning; // allt som är slump räknas härifrån
#ifdef RAKNAR
	vec3 stort = textureLod(brus, har / 16.0, 0.0).rgb - 0.5;
	vec2 q = ruta + stort.rg * WARP;
	vec4 h;
	vec4 g;
	cubic(q, h, g);
	vec4 b = falt(falt_b, h, g);
#endif
	vec2 kvar = min(ruta, karta - ruta);
#ifdef LAGRAD
	vec4 malat0 = texelFetch(malad0, plats, 0);
	vec4 malat1 = texelFetch(malad1, plats, 0);
	vec3 col = malat0.rgb;
#ifdef VATTEN
	float e = (texture(brus, har / 6.0).b - 0.5) * 0.75 + (texture(brus, har / 2.3 + 0.31).b - 0.5) * 0.4; // strandens tusch är för fin för det sparade
#else
	float e = (malat0.a - 0.5) * E_VIDD;
	// Målningens kant mot pappret är också för fin. Hur stor en skärmpunkt är tas utanför villkoret: inne i det vet grafikkortet inte det.
	vec2 at_x = dFdx(ruta), at_y = dFdy(ruta);
	if (min(kvar.x, kvar.y) + malat < 0.75) {
		e = (textureGrad(brus, har / 6.0, at_x / 6.0, at_y / 6.0).b - 0.5) * 0.75 + (textureGrad(brus, har / 2.3 + 0.31, at_x / 2.3, at_y / 2.3).b - 0.5) * 0.4;
	}
#endif
	float bergm = malat1.r;
	float grusat = malat1.g;
	float oppet_gras = malat1.b;
	float flackar = malat1.a;
	// Så stora fläckar är alltid i full storlek, också på längsta håll, så här är nivån noll. De behövs bara i byn, i det blöta och vid vattnet.
	vec3 l = vec3(0.0);
#ifndef VATTEN
	if (blast.x > 0.03 || dag_sak.a > 0.0)
#endif
		l = textureLod(brus, har / 41.0 + 0.17, 0.0).rgb;
#ifdef VATTEN
	float k = smoothstep(0.35, 0.65, texture(brus, har / 27.0 + 0.53).g);
	float tork = texture(brus, har / 9.0 + 0.71).r;
	vec3 mark = vec3(0.0);
#endif
#else
	vec4 a = falt(falt_a, h, g);
	vec4 cq = falt(falt_c, h, g);
	cubic(ruta + stort.rg * 0.25, h, g);
	vec4 c = falt(falt_c, h, g);
	cubic(ruta + stort.rg * 0.40, h, g);
	float landsvag = falt(falt_b, h, g).g;
	float snar = cq.r;
	vec2 vagar = texture(falt_stig, (ruta + stort.rg * 0.75) / karta).rg;
	float stig = vagar.r;

	// Utanför kartan står skogen. Vägen, vattnet och myren fortsätter ut, men åkrar, gårdar och stigar slutar vid kanten.
	float ute = smoothstep(0.0, 0.7, -min(kvar.x, kvar.y)) * step(0.5, malat);
	a.b = max(a.b, ute * (1.0 - clamp(1.6 * max(a.a, max(b.a, landsvag)), 0.0, 1.0)));
	c.gb *= 1.0 - ute;
	stig *= 1.0 - ute;
	vagar.g *= 1.0 - ute;

	// e river upp kanterna, i två storlekar. l är stora, lugna skiftningar över hela kartan.
	float e = (texture(brus, har / 6.0).b - 0.5) * 0.75 + (texture(brus, har / 2.3 + 0.31).b - 0.5) * 0.4;
	vec3 l = texture(brus, har / 41.0 + 0.17).rgb;
	float k = smoothstep(0.35, 0.65, texture(brus, har / 27.0 + 0.53).g);
	float tork = texture(brus, har / 9.0 + 0.71).r; // var bläck och torkränder syns

	// Gläntan, med solfläckar och svala stråk
	vec3 gront = pigment(gras, har, k, n);
	vec3 col = gront;
	col *= mix(vec3(0.86, 0.93, 0.80), vec3(1.05, 1.02, 0.96), smoothstep(0.25, 0.7, l.r));
	col = mix(col, col * vec3(1.07, 1.00, 0.82), 0.6 * smoothstep(0.50, 0.80, l.g));

	// Ängen
	float d = a.r - 0.40 + e * 0.22;
	float m = inside(d, 0.05, px);
	if (m > 0.0) col = mix(col, pigment(ang, har, k, n) * mix(0.92, 1.05, l.r), m * 0.92);

	// Hallonsnår och plommonträd: frodigare gräs i skugga
	d = snar - 0.40 + e * 0.5;
	col = mix(col, col * vec3(0.80, 0.86, 0.70), smoothstep(-0.28, 0.30, d) * 0.8);

	// Stenig mark
	d = a.g - 0.42 + e * 0.36;
	m = smoothstep(-0.10, 0.16, d) * 0.45 + inside(d - 0.03, 0.02, px) * 0.25;
	if (m > 0.0) col = mix(col, pigment(sten, har, k, n), m);
	col *= 1.0 - 0.10 * rim(d - 0.03, 0.10) * m;

	// Skogen: skuggan når ut i gräset, sedan mossan
	col *= 1.0 - 0.30 * smoothstep(0.12, 0.60, a.b + e * 0.2) * vec3(1.0, 0.85, 1.0);
	d = a.b - 0.42 + e * 0.30;
	m = inside(d, 0.03, px);
	if (m > 0.0) col = mix(col, pigment(skog, har, k, n) * mix(0.82, 1.0, l.r), m * 0.94);
	col *= 1.0 - 0.12 * rim(d, 0.10) * m;

	// Myren: gräset gulnar och blir blött innan torven tar vid, med gröna och rostiga stråk
	d = a.a - 0.42 + e * 0.30;
	col = mix(col, col * vec3(0.92, 0.84, 0.62), smoothstep(-0.30, 0.02, d));
	m = inside(d, 0.03, px);
	if (m > 0.0) {
		vec3 torv = pigment(myr, har, k, n);
		torv *= mix(vec3(0.90, 1.00, 0.84), vec3(1.07, 0.97, 0.84), smoothstep(0.35, 0.65, korn(har, 19.0, vec2(0.4), grov).r));
		float blott = smoothstep(0.56, 0.66, textureLod(brus, har / vec2(13.0, 6.5) + 0.77, grov - log2(6.5)).g + e * 0.12);
		torv = mix(torv, torv * vec3(0.66, 0.72, 0.70), blott * 0.5);
		col = mix(col, torv, m * smoothstep(-0.06, 0.16, d) * 0.55 + m * 0.40);
	}
	col *= 1.0 - 0.10 * rim(d, 0.09) * m;

	// Branten: berg i dagen. Hällarna, sprickorna och laven är ritade i mark_berg; här läggs mossan som kryper in
	// från gräset, torkranden och tuschkonturen där berget möter marken.
	d = b.b - 0.42 + e * 0.34;
	float bergm = 0.0; // där det är berg, för ljuset längre ner
	if (max(d, d + 0.12 + e * 0.1) > -max(smal, 0.07)) {
		m = inside(d, 0.02, px);
		bergm = m;
		// Hällarna ligger i bildens plan och inte i markens: en brant sida drar annars ut dem till långa skivor.
		// Sex världspixlar per steg höjd och 128 per ruta, som Relief lyfter nätet.
		vec2 bild = vec2(ruta.x, ruta.y - hojd_i(ruta).w * (6.0 / 128.0));
		vec3 hall = MONSTRET(berg, bild / 3.2, log2(punkt * MONSTRETS_SIDA(berg) / 3.2)).rgb;
		hall = mix(hall, hall * vec3(0.78, 0.92, 0.66), (1.0 - smoothstep(0.02, 0.22, d)) * smoothstep(0.40, 0.62, korn(ruta, 3.1, vec2(0.61), grov).g) * 0.7);
		col = mix(col, col * vec3(0.82, 0.80, 0.72), inside(d + 0.12 + e * 0.1, 0.07, px) * 0.75);
		col = mix(col, hall, m * 0.97);
		col *= 1.0 - 0.22 * rim(d, 0.08) * m;
		col = mix(col, BLACK, ink(d, px, 2.0) * smoothstep(0.26, 0.50, tork) * 0.78);
	}

	// Bar jord: gårdsplanen kring husen, skrothögen och åkern
	float bart = max(max(max(c.b - 0.30 + e * 0.34, b.r - 0.34 + e * 0.24), max(c.g - 0.21 + e * 0.12, cq.a - 0.44 + e * 0.42)),
		max(max(stig - 0.585 + e * 0.17, vagar.g - 0.53 + e * 0.065), b.a - 0.31 + e * 0.31));
	vec3 mark = vec3(0.0);
	if (bart > -max(smal, 0.05)) mark = pigment(jord, har, k, n); // något av det som följer syns här
	d = c.b - 0.30 + e * 0.34;
	m = inside(d, 0.03, px);
	col = mix(col, mix(col, mark, 0.5) * vec3(0.98, 1.0, 0.92), m * smoothstep(-0.05, 0.35, d + 0.12));
	d = b.r - 0.34 + e * 0.24;
	m = inside(d, 0.03, px);
	col = mix(col, col * vec3(0.86, 0.82, 0.68), inside(d + 0.10 + e * 0.1, 0.08, px) * 0.7);
	col = mix(col, mix(col, mark * 0.92, 0.55), m);
	col = mix(col, mark * 0.80, inside(d - 0.14 + e * 0.2, 0.03, px) * 0.6);
	d = c.g - 0.21 + e * 0.12;
	m = inside(d, 0.01, px);
	col = mix(col, mark * vec3(0.86, 0.82, 0.78), m * 0.96);
	col *= 1.0 - 0.25 * rim(d, 0.06) * m;

	// Landsvägen: grus med två hjulspår och en grässträng i mitten
	float grusat = 0.0; // hur mycket grus eller bar jord som syns här, för nattens färg
	d = landsvag - 0.40 + e * 0.12;
	if (max(d, d + 0.09 + e * 0.1) > -max(smal, 0.05)) {
		m = inside(d, 0.012, px);
		vec3 vag = pigment(grus, har, k, n);
		float spar = smoothstep(0.05, 0.015, abs(landsvag - 0.555 + e * 0.03));
		vag *= 1.0 - 0.17 * spar;
		float strang = smoothstep(0.625, 0.655, landsvag + e * 0.07);
		vag = mix(vag, gront * 0.94, strang * 0.62);
		col = mix(col, col * vec3(0.90, 0.85, 0.72), inside(d + 0.09 + e * 0.1, 0.05, px) * 0.7);
		col = mix(col, vag, m * 0.95);
		grusat = m * (1.0 - 0.3 * strang) * 0.85;
		col *= 1.0 - 0.16 * rim(d, 0.05) * m;
	}

	// Slitet gräs: stigrutorna vid sidan av själva stigen. Kort, gulnat gräs med jordfläckar.
	d = cq.a - 0.44 + e * 0.42;
	if (d > -max(smal, 0.07)) {
		m = inside(d, 0.07, px);
		col = mix(col, col * vec3(1.00, 0.95, 0.80), m * 0.75);
		float flack = smoothstep(0.50, 0.66, korn(har, 3.7, vec2(0.43), grov).b * 0.75 + l.b * 0.25 + cq.a * 0.06);
		col = mix(col, mark * vec3(0.96, 0.94, 0.84), flack * smoothstep(-0.02, 0.25, d) * 0.55);
	}

	// Stigen: trasig jordkant, ljus upptrampad mitt, bläck här och där
	d = stig - 0.585 + e * 0.17;
	if (max(d, d + 0.10 + e * 0.14) > -max(smal, 0.07)) {
		m = inside(d, 0.010, px);
		col = mix(col, col * vec3(0.88, 0.85, 0.70), inside(d + 0.10 + e * 0.14, 0.07, px) * 0.6);
		col = mix(col, mark * vec3(0.90, 0.89, 0.80), m * 0.80);
		col *= 1.0 - 0.13 * rim(d, 0.05) * m;
		// Där många stigar möts nöts marken ojämnt: gräset står kvar i flikar.
		float flik = smoothstep(0.80, 0.98, stig) * smoothstep(0.47, 0.72, korn(har, 4.7, vec2(0.23), grov).b * 0.6 + l.g * 0.2 + tork * 0.25);
		float mitt = stig - 0.672 + e * 0.20 - flik * 0.32;
		float mm = inside(mitt, 0.010, px);
		col = mix(col, mix(mark, vec3(0.88, 0.78, 0.54), 0.70), mm * 0.68);
		col *= 1.0 - 0.09 * rim(mitt, 0.04) * mm;
		grusat = max(grusat, mm * 0.7);
		col = mix(col, gront * 0.86, smoothstep(0.25, 0.95, flik + e * 0.35) * m * 0.50);
		col = mix(col, BLACK, ink(d, px, 1.3) * smoothstep(0.57, 0.70, tork) * 0.42 * (1.0 - smoothstep(0.80, 0.95, landsvag + stig)));
	}

	// Grusvägen: krattat, ljust grus med rak kant och en smal rand jord utanför. Kantstenen strös ut av TerrainProps.
	d = vagar.g - 0.585 + e * 0.035;
	if (max(d, d + 0.055 + e * 0.03) > -max(smal, 0.05)) {
		m = inside(d, 0.008, px);
		vec3 singel = mix(pigment(grus, har, k, n), vec3(0.87, 0.84, 0.76), 0.52);
		singel *= mix(0.95, 1.04, l.r);
		singel *= 1.0 - 0.07 * smoothstep(0.52, 0.70, korn(har, 1.7, vec2(0.13), grov).b);
		col = mix(col, mark * vec3(0.80, 0.78, 0.70), inside(d + 0.055 + e * 0.03, 0.03, px) * 0.62);
		col = mix(col, singel, m);
		grusat = max(grusat, m);
		col *= 1.0 - 0.12 * rim(d, 0.045) * m;
		col = mix(col, BLACK, ink(d, px, 1.5) * smoothstep(0.42, 0.58, tork) * 0.50);
	}

	// Hit är allt målat: det beror bara på kartan och på hur nära man är. Resten ändras med klockan, vädret, vinden och skuggorna.
	float oppet_gras = smoothstep(0.02, -0.10, bart) * (1.0 - smoothstep(0.24, 0.42, a.b)) * (1.0 - bergm); // där byn syns i gräset
	float flackar = smoothstep(0.36, 0.64, texture(brus, har / 23.0 + 0.09).g + e * 0.10); // vilken av klockans två laveringar
#endif
#if !defined(LAGRAD) && !defined(FARG) && !defined(MASK)
	float upptrampat = max(max(smoothstep(0.52, 0.64, max(stig, vagar.g)), smoothstep(0.36, 0.46, landsvag)), 0.42 * smoothstep(0.30, 0.75, c.b + e * 0.40)); // gårdsplanen är mest gräs
	float glest = smoothstep(0.55, 0.30, a.b); // inne i skogen står inga pölar
	float dimlagt = 0.30 + 0.50 * smoothstep(0.2, 0.7, a.r) + 0.75 * smoothstep(0.1, 0.6, b.a) + 0.55 * smoothstep(0.2, 0.7, a.a); // där diset samlas
#endif
#ifdef MALAR
#ifdef FARG
	COLOR = vec4(col, e / E_VIDD + 0.5);
#endif
#ifdef MASK
	COLOR = vec4(bergm, grusat, oppet_gras, flackar);
#endif
#ifdef VADER
	COLOR = vec4(upptrampat, glest, (dimlagt - 0.30) / 1.80, 1.0);
#endif
#else
#ifdef LAGRAD
	float upptrampat = 0.0, glest = 1.0, dimlagt = 0.0;
	if (dag_sak.a > 0.0 || dag_himmel.a > 0.0) {
		vec3 malat2 = texelFetch(malad2, plats, 0).rgb;
		upptrampat = malat2.r;
		glest = malat2.g;
		dimlagt = malat2.b * 1.80 + 0.30;
	}
#endif

	// Vattnet: fuktig strand, grunt vatten där bottnen syns, djup, och krusningar som andas mot stranden
	float vatten_har = 0.0; // hur mycket vatten som syns här, för kullarnas ljus
	float oppet = 0.0; // 0 vid stranden till 1 en bit ut, för det som speglar sig
#ifdef RAKNAR
#ifdef LAGRAD
	float d;
	float m;
#endif
	d = b.a - 0.44 + e * 0.19;
	if (max(d, d + 0.13 + e * 0.12) > -max(smal, 0.05)) {
#ifdef LAGRAD
		mark = pigment(jord, har, k, n);
#endif
		float svall = sin(vind_tid * 0.75 + l.g * 23.0 + tork * 5.0); // -1 till 1, olika längs stranden
		float strand = inside(d + 0.13 + e * 0.12, 0.05, px);
		col = mix(col, mix(col, mark * vec3(0.72, 0.72, 0.62), 0.75), strand * 0.72);
		// Den som nyss har varit under vatten är mörkast
		col *= 1.0 - 0.17 * strand * smoothstep(-0.055, -0.020, d + 0.012 * svall);
		m = vatten_har = inside(d, 0.014, px);
		vec3 sjo = pigment(vatten, har, k, n);
		float djup = smoothstep(0.0, 0.50, d + e * 0.15);
		sjo = mix(sjo * vec3(1.10, 1.10, 0.96) + vec3(0.03, 0.05, 0.0), sjo * vec3(0.84, 0.87, 0.83), djup);
		// Gråare och grönare än bilden: skogsvatten, och inte det starkaste på kartan
		sjo = mix(sjo, dot(sjo, vec3(0.30, 0.56, 0.14)) * vec3(0.93, 1.03, 1.00), 0.28);
		// Ytterst är vattnet så grunt att sanden lyser igenom, och laveringen tunnas ut mot land
		sjo = mix(sjo, mark * vec3(0.66, 0.78, 0.68), 0.62 * (1.0 - smoothstep(-0.01, 0.105, d + e * 0.05 + 0.010 * svall)));
		float ring = smoothstep(0.016, 0.004, abs(d - 0.072 + e * 0.06 + 0.016 * svall)) * smoothstep(0.42, 0.62, tork)
			+ smoothstep(0.012, 0.003, abs(d - 0.150 + e * 0.05 + 0.011 * svall)) * smoothstep(0.58, 0.70, l.b + tork * 0.35);
		sjo = mix(sjo, vec3(0.90, 0.94, 0.90), clamp(ring, 0.0, 1.0) * (0.42 - 0.14 * svall));
		col = mix(col, sjo, m);
		col *= 1.0 - 0.17 * rim(d, 0.035) * m;
		col = mix(col, BLACK, ink(d, px, 1.8) * smoothstep(0.34, 0.56, tork) * 0.56);
		oppet = m * smoothstep(0.06, 0.34, d + e * 0.10);
	}
#endif

	// Slagskuggorna och molnens, ur ljuskartan. Kanten vandrar lite med bruset, som när penseln drar, och pigmentet
	// samlas i den. Hur de läggs på kullens egen skuggsida står vid ljuset, längre ner.
	vec2 darr = ruta + (texture(brus, har / 3.1 + 0.27).rg - 0.5) * 0.10;
	vec2 steg = 1.0 / (vec2(textureSize(kast, 0)) * kastkarta.zw); // en bildpunkt på ljuskartan, i rutor
	vec4 k0 = kast_i(darr);
	vec4 k1 = (k0 * 2.0 + kast_i(darr + vec2(steg.x, 0.0)) + kast_i(darr - vec2(steg.x, 0.0)) + kast_i(darr + vec2(0.0, steg.y)) + kast_i(darr - vec2(0.0, steg.y))) / 6.0;
	float skarpt = clamp(dag_sol.w * 1.15, 0.0, 1.0);
	float slag = smoothstep(0.30, 0.66, k1.r + e * 0.10);
	float moln = smoothstep(0.08, 0.92, k1.b + e * 0.25);
	// Så mycket av himlen och solen som är skymd här: det blöta speglar mindre ljus i en skugga, precis som marken runt om
	float skymt = max(slag * skarpt, moln * dag_sol.w * 0.8);

	// Blött efter regnet: gräset mättas och mörknar, stigar och jord blir bruna och blanka, och i sänkorna och på det upptrampade står
	// vattnet kvar i pölar som speglar himlen. Sedan torkar det fläckvis: krönen och det ljusa gruset först, kring pölarna sist. Pölarna
	// krymper inåt mot sin djupaste punkt.
	float blot = dag_sak.a;
	vec2 form = lutning(ruta);
	float sta = 0.0;
	float vid_pol = 0.0; // gräset närmast en pöl, som står i vatten
	if (blot > 0.0) {
		float trampat = upptrampat;
		float pol = texture(brus, har / vec2(8.4, 4.4) + 0.19).r * 0.82 + texture(brus, har / vec2(2.9, 1.7) + 0.57).g * 0.18;
		float lagt = pol - clamp(form.y * 0.02, -0.04, 0.10); // högt där vattnet samlas
		float grans = mix(0.90, mix(0.76, 0.655, trampat), mix(blot * blot, blot, trampat)); // gräset suger upp sina fortare
		// Fuktigt överallt så länge det regnar. När det torkar drar sig det mörka tillbaka mot pölarna, i fläckar med kant.
		float torr = (1.0 - blot) * 0.62 + 0.10 - (lagt - 0.30) * 0.85 + e * 0.10;
		float vat = min(1.0, blot * 4.0) * (1.0 - smoothstep(-0.05, 0.09, torr) * smoothstep(1.0, 0.86, blot));
		vat = mix(mix(blot, vat, 0.35), max(vat, blot * 0.30), trampat) * (1.0 - vatten_har); // i gräset syns fläckarna knappt
		col = mix(col, col * mix(vec3(0.90, 0.94, 0.90), vec3(0.74, 0.73, 0.77), trampat) - 0.02, vat);
		col *= 1.0 - 0.07 * rim(-torr + 0.04, 0.12) * smoothstep(1.0, 0.86, blot) * smoothstep(0.0, 0.25, blot) * trampat * (1.0 - vatten_har);
		// Det blöta gruset och den blöta jorden är blanka: himlen ligger på dem i tunna, vågräta penseldrag. Gräset är inte det.
		if (vat * trampat > 0.03) {
			float glans = smoothstep(0.53, 0.70, textureLod(brus, har / vec2(2.3, 0.62) + 0.83, grov + 0.2).g * 0.75 + l.b * 0.25) * vat * trampat;
			col = mix(col, dag_himmel.rgb * vec3(0.90, 0.93, 0.95), glans * (0.30 - 0.09 * dag_blixt) * (1.0 - 0.6 * skymt));
		}
		float d2 = lagt - grans;
		sta = inside(d2, 0.008, px) * (1.0 - vatten_har) * glest;
		vid_pol = smoothstep(-0.13, -0.02, d2);
		vec3 spegel = mix(dag_himmel.rgb, col, 0.42 + 0.34 * skymt + 0.12 * blast.x) * vec3(0.82, 0.89, 0.94) * mix(0.80, 1.05, smoothstep(0.0, 0.07, d2 + e * 0.02));
		spegel += 0.10 * (1.0 - 0.7 * skymt) * smoothstep(0.010, 0.0, abs(d2 - 0.035));
		col = mix(col, spegel, sta * 0.66);
		col *= 1.0 - 0.16 * rim(d2, 0.02) * sta;
	}
	// Vattnet tar himlens färg, och i regnet slår dropparna ringar i det och i pölarna.
	col = mix(col, col * mix(vec3(1.0), dag_himmel.rgb * 1.12, 0.6), vatten_har);
	float yta = max(vatten_har, sta);
	if (dag_mark2.a > 0.0 && yta > 0.0) {
		float slar = yta * (droppringar(ruta, 0.0) + droppringar(ruta * 1.31 + 7.3, 0.41));
		col = mix(col, vec3(0.93, 0.96, 0.95), clamp(slar, 0.0, 1.0) * 0.50);
	}

	// Byn över gräset: där den går fram vänder stråna den ljusa sidan upp, i drag som ligger stilla i marken medan byn vandrar över
	// dem. Ingenting flyttar sig, det är bara ljuset som gör det, så marken gungar inte. Mellan byarna syns ingenting. Blött gräs är
	// tungt och ljusnar knappt, och det som står i vatten vid en pöl inte alls: där krusar samma by vattnet i stället.
	if (blast.x > 0.03) {
		if (yta > 0.0) {
			// Korta kammar i vågräta penseldrag, som rör sig med vindens klocka. De följer inte dess håll: då skulle de rusa iväg när
			// den vrider sig. På långt håll är de för små för att ritas
			vec2 b2 = textureLod(brus, har / vec2(2.1, 0.9) + 0.61, max(0.0, grov)).rg;
			float kam = sin(ruta.y * 34.0 + ruta.x * 4.0 - vind_nu.w * 3.0 + b2.r * 8.0);
			float krusat = (sta + 0.7 * vatten_har) * smoothstep(0.03, 0.45, blast.x) * smoothstep(0.38, 0.56, b2.g + 0.10 * blast.x) * smoothstep(0.22, 0.45, px);
			col *= 1.0 + krusat * (0.10 * smoothstep(0.35, 0.95, -kam) * (1.0 - 0.6 * skymt) - 0.10 * smoothstep(0.35, 0.95, kam));
		}
		float graset = oppet_gras * (1.0 - vatten_har) * (1.0 - sta) * (1.0 - vid_pol) * (1.0 - 0.7 * blot);
		if (graset > 0.0) {
			float drag = textureLod(brus, har / vec2(2.6, 0.9) + 0.37, grov - log2(0.9)).g;
			float vag = sin(blast.y + e * 3.0 + l.b * 7.0); // fronten är bruten, så att den inte blir ett streck tvärs över ängen
			float byn = blast.x / max(vind_nu.z, 0.05);
			// Korta drag med kant, som strån, och inte en ljus fläck som ett moln
			float ljusa = smoothstep(0.0, 0.13, byn * (0.52 + 0.17 * vag) * (0.80 + 0.20 * vind_nu.z) - drag);
			col *= 1.0 + vec3(0.078, 0.074, 0.018) * ljusa * graset * vind_nu.z;
		}
	}

	// Ljuset. Kullarna: den sida som vetter mot solen blir varm och ljus, den andra sval och mörk, som två laveringar.
	// Vattnet ligger plant och tar inget ljus av lutningen.
	// Båda är former med kant, som allt annat i målningen, och inte en mjuk toning: annars går de inte att skilja
	// från gräsets egna solfläckar. Inne i formen blir det mörkare ju brantare det är.
	form *= ljus_styrka * (1.0 - vatten_har);
	float sol = smoothstep(0.07, 0.20, form.x + e * 0.05) * (0.55 + 0.45 * clamp(form.x / 0.45, 0.0, 1.0));
	float skugga = smoothstep(0.09, 0.24, -form.x + e * 0.05) * (0.55 + 0.45 * clamp(-form.x / 0.60, 0.0, 1.0));

	sol *= (1.0 - slag * skarpt) * (1.0 - 0.6 * moln * dag_sol.w);
	float kastad = slag * skarpt * 0.92;
	float vatt = 1.0 - 0.42 * vatten_har; // en skugga på vatten är tunn: mest av ljuset kommer från himlen i ytan
	float morkt = max(skugga, max(kastad, moln * dag_sol.w * MOLNSKUGGA)) * vatt;
	// På kullens skuggsida når solen ändå fram, fast snett, och det är det sista av den som huset tar: en tunnare lavering ovanpå
	// kullens. Gällde bara den mörkaste av de två försvann husets skugga där, och kvar blev kanten som en kontur.
	float dubbelt = min(skugga, kastad) * SKUGGA_I_SKUGGA * vatt;
	// Sten tar ljuset blekare än gräs: annars blir berget sandgult i solen.
	col *= mix(vec3(1.0), mix(ljus_farg, vec3(1.13, 1.11, 1.03), bergm), sol);
	col *= mix(vec3(1.0), skugg_farg, morkt) * mix(vec3(1.0), skugg_farg, dubbelt);
	// Pigmentet samlas i skuggans kant, där laveringen torkade.
	col *= 1.0 - 0.07 * rim(-form.x - 0.09 + e * 0.05, 0.16);
	if (slag * skarpt > 0.0) {
		float r = 0.07;
		float vid = (kast_i(darr + vec2(r, r)).r + kast_i(darr + vec2(-r, r)).r + kast_i(darr + vec2(r, -r)).r + kast_i(darr - vec2(r, r)).r) * 0.25;
		col *= 1.0 - 0.13 * slag * skarpt * smoothstep(0.02, 0.45, 1.0 - vid);
	}
	col *= 1.0 - 0.02 * dag_sol.w * rim(k1.b + e * 0.45 - 0.25, 0.5);
	// Krönen torkar och bleks i solen, och i sänkorna står gräset saftigt och mörkt.
	col *= mix(vec3(1.0), mix(vec3(1.10, 1.07, 0.90), vec3(1.05, 1.04, 1.00), bergm), smoothstep(0.4, 5.0, form.y));
	col *= mix(vec3(1.0), vec3(0.86, 0.92, 0.88), smoothstep(0.4, 5.0, -form.y));
	// Gläntans solfläckar är gula redan i målningen. Med låg sol och ett torrt krön ovanpå blev de neongula, och i sjätte speltestet
	// såg de ut som utritade åkrar. Det som redan är gult får därför mindre av solens värme. Formen och ljusheten är desamma.
	float solgult = sol * (1.0 - bergm) * (1.0 - vatten_har) * smoothstep(0.42, 0.66, 1.0 - col.b / max(col.g, 0.001));
	col *= mix(vec3(1.0), vec3(0.91, 0.985, 1.24), solgult);

	// Klockans färger: två laveringar som flyter i varandra i stora fläckar, och varmt där en lampa lyser.
	vec3 ton = mix(dag_mark.rgb, dag_mark2.rgb, flackar);
	ton = mix(ton, dag_himmel.rgb * 1.05, vatten_har * 0.35 * dag_mark.a);
	if (dag_lampa.a > 0.0) {
		float lampa = smoothstep(0.05, 0.16, k1.g + e * 0.05) * 0.26 + smoothstep(0.26, 0.42, k1.g + e * 0.07) * 0.28 + k1.g * 0.42;
		ton = mix(ton, dag_lampa.rgb, clamp(lampa, 0.0, 1.0) * dag_lampa.a);
	}
	// Ljust grus och bar jord blir inte blå om natten som gräset. Då såg vägen ut som en å genom gården.
	grusat *= 1.0 - vatten_har;
	ton = mix(ton, dot(ton, vec3(0.30, 0.56, 0.14)) * vec3(0.93, 0.96, 1.03), grusat * dag_mark.a * 0.85 * (1.0 - clamp(k1.g, 0.0, 1.0)));
	// Kvällens gula ljus på blått vatten blir olivgrönt. Färgen kommer i stället från himlen i ytan, längre ner.
	float varm = clamp((dag_himmel.r - dag_himmel.b) * 3.2, 0.0, 1.0);
	ton = mix(ton, dot(ton, vec3(0.30, 0.56, 0.14)) * vec3(0.99, 0.985, 1.04), vatten_har * varm * 0.70 * (1.0 - clamp(k1.g, 0.0, 1.0)));
	// Vattnet är blått från början. Med nattens blå ovanpå blev det ultramarint.
	ton = mix(ton, dot(ton, vec3(0.30, 0.56, 0.14)) * vec3(0.89, 0.99, 1.07), vatten_har * dag_mark.a * 0.85 * (1.0 - clamp(k1.g, 0.0, 1.0)));
	col = skumt(col, 0.42 * (1.0 - clamp(k1.g, 0.0, 1.0)) * (1.0 - 0.5 * grusat) * (1.0 - 0.75 * vatten_har)) * ton;

	// Det som speglar sig: himlen i breda, vågräta laveringar som driver sakta, starkast i gryningen och skymningen, och mörkt av skogen
	// som står ovanför. I regnet slås bilden sönder.
#ifdef RAKNAR
	if (vatten_har > 0.0) {
		float drift = vind_tid * 0.0055, hel = 1.0 - 0.60 * dag_mark2.a;
		float skymning = 4.0 * dag_mark.a * (1.0 - dag_mark.a);
		float lav = textureLod(brus, har / vec2(29.0, 9.5) + vec2(drift, 0.31), grov - 3.2).r * 0.80 + textureLod(brus, har / vec2(9.0, 1.7) + vec2(-1.8 * drift, 0.66), grov - 0.8).g * 0.20;
		float krus = textureLod(brus, har / vec2(3.1, 0.75) + vec2(0.0, 2.5 * drift), grov + 0.4).b - 0.5;
		vec2 upp = vec2(krus * 0.50, krus * 0.30);
		float trad = max(smoothstep(0.34, 0.62, textureLod(falt_a, (q + upp - vec2(0.0, 0.9)) / karta, 0.0).b), 0.75 * smoothstep(0.34, 0.62, textureLod(falt_a, (q + upp * 1.6 - vec2(0.0, 1.8)) / karta, 0.0).b));
		float himmel = smoothstep(0.34, 0.68, lav + e * 0.06) * (1.0 - 0.75 * trad);
		col = mix(col, col * vec3(0.63, 0.73, 0.66), trad * 0.62 * hel * vatten_har);
		// Kvällshimlen är rosa i kanterna och gul där den är som ljusast
		vec3 sky = dag_himmel.rgb * mix(vec3(0.94, 0.95, 0.97), mix(vec3(0.96, 0.88, 0.87), vec3(1.02, 1.00, 0.84), smoothstep(0.46, 0.72, lav + e * 0.08)), varm);
		col = mix(col, sky, himmel * oppet * hel * (1.0 - 0.6 * skymt) * (1.0 - 0.45 * blast.x) * (0.15 + 0.20 * varm + 0.12 * skymning));
		// Solen lågt över sjön: korta, ljusa penseldrag som kommer och går
		float lag_sol = dag_sol.w * (1.0 - smoothstep(0.42, 0.72, dag_sol.z)) * (1.0 - max(slag, 0.8 * moln)) * hel;
		if (lag_sol > 0.0) {
			float g1 = textureLod(brus, har / vec2(2.1, 0.30) + vec2(9.0 * drift, 0.0), grov + 1.7).r, g2 = textureLod(brus, har / vec2(2.9, 0.37) + vec2(-7.0 * drift, 0.4), grov + 1.4).g;
			col = mix(col, min(dag_himmel.rgb * vec3(1.06, 1.05, 1.02), vec3(1.0)), smoothstep(0.565, 0.60, (g1 + g2) * 0.5) * smoothstep(0.44, 0.60, lav) * oppet * lag_sol * (1.0 - trad) * 0.70);
		}
	}
#endif

	// Morgondiset ligger lågt: över vattnet, myren och ängarna och i sänkorna, i slöjor som driver.
	if (dag_himmel.a > 0.0) {
		float lagt = dimlagt - 0.10 * form.y;
		float sloja = smoothstep(0.36, 0.74, k0.a + lagt * 0.20 - 0.08) * clamp(lagt, 0.0, 1.0);
		// Över öppet vatten är slöjan tunnare: det speglar redan samma himmel, och en hel sjö i dis såg ut som betong.
#ifdef RAKNAR
		sloja *= 1.0 - 0.55 * smoothstep(0.1, 0.6, b.a);
#endif
		col = mix(col, dag_himmel.rgb, sloja * dag_himmel.a * 0.66);
	}

	// Målningens kant: färgen slutar ojämnt mot pappret
	float kant = min(kvar.x, kvar.y) + malat + e * 0.9;
	float mal = inside(kant, 0.02, px);
	col *= 1.0 - 0.14 * rim(kant, 0.18);
	COLOR = vec4(col, mal);
#endif
}
