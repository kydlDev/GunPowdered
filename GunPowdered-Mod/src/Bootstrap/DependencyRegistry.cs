// DependencyRegistry.cs - The shared services every feature gets (spec "DependencyRegistry"): built once by

using System;
using GunPowdered.Integrations.Valheim;
using KydlCore.Common;
using KydlCore.Core;

namespace GunPowdered.Bootstrap;

/// <summary>
///     The shared services every feature gets (spec "DependencyRegistry"): built once by <see cref="ModInstaller" />.
///     Pure layers receive what they need from here through their constructors (trace sink, clock) instead of reaching
///     for statics.
/// </summary>
internal sealed class DependencyRegistry
{
    internal DependencyRegistry()
    {
        Trace = line => ModLog.Verbose(line);
        Clock = new GameClock();
    }

    /// The trace sink of pure code (MIGRATION_DECISIONS B10): ModLog.Verbose (written only while [DebugLog] Enable is
    /// on).
    internal Action<string> Trace { get; }

    /// Game time for pure code (Time.time).
    internal IClock Clock { get; }
}
