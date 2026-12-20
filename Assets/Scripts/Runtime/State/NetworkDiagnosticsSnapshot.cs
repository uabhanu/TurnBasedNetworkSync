namespace Runtime.State
{
  using System;
  using System.Runtime.InteropServices;

  [Serializable]
  [StructLayout(LayoutKind.Sequential , Pack = 1)]
  public struct NetworkDiagnosticsSnapshot : IEquatable<NetworkDiagnosticsSnapshot>
  {
    public uint SimulationTick;
    public ushort SimulatedRttMs;
    public uint RollbackCount;

    public readonly bool Equals(NetworkDiagnosticsSnapshot other) { return SimulationTick == other.SimulationTick && SimulatedRttMs == other.SimulatedRttMs && RollbackCount == other.RollbackCount; }

    public readonly override bool Equals(object obj) => obj is NetworkDiagnosticsSnapshot other && Equals(other);

    public readonly override int GetHashCode() => HashCode.Combine(SimulationTick , SimulatedRttMs , RollbackCount);

    public static bool operator ==(NetworkDiagnosticsSnapshot left , NetworkDiagnosticsSnapshot right) => left.Equals(right);

    public static bool operator !=(NetworkDiagnosticsSnapshot left , NetworkDiagnosticsSnapshot right) => !left.Equals(right);
  }
}