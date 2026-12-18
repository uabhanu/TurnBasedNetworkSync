namespace Runtime.Presentation
{
  using State;

  public interface IProximityBoardView
  {
    void RenderState(in ProximityGameState state);
  }
}