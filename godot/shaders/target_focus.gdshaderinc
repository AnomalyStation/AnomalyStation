// DV1105. Use the visible side of the silhouette. The original alpha and depth tests still clip its centre.
uniform bool focus_hologram = false;
uniform bool focus_outline = false;
uniform sampler2D focus_scene : hint_screen_texture, filter_nearest, repeat_disable;
uniform sampler2D focus_depth : hint_depth_texture, filter_nearest, repeat_disable;

// Integer screen offsets in a two-pixel disc. Include the inner ring so we cannot step over a thin gap.
vec2 focus_offset(int i) {
	float x = (i % 2 == 0) ? -1.0 : 1.0;
	float y = (i % 4 < 2) ? -1.0 : 1.0;
	if (i >= 8) {
		return vec2(x, y);
	}
	float radius = i < 4 ? 2.0 : 1.0;
	return i % 4 < 2 ? vec2(x * radius, 0.0) : vec2(0.0, x * radius);
}

bool focus_outside(vec2 texel, vec2 extent) {
	return texel.x < 0.0 || texel.y < 0.0 || texel.x >= extent.x || texel.y >= extent.y;
}

// A model face can use one swatch, a partial frame, or a constant UV. Its UVs and normal tell us
// nothing about the silhouette. Look for a drop behind this visible fragment in reversed depth.
// Projected depth varies linearly across a triangle. Allow for its slope even at grazing angles.
float focus_mesh_edge(vec2 uv, vec2 viewport, float depth, vec2 slope) {
	float scene = textureLod(focus_depth, uv, 0.0).r;
	if (abs(scene - depth) > max(0.001 * depth, 0.000001)) {
		return 0.0;
	}
	float tolerance = max(0.012 * depth, 0.000001);
	for (int i = 0; i < 12; i++) {
		vec2 delta = focus_offset(i);
		float other = textureLod(focus_depth, uv + delta / viewport, 0.0).r;
		if (depth - other > dot(abs(slope), abs(delta)) + tolerance) {
			// A meeting of two planes can slope away rapidly on the far side too.
			float beyond = textureLod(focus_depth, uv + 2.0 * delta / viewport, 0.0).r;
			if (depth - other > other - beyond + tolerance) {
				return 1.0;
			}
		}
	}
	return 0.0;
}

// Spatial screen textures hold the opaque scene before this pass, transparent objects and grading.
// Invert display RGB. Forward+ and Mobile need the sRGB transfer in both directions.
vec3 focus_inverse(vec3 scene, bool is_srgb) {
	vec3 c = clamp(scene, vec3(0.0), vec3(1.0));
	vec3 display = c;
	if (!is_srgb) {
		display = mix(12.92 * c, 1.055 * pow(c, vec3(1.0 / 2.4)) - vec3(0.055), step(vec3(0.0031308), c));
	}
	// Mid-gray inverts to itself. Choose a contrasting endpoint only on washed-out midtones.
	float chroma = max(display.r, max(display.g, display.b)) - min(display.r, min(display.g, display.b));
	float luma = dot(display, vec3(0.2126, 0.7152, 0.0722));
	if (chroma < 0.16 && luma > 0.25 && luma < 0.75) {
		return luma < 0.46 ? vec3(1.0) : vec3(0.0);
	}
	vec3 inverse_rgb = vec3(1.0) - display;
	if (is_srgb) {
		return inverse_rgb;
	}
	return mix(inverse_rgb / 12.92, pow((inverse_rgb + vec3(0.055)) / 1.055, vec3(2.4)),
		step(vec3(0.04045), inverse_rgb));
}

vec4 focus_ink(float edge, float scan_y, bool selected, vec2 screen_uv, bool is_srgb) {
	float scan = 0.5 + 0.5 * cos(scan_y * 1.57);
	vec3 red = vec3(1.0, 0.025, 0.018);
	float fill = focus_hologram && selected ? 0.60 + 0.08 * scan : 0.0;
	if (!focus_outline || edge <= 0.0) {
		return vec4(red, fill);
	}
	vec3 rim = focus_inverse(textureLod(focus_scene, screen_uv, 0.0).rgb, is_srgb);
	// Rim over red. blend_mix multiplies by alpha, so supply straight RGB exactly once.
	float covered = edge + (1.0 - edge) * fill;
	return vec4(mix(red, rim, edge / covered), covered);
}
