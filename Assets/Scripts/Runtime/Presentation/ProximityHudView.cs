namespace Runtime.Presentation
{
  using Lobby;
  using State;
  using System;
  using UnityEngine;
  using UnityEngine.UIElements;

  public sealed class ProximityHudView : MonoBehaviour , IProximityHudView
  {
    private const int FourPlayersCount = 4;
    private const int IndexOffset = 1;
    private const int Player1Index = 0;
    private const int Player2Index = 1;
    private const int StartIndex = 0;
    private const int ThreePlayersCount = 3;
    private const int TwoPlayersCount = 2;
    private const int UninitialisedUIVersion = -1;
    private const int WarmUpNumericValue = 1;
    private const ushort WarmUpRttMs = 1;
    private const byte WarmUpTileValue = 1;
    private const int ZeroNumericValue = 0;
    private const ushort ZeroRttMs = 0;

    private const float ActionButtonFontSize = 13f;
    private const float ActionButtonHeightPixels = 36f;
    private const float ActionButtonPaddingHorizontalPixels = 16f;
    private const float ActionButtonRadiusPixels = 6f;
    private const float BannerFontSize = 13f;
    private const float BannerMarginTopPixels = 8f;
    private const float BannerPaddingHorizontalPixels = 20f;
    private const float BannerPaddingVerticalPixels = 8f;
    private const float BarGapPixels = 8f;
    private const float BarWidthPixels = 972f;
    private const float CardBorderWidthPixels = 2f;
    private const float CardCornerRadiusPixels = 8f;
    private const float CardHeaderMarginBottomPixels = 6f;
    private const float CardPaddingHorizontalPixels = 12f;
    private const float CardPaddingVerticalPixels = 8f;
    private const float CompactActionButtonHeightPixels = 40f;
    private const float CompactBarGapPixels = 4f;
    private const float CompactCardPaddingHorizontalPixels = 6f;
    private const float CompactCardPaddingVerticalPixels = 5f;
    private const float CompactDiagnosticsPaddingHorizontalPixels = 10f;
    private const float CompactDiagnosticsPaddingVerticalPixels = 6f;
    private const float CompactDiagnosticsValueFontSize = 14f;
    private const float CompactHudHorizontalPaddingPixels = 8f;
    private const float CompactHudVerticalPaddingPixels = 8f;
    private const float CompactNextTileBadgeFontSize = 18f;
    private const float CompactNextTileBadgeSizePixels = 36f;
    private const float CompactNextTileCardWidthPixels = 84f;
    private const float CompactPlayerScoreFontSize = 18f;
    private const float CompactPlayerTitleFontSize = 11f;
    private const float CompactStatCaptionFontSize = 8f;
    private const float CompactStatValueFontSize = 12f;
    private const float DiagnosticsBorderWidthPixels = 1f;
    private const float DiagnosticsCaptionFontSize = 11f;
    private const float DiagnosticsPaddingHorizontalPixels = 20f;
    private const float DiagnosticsPaddingVerticalPixels = 8f;
    private const float DiagnosticsValueFontSize = 18f;
    private const float FullPercent = 100f;
    private const float HudHorizontalPaddingPixels = 24f;
    private const float HudVerticalPaddingPixels = 16f;
    private const float NextTileBadgeFontSize = 24f;
    private const float NextTileBadgeMarginVerticalPixels = 4f;
    private const float NextTileBadgeRadiusPixels = 6f;
    private const float NextTileBadgeSizePixels = 50f;
    private const float NextTileCaptionFontSize = 11f;
    private const float NextTileCardWidthPixels = 136f;
    private const float PlayerScoreFontSize = 24f;
    private const float PlayerTitleFontSize = 15f;
    private const float ResultsCardMaxWidthPercent = 94f;
    private const float ResultsCardPaddingPixels = 20f;
    private const float ResultsCardWidthPixels = 460f;
    private const float ResultsHeadlineFontSize = 26f;
    private const float ResultsRowFontSize = 16f;
    private const float ResultsRowGapPixels = 8f;
    private const float StatCaptionFontSize = 10f;
    private const float StatValueFontSize = 15f;
    private const float TitleMarginRightPixels = 6f;
    private const float TurnIndicatorFontSize = 11f;
    private const float ZeroPixels = 0f;

    private const byte BackdropAlpha = 210;
    private const byte BannerAlpha = 245;
    private const byte BannerAmberBlue = 64;
    private const byte BannerAmberGreen = 191;
    private const byte BannerAmberRed = 245;
    private const byte BannerErrorBlue = 92;
    private const byte BannerErrorGreen = 92;
    private const byte BannerErrorRed = 244;
    private const byte CardAlpha = 240;
    private const byte CardBlue = 30;
    private const byte CardGreen = 19;
    private const byte CardRed = 14;
    private const byte DarkTextChannel = 24;
    private const byte DiagnosticsValueBlue = 255;
    private const byte DiagnosticsValueGreen = 232;
    private const byte DiagnosticsValueRed = 116;
    private const byte FullChannel = 255;
    private const byte InactiveBorderBlue = 76;
    private const byte InactiveBorderGreen = 54;
    private const byte InactiveBorderRed = 42;
    private const byte MutedButtonBlue = 54;
    private const byte MutedButtonGreen = 38;
    private const byte MutedButtonRed = 28;
    private const byte MutedTextBlue = 192;
    private const byte MutedTextGreen = 166;
    private const byte MutedTextRed = 152;
    private const byte Player1Blue = 53;
    private const byte Player1Green = 57;
    private const byte Player1Red = 229;
    private const byte Player1TextBlue = 59;
    private const byte Player1TextGreen = 235;
    private const byte Player1TextRed = 255;
    private const byte Player2Blue = 229;
    private const byte Player2Green = 136;
    private const byte Player2Red = 30;
    private const byte Player3Blue = 113;
    private const byte Player3Green = 204;
    private const byte Player3Red = 46;
    private const byte Player4Blue = 15;
    private const byte Player4Green = 196;
    private const byte Player4Red = 241;
    private const byte SuccessBlue = 134;
    private const byte SuccessGreen = 214;
    private const byte SuccessRed = 78;

    private const string BannerAwaitingResyncText = "SYNCING AUTHORITATIVE MATCH STATE...";
    private const string BannerFailedText = "CONNECTION FAILED — RETURN TO LOBBY";
    private const string BannerPausedText = "SESSION PAUSED — WAITING TO RESUME";
    private const string BannerReclaimingText = "RECLAIMING YOUR SEAT...";
    private const string BannerReconnectingText = "CONNECTION LOST — RECONNECTING...";
    private const string BuffUpsCaptionText = "BUFF UPS";
    private const string CapturesCaptionText = "CAPTURES";
    private const string DiagnosticsBarName = "proximity-diagnostics-bar";
    private const string DrawHeadlineText = "MATCH DRAW!";
    private const string HudRootName = "proximity-hud-root";
    private const string LobbyButtonText = "LOBBY";
    private const string LossesCaptionText = "LOSSES";
    private const string MatchCompleteTurnText = "FINISHED";
    private const string NextTileCaptionText = "NEXT TILE";
    private const string RematchButtonText = "REMATCH";
    private const string ResultsOverlayName = "proximity-results-overlay";
    private const string ReturnToLobbyButtonText = "RETURN TO LOBBY";
    private const string RollbackCountCaptionText = "ROLLBACK COUNT";
    private const string ScoreboardBarName = "proximity-scoreboard-bar";
    private const string SimulatedRttCaptionText = "SIMULATED RTT";
    private const string SimulationTickCaptionText = "SIMULATION TICK";
    private const string StatusBannerName = "proximity-lifecycle-banner";

    private static readonly string[] DefaultPlayerTitles = { "PLAYER 1" , "PLAYER 2" , "PLAYER 3" , "PLAYER 4" };
    private static readonly string[] LocalPlayerTitles = { "P1 (YOU)" , "P2 (YOU)" , "P3 (YOU)" , "P4 (YOU)" };
    private static readonly string[] AiPlayerTitles = { "P1 (AI)" , "P2 (AI)" , "P3 (AI)" , "P4 (AI)" };
    private static readonly string[] TurnIndicatorLabels = { "P1 TURN" , "P2 TURN" , "P3 TURN" , "P4 TURN" };
    private static readonly string[] WinnerHeadlines = { "PLAYER 1 WINS!" , "PLAYER 2 WINS!" , "PLAYER 3 WINS!" , "PLAYER 4 WINS!" };

    private static readonly Color BannerAmberColour = new Color32(BannerAmberRed , BannerAmberGreen , BannerAmberBlue , FullChannel);
    private static readonly Color BannerErrorColour = new Color32(BannerErrorRed , BannerErrorGreen , BannerErrorBlue , FullChannel);
    private static readonly Color DarkTextColour = new Color32(DarkTextChannel , DarkTextChannel , DarkTextChannel , FullChannel);
    private static readonly Color MutedButtonColour = new Color32(MutedButtonRed , MutedButtonGreen , MutedButtonBlue , FullChannel);
    private static readonly Color OverlayBackdropColour = new Color32(CardRed , CardGreen , CardBlue , BackdropAlpha);
    private static readonly Color SuccessColour = new Color32(SuccessRed , SuccessGreen , SuccessBlue , FullChannel);

    private readonly string[] _resolvedTurnLabels = new string[ProximityGameState.MaxPlayerCount];
    private readonly string[] _resolvedWinnerHeadlines = new string[ProximityGameState.MaxPlayerCount];
    private readonly string[] _seatDisplayNames = new string[ProximityGameState.MaxPlayerCount];

    private byte _aiSeatMask;
    private SafeAreaInsets _appliedSafeAreaInsets;
    private Label[] _buffsLabels;
    private Label[] _capturesLabels;
    private VisualElement _diagnosticsBar;
    private bool _hasReceivedDiagnostics;
    private bool _hasReceivedState;
    private bool _hasRenderedInitialDiagnostics;
    private bool _hasRenderedInitialState;
    private VisualElement _hudRoot;
    private bool _isCompactLayout;
    private bool _isHudInitialised;
    private bool _isRematchAvailable = true;
    private NetworkDiagnosticsSnapshot _lastRenderedDiagnostics;
    private byte _lastRenderedPlayerCount = TwoPlayersCount;
    private ProximityGameState _lastRenderedState;
    private Rect _lastSafeArea;
    private int _lastScreenHeight;
    private int _lastScreenWidth;
    private VisualElement _leftPlayersGroup;
    private SessionLifecycleState _lifecycleState = SessionLifecycleState.Inactive;
    private Button _lobbyButton;
    private byte _localSeatId;
    private Label[] _lossesLabels;
    private VisualElement _nextTileCard;
    private Label _nextTilePreviewLabel;
    private VisualElement[] _playerCards;
    private ProximityHudPresenter _presenter;
    private Button _rematchButton;
    private Label _resultsHeadlineLabel;
    private VisualElement _resultsOverlay;
    private VisualElement[] _resultsRows;
    private Label[] _resultsRowNameLabels;
    private Label[] _resultsRowScoreLabels;
    private Button _returnToLobbyButton;
    private VisualElement _rightPlayersGroup;
    private Label _rollbackCountLabel;
    private VisualElement _scoreboardBar;
    private Label[] _scoreLabels;
    private Label _simulatedRttLabel;
    private Label _simulationTickLabel;
    private Label[] _statCaptionLabels;
    private VisualElement _statusBanner;
    private Label _statusBannerLabel;
    private Label[] _titleLabels;
    private Label _turnIndicatorLabel;
    private int _uiVersion = UninitialisedUIVersion;

    [Header("UI Toolkit Renderer")]
    [SerializeField] private PanelRenderer panelRenderer;

    [Header("SOAP Event Channels")]
    [SerializeField] private ScriptableEventNetworkDiagnosticsSnapshot diagnosticsUpdatedEvent;
    [SerializeField] private ScriptableEventProximityGameState stateUpdatedEvent;

    [Header("HUD Palette")]
    [SerializeField] private Color cardBackgroundColour = new Color32(CardRed , CardGreen , CardBlue , CardAlpha);
    [SerializeField] private Color diagnosticsValueColour = new Color32(DiagnosticsValueRed , DiagnosticsValueGreen , DiagnosticsValueBlue , FullChannel);
    [SerializeField] private Color inactiveBorderColour = new Color32(InactiveBorderRed , InactiveBorderGreen , InactiveBorderBlue , FullChannel);
    [SerializeField] private Color mutedTextColour = new Color32(MutedTextRed , MutedTextGreen , MutedTextBlue , FullChannel);
    [SerializeField] private Color player1Colour = new Color32(Player1Red , Player1Green , Player1Blue , FullChannel);
    [SerializeField] private Color player1TextColour = new Color32(Player1TextRed , Player1TextGreen , Player1TextBlue , FullChannel);
    [SerializeField] private Color player2Colour = new Color32(Player2Red , Player2Green , Player2Blue , FullChannel);
    [SerializeField] private Color player2TextColour = new Color32(FullChannel , FullChannel , FullChannel , FullChannel);
    [SerializeField] private Color player3Colour = new Color32(Player3Red , Player3Green , Player3Blue , FullChannel);
    [SerializeField] private Color player3TextColour = new Color32(DarkTextChannel , DarkTextChannel , DarkTextChannel , FullChannel);
    [SerializeField] private Color player4Colour = new Color32(Player4Red , Player4Green , Player4Blue , FullChannel);
    [SerializeField] private Color player4TextColour = new Color32(DarkTextChannel , DarkTextChannel , DarkTextChannel , FullChannel);
    [SerializeField] private Color primaryTextColour = new Color32(FullChannel , FullChannel , FullChannel , FullChannel);

    public event Action OnRematchRequested;
    public event Action OnReturnToLobbyRequested;

    public ScriptableEventProximityGameState StateUpdatedEvent{get => stateUpdatedEvent; set => stateUpdatedEvent = value;}
    public ScriptableEventNetworkDiagnosticsSnapshot DiagnosticsUpdatedEvent{get => diagnosticsUpdatedEvent; set => diagnosticsUpdatedEvent = value;}
    public string DisplayedP1ScoreText => GetDisplayedScoreText(ProximityGameState.Player1Id);
    public string DisplayedP1BuffsText => GetDisplayedBuffsText(ProximityGameState.Player1Id);
    public string DisplayedP1CapturesText => GetDisplayedCapturesText(ProximityGameState.Player1Id);
    public string DisplayedP1LossesText => GetDisplayedLossesText(ProximityGameState.Player1Id);
    public string DisplayedP2ScoreText => GetDisplayedScoreText(ProximityGameState.Player2Id);
    public string DisplayedP2BuffsText => GetDisplayedBuffsText(ProximityGameState.Player2Id);
    public string DisplayedP2CapturesText => GetDisplayedCapturesText(ProximityGameState.Player2Id);
    public string DisplayedP2LossesText => GetDisplayedLossesText(ProximityGameState.Player2Id);
    public string DisplayedNextTileText => _nextTilePreviewLabel != null ? _nextTilePreviewLabel.text : string.Empty;
    public string DisplayedTurnText => _turnIndicatorLabel != null ? _turnIndicatorLabel.text : string.Empty;
    public string DisplayedSimulationTickText => _simulationTickLabel != null ? _simulationTickLabel.text : string.Empty;
    public string DisplayedSimulatedRttText => _simulatedRttLabel != null ? _simulatedRttLabel.text : string.Empty;
    public string DisplayedRollbackCountText => _rollbackCountLabel != null ? _rollbackCountLabel.text : string.Empty;
    public string DisplayedStatusBannerText => _statusBannerLabel != null ? _statusBannerLabel.text : string.Empty;
    public bool IsStatusBannerVisible => _statusBanner != null && _statusBanner.style.display == DisplayStyle.Flex;
    public bool IsMatchResultsVisible => _resultsOverlay != null && _resultsOverlay.style.display == DisplayStyle.Flex;
    public string DisplayedResultsHeadlineText => _resultsHeadlineLabel != null ? _resultsHeadlineLabel.text : string.Empty;
    public bool IsRematchButtonEnabled => _rematchButton != null && _rematchButton.enabledSelf && _rematchButton.style.display == DisplayStyle.Flex;
    public bool IsCompactLayout => _isCompactLayout;
    public SafeAreaInsets AppliedSafeAreaInsets => _appliedSafeAreaInsets;

    private void Awake()
    {
      ResetResolvedLabelsToDefaults();

      if(panelRenderer == null) { panelRenderer = GetComponent<PanelRenderer>(); }

      if(panelRenderer != null) { panelRenderer.RegisterUIReloadCallback(HandleUIReload); }
    }

    private void OnEnable() { BindPresenter(); }

    private void OnDisable() { UnbindPresenter(); }

    private void Update()
    {
      if(_hudRoot == null) { return; }

      if(HasScreenViewportChanged()) { RefreshViewportLayoutFromElement(); }
    }

    private void OnDestroy()
    {
      if(panelRenderer != null) { panelRenderer.UnregisterUIReloadCallback(HandleUIReload); }

      ReleaseHudRoot();
      UnbindPresenter();
    }

    public void BindPresenter()
    {
      UnbindPresenter();

      if(stateUpdatedEvent == null && diagnosticsUpdatedEvent == null) { return; }

      _presenter = new(this , stateUpdatedEvent , diagnosticsUpdatedEvent);
      _presenter.Enable();
    }

    public void UnbindPresenter()
    {
      _presenter?.Dispose();
      _presenter = null;
    }

    public void SetSeatContext(byte localSeatId , byte aiSeatMask) => SetSeatContext(localSeatId , aiSeatMask , seatDisplayNames : null);

    public void SetSeatContext(byte localSeatId , byte aiSeatMask , string[] seatDisplayNames)
    {
      _localSeatId = localSeatId;
      _aiSeatMask = aiSeatMask;

      for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++)
      {
        string rawName = seatDisplayNames != null && i < seatDisplayNames.Length ? seatDisplayNames[i] : string.Empty;
        _seatDisplayNames[i] = PlayerDisplayNameUtility.Sanitise(rawName);
      }

      ApplySeatTitles();
    }

    public void SetLifecycleBanner(SessionLifecycleState lifecycleState)
    {
      _lifecycleState = lifecycleState;
      ApplyLifecycleBanner();
    }

    public void SetRematchAvailable(bool isAvailable)
    {
      _isRematchAvailable = isAvailable;
      ApplyRematchButtonState();
    }

    public void HideMatchResults()
    {
      if(_resultsOverlay != null) { _resultsOverlay.style.display = DisplayStyle.None; }
    }

    public string GetDisplayedScoreText(byte playerId) => TryGetPlayerIndex(playerId , out int index) && _scoreLabels != null ? _scoreLabels[index].text : string.Empty;

    public string GetDisplayedBuffsText(byte playerId) => TryGetPlayerIndex(playerId , out int index) && _buffsLabels != null ? _buffsLabels[index].text : string.Empty;

    public string GetDisplayedCapturesText(byte playerId) => TryGetPlayerIndex(playerId , out int index) && _capturesLabels != null ? _capturesLabels[index].text : string.Empty;

    public string GetDisplayedLossesText(byte playerId) => TryGetPlayerIndex(playerId , out int index) && _lossesLabels != null ? _lossesLabels[index].text : string.Empty;

    public string GetDisplayedTitleText(byte playerId) => TryGetPlayerIndex(playerId , out int index) && _titleLabels != null ? _titleLabels[index].text : string.Empty;

    public bool IsPlayerCardVisible(byte playerId) => TryGetPlayerIndex(playerId , out int index) && _playerCards != null && _playerCards[index].style.display == DisplayStyle.Flex;

    public void InvokeRematchClick()
    {
      if(_isRematchAvailable) { OnRematchRequested?.Invoke(); }
    }

    public void InvokeReturnToLobbyClick() => OnReturnToLobbyRequested?.Invoke();

    public void InitialiseHud(VisualElement rootContainer)
    {
      if(rootContainer == null) { return; }

      ReleaseHudRoot();
      rootContainer.Clear();
      rootContainer.pickingMode = PickingMode.Ignore;

      _hudRoot = new() { name = HudRootName , pickingMode = PickingMode.Ignore };
      _hudRoot.style.position = Position.Absolute;
      _hudRoot.style.left = ZeroPixels;
      _hudRoot.style.right = ZeroPixels;
      _hudRoot.style.top = ZeroPixels;
      _hudRoot.style.bottom = ZeroPixels;
      _hudRoot.style.width = Length.Percent(FullPercent);
      _hudRoot.style.height = Length.Percent(FullPercent);
      _hudRoot.style.flexDirection = FlexDirection.Column;
      _hudRoot.style.justifyContent = Justify.SpaceBetween;
      _hudRoot.style.alignItems = Align.Center;
      _hudRoot.style.paddingTop = HudVerticalPaddingPixels;
      _hudRoot.style.paddingBottom = HudVerticalPaddingPixels;
      _hudRoot.style.paddingLeft = HudHorizontalPaddingPixels;
      _hudRoot.style.paddingRight = HudHorizontalPaddingPixels;
      _hudRoot.RegisterCallback<GeometryChangedEvent>(HandleRootGeometryChanged);

      VisualElement topColumn = new() { pickingMode = PickingMode.Ignore };
      topColumn.style.width = Length.Percent(FullPercent);
      topColumn.style.flexDirection = FlexDirection.Column;
      topColumn.style.alignItems = Align.Center;
      topColumn.Add(BuildScoreboardBar());
      topColumn.Add(BuildStatusBanner());

      _hudRoot.Add(topColumn);
      _hudRoot.Add(BuildDiagnosticsBar());
      _hudRoot.Add(BuildMatchResultsOverlay());
      rootContainer.Add(_hudRoot);

      ResetResolvedLabelsToDefaults();
      ApplySeatTitles();
      WarmUpLabels();
      ApplyLifecycleBanner();
      ApplyRematchButtonState();

      _isHudInitialised = true;
      _hasRenderedInitialState = false;
      _hasRenderedInitialDiagnostics = false;
      RefreshViewportLayoutFromElement();
    }

    public void ApplyViewportLayout(float panelWidth , float panelHeight , Rect safeArea , int screenWidth , int screenHeight)
    {
      _lastSafeArea = safeArea;
      _lastScreenWidth = screenWidth;
      _lastScreenHeight = screenHeight;

      if(_hudRoot == null || !_isHudInitialised) { return; }

      ViewportLayoutMetrics viewport = ResponsiveLayoutCalculator.ComputeViewportMetrics(panelWidth , panelHeight , safeArea , screenWidth , screenHeight);
      _appliedSafeAreaInsets = viewport.SafeArea;
      _isCompactLayout = viewport.IsCompact;

      float horizontalPad = viewport.IsCompact ? CompactHudHorizontalPaddingPixels : HudHorizontalPaddingPixels;
      float verticalPad = viewport.IsCompact ? CompactHudVerticalPaddingPixels : HudVerticalPaddingPixels;

      _hudRoot.style.paddingLeft = viewport.SafeArea.Left + horizontalPad;
      _hudRoot.style.paddingRight = viewport.SafeArea.Right + horizontalPad;
      _hudRoot.style.paddingTop = viewport.SafeArea.Top + verticalPad;
      _hudRoot.style.paddingBottom = viewport.SafeArea.Bottom + verticalPad;

      if(_resultsOverlay != null)
      {
        _resultsOverlay.style.paddingLeft = viewport.SafeArea.Left + horizontalPad;
        _resultsOverlay.style.paddingRight = viewport.SafeArea.Right + horizontalPad;
        _resultsOverlay.style.paddingTop = viewport.SafeArea.Top + verticalPad;
        _resultsOverlay.style.paddingBottom = viewport.SafeArea.Bottom + verticalPad;
      }

      float barGap = viewport.IsCompact ? CompactBarGapPixels : BarGapPixels;
      _scoreboardBar.style.columnGap = barGap;
      _leftPlayersGroup.style.columnGap = barGap;
      _rightPlayersGroup.style.columnGap = barGap;

      float cardPadH = viewport.IsCompact ? CompactCardPaddingHorizontalPixels : CardPaddingHorizontalPixels;
      float cardPadV = viewport.IsCompact ? CompactCardPaddingVerticalPixels : CardPaddingVerticalPixels;
      float titleFont = viewport.IsCompact ? CompactPlayerTitleFontSize : PlayerTitleFontSize;
      float scoreFont = viewport.IsCompact ? CompactPlayerScoreFontSize : PlayerScoreFontSize;
      float statValueFont = viewport.IsCompact ? CompactStatValueFontSize : StatValueFontSize;
      float statCaptionFont = viewport.IsCompact ? CompactStatCaptionFontSize : StatCaptionFontSize;

      for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++)
      {
        _playerCards[i].style.paddingLeft = cardPadH;
        _playerCards[i].style.paddingRight = cardPadH;
        _playerCards[i].style.paddingTop = cardPadV;
        _playerCards[i].style.paddingBottom = cardPadV;
        _titleLabels[i].style.fontSize = titleFont;
        _scoreLabels[i].style.fontSize = scoreFont;
        _buffsLabels[i].style.fontSize = statValueFont;
        _capturesLabels[i].style.fontSize = statValueFont;
        _lossesLabels[i].style.fontSize = statValueFont;
      }

      if(_statCaptionLabels != null)
      {
        for(int i = StartIndex ; i < _statCaptionLabels.Length ; i++) { _statCaptionLabels[i].style.fontSize = statCaptionFont; }
      }

      _nextTileCard.style.width = viewport.IsCompact ? CompactNextTileCardWidthPixels : NextTileCardWidthPixels;
      _nextTileCard.style.paddingLeft = cardPadH;
      _nextTileCard.style.paddingRight = cardPadH;
      _nextTileCard.style.paddingTop = cardPadV;
      _nextTileCard.style.paddingBottom = cardPadV;

      float badgeSize = viewport.IsCompact ? CompactNextTileBadgeSizePixels : NextTileBadgeSizePixels;
      _nextTilePreviewLabel.style.width = badgeSize;
      _nextTilePreviewLabel.style.height = badgeSize;
      _nextTilePreviewLabel.style.fontSize = viewport.IsCompact ? CompactNextTileBadgeFontSize : NextTileBadgeFontSize;

      float diagPadH = viewport.IsCompact ? CompactDiagnosticsPaddingHorizontalPixels : DiagnosticsPaddingHorizontalPixels;
      float diagPadV = viewport.IsCompact ? CompactDiagnosticsPaddingVerticalPixels : DiagnosticsPaddingVerticalPixels;
      float diagValueFont = viewport.IsCompact ? CompactDiagnosticsValueFontSize : DiagnosticsValueFontSize;
      _diagnosticsBar.style.paddingLeft = diagPadH;
      _diagnosticsBar.style.paddingRight = diagPadH;
      _diagnosticsBar.style.paddingTop = diagPadV;
      _diagnosticsBar.style.paddingBottom = diagPadV;
      _simulationTickLabel.style.fontSize = diagValueFont;
      _simulatedRttLabel.style.fontSize = diagValueFont;
      _rollbackCountLabel.style.fontSize = diagValueFont;

      float buttonHeight = viewport.IsCompact ? CompactActionButtonHeightPixels : ActionButtonHeightPixels;
      if(_lobbyButton != null) { _lobbyButton.style.height = buttonHeight; }

      if(_rematchButton != null) { _rematchButton.style.height = buttonHeight; }

      if(_returnToLobbyButton != null) { _returnToLobbyButton.style.height = buttonHeight; }
    }

    public void RenderGameState(in ProximityGameState state)
    {
      _hasReceivedState = true;

      if(!_isHudInitialised)
      {
        _lastRenderedState = state;
        return;
      }

      byte effectivePlayerCount = state.EffectivePlayerCount;
      bool playerCountChanged = !_hasRenderedInitialState || effectivePlayerCount != _lastRenderedPlayerCount;
      if(playerCountChanged) { ApplyScoreboardPlayerCount(effectivePlayerCount); }

      for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++)
      {
        if(!_hasRenderedInitialState || state.Scores[i] != _lastRenderedState.Scores[i]) { _scoreLabels[i].text = HudNumberTextCache.GetIntegerLabel(state.Scores[i]); }

        if(!_hasRenderedInitialState || state.BuffUps[i] != _lastRenderedState.BuffUps[i]) { _buffsLabels[i].text = HudNumberTextCache.GetIntegerLabel(state.BuffUps[i]); }

        if(!_hasRenderedInitialState || state.Captures[i] != _lastRenderedState.Captures[i]) { _capturesLabels[i].text = HudNumberTextCache.GetIntegerLabel(state.Captures[i]); }

        if(!_hasRenderedInitialState || state.Losses[i] != _lastRenderedState.Losses[i]) { _lossesLabels[i].text = HudNumberTextCache.GetIntegerLabel(state.Losses[i]); }
      }

      bool matchPhaseChanged = !_hasRenderedInitialState || state.MatchPhase != _lastRenderedState.MatchPhase;
      if(playerCountChanged || matchPhaseChanged || state.ActivePlayerId != _lastRenderedState.ActivePlayerId || state.NextTileValue != _lastRenderedState.NextTileValue) { ApplyActiveTurnAndNextTile(state.ActivePlayerId , state.NextTileValue , state.MatchPhase , effectivePlayerCount); }

      if(matchPhaseChanged)
      {
        if(state.MatchPhase == MatchPhase.Completed) { ApplyMatchResults(in state , effectivePlayerCount); }
        else { _resultsOverlay.style.display = DisplayStyle.None; }
      }

      _lastRenderedState = state;
      _hasRenderedInitialState = true;
    }

    public void RenderDiagnostics(in NetworkDiagnosticsSnapshot diagnostics)
    {
      _hasReceivedDiagnostics = true;

      if(!_isHudInitialised)
      {
        _lastRenderedDiagnostics = diagnostics;
        return;
      }

      if(!_hasRenderedInitialDiagnostics || diagnostics.SimulationTick != _lastRenderedDiagnostics.SimulationTick) { _simulationTickLabel.text = HudNumberTextCache.GetIntegerLabel(diagnostics.SimulationTick); }

      if(!_hasRenderedInitialDiagnostics || diagnostics.SimulatedRttMs != _lastRenderedDiagnostics.SimulatedRttMs) { _simulatedRttLabel.text = HudNumberTextCache.GetMillisecondsLabel(diagnostics.SimulatedRttMs); }

      if(!_hasRenderedInitialDiagnostics || diagnostics.RollbackCount != _lastRenderedDiagnostics.RollbackCount) { _rollbackCountLabel.text = HudNumberTextCache.GetIntegerLabel(diagnostics.RollbackCount); }

      _lastRenderedDiagnostics = diagnostics;
      _hasRenderedInitialDiagnostics = true;
    }

    private void HandleUIReload(PanelRenderer renderer , VisualElement rootElement , int version)
    {
      if(version == _uiVersion) { return; }

      _uiVersion = version;
      InitialiseHud(rootElement);

      if(_hasReceivedState)
      {
        ProximityGameState pendingState = _lastRenderedState;
        RenderGameState(in pendingState);
      }

      if(_hasReceivedDiagnostics)
      {
        NetworkDiagnosticsSnapshot pendingDiagnostics = _lastRenderedDiagnostics;
        RenderDiagnostics(in pendingDiagnostics);
      }
    }

    private void HandleRootGeometryChanged(GeometryChangedEvent _) => RefreshViewportLayoutFromElement();

    private bool HasScreenViewportChanged() => Screen.width != _lastScreenWidth || Screen.height != _lastScreenHeight || Screen.safeArea != _lastSafeArea;

    private void RefreshViewportLayoutFromElement()
    {
      if(_hudRoot == null) { return; }

      ApplyViewportLayout(_hudRoot.resolvedStyle.width , _hudRoot.resolvedStyle.height , Screen.safeArea , Screen.width , Screen.height);
    }

    private void ReleaseHudRoot()
    {
      if(_hudRoot == null) { return; }

      _hudRoot.UnregisterCallback<GeometryChangedEvent>(HandleRootGeometryChanged);
      _hudRoot = null;
    }

    private void ResetResolvedLabelsToDefaults()
    {
      for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++)
      {
        _resolvedTurnLabels[i] = TurnIndicatorLabels[i];
        _resolvedWinnerHeadlines[i] = WinnerHeadlines[i];
      }
    }

    private VisualElement BuildScoreboardBar()
    {
      _scoreboardBar = new() { name = ScoreboardBarName , pickingMode = PickingMode.Ignore };
      _scoreboardBar.style.width = Length.Percent(FullPercent);
      _scoreboardBar.style.maxWidth = BarWidthPixels;
      _scoreboardBar.style.flexDirection = FlexDirection.Row;
      _scoreboardBar.style.alignItems = Align.Stretch;
      _scoreboardBar.style.justifyContent = Justify.SpaceBetween;
      _scoreboardBar.style.columnGap = BarGapPixels;

      _playerCards = new VisualElement[ProximityGameState.MaxPlayerCount];
      _titleLabels = new Label[ProximityGameState.MaxPlayerCount];
      _scoreLabels = new Label[ProximityGameState.MaxPlayerCount];
      _buffsLabels = new Label[ProximityGameState.MaxPlayerCount];
      _capturesLabels = new Label[ProximityGameState.MaxPlayerCount];
      _lossesLabels = new Label[ProximityGameState.MaxPlayerCount];
      _statCaptionLabels = new Label[ProximityGameState.MaxPlayerCount * ThreePlayersCount];

      int captionWriteIndex = StartIndex;
      for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++)
      {
        byte playerId = (byte)(i + IndexOffset);
        _playerCards[i] = BuildPlayerCard(DefaultPlayerTitles[i] , GetPlayerAccentColour(playerId) , out _titleLabels[i] , out _scoreLabels[i] , out _buffsLabels[i] , out _capturesLabels[i] , out _lossesLabels[i] , _statCaptionLabels , ref captionWriteIndex);
      }

      _leftPlayersGroup = new() { pickingMode = PickingMode.Ignore };
      _leftPlayersGroup.style.flexDirection = FlexDirection.Row;
      _leftPlayersGroup.style.flexGrow = 1f;
      _leftPlayersGroup.style.flexBasis = ZeroPixels;
      _leftPlayersGroup.style.columnGap = BarGapPixels;

      _rightPlayersGroup = new() { pickingMode = PickingMode.Ignore };
      _rightPlayersGroup.style.flexDirection = FlexDirection.Row;
      _rightPlayersGroup.style.flexGrow = 1f;
      _rightPlayersGroup.style.flexBasis = ZeroPixels;
      _rightPlayersGroup.style.columnGap = BarGapPixels;

      _leftPlayersGroup.Add(_playerCards[Player1Index]);
      _rightPlayersGroup.Add(_playerCards[Player2Index]);
      _rightPlayersGroup.Add(_playerCards[TwoPlayersCount]);
      _rightPlayersGroup.Add(_playerCards[ThreePlayersCount]);
      _playerCards[TwoPlayersCount].style.display = DisplayStyle.None;
      _playerCards[ThreePlayersCount].style.display = DisplayStyle.None;
      _lastRenderedPlayerCount = TwoPlayersCount;

      _scoreboardBar.Add(_leftPlayersGroup);
      _scoreboardBar.Add(BuildNextTileCard());
      _scoreboardBar.Add(_rightPlayersGroup);
      return _scoreboardBar;
    }

    private VisualElement BuildPlayerCard(string playerTitle , Color accentColour , out Label titleLabel , out Label scoreLabel , out Label buffsLabel , out Label capturesLabel , out Label lossesLabel , Label[] statCaptions , ref int captionWriteIndex)
    {
      VisualElement card = new() { pickingMode = PickingMode.Ignore };
      card.style.flexGrow = 1f;
      card.style.flexBasis = ZeroPixels;
      card.style.flexDirection = FlexDirection.Column;
      card.style.backgroundColor = new StyleColor(cardBackgroundColour);
      card.style.paddingTop = CardPaddingVerticalPixels;
      card.style.paddingBottom = CardPaddingVerticalPixels;
      card.style.paddingLeft = CardPaddingHorizontalPixels;
      card.style.paddingRight = CardPaddingHorizontalPixels;
      ApplyBorderRadius(card , CardCornerRadiusPixels);
      ApplyBorder(card , CardBorderWidthPixels , inactiveBorderColour);

      VisualElement headerRow = new() { pickingMode = PickingMode.Ignore };
      headerRow.style.flexDirection = FlexDirection.Row;
      headerRow.style.justifyContent = Justify.SpaceBetween;
      headerRow.style.alignItems = Align.Center;
      headerRow.style.marginBottom = CardHeaderMarginBottomPixels;

      titleLabel = CreateLabel(playerTitle , PlayerTitleFontSize , accentColour , FontStyle.Bold);
      titleLabel.style.flexShrink = 1f;
      titleLabel.style.marginRight = TitleMarginRightPixels;
      titleLabel.style.overflow = Overflow.Hidden;
      titleLabel.style.whiteSpace = WhiteSpace.NoWrap;
      titleLabel.style.textOverflow = TextOverflow.Ellipsis;

      scoreLabel = CreateLabel(string.Empty , PlayerScoreFontSize , primaryTextColour , FontStyle.Bold);
      scoreLabel.style.flexShrink = ZeroPixels;

      headerRow.Add(titleLabel);
      headerRow.Add(scoreLabel);

      VisualElement statsRow = new() { pickingMode = PickingMode.Ignore };
      statsRow.style.flexDirection = FlexDirection.Row;
      statsRow.style.justifyContent = Justify.SpaceBetween;
      statsRow.style.alignItems = Align.Center;

      statsRow.Add(BuildStatColumn(BuffUpsCaptionText , out statCaptions[captionWriteIndex++] , out buffsLabel));
      statsRow.Add(BuildStatColumn(CapturesCaptionText , out statCaptions[captionWriteIndex++] , out capturesLabel));
      statsRow.Add(BuildStatColumn(LossesCaptionText , out statCaptions[captionWriteIndex++] , out lossesLabel));

      card.Add(headerRow);
      card.Add(statsRow);
      return card;
    }

    private VisualElement BuildStatColumn(string caption , out Label captionLabel , out Label valueLabel)
    {
      VisualElement column = new() { pickingMode = PickingMode.Ignore };
      column.style.flexDirection = FlexDirection.Column;
      column.style.alignItems = Align.Center;

      captionLabel = CreateLabel(caption , StatCaptionFontSize , mutedTextColour , FontStyle.Bold);
      valueLabel = CreateLabel(string.Empty , StatValueFontSize , primaryTextColour , FontStyle.Bold);

      column.Add(captionLabel);
      column.Add(valueLabel);
      return column;
    }

    private VisualElement BuildNextTileCard()
    {
      _nextTileCard = new() { pickingMode = PickingMode.Ignore };
      _nextTileCard.style.width = NextTileCardWidthPixels;
      _nextTileCard.style.flexShrink = ZeroPixels;
      _nextTileCard.style.flexDirection = FlexDirection.Column;
      _nextTileCard.style.alignItems = Align.Center;
      _nextTileCard.style.justifyContent = Justify.Center;
      _nextTileCard.style.backgroundColor = new StyleColor(cardBackgroundColour);
      _nextTileCard.style.paddingTop = CardPaddingVerticalPixels;
      _nextTileCard.style.paddingBottom = CardPaddingVerticalPixels;
      _nextTileCard.style.paddingLeft = CardPaddingHorizontalPixels;
      _nextTileCard.style.paddingRight = CardPaddingHorizontalPixels;
      ApplyBorderRadius(_nextTileCard , CardCornerRadiusPixels);
      ApplyBorder(_nextTileCard , CardBorderWidthPixels , inactiveBorderColour);

      Label captionLabel = CreateLabel(NextTileCaptionText , NextTileCaptionFontSize , mutedTextColour , FontStyle.Bold);

      _nextTilePreviewLabel = CreateLabel(string.Empty , NextTileBadgeFontSize , player1TextColour , FontStyle.Bold);
      _nextTilePreviewLabel.style.width = NextTileBadgeSizePixels;
      _nextTilePreviewLabel.style.height = NextTileBadgeSizePixels;
      _nextTilePreviewLabel.style.marginTop = NextTileBadgeMarginVerticalPixels;
      _nextTilePreviewLabel.style.marginBottom = NextTileBadgeMarginVerticalPixels;
      _nextTilePreviewLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
      ApplyBorderRadius(_nextTilePreviewLabel , NextTileBadgeRadiusPixels);

      _turnIndicatorLabel = CreateLabel(string.Empty , TurnIndicatorFontSize , player1Colour , FontStyle.Bold);
      _turnIndicatorLabel.style.maxWidth = Length.Percent(FullPercent);
      _turnIndicatorLabel.style.overflow = Overflow.Hidden;
      _turnIndicatorLabel.style.whiteSpace = WhiteSpace.NoWrap;
      _turnIndicatorLabel.style.textOverflow = TextOverflow.Ellipsis;

      _nextTileCard.Add(captionLabel);
      _nextTileCard.Add(_nextTilePreviewLabel);
      _nextTileCard.Add(_turnIndicatorLabel);
      return _nextTileCard;
    }

    private VisualElement BuildStatusBanner()
    {
      _statusBanner = new() { name = StatusBannerName , pickingMode = PickingMode.Ignore };
      _statusBanner.style.marginTop = BannerMarginTopPixels;
      _statusBanner.style.paddingTop = BannerPaddingVerticalPixels;
      _statusBanner.style.paddingBottom = BannerPaddingVerticalPixels;
      _statusBanner.style.paddingLeft = BannerPaddingHorizontalPixels;
      _statusBanner.style.paddingRight = BannerPaddingHorizontalPixels;
      _statusBanner.style.backgroundColor = new StyleColor(new Color32(CardRed , CardGreen , CardBlue , BannerAlpha));
      ApplyBorderRadius(_statusBanner , ActionButtonRadiusPixels);
      ApplyBorder(_statusBanner , CardBorderWidthPixels , BannerAmberColour);

      _statusBannerLabel = CreateLabel(string.Empty , BannerFontSize , BannerAmberColour , FontStyle.Bold);
      _statusBanner.Add(_statusBannerLabel);
      _statusBanner.style.display = DisplayStyle.None;
      return _statusBanner;
    }

    private VisualElement BuildDiagnosticsBar()
    {
      _diagnosticsBar = new() { name = DiagnosticsBarName , pickingMode = PickingMode.Ignore };
      _diagnosticsBar.style.width = Length.Percent(FullPercent);
      _diagnosticsBar.style.maxWidth = BarWidthPixels;
      _diagnosticsBar.style.flexDirection = FlexDirection.Row;
      _diagnosticsBar.style.flexWrap = Wrap.Wrap;
      _diagnosticsBar.style.alignItems = Align.Center;
      _diagnosticsBar.style.justifyContent = Justify.SpaceAround;
      _diagnosticsBar.style.rowGap = CompactBarGapPixels;
      _diagnosticsBar.style.backgroundColor = new StyleColor(cardBackgroundColour);
      _diagnosticsBar.style.paddingTop = DiagnosticsPaddingVerticalPixels;
      _diagnosticsBar.style.paddingBottom = DiagnosticsPaddingVerticalPixels;
      _diagnosticsBar.style.paddingLeft = DiagnosticsPaddingHorizontalPixels;
      _diagnosticsBar.style.paddingRight = DiagnosticsPaddingHorizontalPixels;
      ApplyBorderRadius(_diagnosticsBar , CardCornerRadiusPixels);
      ApplyBorder(_diagnosticsBar , DiagnosticsBorderWidthPixels , inactiveBorderColour);

      _diagnosticsBar.Add(BuildDiagnosticColumn(SimulationTickCaptionText , out _simulationTickLabel));
      _diagnosticsBar.Add(BuildDiagnosticColumn(SimulatedRttCaptionText , out _simulatedRttLabel));
      _diagnosticsBar.Add(BuildDiagnosticColumn(RollbackCountCaptionText , out _rollbackCountLabel));

      _lobbyButton = CreateActionButton(LobbyButtonText , MutedButtonColour , primaryTextColour , InvokeReturnToLobbyClick);
      _diagnosticsBar.Add(_lobbyButton);
      return _diagnosticsBar;
    }

    private VisualElement BuildDiagnosticColumn(string caption , out Label valueLabel)
    {
      VisualElement column = new() { pickingMode = PickingMode.Ignore };
      column.style.flexDirection = FlexDirection.Column;
      column.style.alignItems = Align.Center;

      Label captionLabel = CreateLabel(caption , DiagnosticsCaptionFontSize , mutedTextColour , FontStyle.Bold);
      valueLabel = CreateLabel(string.Empty , DiagnosticsValueFontSize , diagnosticsValueColour , FontStyle.Bold);

      column.Add(captionLabel);
      column.Add(valueLabel);
      return column;
    }

    private VisualElement BuildMatchResultsOverlay()
    {
      _resultsOverlay = new() { name = ResultsOverlayName , pickingMode = PickingMode.Position };
      _resultsOverlay.style.position = Position.Absolute;
      _resultsOverlay.style.left = ZeroPixels;
      _resultsOverlay.style.right = ZeroPixels;
      _resultsOverlay.style.top = ZeroPixels;
      _resultsOverlay.style.bottom = ZeroPixels;
      _resultsOverlay.style.alignItems = Align.Center;
      _resultsOverlay.style.justifyContent = Justify.Center;
      _resultsOverlay.style.backgroundColor = new StyleColor(OverlayBackdropColour);
      _resultsOverlay.style.display = DisplayStyle.None;

      VisualElement card = new();
      card.style.width = Length.Percent(ResultsCardMaxWidthPercent);
      card.style.maxWidth = ResultsCardWidthPixels;
      card.style.flexDirection = FlexDirection.Column;
      card.style.alignItems = Align.Stretch;
      card.style.backgroundColor = new StyleColor(cardBackgroundColour);
      card.style.paddingTop = ResultsCardPaddingPixels;
      card.style.paddingBottom = ResultsCardPaddingPixels;
      card.style.paddingLeft = ResultsCardPaddingPixels;
      card.style.paddingRight = ResultsCardPaddingPixels;
      ApplyBorderRadius(card , CardCornerRadiusPixels);
      ApplyBorder(card , CardBorderWidthPixels , diagnosticsValueColour);

      _resultsHeadlineLabel = CreateLabel(string.Empty , ResultsHeadlineFontSize , primaryTextColour , FontStyle.Bold);
      _resultsHeadlineLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
      _resultsHeadlineLabel.style.marginBottom = ResultsCardPaddingPixels;
      card.Add(_resultsHeadlineLabel);

      _resultsRows = new VisualElement[ProximityGameState.MaxPlayerCount];
      _resultsRowNameLabels = new Label[ProximityGameState.MaxPlayerCount];
      _resultsRowScoreLabels = new Label[ProximityGameState.MaxPlayerCount];

      for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++)
      {
        byte playerId = (byte)(i + IndexOffset);
        VisualElement row = new() { pickingMode = PickingMode.Ignore };
        row.style.flexDirection = FlexDirection.Row;
        row.style.justifyContent = Justify.SpaceBetween;
        row.style.alignItems = Align.Center;
        row.style.marginBottom = ResultsRowGapPixels;

        Label nameLabel = CreateLabel(DefaultPlayerTitles[i] , ResultsRowFontSize , GetPlayerAccentColour(playerId) , FontStyle.Bold);
        Label scoreLabel = CreateLabel(string.Empty , ResultsRowFontSize , primaryTextColour , FontStyle.Bold);

        row.Add(nameLabel);
        row.Add(scoreLabel);
        card.Add(row);

        _resultsRows[i] = row;
        _resultsRowNameLabels[i] = nameLabel;
        _resultsRowScoreLabels[i] = scoreLabel;
      }

      VisualElement buttonRow = new();
      buttonRow.style.flexDirection = FlexDirection.Row;
      buttonRow.style.flexWrap = Wrap.Wrap;
      buttonRow.style.justifyContent = Justify.SpaceBetween;
      buttonRow.style.columnGap = BarGapPixels;
      buttonRow.style.rowGap = BarGapPixels;
      buttonRow.style.marginTop = ResultsCardPaddingPixels;

      _rematchButton = CreateActionButton(RematchButtonText , SuccessColour , DarkTextColour , InvokeRematchClick);
      _rematchButton.style.flexGrow = 1f;

      _returnToLobbyButton = CreateActionButton(ReturnToLobbyButtonText , MutedButtonColour , primaryTextColour , InvokeReturnToLobbyClick);
      _returnToLobbyButton.style.flexGrow = 1f;

      buttonRow.Add(_rematchButton);
      buttonRow.Add(_returnToLobbyButton);
      card.Add(buttonRow);

      _resultsOverlay.Add(card);
      return _resultsOverlay;
    }

    private void ApplyScoreboardPlayerCount(byte effectivePlayerCount)
    {
      if(_lastRenderedPlayerCount == effectivePlayerCount) { return; }

      _leftPlayersGroup.Clear();
      _rightPlayersGroup.Clear();

      if(effectivePlayerCount <= TwoPlayersCount)
      {
        _leftPlayersGroup.Add(_playerCards[Player1Index]);
        _rightPlayersGroup.Add(_playerCards[Player2Index]);
      }
      else
      {
        _leftPlayersGroup.Add(_playerCards[Player1Index]);
        _leftPlayersGroup.Add(_playerCards[Player2Index]);
        _rightPlayersGroup.Add(_playerCards[TwoPlayersCount]);
        if(effectivePlayerCount >= FourPlayersCount) { _rightPlayersGroup.Add(_playerCards[ThreePlayersCount]); }
      }

      for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++)
      {
        bool visible = i < effectivePlayerCount;
        _playerCards[i].style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
      }

      _lastRenderedPlayerCount = effectivePlayerCount;
    }

    private void ApplySeatTitles()
    {
      for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++)
      {
        byte seatId = (byte)(i + IndexOffset);
        bool isAi = SeatMaskUtility.IsSeatSet(_aiSeatMask , seatId);
        bool isLocal = _localSeatId == seatId;
        string customName = _seatDisplayNames[i];
        bool hasCustomName = !isAi && !string.IsNullOrEmpty(customName);

        string title;
        string turnLabel;
        string winnerHeadline;

        if(isAi)
        {
          title = AiPlayerTitles[i];
          turnLabel = TurnIndicatorLabels[i];
          winnerHeadline = WinnerHeadlines[i];
        }
        else if(hasCustomName)
        {
          title = isLocal ? $"{customName} (YOU)" : customName;
          string upperName = customName.ToUpperInvariant();
          turnLabel = $"{upperName} TURN";
          winnerHeadline = $"{upperName} WINS!";
        }
        else
        {
          title = isLocal ? LocalPlayerTitles[i] : DefaultPlayerTitles[i];
          turnLabel = TurnIndicatorLabels[i];
          winnerHeadline = WinnerHeadlines[i];
        }

        _resolvedTurnLabels[i] = turnLabel;
        _resolvedWinnerHeadlines[i] = winnerHeadline;

        if(_titleLabels != null) { _titleLabels[i].text = title; }

        if(_resultsRowNameLabels != null) { _resultsRowNameLabels[i].text = title; }
      }

      if(_isHudInitialised && _hasRenderedInitialState) { ApplyActiveTurnAndNextTile(_lastRenderedState.ActivePlayerId , _lastRenderedState.NextTileValue , _lastRenderedState.MatchPhase , _lastRenderedState.EffectivePlayerCount); }
    }

    private void ApplyLifecycleBanner()
    {
      if(_statusBanner == null || _statusBannerLabel == null) { return; }

      string bannerText;
      Color accentColour;

      switch(_lifecycleState)
      {
        case SessionLifecycleState.Paused :
          bannerText = BannerPausedText;
          accentColour = BannerAmberColour;
        break;
        case SessionLifecycleState.Reconnecting :
          bannerText = BannerReconnectingText;
          accentColour = BannerAmberColour;
        break;
        case SessionLifecycleState.ReclaimingSeat :
          bannerText = BannerReclaimingText;
          accentColour = diagnosticsValueColour;
        break;
        case SessionLifecycleState.AwaitingResync :
          bannerText = BannerAwaitingResyncText;
          accentColour = diagnosticsValueColour;
        break;
        case SessionLifecycleState.Failed :
          bannerText = BannerFailedText;
          accentColour = BannerErrorColour;
        break;
        default :
          _statusBanner.style.display = DisplayStyle.None;
          _statusBannerLabel.text = string.Empty;
          return;
      }

      _statusBannerLabel.text = bannerText;
      _statusBannerLabel.style.color = new StyleColor(accentColour);
      ApplyBorderColour(_statusBanner , accentColour);
      _statusBanner.style.display = DisplayStyle.Flex;
    }

    private void ApplyRematchButtonState()
    {
      if(_rematchButton == null) { return; }

      _rematchButton.SetEnabled(_isRematchAvailable);
      _rematchButton.style.display = _isRematchAvailable ? DisplayStyle.Flex : DisplayStyle.None;
    }

    private void ApplyActiveTurnAndNextTile(byte activePlayerId , byte nextTileValue , MatchPhase matchPhase , byte effectivePlayerCount)
    {
      int activeIndex = TryGetPlayerIndex(activePlayerId , out int resolvedIndex) ? resolvedIndex : Player1Index;
      byte resolvedPlayerId = (byte)(activeIndex + IndexOffset);
      Color activeBackground = GetPlayerAccentColour(resolvedPlayerId);
      Color activeText = GetPlayerBadgeTextColour(resolvedPlayerId);

      _nextTilePreviewLabel.style.backgroundColor = new StyleColor(activeBackground);
      _nextTilePreviewLabel.style.color = new StyleColor(activeText);
      _nextTilePreviewLabel.text = TileValueTextCache.GetLabel(nextTileValue);

      string turnLabel = _resolvedTurnLabels[activeIndex] ?? TurnIndicatorLabels[activeIndex];
      _turnIndicatorLabel.text = matchPhase == MatchPhase.Completed ? MatchCompleteTurnText : turnLabel;
      _turnIndicatorLabel.style.color = new StyleColor(matchPhase == MatchPhase.Completed ? diagnosticsValueColour : activeBackground);

      for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++)
      {
        bool isActiveCard = matchPhase != MatchPhase.Completed && i < effectivePlayerCount && i == activeIndex;
        ApplyBorderColour(_playerCards[i] , isActiveCard ? GetPlayerAccentColour((byte)(i + IndexOffset)) : inactiveBorderColour);
      }
    }

    private void ApplyMatchResults(in ProximityGameState state , byte effectivePlayerCount)
    {
      ushort highestScore = ZeroNumericValue;
      int winnerIndex = Player1Index;
      int winnerCount = ZeroNumericValue;

      for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++)
      {
        bool isSeatActive = i < effectivePlayerCount;
        _resultsRows[i].style.display = isSeatActive ? DisplayStyle.Flex : DisplayStyle.None;
        if(!isSeatActive) { continue; }

        ushort seatScore = state.Scores[i];
        _resultsRowScoreLabels[i].text = HudNumberTextCache.GetIntegerLabel(seatScore);

        if(winnerCount == ZeroNumericValue || seatScore > highestScore)
        {
          highestScore = seatScore;
          winnerIndex = i;
          winnerCount = IndexOffset;
        }
        else if(seatScore == highestScore) { winnerCount += IndexOffset; }
      }

      if(winnerCount == IndexOffset)
      {
        _resultsHeadlineLabel.text = _resolvedWinnerHeadlines[winnerIndex] ?? WinnerHeadlines[winnerIndex];
        _resultsHeadlineLabel.style.color = new StyleColor(GetPlayerAccentColour((byte)(winnerIndex + IndexOffset)));
      }
      else
      {
        _resultsHeadlineLabel.text = DrawHeadlineText;
        _resultsHeadlineLabel.style.color = new StyleColor(diagnosticsValueColour);
      }

      ApplyRematchButtonState();
      _resultsOverlay.style.display = DisplayStyle.Flex;
    }

    private void WarmUpLabels()
    {
      string warmUpInt = HudNumberTextCache.GetIntegerLabel(WarmUpNumericValue);
      string zeroInt = HudNumberTextCache.GetIntegerLabel(ZeroNumericValue);

      for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++)
      {
        WarmUpLabel(_scoreLabels[i] , warmUpInt , zeroInt);
        WarmUpLabel(_buffsLabels[i] , warmUpInt , zeroInt);
        WarmUpLabel(_capturesLabels[i] , warmUpInt , zeroInt);
        WarmUpLabel(_lossesLabels[i] , warmUpInt , zeroInt);
        WarmUpLabel(_resultsRowScoreLabels[i] , warmUpInt , zeroInt);
      }

      WarmUpLabel(_resultsHeadlineLabel , DrawHeadlineText , string.Empty);
      WarmUpLabel(_simulationTickLabel , warmUpInt , zeroInt);
      WarmUpLabel(_rollbackCountLabel , warmUpInt , zeroInt);
      WarmUpLabel(_simulatedRttLabel , HudNumberTextCache.GetMillisecondsLabel(WarmUpRttMs) , HudNumberTextCache.GetMillisecondsLabel(ZeroRttMs));

      ApplyActiveTurnAndNextTile(ProximityGameState.Player2Id , WarmUpTileValue , default , TwoPlayersCount);
      ApplyActiveTurnAndNextTile(ProximityGameState.Player1Id , ProximityGameState.EmptyOwner , default , TwoPlayersCount);
    }

    private Color GetPlayerAccentColour(byte playerId)
    {
      switch(playerId)
      {
        case ProximityGameState.Player2Id : return player2Colour;
        case ProximityGameState.Player3Id : return player3Colour;
        case ProximityGameState.Player4Id : return player4Colour;
        default : return player1Colour;
      }
    }

    private Color GetPlayerBadgeTextColour(byte playerId)
    {
      switch(playerId)
      {
        case ProximityGameState.Player2Id : return player2TextColour;
        case ProximityGameState.Player3Id : return player3TextColour;
        case ProximityGameState.Player4Id : return player4TextColour;
        default : return player1TextColour;
      }
    }

    private static bool TryGetPlayerIndex(byte playerId , out int index)
    {
      if(playerId < ProximityGameState.Player1Id || playerId > ProximityGameState.MaxPlayerCount)
      {
        index = StartIndex;
        return false;
      }

      index = playerId - IndexOffset;
      return true;
    }

    private static void WarmUpLabel(Label label , string warmUpText , string initialText)
    {
      label.text = warmUpText;
      label.text = initialText;
    }

    private static Button CreateActionButton(string text , Color backgroundColour , Color textColour , Action onClick)
    {
      Button button = new(onClick) { text = text , focusable = false };
      button.style.height = ActionButtonHeightPixels;
      button.style.paddingLeft = ActionButtonPaddingHorizontalPixels;
      button.style.paddingRight = ActionButtonPaddingHorizontalPixels;
      button.style.fontSize = ActionButtonFontSize;
      button.style.unityFontStyleAndWeight = FontStyle.Bold;
      button.style.backgroundColor = new StyleColor(backgroundColour);
      button.style.color = new StyleColor(textColour);
      ApplyBorderRadius(button , ActionButtonRadiusPixels);
      return button;
    }

    private static Label CreateLabel(string text , float fontSize , Color colour , FontStyle fontStyle)
    {
      Label label = new(text) { pickingMode = PickingMode.Ignore };
      label.style.fontSize = fontSize;
      label.style.color = new StyleColor(colour);
      label.style.unityFontStyleAndWeight = fontStyle;
      label.style.marginLeft = ZeroPixels;
      label.style.marginRight = ZeroPixels;
      label.style.marginTop = ZeroPixels;
      label.style.marginBottom = ZeroPixels;
      label.style.paddingLeft = ZeroPixels;
      label.style.paddingRight = ZeroPixels;
      label.style.paddingTop = ZeroPixels;
      label.style.paddingBottom = ZeroPixels;
      return label;
    }

    private static void ApplyBorderRadius(VisualElement element , float radius)
    {
      element.style.borderTopLeftRadius = radius;
      element.style.borderTopRightRadius = radius;
      element.style.borderBottomLeftRadius = radius;
      element.style.borderBottomRightRadius = radius;
    }

    private static void ApplyBorder(VisualElement element , float width , Color colour)
    {
      element.style.borderLeftWidth = width;
      element.style.borderRightWidth = width;
      element.style.borderTopWidth = width;
      element.style.borderBottomWidth = width;
      ApplyBorderColour(element , colour);
    }

    private static void ApplyBorderColour(VisualElement element , Color colour)
    {
      StyleColor styleColour = new(colour);
      element.style.borderLeftColor = styleColour;
      element.style.borderRightColor = styleColour;
      element.style.borderTopColor = styleColour;
      element.style.borderBottomColor = styleColour;
    }
  }
}