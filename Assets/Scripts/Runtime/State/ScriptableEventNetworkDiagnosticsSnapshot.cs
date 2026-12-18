using UnityEngine;
using Obvious.Soap;

namespace Runtime.State
{
    [CreateAssetMenu(fileName = "ScriptableEvent" + nameof(NetworkDiagnosticsSnapshot), menuName = "Soap/ScriptableEvents/"+ nameof(NetworkDiagnosticsSnapshot))]
    public class ScriptableEventNetworkDiagnosticsSnapshot : ScriptableEvent<NetworkDiagnosticsSnapshot>
    {
        
    }
}
