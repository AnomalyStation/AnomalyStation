// DV1105, DV1747: the aim's outline on a thing drawn as a body with tg's pictures on its faces (Render/GolfCartBody.cs): the drawn mesh itself,
// cut by the same pixels.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled;

#include "res://shaders/target_focus.gdshaderinc"

uniform sampler2D picture : source_color, filter_nearest, repeat_disable;

void fragment() {
	vec2 slope = vec2(dFdx(FRAGCOORD.z), dFdy(FRAGCOORD.z));
	if (texture(picture, UV).a < 0.5) {
		discard;
	}
	float edge = focus_outline ? focus_mesh_edge(SCREEN_UV, VIEWPORT_SIZE, FRAGCOORD.z, slope) : 0.0;
	vec4 ink = focus_ink(edge, FRAGCOORD.y, true, SCREEN_UV, OUTPUT_IS_SRGB);
	ALBEDO = ink.rgb;
	ALPHA = ink.a;
}
