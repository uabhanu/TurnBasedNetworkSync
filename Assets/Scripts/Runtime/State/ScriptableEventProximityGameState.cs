namespace Runtime.State
{
  using Obvious.Soap;
  using UnityEngine;

  [CreateAssetMenu(fileName = "ScriptableEvent" + nameof(ProximityGameState) , menuName = "Soap/ScriptableEvents/" + nameof(ProximityGameState))]
  public class ScriptableEventProximityGameState : ScriptableEvent<ProximityGameState> {}
}