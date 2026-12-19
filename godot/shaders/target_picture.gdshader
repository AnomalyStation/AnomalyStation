// The current billboard's original front, back and side UVs. Same placement and depth order as picture_billboard.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled;

#include "res://shaders/depth_order.gdshaderinc"
#include "res://shaders/target_focus.gdshaderinc"

uniform sampler2D picture : source_color, filter_nearest, repeat_disable;
uniform sampler2D zone_map : filter_nearest, repeat_disable;
uniform int selected_zone = 0;
uniform vec4 affine = vec4(1.0, 0.0, 0.0, 1.0);
uniform vec2 offset = vec2(0.0);
uniform bool face_eye = false;
uniform bool face_back = false;
uniform bool lie_flat = false;
uniform float flat_yaw = 0.0;
// DV1721: a lying body's card, laid along its axis and rolled toward the viewer (Shared LyingPose): its right and up when not zero
uniform vec3 lie_right = vec3(0.0);
uniform vec3 lie_up = vec3(0.0);
uniform bool depth_snap = false;
uniform float depth_rank = 0.0;
uniform float opacity = 1.0;
uniform bool volume = false;
uniform bool blended = false;

void vertex() {
	// a billboard's mesh has a box behind its quad for thick pictures (UV2.x 1 on its other faces): drawn flat here
	if (UV2.x > 0.5) {
		VERTEX = vec3(0.0);
	}
	VERTEX.xy = vec2(dot(affine.xy, VERTEX.xy), dot(affine.zw, VERTEX.xy)) + offset;
	vec3 right = normalize(vec3(MAIN_CAM_INV_VIEW_MATRIX[0].x, 0.0, MAIN_CAM_INV_VIEW_MATRIX[0].z));
	vec3 up = face_eye ? cross(MAIN_CAM_INV_VIEW_MATRIX[2].xyz, right) : vec3(0.0, 1.0, 0.0);
	up = normalize(vec3(up.x, max(up.y, 0.0), up.z));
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
}

void fragment() {
	// Differentiate before the alpha discard, including at the outermost visible texel.
	vec2 extent = vec2(textureSize(picture, 0));
	vec2 pixel = UV * extent;
	mat2 footprint = mat2(dFdx(pixel), dFdy(pixel));
	vec2 slope = vec2(dFdx(FRAGCOORD.z), dFdy(FRAGCOORD.z));
	float noise = fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715))));
	float threshold = blended ? 0.004 : (opacity < 0.999 ? max(noise, 0.004) : 0.5);
	float alpha = texture(picture, UV).a * opacity;
	if (alpha < threshold || (volume && blended && !FRONT_FACING)) {
		discard;
	}
	float edge = 0.0;
	if (focus_outline) {
		if (volume && !blended && opacity >= 0.999) {
			edge = focus_mesh_edge(SCREEN_UV, VIEWPORT_SIZE, FRAGCOORD.z, slope);
		} else {
			// Flat, blended and dithered pictures use alpha, not holes in the depth buffer.
			// A transparent side with constant UV has no separate depth or picture edge.
			vec2 center = clamp(pixel, vec2(0.0), extent - vec2(0.001));
			for (int i = 0; i < 12; i++) {
				vec2 tap = floor(center + footprint * focus_offset(i));
				ivec2 cell = ivec2(clamp(tap, vec2(0.0), extent - vec2(1.0)));
				if (focus_outside(tap, extent) || texelFetch(picture, cell, 0).a * opacity < threshold) {
					edge = 1.0;
					break;
				}
			}
		}
	}
	bool selected = selected_zone == 0 || int(texture(zone_map, UV).r * 255.0 + 0.5) == selected_zone;
	vec4 ink = focus_ink(edge, FRAGCOORD.y, selected, SCREEN_UV, OUTPUT_IS_SRGB);
	ALBEDO = ink.rgb;
	ALPHA = ink.a * (blended ? alpha : 1.0);
}
