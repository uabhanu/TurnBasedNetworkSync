namespace Architecture.Contracts
{
  public interface ILocalExecutionPipeline
  {
    bool IsProcessing{get;}
    uint CurrentTick{get;}

    void EnqueueCommand(ICommand command);
    void StepSimulation();
    void ClearBuffer();
  }
}