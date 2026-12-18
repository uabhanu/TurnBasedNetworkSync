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
  public class ProximityBoardViewTests
  {
    private const uint TestSeed = 1337u;
    private const uint InitialTick = 0u;
    private const uint FirstCommandId = 1u;
    private const uint SecondCommandId = 2u;
    private const byte FirstCellIndex = 14;
    private const byte SecondCellIndex = 15;
    private const long ZeroAllocatedBytes = 0L;

    private GameObject _hostObject;
    private VisualElement _testRoot;
    private ProximityBoardView _boardView;

    [SetUp]
    public void SetUp()
    {
      _hostObject = new GameObject("BoardViewTestHost");
      _boardView = _hostObject.AddComponent<ProximityBoardView>();
      _testRoot = new VisualElement();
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

      for(int row = 0 ; row < expectedRows ; row++) { Assert.That(_boardView.BoardGridElement[row].childCount , Is.EqualTo(ProximityGameState.Columns)); }
    }

    [Test]
    public void RenderState_UpdatesPlacedCellsAndNextTile_WithZeroHeapAllocations()
    {
      var state = new ProximityGameState { SimulationTick = InitialTick , ActivePlayerId = ProximityGameState.Player1Id , TileDealer = new XorShift32(TestSeed) };
      state.DrawNextTile();
      _boardView.RenderState(in state);

      byte firstTileValue = state.NextTileValue;
      var firstMove = new PlaceTileCommand { CommandId = FirstCommandId , TargetTick = state.SimulationTick , PlayerId = ProximityGameState.Player1Id , CellIndex = FirstCellIndex , TileValue = firstTileValue };
      firstMove.Execute(ref state);

      // Warm-up render
      _boardView.RenderState(in state);
      Assert.That(_boardView.GetCell(FirstCellIndex).DisplayedText , Is.EqualTo(TileValueTextCache.GetLabel(firstTileValue)));

      byte secondTileValue = state.NextTileValue;
      var secondMove = new PlaceTileCommand { CommandId = SecondCommandId , TargetTick = state.SimulationTick , PlayerId = ProximityGameState.Player2Id , CellIndex = SecondCellIndex , TileValue = secondTileValue };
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
      var initialState = new ProximityGameState { SimulationTick = InitialTick , ActivePlayerId = ProximityGameState.Player1Id , TileDealer = new XorShift32(TestSeed) };
      initialState.DrawNextTile();
      _boardView.RenderState(in initialState);

      Color emptyCellColour = _boardView.GetCell(FirstCellIndex).DisplayedBackgroundColour;

      var afterMoveState = initialState;
      byte placedValue = afterMoveState.NextTileValue;
      var move = new PlaceTileCommand { CommandId = FirstCommandId , TargetTick = afterMoveState.SimulationTick , PlayerId = ProximityGameState.Player1Id , CellIndex = FirstCellIndex , TileValue = placedValue };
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
      var state = new ProximityGameState { SimulationTick = InitialTick , ActivePlayerId = ProximityGameState.Player1Id , TileDealer = new XorShift32(TestSeed) };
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
      var state = new ProximityGameState { SimulationTick = InitialTick , ActivePlayerId = ProximityGameState.Player1Id , TileDealer = new XorShift32(TestSeed) };
      state.DrawNextTile();

      byte placedValue = state.NextTileValue;
      var move = new PlaceTileCommand { CommandId = FirstCommandId , TargetTick = state.SimulationTick , PlayerId = ProximityGameState.Player1Id , CellIndex = FirstCellIndex , TileValue = placedValue };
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