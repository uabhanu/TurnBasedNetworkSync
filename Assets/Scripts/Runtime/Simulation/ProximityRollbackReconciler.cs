namespace Runtime.Simulation
{
  using Commands;
  using State;

  public sealed class ProximityRollbackReconciler
  {
    private const uint InitialRollbackCount = 0u;
    private const uint InitialTick = 0u;
    private const uint RollbackIncrement = 1u;
    private const uint TurnPrngSalt = 0x9E3779B9u;

    private readonly ProximityCommandLog _commandLog;
    private readonly ProximitySnapshotBuffer _snapshotBuffer;

    private ProximityGameState _currentState;
    private bool _isInitialised;
    private uint _rollbackCount;

    public const int DefaultCommandLogCapacity = 256;
    public const int DefaultSnapshotCapacity = 64;

    public ProximityGameState CurrentState => _currentState;
    public ulong CurrentStateHash => ProximityStateHasher.ComputeHash(in _currentState);
    public MatchOutcome CurrentMatchOutcome => ProximityRuleset.EvaluateMatchOutcome(in _currentState);
    public uint RollbackCount => _rollbackCount;
    public int SnapshotCount => _snapshotBuffer.Count;
    public int LoggedCommandCount => _commandLog.Count;
    public bool IsInitialised => _isInitialised;

    public ProximityRollbackReconciler(int snapshotCapacity = DefaultSnapshotCapacity , int commandLogCapacity = DefaultCommandLogCapacity)
    {
      _snapshotBuffer = new(snapshotCapacity);
      _commandLog = new(commandLogCapacity);
    }

    public void Initialise(uint seed , byte playerCount = ProximityGameState.DefaultPlayerCount , byte tileBudget = ProximityGameState.UnlimitedTileBudget , MatchRulesConfig rules = default)
    {
      byte clampedPlayerCount = ProximityGameState.ClampPlayerCount(playerCount);
      MatchRulesConfig sanitisedRules = rules.Sanitised();

      ProximityGameState initialState = new() { SimulationTick = InitialTick , PlayerCount = clampedPlayerCount , ActivePlayerId = ProximityGameState.Player1Id , MatchPhase = MatchPhase.Playing , RuleFlags = sanitisedRules.RuleFlags , TileDealer = new(seed) , TurnPrng = new(seed ^ TurnPrngSalt) };

      ProximityTileDealer.CarveBoardHoles(ref initialState , seed , sanitisedRules);

      byte normalisedTileBudget = tileBudget == ProximityGameState.UnlimitedTileBudget ? ProximityGameState.UnlimitedTileBudget : ProximityTileDealer.ResolveDeckCapacity(tileBudget , initialState.PlayableCellCount);
      initialState.TileBudget = normalisedTileBudget;

      ProximityTileDealer.InitialiseBalancedDecks(ref initialState);
      initialState.SelectInitialActivePlayer();
      ProximityTileDealer.TryDealNextTile(ref initialState , out _);

      Initialise(in initialState);
    }

    public void Initialise(in ProximityGameState initialState)
    {
      _snapshotBuffer.Clear();
      _commandLog.Clear();

      _currentState = initialState;
      _rollbackCount = InitialRollbackCount;
      _isInitialised = true;

      _snapshotBuffer.RecordSnapshot(_currentState.SimulationTick , in _currentState);
    }

    public void ApplyAuthoritativeSnapshot(in ProximityGameState authoritativeState)
    {
      _snapshotBuffer.Clear();
      _commandLog.Clear();

      _currentState = authoritativeState;
      _isInitialised = true;

      _snapshotBuffer.RecordSnapshot(_currentState.SimulationTick , in _currentState);
    }

    public bool TryGetSnapshot(uint tick , out ProximityGameState snapshot) { return _snapshotBuffer.TryGetSnapshot(tick , out snapshot); }

    public bool TrySubmitCommand(in PlaceTileCommand command , out bool didRollback)
    {
      didRollback = false;

      if(!_isInitialised) { return false; }

      if(!_currentState.IsValidPlayerId(command.PlayerId) || command.CellIndex >= ProximityGameState.TotalCells || command.TileValue < ProximityGameState.MinTileValue || command.TileValue > ProximityGameState.MaxTileValue) { return false; }

      if(_commandLog.Contains(command.CommandId , command.PlayerId) || _commandLog.IsFull) { return false; }

      int insertIndex = _commandLog.FindInsertionIndex(in command);
      bool displacesExecutedCommand = insertIndex < _commandLog.Count && _commandLog.GetAppliedAtTick(insertIndex) != ProximityCommandLog.UnexecutedTick;

      if(displacesExecutedCommand)
      {
        uint rollbackTick = _commandLog.GetAppliedAtTick(insertIndex);

        if(!_snapshotBuffer.TryGetSnapshot(rollbackTick , out ProximityGameState restoredState)) { return false; }

        _commandLog.TryInsertAt(insertIndex , in command);
        _commandLog.ResetAppliedTicksFrom(insertIndex);
        _currentState = restoredState;
        _snapshotBuffer.TruncateAfter(rollbackTick);
        _rollbackCount += RollbackIncrement;
        didRollback = true;

        ReplayFromIndex(insertIndex);
        return true;
      }

      if(_currentState.MatchPhase == MatchPhase.Completed) { return false; }

      _commandLog.TryInsertAt(insertIndex , in command);

      if(command.TargetTick <= _currentState.SimulationTick) { ReplayFromIndex(insertIndex); }

      return true;
    }

    private void ReplayFromIndex(int startIndex)
    {
      for(int i = startIndex ; i < _commandLog.Count ; i++)
      {
        PlaceTileCommand loggedCommand = _commandLog.GetAt(i);

        if(loggedCommand.TargetTick > _currentState.SimulationTick) { break; }

        uint tickBefore = _currentState.SimulationTick;
        _commandLog.SetAppliedAtTick(i , tickBefore);
        loggedCommand.Execute(ref _currentState);

        if(_currentState.SimulationTick != tickBefore) { _snapshotBuffer.RecordSnapshot(_currentState.SimulationTick , in _currentState); }
      }
    }
  }
}