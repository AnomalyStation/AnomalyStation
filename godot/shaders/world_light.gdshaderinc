// D288: the lighting function of every lit world material (after light_grid.gdshaderinc). The lamps and flashlights are Godot lights,
// lit as plain Lambert diffuse with their shadows; the one directional light, the sun, reaches only where anomaly_sun_share lets it (set in
// fragment(): anomaly_sun_share = anomaly_sun_share_at(world_pos, world_normal, length(VERTEX))), so it never lights the inside of the station
// past the reach of its shadow.

// the Godot light of one unit of tg's corner light at its peak (LightLayer.LampEnergy)
const float ANOMALY_LAMP_LUM = 3.0;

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
	vec3 sum = DIFFUSE_LIGHT + facing * ATTENUATION * LIGHT_COLOR / PI * share;
	// tg's corner (lighting_corner.dm update_objects, TgLightMath.CapFactor): the summed light's brightest channel is held at the cap, its
	// hue kept, so stacked sources do not burn out; the grid's cap (anomaly_light_cap, 0 for none) over a unit of tg's light leaves one lamp as it was
	float cap = anomaly_light_cap * ANOMALY_LAMP_LUM;
	float top = max(sum.r, max(sum.g, sum.b));
	DIFFUSE_LIGHT = anomaly_light_cap > 0.0 && top > cap ? sum * (cap / top) : sum;
}
