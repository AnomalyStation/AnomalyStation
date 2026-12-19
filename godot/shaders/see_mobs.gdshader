// DV374: a mob the own SEE_MOBS shows (tg's TRAIT_THERMAL_VISION: the thermal scanners, the x-ray goggles) behind the walls (Render/Billboard.cs,
// ThroughWalls): the mob's picture again, on the picture's own billboard and depth (picture_billboard.gdshader), drawn only where the world in
// front of it hides it (the scene's depth is nearer than its own), and never over the things in the own hands (their slice next to the near
// plane, held_item_view.gdshaderinc: 0.94 and up, Godot's reversed z).
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, depth_test_disabled, shadows_disabled;

#include "res://shaders/depth_order.gdshaderinc"

uniform sampler2D picture : source_color, filter_nearest, repeat_disable;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest;
uniform vec4 tint : source_color = vec4(1.0);
instance uniform float depth_rank = 0.0;
instance uniform bool depth_snap = false;
instance uniform bool sprite_volume = false;
instance uniform bool lie_flat = false;
instance uniform float flat_yaw = 0.0;
// DV1721: a lying body's card, laid along its axis and rolled toward the viewer (Shared LyingPose): its right and up when not zero
instance uniform vec3 lie_right = vec3(0.0);
instance uniform vec3 lie_up = vec3(0.0);
// DV434: a walking mob's tilt about its feet in the picture's plane (radians, Billboard.Sway; Shared/Play/WalkSway.cs)
instance uniform float sway = 0.0;

#include "res://shaders/ai_coverage.gdshaderinc"

void vertex() {
	// a billboard's mesh has a box behind its quad for thick pictures (UV2.x 1 on its other faces): drawn flat here
	if (UV2.x > 0.5) {
		VERTEX = vec3(0.0);
	}
	VERTEX.xy = mat2(vec2(cos(sway), sin(sway)), vec2(-sin(sway), cos(sway))) * VERTEX.xy;
	vec3 right = normalize(vec3(MAIN_CAM_INV_VIEW_MATRIX[0].x, 0.0, MAIN_CAM_INV_VIEW_MATRIX[0].z));
	vec3 up = vec3(0.0, 1.0, 0.0);
	vec3 back = cross(right, up);
	if (lie_flat) {
		right = vec3(cos(flat_yaw), 0.0, -sin(flat_yaw));
		up = vec3(-sin(flat_yaw), 0.0, -cos(flat_yaw));
		back = vec3(0.0, 1.0, 0.0);
		if (dot(lie_up, lie_up) > 0.25) {
			right = lie_right;
			up = lie_up;
			back = cross(right, up);
		}
	}
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(vec4(right, 0.0), vec4(up, 0.0), vec4(back, 0.0), MODEL_MATRIX[3]);
	MODELVIEW_MATRIX = depth_ordered(MODELVIEW_MATRIX, VIEW_MATRIX, PROJECTION_MATRIX, MODEL_MATRIX[3].xyz, depth_snap, depth_rank);
	if (ai_hidden(MODEL_MATRIX[3].xyz, CAMERA_VISIBLE_LAYERS, INV_VIEW_MATRIX[3].xyz, MAIN_CAM_INV_VIEW_MATRIX[3].xyz)) {
		VERTEX = vec3(0.0);
	}
}

void fragment() {
	vec4 c = texture(picture, UV);
	float scene = texture(depth_tex, SCREEN_UV).r;
	// the mob's own picture is at its depth (not nearer): there it is seen and not drawn again
	if (c.a < 0.5 || (sprite_volume && !FRONT_FACING) || scene <= FRAGCOORD.z * 1.0002 || scene >= 0.94) {
		discard;
	}
	ALBEDO = c.rgb * tint.rgb;
	ALPHA = tint.a;
}
