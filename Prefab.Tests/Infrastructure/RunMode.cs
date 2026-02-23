namespace Prefab.Tests.Infrastructure;

/// <summary>
/// Represents the execution mode for the reusable test harness.
/// </summary>
public enum RunMode
{
    /// <summary>
    /// Fixed ports and persistent infrastructure resources; ideal for F5 debugging.
    /// </summary>
    DebugPersistent,

    /// <summary>
    /// Dynamic ports and disposable infrastructure; safe for parallel CI execution.
    /// </summary>
    EphemeralIsolated
}
