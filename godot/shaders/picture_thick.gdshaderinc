// A billboard picture drawn anomaly_sprite_thickness of its own pixels thick (sprite_trace.gdshaderinc), shared by every material a picture is
// drawn with (picture_billboard*.gdshader), so a body that plays an animation, tumbles or fades keeps its thickness. The mesh is the picture's
// quad with a unit-deep box behind it (Render/WorldMeshes.FillPictureBox: z to -1, UV2.x 1 on the box's other faces, UV2.y the metres a pixel spans).
// The includer declares `picture` (the sampler) first.
#define SPRITE_TEXEL_ALPHA(base, cell) texelFetch(picture, cell, 0).a
#include "res://shaders/sprite_trace.gdshaderinc"

// A floor thing lying flat (weeds, decals) has no thickness, as the map's floor decals: a box under each would show its sides between tiles
instance uniform bool flat_thin = false;

// xyz the ray from the eye in texel space, w the fragment's depth in the box (0 front, 1 back); v_thick 1 for a traced picture
varying vec4 v_vol;
varying flat float v_thick;

// First in vertex(): gives the box its depth (lying flat it rises from the floor to the front face; standing it goes back from it). Returns the
// vertex's place in the box's depth (0 front, 1 back) for thick_ray.
float thick_box(inout vec3 vertex, vec2 uv2, bool lying) {
	float box_z = -vertex.z;
	vertex.z = (flat_thin ? 0.0 : anomaly_sprite_thickness) * uv2.y * ((lying ? 1.0 : 0.0) - box_z);
	return box_z;
}

// After the modelview is final: plane is the linear part of what was done to the quad's x and y in its own plane (a sway, an animation's
// transform, a tumble), undone from the ray so the walk is in the picture's own pixels. The ray to each vertex interpolates to each fragment's
// own (the map is affine). With no thickness the box's faces are folded away.
// (A function may not write a varying: THICK_RAY stores what thick_ray gives.)
bool thick_ray(inout vec3 vertex, mat4 modelview, mat4 projection, mat2 plane, float box_z, vec2 uv2, out vec4 vol) {
	float depth = (flat_thin ? 0.0 : anomaly_sprite_thickness) * uv2.y;
	vol = vec4(0.0);
	mat3 linear = mat3(modelview);
	if (depth > 0.0 && abs(determinant(linear)) > 1e-12 && abs(determinant(plane)) > 1e-12) {
		vec3 ray = projection[3][3] != 0.0 ? vec3(0.0, 0.0, -1.0) : (modelview * vec4(vertex, 1.0)).xyz;
		vec3 m = inverse(linear) * ray;
		m.xy = inverse(plane) * m.xy;
		vol = vec4(m.x / uv2.y, -m.y / uv2.y, -m.z / depth, box_z);
		return true;
	}
	if (uv2.x > 0.5) {
		vertex = vec3(0.0);
	}
	return false;
}
#define THICK_RAY(plane, box_z) { vec4 thick_vol; v_thick = thick_ray(VERTEX, MODELVIEW_MATRIX, PROJECTION_MATRIX, plane, box_z, UV2, thick_vol) ? 1.0 : 0.0; v_vol = thick_vol; }

// In fragment(): the picture's pixel the eye's ray meets (its alpha at least cut) into c and the light share of the side it shows;
// false when the ray meets none (discard). A flat picture keeps c.
// normal: the fragment's view normal, turned to the side met (sprite_trace_view_normal). Call it before any discard.
bool thick_pixel(vec2 uv, bool front_facing, float cut, vec3 view, mat4 projection, inout vec4 c, out float shade, inout vec3 normal) {
	shade = 1.0;
	if (v_thick < 0.5) {
		return true;
	}
	mat3 to_view = sprite_trace_normals(view, v_vol.xyz, projection[3][3] != 0.0);
	if (!front_facing) {
		return false; // the eye enters the box by the faces turned to it
	}
	ivec2 size = textureSize(picture, 0);
	ivec2 cell;
	vec3 side;
	if (!sprite_trace(vec3(uv.x * float(size.x), uv.y * float(size.y), clamp(v_vol.w, 0.0, 1.0)), v_vol.xyz, size, ivec3(0), cut, cell, shade, side)) {
		return false;
	}
	c = texelFetch(picture, cell, 0);
	normal = sprite_trace_view_normal(to_view, side, normal);
	return true;
}
