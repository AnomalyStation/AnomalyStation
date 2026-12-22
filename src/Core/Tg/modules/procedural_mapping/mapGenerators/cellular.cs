// Translated from tgstation (snapshot 1d99bd7f): code/modules/procedural_mapping/mapGenerators/cellular.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// Very Simple Cellular Automata generators
// Mostly for better caves

// tg: code/modules/procedural_mapping/mapGenerators/cellular.dm:6
public partial class datum_map_generator_ca : datum_map_generator
{
    // tg: code/modules/procedural_mapping/mapGenerators/cellular.dm:16  (hand-declared: the converter would type `start` as a path)
    public turf start;

    // tg: code/modules/procedural_mapping/mapGenerators/cellular.dm:18
    public override object defineRegion(turf Start = null, turf End = null, object replace = null)
    {
        object dot = base.defineRegion(Start, End, replace ?? 0);

        float min_x = MathF.Min(Start.x, End.x);
        float max_x = MathF.Max(Start.x, End.x);
        float min_y = MathF.Min(Start.y, End.y);
        float max_y = MathF.Max(Start.y, End.y);
        width = max_x - min_x;
        height = max_y - min_y;

        //We assume 2D everywhere anyway
        start = locate(min_x, min_y, Start.z);
        return dot;
    }

    // tg: code/modules/procedural_mapping/mapGenerators/cellular.dm:31
    public virtual void initialize()
    {
        old_state = Dm.list_n((int)width);
        for (int x = 1; x <= width; x++)
        {
            DmList column = Dm.list_n((int)height);
            old_state[x] = column;
            for (int y = 1; y <= height; y++)
                column[y] = rand(0, 1);
        }

        current_state = old_state.Copy();
    }

    // tg: code/modules/procedural_mapping/mapGenerators/cellular.dm:40
    public override void generate()
    {
        //Abandon all hope for efficency all who enter here
        //Maybe some less basic implemetation later, but this is just simple admin tool
        initialize();

        for (int generation = 1; generation <= iterations; generation++)
        {
            for (int x = 1; x <= width; x++)
                for (int y = 1; y <= height; y++)
                    ((DmList)current_state[x])[y] = apply_rule(x, y);
            //copy state over (a shallow copy, as DM's Copy: the columns are shared)
            old_state = current_state.Copy();
        }

        for (int x = 1; x <= width; x++)
        {
            for (int y = 1; y <= height; y++)
            {
                turf T = locate(start.x + x - 1, start.y + y - 1, start.z);
                if (T != null)
                    Waiting.NoSleep(T.ChangeTurf(type_map[(int)Dm.num(((DmList)current_state[x])[y]) + 1]));
            }
        }
    }

    // tg: code/modules/procedural_mapping/mapGenerators/cellular.dm:58
    public virtual object apply_rule(int x, int y)
    {
        float value = 0;
        for (int dist_x = -1; dist_x <= 1; dist_x++)
        {
            for (int dist_y = -1; dist_y <= 1; dist_y++)
            {
                int n_x = x + dist_x;
                int n_y = y + dist_y;
                if (n_x < 1 || n_x > width || n_y < 1 || n_y > height)
                {
                    if (Dm.truthy(loop_edges))
                    {
                        if (n_x < 1)
                            n_x = (int)width;
                        else if (n_x > width)
                            n_x = 1;
                        if (n_y < 1)
                            n_y = (int)height;
                        else if (n_y > height)
                            n_y = 1;
                    }
                    else
                    {
                        value += edge_value;
                        continue;
                    }
                }
                value += Dm.num(((DmList)old_state[n_x])[n_y]);
            }
        }
        value -= Dm.num(((DmList)old_state[x])[y]);

        if (Dm.@in(value, b_rule))
            return 1;
        if (Dm.@in(value, s_rule))
            return ((DmList)old_state[x])[y];
        return 0;
    }
}
