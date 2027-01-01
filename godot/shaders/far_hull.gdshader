// The station and the ruins beyond the draw distance (scripts/Render/FarHullLayer.cs, docs/ai/specs/endless-space.md 3.8): the outside of a piece in one mesh, its pictures the layers of an
// array. What the camera draws in full is left out here, and the rest lies behind everything else, however far the camera's far plane is.
// With only_openings it is the windows and doors alone, at their own depth, where the map's walls are drawn but the client is not told of the things in them.
shader_type spatial;
render_mode cull_back, diffuse_burley, shadows_disabled, fog_disabled;

#include "res://shaders/light_grid.gdshaderinc"
#include "res://shaders/world_light.gdshaderinc"

uniform sampler2DArray pictures : source_color, filter_nearest_mipmap_anisotropic, repeat_enable;
uniform float near_end = 256.0; // how far the camera draws: up to there, every way, the map itself is there
uniform bool only_openings = false;
uniform vec3 told = vec3(0.0, 0.0, 1e6); // the chunk of the map round which the client is told of the things and the lamps, and how many chunks far
uniform vec2 reach = vec2(2500.0, 3000.0); // where it begins to fade, and where it is gone
instance uniform float hull_share : hint_range(0.0, 1.0) = 1.0; // how much of the structure is drawn: less while it is hardly to be seen, and for who goes in
instance uniform bool hull_whole = false; // seen across the end of space, where the map itself is not drawn

const float GLASS = 2.0; // FarPicture.cs
const float OPENING = 3.0;
const float LATTICE = 4.0;
const vec3 ROOM = vec3(0.5); // the light in a room whose lamps are too far away to be known
const float CHUNK = 16.0; // metres, 8 tiles (ObjectRange.ChunkTiles)
const float GRID_FROM = 240.0; // the light on the hull is reckoned this far (LightPages.Radius), and is let go until GRID_TO
const float GRID_TO = 280.0;

varying flat float v_layer;
varying vec3 v_world;

bool is_told(vec3 place) {
	vec2 chunks = abs(floor(vec2(place.x, -place.z) / CHUNK) - told.xy);
	return max(chunks.x, chunks.y) <= told.z;
}

void vertex() {
	v_layer = floor(UV2.x + 0.5);
	v_world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	// The depth is this number over the distance (the engine counts depth from 1 at the eye to 0 at the far plane): less than that of all that lies before the far plane, more than
	// the sky's 0, and still in order.
	POSITION = PROJECTION_MATRIX * (MODELVIEW_MATRIX * vec4(VERTEX, 1.0));
	if (!only_openings) {
		POSITION.z = 6.4e-6;
	}
}

void fragment() {
	float away = length(VERTEX);
	float drawn = hull_share * (1.0 - smoothstep(reach.x, reach.y, away)) * (v_layer == LATTICE ? 0.4 : 1.0);
	float threshold = fract(dot(floor(FRAGCOORD.xy), vec2(0.754877666, 0.569840291)));
	if (threshold >= drawn) { discard; }
	if (only_openings) {
		if (is_told(v_world)) { discard; }
	} else if (!hull_whole && away < near_end - 1.0) { discard; } // (beside the middle of the view the far plane is farther away than this, but the engine's occlusion culling leaves out what is)
	vec4 c = texture(pictures, vec3(UV, v_layer));
	vec3 albedo = mix(vec3(0.15), c.rgb, c.a);
	ALBEDO = albedo;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
	// lit as the map itself (turf_kit.gdshader), so that nothing shows where the one begins and the other ends
	vec3 wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
	vec3 n2 = wn * wn;
	vec3 light = (n2.y * (wn.y > 0.0 ? anomaly_sky_up : anomaly_sky_down) + (n2.x + n2.z) * anomaly_sky_side) * anomaly_hull_light;
	float sun = 1.0;
	float known = 1.0 - smoothstep(GRID_FROM, GRID_TO, away);
	if (known > 0.0) {
		vec3 p = v_world + vec3(0.0, wn.y * 0.01, 0.0);
		light = mix(light, anomaly_grid_light(p) + anomaly_sky_light(p, wn), known);
		sun = mix(1.0, anomaly_open_sky(p, wn), known);
	}
	EMISSION = albedo * light;
	if (v_layer == GLASS || v_layer == OPENING) { // one looks into the room behind it, lit as it is
		vec3 room = is_told(v_world - wn) ? anomaly_grid_light(v_world - wn) : ROOM;
		EMISSION += room * (v_layer == GLASS ? vec3(0.19, 0.24, 0.35) : vec3(0.1));
	}
	anomaly_sun_share = sun;
}
