namespace Runtime.State
{
  using Obvious.Soap;
  using UnityEngine;

  [CreateAssetMenu(fileName = "ScriptableEvent" + nameof(NetworkDiagnosticsSnapshot) , menuName = "Soap/ScriptableEvents/" + nameof(NetworkDiagnosticsSnapshot))]
  public class ScriptableEventNetworkDiagnosticsSnapshot : ScriptableEvent<NetworkDiagnosticsSnapshot> {}
}