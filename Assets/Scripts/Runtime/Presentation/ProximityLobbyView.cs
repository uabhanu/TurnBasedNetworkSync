namespace Runtime.Presentation
{
  using Lobby;
  using State;
  using System;
  using UnityEngine;
  using UnityEngine.UIElements;

  public sealed class ProximityLobbyView : MonoBehaviour
  {
    private const byte BackdropAlpha = 248;
    private const byte BackdropBlue = 32;
    private const byte BackdropGreen = 22;
    private const byte BackdropRed = 18;
    private const byte CardAlpha = 245;
    private const byte CardBlue = 30;
    private const byte CardGreen = 19;
    private const byte CardRed = 14;
    private const byte CyanAccentBlue = 255;
    private const byte CyanAccentGreen = 232;
    private const byte CyanAccentRed = 116;
    private const byte DarkTextChannel = 20;
    private const byte ErrorBlue = 92;
    private const byte ErrorGreen = 92;
    private const byte ErrorRed = 244;
    private const byte FullChannel = 255;
    private const byte InactiveBorderBlue = 76;
    private const byte InactiveBorderGreen = 54;
    private const byte InactiveBorderRed = 42;
    private const byte InputBackgroundBlue = 44;
    private const byte InputBackgroundGreen = 30;
    private const byte InputBackgroundRed = 22;
    private const byte MutedButtonBlue = 54;
    private const byte MutedButtonGreen = 38;
    private const byte MutedButtonRed = 28;
    private const byte MutedTextBlue = 192;
    private const byte MutedTextGreen = 166;
    private const byte MutedTextRed = 152;
    private const byte Player1Blue = 53;
    private const byte Player1Green = 57;
    private const byte Player1Red = 229;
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

    private const float BorderWidthPixels = 2f;
    private const float ButtonHeightPixels = 36f;
    private const float ButtonHorizontalPaddingPixels = 14f;
    private const float ButtonRadiusPixels = 6f;
    private const float CardPaddingPixels = 16f;
    private const float CardRadiusPixels = 10f;
    private const float CompactButtonHeightPixels = 42f;
    private const float CompactCardPaddingPixels = 12f;
    private const float CompactOuterMarginPixels = 8f;
    private const float CompactTitleFontSize = 20f;
    private const float ControlFontSize = 13f;
    private const float DesktopOuterMarginPixels = 16f;
    private const float FullPercent = 100f;
    private const float GapMediumPixels = 12f;
    private const float GapSmallPixels = 8f;
    private const float HeadingFontSize = 13f;
    private const float InputHorizontalPaddingPixels = 10f;
    private const float InputMinWidthPixels = 160f;
    private const float PanelWidthPixels = 780f;
    private const float PrimaryButtonHeightPixels = 44f;
    private const float PrimaryFontSize = 15f;
    private const float SeatCardHeightPixels = 58f;
    private const float SeatCardMinWidthPixels = 128f;
    private const float SmallButtonWidthPixels = 36f;
    private const float StatusFontSize = 13f;
    private const float ThinBorderWidthPixels = 1f;
    private const float TitleFontSize = 26f;
    private const float ZeroPixels = 0f;

    private const int MaxJoinInputLength = 128;
    private const int SeedTicksShift = 32;
    private const int StartIndex = 0;
    private const int UninitialisedUIVersion = -1;
    private const byte FourPlayers = 4;
    private const byte ThreePlayers = 3;
    private const byte TwoPlayers = 2;

    private const string CreateRoomButtonText = "CREATE ROOM";
    private const string DisplayNameCaptionText = "DISPLAY NAME";
    private const string DisplayNamePlaceholderText = "ENTER PLAYER NAME (OPTIONAL)";
    private const string InviteCopiedStatusText = "Invite link copied to clipboard.";
    private const string JoinCodePlaceholderText = "ENTER ROOM CODE OR INVITE LINK";
    private const string JoinRoomButtonText = "JOIN ROOM";
    private const string LobbyRootName = "proximity-lobby-root";
    private const string SeatBadgeAi = "AI BOT";
    private const string SeatBadgeEmpty = "OPEN";
    private const string SeatBadgeHuman = "HUMAN";
    private const string SeatBadgeReady = "READY";
    private const string TextInputElementName = "unity-text-input";
    private const string TitleText = "PROXIMITY — MATCH SETUP";

    private static readonly Color BackdropColour = new Color32(BackdropRed , BackdropGreen , BackdropBlue , BackdropAlpha);
    private static readonly Color CardColour = new Color32(CardRed , CardGreen , CardBlue , CardAlpha);
    private static readonly Color CyanAccentColour = new Color32(CyanAccentRed , CyanAccentGreen , CyanAccentBlue , FullChannel);
    private static readonly Color DarkTextColour = new Color32(DarkTextChannel , DarkTextChannel , DarkTextChannel , FullChannel);
    private static readonly Color ErrorColour = new Color32(ErrorRed , ErrorGreen , ErrorBlue , FullChannel);
    private static readonly Color InactiveBorderColour = new Color32(InactiveBorderRed , InactiveBorderGreen , InactiveBorderBlue , FullChannel);
    private static readonly Color InputBackgroundColour = new Color32(InputBackgroundRed , InputBackgroundGreen , InputBackgroundBlue , FullChannel);
    private static readonly Color MutedButtonColour = new Color32(MutedButtonRed , MutedButtonGreen , MutedButtonBlue , FullChannel);
    private static readonly Color MutedTextColour = new Color32(MutedTextRed , MutedTextGreen , MutedTextBlue , FullChannel);
    private static readonly Color PrimaryTextColour = new Color32(FullChannel , FullChannel , FullChannel , FullChannel);
    private static readonly Color SuccessColour = new Color32(SuccessRed , SuccessGreen , SuccessBlue , FullChannel);

    private Button[] _actionButtons;
    private Button _aiFillToggleButton;
    private SafeAreaInsets _appliedSafeAreaInsets;
    private LobbySetupController _controller;
    private Button _copyInviteButton;
    private Button _createRoomButton;
    private TextField _displayNameField;
    private Button _fourPlayersButton;
    private VisualElement _holeBoundsRow;
    private Button _holesToggleButton;
    private Label _inviteLinkLabel;
    private bool _isCompactLayout;
    private bool _isVisible = true;
    private TextField _joinCodeField;
    private Button _joinRoomButton;
    private Rect _lastSafeArea;
    private int _lastScreenHeight;
    private int _lastScreenWidth;
    private Button _leaveRoomButton;
    private VisualElement _lobbyPanel;
    private VisualElement _lobbyRoot;
    private Button _maxHolesMinusButton;
    private Button _maxHolesPlusButton;
    private Label _maxHolesValueLabel;
    private Button _minHolesMinusButton;
    private Button _minHolesPlusButton;
    private Label _minHolesValueLabel;
    private Button _onlineModeButton;
    private VisualElement _onlineSection;
    private Button _randomTurnsToggleButton;
    private Button _readyToggleButton;
    private Label _roomCodeLabel;
    private VisualElement[] _seatCards;
    private Label[] _seatRoleLabels;
    private Label[] _seatTitleLabels;
    private Button _singlePlayerModeButton;
    private Button _startMatchButton;
    private Label _statusLabel;
    private Button _threePlayersButton;
    private Label _titleLabel;
    private Button _twoPlayersButton;
    private int _uiVersion = UninitialisedUIVersion;

    [Header("UI Toolkit Renderer")]
    [SerializeField] private PanelRenderer panelRenderer;

    [Header("Online Endpoints")]
    [SerializeField] private string relayBaseUrl = LobbySetupController.DefaultRelayBaseUrl;
    [SerializeField] private string inviteBaseUrl = LobbySetupController.DefaultInviteBaseUrl;

    [Header("Player Profile")]
    [SerializeField] private bool persistDisplayName = true;

    public LobbySetupController Controller
    {
      get
      {
        EnsureController();
        return _controller;
      }
    }

    public bool IsVisible => _isVisible;
    public string DisplayedStatusText => _statusLabel != null ? _statusLabel.text : string.Empty;
    public string DisplayedRoomCodeText => _roomCodeLabel != null ? _roomCodeLabel.text : string.Empty;
    public string DisplayedInviteLinkText => _inviteLinkLabel != null ? _inviteLinkLabel.text : string.Empty;
    public string DisplayedJoinInputText => _joinCodeField != null ? _joinCodeField.value : string.Empty;
    public string DisplayedDisplayNameText => _displayNameField != null ? _displayNameField.value : string.Empty;
    public string DisplayedStartButtonText => _startMatchButton != null ? _startMatchButton.text : string.Empty;
    public bool IsStartButtonEnabled => _startMatchButton != null && _startMatchButton.enabledSelf;
    public bool IsJoinButtonEnabled => _joinRoomButton != null && _joinRoomButton.enabledSelf;
    public bool IsCopyInviteButtonVisible => _copyInviteButton != null && _copyInviteButton.style.display != DisplayStyle.None;
    public bool IsCopyInviteButtonEnabled => _copyInviteButton != null && _copyInviteButton.enabledSelf;
    public bool IsOnlineSectionVisible => _onlineSection != null && _onlineSection.style.display == DisplayStyle.Flex;
    public bool IsCompactLayout => _isCompactLayout;
    public SafeAreaInsets AppliedSafeAreaInsets => _appliedSafeAreaInsets;
    public bool IsJoinInputAutoCorrectionEnabled => _joinCodeField != null && _joinCodeField.autoCorrection;
    public TouchScreenKeyboardType JoinInputKeyboardType => _joinCodeField != null ? _joinCodeField.keyboardType : TouchScreenKeyboardType.Default;

    private void Awake()
    {
      EnsureController();

      if(panelRenderer == null) { panelRenderer = GetComponent<PanelRenderer>(); }

      if(panelRenderer != null) { panelRenderer.RegisterUIReloadCallback(HandleUIReload); }
    }

    private void Start()
    {
      EnsureController();

      if(persistDisplayName && string.IsNullOrEmpty(_controller.LocalDisplayName))
      {
        string savedName = PlayerDisplayNameUtility.LoadSavedDisplayName();
        if(!string.IsNullOrEmpty(savedName))
        {
          _controller.SetLocalDisplayName(savedName);
          if(_displayNameField != null) { _displayNameField.SetValueWithoutNotify(savedName); }
        }
      }

      if(!string.IsNullOrWhiteSpace(Application.absoluteURL)) { _controller.TryApplyLaunchInviteUrl(Application.absoluteURL , autoJoinIfBound : _controller.LobbyClient != null); }
    }

    private void Update()
    {
      _controller?.Poll();

      if(_lobbyRoot != null && HasScreenViewportChanged()) { RefreshViewportLayoutFromElement(); }
    }

    private void OnDestroy()
    {
      if(panelRenderer != null) { panelRenderer.UnregisterUIReloadCallback(HandleUIReload); }

      ReleaseLobbyRoot();

      if(_controller != null) { _controller.OnStateChanged -= RefreshView; }
    }

    public void BindController(LobbySetupController controller)
    {
      if(_controller != null) { _controller.OnStateChanged -= RefreshView; }

      _controller = controller ?? new(null , relayBaseUrl , inviteBaseUrl);
      _controller.OnStateChanged += RefreshView;

      if(_displayNameField != null) { _displayNameField.SetValueWithoutNotify(_controller.LocalDisplayName); }

      RefreshView();
    }

    public void InitialiseLobby(VisualElement rootContainer)
    {
      if(rootContainer == null) { return; }

      EnsureController();
      ReleaseLobbyRoot();
      rootContainer.Clear();
      rootContainer.pickingMode = PickingMode.Ignore;

      _lobbyRoot = new() { name = LobbyRootName , pickingMode = PickingMode.Position };
      _lobbyRoot.style.position = Position.Absolute;
      _lobbyRoot.style.left = ZeroPixels;
      _lobbyRoot.style.right = ZeroPixels;
      _lobbyRoot.style.top = ZeroPixels;
      _lobbyRoot.style.bottom = ZeroPixels;
      _lobbyRoot.style.width = Length.Percent(FullPercent);
      _lobbyRoot.style.height = Length.Percent(FullPercent);
      _lobbyRoot.style.flexDirection = FlexDirection.Column;
      _lobbyRoot.style.alignItems = Align.Center;
      _lobbyRoot.style.justifyContent = Justify.Center;
      _lobbyRoot.style.backgroundColor = new StyleColor(BackdropColour);
      _lobbyRoot.style.paddingLeft = DesktopOuterMarginPixels;
      _lobbyRoot.style.paddingRight = DesktopOuterMarginPixels;
      _lobbyRoot.style.paddingTop = DesktopOuterMarginPixels;
      _lobbyRoot.style.paddingBottom = DesktopOuterMarginPixels;
      _lobbyRoot.RegisterCallback<GeometryChangedEvent>(HandleRootGeometryChanged);

      ScrollView scrollView = new(ScrollViewMode.Vertical) { touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped , verticalScrollerVisibility = ScrollerVisibility.Auto , horizontalScrollerVisibility = ScrollerVisibility.Hidden };
      scrollView.style.width = Length.Percent(FullPercent);
      scrollView.style.height = Length.Percent(FullPercent);
      scrollView.contentContainer.style.minHeight = Length.Percent(FullPercent);
      scrollView.contentContainer.style.alignItems = Align.Center;

      _lobbyPanel = new();
      _lobbyPanel.style.width = Length.Percent(FullPercent);
      _lobbyPanel.style.maxWidth = PanelWidthPixels;
      _lobbyPanel.style.marginTop = StyleKeyword.Auto;
      _lobbyPanel.style.marginBottom = StyleKeyword.Auto;
      _lobbyPanel.style.flexDirection = FlexDirection.Column;
      _lobbyPanel.style.backgroundColor = new StyleColor(CardColour);
      _lobbyPanel.style.paddingTop = CardPaddingPixels;
      _lobbyPanel.style.paddingBottom = CardPaddingPixels;
      _lobbyPanel.style.paddingLeft = CardPaddingPixels;
      _lobbyPanel.style.paddingRight = CardPaddingPixels;
      ApplyRadius(_lobbyPanel , CardRadiusPixels);
      ApplyBorder(_lobbyPanel , BorderWidthPixels , InactiveBorderColour);

      _titleLabel = CreateLabel(TitleText , TitleFontSize , PrimaryTextColour , FontStyle.Bold);
      _titleLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
      _titleLabel.style.marginBottom = GapSmallPixels;

      _statusLabel = CreateLabel(string.Empty , StatusFontSize , CyanAccentColour , FontStyle.Bold);
      _statusLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
      _statusLabel.style.marginBottom = GapMediumPixels;

      _lobbyPanel.Add(_titleLabel);
      _lobbyPanel.Add(_statusLabel);
      _lobbyPanel.Add(BuildModeSelectorRow());
      _lobbyPanel.Add(BuildDisplayNameRow());
      _lobbyPanel.Add(BuildRulesCard());
      _lobbyPanel.Add(BuildSeatRosterRow());
      _lobbyPanel.Add(BuildOnlineRoomSection());
      _lobbyPanel.Add(BuildPrimaryStartFooter());

      _actionButtons = new[] { _singlePlayerModeButton , _onlineModeButton , _twoPlayersButton , _threePlayersButton , _fourPlayersButton , _aiFillToggleButton , _randomTurnsToggleButton , _holesToggleButton , _minHolesMinusButton , _minHolesPlusButton , _maxHolesMinusButton , _maxHolesPlusButton , _createRoomButton , _joinRoomButton , _copyInviteButton , _readyToggleButton , _leaveRoomButton };

      scrollView.Add(_lobbyPanel);
      _lobbyRoot.Add(scrollView);
      rootContainer.Add(_lobbyRoot);

      ApplyVisibility();
      RefreshView();
      RefreshViewportLayoutFromElement();
    }

    public void ApplyViewportLayout(float panelWidth , float panelHeight , Rect safeArea , int screenWidth , int screenHeight)
    {
      _lastSafeArea = safeArea;
      _lastScreenWidth = screenWidth;
      _lastScreenHeight = screenHeight;

      if(_lobbyRoot == null || _lobbyPanel == null) { return; }

      ViewportLayoutMetrics viewport = ResponsiveLayoutCalculator.ComputeViewportMetrics(panelWidth , panelHeight , safeArea , screenWidth , screenHeight);
      _appliedSafeAreaInsets = viewport.SafeArea;
      _isCompactLayout = viewport.IsCompact;

      float outerMargin = viewport.IsCompact ? CompactOuterMarginPixels : DesktopOuterMarginPixels;
      _lobbyRoot.style.paddingLeft = viewport.SafeArea.Left + outerMargin;
      _lobbyRoot.style.paddingRight = viewport.SafeArea.Right + outerMargin;
      _lobbyRoot.style.paddingTop = viewport.SafeArea.Top + outerMargin;
      _lobbyRoot.style.paddingBottom = viewport.SafeArea.Bottom + outerMargin;

      float cardPad = viewport.IsCompact ? CompactCardPaddingPixels : CardPaddingPixels;
      _lobbyPanel.style.paddingLeft = cardPad;
      _lobbyPanel.style.paddingRight = cardPad;
      _lobbyPanel.style.paddingTop = cardPad;
      _lobbyPanel.style.paddingBottom = cardPad;

      if(_titleLabel != null) { _titleLabel.style.fontSize = viewport.IsCompact ? CompactTitleFontSize : TitleFontSize; }

      float buttonHeight = viewport.IsCompact ? CompactButtonHeightPixels : ButtonHeightPixels;
      if(_actionButtons != null)
      {
        for(int i = StartIndex ; i < _actionButtons.Length ; i++)
        {
          if(_actionButtons[i] != null) { _actionButtons[i].style.height = buttonHeight; }
        }
      }

      if(_displayNameField != null) { _displayNameField.style.height = buttonHeight; }

      if(_joinCodeField != null) { _joinCodeField.style.height = buttonHeight; }
    }

    public void SetVisible(bool visible)
    {
      _isVisible = visible;
      ApplyVisibility();
    }

    public bool ApplyInviteUrl(string url , bool autoJoinIfBound = true)
    {
      EnsureController();
      bool applied = _controller.TryApplyLaunchInviteUrl(url , autoJoinIfBound);
      if(applied && _joinCodeField != null)
      {
        _joinCodeField.SetValueWithoutNotify(_controller.PendingJoinCode);
        RefreshJoinButtonState();
      }

      return applied;
    }

    public string GetDisplayedSeatRole(byte seatId)
    {
      int index = seatId - ProximityGameState.Player1Id;
      if(_seatRoleLabels == null || index < StartIndex || index >= _seatRoleLabels.Length) { return string.Empty; }

      return _seatRoleLabels[index].text;
    }

    public string GetDisplayedSeatTitle(byte seatId)
    {
      int index = seatId - ProximityGameState.Player1Id;
      if(_seatTitleLabels == null || index < StartIndex || index >= _seatTitleLabels.Length) { return string.Empty; }

      return _seatTitleLabels[index].text;
    }

    public void InvokeSelectSinglePlayer() => _controller.SetMode(MatchPlayMode.SinglePlayer);

    public void InvokeSelectOnlineMultiplayer() => _controller.SetMode(MatchPlayMode.OnlineMultiplayer);

    public void InvokeSelectPlayerCount(byte playerCount) => _controller.SetPlayerCount(playerCount);

    public void InvokeToggleAiFill() => _controller.SetFillEmptySeatsWithAi(!_controller.Config.FillEmptySeatsWithAi);

    public void InvokeToggleRandomTurns() => _controller.SetRandomTurns(!_controller.Config.RandomTurns);

    public void InvokeToggleHoles() => _controller.SetEnableHoles(!_controller.Config.EnableHoles);

    public void InvokeSetDisplayName(string rawName)
    {
      EnsureController();
      _controller.SetLocalDisplayName(rawName);
      if(_displayNameField != null) { _displayNameField.SetValueWithoutNotify(_controller.LocalDisplayName); }
    }

    public void InvokeSetJoinInputText(string rawInput)
    {
      if(_joinCodeField != null) { _joinCodeField.SetValueWithoutNotify(rawInput ?? string.Empty); }

      RefreshJoinButtonState();
    }

    public void InvokeCreateRoom(uint seed) => _controller.TryCreateRoom(seed , out _);

    public void InvokeJoinRoom(string codeOrUrl)
    {
      if(_joinCodeField != null) { _joinCodeField.SetValueWithoutNotify(codeOrUrl ?? string.Empty); }

      _controller.TryJoinRoom(codeOrUrl);
      RefreshJoinButtonState();
    }

    public void InvokeToggleReady() => _controller.TryToggleReady();

    public void InvokeStartMatch(uint seed) => _controller.TryStartMatch(seed);

    private void EnsureController()
    {
      if(_controller != null) { return; }

      _controller = new(null , relayBaseUrl , inviteBaseUrl);
      _controller.OnStateChanged += RefreshView;
    }

    private void HandleUIReload(PanelRenderer renderer , VisualElement rootElement , int version)
    {
      if(version == _uiVersion) { return; }

      _uiVersion = version;
      InitialiseLobby(rootElement);
    }

    private void HandleRootGeometryChanged(GeometryChangedEvent _) => RefreshViewportLayoutFromElement();

    private void HandleDisplayNameFieldChanged(ChangeEvent<string> evt)
    {
      if(_controller == null) { return; }

      _controller.SetLocalDisplayName(evt.newValue);
      if(Application.isPlaying && persistDisplayName) { PlayerDisplayNameUtility.SaveDisplayName(_controller.LocalDisplayName); }
    }

    private void HandleDisplayNameFieldFocusOut(FocusOutEvent _)
    {
      if(_controller == null || _displayNameField == null) { return; }

      _displayNameField.SetValueWithoutNotify(_controller.LocalDisplayName);
      if(Application.isPlaying && persistDisplayName) { PlayerDisplayNameUtility.SaveDisplayName(_controller.LocalDisplayName); }
    }

    private void HandleJoinCodeFieldChanged(ChangeEvent<string> _) => RefreshJoinButtonState();

    private void HandleJoinFieldKeyDown(KeyDownEvent evt)
    {
      if(evt.keyCode != KeyCode.Return && evt.keyCode != KeyCode.KeypadEnter) { return; }

      if(_controller == null || _controller.HasJoinedOnlineRoom || _joinCodeField == null || string.IsNullOrWhiteSpace(_joinCodeField.value)) { return; }

      _controller.TryJoinRoom(_joinCodeField.value);
      evt.StopPropagation();
    }

    private bool HasScreenViewportChanged() => Screen.width != _lastScreenWidth || Screen.height != _lastScreenHeight || Screen.safeArea != _lastSafeArea;

    private void RefreshViewportLayoutFromElement()
    {
      if(_lobbyRoot == null) { return; }

      ApplyViewportLayout(_lobbyRoot.resolvedStyle.width , _lobbyRoot.resolvedStyle.height , Screen.safeArea , Screen.width , Screen.height);
    }

    private void ReleaseLobbyRoot()
    {
      if(_displayNameField != null)
      {
        _displayNameField.UnregisterValueChangedCallback(HandleDisplayNameFieldChanged);
        _displayNameField.UnregisterCallback<FocusOutEvent>(HandleDisplayNameFieldFocusOut);
        _displayNameField = null;
      }

      if(_joinCodeField != null)
      {
        _joinCodeField.UnregisterValueChangedCallback(HandleJoinCodeFieldChanged);
        _joinCodeField.UnregisterCallback<KeyDownEvent>(HandleJoinFieldKeyDown);
        _joinCodeField = null;
      }

      if(_lobbyRoot == null) { return; }

      _lobbyRoot.UnregisterCallback<GeometryChangedEvent>(HandleRootGeometryChanged);
      _lobbyRoot = null;
      _lobbyPanel = null;
    }

    private VisualElement BuildModeSelectorRow()
    {
      VisualElement row = CreateHorizontalRow(GapMediumPixels);
      row.style.flexWrap = Wrap.Wrap;
      row.style.rowGap = GapSmallPixels;
      row.style.marginBottom = GapMediumPixels;

      _singlePlayerModeButton = CreateActionButton("SINGLE PLAYER" , () => _controller.SetMode(MatchPlayMode.SinglePlayer));
      _singlePlayerModeButton.style.flexGrow = 1f;

      _onlineModeButton = CreateActionButton("ONLINE MULTIPLAYER" , () => _controller.SetMode(MatchPlayMode.OnlineMultiplayer));
      _onlineModeButton.style.flexGrow = 1f;

      row.Add(_singlePlayerModeButton);
      row.Add(_onlineModeButton);
      return row;
    }

    private VisualElement BuildDisplayNameRow()
    {
      VisualElement row = CreateHorizontalRow(GapSmallPixels);
      row.style.flexWrap = Wrap.Wrap;
      row.style.rowGap = GapSmallPixels;
      row.style.alignItems = Align.Center;
      row.style.marginBottom = GapMediumPixels;

      Label caption = CreateLabel(DisplayNameCaptionText , HeadingFontSize , MutedTextColour , FontStyle.Bold);

      _displayNameField = new() { maxLength = PlayerDisplayNameUtility.MaxDisplayNameLength , autoCorrection = false , keyboardType = TouchScreenKeyboardType.Default , selectAllOnFocus = true };
      _displayNameField.textEdition.placeholder = DisplayNamePlaceholderText;
      _displayNameField.textEdition.hidePlaceholderOnFocus = true;
      _displayNameField.style.flexGrow = 1f;
      _displayNameField.style.minWidth = InputMinWidthPixels;
      _displayNameField.style.height = ButtonHeightPixels;
      _displayNameField.style.marginLeft = ZeroPixels;
      _displayNameField.style.marginRight = ZeroPixels;
      _displayNameField.style.marginTop = ZeroPixels;
      _displayNameField.style.marginBottom = ZeroPixels;
      _displayNameField.SetValueWithoutNotify(_controller != null ? _controller.LocalDisplayName : string.Empty);
      StyleDarkTextInput(_displayNameField);
      _displayNameField.RegisterValueChangedCallback(HandleDisplayNameFieldChanged);
      _displayNameField.RegisterCallback<FocusOutEvent>(HandleDisplayNameFieldFocusOut);

      row.Add(caption);
      row.Add(_displayNameField);
      return row;
    }

    private VisualElement BuildRulesCard()
    {
      VisualElement card = new();
      card.style.flexDirection = FlexDirection.Column;
      card.style.backgroundColor = new StyleColor(BackdropColour);
      card.style.paddingTop = GapMediumPixels;
      card.style.paddingBottom = GapMediumPixels;
      card.style.paddingLeft = GapMediumPixels;
      card.style.paddingRight = GapMediumPixels;
      card.style.marginBottom = GapMediumPixels;
      ApplyRadius(card , ButtonRadiusPixels);
      ApplyBorder(card , ThinBorderWidthPixels , InactiveBorderColour);

      VisualElement topRow = CreateHorizontalRow(GapSmallPixels);
      topRow.style.flexWrap = Wrap.Wrap;
      topRow.style.rowGap = GapSmallPixels;
      topRow.style.alignItems = Align.Center;
      topRow.style.justifyContent = Justify.SpaceBetween;
      topRow.style.marginBottom = GapSmallPixels;

      VisualElement playerCountGroup = CreateHorizontalRow(GapSmallPixels);
      playerCountGroup.style.alignItems = Align.Center;
      playerCountGroup.Add(CreateLabel("PLAYERS" , HeadingFontSize , MutedTextColour , FontStyle.Bold));

      _twoPlayersButton = CreateActionButton("2P" , () => _controller.SetPlayerCount(TwoPlayers));
      _threePlayersButton = CreateActionButton("3P" , () => _controller.SetPlayerCount(ThreePlayers));
      _fourPlayersButton = CreateActionButton("4P" , () => _controller.SetPlayerCount(FourPlayers));
      playerCountGroup.Add(_twoPlayersButton);
      playerCountGroup.Add(_threePlayersButton);
      playerCountGroup.Add(_fourPlayersButton);

      _aiFillToggleButton = CreateActionButton("AI SEAT-FILL: ON" , InvokeToggleAiFill);

      topRow.Add(playerCountGroup);
      topRow.Add(_aiFillToggleButton);
      card.Add(topRow);

      VisualElement rulesRow = CreateHorizontalRow(GapSmallPixels);
      rulesRow.style.flexWrap = Wrap.Wrap;
      rulesRow.style.rowGap = GapSmallPixels;
      rulesRow.style.alignItems = Align.Center;
      rulesRow.style.justifyContent = Justify.SpaceBetween;

      _randomTurnsToggleButton = CreateActionButton("RANDOM TURNS: OFF" , InvokeToggleRandomTurns);
      _randomTurnsToggleButton.style.flexGrow = 1f;

      _holesToggleButton = CreateActionButton("BOARD HOLES: OFF" , InvokeToggleHoles);
      _holesToggleButton.style.flexGrow = 1f;

      rulesRow.Add(_randomTurnsToggleButton);
      rulesRow.Add(_holesToggleButton);
      card.Add(rulesRow);

      _holeBoundsRow = CreateHorizontalRow(GapMediumPixels);
      _holeBoundsRow.style.flexWrap = Wrap.Wrap;
      _holeBoundsRow.style.rowGap = GapSmallPixels;
      _holeBoundsRow.style.alignItems = Align.Center;
      _holeBoundsRow.style.justifyContent = Justify.SpaceBetween;
      _holeBoundsRow.style.marginTop = GapSmallPixels;

      VisualElement minGroup = BuildStepperGroup("MIN HOLES" , out _minHolesMinusButton , out _minHolesValueLabel , out _minHolesPlusButton , () => _controller.StepMinHoleCount(-MatchSetupConfig.HoleStepSize) , () => _controller.StepMinHoleCount(MatchSetupConfig.HoleStepSize));
      VisualElement maxGroup = BuildStepperGroup("MAX HOLES" , out _maxHolesMinusButton , out _maxHolesValueLabel , out _maxHolesPlusButton , () => _controller.StepMaxHoleCount(-MatchSetupConfig.HoleStepSize) , () => _controller.StepMaxHoleCount(MatchSetupConfig.HoleStepSize));

      _holeBoundsRow.Add(minGroup);
      _holeBoundsRow.Add(maxGroup);
      card.Add(_holeBoundsRow);

      return card;
    }

    private VisualElement BuildStepperGroup(string caption , out Button minusButton , out Label valueLabel , out Button plusButton , Action onMinus , Action onPlus)
    {
      VisualElement group = CreateHorizontalRow(GapSmallPixels);
      group.style.alignItems = Align.Center;

      group.Add(CreateLabel(caption , HeadingFontSize , MutedTextColour , FontStyle.Bold));

      minusButton = CreateActionButton("-" , onMinus);
      minusButton.style.width = SmallButtonWidthPixels;

      valueLabel = CreateLabel("0" , ControlFontSize , PrimaryTextColour , FontStyle.Bold);
      valueLabel.style.width = SmallButtonWidthPixels;
      valueLabel.style.unityTextAlign = TextAnchor.MiddleCenter;

      plusButton = CreateActionButton("+" , onPlus);
      plusButton.style.width = SmallButtonWidthPixels;

      group.Add(minusButton);
      group.Add(valueLabel);
      group.Add(plusButton);
      return group;
    }

    private VisualElement BuildSeatRosterRow()
    {
      VisualElement row = CreateHorizontalRow(GapSmallPixels);
      row.style.flexWrap = Wrap.Wrap;
      row.style.rowGap = GapSmallPixels;
      row.style.justifyContent = Justify.SpaceBetween;
      row.style.marginBottom = GapMediumPixels;

      _seatCards = new VisualElement[ProximityGameState.MaxPlayerCount];
      _seatTitleLabels = new Label[ProximityGameState.MaxPlayerCount];
      _seatRoleLabels = new Label[ProximityGameState.MaxPlayerCount];

      for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++)
      {
        byte seatId = (byte)(i + ProximityGameState.Player1Id);
        VisualElement seatCard = new();
        seatCard.style.flexGrow = 1f;
        seatCard.style.flexBasis = ZeroPixels;
        seatCard.style.minWidth = SeatCardMinWidthPixels;
        seatCard.style.height = SeatCardHeightPixels;
        seatCard.style.flexDirection = FlexDirection.Column;
        seatCard.style.alignItems = Align.Center;
        seatCard.style.justifyContent = Justify.Center;
        seatCard.style.paddingLeft = GapSmallPixels;
        seatCard.style.paddingRight = GapSmallPixels;
        seatCard.style.backgroundColor = new StyleColor(BackdropColour);
        ApplyRadius(seatCard , ButtonRadiusPixels);
        ApplyBorder(seatCard , BorderWidthPixels , InactiveBorderColour);

        Label title = CreateLabel(PlayerDisplayNameUtility.FormatFallbackSeatName(seatId) , HeadingFontSize , GetSeatColour(seatId) , FontStyle.Bold);
        title.style.maxWidth = Length.Percent(FullPercent);
        title.style.overflow = Overflow.Hidden;
        title.style.whiteSpace = WhiteSpace.NoWrap;
        title.style.textOverflow = TextOverflow.Ellipsis;

        Label role = CreateLabel(SeatBadgeEmpty , ControlFontSize , PrimaryTextColour , FontStyle.Bold);

        seatCard.Add(title);
        seatCard.Add(role);

        _seatCards[i] = seatCard;
        _seatTitleLabels[i] = title;
        _seatRoleLabels[i] = role;
        row.Add(seatCard);
      }

      return row;
    }

    private VisualElement BuildOnlineRoomSection()
    {
      _onlineSection = new();
      _onlineSection.style.flexDirection = FlexDirection.Column;
      _onlineSection.style.backgroundColor = new StyleColor(BackdropColour);
      _onlineSection.style.paddingTop = GapMediumPixels;
      _onlineSection.style.paddingBottom = GapMediumPixels;
      _onlineSection.style.paddingLeft = GapMediumPixels;
      _onlineSection.style.paddingRight = GapMediumPixels;
      _onlineSection.style.marginBottom = GapMediumPixels;
      ApplyRadius(_onlineSection , ButtonRadiusPixels);
      ApplyBorder(_onlineSection , ThinBorderWidthPixels , InactiveBorderColour);

      VisualElement hostRow = CreateHorizontalRow(GapSmallPixels);
      hostRow.style.marginBottom = GapSmallPixels;

      _createRoomButton = CreateActionButton(CreateRoomButtonText , () => _controller.TryCreateRoom(GenerateRuntimeSeed() , out _));
      _createRoomButton.style.flexGrow = 1f;
      hostRow.Add(_createRoomButton);
      _onlineSection.Add(hostRow);

      VisualElement joinRow = CreateHorizontalRow(GapSmallPixels);
      joinRow.style.flexWrap = Wrap.Wrap;
      joinRow.style.rowGap = GapSmallPixels;
      joinRow.style.alignItems = Align.Center;
      joinRow.style.marginBottom = GapSmallPixels;

      _joinCodeField = new() { maxLength = MaxJoinInputLength , autoCorrection = false , keyboardType = TouchScreenKeyboardType.ASCIICapable , selectAllOnFocus = true };
      _joinCodeField.textEdition.placeholder = JoinCodePlaceholderText;
      _joinCodeField.textEdition.hidePlaceholderOnFocus = true;
      _joinCodeField.style.flexGrow = 1f;
      _joinCodeField.style.minWidth = InputMinWidthPixels;
      _joinCodeField.style.height = ButtonHeightPixels;
      _joinCodeField.style.marginLeft = ZeroPixels;
      _joinCodeField.style.marginRight = ZeroPixels;
      _joinCodeField.style.marginTop = ZeroPixels;
      _joinCodeField.style.marginBottom = ZeroPixels;
      _joinCodeField.SetValueWithoutNotify(string.Empty);
      StyleDarkTextInput(_joinCodeField);
      _joinCodeField.RegisterValueChangedCallback(HandleJoinCodeFieldChanged);
      _joinCodeField.RegisterCallback<KeyDownEvent>(HandleJoinFieldKeyDown);

      _joinRoomButton = CreateActionButton(JoinRoomButtonText , () => _controller.TryJoinRoom(_joinCodeField.value));

      joinRow.Add(_joinCodeField);
      joinRow.Add(_joinRoomButton);
      _onlineSection.Add(joinRow);

      VisualElement inviteRow = CreateHorizontalRow(GapSmallPixels);
      inviteRow.style.flexWrap = Wrap.Wrap;
      inviteRow.style.rowGap = GapSmallPixels;
      inviteRow.style.alignItems = Align.Center;
      inviteRow.style.justifyContent = Justify.SpaceBetween;
      inviteRow.style.marginBottom = GapSmallPixels;

      _roomCodeLabel = CreateLabel("ROOM: —" , ControlFontSize , CyanAccentColour , FontStyle.Bold);
      _inviteLinkLabel = CreateLabel(string.Empty , HeadingFontSize , MutedTextColour , FontStyle.Normal);
      _inviteLinkLabel.style.flexGrow = 1f;
      _inviteLinkLabel.style.overflow = Overflow.Hidden;

      _copyInviteButton = CreateActionButton("COPY INVITE" , HandleCopyInviteClicked);

      inviteRow.Add(_roomCodeLabel);
      inviteRow.Add(_inviteLinkLabel);
      inviteRow.Add(_copyInviteButton);
      _onlineSection.Add(inviteRow);

      VisualElement readyRow = CreateHorizontalRow(GapSmallPixels);
      readyRow.style.flexWrap = Wrap.Wrap;
      readyRow.style.rowGap = GapSmallPixels;
      readyRow.style.justifyContent = Justify.SpaceBetween;

      _readyToggleButton = CreateActionButton("MARK READY" , InvokeToggleReady);
      _readyToggleButton.style.flexGrow = 1f;

      _leaveRoomButton = CreateActionButton("LEAVE ROOM" , () => _controller.LeaveRoom());

      readyRow.Add(_readyToggleButton);
      readyRow.Add(_leaveRoomButton);
      _onlineSection.Add(readyRow);

      return _onlineSection;
    }

    private VisualElement BuildPrimaryStartFooter()
    {
      _startMatchButton = CreateActionButton("START MATCH" , () => _controller.TryStartMatch(GenerateRuntimeSeed()));
      _startMatchButton.style.height = PrimaryButtonHeightPixels;
      _startMatchButton.style.fontSize = PrimaryFontSize;
      return _startMatchButton;
    }

    private void RefreshView()
    {
      if(_lobbyRoot == null || _controller == null) { return; }

      MatchSetupConfig config = _controller.Config;
      bool isOnline = config.Mode == MatchPlayMode.OnlineMultiplayer;
      bool inRoom = _controller.HasJoinedOnlineRoom;
      bool canEditRules = !inRoom || _controller.IsOnlineHost;

      _statusLabel.text = _controller.StatusMessage;
      _statusLabel.style.color = new StyleColor(_controller.LastError != LobbyErrorCode.None ? ErrorColour : CyanAccentColour);

      ApplyToggleVisual(_singlePlayerModeButton , !isOnline);
      ApplyToggleVisual(_onlineModeButton , isOnline);

      if(_displayNameField != null) { _displayNameField.SetEnabled(_controller.RoomPhase != LobbyRoomPhase.Starting && _controller.RoomPhase != LobbyRoomPhase.InMatch); }

      byte activePlayers = _controller.EffectivePlayerCount;
      ApplyToggleVisual(_twoPlayersButton , activePlayers == TwoPlayers);
      ApplyToggleVisual(_threePlayersButton , activePlayers == ThreePlayers);
      ApplyToggleVisual(_fourPlayersButton , activePlayers == FourPlayers);
      _twoPlayersButton.SetEnabled(!inRoom);
      _threePlayersButton.SetEnabled(!inRoom);
      _fourPlayersButton.SetEnabled(!inRoom);

      bool aiFillActive = !isOnline || config.FillEmptySeatsWithAi;
      _aiFillToggleButton.text = aiFillActive ? "AI SEAT-FILL: ON" : "AI SEAT-FILL: OFF";
      ApplyToggleVisual(_aiFillToggleButton , aiFillActive);
      _aiFillToggleButton.SetEnabled(isOnline && canEditRules);

      _randomTurnsToggleButton.text = config.RandomTurns ? "RANDOM TURNS: ON" : "RANDOM TURNS: OFF";
      ApplyToggleVisual(_randomTurnsToggleButton , config.RandomTurns);
      _randomTurnsToggleButton.SetEnabled(canEditRules);

      _holesToggleButton.text = config.EnableHoles ? "BOARD HOLES: ON" : "BOARD HOLES: OFF";
      ApplyToggleVisual(_holesToggleButton , config.EnableHoles);
      _holesToggleButton.SetEnabled(canEditRules);

      _holeBoundsRow.style.display = config.EnableHoles ? DisplayStyle.Flex : DisplayStyle.None;
      _minHolesValueLabel.text = HudNumberTextCache.GetIntegerLabel(config.MinHoleCount);
      _maxHolesValueLabel.text = HudNumberTextCache.GetIntegerLabel(config.MaxHoleCount);
      _minHolesMinusButton.SetEnabled(canEditRules && config.MinHoleCount > 0);
      _minHolesPlusButton.SetEnabled(canEditRules && config.MinHoleCount < MatchSetupConfig.MaxSelectableHoles);
      _maxHolesMinusButton.SetEnabled(canEditRules && config.MaxHoleCount > 0);
      _maxHolesPlusButton.SetEnabled(canEditRules && config.MaxHoleCount < MatchSetupConfig.MaxSelectableHoles);

      RefreshSeatCards(activePlayers , isOnline , inRoom);

      _onlineSection.style.display = isOnline ? DisplayStyle.Flex : DisplayStyle.None;
      if(isOnline)
      {
        bool hasRoomCode = !string.IsNullOrEmpty(_controller.ActiveRoomCode);
        _roomCodeLabel.text = hasRoomCode ? $"ROOM: {_controller.ActiveRoomCode}" : "ROOM: —";
        _inviteLinkLabel.text = _controller.InviteUrl;
        _copyInviteButton.SetEnabled(!string.IsNullOrEmpty(_controller.InviteUrl));

        _createRoomButton.SetEnabled(!inRoom);
        ApplyToggleVisual(_createRoomButton , !inRoom);
        _joinCodeField.SetEnabled(!inRoom);
        RefreshJoinButtonState();

        _readyToggleButton.text = _controller.LocalReady ? "READY ✓" : "MARK READY";
        ApplyToggleVisual(_readyToggleButton , _controller.LocalReady);
        _readyToggleButton.SetEnabled(inRoom && _controller.RoomPhase == LobbyRoomPhase.WaitingForPlayers);
        _leaveRoomButton.SetEnabled(_controller.IsInOnlineRoomFlow);
      }

      if(!isOnline)
      {
        _startMatchButton.text = "START SINGLE PLAYER";
        _startMatchButton.SetEnabled(true);
        ApplyPrimaryButtonVisual(_startMatchButton , enabled : true);
      }
      else if(!inRoom)
      {
        _startMatchButton.text = "CREATE OR JOIN A ROOM FIRST";
        _startMatchButton.SetEnabled(false);
        ApplyPrimaryButtonVisual(_startMatchButton , enabled : false);
      }
      else if(!_controller.IsOnlineHost)
      {
        _startMatchButton.text = "WAITING FOR HOST...";
        _startMatchButton.SetEnabled(false);
        ApplyPrimaryButtonVisual(_startMatchButton , enabled : false);
      }
      else
      {
        bool canStart = _controller.CanHostStartMatch;
        _startMatchButton.text = canStart ? "HOST START MATCH" : "WAITING FOR READY PLAYERS";
        _startMatchButton.SetEnabled(canStart);
        ApplyPrimaryButtonVisual(_startMatchButton , enabled : canStart);
      }
    }

    private void RefreshJoinButtonState()
    {
      if(_joinRoomButton == null || _controller == null) { return; }

      bool hasJoinInput = _joinCodeField != null && !string.IsNullOrWhiteSpace(_joinCodeField.value);
      _joinRoomButton.SetEnabled(!_controller.HasJoinedOnlineRoom && hasJoinInput);
    }

    private void RefreshSeatCards(byte activePlayerCount , bool isOnline , bool inRoom)
    {
      RoomSeatRoster roster = _controller.Roster;

      for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++)
      {
        byte seatId = (byte)(i + ProximityGameState.Player1Id);
        bool seatActive = seatId <= activePlayerCount;
        _seatCards[i].style.display = seatActive ? DisplayStyle.Flex : DisplayStyle.None;
        if(!seatActive) { continue; }

        LobbySeatOccupancy occupancy = _controller.GetSeatOccupancy(seatId);
        bool isLocalSeat = !isOnline ? seatId == ProximityGameState.Player1Id : inRoom && seatId == _controller.LocalSeatId;
        bool isHostSeat = inRoom && seatId == roster.HostPeerId;

        string seatDisplayName = occupancy == LobbySeatOccupancy.Ai || occupancy == LobbySeatOccupancy.Empty ? string.Empty : _controller.GetSeatDisplayName(seatId);
        string baseLabel = !string.IsNullOrEmpty(seatDisplayName) ? seatDisplayName : PlayerDisplayNameUtility.FormatFallbackSeatName(seatId);

        if(isHostSeat && isLocalSeat) { _seatTitleLabels[i].text = $"{baseLabel} (YOU / HOST)"; }
        else if(isLocalSeat) { _seatTitleLabels[i].text = $"{baseLabel} (YOU)"; }
        else if(isHostSeat) { _seatTitleLabels[i].text = $"{baseLabel} (HOST)"; }
        else { _seatTitleLabels[i].text = baseLabel; }

        switch(occupancy)
        {
          case LobbySeatOccupancy.HumanReady :
            _seatRoleLabels[i].text = SeatBadgeReady;
            _seatRoleLabels[i].style.color = new StyleColor(SuccessColour);
            ApplyBorderColour(_seatCards[i] , GetSeatColour(seatId));
          break;
          case LobbySeatOccupancy.Human :
            _seatRoleLabels[i].text = SeatBadgeHuman;
            _seatRoleLabels[i].style.color = new StyleColor(PrimaryTextColour);
            ApplyBorderColour(_seatCards[i] , GetSeatColour(seatId));
          break;
          case LobbySeatOccupancy.Ai :
            _seatRoleLabels[i].text = SeatBadgeAi;
            _seatRoleLabels[i].style.color = new StyleColor(CyanAccentColour);
            ApplyBorderColour(_seatCards[i] , CyanAccentColour);
          break;
          default :
            _seatRoleLabels[i].text = SeatBadgeEmpty;
            _seatRoleLabels[i].style.color = new StyleColor(MutedTextColour);
            ApplyBorderColour(_seatCards[i] , InactiveBorderColour);
          break;
        }
      }
    }

    private void HandleCopyInviteClicked()
    {
      if(string.IsNullOrEmpty(_controller.InviteUrl)) { return; }

      GUIUtility.systemCopyBuffer = _controller.InviteUrl;
      if(_statusLabel != null) { _statusLabel.text = InviteCopiedStatusText; }
    }

    private void ApplyVisibility()
    {
      if(_lobbyRoot == null) { return; }

      _lobbyRoot.style.display = _isVisible ? DisplayStyle.Flex : DisplayStyle.None;
    }

    private void ApplyToggleVisual(Button button , bool isActive)
    {
      button.style.backgroundColor = new StyleColor(isActive ? CyanAccentColour : MutedButtonColour);
      button.style.color = new StyleColor(isActive ? DarkTextColour : PrimaryTextColour);
      ApplyBorderColour(button , isActive ? CyanAccentColour : InactiveBorderColour);
    }

    private void ApplyPrimaryButtonVisual(Button button , bool enabled)
    {
      button.style.backgroundColor = new StyleColor(enabled ? SuccessColour : MutedButtonColour);
      button.style.color = new StyleColor(enabled ? DarkTextColour : MutedTextColour);
      ApplyBorderColour(button , enabled ? SuccessColour : InactiveBorderColour);
    }

    private Button CreateActionButton(string label , Action onClick)
    {
      Button button = new(onClick) { text = label , focusable = false };
      button.style.height = ButtonHeightPixels;
      button.style.paddingLeft = ButtonHorizontalPaddingPixels;
      button.style.paddingRight = ButtonHorizontalPaddingPixels;
      button.style.fontSize = ControlFontSize;
      button.style.unityFontStyleAndWeight = FontStyle.Bold;
      button.style.backgroundColor = new StyleColor(MutedButtonColour);
      button.style.color = new StyleColor(PrimaryTextColour);
      ApplyRadius(button , ButtonRadiusPixels);
      ApplyBorder(button , ThinBorderWidthPixels , InactiveBorderColour);
      return button;
    }

    private static void StyleDarkTextInput(TextField field)
    {
      VisualElement inputBox = field.Q(TextInputElementName);
      if(inputBox == null) { return; }

      inputBox.style.backgroundColor = new StyleColor(InputBackgroundColour);
      inputBox.style.color = new StyleColor(PrimaryTextColour);
      inputBox.style.fontSize = ControlFontSize;
      inputBox.style.unityFontStyleAndWeight = FontStyle.Bold;
      inputBox.style.paddingLeft = InputHorizontalPaddingPixels;
      inputBox.style.paddingRight = InputHorizontalPaddingPixels;
      ApplyRadius(inputBox , ButtonRadiusPixels);
      ApplyBorder(inputBox , ThinBorderWidthPixels , InactiveBorderColour);
    }

    private static Color GetSeatColour(byte seatId)
    {
      switch(seatId)
      {
        case ProximityGameState.Player2Id : return new Color32(Player2Red , Player2Green , Player2Blue , FullChannel);
        case ProximityGameState.Player3Id : return new Color32(Player3Red , Player3Green , Player3Blue , FullChannel);
        case ProximityGameState.Player4Id : return new Color32(Player4Red , Player4Green , Player4Blue , FullChannel);
        default : return new Color32(Player1Red , Player1Green , Player1Blue , FullChannel);
      }
    }

    private static VisualElement CreateHorizontalRow(float gapPixels)
    {
      VisualElement row = new();
      row.style.flexDirection = FlexDirection.Row;
      row.style.columnGap = gapPixels;
      return row;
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
      return label;
    }

    private static void ApplyRadius(VisualElement element , float radius)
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

    private static uint GenerateRuntimeSeed()
    {
      long ticks = DateTime.UtcNow.Ticks;
      uint mixed = (uint)(ticks ^ (ticks >> SeedTicksShift));
      return mixed == 0u ? 1u : mixed;
    }
  }
}