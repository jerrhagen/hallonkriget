// Världen som är ritad i färre punkter (WorldSurface.cs), förstorad till hela skärmen, och pappret över den i samma drag.
// Förstoringen är en bikubisk (Catmull-Rom) med fem läsningar: konturerna blir tydligare än med vanlig utjämning, och inget blir taggigt.
shader_type canvas_item;
render_mode blend_disabled, unshaded;

#include "papper.gdshaderinc"

vec3 stor(sampler2D bild, vec2 uv, vec2 punkt) {
	vec2 p = uv / punkt;
	vec2 mitt = floor(p - 0.5) + 0.5;
	vec2 f = p - mitt;
	vec2 w0 = f * (-0.5 + f * (1.0 - 0.5 * f));
	vec2 w1 = 1.0 + f * f * (-2.5 + 1.5 * f);
	vec2 w2 = f * (0.5 + f * (2.0 - 1.5 * f));
	vec2 w3 = f * f * (-0.5 + 0.5 * f);
	vec2 w12 = w1 + w2;
	vec2 t0 = (mitt - 1.0) * punkt, t3 = (mitt + 2.0) * punkt, t12 = (mitt + w2 / w12) * punkt;
	// Hörnen betyder så gott som ingenting och läses inte
	vec4 s = vec4(textureLod(bild, vec2(t12.x, t0.y), 0.0).rgb, 1.0) * (w12.x * w0.y)
		+ vec4(textureLod(bild, vec2(t0.x, t12.y), 0.0).rgb, 1.0) * (w0.x * w12.y)
		+ vec4(textureLod(bild, t12, 0.0).rgb, 1.0) * (w12.x * w12.y)
		+ vec4(textureLod(bild, vec2(t3.x, t12.y), 0.0).rgb, 1.0) * (w3.x * w12.y)
		+ vec4(textureLod(bild, vec2(t12.x, t3.y), 0.0).rgb, 1.0) * (w12.x * w3.y);
	return clamp(s.rgb / s.a, 0.0, 1.0);
}

void fragment() {
	COLOR = vec4(stor(TEXTURE, UV, TEXTURE_PIXEL_SIZE) * papper(FRAGCOORD.xy, SCREEN_UV), 1.0);
}
