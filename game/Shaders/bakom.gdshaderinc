// En rörlig del av ett hus (HousePart) syns inte där något på huset ligger framför den: taket över farstukvisten framför dörren,
// bänken framför sågklingan. Vad som ligger framför räknas ut av art/kit/framfor.py och sätts av HousePart.Behind.
// Allt räknas från husets nedre vänstra hörn, i världspixlar, som det syns i bilden.
const int BAKOM_BITAR = 4;
uniform sampler2D bakom_delar : filter_linear_mipmap, repeat_disable;   // arket med delarna, där lappen ligger
uniform sampler2D bakom_hus : filter_linear_mipmap, repeat_disable;     // husets ark, där bitarna ligger
uniform vec2 bakom_delar_matt = vec2(1.0);   // arkens mått, som inte är bildens när bilderna är lätta (LightPictures)
uniform vec2 bakom_hus_matt = vec2(1.0);
uniform vec2 bakom_x = vec2(1.0, 0.0);   // delens läge just nu
uniform vec2 bakom_y = vec2(0.0, 1.0);
uniform vec2 bakom_o = vec2(0.0);
uniform vec4 lapp_vid = vec4(0.0);       // vänster, överkant, bredd och höjd. Ingen bredd: ingen lapp
uniform vec2 lapp_ark = vec2(0.0);
uniform vec2 lapp_lyft = vec2(0.0);      // så mycket är den lyft i vänstra och högra kanten, i en backe
uniform bool bakom_byggs = false;        // huset byggs eller rivs: lappen gäller bara där den redan är uppsatt (tidkartan)
uniform sampler2D bakom_tid : filter_nearest, repeat_disable;
uniform vec4 bakom_tid_ark;
uniform vec2 bakom_tid_vid;
uniform float bakom_skeden[8];
uniform int bakom_antal = 0;
uniform vec4 bit_vid[BAKOM_BITAR];
uniform vec2 bit_ark[BAKOM_BITAR];
uniform vec2 bit_lyft[BAKOM_BITAR];

vec2 bakom_plats(vec2 punkt) {
	return bakom_x * punkt.x + bakom_y * punkt.y + bakom_o;
}

// Platsen i arket (2×) för det som sitter i vid, eller -1 utanför
vec2 bakom_i_arket(vec2 plats, vec4 vid, vec2 ark, vec2 lyft) {
	vec2 har = plats - vid.xy;
	har.y += mix(lyft.x, lyft.y, har.x / vid.z);
	return any(lessThan(har, vec2(0.25))) || any(greaterThan(har, vid.zw - 0.25)) ? vec2(-1.0) : (ark + har) * 2.0;
}

// Är huset färdigt i en punkt, eller står det råa virket där? Samma tal som i husbygge.gdshader.
float bakom_star(vec2 plats) {
	vec2 q = plats - bakom_tid_vid;
	q.y += mix(lapp_lyft.x, lapp_lyft.y, (plats.x - lapp_vid.x) / lapp_vid.z);
	vec4 t = floor(textureLod(bakom_tid, (bakom_tid_ark.xy + q) / vec2(textureSize(bakom_tid, 0)), 0.0) * 255.0 + 0.5);
	if (t.g > 0.0 && t.g < 85.0 && bakom_skeden[3] >= max((t.g - 1.0) / 79.0, 0.004)) return 1.0;
	int k = int(floor((t.b - 1.0) / 50.0));
	return t.b > 0.0 && bakom_skeden[3 + k] >= max((t.b - 1.0 - float(k) * 50.0) / 49.0, 0.004) ? 1.0 : 0.0;
}

// Hur mycket av delen som syns i en punkt, 1 när inget ligger framför
float bakom_syns(vec2 plats) {
	float syns = 1.0;
	if (lapp_vid.z > 0.0) {
		vec2 i_ark = bakom_i_arket(plats, lapp_vid, lapp_ark, lapp_lyft);
		if (i_ark.x >= 0.0) syns = 1.0 - textureLod(bakom_delar, i_ark / bakom_delar_matt, 0.0).a * (bakom_byggs ? bakom_star(plats) : 1.0);
	}
	for (int i = 0; i < bakom_antal; i++) {
		vec2 i_ark = bakom_i_arket(plats, bit_vid[i], bit_ark[i], bit_lyft[i]);
		if (i_ark.x >= 0.0) syns *= 1.0 - textureLod(bakom_hus, i_ark / bakom_hus_matt, 0.0).a;
	}
	return syns;
}
