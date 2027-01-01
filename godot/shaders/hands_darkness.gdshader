// A darkening picture over the view, weaker over the things in the own hands (Render/HandsDarkness.cs). It is drawn twice: behind the depth that
// held_item_view.gdshaderinc squeezes them into (0.94 to 0.99), where the depth test leaves them out, and in front of them (over_hands) with
// their share of it. Together the two darken the rest of the view as much as the picture alone.
shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, blend_mix, shadows_disabled, fog_disabled;

uniform sampler2D picture : filter_nearest, repeat_disable;
uniform vec4 place = vec4(0.0, 0.0, 1.0, 1.0); // the picture's left, top, width and height, shares of the screen
uniform float strength = 1.0;
uniform float hands_share = 0.5; // how much of the darkness is over the held things
uniform bool over_hands = false;

void vertex() {
	POSITION = vec4(VERTEX.xy, over_hands ? 0.995 : 0.93, 1.0);
}

void fragment() {
	vec2 at = (SCREEN_UV - place.xy) / place.zw;
	float dark = at == clamp(at, vec2(0.0), vec2(1.0)) ? texture(picture, at).a * strength : 0.0;
	ALBEDO = vec3(0.0);
	// the HUD darkens the finished picture, this one the light before it: the same share of it is left once it is on the screen
	float over = 1.0 - dark * hands_share;
	ALPHA = 1.0 - pow(over_hands ? over : (1.0 - dark) / max(over, 0.001), 1.75);
}
