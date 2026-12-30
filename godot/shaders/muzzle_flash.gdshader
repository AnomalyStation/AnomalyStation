// A gun's muzzle flash (Render/ShotFlash.cs): a ragged star across the barrel's end and a tongue of flame ahead of it on two crossed planes, in square pixels as
// large as those of the gun's own picture and in four steps of heat. The mesh is a star's width across, the barrel's way is -Z.
// UV: the star's -1 to 1 both ways, or the tongue's way along (0 to 1) and across (-1 to 1); UV2.x: 0 the star, 1 the tongue.
shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;

#include "res://shaders/held_item_view.gdshaderinc"
#include "res://shaders/ai_coverage.gdshaderinc"

uniform bool held = false; // on the own gun in first person: drawn with the held things' projection and at their depth, so the barrel hides what burns behind it

instance uniform vec4 tint : source_color = vec4(1.0);
instance uniform float age = 0.0; // 0 to 1 over its life
instance uniform float seed = 0.0; // every shot has its own shape
instance uniform float cells = 18.0; // pixels across the star

varying float v_tongue;

float hash(vec2 p) {
	return fract(sin(p.x * 127.1 + p.y * 311.7) * 43758.5453);
}

void vertex() {
	v_tongue = UV2.x;
	POSITION = held ? held_view_position(PROJECTION_MATRIX, MODELVIEW_MATRIX * vec4(VERTEX, 1.0), 0.0) : PROJECTION_MATRIX * MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
	if (!held && ai_hidden(MODEL_MATRIX[3].xyz, CAMERA_VISIBLE_LAYERS, INV_VIEW_MATRIX[3].xyz, MAIN_CAM_INV_VIEW_MATRIX[3].xyz)) {
		POSITION = vec4(2.0, 2.0, 2.0, 1.0);
	}
}

void fragment() {
	float grown = min(1.0, age * 3.0), heat;
	vec2 cell;
	if (v_tongue < 0.5) {
		cell = floor(UV * cells * 0.5);
		vec2 p = (cell + 0.5) / (cells * 0.5);
		float r = length(p) / mix(0.8, 1.0, grown);
		float at = fract(atan(p.y, p.x) / TAU + seed) * 6.0; // six rays of uneven length
		float ray = floor(at), off = abs(at - ray - 0.5) * 2.0;
		heat = 1.0 - r / mix(0.34, mix(0.55, 1.05, hash(vec2(ray, seed * 57.0))), pow(1.0 - off, 1.7));
		if (hash(cell + vec2(seed * 17.0, 3.0)) > 0.95 && r > 0.35 && r < 0.6 + 0.4 * age) { // embers
			heat = max(heat, 0.32 * (1.0 - age));
		}
	} else {
		vec2 grid = vec2(cells * 1.2, cells * 0.25);
		cell = floor(UV * grid);
		vec2 p = (cell + 0.5) / grid;
		float s = p.x / (mix(0.55, 1.0, hash(vec2(seed * 31.0, 2.0))) * mix(0.7, 1.0, grown));
		float wide = sqrt(s + 0.05) * max(1.0 - s, 0.0) * 1.9 * (0.6 + 0.8 * hash(vec2(cell.x, seed * 13.0)));
		heat = (1.0 - abs(p.y) / max(wide, 0.001)) * clamp(1.2 - s, 0.0, 1.0);
	}
	heat -= age * age * 0.9 + (hash(cell + vec2(seed * 91.0, 0.0)) - 0.5) * 0.25 * (0.3 + age);
	if (heat <= 0.0) {
		discard;
	}
	// the hotter, the nearer to white, as an overexposed picture
	vec3 light = heat > 0.66 ? tint.rgb * 9.0 + 3.0 : heat > 0.42 ? tint.rgb * 6.0 + 0.25 : heat > 0.2 ? tint.rgb * 2.4 + 0.05 : tint.rgb * 1.4;
	ALBEDO = (1.0 - exp(-light)) * (heat > 0.66 ? 1.5 : 1.0);
	ALPHA = 1.0;
}
