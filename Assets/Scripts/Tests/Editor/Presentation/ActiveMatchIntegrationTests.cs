namespace Tests.Editor.Presentation
{
  using NUnit.Framework;
  using Runtime.Commands;
  using Runtime.Lobby;
  using Runtime.Presentation;
  using Runtime.Simulation;
  using Runtime.State;
  using System;
  using UnityEngine;
  using UnityEngine.UIElements;

  [TestFixture]
  public sealed class ActiveMatchIntegrationTests
  {
    private const byte EightHoles = 8;
    private const byte FourPlayers = 4;
    private const byte InvalidCell = byte.MaxValue;
    private const uint MatchSeed = 51515u;
    private const int StartIndex = 0;
    private const ushort TiedScore = 42;
    private const ushort WinningScore = 75;
    private const long ZeroAllocatedBytes = 0L;

    private VisualElement _boardRoot;
    private GameObject _hostObject;
    private VisualElement _hudRoot;

    [SetUp]
    public void SetUp()
    {
      _hostObject = new("ActiveMatchIntegrationTestHost");
      _boardRoot = new();
      _hudRoot = new();
    }

    [TearDown]
    public void TearDown()
    {
      if(_hostObject != null) { UnityEngine.Object.DestroyImmediate(_hostObject); }

      _boardRoot = null;
      _hudRoot = null;
    }

    [Test]
    public void BoardView_TurnAuthorityAndHoleCells_LockOpponentTurnsAndRenderHolesWithZeroAllocations()
    {
      ProximityBoardView boardView = _hostObject.AddComponent<ProximityBoardView>();
      boardView.InitialiseBoard(_boardRoot);
      boardView.SetLocalControlledSeat(ProximityGameState.Player1Id);

      int raisedClicks = 0;
      int lastClickedCell = -1;
      boardView.OnCellSelected += cell =>
      {
        raisedClicks++;
        lastClickedCell = cell;
      };

      ProximityRollbackReconciler reconciler = new();
      MatchRulesConfig rules = MatchRulesConfig.Create(randomTurns : false , enableHoles : true , EightHoles , EightHoles);
      reconciler.Initialise(MatchSeed , FourPlayers , ProximityGameState.UnlimitedTileBudget , rules);

      ProximityGameState p1State = reconciler.CurrentState;
      boardView.RenderState(in p1State);

      byte holeCell = FindCellWithOwner(in p1State , ProximityGameState.HoleOwner);
      byte emptyCellA = FindCellWithOwner(in p1State , ProximityGameState.EmptyOwner);
      byte emptyCellB = FindNextEmptyCell(in p1State , emptyCellA);

      // Hole cell renders hole colour, empty text, ignores hover and click
      ProximityCellElement holeElement = boardView.GetCell(holeCell);
      Assert.That(holeElement.DisplayedBackgroundColour , Is.EqualTo(boardView.HoleCellColour));
      Assert.That(holeElement.DisplayedText , Is.EqualTo(string.Empty));
      holeElement.InvokePointerEnter();
      holeElement.InvokeClick();
      Assert.That(raisedClicks , Is.EqualTo(0));

      // Local P1 can hover and click on P1's turn
      ProximityCellElement cellA = boardView.GetCell(emptyCellA);
      cellA.InvokePointerEnter();
      Assert.That(cellA.DisplayedText , Is.EqualTo(TileValueTextCache.GetLabel(p1State.NextTileValue)));
      cellA.InvokeClick();
      Assert.That(raisedClicks , Is.EqualTo(1));
      Assert.That(lastClickedCell , Is.EqualTo(emptyCellA));

      // Advance simulation to P2's turn -> hover clears & input locks for P1
      PlaceTileCommand p1Move = new() { CommandId = 1u , TargetTick = p1State.SimulationTick , PlayerId = ProximityGameState.Player1Id , CellIndex = emptyCellA , TileValue = p1State.NextTileValue };
      Assert.That(reconciler.TrySubmitCommand(in p1Move , out _) , Is.True);
      ProximityGameState p2State = reconciler.CurrentState;

      // Warm-up transition render
      boardView.RenderState(in p2State);
      Assert.That(boardView.IsLocalTurnInteractive , Is.False);

      ProximityCellElement cellB = boardView.GetCell(emptyCellB);
      Color emptyColour = cellB.DisplayedBackgroundColour;

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      boardView.RenderState(in p2State);
      cellB.InvokePointerEnter();
      cellB.InvokeClick();
      cellB.InvokePointerLeave();
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(raisedClicks , Is.EqualTo(1));
      Assert.That(cellB.DisplayedText , Is.EqualTo(string.Empty));
      Assert.That(cellB.DisplayedBackgroundColour , Is.EqualTo(emptyColour));

      // Explicit lock blocks even on P1's own turn
      boardView.RenderState(in p1State);
      boardView.SetInputLocked(true);
      Assert.That(boardView.IsLocalTurnInteractive , Is.False);
      boardView.GetCell(emptyCellB).InvokeClick();
      Assert.That(raisedClicks , Is.EqualTo(1));
    }

    [Test]
    public void HudView_FourPlayerCardsAndSeatBadges_RenderAllSeatsWithZeroHeapAllocations()
    {
      ProximityHudView hudView = _hostObject.AddComponent<ProximityHudView>();
      hudView.InitialiseHud(_hudRoot);

      byte aiMask = SeatMaskUtility.BuildSinglePlayerAiMask(FourPlayers , ProximityGameState.Player1Id);
      hudView.SetSeatContext(ProximityGameState.Player1Id , aiMask);

      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(MatchSeed , FourPlayers);
      ProximityGameState state = reconciler.CurrentState;
      hudView.RenderGameState(in state);

      Assert.That(hudView.IsPlayerCardVisible(ProximityGameState.Player1Id) , Is.True);
      Assert.That(hudView.IsPlayerCardVisible(ProximityGameState.Player2Id) , Is.True);
      Assert.That(hudView.IsPlayerCardVisible(ProximityGameState.Player3Id) , Is.True);
      Assert.That(hudView.IsPlayerCardVisible(ProximityGameState.Player4Id) , Is.True);
      Assert.That(hudView.GetDisplayedTitleText(ProximityGameState.Player1Id) , Is.EqualTo("P1 (YOU)"));
      Assert.That(hudView.GetDisplayedTitleText(ProximityGameState.Player2Id) , Is.EqualTo("P2 (AI)"));
      Assert.That(hudView.GetDisplayedTitleText(ProximityGameState.Player3Id) , Is.EqualTo("P3 (AI)"));
      Assert.That(hudView.GetDisplayedTitleText(ProximityGameState.Player4Id) , Is.EqualTo("P4 (AI)"));

      // Play one move per player across all 4 seats
      for(byte seat = ProximityGameState.Player1Id ; seat <= FourPlayers ; seat++)
      {
        ProximityGameState current = reconciler.CurrentState;
        byte cell = FindCellWithOwner(in current , ProximityGameState.EmptyOwner);
        PlaceTileCommand move = new() { CommandId = seat , TargetTick = current.SimulationTick , PlayerId = seat , CellIndex = cell , TileValue = current.NextTileValue };
        Assert.That(reconciler.TrySubmitCommand(in move , out _) , Is.True);
      }

      ProximityGameState afterRound = reconciler.CurrentState;
      hudView.RenderGameState(in afterRound);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      hudView.RenderGameState(in afterRound);
      hudView.RenderGameState(in afterRound);
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      for(byte seat = ProximityGameState.Player1Id ; seat <= FourPlayers ; seat++)
      {
        Assert.That(hudView.GetDisplayedScoreText(seat) , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(afterRound.GetScore(seat))));
      }
    }

    [Test]
    public void HudView_LifecycleBannerAndMatchResultsRematchFlow_BehaveCleanly()
    {
      ProximityHudView hudView = _hostObject.AddComponent<ProximityHudView>();
      hudView.InitialiseHud(_hudRoot);

      int rematchCount = 0;
      int returnToLobbyCount = 0;
      hudView.OnRematchRequested += () => rematchCount++;
      hudView.OnReturnToLobbyRequested += () => returnToLobbyCount++;

      // Status banner transitions
      hudView.SetLifecycleBanner(SessionLifecycleState.Active);
      Assert.That(hudView.IsStatusBannerVisible , Is.False);

      hudView.SetLifecycleBanner(SessionLifecycleState.Paused);
      Assert.That(hudView.IsStatusBannerVisible , Is.True);
      Assert.That(hudView.DisplayedStatusBannerText , Does.Contain("PAUSED"));

      hudView.SetLifecycleBanner(SessionLifecycleState.Reconnecting);
      Assert.That(hudView.IsStatusBannerVisible , Is.True);
      Assert.That(hudView.DisplayedStatusBannerText , Does.Contain("RECONNECTING"));

      hudView.SetLifecycleBanner(SessionLifecycleState.AwaitingResync);
      Assert.That(hudView.IsStatusBannerVisible , Is.True);
      Assert.That(hudView.DisplayedStatusBannerText , Does.Contain("SYNCING"));

      hudView.SetLifecycleBanner(SessionLifecycleState.Failed);
      Assert.That(hudView.IsStatusBannerVisible , Is.True);
      Assert.That(hudView.DisplayedStatusBannerText , Does.Contain("FAILED"));

      hudView.SetLifecycleBanner(SessionLifecycleState.Active);
      Assert.That(hudView.IsStatusBannerVisible , Is.False);

      // Completed match displays winner headline and rematch button
      ProximityGameState completedWin = new() { PlayerCount = FourPlayers , ActivePlayerId = ProximityGameState.Player1Id , MatchPhase = MatchPhase.Completed };
      completedWin.Scores[0] = TiedScore;
      completedWin.Scores[1] = TiedScore;
      completedWin.Scores[2] = WinningScore;
      completedWin.Scores[3] = TiedScore;

      hudView.SetRematchAvailable(true);
      hudView.RenderGameState(in completedWin);

      Assert.That(hudView.IsMatchResultsVisible , Is.True);
      Assert.That(hudView.DisplayedResultsHeadlineText , Is.EqualTo("PLAYER 3 WINS!"));
      Assert.That(hudView.IsRematchButtonEnabled , Is.True);

      hudView.InvokeRematchClick();
      hudView.InvokeReturnToLobbyClick();
      Assert.That(rematchCount , Is.EqualTo(1));
      Assert.That(returnToLobbyCount , Is.EqualTo(1));

      // Fresh active state hides Match Results automatically
      ProximityGameState activeState = new() { PlayerCount = FourPlayers , ActivePlayerId = ProximityGameState.Player1Id };
      hudView.RenderGameState(in activeState);
      Assert.That(hudView.IsMatchResultsVisible , Is.False);

      // Tied completed match displays draw headline
      ProximityGameState completedDraw = new() { PlayerCount = FourPlayers , ActivePlayerId = ProximityGameState.Player1Id , MatchPhase = MatchPhase.Completed };
      completedDraw.Scores[0] = TiedScore;
      completedDraw.Scores[1] = TiedScore;
      hudView.SetRematchAvailable(false);
      hudView.RenderGameState(in completedDraw);

      Assert.That(hudView.IsMatchResultsVisible , Is.True);
      Assert.That(hudView.DisplayedResultsHeadlineText , Is.EqualTo("MATCH DRAW!"));
      Assert.That(hudView.IsRematchButtonEnabled , Is.False);
    }

    private static byte FindCellWithOwner(in ProximityGameState state , byte ownerId)
    {
      for(int cell = StartIndex ; cell < ProximityGameState.TotalCells ; cell++)
      {
        if(state.Owners[cell] == ownerId) { return (byte)cell; }
      }

      return InvalidCell;
    }

    private static byte FindNextEmptyCell(in ProximityGameState state , byte skipCell)
    {
      for(int cell = StartIndex ; cell < ProximityGameState.TotalCells ; cell++)
      {
        byte candidate = (byte)cell;
        if(candidate != skipCell && state.Owners[cell] == ProximityGameState.EmptyOwner) { return candidate; }
      }

      return InvalidCell;
    }
  }
}