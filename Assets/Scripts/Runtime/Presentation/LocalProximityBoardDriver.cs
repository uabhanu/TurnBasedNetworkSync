namespace Runtime.Presentation
{
  using Commands;
  using Obvious.Soap;
  using State;
  using UnityEngine;

  public sealed class LocalProximityBoardDriver : MonoBehaviour
  {
    private const int MinCellIndex = 0;
    private const uint InitialTick = 0u;
    private const uint InitialRollbackCount = 0u;
    private const uint InitialCommandId = 1u;
    private const uint DefaultMatchSeed = 1337u;
    private const ushort DefaultSimulatedRttMs = 0;

    [Header("SOAP Event Channels")]
    [SerializeField] private ScriptableEventInt _cellSelectedEvent;

    [SerializeField] private ScriptableEventProximityGameState _stateUpdatedEvent;
    [SerializeField] private ScriptableEventNetworkDiagnosticsSnapshot _diagnosticsUpdatedEvent;

    [Header("Match Settings")]
    [SerializeField] private uint _matchSeed = DefaultMatchSeed;

    [SerializeField] private ushort _simulatedRttMs = DefaultSimulatedRttMs;

    private ProximityGameState _gameState;
    private NetworkDiagnosticsSnapshot _diagnostics;
    private uint _nextCommandId;
    private bool _isInitialised;

    public ScriptableEventInt CellSelectedEvent{get => _cellSelectedEvent; set => _cellSelectedEvent = value;}
    public ScriptableEventProximityGameState StateUpdatedEvent{get => _stateUpdatedEvent; set => _stateUpdatedEvent = value;}
    public ScriptableEventNetworkDiagnosticsSnapshot DiagnosticsUpdatedEvent{get => _diagnosticsUpdatedEvent; set => _diagnosticsUpdatedEvent = value;}
    public ushort SimulatedRttMs{get => _simulatedRttMs; set => _simulatedRttMs = value;}
    public ProximityGameState CurrentState => _gameState;
    public NetworkDiagnosticsSnapshot CurrentDiagnostics => _diagnostics;

    private void Start()
    {
      if(!_isInitialised) { Initialize(_matchSeed); }
    }

    private void OnDisable() { UnsubscribeFromCellSelected(); }

    private void OnDestroy() { UnsubscribeFromCellSelected(); }

    public void Initialize(uint seed = DefaultMatchSeed)
    {
      UnsubscribeFromCellSelected();

      if(_cellSelectedEvent != null) { _cellSelectedEvent.OnRaised += HandleCellSelected; }

      _matchSeed = seed;
      _nextCommandId = InitialCommandId;
      _gameState = new ProximityGameState { SimulationTick = InitialTick , ActivePlayerId = ProximityGameState.Player1Id , TileDealer = new XorShift32(_matchSeed) };
      _gameState.DrawNextTile();
      _diagnostics = new NetworkDiagnosticsSnapshot { SimulationTick = _gameState.SimulationTick , SimulatedRttMs = _simulatedRttMs , RollbackCount = InitialRollbackCount };
      _isInitialised = true;

      BroadcastSnapshots();
    }

    private void UnsubscribeFromCellSelected()
    {
      if(_cellSelectedEvent != null) { _cellSelectedEvent.OnRaised -= HandleCellSelected; }
    }

    private void HandleCellSelected(int cellIndex)
    {
      if(cellIndex < MinCellIndex || cellIndex >= ProximityGameState.TotalCells) { return; }

      byte targetCellIndex = (byte)cellIndex;
      if(_gameState.Owners[targetCellIndex] != ProximityGameState.EmptyOwner) { return; }

      var command = new PlaceTileCommand { CommandId = _nextCommandId , TargetTick = _gameState.SimulationTick , PlayerId = _gameState.ActivePlayerId , CellIndex = targetCellIndex , TileValue = _gameState.NextTileValue };

      _nextCommandId++;
      command.Execute(ref _gameState);

      _diagnostics.SimulationTick = _gameState.SimulationTick;
      _diagnostics.SimulatedRttMs = _simulatedRttMs;

      BroadcastSnapshots();
    }

    private void BroadcastSnapshots()
    {
      if(_stateUpdatedEvent != null) { _stateUpdatedEvent.Raise(_gameState); }

      if(_diagnosticsUpdatedEvent != null) { _diagnosticsUpdatedEvent.Raise(_diagnostics); }
    }
  }
}