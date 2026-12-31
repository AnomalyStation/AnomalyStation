// The light grid's shader include (docs/ai/specs/light-grid.md section 7; names in scripts/Shared/Light/LightGridUniforms.cs).
// Contract: the M3 contracts step; body: M3 P7. Every world material of M3 P6 includes it and adds
// ALBEDO * anomaly_grid_light(world_pos) to EMISSION. The globals are declared in project.godot's [shader_globals].

global uniform sampler2DArray anomaly_light_pages; // LightPages.cs: the light of the tiles' corners, a layer for each block of 16 x 16 tiles near the viewer in which something stands
global uniform sampler2DArray anomaly_light_tiles; // as many layers: per tile DoorCellLight's code * 127, and the sky over it: 0 none, a half through a glass roof, 1 with nothing between
global uniform sampler2DArray anomaly_light_index; // which layer is which block's: a texel per block, a layer per level, wrapping round; 0 for open space, -1 for a block without a layer
global uniform vec3 anomaly_light_window; // the first block each way and the first level that the index is for (levels are counted from the one at the origin's height)
global uniform vec3 anomaly_light_stack; // the lowest and the highest level of the viewer's multi-z stack; z: 1 while a map view draws another one, which is lit by its own lamps alone
global uniform vec3 anomaly_light_grid_origin; // the world place of the south-west corner of tile (1, 1), on the floor of the level that heights are counted from
global uniform float anomaly_light_tile_metres;
global uniform vec3 anomaly_light_ambient;
global uniform float anomaly_light_strength;
global uniform float anomaly_light_far_strength; // that where no lamps are drawn any more, and the grid is all the light there is
global uniform vec4 anomaly_lamp_reach; // the eye, and how far from it the lamps are drawn
global uniform float anomaly_light_cap; // the most a surface gets after the scale (tg: never brighter than its sprite); 0 for no cap
global uniform vec3 anomaly_light_floor; // protocol 31: tg's lighting cutoff (the mesons' and night vision's), the least light a surface gets, whatever the scale
// D288: the light of space (SkyLight.cs): the ambient cube's faces, how much of it what stands outside gets; how far the sun's shadow decides alone
global uniform vec3 anomaly_sky_up;
global uniform vec3 anomaly_sky_side;
global uniform vec3 anomaly_sky_down;
global uniform float anomaly_hull_light;
global uniform float anomaly_sun_reach;
global uniform float anomaly_level_height;

// The map editor's preview (docs/ai/specs/map-editor.md 5.9): what a tool is about to place is drawn in the highlight's light blue. The previewed
// things' boxes (world metres) are the texels of anomaly_preview_boxes: (i, 0) a box's least corner and (i, 1) its greatest; the first's alpha is 1
// for a turf's box (the floors' and the walls' materials take it) and 0 for a thing's (every other material). anomaly_preview_min and _max hold
// them all. anomaly_preview_count is 0 outside the editor and while nothing is previewed: nothing is read then.
global uniform sampler2D anomaly_preview_boxes;
global uniform float anomaly_preview_count;
global uniform vec3 anomaly_preview_min;
global uniform vec3 anomaly_preview_max;

// A surface's colour, in the preview's blue where world_pos is in a previewed box of its kind (turf: 1 for a floor or a wall, 0 for a thing).
// A picture turned to the eye gives the place it stands at, not the fragment's: its depth is not its own (depth_order.gdshaderinc).
vec3 anomaly_previewed(vec3 colour, vec3 world_pos, float turf) {
	if (anomaly_preview_count < 0.5 || any(lessThan(world_pos, anomaly_preview_min)) || any(greaterThan(world_pos, anomaly_preview_max))) {
		return colour;
	}
	int count = int(anomaly_preview_count + 0.5);
	for (int i = 0; i < count; i++) {
		vec4 low = texelFetch(anomaly_preview_boxes, ivec2(i, 0), 0);
		vec3 high = texelFetch(anomaly_preview_boxes, ivec2(i, 1), 0).rgb;
		if (abs(low.a - turf) < 0.5 && all(greaterThanEqual(world_pos, low.rgb)) && all(lessThanEqual(world_pos, high))) {
			// a blue cast and a little blue of its own: a dark thing shows it too, and a thing's own picture stays readable
			return colour * vec3(0.72, 0.9, 1.18) + vec3(0.0, 0.015, 0.05);
		}
	}
	return colour;
}

