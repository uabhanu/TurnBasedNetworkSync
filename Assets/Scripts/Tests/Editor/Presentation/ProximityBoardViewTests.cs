namespace Tests.Editor.Presentation
{
  using NUnit.Framework;
  using Runtime.Commands;
  using Runtime.Presentation;
  using Runtime.State;
  using System;
  using UnityEngine;
  using UnityEngine.UIElements;

  [TestFixture]
  public sealed class ProximityBoardViewTests
  {
    private const byte FirstCellIndex = 14;
    private const uint FirstCommandId = 1u;
    private const uint InitialTick = 0u;
    private const byte SecondCellIndex = 15;
    private const uint SecondCommandId = 2u;
    private const int StartRowIndex = 0;
    private const string TestHostObjectName = "BoardViewTestHost";
    private const uint TestSeed = 1337u;
    private const long ZeroAllocatedBytes = 0L;

    private ProximityBoardView _boardView;
    private GameObject _hostObject;
    private VisualElement _testRoot;

    [SetUp]
    public void SetUp()
    {
      _hostObject = new(TestHostObjectName);
      _boardView = _hostObject.AddComponent<ProximityBoardView>();
      _testRoot = new();
      _boardView.InitialiseBoard(_testRoot);
    }

    [TearDown]
    public void TearDown()
    {
      if(_hostObject != null) { UnityEngine.Object.DestroyImmediate(_hostObject); }

      _testRoot = null;
    }

    [Test]
    public void InitialiseBoard_CreatesExact12x8VisualTreeGrid()
    {
      int expectedRows = ProximityGameState.TotalCells / ProximityGameState.Columns;

      Assert.That(_boardView.CellCount , Is.EqualTo(ProximityGameState.TotalCells));
      Assert.That(_boardView.RowCount , Is.EqualTo(expectedRows));
      Assert.That(_boardView.BoardGridElement.childCount , Is.EqualTo(expectedRows));

      for(int row = StartRowIndex ; row < expectedRows ; row++) { Assert.That(_boardView.BoardGridElement[row].childCount , Is.EqualTo(ProximityGameState.Columns)); }
    }

    [Test]
    public void RenderState_UpdatesPlacedCellsAndNextTile_WithZeroHeapAllocations()
    {
      ProximityGameState state = new() { SimulationTick = InitialTick , ActivePlayerId = ProximityGameState.Player1Id , TileDealer = new(TestSeed) };
      state.DrawNextTile();
      _boardView.RenderState(in state);

      byte firstTileValue = state.NextTileValue;
      PlaceTileCommand firstMove = new() { CommandId = FirstCommandId , TargetTick = state.SimulationTick , PlayerId = ProximityGameState.Player1Id , CellIndex = FirstCellIndex , TileValue = firstTileValue };
      firstMove.Execute(ref state);

      // Warm-up render
      _boardView.RenderState(in state);
      Assert.That(_boardView.GetCell(FirstCellIndex).DisplayedText , Is.EqualTo(TileValueTextCache.GetLabel(firstTileValue)));

      byte secondTileValue = state.NextTileValue;
      PlaceTileCommand secondMove = new() { CommandId = SecondCommandId , TargetTick = state.SimulationTick , PlayerId = ProximityGameState.Player2Id , CellIndex = SecondCellIndex , TileValue = secondTileValue };
      secondMove.Execute(ref state);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      _boardView.RenderState(in state);
      _boardView.RenderState(in state);
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(_boardView.GetCell(SecondCellIndex).DisplayedText , Is.EqualTo(TileValueTextCache.GetLabel(secondTileValue)));
      Assert.That(_boardView.DisplayedNextTileText , Is.EqualTo(TileValueTextCache.GetLabel(state.NextTileValue)));
    }

    [Test]
    public void RenderState_RollbackToEmptyStateClearsCellVisuals_WithZeroHeapAllocations()
    {
      ProximityGameState initialState = new() { SimulationTick = InitialTick , ActivePlayerId = ProximityGameState.Player1Id , TileDealer = new(TestSeed) };
      initialState.DrawNextTile();
      _boardView.RenderState(in initialState);

      Color emptyCellColour = _boardView.GetCell(FirstCellIndex).DisplayedBackgroundColour;

      ProximityGameState afterMoveState = initialState;
      byte placedValue = afterMoveState.NextTileValue;
      PlaceTileCommand move = new() { CommandId = FirstCommandId , TargetTick = afterMoveState.SimulationTick , PlayerId = ProximityGameState.Player1Id , CellIndex = FirstCellIndex , TileValue = placedValue };
      move.Execute(ref afterMoveState);

      _boardView.RenderState(in afterMoveState);
      Assert.That(_boardView.GetCell(FirstCellIndex).DisplayedText , Is.EqualTo(TileValueTextCache.GetLabel(placedValue)));

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      _boardView.RenderState(in initialState);
      _boardView.RenderState(in initialState);
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(_boardView.GetCell(FirstCellIndex).DisplayedText , Is.EqualTo(string.Empty));
      Assert.That(_boardView.GetCell(FirstCellIndex).DisplayedBackgroundColour , Is.EqualTo(emptyCellColour));
    }

    [Test]
    public void HoverEnterAndLeave_OnEmptyCell_ShowsAndClearsTranslucentPreview_WithZeroHeapAllocations()
    {
      ProximityGameState state = new() { SimulationTick = InitialTick , ActivePlayerId = ProximityGameState.Player1Id , TileDealer = new(TestSeed) };
      state.DrawNextTile();
      _boardView.RenderState(in state);

      ProximityCellElement targetCell = _boardView.GetCell(FirstCellIndex);
      Color emptyCellColour = targetCell.DisplayedBackgroundColour;

      // Warm-up hover cycle
      targetCell.InvokePointerEnter();
      Assert.That(targetCell.DisplayedText , Is.EqualTo(TileValueTextCache.GetLabel(state.NextTileValue)));
      Assert.That(targetCell.DisplayedBackgroundColour.a , Is.EqualTo(_boardView.HoverBackgroundAlpha));
      Assert.That(targetCell.DisplayedTextColour.a , Is.EqualTo(_boardView.HoverTextAlpha));

      targetCell.InvokePointerLeave();
      Assert.That(targetCell.DisplayedText , Is.EqualTo(string.Empty));
      Assert.That(targetCell.DisplayedBackgroundColour , Is.EqualTo(emptyCellColour));

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      targetCell.InvokePointerEnter();
      targetCell.InvokePointerLeave();
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(targetCell.DisplayedText , Is.EqualTo(string.Empty));
      Assert.That(targetCell.DisplayedBackgroundColour , Is.EqualTo(emptyCellColour));
    }

    [Test]
    public void HoverEnter_OnOccupiedCell_PreservesPlacedTileVisuals()
    {
      ProximityGameState state = new() { SimulationTick = InitialTick , ActivePlayerId = ProximityGameState.Player1Id , TileDealer = new(TestSeed) };
      state.DrawNextTile();

      byte placedValue = state.NextTileValue;
      PlaceTileCommand move = new() { CommandId = FirstCommandId , TargetTick = state.SimulationTick , PlayerId = ProximityGameState.Player1Id , CellIndex = FirstCellIndex , TileValue = placedValue };
      move.Execute(ref state);
      _boardView.RenderState(in state);

      ProximityCellElement occupiedCell = _boardView.GetCell(FirstCellIndex);
      Color placedBackground = occupiedCell.DisplayedBackgroundColour;

      occupiedCell.InvokePointerEnter();
      Assert.That(occupiedCell.DisplayedText , Is.EqualTo(TileValueTextCache.GetLabel(placedValue)));
      Assert.That(occupiedCell.DisplayedBackgroundColour , Is.EqualTo(placedBackground));

      occupiedCell.InvokePointerLeave();
      Assert.That(occupiedCell.DisplayedText , Is.EqualTo(TileValueTextCache.GetLabel(placedValue)));
      Assert.That(occupiedCell.DisplayedBackgroundColour , Is.EqualTo(placedBackground));
    }
  }
}