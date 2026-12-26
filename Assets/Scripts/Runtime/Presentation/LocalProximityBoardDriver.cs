namespace Runtime.Presentation
{
  using Commands;
  using Obvious.Soap;
  using Simulation;
  using State;
  using UnityEngine;

  public sealed class LocalProximityBoardDriver : MonoBehaviour
  {
    private const uint DefaultMatchSeed = 1337u;
    private const ushort DefaultSimulatedRttMs = 0;
    private const uint InitialCommandId = 1u;
    private const uint InitialRollbackCount = 0u;
    private const int MinCellIndex = 0;
    private const int ZeroCount = 0;

    private NetworkDiagnosticsSnapshot _diagnostics;
    private bool _isInitialised;
    private uint _nextCommandId;
    private ProximityRollbackReconciler _reconciler;

    [Header("SOAP Event Channels")]
    [SerializeField] private ScriptableEventInt cellSelectedEvent;
    [SerializeField] private ScriptableEventNetworkDiagnosticsSnapshot diagnosticsUpdatedEvent;
    [SerializeField] private ScriptableEventProximityGameState stateUpdatedEvent;

    [Header("Match Settings")]
    [SerializeField] private uint matchSeed = DefaultMatchSeed;
    [SerializeField] private ushort simulatedRttMs = DefaultSimulatedRttMs;

    [Header("Rollback Buffer Settings")]
    [SerializeField] private int commandLogCapacity = ProximityRollbackReconciler.DefaultCommandLogCapacity;
    [SerializeField] private int snapshotCapacity = ProximityRollbackReconciler.DefaultSnapshotCapacity;

    public ScriptableEventInt CellSelectedEvent{get => cellSelectedEvent; set => cellSelectedEvent = value;}
    public ScriptableEventProximityGameState StateUpdatedEvent{get => stateUpdatedEvent; set => stateUpdatedEvent = value;}
    public ScriptableEventNetworkDiagnosticsSnapshot DiagnosticsUpdatedEvent{get => diagnosticsUpdatedEvent; set => diagnosticsUpdatedEvent = value;}
    public ushort SimulatedRttMs{get => simulatedRttMs; set => simulatedRttMs = value;}
    public ProximityGameState CurrentState => _reconciler != null ? _reconciler.CurrentState : default;
    public NetworkDiagnosticsSnapshot CurrentDiagnostics => _diagnostics;
    public uint RollbackCount => _reconciler != null ? _reconciler.RollbackCount : InitialRollbackCount;
    public int SnapshotCount => _reconciler != null ? _reconciler.SnapshotCount : ZeroCount;

    private void Start()
    {
      if(!_isInitialised) { Initialize(matchSeed); }
    }

    private void OnDisable() { UnsubscribeFromCellSelected(); }

    private void OnDestroy() { UnsubscribeFromCellSelected(); }

    public void Initialize(uint seed = DefaultMatchSeed)
    {
      UnsubscribeFromCellSelected();

      if(cellSelectedEvent != null) { cellSelectedEvent.OnRaised += HandleCellSelected; }

      matchSeed = seed;
      _nextCommandId = InitialCommandId;

      if(_reconciler == null) { _reconciler = new(snapshotCapacity , commandLogCapacity); }

      _reconciler.Initialise(matchSeed);
      _isInitialised = true;

      RefreshDiagnostics();
      BroadcastSnapshots();
    }

    public bool SubmitCommand(in PlaceTileCommand command)
    {
      if(!_isInitialised) { return false; }

      bool accepted = _reconciler.TrySubmitCommand(in command , out _);
      if(!accepted) { return false; }

      RefreshDiagnostics();
      BroadcastSnapshots();
      return true;
    }

    private void UnsubscribeFromCellSelected()
    {
      if(cellSelectedEvent != null) { cellSelectedEvent.OnRaised -= HandleCellSelected; }
    }

    private void HandleCellSelected(int cellIndex)
    {
      if(!_isInitialised || cellIndex < MinCellIndex || cellIndex >= ProximityGameState.TotalCells) { return; }

      ProximityGameState currentState = _reconciler.CurrentState;
      byte targetCellIndex = (byte)cellIndex;

      PlaceTileCommand command = new() { CommandId = _nextCommandId , TargetTick = currentState.SimulationTick , PlayerId = currentState.ActivePlayerId , CellIndex = targetCellIndex , TileValue = currentState.NextTileValue };

      if(ProximityRuleset.ValidateMove(in currentState , in command) != MoveValidationResult.Valid) { return; }

      _nextCommandId++;
      SubmitCommand(in command);
    }

    private void RefreshDiagnostics() { _diagnostics = new() { SimulationTick = _reconciler.CurrentState.SimulationTick , SimulatedRttMs = simulatedRttMs , RollbackCount = _reconciler.RollbackCount }; }

    private void BroadcastSnapshots()
    {
      ProximityGameState currentState = _reconciler.CurrentState;

      if(stateUpdatedEvent != null) { stateUpdatedEvent.Raise(currentState); }

      if(diagnosticsUpdatedEvent != null) { diagnosticsUpdatedEvent.Raise(_diagnostics); }
    }
  }
}