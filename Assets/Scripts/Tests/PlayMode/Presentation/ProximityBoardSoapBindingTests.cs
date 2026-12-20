namespace Tests.PlayMode.Presentation
{
  using NUnit.Framework;
  using Obvious.Soap;
  using Runtime.Presentation;
  using Runtime.State;
  using System;
  using UnityEngine;

  [TestFixture]
  public sealed class ProximityBoardSoapBindingTests
  {
    private const string BoardViewObjectName = "ProximityBoardView_Test";
    private const string DriverObjectName = "ProximityDriver_Test";
    private const int ExpectedInitialRenderCount = 1;
    private const byte FirstCellIndex = 14;
    private const byte SecondCellIndex = 15;
    private const uint TestSeed = 1337u;
    private const long ZeroAllocatedBytes = 0L;

    private ScriptableEventInt _cellSelectedEvent;
    private LocalProximityBoardDriver _driver;
    private GameObject _driverObject;
    private MockBoardView _mockView;
    private ProximityBoardPresenter _presenter;
    private ScriptableEventProximityGameState _stateUpdatedEvent;

    private sealed class MockBoardView : IProximityBoardView
    {
      public ProximityGameState LastRenderedState{get; private set;}
      public int RenderCount{get; private set;}

      public void RenderState(in ProximityGameState state)
      {
        RenderCount++;
        LastRenderedState = state;
      }
    }

    [SetUp]
    public void SetUp()
    {
      _cellSelectedEvent = ScriptableObject.CreateInstance<ScriptableEventInt>();
      _stateUpdatedEvent = ScriptableObject.CreateInstance<ScriptableEventProximityGameState>();

      _mockView = new();
      _presenter = new(_mockView , _stateUpdatedEvent);
      _presenter.Enable();

      _driverObject = new(DriverObjectName);
      _driver = _driverObject.AddComponent<LocalProximityBoardDriver>();
      _driver.CellSelectedEvent = _cellSelectedEvent;
      _driver.StateUpdatedEvent = _stateUpdatedEvent;
      _driver.Initialize(TestSeed);
    }

    [TearDown]
    public void TearDown()
    {
      _presenter?.Dispose();

      if(_driverObject != null) { UnityEngine.Object.DestroyImmediate(_driverObject); }

      if(_cellSelectedEvent != null) { UnityEngine.Object.DestroyImmediate(_cellSelectedEvent); }

      if(_stateUpdatedEvent != null) { UnityEngine.Object.DestroyImmediate(_stateUpdatedEvent); }
    }

    [Test]
    public void Initialize_RaisesSoapStateUpdatedEvent_AndUpdatesView()
    {
      Assert.That(_mockView.RenderCount , Is.EqualTo(ExpectedInitialRenderCount));
      Assert.That(_mockView.LastRenderedState.ActivePlayerId , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(_mockView.LastRenderedState.NextTileValue , Is.InRange(ProximityGameState.MinTileValue , ProximityGameState.MaxTileValue));
    }

    [Test]
    public void CellSelectedSoapEvent_ExecutesCommand_RaisesStateEvent_AndUpdatesView()
    {
      byte expectedTileValue = _mockView.LastRenderedState.NextTileValue;

      _cellSelectedEvent.Raise(FirstCellIndex);

      Assert.That(_mockView.LastRenderedState.Owners[FirstCellIndex] , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(_mockView.LastRenderedState.Values[FirstCellIndex] , Is.EqualTo(expectedTileValue));
      Assert.That(_mockView.LastRenderedState.ActivePlayerId , Is.EqualTo(ProximityGameState.Player2Id));
    }

    [Test]
    public void BoardCellClick_EndToEndSoapRoundTrip_UpdatesUIAndAllocatesZeroBytes()
    {
      GameObject boardObject = new(BoardViewObjectName);

      try
      {
        ProximityBoardView boardView = boardObject.AddComponent<ProximityBoardView>();
        boardView.CellSelectedEvent = _cellSelectedEvent;
        boardView.StateUpdatedEvent = _stateUpdatedEvent;
        boardView.InitialiseBoard(new());
        boardView.BindPresenter();

        // Warm-up full click -> SOAP -> command -> SOAP -> presenter -> UI Toolkit redraw
        byte firstTileValue = _driver.CurrentState.NextTileValue;
        boardView.GetCell(FirstCellIndex).InvokeClick();
        Assert.That(boardView.GetCell(FirstCellIndex).DisplayedText , Is.EqualTo(TileValueTextCache.GetLabel(firstTileValue)));

        byte secondTileValue = _driver.CurrentState.NextTileValue;
        long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        boardView.GetCell(SecondCellIndex).InvokeClick();
        long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
        Assert.That(boardView.GetCell(SecondCellIndex).DisplayedText , Is.EqualTo(TileValueTextCache.GetLabel(secondTileValue)));
        Assert.That(boardView.DisplayedNextTileText , Is.EqualTo(TileValueTextCache.GetLabel(_driver.CurrentState.NextTileValue)));
      }
      finally { UnityEngine.Object.DestroyImmediate(boardObject); }
    }
  }
}