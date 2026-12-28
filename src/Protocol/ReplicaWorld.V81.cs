using Anomaly.Core.Motion;

namespace Anomaly.Protocol;

// Protocol version 81 (DV416): an entity's free motion (NetField.Flight). A new segment starts within the tick that sent it (a hit, a
// bounce, a landing), while the client draws a little in the past: the segments it replaced are kept, so the one under way at the drawn
// time is drawn, a slide to its end.

public sealed partial class ReplicaEntity
{
    private const int FlightHistory = 6;
    private readonly (FlightArc Arc, double From)[] _flights = new (FlightArc, double)[FlightHistory]; // the segments before the state's and when they started, newest first
    private int _flightCount;
    private double _flightFrom; // when the state's own started

    // The state's segment is replaced at `tick`. None takes over from a slide when that has come to its end, else at once (a fall would go on through the floor).
    private void KeepFlight(long tick)
    {
        for (int i = Math.Min(_flightCount, FlightHistory - 1); i > 0; i--)
            _flights[i] = _flights[i - 1];
        _flights[0] = (_state.Flight, _state.Flight.IsNone ? _flightFrom : _state.Flight.StartTick);
        _flightCount = Math.Min(_flightCount + 1, FlightHistory);
        _flightFrom = _state.Flight is { IsMoving: true, Gravity: 0f, VLift: 0f } ? tick : double.NegativeInfinity;
    }

    private void ForgetFlights() => (_flightCount, _flightFrom) = (0, double.NegativeInfinity);

    /// <summary>
    /// The free motion to draw at <paramref name="renderTick"/>: the newest segment that started by then (the state's or one it replaced);
    /// none when the newest that started is none. Before the oldest kept one started it is held at its start (a thing thrown out of a hand
    /// is in the world only from its throw on).
    /// </summary>
    public FlightArc FlightAt(double renderTick) => FlightAt(renderTick, out _);

    /// <summary>The same, and the segment that takes over from it (<paramref name="next"/>); none when it is the newest.</summary>
    public FlightArc FlightAt(double renderTick, out FlightArc next)
    {
        next = FlightArc.None;
        FlightArc arc = _state.Flight;
        if ((arc.IsNone ? _flightFrom : arc.StartTick) <= renderTick)
            return arc;
        for (int i = 0; i < _flightCount; i++)
        {
            (FlightArc older, double from) = _flights[i];
            if (from <= renderTick)
            {
                next = arc;
                return older;
            }
            arc = older;
        }
        return arc;
    }
}
