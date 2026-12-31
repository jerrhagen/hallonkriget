// Världen som är ritad i färre punkter (WorldSurface.cs), förstorad till hela skärmen, och pappret över den i samma drag.
// Förstoringen är bikubisk (Catmull-Rom) med fem läsningar: konturerna blir tydligare än med vanlig utjämning, och inget blir taggigt.
shader_type canvas_item;
render_mode blend_disabled, unshaded;

#include "papper.gdshaderinc"

void fragment() {
	vec2 p = UV / TEXTURE_PIXEL_SIZE;
	vec2 mitt = floor(p - 0.5) + 0.5;
	vec2 f = p - mitt;
	vec2 w0 = f * (-0.5 + f * (1.0 - 0.5 * f));
	vec2 w1 = 1.0 + f * f * (-2.5 + 1.5 * f);
	vec2 w2 = f * (0.5 + f * (2.0 - 1.5 * f));
	vec2 w3 = f * f * (-0.5 + 0.5 * f);
	vec2 w12 = w1 + w2;
	vec2 t0 = (mitt - 1.0) * TEXTURE_PIXEL_SIZE, t3 = (mitt + 2.0) * TEXTURE_PIXEL_SIZE, t12 = (mitt + w2 / w12) * TEXTURE_PIXEL_SIZE;
	// Hörnen betyder så gott som ingenting och läses inte. TEXTURE går inte att skicka till en funktion, så allt står här.
	vec4 s = vec4(textureLod(TEXTURE, vec2(t12.x, t0.y), 0.0).rgb, 1.0) * (w12.x * w0.y)
		+ vec4(textureLod(TEXTURE, vec2(t0.x, t12.y), 0.0).rgb, 1.0) * (w0.x * w12.y)
		+ vec4(textureLod(TEXTURE, t12, 0.0).rgb, 1.0) * (w12.x * w12.y)
		+ vec4(textureLod(TEXTURE, vec2(t3.x, t12.y), 0.0).rgb, 1.0) * (w3.x * w12.y)
		+ vec4(textureLod(TEXTURE, vec2(t12.x, t3.y), 0.0).rgb, 1.0) * (w12.x * w3.y);
	vec3 farg = clamp(s.rgb / s.a, 0.0, 1.0);
	// Utan papper ska det inte heller kosta något.
	if (strength + pigment_noise + vignette > 0.0) farg *= papper(FRAGCOORD.xy, SCREEN_UV);
	COLOR = vec4(farg, 1.0);
}
