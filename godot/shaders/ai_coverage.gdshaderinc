// DV386. A transparent foreground can sit over a different, covered depth sample.
// Test its own instance anchor before blending. Map w is zero outside AI, negative when blind.
global uniform sampler2D anomaly_ai_coverage;
global uniform vec4 anomaly_ai_map;

bool ai_main_eye(uint layers, vec3 camera, vec3 main_camera) {
	return anomaly_ai_map.w != 0.0 && (layers & (1u << 19u)) != 0u && distance(camera, main_camera) < 0.001;
}

bool ai_tile_covered(vec3 origin) {
	if (anomaly_ai_map.w <= 0.0) { return false; }
	ivec2 tile = ivec2(floor(vec2(origin.x, -origin.z) / 2.0)) + ivec2(1);
	int level = int(floor((origin.y + 0.001) / anomaly_ai_map.w));
	if (any(lessThan(tile, ivec2(1))) || any(greaterThan(tile, ivec2(anomaly_ai_map.xy)))
			|| level < 0 || level >= int(anomaly_ai_map.z)) { return false; }
	ivec2 chunk = tile / 8;
	ivec2 within = tile - max(chunk * 8, ivec2(1));
	ivec2 texel = ivec2(chunk.x * 8 + within.y, level * (int(anomaly_ai_map.y) / 8 + 1) + chunk.y);
	int bits = int(round(texelFetch(anomaly_ai_coverage, texel, 0).r * 255.0));
	return (bits & (1 << within.x)) != 0;
}

bool ai_hidden(vec3 origin, uint layers, vec3 camera, vec3 main_camera) {
	if (!ai_main_eye(layers, camera, main_camera)) { return false; }
	return !ai_tile_covered(origin);
}
