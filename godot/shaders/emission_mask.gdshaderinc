// tg's emissives (__HELPERS/lighting.dm) as a picture's emission mask (Shared/Icons/AppearanceCompositor.cs, ComposedRaster.Emission): per pixel how lit
// it stays whatever the light, red tg's bloom kind, green the no-bloom kind, blue the specular kind. BYOND adds the emissive plane to the lighting plane,
// so an emissive pixel shows its own colour in the dark; the bloom kind gets tg's bloom filter, here a gain over the glow's threshold (game.tscn, 1.3).
// The specular kind brightens only where the light is above tg's cutoff (render_plate.dm:151-156, :243-249).

const float ANOMALY_BLOOM_GAIN = 1.6;                 // a bloom pixel's light: as bright as the lamp's glow sheet drew a lit tube (MapRenderer, before the mask)
const float ANOMALY_SPECULAR_CUTOFF = 0.3;            // tg's SPECULAR_EMISSIVE_CUTOFF
const float ANOMALY_SPECULAR_CONTRAST = 1.4;          // tg's SPECULAR_EMISSIVE_OVERLAY_CONTRAST

// The light a pixel of the mask's value shows with: at least the emissive's strength, the bloom kind above it; the specular kind adds the light above the cutoff.
vec3 anomaly_emissive_light(vec3 anomaly_light, vec3 anomaly_mask) {
	vec3 anomaly_shown = max(anomaly_light, vec3(max(anomaly_mask.r, anomaly_mask.g)));
	anomaly_shown += vec3(anomaly_mask.r * (ANOMALY_BLOOM_GAIN - 1.0));
	anomaly_shown += anomaly_mask.b * ANOMALY_SPECULAR_CONTRAST * max(anomaly_light - vec3(ANOMALY_SPECULAR_CUTOFF), vec3(0.0));
	return anomaly_shown;
}

#ifndef ANOMALY_NO_MASK_SAMPLER
// black (the default): nothing glows
uniform sampler2D emission_mask : hint_default_black, filter_nearest, repeat_disable;
#endif
