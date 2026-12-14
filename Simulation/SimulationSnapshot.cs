namespace LotterySimulator.Simulation;

public enum SimulationStopReason
{
    Idle,
    Running,
    UserStopped,
    JackpotWon,
}

public sealed record SimulationSnapshot(
    long TicketsGenerated,
    TimeSpan Elapsed,
    IReadOnlyList<long> DivisionCounts,
    SimulationStopReason StopReason,
    long JackpotTicketNumber);
