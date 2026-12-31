// The dust of open space (Render/SpaceDust.cs): each instance is a mote at its place in the world, drawn as a dot that is drawn out along the way the eye goes past it, both
// ends in perspective, so the streaks run out of the point one flies to. Small and faint: it shows the way one goes and hides nothing, so there is none right before the eyes.
// A mote never gets thinner than a pixel and a half; a far one gets dimmer instead.
shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled, skip_vertex_transform;

uniform float strength = 0.0;
uniform vec3 streak = vec3(0.0); // metres in the world, along the flight
uniform float reach = 12.0;      // the motes' box around the eye; they are gone before its sides

const float WIDTH = 0.006;  // metres
const float MIN_PIXELS = 1.6;
const float BRIGHT = 0.45;

varying flat vec3 v_light;

float hash(float n) {
	return fract(sin(n * 12.9898) * 43758.5453);
}

void vertex() {
	vec3 at = (VIEW_MATRIX * vec4(MODEL_MATRIX[3].xyz, 1.0)).xyz;
	float far = length(at);
	float seen = strength * smoothstep(0.5, 0.9, MODEL_MATRIX[0][0]) * smoothstep(1.5, 4.0, far) * (1.0 - smoothstep(0.55 * reach, 0.97 * reach, far));
	float own = hash(float(INSTANCE_ID));
	float pixel = far * 2.0 / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y); // (the renderer turns the picture upside down: it is negative)
	float thin = MIN_PIXELS * pixel;
	float wide = max(WIDTH, thin);
	v_light = mix(vec3(0.62, 0.76, 1.0), vec3(1.0, 0.9, 0.78), hash(own * 91.0)) * mix(0.6, 1.8, own * own) * BRIGHT * seen * mix(1.0, min(WIDTH / thin, 1.0), 0.5);
	vec3 way = mat3(VIEW_MATRIX) * streak;
	vec3 end = at + way * VERTEX.y;
	vec3 ahead = -at / max(far, 0.001);
	vec3 along = way - ahead * dot(way, ahead); // the part of the way that is seen from the side
	along = length(along) > 1e-4 ? normalize(along) : normalize(cross(ahead, vec3(1.0, 0.0, 0.0)));
	vec3 side = cross(ahead, along);
	VERTEX = seen <= 0.002 ? vec3(0.0) : end + (side * VERTEX.x + along * VERTEX.y) * wide;
	NORMAL = ahead;
}

void fragment() {
	vec2 p = abs(UV * 2.0 - 1.0);
	ALBEDO = v_light * max(1.0 - p.x * p.x, 0.0) * (1.0 - smoothstep(0.3, 1.0, p.y)); // (at the edge of a smoothed streak p.x may be over 1)
	ALPHA = 1.0;
}
