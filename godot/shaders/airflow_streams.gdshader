// The airflow streams (D141, DEVIATION DV34; docs/ai/specs/apps.md 2.19): ribbons along the lines of the air, rebuilt every
// frame by AirflowLayer and turned to face the camera. COLOR carries the stream's colour (white, or the colour of the gas it
// carries) and its alpha; UV.y runs across the ribbon, UV2 is the stream's own number and how many seconds behind its head a
// place is. In it are a few threads that wind about each other and move along with the air, in a faint haze. Lit by the light grid like the gas
// haze (light-grid.md section 7), with a little glow of its own. Over a light surface a white stream would vanish (the
// station's floors are near white: the owner's floor streams were hardly seen, 2026-10-14), so it darkens by the brightness
// of what is behind it: a white haze over space and dark walls, a grey streak over a white floor.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_mix, shadows_disabled;

#include "res://shaders/light_grid.gdshaderinc"

uniform sampler2D screen_tex : hint_screen_texture, filter_linear;
uniform float self_light = 0.18;
uniform float dark_over_light = 0.42; // how dark the streak gets over a white background (a share of its colour)

varying vec3 v_world;
#include "res://shaders/ai_coverage.gdshaderinc"
varying flat float v_ai_guard;

void vertex() {
	v_world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	v_ai_guard = ai_main_eye(CAMERA_VISIBLE_LAYERS, INV_VIEW_MATRIX[3].xyz, MAIN_CAM_INV_VIEW_MATRIX[3].xyz) ? 1.0 : 0.0;
}

void fragment() {
	if (v_ai_guard > 0.5 && !ai_tile_covered(v_world)) { discard; }
	float across = UV.y * 2.0 - 1.0, seed = UV2.x, behind_head = UV2.y;
	float threads = 0.0;
	for (int i = 0; i < 3; i++) {
		float k = float(i) + 1.0;
		float at = 0.55 * sin(behind_head * (5.0 + 2.3 * k) + seed * k * 1.7 + TIME * (0.5 + 0.4 * k)) * min(1.0, behind_head * 5.0);
		float width = 0.1 + 0.05 * fract(seed * k * 0.37);
		float off = (across - at) / width;
		threads += exp(-off * off) * (1.0 - 0.25 * float(i));
	}
	float haze = 1.0 - across * across;
	float edge = min(threads + 0.3 * haze * haze, 1.3) * smoothstep(1.0, 0.85, abs(across));
	vec3 light = max(anomaly_grid_light(v_world), vec3(self_light));
	vec3 behind = texture(screen_tex, SCREEN_UV).rgb;
	float bright = smoothstep(0.35, 0.8, dot(behind, vec3(0.299, 0.587, 0.114)));
	ALBEDO = COLOR.rgb * light * mix(1.0, dark_over_light, bright);
	ALPHA = clamp(COLOR.a * edge * (1.0 + 0.6 * bright), 0.0, 1.0);
}
