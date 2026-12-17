// Thick sprites: a picture is drawn this many of its own pixels thick (0: flat). Its mesh is a box behind the picture's quad
// (WorldGeometry.PictureBox, WorldMeshes.PictureBox), and the fragment walks the eye's ray through the picture's pixels inside it, so the
// sides follow the drawn pixels' outline at the cost of one draw like the flat quad's. Used by prop_atlas.gdshaderinc and picture_billboard.gdshader.
// The includer defines SPRITE_TEXEL_ALPHA(base, cell) first: the alpha of the picture's pixel at cell (x right, y down from the top row).
global uniform float anomaly_sprite_thickness;
const int SPRITE_TRACE_STEPS = 64;

// p: where the ray enters the box, in texel space (x right, y down the picture, z 0 at the front face to 1 at the back); d: the ray's way in
// the same space; size: the picture in texels; cut: the alpha a drawn pixel has at least. On a hit, cell is the pixel met, shade the light
// share of the side it was met on (the front and back as a flat picture, a pixel's top lighter than its left and right sides, its bottom
// darkest) and normal that side's outward normal in texel space.
bool sprite_trace(vec3 p, vec3 d, ivec2 size, ivec3 base, float cut, out ivec2 cell, out float shade, out vec3 normal) {
	ivec2 last = size - ivec2(1);
	cell = clamp(ivec2(floor(p.xy)), ivec2(0), last);
	vec2 sizef = vec2(size);
	// the face it entered by: 0 the front or back, 1 a side along x, 2 a side along y
	int side = p.z < 0.001 || p.z > 0.999 ? 0 : (min(p.x, sizef.x - p.x) < min(p.y, sizef.y - p.y) ? 1 : 2);
	ivec2 step_dir = ivec2(d.x >= 0.0 ? 1 : -1, d.y >= 0.0 ? 1 : -1);
	vec2 per_cell = 1.0 / max(abs(d.xy), vec2(1e-6));
	vec2 next = vec2(d.x >= 0.0 ? float(cell.x + 1) - p.x : p.x - float(cell.x), d.y >= 0.0 ? float(cell.y + 1) - p.y : p.y - float(cell.y)) * per_cell;
	float leave = abs(d.z) > 1e-6 ? ((d.z > 0.0 ? 1.0 : 0.0) - p.z) / d.z : 1e9;
	shade = 1.0;
	normal = vec3(0.0, 0.0, -1.0);
	for (int i = 0; i < SPRITE_TRACE_STEPS; i++) {
		if (SPRITE_TEXEL_ALPHA(base, cell) >= cut) {
			shade = side == 0 ? 1.0 : side == 1 ? 0.72 : (step_dir.y > 0 ? 0.9 : 0.55);
			normal = side == 0 ? vec3(0.0, 0.0, p.z > 0.5 ? 1.0 : -1.0) : side == 1 ? vec3(-float(step_dir.x), 0.0, 0.0) : vec3(0.0, -float(step_dir.y), 0.0);
			return true;
		}
		float t;
		if (next.x < next.y) {
			t = next.x;
			next.x += per_cell.x;
			cell.x += step_dir.x;
			side = 1;
		} else {
			t = next.y;
			next.y += per_cell.y;
			cell.y += step_dir.y;
			side = 2;
		}
		if (t > leave || cell.x < 0 || cell.y < 0 || cell.x > last.x || cell.y > last.y) {
			return false;
		}
	}
	return false;
}

// The texel-to-view map of a traced picture's normals, so a side's normal reaches the normal buffer and the outlines (outline.gdshader) draw
// the edges of its pixel steps. Texel space is a fixed linear map M of the view space (the traced ray vol = M * the fragment's view position
// view), so M is read off the two and their screen derivatives; a normal goes to the view by M's transpose. Call it before any discard (the
// derivatives); an orthographic view (one ray for all) gives no map (zero).
mat3 sprite_trace_normals(vec3 view, vec3 vol, bool orthographic) {
	mat3 v = mat3(view, dFdx(view), dFdy(view));
	if (orthographic || abs(determinant(v)) < 1e-24) {
		return mat3(0.0);
	}
	return transpose(mat3(vol, dFdx(vol), dFdy(vol)) * inverse(v));
}

// The view normal of a traced hit: the side's own, or keep the face's (the front and back, or no map).
vec3 sprite_trace_view_normal(mat3 to_view, vec3 normal, vec3 face) {
	vec3 n = to_view * normal;
	return normal.z != 0.0 || dot(n, n) < 1e-20 ? face : normalize(n);
}
