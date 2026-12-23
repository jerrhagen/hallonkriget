// Vinden över gården: samma formel som game/View/Wind.cs, så att träden, flaggan, röken och kvarnen
// känner av samma by. Byarna går över kartan som en våg, från vänster och lite nedåt i bilden.
// Ändras något här ska Wind.cs ändras likadant.
global uniform float vind_tid; // speltid i sekunder: vinden stannar när spelet pausas

const vec2 VIND_HALL = vec2(0.943, 0.333);

// Vindens styrka i en punkt (världspixlar): 0,2 i lä till ungefär 1 mitt i en by.
float vind(vec2 p) {
	float fram = dot(p, VIND_HALL);
	float tvars = dot(p, vec2(-VIND_HALL.y, VIND_HALL.x));
	float vag = 0.5 + 0.5 * sin(fram / 330.0 - vind_tid * 1.15 + 0.6 * sin(tvars / 420.0 + vind_tid * 0.13));
	float lugn = 0.62 + 0.38 * sin(fram / 1450.0 - vind_tid * 0.31 + tvars / 900.0);
	return 0.20 + 0.80 * vag * vag * vag * lugn;
}

// Hur långt en mjuk sak lutar just nu: med vinden, och med ett litet dallr som är olika för varje sak.
float gung(vec2 p, float takt) {
	float v = vind(p);
	return v * 0.85 + (0.10 + 0.22 * v) * sin(vind_tid * takt + p.x * 0.043 + p.y * 0.071);
}
