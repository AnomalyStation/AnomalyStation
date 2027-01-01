// The shadow of a 3D model's still, solid pieces, all in one mesh (ModelLibrary.ShapeOf, docs/ai/specs/performance.md 9). It is drawn for the shadows
// only. prop_atlas draws every pixel of these pieces, so there is nothing to look up here.
shader_type spatial;
render_mode unshaded, cull_disabled;

const float MODEL_FLOOR_LIFT = 0.002; // as in prop_atlas

void vertex() {
	// (A shader that never writes VERTEX would be left out of the shadows for the engine's own, which skips the faces turned away from the lamp.)
	if (abs(VERTEX.y) < 0.0005) {
		VERTEX.y = MODEL_FLOOR_LIFT;
	}
}
