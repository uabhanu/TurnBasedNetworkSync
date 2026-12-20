namespace Architecture.Contracts
{
  /// <summary>
  ///   Contract for scene-level or UI listeners binding to SOAP ScriptableEvent simulation pipeline channels.
  /// </summary>
  public interface ISimulationPipelineListener
  {
    bool IsListening{get;}

    void HandleCommandSubmitted(ICommand command);
    void HandleTickDispatched(uint tick);
  }
}