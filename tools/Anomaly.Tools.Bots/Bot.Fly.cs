using System.Globalization;
using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Tools.Bots;

// The flying bot: it takes the dev commands' flight, goes to a corner outside the station and flies rounds of it in open space
// (FlightPlanner), so a run shows what players in space cost the server. It needs a server with dev commands.

public sealed partial class Bot
{
    private const int FlyOnAt = 10, GodModeAt = 15, TeleportAt = 20, FlyFrom = 60;

    // How far under and over a station's own levels a bot flies where space goes on there
    private const int LevelsPast = 6;

    private FlightPlanner _flight;
    private BuiltBox? _box;
    private int _flightUpdates;

    /// <summary>The flying bot's planner, null for the others.</summary>
    public FlightPlanner Flight => _flight;

    private void ResetFlight()
    {
        _box = null;
        _flightUpdates = 0;
        _flight?.Reset();
    }

    private void Fly()
    {
        if (Options.Predict && _predictor == null && !TryStartPredictor()) return;
        int level = LevelOf(out int height);
        if (level == 0) return;
        _flight ??= new FlightPlanner(_random);
        var map = new ReplicaRouteMap(Replica);
        _box ??= StationBox(map, level);
        BotWish wish = default;
        if (_box is { } box)
        {
            switch (++_flightUpdates)
            {
                case FlyOnAt:
                    SendDevCommand("fly me");
                    break;
                case GodModeAt:
                    SendDevCommand("godmode me"); // space has no air
                    break;
                case TeleportAt:
                    (int x, int y) = FlightPlanner.CornerAt(box, _random.Next(0, 4), FlightPlanner.FarTiles, map.Width, map.Height);
                    SendDevCommand(string.Create(CultureInfo.InvariantCulture, $"tp me {x} {y} {box.LowLevel}"));
                    break;
                case >= FlyFrom:
                {
                    OwnBody own = BuildOwnBody();
                    if (!own.Have || !Replica.SameStack(level, box.LowLevel)) break;
                    int over = (level - box.LowLevel) * Replica.LevelHeight + height;
                    wish = _flight.Update(box, own.PosX, own.PosY, over, map.Width, map.Height, Replica.LevelHeight);
                    break;
                }
            }
        }
        SendWish(wish);
    }

    // What is built on the levels of the station the bot is at.
    private BuiltBox? StationBox(ReplicaRouteMap map, int level)
    {
        if (Replica.Cells.GridOf(level) is not { } grid || grid.FieldLow > grid.FieldHigh)
            return BuiltBox.Of(map, level, Replica.IsLinkedBelow);
        return BuiltBox.Of(map, grid.FieldLow, grid.FieldHigh) is { } box
            ? box with { Under = Math.Min(LevelsPast, grid.FieldLow - grid.Low), Over = Math.Min(LevelsPast, grid.High - grid.FieldHigh) } : null;
    }

    // The level the bot is on (0: not known yet) and its feet's height over that level's floor.
    private int LevelOf(out int height)
    {
        height = 0;
        if (_predictor != null)
        {
            height = _predictor.Predicted.Height;
            return _predictor.Predicted.Z;
        }
        if (Replica.OwnEntity == 0 || !Replica.TryGet(Replica.OwnEntity, out ReplicaEntity entity)) return 0;
        height = entity.State.Height;
        return entity.State.Z;
    }
}
