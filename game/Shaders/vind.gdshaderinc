// Vinden över gården, lika för alla skuggare: samma formler som game/View/Wind.cs, som också bestämmer hur mycket och åt vilket
// håll det blåser. Ändras något här ska Wind.cs ändras likadant. Så här använder man den:
//     vind(p)          hur mycket det blåser i en punkt på kartan (världspixlar), nära 0 till ungefär 1
//     vind_nu.x        åt höger i bild (över noll) eller åt vänster (under noll)
//     gung(p, takt)    hur långt något lutar just nu, med tecken: gånger så många pixlar i sidled per pixel höjd
//     stra(p, takt)    samma för säd, gräs och vass, som böjer sig i vågor som går över fältet
global uniform float vind_tid; // speltid i sekunder, för det som fladdrar: vinden stannar när spelet pausas
global uniform vec4 vind_nu;   // xy dit det blåser på kartan, z hur mycket (0 till 1), w hur långt krusningen har gått
global uniform vec4 vind_fas;  // hur långt var och en av de fyra vågorna i byarna har gått

// Byn i en punkt: 0 i lä, 1 mitt i den. Fyra långa vågor som driver med vinden.
float by(vec2 p) {
	vec4 vagor = sin(p.x * vec4(0.0021, 0.0015, -0.0037, 0.0050) + p.y * vec4(0.0008, -0.0021, 0.0024, 0.0036) - vind_fas);
	return smoothstep(-0.45, 0.70, dot(vagor, vec4(0.32, 0.28, 0.22, 0.18)));
}

// Vindens styrka i en punkt (världspixlar): nära 0 en stilla kväll, ungefär 1 mitt i en by före regnet.
float vind(vec2 p) {
	return vind_nu.z * (0.28 + 0.87 * by(p));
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

// Säd, gräs och vass: byn lägger dem, och krusningen går igenom dem i vågor.
float stra(vec2 p, float takt) {
	float v = vind(p);
	return v * vind_nu.x * (0.66 + 0.46 * sin(krusning(p))) + (0.02 + 0.07 * v) * sin(vind_tid * takt + p.x * 0.043 + p.y * 0.071);
}

// Ett träd rör sig i kronan och stammen står. h är höjden över foten i 2x-pixlar: så långt följer den punkten med.
float krona(float h) {
	return h * h / (h + 170.0);
}
