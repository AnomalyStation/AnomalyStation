// The dev menu's Physics tab (Dev/PhysicsView.cs): a line on every surface at the distances from the own eye that the game's reach goes by. A quad over the whole
// view, drawn last; the point under a pixel comes from the scene's depth.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, depth_test_disabled, blend_mix, fog_disabled, shadows_disabled;

uniform sampler2D depth_tex : hint_depth_texture, filter_nearest;
uniform vec3 eye;
uniform vec4 reaches; // metres
uniform vec3 colour_0 : source_color;
uniform vec3 colour_1 : source_color;
uniform vec3 colour_2 : source_color;
uniform vec3 colour_3 : source_color;
uniform float width = 1.0; // pixels to each side of the line's middle

void vertex() {
    POSITION = vec4(VERTEX.xy, 1.0, 1.0);
}

void fragment() {
    float raw = texture(depth_tex, SCREEN_UV).r;
    vec4 view = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, raw, 1.0);
    vec3 world = (INV_VIEW_MATRIX * vec4(view.xyz / view.w, 1.0)).xyz;
    float metres = distance(world, eye);
    // as wide on the screen near and far; where one thing ends before another the distance jumps, and no line is to be drawn along that edge
    float pixel = clamp(fwidth(metres), 0.0005, 0.04);
    vec4 lines = 1.0 - smoothstep(vec4(width * pixel), vec4((width + 1.0) * pixel), abs(vec4(metres) - reaches));
    lines *= step(0.000001, raw); // the sky
    ALBEDO = lines.x > 0.0 ? colour_0 : lines.y > 0.0 ? colour_1 : lines.z > 0.0 ? colour_2 : colour_3;
    ALPHA = max(max(lines.x, lines.y), max(lines.z, lines.w));
}
