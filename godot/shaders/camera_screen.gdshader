// The old monitor of a camera window (DV1737): a worn tape's picture on a curved tube. The luma is sharper than the colour, which smears to
// the right; the lines jitter, a tracking band crawls up, noise lies over all. night: the green picture of the night vision.
shader_type canvas_item;

uniform float signal = 1.0; // 0: no picture, noise alone
uniform float burst = 0.0;  // 1 as the camera is switched, falling to 0
uniform float night = 0.0;
uniform float lines = 240.0;
uniform float seed = 0.0;

float hash(vec2 p) {
	vec3 p3 = fract(vec3(p.xyx) * 0.1031);
	p3 += dot(p3, p3.yzx + 33.33);
	return fract((p3.x + p3.y) * p3.z);
}

float luma(vec3 c) { return dot(c, vec3(0.299, 0.587, 0.114)); }

void fragment() {
	vec2 tube = UV * 2.0 - 1.0;
	tube *= 1.0 + tube.yx * tube.yx * vec2(0.025, 0.035);
	vec2 uv = tube * 0.5 + 0.5;
	float frame = floor(TIME * 20.0) + seed * 57.0;
	float clock = frame / 20.0;
	float line = floor(uv.y * lines);
	float rough = hash(vec2(line, mod(frame, 311.0))) - 0.5;
	// the band where the tape is off its track, and the torn lines at the foot where the heads switch
	float band = 1.0 - smoothstep(0.0, 0.05, abs(uv.y - 1.15 + fract(clock * 0.045) * 1.3));
	float foot = smoothstep(0.975, 1.0, uv.y);
	float shift = rough * (0.0015 + band * 0.018 + foot * 0.05 + burst * 0.2) + sin(uv.y * 7.0 + clock * 1.9) * 0.0007;
	vec2 at = vec2(uv.x + shift, fract(uv.y + burst * burst * 0.35));
	vec3 rgb = texture(TEXTURE, at).rgb;
	float y = luma(rgb);
	vec3 smear = vec3(0.0);
	for (int i = 0; i < 5; i++) {
		vec3 c = texture(TEXTURE, at - vec2(float(i) * 0.0035 - 0.002, 0.0)).rgb;
		smear += c - luma(c);
	}
	// a ghost of the edges to the right, as a worn head leaves
	y += (y - luma(texture(TEXTURE, at - vec2(0.006, 0.0)).rgb)) * 0.18;
	rgb = y + smear / 5.0 * 0.85;
	rgb = mix(rgb, pow(max(y, 0.0), 0.75) * 1.25 * vec3(0.32, 1.0, 0.42), night);
	rgb = rgb * 0.93 + vec3(0.022, 0.024, 0.032) * (1.0 - night);
	float grain = hash(vec2(floor(uv.x * lines * 1.5), line) + mod(frame, 97.0) * vec2(13.7, 7.3)) - 0.5;
	vec3 tint = mix(vec3(1.0), vec3(0.4, 1.0, 0.5), night);
	rgb += grain * (0.055 + night * 0.06 + band * 0.22 + foot * 0.35 + burst * 0.7) * tint;
	rgb = mix(vec3(0.16 + grain * 0.32 + band * 0.12), rgb, signal);
	rgb *= 0.9 + 0.1 * cos((uv.y * lines - 0.5) * TAU);
	rgb *= 1.0 - 0.38 * dot(tube, tube) * 0.5;
	vec2 edge = smoothstep(vec2(1.0), vec2(0.985), abs(tube));
	COLOR = vec4(max(rgb, 0.0) * edge.x * edge.y, 1.0);
}
