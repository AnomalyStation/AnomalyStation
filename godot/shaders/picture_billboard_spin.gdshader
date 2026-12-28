// The material of a thrown picture (M4a P7, D127): picture_billboard.gdshader plus a roll of the quad about its middle, so that a thing in flight tumbles.
// Render/EntityLayer.cs swaps it in for the entities flagged Thrown and back when they land.
shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_disabled;

#include "res://shaders/light_grid.gdshaderinc"
#include "res://shaders/emission_mask.gdshaderinc"
#define ANOMALY_PICTURE_LIGHT
#include "res://shaders/world_light.gdshaderinc"
#include "res://shaders/depth_order.gdshaderinc"

uniform sampler2D picture : source_color, filter_nearest, repeat_disable;
#include "res://shaders/picture_thick.gdshaderinc"
uniform float scissor = 0.5;
// The roll in radians and the point of the quad it turns about (metres, in the quad's own plane).
uniform float spin = 0.0;
uniform vec2 pivot = vec2(0.0, 0.0);
// Its place in its tile's order (Billboard.SetDepthRank: Shared/World/DepthRank.cs, metres), snapped to its tile's centre (an item) or not (a mob).
// An item on the floor faces the eye fully (its up is the camera's up, tilted back about its feet: the owner, 2026-11-19); a mob turns about the vertical axis only
instance uniform bool face_eye = false;
// a thing tuned to lie on the floor (WorldLooks' floor mode; a floor-layer thing that moved): flat, its picture's up pointing north
instance uniform bool lie_flat = false;
instance uniform float flat_yaw = 0.0;
// DV1721: a lying body's card, laid along its axis and rolled toward the viewer (Shared LyingPose): its right and up when not zero
instance uniform vec3 lie_right = vec3(0.0);
instance uniform vec3 lie_up = vec3(0.0);
instance uniform float depth_rank = 0.0;
instance uniform bool depth_snap = false;
// T5a: the own body for its own eye, its picture's right on the view's left (picture_billboard.gdshader's face_back)
instance uniform bool face_back = false;

varying vec3 v_world;

#include "res://shaders/ai_coverage.gdshaderinc"

void vertex() {
	float box_z = thick_box(VERTEX, UV2, lie_flat);
	float c = cos(spin);
	float s = sin(spin);
	vec2 p = VERTEX.xy - pivot;
	VERTEX.xy = vec2(p.x * c - p.y * s, p.x * s + p.y * c) + pivot;
	// D288: turned to the main camera in the shadow passes too, so its shadow is the picture the eye sees and it never shades itself
	vec3 right = normalize(vec3(MAIN_CAM_INV_VIEW_MATRIX[0].x, 0.0, MAIN_CAM_INV_VIEW_MATRIX[0].z));
	vec3 up = face_eye ? cross(MAIN_CAM_INV_VIEW_MATRIX[2].xyz, right) : vec3(0.0, 1.0, 0.0);
	up = normalize(vec3(up.x, max(up.y, 0.0), up.z)); // T5a: past straight down the camera's up points into the floor; there it lies flat
	if (face_back) {
		right = -right;
	}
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
	MODELVIEW_NORMAL_MATRIX = mat3(MODELVIEW_MATRIX);
	THICK_RAY(mat2(vec2(c, s), vec2(-s, c)), box_z);
	NORMAL = vec3(0.0, 0.0, 1.0);
	v_world = MODEL_MATRIX[3].xyz + vec3(0.0, 0.3, 0.0);
	if (ai_hidden(MODEL_MATRIX[3].xyz, CAMERA_VISIBLE_LAYERS, INV_VIEW_MATRIX[3].xyz, MAIN_CAM_INV_VIEW_MATRIX[3].xyz)) {
		VERTEX = vec3(0.0);
	}
}

void fragment() {
	vec4 c = texture(picture, UV);
	float vol_shade;
	if (!thick_pixel(UV, FRONT_FACING, scissor, VERTEX, PROJECTION_MATRIX, c, vol_shade, NORMAL)) {
		discard;
	}
	c.rgb *= vol_shade;
	if (anomaly_ghosted(v_world - vec3(0.0, 0.3, 0.0), FRAGCOORD.xy)) { discard; } // a shuttle the editor shows at its dock
	c.rgb = anomaly_previewed(c.rgb, v_world - vec3(0.0, 0.3, 0.0), 0.0); // the editor's preview, asked where the picture stands
	ALBEDO = c.rgb;
	ALPHA = c.a;
	ALPHA_SCISSOR_THRESHOLD = scissor;
	ROUGHNESS = 1.0;
	EMISSION = c.rgb * anomaly_emissive_light(anomaly_grid_light(v_world), texture(emission_mask, UV).rgb);
	if (!FRONT_FACING) {
		NORMAL = -NORMAL;
	}
	vec3 wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
	EMISSION += ALBEDO * anomaly_sky_light(v_world, wn);
	anomaly_sun_share = anomaly_sun_share_of((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, v_world, wn, length(VERTEX));
}
