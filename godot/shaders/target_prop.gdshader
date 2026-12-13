// Use the same static mesh, frame selection, slide, alpha and clipping as the drawn prop.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled;

#define ANOMALY_TARGET_FOCUS
#include "res://shaders/target_focus.gdshaderinc"
#include "res://shaders/prop_atlas.gdshaderinc"
