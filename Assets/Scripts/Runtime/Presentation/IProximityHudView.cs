namespace Runtime.Presentation
{
  using State;

  public interface IProximityHudView
  {
    void RenderGameState(in ProximityGameState state);
    void RenderDiagnostics(in NetworkDiagnosticsSnapshot diagnostics);
  }
}