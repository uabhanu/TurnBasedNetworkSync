namespace Tests.Editor.Presentation
{
  using NUnit.Framework;
  using Runtime.Presentation;
  using Runtime.Simulation;
  using Runtime.State;
  using System;
  using UnityEngine;
  using UnityEngine.UIElements;

  [TestFixture]
  public sealed class CrossPlatformUxTests
  {
    private const byte CellFive = 5;
    private const byte CellZero = 0;
    private const float DesktopHeight = 1080f;
    private const float DesktopWidth = 1920f;
    private const float ExpectedBottomInsetPortrait = 34f;
    private const float ExpectedLeftInsetLandscape = 59f;
    private const int ExpectedSingleCallCount = 1;
    private const float ExpectedTopInsetPortrait = 59f;
    private const int LandscapeScreenHeight = 390;
    private const int LandscapeScreenWidth = 844;
    private const int PortraitScreenHeight = 844;
    private const int PortraitScreenWidth = 390;
    private const string SamplePastedRoomCode = "AB12CD";
    private const string SamplePastedRoomCodeWithPadding = "  AB12CD  ";
    private const uint TestSeed = 2027u;
    private const long ZeroAllocatedBytes = 0L;
    private const int ZeroCount = 0;
    private const float ZeroPixels = 0f;

    private GameObject _hostObject;

    [TearDown]
    public void TearDown()
    {
      if(_hostObject != null)
      {
        UnityEngine.Object.DestroyImmediate(_hostObject);
        _hostObject = null;
      }

      BrowserAudioUnlock.ResetForTests();
    }

    [Test]
    public void SafeAreaAndBoardLayout_CalculateAcrossDesktopPortraitAndLandscape_WithZeroHeapAllocations()
    {
      Rect portraitSafeArea = new(0f , 34f , 390f , 751f);
      Rect landscapeSafeArea = new(59f , 21f , 726f , 369f);
      Rect desktopSafeArea = new(0f , 0f , DesktopWidth , DesktopHeight);

      int rows = ProximityGameState.TotalCells / ProximityGameState.Columns;

      ViewportLayoutMetrics warmViewport = ResponsiveLayoutCalculator.ComputeViewportMetrics(DesktopWidth , DesktopHeight , desktopSafeArea , (int)DesktopWidth , (int)DesktopHeight);
      _ = ResponsiveLayoutCalculator.ComputeBoardLayout(in warmViewport , ProximityGameState.Columns , rows , showBuiltInHeader : false);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      ViewportLayoutMetrics desktopViewport = ResponsiveLayoutCalculator.ComputeViewportMetrics(DesktopWidth , DesktopHeight , desktopSafeArea , (int)DesktopWidth , (int)DesktopHeight);
      BoardLayoutMetrics desktopBoard = ResponsiveLayoutCalculator.ComputeBoardLayout(in desktopViewport , ProximityGameState.Columns , rows , showBuiltInHeader : false);

      ViewportLayoutMetrics portraitViewport = ResponsiveLayoutCalculator.ComputeViewportMetrics(PortraitScreenWidth , PortraitScreenHeight , portraitSafeArea , PortraitScreenWidth , PortraitScreenHeight);
      BoardLayoutMetrics portraitBoard = ResponsiveLayoutCalculator.ComputeBoardLayout(in portraitViewport , ProximityGameState.Columns , rows , showBuiltInHeader : false);

      ViewportLayoutMetrics landscapeViewport = ResponsiveLayoutCalculator.ComputeViewportMetrics(LandscapeScreenWidth , LandscapeScreenHeight , landscapeSafeArea , LandscapeScreenWidth , LandscapeScreenHeight);
      BoardLayoutMetrics landscapeBoard = ResponsiveLayoutCalculator.ComputeBoardLayout(in landscapeViewport , ProximityGameState.Columns , rows , showBuiltInHeader : false);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));

      Assert.That(desktopViewport.IsCompact , Is.False);
      Assert.That(desktopViewport.IsPortrait , Is.False);
      Assert.That(desktopViewport.SafeArea , Is.EqualTo(SafeAreaInsets.Zero));
      Assert.That(desktopBoard.CellSizePixels , Is.EqualTo(ResponsiveLayoutCalculator.DefaultCellSizePixels));

      Assert.That(portraitViewport.IsCompact , Is.True);
      Assert.That(portraitViewport.IsPortrait , Is.True);
      Assert.That(portraitViewport.SafeArea.Top , Is.EqualTo(ExpectedTopInsetPortrait));
      Assert.That(portraitViewport.SafeArea.Bottom , Is.EqualTo(ExpectedBottomInsetPortrait));
      Assert.That(portraitBoard.CellSizePixels , Is.LessThan(desktopBoard.CellSizePixels));

      float portraitGridWidth = (ProximityGameState.Columns * (portraitBoard.CellSizePixels + (2f * portraitBoard.CellHalfGapPixels))) + (2f * portraitBoard.BoardFramePaddingPixels);
      Assert.That(portraitGridWidth , Is.LessThanOrEqualTo(portraitViewport.UsableWidth));

      Assert.That(landscapeViewport.IsCompact , Is.True);
      Assert.That(landscapeViewport.IsPortrait , Is.False);
      Assert.That(landscapeViewport.SafeArea.Left , Is.EqualTo(ExpectedLeftInsetLandscape));
      Assert.That(landscapeViewport.SafeArea.Right , Is.EqualTo(ExpectedLeftInsetLandscape));

      float landscapeGridHeight = (rows * (landscapeBoard.CellSizePixels + (2f * landscapeBoard.CellHalfGapPixels))) + (2f * landscapeBoard.BoardFramePaddingPixels);
      Assert.That(landscapeGridHeight , Is.LessThanOrEqualTo(landscapeViewport.UsableHeight));
    }

    [Test]
    public void BoardView_TouchTapToPreviewAndConfirm_ArmsBroadcastsHoverSwitchesAndSubmitsOnSecondTap()
    {
      _hostObject = new("CrossPlatformBoardTest");
      ProximityBoardView boardView = _hostObject.AddComponent<ProximityBoardView>();
      VisualElement root = new();
      boardView.InitialiseBoard(root);

      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(TestSeed , ProximityGameState.MinPlayerCount);
      ProximityGameState state = reconciler.CurrentState;
      boardView.RenderState(in state);

      int selectionCount = ZeroCount;
      byte lastSelectedCell = byte.MaxValue;
      int lastNotifiedHover = ProximityBoardView.NoHoveredCellIndex;

      boardView.OnCellSelected += cell =>
      {
        selectionCount++;
        lastSelectedCell = cell;
      };
      boardView.OnLocalHoverChanged += hoverIndex => lastNotifiedHover = hoverIndex;

      boardView.GetCell(CellZero).InvokeTouchTap();
      Assert.That(selectionCount , Is.EqualTo(ZeroCount));
      Assert.That(boardView.ArmedTouchCellIndex , Is.EqualTo(CellZero));
      Assert.That(boardView.GetCell(CellZero).IsTouchArmed , Is.True);
      Assert.That(lastNotifiedHover , Is.EqualTo(CellZero));

      boardView.GetCell(CellFive).InvokeTouchTap();
      Assert.That(selectionCount , Is.EqualTo(ZeroCount));
      Assert.That(boardView.ArmedTouchCellIndex , Is.EqualTo(CellFive));
      Assert.That(boardView.GetCell(CellZero).IsTouchArmed , Is.False);
      Assert.That(boardView.GetCell(CellFive).IsTouchArmed , Is.True);
      Assert.That(lastNotifiedHover , Is.EqualTo(CellFive));

      boardView.GetCell(CellFive).InvokeTouchTap();
      Assert.That(selectionCount , Is.EqualTo(ExpectedSingleCallCount));
      Assert.That(lastSelectedCell , Is.EqualTo(CellFive));
      Assert.That(boardView.ArmedTouchCellIndex , Is.EqualTo(ProximityBoardView.NoHoveredCellIndex));
      Assert.That(boardView.GetCell(CellFive).IsTouchArmed , Is.False);
    }

    [Test]
    public void BoardView_MouseClickRemainsSingleClickAndClearTouchSelectionResetsArmedState()
    {
      _hostObject = new("CrossPlatformMouseAndClearTest");
      ProximityBoardView boardView = _hostObject.AddComponent<ProximityBoardView>();
      VisualElement root = new();
      boardView.InitialiseBoard(root);

      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(TestSeed , ProximityGameState.MinPlayerCount);
      ProximityGameState state = reconciler.CurrentState;
      boardView.RenderState(in state);

      int selectionCount = ZeroCount;
      int lastNotifiedHover = ProximityBoardView.NoHoveredCellIndex;
      boardView.OnCellSelected += _ => selectionCount++;
      boardView.OnLocalHoverChanged += index => lastNotifiedHover = index;

      boardView.GetCell(CellZero).InvokeTouchTap();
      Assert.That(boardView.ArmedTouchCellIndex , Is.EqualTo(CellZero));
      boardView.ClearTouchSelection();
      Assert.That(boardView.ArmedTouchCellIndex , Is.EqualTo(ProximityBoardView.NoHoveredCellIndex));
      Assert.That(lastNotifiedHover , Is.EqualTo(ProximityBoardView.NoHoveredCellIndex));
      Assert.That(selectionCount , Is.EqualTo(ZeroCount));

      boardView.GetCell(CellFive).InvokeClick();
      Assert.That(selectionCount , Is.EqualTo(ExpectedSingleCallCount));
    }

    [Test]
    public void BoardHudAndLobbyViews_ApplySafeAreaAndCompactLayoutOnMobileViewport()
    {
      _hostObject = new("CrossPlatformViewsTest");
      ProximityBoardView boardView = _hostObject.AddComponent<ProximityBoardView>();
      ProximityHudView hudView = _hostObject.AddComponent<ProximityHudView>();
      ProximityLobbyView lobbyView = _hostObject.AddComponent<ProximityLobbyView>();

      boardView.InitialiseBoard(new());
      hudView.InitialiseHud(new());
      lobbyView.InitialiseLobby(new());

      Rect portraitSafeArea = new(0f , 34f , 390f , 751f);
      boardView.ApplyViewportLayout(PortraitScreenWidth , PortraitScreenHeight , portraitSafeArea , PortraitScreenWidth , PortraitScreenHeight);
      hudView.ApplyViewportLayout(PortraitScreenWidth , PortraitScreenHeight , portraitSafeArea , PortraitScreenWidth , PortraitScreenHeight);
      lobbyView.ApplyViewportLayout(PortraitScreenWidth , PortraitScreenHeight , portraitSafeArea , PortraitScreenWidth , PortraitScreenHeight);

      Assert.That(boardView.CurrentViewportMetrics.IsCompact , Is.True);
      Assert.That(boardView.CurrentCellSizePixels , Is.LessThan(ResponsiveLayoutCalculator.DefaultCellSizePixels));
      Assert.That(boardView.GetCell(CellZero).style.width.value.value , Is.EqualTo(boardView.CurrentCellSizePixels));

      Assert.That(hudView.IsCompactLayout , Is.True);
      Assert.That(hudView.AppliedSafeAreaInsets.Top , Is.EqualTo(ExpectedTopInsetPortrait));
      Assert.That(hudView.AppliedSafeAreaInsets.Bottom , Is.EqualTo(ExpectedBottomInsetPortrait));

      Assert.That(lobbyView.IsCompactLayout , Is.True);
      Assert.That(lobbyView.AppliedSafeAreaInsets.Top , Is.EqualTo(ExpectedTopInsetPortrait));
      Assert.That(lobbyView.AppliedSafeAreaInsets.Bottom , Is.EqualTo(ExpectedBottomInsetPortrait));

      Rect desktopSafeArea = new(ZeroPixels , ZeroPixels , DesktopWidth , DesktopHeight);
      boardView.ApplyViewportLayout(DesktopWidth , DesktopHeight , desktopSafeArea , (int)DesktopWidth , (int)DesktopHeight);
      hudView.ApplyViewportLayout(DesktopWidth , DesktopHeight , desktopSafeArea , (int)DesktopWidth , (int)DesktopHeight);
      lobbyView.ApplyViewportLayout(DesktopWidth , DesktopHeight , desktopSafeArea , (int)DesktopWidth , (int)DesktopHeight);

      Assert.That(boardView.CurrentViewportMetrics.IsCompact , Is.False);
      Assert.That(boardView.CurrentCellSizePixels , Is.EqualTo(ResponsiveLayoutCalculator.DefaultCellSizePixels));
      Assert.That(hudView.IsCompactLayout , Is.False);
      Assert.That(lobbyView.IsCompactLayout , Is.False);
    }

    [Test]
    public void LobbyView_MobileRoomCodeEntry_DisablesAutoCorrectAndSupportsClipboardPaste()
    {
      _hostObject = new("CrossPlatformLobbyInputTest");
      ProximityLobbyView lobbyView = _hostObject.AddComponent<ProximityLobbyView>();
      lobbyView.InitialiseLobby(new());

      Assert.That(lobbyView.IsJoinInputAutoCorrectionEnabled , Is.False);
      Assert.That(lobbyView.JoinInputKeyboardType , Is.EqualTo(TouchScreenKeyboardType.ASCIICapable));

      string previousClipboard = GUIUtility.systemCopyBuffer;
      try
      {
        GUIUtility.systemCopyBuffer = SamplePastedRoomCodeWithPadding;
        lobbyView.InvokePasteInvite();
        Assert.That(lobbyView.DisplayedJoinInputText , Is.EqualTo(SamplePastedRoomCode));
      }
      finally { GUIUtility.systemCopyBuffer = previousClipboard; }
    }

    [Test]
    public void BrowserAudioUnlock_InstallIsIdempotent_WithZeroHeapAllocations()
    {
      BrowserAudioUnlock.ResetForTests();

      int installCount = ZeroCount;
      Action installer = () => installCount++;

      BrowserAudioUnlock.InstallWithCustomHandler(installer);
      BrowserAudioUnlock.ResetForTests();
      installCount = ZeroCount;

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      BrowserAudioUnlock.InstallWithCustomHandler(installer);
      BrowserAudioUnlock.InstallWithCustomHandler(installer);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(BrowserAudioUnlock.IsInstalled , Is.True);
      Assert.That(installCount , Is.EqualTo(ExpectedSingleCallCount));
    }
  }
}