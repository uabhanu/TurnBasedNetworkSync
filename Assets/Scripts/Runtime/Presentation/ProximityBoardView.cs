namespace Runtime.Presentation
{
  using Obvious.Soap;
  using State;
  using System;
  using UnityEngine;
  using UnityEngine.UIElements;

  public sealed class ProximityBoardView : MonoBehaviour , IProximityBoardView
  {
    public const int NoHoveredCellIndex = -1;

    private const int StartIndex = 0;
    private const byte UnrestrictedLocalSeat = 0;
    private const int UninitialisedUIVersion = -1;
    private const byte WarmUpTileValue = 1;
    private const int ZeroCount = 0;

    private const float BoardFramePaddingPixels = 6f;
    private const float BoardFrameRadiusPixels = 8f;
    private const float DefaultHoverBackgroundAlpha = 0.45f;
    private const float DefaultHoverTextAlpha = 0.75f;
    private const float FullPercent = 100f;
    private const float HeaderFontSize = 20f;
    private const float HeaderLabelMarginRightPixels = 12f;
    private const float HeaderSpacingPixels = 16f;
    private const float MaxAlpha = 1f;
    private const float MinAlpha = 0f;
    private const float PreviewFontSize = 26f;
    private const float PreviewRadiusPixels = 6f;
    private const float PreviewSizePixels = 60f;

    private const byte BackdropBlue = 32;
    private const byte BackdropGreen = 22;
    private const byte BackdropRed = 18;
    private const byte DarkTextChannel = 24;
    private const byte FrameBlue = 18;
    private const byte FrameGreen = 12;
    private const byte FrameRed = 10;
    private const byte FullChannel = 255;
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

    private const string BoardGridName = "proximity-board-grid";
    private const string BoardRootName = "proximity-board-root";
    private const string NextTileCaptionText = "NEXT TILE";

    private VisualElement _boardGridElement;
    private ProximityCellElement[] _cells;
    private bool _hasReceivedState;
    private bool _hasRenderedInitialState;
    private int _hoveredCellIndex = NoHoveredCellIndex;
    private bool _isInputLocked;
    private int _lastNotifiedLocalHoverIndex = NoHoveredCellIndex;
    private ProximityGameState _lastRenderedState;
    private byte _localControlledSeatId = UnrestrictedLocalSeat;
    private Label _nextTilePreviewLabel;
    private ProximityBoardPresenter _presenter;
    private int _remoteHoveredCellIndex = NoHoveredCellIndex;
    private byte _remoteHoveredPlayerId = ProximityGameState.EmptyOwner;
    private int _rowCount;
    private int _uiVersion = UninitialisedUIVersion;

    [Header("UI Toolkit Renderer")]
    [SerializeField] private PanelRenderer panelRenderer;

    [Header("SOAP Event Channels")]
    [SerializeField] private ScriptableEventInt cellSelectedEvent;
    [SerializeField] private ScriptableEventProximityGameState stateUpdatedEvent;

    [Header("Board Palette")]
    [SerializeField] private Color backdropColour = new Color32(BackdropRed , BackdropGreen , BackdropBlue , FullChannel);
    [SerializeField] private Color boardFrameColour = new Color32(FrameRed , FrameGreen , FrameBlue , FullChannel);
    [SerializeField] private Color emptyCellColour = new Color32(FullChannel , FullChannel , FullChannel , FullChannel);
    [SerializeField] private Color emptyTextColour = new Color32(DarkTextChannel , DarkTextChannel , DarkTextChannel , FullChannel);
    [SerializeField] private Color holeCellColour = new Color32(BackdropRed , BackdropGreen , BackdropBlue , FullChannel);
    [SerializeField] private Color player1Colour = new Color32(Player1Red , Player1Green , Player1Blue , FullChannel);
    [SerializeField] private Color player1TextColour = new Color32(Player1TextRed , Player1TextGreen , Player1TextBlue , FullChannel);
    [SerializeField] private Color player2Colour = new Color32(Player2Red , Player2Green , Player2Blue , FullChannel);
    [SerializeField] private Color player2TextColour = new Color32(FullChannel , FullChannel , FullChannel , FullChannel);
    [SerializeField] private Color player3Colour = new Color32(Player3Red , Player3Green , Player3Blue , FullChannel);
    [SerializeField] private Color player3TextColour = new Color32(DarkTextChannel , DarkTextChannel , DarkTextChannel , FullChannel);
    [SerializeField] private Color player4Colour = new Color32(Player4Red , Player4Green , Player4Blue , FullChannel);
    [SerializeField] private Color player4TextColour = new Color32(DarkTextChannel , DarkTextChannel , DarkTextChannel , FullChannel);

    [Header("Hover Preview")]
    [SerializeField , Range(MinAlpha , MaxAlpha)] private float hoverBackgroundAlpha = DefaultHoverBackgroundAlpha;
    [SerializeField , Range(MinAlpha , MaxAlpha)] private float hoverTextAlpha = DefaultHoverTextAlpha;

    [Header("Layout Options")]
    [SerializeField] private bool showBuiltInNextTileHeader = true;

    public event Action<byte> OnCellSelected;
    public event Action<int> OnLocalHoverChanged;

    public ScriptableEventInt CellSelectedEvent{get => cellSelectedEvent; set => cellSelectedEvent = value;}
    public ScriptableEventProximityGameState StateUpdatedEvent{get => stateUpdatedEvent; set => stateUpdatedEvent = value;}
    public int CellCount => _cells != null ? _cells.Length : ZeroCount;
    public int ColumnCount => ProximityGameState.Columns;
    public int RowCount => _rowCount;
    public VisualElement BoardGridElement => _boardGridElement;
    public string DisplayedNextTileText => _nextTilePreviewLabel != null ? _nextTilePreviewLabel.text : string.Empty;
    public float HoverBackgroundAlpha => hoverBackgroundAlpha;
    public float HoverTextAlpha => hoverTextAlpha;
    public Color HoleCellColour => holeCellColour;
    public byte LocalControlledSeatId => _localControlledSeatId;
    public bool IsInputLocked => _isInputLocked;
    public int RemoteHoveredCellIndex => _remoteHoveredCellIndex;
    public byte RemoteHoveredPlayerId => _remoteHoveredPlayerId;

    public bool IsLocalTurnInteractive
    {
      get
      {
        if(_isInputLocked) { return false; }

        if(_hasRenderedInitialState && _lastRenderedState.MatchPhase == MatchPhase.Completed) { return false; }

        if(_localControlledSeatId != UnrestrictedLocalSeat && _hasRenderedInitialState && _lastRenderedState.ActivePlayerId != _localControlledSeatId) { return false; }

        return true;
      }
    }

    private void Awake()
    {
      if(panelRenderer == null) { panelRenderer = GetComponent<PanelRenderer>(); }

      if(panelRenderer != null) { panelRenderer.RegisterUIReloadCallback(HandleUIReload); }
    }

    private void OnEnable() { BindPresenter(); }

    private void OnDisable() { UnbindPresenter(); }

    private void OnDestroy()
    {
      if(panelRenderer != null) { panelRenderer.UnregisterUIReloadCallback(HandleUIReload); }

      UnbindPresenter();
      ReleaseCells();
    }

    public void BindPresenter()
    {
      UnbindPresenter();

      if(stateUpdatedEvent == null) { return; }

      _presenter = new(this , stateUpdatedEvent);
      _presenter.Enable();
    }

    public void UnbindPresenter()
    {
      _presenter?.Dispose();
      _presenter = null;
    }

    public void SetLocalControlledSeat(byte seatId)
    {
      byte sanitisedSeat = seatId <= ProximityGameState.MaxPlayerCount ? seatId : UnrestrictedLocalSeat;
      if(_localControlledSeatId == sanitisedSeat) { return; }

      _localControlledSeatId = sanitisedSeat;

      if(_remoteHoveredCellIndex != NoHoveredCellIndex && _localControlledSeatId != UnrestrictedLocalSeat && _remoteHoveredPlayerId == _localControlledSeatId) { ClearRemoteHoverPreview(); }

      RefreshHoveredCellPreview();
    }

    public void SetInputLocked(bool isLocked)
    {
      if(_isInputLocked == isLocked) { return; }

      _isInputLocked = isLocked;
      RefreshHoveredCellPreview();
    }

    public void InitialiseBoard(VisualElement rootContainer)
    {
      if(rootContainer == null) { return; }

      ReleaseCells();
      rootContainer.Clear();

      _rowCount = ProximityGameState.TotalCells / ProximityGameState.Columns;
      _cells = new ProximityCellElement[ProximityGameState.TotalCells];
      _hoveredCellIndex = NoHoveredCellIndex;
      _lastNotifiedLocalHoverIndex = NoHoveredCellIndex;
      _remoteHoveredCellIndex = NoHoveredCellIndex;
      _remoteHoveredPlayerId = ProximityGameState.EmptyOwner;

      VisualElement screenWrapper = new() { name = BoardRootName };
      screenWrapper.style.width = Length.Percent(FullPercent);
      screenWrapper.style.height = Length.Percent(FullPercent);
      screenWrapper.style.flexDirection = FlexDirection.Column;
      screenWrapper.style.alignItems = Align.Center;
      screenWrapper.style.justifyContent = Justify.Center;
      screenWrapper.style.backgroundColor = new StyleColor(backdropColour);

      screenWrapper.Add(BuildNextTileHeader());
      screenWrapper.Add(BuildBoardGrid());

      rootContainer.Add(screenWrapper);
      _hasRenderedInitialState = false;
    }

    public ProximityCellElement GetCell(int index) { return _cells[index]; }

    public void SubmitCellSelection(byte cellIndex)
    {
      if(!IsLocalTurnInteractive) { return; }

      if(_hasRenderedInitialState && cellIndex < ProximityGameState.TotalCells && _lastRenderedState.Owners[cellIndex] == ProximityGameState.HoleOwner) { return; }

      OnCellSelected?.Invoke(cellIndex);

      if(cellSelectedEvent != null) { cellSelectedEvent.Raise(cellIndex); }
    }

    public void HandleCellHoverEnter(byte cellIndex)
    {
      if(_cells == null || !_hasRenderedInitialState || cellIndex >= ProximityGameState.TotalCells) { return; }

      int previousHoveredCellIndex = _hoveredCellIndex;
      _hoveredCellIndex = cellIndex;

      if(previousHoveredCellIndex != NoHoveredCellIndex && previousHoveredCellIndex != _hoveredCellIndex) { ApplyUnoccupiedCellVisual(previousHoveredCellIndex); }

      ApplyUnoccupiedCellVisual(_hoveredCellIndex);
      NotifyLocalHoverIfChanged(GetEffectiveLocalHoverIndex());
    }

    public void HandleCellHoverLeave(byte cellIndex)
    {
      if(_hoveredCellIndex != cellIndex) { return; }

      int previousHoveredCellIndex = _hoveredCellIndex;
      _hoveredCellIndex = NoHoveredCellIndex;
      ApplyUnoccupiedCellVisual(previousHoveredCellIndex);
      NotifyLocalHoverIfChanged(NoHoveredCellIndex);
    }

    public void SetRemoteHoverPreview(byte playerId , int cellIndex)
    {
      int previousRemoteCellIndex = _remoteHoveredCellIndex;
      bool isValidTarget = _cells != null && _hasRenderedInitialState && playerId != ProximityGameState.EmptyOwner && cellIndex >= StartIndex && cellIndex < ProximityGameState.TotalCells && _lastRenderedState.MatchPhase != MatchPhase.Completed && playerId == _lastRenderedState.ActivePlayerId && (_localControlledSeatId == UnrestrictedLocalSeat || playerId != _localControlledSeatId) && _lastRenderedState.Owners[cellIndex] == ProximityGameState.EmptyOwner;

      if(!isValidTarget)
      {
        _remoteHoveredCellIndex = NoHoveredCellIndex;
        _remoteHoveredPlayerId = ProximityGameState.EmptyOwner;
        if(previousRemoteCellIndex != NoHoveredCellIndex) { ApplyUnoccupiedCellVisual(previousRemoteCellIndex); }

        return;
      }

      _remoteHoveredCellIndex = cellIndex;
      _remoteHoveredPlayerId = playerId;

      if(previousRemoteCellIndex != NoHoveredCellIndex && previousRemoteCellIndex != _remoteHoveredCellIndex) { ApplyUnoccupiedCellVisual(previousRemoteCellIndex); }

      ApplyUnoccupiedCellVisual(_remoteHoveredCellIndex);
    }

    public void ClearRemoteHoverPreview() => SetRemoteHoverPreview(ProximityGameState.EmptyOwner , NoHoveredCellIndex);

    public void RenderState(in ProximityGameState state)
    {
      _hasReceivedState = true;

      if(_cells == null || _cells.Length != ProximityGameState.TotalCells)
      {
        _lastRenderedState = state;
        return;
      }

      bool hasNextTileOrPlayerChanged = !_hasRenderedInitialState || state.NextTileValue != _lastRenderedState.NextTileValue || state.ActivePlayerId != _lastRenderedState.ActivePlayerId || state.MatchPhase != _lastRenderedState.MatchPhase;
      bool hasHoveredCellRedrawn = false;
      bool hasRemoteHoveredCellRedrawn = false;

      for(int i = StartIndex ; i < ProximityGameState.TotalCells ; i++)
      {
        byte owner = state.Owners[i];
        byte value = state.Values[i];

        if(!_hasRenderedInitialState || owner != _lastRenderedState.Owners[i] || value != _lastRenderedState.Values[i])
        {
          ApplyCellVisual(_cells[i] , owner , value);

          if(i == _hoveredCellIndex) { hasHoveredCellRedrawn = true; }

          if(i == _remoteHoveredCellIndex) { hasRemoteHoveredCellRedrawn = true; }
        }
      }

      if(hasNextTileOrPlayerChanged) { ApplyNextTilePreview(state.ActivePlayerId , state.NextTileValue); }

      _lastRenderedState = state;
      _hasRenderedInitialState = true;

      if(_remoteHoveredCellIndex != NoHoveredCellIndex)
      {
        if(!IsRemoteHoverValidForCurrentState())
        {
          int staleRemoteIndex = _remoteHoveredCellIndex;
          _remoteHoveredCellIndex = NoHoveredCellIndex;
          _remoteHoveredPlayerId = ProximityGameState.EmptyOwner;
          ApplyUnoccupiedCellVisual(staleRemoteIndex);
        }
        else if(hasRemoteHoveredCellRedrawn || hasNextTileOrPlayerChanged) { ApplyUnoccupiedCellVisual(_remoteHoveredCellIndex); }
      }

      if(_hoveredCellIndex != NoHoveredCellIndex && (hasHoveredCellRedrawn || hasNextTileOrPlayerChanged)) { ApplyUnoccupiedCellVisual(_hoveredCellIndex); }

      NotifyLocalHoverIfChanged(GetEffectiveLocalHoverIndex());
    }

    private void HandleUIReload(PanelRenderer renderer , VisualElement rootElement , int version)
    {
      if(version == _uiVersion) { return; }

      _uiVersion = version;
      InitialiseBoard(rootElement);

      if(_hasReceivedState)
      {
        ProximityGameState pendingState = _lastRenderedState;
        RenderState(in pendingState);
      }
    }

    private bool IsRemoteHoverValidForCurrentState()
    {
      if(_cells == null || !_hasRenderedInitialState || _remoteHoveredCellIndex < StartIndex || _remoteHoveredCellIndex >= ProximityGameState.TotalCells) { return false; }

      if(_remoteHoveredPlayerId == ProximityGameState.EmptyOwner || _lastRenderedState.MatchPhase == MatchPhase.Completed) { return false; }

      if(_remoteHoveredPlayerId != _lastRenderedState.ActivePlayerId) { return false; }

      if(_localControlledSeatId != UnrestrictedLocalSeat && _remoteHoveredPlayerId == _localControlledSeatId) { return false; }

      return _lastRenderedState.Owners[_remoteHoveredCellIndex] == ProximityGameState.EmptyOwner;
    }

    private int GetEffectiveLocalHoverIndex()
    {
      if(!_hasRenderedInitialState || !IsLocalTurnInteractive || _hoveredCellIndex < StartIndex || _hoveredCellIndex >= ProximityGameState.TotalCells) { return NoHoveredCellIndex; }

      return _lastRenderedState.Owners[_hoveredCellIndex] == ProximityGameState.EmptyOwner ? _hoveredCellIndex : NoHoveredCellIndex;
    }

    private void NotifyLocalHoverIfChanged(int effectiveCellIndex)
    {
      if(_lastNotifiedLocalHoverIndex == effectiveCellIndex) { return; }

      _lastNotifiedLocalHoverIndex = effectiveCellIndex;
      OnLocalHoverChanged?.Invoke(effectiveCellIndex);
    }

    private void ApplyUnoccupiedCellVisual(int cellIndex)
    {
      if(_cells == null || !_hasRenderedInitialState || cellIndex < StartIndex || cellIndex >= ProximityGameState.TotalCells) { return; }

      if(_lastRenderedState.Owners[cellIndex] != ProximityGameState.EmptyOwner) { return; }

      if(cellIndex == _hoveredCellIndex && IsLocalTurnInteractive)
      {
        ApplyHoverPreview(_cells[cellIndex] , _lastRenderedState.ActivePlayerId , _lastRenderedState.NextTileValue);
        return;
      }

      if(cellIndex == _remoteHoveredCellIndex && IsRemoteHoverValidForCurrentState())
      {
        ApplyHoverPreview(_cells[cellIndex] , _remoteHoveredPlayerId , _lastRenderedState.NextTileValue);
        return;
      }

      ApplyCellVisual(_cells[cellIndex] , ProximityGameState.EmptyOwner , ProximityGameState.EmptyOwner);
    }

    private void RefreshHoveredCellPreview()
    {
      if(_hoveredCellIndex != NoHoveredCellIndex) { ApplyUnoccupiedCellVisual(_hoveredCellIndex); }

      NotifyLocalHoverIfChanged(GetEffectiveLocalHoverIndex());
    }

    private VisualElement BuildNextTileHeader()
    {
      VisualElement headerRow = new();
      headerRow.style.flexDirection = FlexDirection.Row;
      headerRow.style.alignItems = Align.Center;
      headerRow.style.marginBottom = HeaderSpacingPixels;

      Label captionLabel = new(NextTileCaptionText);
      captionLabel.style.color = new StyleColor(player2TextColour);
      captionLabel.style.fontSize = HeaderFontSize;
      captionLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
      captionLabel.style.marginRight = HeaderLabelMarginRightPixels;

      _nextTilePreviewLabel = new();
      _nextTilePreviewLabel.style.width = PreviewSizePixels;
      _nextTilePreviewLabel.style.height = PreviewSizePixels;
      _nextTilePreviewLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
      _nextTilePreviewLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
      _nextTilePreviewLabel.style.fontSize = PreviewFontSize;
      _nextTilePreviewLabel.style.borderTopLeftRadius = PreviewRadiusPixels;
      _nextTilePreviewLabel.style.borderTopRightRadius = PreviewRadiusPixels;
      _nextTilePreviewLabel.style.borderBottomLeftRadius = PreviewRadiusPixels;
      _nextTilePreviewLabel.style.borderBottomRightRadius = PreviewRadiusPixels;

      ApplyNextTilePreview(ProximityGameState.Player1Id , WarmUpTileValue);
      ApplyNextTilePreview(ProximityGameState.Player1Id , ProximityGameState.EmptyOwner);

      headerRow.Add(captionLabel);
      headerRow.Add(_nextTilePreviewLabel);

      if(!showBuiltInNextTileHeader) { headerRow.style.display = DisplayStyle.None; }

      return headerRow;
    }

    private VisualElement BuildBoardGrid()
    {
      _boardGridElement = new() { name = BoardGridName };
      _boardGridElement.style.flexDirection = FlexDirection.Column;
      _boardGridElement.style.backgroundColor = new StyleColor(boardFrameColour);
      _boardGridElement.style.paddingLeft = BoardFramePaddingPixels;
      _boardGridElement.style.paddingRight = BoardFramePaddingPixels;
      _boardGridElement.style.paddingTop = BoardFramePaddingPixels;
      _boardGridElement.style.paddingBottom = BoardFramePaddingPixels;
      _boardGridElement.style.borderTopLeftRadius = BoardFrameRadiusPixels;
      _boardGridElement.style.borderTopRightRadius = BoardFrameRadiusPixels;
      _boardGridElement.style.borderBottomLeftRadius = BoardFrameRadiusPixels;
      _boardGridElement.style.borderBottomRightRadius = BoardFrameRadiusPixels;

      for(int row = StartIndex ; row < _rowCount ; row++)
      {
        VisualElement rowElement = new();
        rowElement.style.flexDirection = FlexDirection.Row;

        for(int col = StartIndex ; col < ProximityGameState.Columns ; col++)
        {
          int index = (row * ProximityGameState.Columns) + col;
          ProximityCellElement cell = new((byte)index , this , emptyCellColour , emptyTextColour);
          _cells[index] = cell;
          rowElement.Add(cell);
        }

        _boardGridElement.Add(rowElement);
      }

      return _boardGridElement;
    }

    private void ApplyCellVisual(ProximityCellElement cell , byte owner , byte value)
    {
      if(owner == ProximityGameState.HoleOwner)
      {
        cell.SetVisual(ProximityGameState.EmptyOwner , holeCellColour , holeCellColour);
        return;
      }

      if(owner == ProximityGameState.EmptyOwner)
      {
        cell.SetVisual(ProximityGameState.EmptyOwner , emptyCellColour , emptyTextColour);
        return;
      }

      GetPlayerPalette(owner , out Color background , out Color text);
      cell.SetVisual(value , background , text);
    }

    private void ApplyHoverPreview(ProximityCellElement cell , byte activePlayerId , byte nextTileValue)
    {
      GetPlayerPalette(activePlayerId , out Color baseBackground , out Color baseText);
      Color previewBackground = new(baseBackground.r , baseBackground.g , baseBackground.b , hoverBackgroundAlpha);
      Color previewText = new(baseText.r , baseText.g , baseText.b , hoverTextAlpha);

      cell.SetVisual(nextTileValue , previewBackground , previewText);
    }

    private void ApplyNextTilePreview(byte activePlayerId , byte nextTileValue)
    {
      if(_nextTilePreviewLabel == null) { return; }

      GetPlayerPalette(activePlayerId , out Color backgroundColour , out Color textColour);

      _nextTilePreviewLabel.style.backgroundColor = new StyleColor(backgroundColour);
      _nextTilePreviewLabel.style.color = new StyleColor(textColour);
      _nextTilePreviewLabel.text = TileValueTextCache.GetLabel(nextTileValue);
    }

    private void GetPlayerPalette(byte playerId , out Color backgroundColour , out Color textColour)
    {
      switch(playerId)
      {
        case ProximityGameState.Player2Id :
          backgroundColour = player2Colour;
          textColour = player2TextColour;
          return;
        case ProximityGameState.Player3Id :
          backgroundColour = player3Colour;
          textColour = player3TextColour;
          return;
        case ProximityGameState.Player4Id :
          backgroundColour = player4Colour;
          textColour = player4TextColour;
          return;
        default :
          backgroundColour = player1Colour;
          textColour = player1TextColour;
          return;
      }
    }

    private void ReleaseCells()
    {
      if(_cells == null) { return; }

      for(int i = StartIndex ; i < _cells.Length ; i++) { _cells[i]?.Release(); }
    }
  }
}