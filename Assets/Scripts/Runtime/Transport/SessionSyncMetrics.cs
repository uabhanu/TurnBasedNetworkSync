namespace Runtime.Transport
{
  using System;
  using System.Runtime.InteropServices;

  [StructLayout(LayoutKind.Sequential , Pack = 1)]
  public struct SessionSyncMetrics : IEquatable<SessionSyncMetrics>
  {
    public SessionSyncStatus Status;

    public uint DesyncCount;
    public uint VerifiedDigestCount;
    public uint SnapshotsSent;
    public uint SnapshotsApplied;
    public uint CommandsSent;
    public uint CommandsReceived;
    public uint LastDesyncTick;
    public byte LastDesyncPeerId;

    public readonly bool Equals(SessionSyncMetrics other) { return Status == other.Status && DesyncCount == other.DesyncCount && VerifiedDigestCount == other.VerifiedDigestCount && SnapshotsSent == other.SnapshotsSent && SnapshotsApplied == other.SnapshotsApplied && CommandsSent == other.CommandsSent && CommandsReceived == other.CommandsReceived && LastDesyncTick == other.LastDesyncTick && LastDesyncPeerId == other.LastDesyncPeerId; }

    public readonly override bool Equals(object obj) => obj is SessionSyncMetrics other && Equals(other);

    public readonly override int GetHashCode()
    {
      HashCode hash = new();
      hash.Add(Status);
      hash.Add(DesyncCount);
      hash.Add(VerifiedDigestCount);
      hash.Add(SnapshotsSent);
      hash.Add(SnapshotsApplied);
      hash.Add(CommandsSent);
      hash.Add(CommandsReceived);
      hash.Add(LastDesyncTick);
      hash.Add(LastDesyncPeerId);
      return hash.ToHashCode();
    }

    public static bool operator ==(SessionSyncMetrics left , SessionSyncMetrics right) => left.Equals(right);

    public static bool operator !=(SessionSyncMetrics left , SessionSyncMetrics right) => !left.Equals(right);
  }
}