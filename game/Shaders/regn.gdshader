// Sommarregnet: glesa, sneda streck dragna med en spetsig pensel, ljusa mot marken. De ligger fast i kartan när den flyttas
// och är så tunna att folket syns rakt igenom. De ritas bara medan det regnar.
shader_type canvas_item;
render_mode unshaded;

#include "dygn.gdshaderinc"

uniform vec2 plats;         // kamerans läge i skärmens enheter, så att regnet inte följer med när kartan dras
uniform vec2 matt = vec2(1280.0, 720.0);
uniform float regn = 0.0;
uniform float tid = 0.0;
uniform float lutar = 0.16; // hur mycket vinden för med sig dropparna åt höger

float hash(vec2 p) {
	vec3 q = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973));
	q += dot(q, q.yzx + 33.33);
	return fract((q.x + q.y) * q.z);
}

// Ett lager droppar: rutor med högst ett streck i var, som faller.
float lager(vec2 p, vec2 ruta, float fart, float andel, float tjock, float fro) {
	float kolumn = floor(p.x / ruta.x);
	p.y -= tid * fart * (0.85 + 0.3 * hash(vec2(kolumn, fro)));
	p.y += hash(vec2(kolumn, fro + 3.0)) * ruta.y;
	vec2 cell = vec2(kolumn, floor(p.y / ruta.y));
	vec2 i = vec2(p.x - kolumn * ruta.x, p.y - cell.y * ruta.y);
	float finns = step(hash(cell + fro), andel);
	float mitt = ruta.x * (0.2 + 0.6 * hash(cell + fro + 7.0));
	float langd = ruta.y * (0.22 + 0.24 * hash(cell + fro + 11.0));
	float ner = clamp(i.y / langd, 0.0, 1.0);
	// Spetsigt upptill och tjockast nära slutet, som ett penseldrag
	float bredd = tjock * smoothstep(0.0, 0.85, ner) * (1.0 - smoothstep(0.94, 1.0, ner));
	return finns * smoothstep(0.7, -0.3, abs(i.x - mitt) - bredd) * step(0.001, bredd) * step(i.y, langd);
}

void fragment() {
	vec2 p = UV * matt + plats;
	p.x -= UV.y * matt.y * lutar; // räknat från bildens överkant: annars far allt åt sidan när vinden ändrar sig
	float nara = lager(p, vec2(46.0, 210.0), 980.0, 0.50 * regn, 0.75, 1.0);
	float langre = lager(p * 1.0 + 300.0, vec2(27.0, 130.0), 720.0, 0.55 * regn, 0.45, 5.0);
	vec3 farg = mix(vec3(0.93, 0.96, 0.97), dag_himmel.rgb * 1.15, 0.35);
	COLOR = vec4(farg, clamp(nara * 0.34 + langre * 0.20, 0.0, 0.4));
}
