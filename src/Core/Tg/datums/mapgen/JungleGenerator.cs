// Translated from tgstation (snapshot 1d99bd7f): code/datums/mapgen/JungleGenerator.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/datums/mapgen/JungleGenerator.dm:4
public partial class datum_map_generator_jungle_generator : datum_map_generator
{
    /// The random offset applied to square coordinates, causes intermingling at biome borders
    private const float BIOME_RANDOM_SQUARE_DRIFT = 2;

    ///Seeds the perlin noise with a random number.
    // tg: code/datums/mapgen/JungleGenerator.dm:36
    public override async DmTask generate_terrain(DmList turfs = null, area generate_in = null)
    {
        await base.generate_terrain(turfs, generate_in);
        float height_seed = rand(0, 50000);
        float humidity_seed = rand(0, 50000);
        float heat_seed = rand(0, 50000);

        foreach (turf gen_turf in Dm.each<turf>(turfs)) //Go through all the turfs and generate them
        {
            float drift_x = (gen_turf.x + rand(-BIOME_RANDOM_SQUARE_DRIFT, BIOME_RANDOM_SQUARE_DRIFT)) / perlin_zoom;
            float drift_y = (gen_turf.y + rand(-BIOME_RANDOM_SQUARE_DRIFT, BIOME_RANDOM_SQUARE_DRIFT)) / perlin_zoom;

            float height = rustg_noise_get_at_coordinates(height_seed, drift_x, drift_y);

            object selected_biome;
            if (height <= 0.85f) //If height is less than 0.85, we generate biomes based on the heat and humidity of the area.
            {
                float humidity = rustg_noise_get_at_coordinates(humidity_seed, drift_x, drift_y);
                float heat = rustg_noise_get_at_coordinates(heat_seed, drift_x, drift_y);
                object heat_level = heat <= 0.25f ? BIOME_LOW_HEAT : heat <= 0.5f ? BIOME_LOWMEDIUM_HEAT : heat <= 0.75f ? BIOME_HIGHMEDIUM_HEAT : BIOME_HIGH_HEAT;
                object humidity_level = humidity <= 0.25f ? BIOME_LOW_HUMIDITY : humidity <= 0.5f ? BIOME_LOWMEDIUM_HUMIDITY : humidity <= 0.75f ? BIOME_HIGHMEDIUM_HUMIDITY : BIOME_HIGH_HUMIDITY;
                selected_biome = ((DmList)possible_biomes[heat_level])[humidity_level];
            }
            else //Over 0.85; It's a mountain
                selected_biome = typeof(datum_biome_mountain);
            datum_biome biome = (datum_biome)SSmapping.biomes[selected_biome]; //Get the instance of this biome from SSmapping
            await biome.generate_turf(gen_turf);
            CHECK_TICK();
        }
    }
}