// The map editor's ghost (map-editor.md 5.11): a shuttle shown at its dock is no part of the map, so it is drawn see-through, every other pixel
// left out (a screen door, so the opaque materials need no blending). Its boxes are kept as the preview's are, in anomaly_ghost_boxes.
global uniform sampler2D anomaly_ghost_boxes;
global uniform float anomaly_ghost_count;
global uniform vec3 anomaly_ghost_min;
global uniform vec3 anomaly_ghost_max;

// Whether the fragment at frag (FRAGCOORD.xy) of a surface at world_pos is left out: half of the pixels inside a ghost's box. The caller discards it.
bool anomaly_ghosted(vec3 world_pos, vec2 frag) {
	if (anomaly_ghost_count < 0.5 || (int(frag.x) + int(frag.y)) % 2 == 0
		|| any(lessThan(world_pos, anomaly_ghost_min)) || any(greaterThan(world_pos, anomaly_ghost_max))) {
		return false;
	}
	int count = int(anomaly_ghost_count + 0.5);
	for (int i = 0; i < count; i++) {
		vec3 low = texelFetch(anomaly_ghost_boxes, ivec2(i, 0), 0).rgb;
		vec3 high = texelFetch(anomaly_ghost_boxes, ivec2(i, 1), 0).rgb;
		if (all(greaterThanEqual(world_pos, low)) && all(lessThanEqual(world_pos, high))) {
			return true;
		}
	}
	return false;
}

// A place in the world as the grid has it whose light the pages hold: tiles east and north of the corner of its first tile, and levels over its first floor.
vec3 anomaly_grid_place(vec3 world_pos) {
	vec3 from = world_pos - anomaly_light_grid_origin;
	return vec3(vec2(from.x, -from.z) / anomaly_light_tile_metres, from.y / max(anomaly_level_height, 0.01));
}

const int ANOMALY_OPEN_SPACE = -1; // nothing stands there: it needs no page
const int ANOMALY_NO_LIGHT = -2; // the light there is not known: no page yet, or a level of another stack

// The page of the block that a place (anomaly_grid_place) is in, or one of the two above; corner: the block's, in tiles.
int anomaly_light_page(vec3 place, out ivec2 corner) {
	ivec3 at = ivec3(floor(place));
	ivec2 block = at.xy >> 4;
	corner = block << 4;
	int level = clamp(at.z, int(anomaly_light_stack.x), int(anomaly_light_stack.y)); // what stands out of the stack is lit as its nearest level
	if (level != at.z && anomaly_light_stack.z > 0.5) {
		return ANOMALY_NO_LIGHT;
	}
	at.z = level;
	ivec3 from = ivec3(block, at.z) - ivec3(anomaly_light_window);
	if (any(lessThan(from, ivec3(0))) || from.x > 31 || from.y > 31 || from.z > 255) {
		return ANOMALY_OPEN_SPACE; // too far for a page
	}
	return int(texelFetch(anomaly_light_index, ivec3(block & ivec2(31), at.z & 255), 0).r) - 1;
}

// How open to the sky the tile a surface faces is (0 to 1), and how much of that is without a glass roof: the tile half a tile along its normal, so a hull's outer face reads the
// space before it and its inner face the room; blended between the four tile centres around that point.
vec2 anomaly_sky_over(vec3 world_pos, vec3 world_normal) {
	vec3 place = anomaly_grid_place(world_pos + vec3(world_normal.x, 0.0, world_normal.z) * (0.5 * anomaly_light_tile_metres));
	ivec2 corner;
	int page = anomaly_light_page(place, corner);
	if (page < 0) {
		return vec2(page == ANOMALY_OPEN_SPACE ? 1.0 : 0.0);
	}
	vec2 t = place.xy - vec2(corner) + vec2(0.5);
	vec2 f = fract(t);
	ivec2 c = ivec2(floor(t));
	vec4 sky = vec4(texelFetch(anomaly_light_tiles, ivec3(c, page), 0).g, texelFetch(anomaly_light_tiles, ivec3(c + ivec2(1, 0), page), 0).g,
		texelFetch(anomaly_light_tiles, ivec3(c + ivec2(0, 1), page), 0).g, texelFetch(anomaly_light_tiles, ivec3(c + ivec2(1, 1), page), 0).g);
	vec4 share = vec4((1.0 - f.x) * (1.0 - f.y), f.x * (1.0 - f.y), (1.0 - f.x) * f.y, f.x * f.y);
	return vec2(dot(step(0.25, sky), share), dot(step(0.75, sky), share));
}

float anomaly_open_sky(vec3 world_pos, vec3 world_normal) {
	return anomaly_sky_over(world_pos, world_normal).x;
}

