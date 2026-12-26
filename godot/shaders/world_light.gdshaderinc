// D288: the lighting function of every lit world material (after light_grid.gdshaderinc). The lamps and flashlights are Godot lights,
// lit as plain Lambert diffuse with their shadows; the one directional light, the sun, reaches only where anomaly_sun_share lets it (set in
// fragment(): anomaly_sun_share = anomaly_sun_share_at(world_pos, world_normal, length(VERTEX))), so it never lights the inside of the station
// past the reach of its shadow.

// The lamps' summed light on a surface levels off at anomaly_light_cap times the picture's own colour (0: no limit), as tg's corner light is held
// at 1 (lighting_corner.dm update_objects). Up to this share of the cap it is left as it is, above it it bends over smoothly, so a pale thing
// keeps its picture under several lamps, a face turned to a lamp stays brighter than one turned away, and dim places are as they were.
const float ANOMALY_LIGHT_KNEE = 0.4;

varying float anomaly_sun_share;
#ifdef ANOMALY_WRAP_VARYING
varying float anomaly_wrap; // set in fragment(): 0.5 for a picture turned to the eye, 0 for a solid (prop_atlas, whose MultiMesh holds both)
#endif

void light() {
	float share = LIGHT_IS_DIRECTIONAL ? anomaly_sun_share : 1.0;
	// a flat picture turned to the eye stands for a whole body: a light behind it still lights it at half (ANOMALY_PICTURE_LIGHT, the billboards)
#ifdef ANOMALY_PICTURE_LIGHT
	float wrap = 0.5;
#else
#ifdef ANOMALY_WRAP_VARYING
	float wrap = anomaly_wrap;
#else
	float wrap = 0.0;
#endif
#endif
	float facing = wrap + (1.0 - wrap) * clamp(dot(NORMAL, LIGHT), 0.0, 1.0);
	vec3 add = facing * ATTENUATION * LIGHT_COLOR / PI * share;
	if (anomaly_light_cap <= 0.0) {
		DIFFUSE_LIGHT += add;
	} else {
		// the running sum is unbent, this light added, and the sum bent again: the order of the lights does not matter; the hue is kept
		float knee = ANOMALY_LIGHT_KNEE * anomaly_light_cap;
		float room = anomaly_light_cap - knee;
		float bent = max(DIFFUSE_LIGHT.r, max(DIFFUSE_LIGHT.g, DIFFUSE_LIGHT.b));
		float over = min((bent - knee) / room, 0.999);
		vec3 sum = DIFFUSE_LIGHT * (over > 0.0 ? (knee + room * over / (1.0 - over)) / bent : 1.0) + add;
		float top = max(sum.r, max(sum.g, sum.b));
		over = (top - knee) / room;
		DIFFUSE_LIGHT = over > 0.0 ? sum * ((knee + room * over / (1.0 + over)) / top) : sum;
	}
}
