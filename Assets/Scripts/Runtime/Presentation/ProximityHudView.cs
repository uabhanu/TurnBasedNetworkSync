namespace Runtime.Presentation
{
  using State;
  using UnityEngine;
  using UnityEngine.UIElements;

  public sealed class ProximityHudView : MonoBehaviour , IProximityHudView
  {
    private const int UninitialisedUIVersion = -1;
    private const int WarmUpNumericValue = 1;
    private const int ZeroNumericValue = 0;
    private const ushort WarmUpRttMs = 1;
    private const ushort ZeroRttMs = 0;
    private const byte WarmUpTileValue = 1;

    private const float FullPercent = 100f;
    private const float ZeroPixels = 0f;
    private const float HudVerticalPaddingPixels = 22f;
    private const float HudHorizontalPaddingPixels = 24f;
    private const float BarWidthPixels = 972f;
    private const float PlayerCardWidthPixels = 390f;
    private const float NextTileCardWidthPixels = 148f;
    private const float CardPaddingVerticalPixels = 10f;
    private const float CardPaddingHorizontalPixels = 16f;
    private const float CardCornerRadiusPixels = 8f;
    private const float CardBorderWidthPixels = 2f;
    private const float CardHeaderMarginBottomPixels = 8f;
    private const float PlayerTitleFontSize = 18f;
    private const float PlayerScoreFontSize = 28f;
    private const float StatCaptionFontSize = 11f;
    private const float StatValueFontSize = 17f;
    private const float NextTileCaptionFontSize = 12f;
    private const float NextTileBadgeSizePixels = 54f;
    private const float NextTileBadgeRadiusPixels = 6f;
    private const float NextTileBadgeFontSize = 24f;
    private const float NextTileBadgeMarginVerticalPixels = 4f;
    private const float TurnIndicatorFontSize = 12f;
    private const float DiagnosticsPaddingVerticalPixels = 10f;
    private const float DiagnosticsPaddingHorizontalPixels = 24f;
    private const float DiagnosticsBorderWidthPixels = 1f;
    private const float DiagnosticsCaptionFontSize = 11f;
    private const float DiagnosticsValueFontSize = 18f;

    private const byte FullChannel = 255;
    private const byte CardAlpha = 240;
    private const byte CardRed = 14;
    private const byte CardGreen = 19;
    private const byte CardBlue = 30;
    private const byte InactiveBorderRed = 42;
    private const byte InactiveBorderGreen = 54;
    private const byte InactiveBorderBlue = 76;
    private const byte MutedTextRed = 152;
    private const byte MutedTextGreen = 166;
    private const byte MutedTextBlue = 192;
    private const byte DiagnosticsValueRed = 116;
    private const byte DiagnosticsValueGreen = 232;
    private const byte DiagnosticsValueBlue = 255;
    private const byte Player1Red = 229;
    private const byte Player1Green = 57;
    private const byte Player1Blue = 53;
    private const byte Player1TextRed = 255;
    private const byte Player1TextGreen = 235;
    private const byte Player1TextBlue = 59;
    private const byte Player2Red = 30;
    private const byte Player2Green = 136;
    private const byte Player2Blue = 229;

    private const string HudRootName = "proximity-hud-root";
    private const string ScoreboardBarName = "proximity-scoreboard-bar";
    private const string DiagnosticsBarName = "proximity-diagnostics-bar";
    private const string Player1TitleText = "PLAYER 1";
    private const string Player2TitleText = "PLAYER 2";
    private const string BuffUpsCaptionText = "BUFF UPS";
    private const string CapturesCaptionText = "CAPTURES";
    private const string LossesCaptionText = "LOSSES";
    private const string NextTileCaptionText = "NEXT TILE";
    private const string Player1TurnText = "P1 TURN";
    private const string Player2TurnText = "P2 TURN";
    private const string SimulationTickCaptionText = "SIMULATION TICK";
    private const string SimulatedRttCaptionText = "SIMULATED RTT";
    private const string RollbackCountCaptionText = "ROLLBACK COUNT";
    
    private bool _hasReceivedState;
    private bool _hasReceivedDiagnostics;
    private bool _hasRenderedInitialState;
    private bool _hasRenderedInitialDiagnostics;
    private bool _isHudInitialised;
    
    private int _uiVersion = UninitialisedUIVersion;
    
    private ProximityHudPresenter _presenter;
    private VisualElement _player1Card;
    private VisualElement _player2Card;
    private Label _p1ScoreLabel;
    private Label _p1BuffsLabel;
    private Label _p1CapturesLabel;
    private Label _p1LossesLabel;
    private Label _p2ScoreLabel;
    private Label _p2BuffsLabel;
    private Label _p2CapturesLabel;
    private Label _p2LossesLabel;
    private Label _nextTilePreviewLabel;
    private Label _turnIndicatorLabel;
    private Label _simulationTickLabel;
    private Label _simulatedRttLabel;
    private Label _rollbackCountLabel;

    private NetworkDiagnosticsSnapshot _lastRenderedDiagnostics;
    private ProximityGameState _lastRenderedState;

    [Header("UI Toolkit Renderer")]
    [SerializeField] private PanelRenderer _panelRenderer;

    [Header("SOAP Event Channels")]
    [SerializeField] private ScriptableEventProximityGameState _stateUpdatedEvent;
    [SerializeField] private ScriptableEventNetworkDiagnosticsSnapshot _diagnosticsUpdatedEvent;

    [Header("HUD Palette")]
    [SerializeField] private Color _cardBackgroundColour = new Color32(CardRed , CardGreen , CardBlue , CardAlpha);
    [SerializeField] private Color _inactiveBorderColour = new Color32(InactiveBorderRed , InactiveBorderGreen , InactiveBorderBlue , FullChannel);
    [SerializeField] private Color _mutedTextColour = new Color32(MutedTextRed , MutedTextGreen , MutedTextBlue , FullChannel);
    [SerializeField] private Color _primaryTextColour = new Color32(FullChannel , FullChannel , FullChannel , FullChannel);
    [SerializeField] private Color _diagnosticsValueColour = new Color32(DiagnosticsValueRed , DiagnosticsValueGreen , DiagnosticsValueBlue , FullChannel);
    [SerializeField] private Color _player1Colour = new Color32(Player1Red , Player1Green , Player1Blue , FullChannel);
    [SerializeField] private Color _player1TextColour = new Color32(Player1TextRed , Player1TextGreen , Player1TextBlue , FullChannel);
    [SerializeField] private Color _player2Colour = new Color32(Player2Red , Player2Green , Player2Blue , FullChannel);
    [SerializeField] private Color _player2TextColour = new Color32(FullChannel , FullChannel , FullChannel , FullChannel);
    
    public ScriptableEventProximityGameState StateUpdatedEvent{get => _stateUpdatedEvent; set => _stateUpdatedEvent = value;}
    public ScriptableEventNetworkDiagnosticsSnapshot DiagnosticsUpdatedEvent{get => _diagnosticsUpdatedEvent; set => _diagnosticsUpdatedEvent = value;}
    public string DisplayedP1ScoreText => _p1ScoreLabel != null ? _p1ScoreLabel.text : string.Empty;
    public string DisplayedP1BuffsText => _p1BuffsLabel != null ? _p1BuffsLabel.text : string.Empty;
    public string DisplayedP1CapturesText => _p1CapturesLabel != null ? _p1CapturesLabel.text : string.Empty;
    public string DisplayedP1LossesText => _p1LossesLabel != null ? _p1LossesLabel.text : string.Empty;
    public string DisplayedP2ScoreText => _p2ScoreLabel != null ? _p2ScoreLabel.text : string.Empty;
    public string DisplayedP2BuffsText => _p2BuffsLabel != null ? _p2BuffsLabel.text : string.Empty;
    public string DisplayedP2CapturesText => _p2CapturesLabel != null ? _p2CapturesLabel.text : string.Empty;
    public string DisplayedP2LossesText => _p2LossesLabel != null ? _p2LossesLabel.text : string.Empty;
    public string DisplayedNextTileText => _nextTilePreviewLabel != null ? _nextTilePreviewLabel.text : string.Empty;
    public string DisplayedTurnText => _turnIndicatorLabel != null ? _turnIndicatorLabel.text : string.Empty;
    public string DisplayedSimulationTickText => _simulationTickLabel != null ? _simulationTickLabel.text : string.Empty;
    public string DisplayedSimulatedRttText => _simulatedRttLabel != null ? _simulatedRttLabel.text : string.Empty;
    public string DisplayedRollbackCountText => _rollbackCountLabel != null ? _rollbackCountLabel.text : string.Empty;

    private void Awake()
    {
      if(_panelRenderer == null) { _panelRenderer = GetComponent<PanelRenderer>(); }

      if(_panelRenderer != null) { _panelRenderer.RegisterUIReloadCallback(HandleUIReload); }
    }

    private void OnEnable() { BindPresenter(); }

    private void OnDisable() { UnbindPresenter(); }

    private void OnDestroy()
    {
      if(_panelRenderer != null) { _panelRenderer.UnregisterUIReloadCallback(HandleUIReload); }

      UnbindPresenter();
    }

    public void BindPresenter()
    {
      UnbindPresenter();

      if(_stateUpdatedEvent == null && _diagnosticsUpdatedEvent == null) { return; }

      _presenter = new ProximityHudPresenter(this , _stateUpdatedEvent , _diagnosticsUpdatedEvent);
      _presenter.Enable();
    }

    public void UnbindPresenter()
    {
      _presenter?.Dispose();
      _presenter = null;
    }

    public void InitialiseHud(VisualElement rootContainer)
    {
      if(rootContainer == null) { return; }

      rootContainer.Clear();
      rootContainer.pickingMode = PickingMode.Ignore;

      var hudRoot = new VisualElement { name = HudRootName , pickingMode = PickingMode.Ignore };
      hudRoot.style.position = Position.Absolute;
      hudRoot.style.left = ZeroPixels;
      hudRoot.style.right = ZeroPixels;
      hudRoot.style.top = ZeroPixels;
      hudRoot.style.bottom = ZeroPixels;
      hudRoot.style.width = Length.Percent(FullPercent);
      hudRoot.style.height = Length.Percent(FullPercent);
      hudRoot.style.flexDirection = FlexDirection.Column;
      hudRoot.style.justifyContent = Justify.SpaceBetween;
      hudRoot.style.alignItems = Align.Center;
      hudRoot.style.paddingTop = HudVerticalPaddingPixels;
      hudRoot.style.paddingBottom = HudVerticalPaddingPixels;
      hudRoot.style.paddingLeft = HudHorizontalPaddingPixels;
      hudRoot.style.paddingRight = HudHorizontalPaddingPixels;

      hudRoot.Add(BuildScoreboardBar());
      hudRoot.Add(BuildDiagnosticsBar());
      rootContainer.Add(hudRoot);

      WarmUpLabels();

      _isHudInitialised = true;
      _hasRenderedInitialState = false;
      _hasRenderedInitialDiagnostics = false;
    }

    public void RenderGameState(in ProximityGameState state)
    {
      _hasReceivedState = true;

      if(!_isHudInitialised)
      {
        _lastRenderedState = state;
        return;
      }

      if(!_hasRenderedInitialState || state.ScoreP1 != _lastRenderedState.ScoreP1) { _p1ScoreLabel.text = HudNumberTextCache.GetIntegerLabel(state.ScoreP1); }

      if(!_hasRenderedInitialState || state.BuffUpsP1 != _lastRenderedState.BuffUpsP1) { _p1BuffsLabel.text = HudNumberTextCache.GetIntegerLabel(state.BuffUpsP1); }

      if(!_hasRenderedInitialState || state.CapturesP1 != _lastRenderedState.CapturesP1) { _p1CapturesLabel.text = HudNumberTextCache.GetIntegerLabel(state.CapturesP1); }

      if(!_hasRenderedInitialState || state.LossesP1 != _lastRenderedState.LossesP1) { _p1LossesLabel.text = HudNumberTextCache.GetIntegerLabel(state.LossesP1); }

      if(!_hasRenderedInitialState || state.ScoreP2 != _lastRenderedState.ScoreP2) { _p2ScoreLabel.text = HudNumberTextCache.GetIntegerLabel(state.ScoreP2); }

      if(!_hasRenderedInitialState || state.BuffUpsP2 != _lastRenderedState.BuffUpsP2) { _p2BuffsLabel.text = HudNumberTextCache.GetIntegerLabel(state.BuffUpsP2); }

      if(!_hasRenderedInitialState || state.CapturesP2 != _lastRenderedState.CapturesP2) { _p2CapturesLabel.text = HudNumberTextCache.GetIntegerLabel(state.CapturesP2); }

      if(!_hasRenderedInitialState || state.LossesP2 != _lastRenderedState.LossesP2) { _p2LossesLabel.text = HudNumberTextCache.GetIntegerLabel(state.LossesP2); }

      if(!_hasRenderedInitialState || state.ActivePlayerId != _lastRenderedState.ActivePlayerId || state.NextTileValue != _lastRenderedState.NextTileValue) { ApplyActiveTurnAndNextTile(state.ActivePlayerId , state.NextTileValue); }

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

    private void HandleUIReload(PanelRenderer panelRenderer , VisualElement rootElement , int version)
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

    private VisualElement BuildScoreboardBar()
    {
      var bar = new VisualElement { name = ScoreboardBarName , pickingMode = PickingMode.Ignore };
      bar.style.width = BarWidthPixels;
      bar.style.flexDirection = FlexDirection.Row;
      bar.style.alignItems = Align.Center;
      bar.style.justifyContent = Justify.SpaceBetween;

      _player1Card = BuildPlayerCard(Player1TitleText , _player1Colour , out _p1ScoreLabel , out _p1BuffsLabel , out _p1CapturesLabel , out _p1LossesLabel);

      var nextTileCard = BuildNextTileCard();

      _player2Card = BuildPlayerCard(Player2TitleText , _player2Colour , out _p2ScoreLabel , out _p2BuffsLabel , out _p2CapturesLabel , out _p2LossesLabel);

      bar.Add(_player1Card);
      bar.Add(nextTileCard);
      bar.Add(_player2Card);
      return bar;
    }

    private VisualElement BuildPlayerCard(string playerTitle , Color accentColour , out Label scoreLabel , out Label buffsLabel , out Label capturesLabel , out Label lossesLabel)
    {
      var card = new VisualElement { pickingMode = PickingMode.Ignore };
      card.style.width = PlayerCardWidthPixels;
      card.style.flexDirection = FlexDirection.Column;
      card.style.backgroundColor = new StyleColor(_cardBackgroundColour);
      card.style.paddingTop = CardPaddingVerticalPixels;
      card.style.paddingBottom = CardPaddingVerticalPixels;
      card.style.paddingLeft = CardPaddingHorizontalPixels;
      card.style.paddingRight = CardPaddingHorizontalPixels;
      ApplyBorderRadius(card , CardCornerRadiusPixels);
      ApplyBorder(card , CardBorderWidthPixels , _inactiveBorderColour);

      var headerRow = new VisualElement { pickingMode = PickingMode.Ignore };
      headerRow.style.flexDirection = FlexDirection.Row;
      headerRow.style.justifyContent = Justify.SpaceBetween;
      headerRow.style.alignItems = Align.Center;
      headerRow.style.marginBottom = CardHeaderMarginBottomPixels;

      var titleLabel = CreateLabel(playerTitle , PlayerTitleFontSize , accentColour , FontStyle.Bold);
      scoreLabel = CreateLabel(string.Empty , PlayerScoreFontSize , _primaryTextColour , FontStyle.Bold);

      headerRow.Add(titleLabel);
      headerRow.Add(scoreLabel);

      var statsRow = new VisualElement { pickingMode = PickingMode.Ignore };
      statsRow.style.flexDirection = FlexDirection.Row;
      statsRow.style.justifyContent = Justify.SpaceBetween;
      statsRow.style.alignItems = Align.Center;

      statsRow.Add(BuildStatColumn(BuffUpsCaptionText , out buffsLabel));
      statsRow.Add(BuildStatColumn(CapturesCaptionText , out capturesLabel));
      statsRow.Add(BuildStatColumn(LossesCaptionText , out lossesLabel));

      card.Add(headerRow);
      card.Add(statsRow);
      return card;
    }

    private VisualElement BuildStatColumn(string caption , out Label valueLabel)
    {
      var column = new VisualElement { pickingMode = PickingMode.Ignore };
      column.style.flexDirection = FlexDirection.Column;
      column.style.alignItems = Align.Center;

      var captionLabel = CreateLabel(caption , StatCaptionFontSize , _mutedTextColour , FontStyle.Bold);
      valueLabel = CreateLabel(string.Empty , StatValueFontSize , _primaryTextColour , FontStyle.Bold);

      column.Add(captionLabel);
      column.Add(valueLabel);
      return column;
    }

    private VisualElement BuildNextTileCard()
    {
      var card = new VisualElement { pickingMode = PickingMode.Ignore };
      card.style.width = NextTileCardWidthPixels;
      card.style.flexDirection = FlexDirection.Column;
      card.style.alignItems = Align.Center;
      card.style.justifyContent = Justify.Center;
      card.style.backgroundColor = new StyleColor(_cardBackgroundColour);
      card.style.paddingTop = CardPaddingVerticalPixels;
      card.style.paddingBottom = CardPaddingVerticalPixels;
      card.style.paddingLeft = CardPaddingHorizontalPixels;
      card.style.paddingRight = CardPaddingHorizontalPixels;
      ApplyBorderRadius(card , CardCornerRadiusPixels);
      ApplyBorder(card , CardBorderWidthPixels , _inactiveBorderColour);

      var captionLabel = CreateLabel(NextTileCaptionText , NextTileCaptionFontSize , _mutedTextColour , FontStyle.Bold);

      _nextTilePreviewLabel = CreateLabel(string.Empty , NextTileBadgeFontSize , _player1TextColour , FontStyle.Bold);
      _nextTilePreviewLabel.style.width = NextTileBadgeSizePixels;
      _nextTilePreviewLabel.style.height = NextTileBadgeSizePixels;
      _nextTilePreviewLabel.style.marginTop = NextTileBadgeMarginVerticalPixels;
      _nextTilePreviewLabel.style.marginBottom = NextTileBadgeMarginVerticalPixels;
      _nextTilePreviewLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
      ApplyBorderRadius(_nextTilePreviewLabel , NextTileBadgeRadiusPixels);

      _turnIndicatorLabel = CreateLabel(string.Empty , TurnIndicatorFontSize , _player1Colour , FontStyle.Bold);

      card.Add(captionLabel);
      card.Add(_nextTilePreviewLabel);
      card.Add(_turnIndicatorLabel);
      return card;
    }

    private VisualElement BuildDiagnosticsBar()
    {
      var bar = new VisualElement { name = DiagnosticsBarName , pickingMode = PickingMode.Ignore };
      bar.style.width = BarWidthPixels;
      bar.style.flexDirection = FlexDirection.Row;
      bar.style.alignItems = Align.Center;
      bar.style.justifyContent = Justify.SpaceAround;
      bar.style.backgroundColor = new StyleColor(_cardBackgroundColour);
      bar.style.paddingTop = DiagnosticsPaddingVerticalPixels;
      bar.style.paddingBottom = DiagnosticsPaddingVerticalPixels;
      bar.style.paddingLeft = DiagnosticsPaddingHorizontalPixels;
      bar.style.paddingRight = DiagnosticsPaddingHorizontalPixels;
      ApplyBorderRadius(bar , CardCornerRadiusPixels);
      ApplyBorder(bar , DiagnosticsBorderWidthPixels , _inactiveBorderColour);

      bar.Add(BuildDiagnosticColumn(SimulationTickCaptionText , out _simulationTickLabel));
      bar.Add(BuildDiagnosticColumn(SimulatedRttCaptionText , out _simulatedRttLabel));
      bar.Add(BuildDiagnosticColumn(RollbackCountCaptionText , out _rollbackCountLabel));
      return bar;
    }

    private VisualElement BuildDiagnosticColumn(string caption , out Label valueLabel)
    {
      var column = new VisualElement { pickingMode = PickingMode.Ignore };
      column.style.flexDirection = FlexDirection.Column;
      column.style.alignItems = Align.Center;

      var captionLabel = CreateLabel(caption , DiagnosticsCaptionFontSize , _mutedTextColour , FontStyle.Bold);
      valueLabel = CreateLabel(string.Empty , DiagnosticsValueFontSize , _diagnosticsValueColour , FontStyle.Bold);

      column.Add(captionLabel);
      column.Add(valueLabel);
      return column;
    }

    private void ApplyActiveTurnAndNextTile(byte activePlayerId , byte nextTileValue)
    {
      bool isPlayer2 = activePlayerId == ProximityGameState.Player2Id;
      Color activeBackground = isPlayer2 ? _player2Colour : _player1Colour;
      Color activeText = isPlayer2 ? _player2TextColour : _player1TextColour;

      _nextTilePreviewLabel.style.backgroundColor = new StyleColor(activeBackground);
      _nextTilePreviewLabel.style.color = new StyleColor(activeText);
      _nextTilePreviewLabel.text = TileValueTextCache.GetLabel(nextTileValue);

      _turnIndicatorLabel.text = isPlayer2 ? Player2TurnText : Player1TurnText;
      _turnIndicatorLabel.style.color = new StyleColor(activeBackground);

      ApplyBorderColour(_player1Card , isPlayer2 ? _inactiveBorderColour : _player1Colour);
      ApplyBorderColour(_player2Card , isPlayer2 ? _player2Colour : _inactiveBorderColour);
    }

    private void WarmUpLabels()
    {
      string warmUpInt = HudNumberTextCache.GetIntegerLabel(WarmUpNumericValue);
      string zeroInt = HudNumberTextCache.GetIntegerLabel(ZeroNumericValue);

      WarmUpLabel(_p1ScoreLabel , warmUpInt , zeroInt);
      WarmUpLabel(_p1BuffsLabel , warmUpInt , zeroInt);
      WarmUpLabel(_p1CapturesLabel , warmUpInt , zeroInt);
      WarmUpLabel(_p1LossesLabel , warmUpInt , zeroInt);
      WarmUpLabel(_p2ScoreLabel , warmUpInt , zeroInt);
      WarmUpLabel(_p2BuffsLabel , warmUpInt , zeroInt);
      WarmUpLabel(_p2CapturesLabel , warmUpInt , zeroInt);
      WarmUpLabel(_p2LossesLabel , warmUpInt , zeroInt);
      WarmUpLabel(_simulationTickLabel , warmUpInt , zeroInt);
      WarmUpLabel(_rollbackCountLabel , warmUpInt , zeroInt);
      WarmUpLabel(_simulatedRttLabel , HudNumberTextCache.GetMillisecondsLabel(WarmUpRttMs) , HudNumberTextCache.GetMillisecondsLabel(ZeroRttMs));

      ApplyActiveTurnAndNextTile(ProximityGameState.Player2Id , WarmUpTileValue);
      ApplyActiveTurnAndNextTile(ProximityGameState.Player1Id , ProximityGameState.EmptyOwner);
    }

    private static void WarmUpLabel(Label label , string warmUpText , string initialText)
    {
      label.text = warmUpText;
      label.text = initialText;
    }

    private static Label CreateLabel(string text , float fontSize , Color colour , FontStyle fontStyle)
    {
      var label = new Label(text) { pickingMode = PickingMode.Ignore };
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
      var styleColour = new StyleColor(colour);
      element.style.borderLeftColor = styleColour;
      element.style.borderRightColor = styleColour;
      element.style.borderTopColor = styleColour;
      element.style.borderBottomColor = styleColour;
    }
  }
}