// Vinden över gården, lika för alla skuggare: samma formler som game/View/Wind.cs, som också bestämmer hur mycket och åt vilket
// håll det blåser. Ändras något här ska Wind.cs ändras likadant. Så här använder man den:
//     vind(p)          hur mycket det blåser i en punkt på kartan (världspixlar), nära 0 till ungefär 1
//     vind_nu.x        åt höger i bild (över noll) eller åt vänster (under noll)
//     gung(p, takt)    hur långt något lutar just nu, med tecken: gånger så många pixlar i sidled per pixel höjd
//     stra(p, takt)    samma för säd, gräs och vass, som böjer sig i vågor när en by går över fältet
//     bolja(p)         hur mycket av byn som är här, 0 i lä: för det som bara ska synas när en by går fram
//     trad(p, takt)    ett träd: stilla när det är lugnt, en lång sakta gungning i byn
global uniform float vind_tid; // speltid i sekunder, för det som fladdrar: vinden stannar när spelet pausas
global uniform vec4 vind_nu;   // xy dit det blåser på kartan, z hur mycket (0 till 1), w hur långt krusningen har gått
global uniform vec4 vind_fas;  // hur långt var och en av de fyra vågorna i byarna har gått
global uniform vec4 vind_by;   // x hur byigt det är just nu: under noll är byarna få och små. y om trädens löv och grenar rör sig var för sig (0 på en långsam platta)

// Byn i en punkt: 0 i lä, 1 mitt i den. Fyra långa vågor som driver med vinden, och bara topparna av dem är en by.
float by(vec2 p) {
	vec4 vagor = sin(p.x * vec4(0.0021, 0.0015, -0.0037, 0.0050) + p.y * vec4(0.0008, -0.0021, 0.0024, 0.0036) - vind_fas);
	return smoothstep(0.10, 0.75, dot(vagor, vec4(0.32, 0.28, 0.22, 0.18)) + vind_by.x);
}

// Vindens styrka i en punkt (världspixlar): nära 0 en stilla kväll, ungefär 1 mitt i en by före regnet.
float vind(vec2 p) {
	return vind_nu.z * (0.50 + 0.65 * by(p));
}

// Byn för sig, gånger styrkan: 0 där det bara blåser jämnt.
float bolja(vec2 p) {
	return vind_nu.z * by(p);
}

// Krusningen som går genom säd och gräs med vinden: vågens läge i en punkt. Dess sinus är vågen, 1 där stråna ligger lägst.
// Fronterna är inte raka.
float krusning(vec2 p) {
	vec2 q = p - vec2(6000.0, 4000.0);
	float tvars = dot(q, vec2(-vind_nu.y, vind_nu.x));
	return dot(q, vind_nu.xy) / 40.0 - vind_nu.w + 1.1 * sin(tvars / 150.0 + q.x / 610.0) + 0.7 * sin(tvars / 67.0 - q.y / 390.0);
}

// Hur långt en mjuk sak lutar just nu: med vinden, och med ett litet dallr som är olika för varje sak.
float gung(vec2 p, float takt) {
	float v = vind(p);
	return v * vind_nu.x * 0.85 + (0.02 + 0.30 * v) * sin(vind_tid * takt + p.x * 0.043 + p.y * 0.071);
}

// Säd, gräs och vass: byn lägger dem, och krusningen går igenom dem i vågor. Utan by lutar de bara lite och dallrar.
float stra(vec2 p, float takt) {
	float b = by(p), v = vind_nu.z * (0.50 + 0.65 * b);
	return vind_nu.x * (0.62 * v + vind_nu.z * (0.07 + 0.42 * b) * sin(krusning(p))) + (0.02 + 0.07 * v) * sin(vind_tid * takt + p.x * 0.043 + p.y * 0.071);
}

// Ett träd: det lutar lite med vinden och gungar långsamt, mest när en by går igenom det. Två svängningar, så att takten inte räknas.
float trad(vec2 p, float takt) {
	float b = by(p), f = p.x * 0.043 + p.y * 0.071;
	return vind_nu.z * (vind_nu.x * (0.24 + 0.56 * b) + (0.15 + 0.40 * b) * (sin(vind_tid * takt + f) + 0.38 * sin(vind_tid * takt * 1.71 + f * 2.3)));
}

// Ett träd rör sig i kronan och stammen står. h är höjden över foten i 2x-pixlar: så långt följer den punkten med.
float krona(float h) {
	return h * h / (h + 170.0);
}