// The light of space a surface gets (add ALBEDO times it to EMISSION): the stars and the planet as an ambient cube by the world normal, where the sky is open.
vec3 anomaly_sky_light(vec3 world_pos, vec3 world_normal) {
	vec2 sky = anomaly_sky_over(world_pos, world_normal);
	vec3 n2 = world_normal * world_normal;
	vec3 light = n2.y * (world_normal.y > 0.0 ? anomaly_sky_up : anomaly_sky_down) + (n2.x + n2.z) * anomaly_sky_side;
	return light * (sky.x + sky.y * (anomaly_hull_light - 1.0));
}

// How much of the sun a surface may get: within anomaly_sun_reach of the camera its shadow decides (walls and ceilings shade it, windows let
// it in), beyond that only where the sky is open (no shadow is drawn there). view_distance: the fragment's distance from the camera.
// Under a covered cell the band just below the ceiling gets none: the shadow leaks at the joint of a wall and the ceiling (its bias,
// wider in the farther and coarser splits), and the sun through a window reaches that high only at the window.
float anomaly_sun_share_at(vec3 world_pos, vec3 world_normal, float view_distance) {
	float near = anomaly_sun_reach > 0.0 ? 1.0 - smoothstep(anomaly_sun_reach * 0.85, anomaly_sun_reach, view_distance) : 0.0;
	float lh = max(anomaly_level_height, 0.01);
	// moved along the normal and a little down: a floor (at the level's foot) and a ceiling (at its head, the same height) fall on their sides
	float below = lh - mod(world_pos.y + world_normal.y * 0.02 - 0.005 - anomaly_light_grid_origin.y, lh);
	float band = smoothstep(0.1 + 0.02 * view_distance, 0.25 + 0.03 * view_distance, below);
	return max(near * band, anomaly_open_sky(world_pos, world_normal));
}

// The light the grid gives a surface point at world_pos (metres): tg's lighting object blends the four corner values of a
// tile bilinearly, and so does this. The corners are fetched one by one and blended here, so the result does not depend on the sampler state a
// global texture gets. A page has the first corners and tiles of the blocks beside it: one page is enough for a point.
vec3 anomaly_grid_light(vec3 world_pos) {
	vec3 place = anomaly_grid_place(world_pos);
	ivec2 corner;
	int page = anomaly_light_page(place, corner);
	if (page == ANOMALY_NO_LIGHT) {
		return anomaly_light_ambient;
	}
	vec3 light = vec3(0.0);
	if (page >= 0) {
		vec2 p = place.xy - vec2(corner); // 0 to 16
		// A closed door's cell (DoorCellLight): the point reads the corners of the tile edge on its side of the door's plane, as a wall's face does.
		// A face on the edge it shares with a door's cell (a wall's jamb) takes the door's code: floor(p) on that edge flips between the two cells
		// pixel by pixel, and the wall's own blend would mix in the corners of the room behind the door.
		float snap = 0.0;
		for (int i = 0; i < 4 && snap == 0.0; i++) {
			vec2 q = p + vec2(i % 2 == 0 ? -1e-3 : 1e-3, i < 2 ? -1e-3 : 1e-3);
			snap = floor(texelFetch(anomaly_light_tiles, ivec3(ivec2(floor(q)) + ivec2(1), page), 0).r * 2.0 + 0.5);
		}
		if (snap == 1.0) {
			p.x = floor(p.x) + step(0.5, fract(p.x));
		} else if (snap == 2.0) {
			p.y = floor(p.y) + step(0.5, fract(p.y));
		}
		vec2 f = fract(p);
		ivec2 c0 = ivec2(floor(p));
		ivec2 c1 = min(c0 + ivec2(1), ivec2(16));
		vec3 l00 = texelFetch(anomaly_light_pages, ivec3(c0.x, c0.y, page), 0).rgb;
		vec3 l10 = texelFetch(anomaly_light_pages, ivec3(c1.x, c0.y, page), 0).rgb;
		vec3 l01 = texelFetch(anomaly_light_pages, ivec3(c0.x, c1.y, page), 0).rgb;
		vec3 l11 = texelFetch(anomaly_light_pages, ivec3(c1.x, c1.y, page), 0).rgb;
		light = mix(mix(l00, l10, f.x), mix(l01, l11, f.x), f.y);
	}
	light *= mix(anomaly_light_strength, anomaly_light_far_strength, smoothstep(anomaly_lamp_reach.w - 10.0, anomaly_lamp_reach.w, distance(world_pos, anomaly_lamp_reach.xyz)));
	light = max(light, anomaly_light_floor);
	if (anomaly_light_cap > 0.0) {
		light = min(light, vec3(anomaly_light_cap));
	}
	return light + anomaly_light_ambient;
}
