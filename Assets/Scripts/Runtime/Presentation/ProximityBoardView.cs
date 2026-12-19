namespace Runtime.Presentation
{
  using Obvious.Soap;
  using State;
  using UnityEngine;
  using UnityEngine.UIElements;

  public sealed class ProximityBoardView : MonoBehaviour , IProximityBoardView
  {
    private const int ZeroCount = 0;
    private const int UninitialisedUIVersion = -1;
    private const int NoHoveredCellIndex = -1;
    private const float FullPercent = 100f;
    private const float MinAlpha = 0f;
    private const float MaxAlpha = 1f;
    private const float DefaultHoverBackgroundAlpha = 0.45f;
    private const float DefaultHoverTextAlpha = 0.75f;
    private const float BoardFramePaddingPixels = 6f;
    private const float BoardFrameRadiusPixels = 8f;
    private const float HeaderSpacingPixels = 16f;
    private const float HeaderLabelMarginRightPixels = 12f;
    private const float HeaderFontSize = 20f;
    private const float PreviewSizePixels = 60f;
    private const float PreviewRadiusPixels = 6f;
    private const float PreviewFontSize = 26f;
    private const byte WarmUpTileValue = 1;

    private const byte FullChannel = 255;
    private const byte BackdropRed = 18;
    private const byte BackdropGreen = 22;
    private const byte BackdropBlue = 32;
    private const byte FrameRed = 10;
    private const byte FrameGreen = 12;
    private const byte FrameBlue = 18;
    private const byte Player1Red = 229;
    private const byte Player1Green = 57;
    private const byte Player1Blue = 53;
    private const byte Player1TextRed = 255;
    private const byte Player1TextGreen = 235;
    private const byte Player1TextBlue = 59;
    private const byte Player2Red = 30;
    private const byte Player2Green = 136;
    private const byte Player2Blue = 229;
    private const byte DarkTextChannel = 24;

    private const string BoardRootName = "proximity-board-root";
    private const string BoardGridName = "proximity-board-grid";
    private const string NextTileCaptionText = "NEXT TILE";
    
    private ProximityBoardPresenter _presenter;
    private ProximityCellElement[] _cells;
    private VisualElement _boardGridElement;
    private Label _nextTilePreviewLabel;
    private ProximityGameState _lastRenderedState;
    private bool _hasReceivedState;
    private bool _hasRenderedInitialState;
    private int _rowCount;
    private int _uiVersion = UninitialisedUIVersion;
    private int _hoveredCellIndex = NoHoveredCellIndex;

    [Header("UI Toolkit Renderer")]
    [SerializeField] private PanelRenderer _panelRenderer;

    [Header("SOAP Event Channels")]
    [SerializeField] private ScriptableEventInt _cellSelectedEvent;
    [SerializeField] private ScriptableEventProximityGameState _stateUpdatedEvent;

    [Header("Board Palette")]
    [SerializeField] private Color _backdropColour = new Color32(BackdropRed , BackdropGreen , BackdropBlue , FullChannel);
    [SerializeField] private Color _boardFrameColour = new Color32(FrameRed , FrameGreen , FrameBlue , FullChannel);
    [SerializeField] private Color _emptyCellColour = new Color32(FullChannel , FullChannel , FullChannel , FullChannel);
    [SerializeField] private Color _emptyTextColour = new Color32(DarkTextChannel , DarkTextChannel , DarkTextChannel , FullChannel);
    [SerializeField] private Color _player1Colour = new Color32(Player1Red , Player1Green , Player1Blue , FullChannel);
    [SerializeField] private Color _player1TextColour = new Color32(Player1TextRed , Player1TextGreen , Player1TextBlue , FullChannel);
    [SerializeField] private Color _player2Colour = new Color32(Player2Red , Player2Green , Player2Blue , FullChannel);
    [SerializeField] private Color _player2TextColour = new Color32(FullChannel , FullChannel , FullChannel , FullChannel);

    [Header("Hover Preview")]
    [SerializeField , Range(MinAlpha , MaxAlpha)] private float _hoverBackgroundAlpha = DefaultHoverBackgroundAlpha;
    [SerializeField , Range(MinAlpha , MaxAlpha)] private float _hoverTextAlpha = DefaultHoverTextAlpha;
    
    [Header("Layout Options")]
    [SerializeField] private bool _showBuiltInNextTileHeader = true;

    public ScriptableEventInt CellSelectedEvent{get => _cellSelectedEvent; set => _cellSelectedEvent = value;}
    public ScriptableEventProximityGameState StateUpdatedEvent{get => _stateUpdatedEvent; set => _stateUpdatedEvent = value;}
    public int CellCount => _cells != null ? _cells.Length : ZeroCount;
    public int ColumnCount => ProximityGameState.Columns;
    public int RowCount => _rowCount;
    public VisualElement BoardGridElement => _boardGridElement;
    public string DisplayedNextTileText => _nextTilePreviewLabel != null ? _nextTilePreviewLabel.text : string.Empty;
    public float HoverBackgroundAlpha => _hoverBackgroundAlpha;
    public float HoverTextAlpha => _hoverTextAlpha;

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
      ReleaseCells();
    }

    public void BindPresenter()
    {
      UnbindPresenter();

      if(_stateUpdatedEvent == null) { return; }

      _presenter = new ProximityBoardPresenter(this , _stateUpdatedEvent);
      _presenter.Enable();
    }

    public void UnbindPresenter()
    {
      _presenter?.Dispose();
      _presenter = null;
    }

    public void InitialiseBoard(VisualElement rootContainer)
    {
      if(rootContainer == null) { return; }

      ReleaseCells();
      rootContainer.Clear();

      _rowCount = ProximityGameState.TotalCells / ProximityGameState.Columns;
      _cells = new ProximityCellElement[ProximityGameState.TotalCells];
      _hoveredCellIndex = NoHoveredCellIndex;

      var screenWrapper = new VisualElement { name = BoardRootName };
      screenWrapper.style.width = Length.Percent(FullPercent);
      screenWrapper.style.height = Length.Percent(FullPercent);
      screenWrapper.style.flexDirection = FlexDirection.Column;
      screenWrapper.style.alignItems = Align.Center;
      screenWrapper.style.justifyContent = Justify.Center;
      screenWrapper.style.backgroundColor = new StyleColor(_backdropColour);

      screenWrapper.Add(BuildNextTileHeader());
      screenWrapper.Add(BuildBoardGrid());

      rootContainer.Add(screenWrapper);
      _hasRenderedInitialState = false;
    }

    public ProximityCellElement GetCell(int index) { return _cells[index]; }

    public void SubmitCellSelection(byte cellIndex)
    {
      if(_cellSelectedEvent != null) { _cellSelectedEvent.Raise(cellIndex); }
    }

    public void HandleCellHoverEnter(byte cellIndex)
    {
      if(_cells == null || !_hasRenderedInitialState || cellIndex >= ProximityGameState.TotalCells) { return; }

      if(_hoveredCellIndex != NoHoveredCellIndex && _hoveredCellIndex != cellIndex && _lastRenderedState.Owners[_hoveredCellIndex] == ProximityGameState.EmptyOwner) { ApplyCellVisual(_cells[_hoveredCellIndex] , ProximityGameState.EmptyOwner , ProximityGameState.EmptyOwner); }

      _hoveredCellIndex = cellIndex;

      if(_lastRenderedState.Owners[cellIndex] != ProximityGameState.EmptyOwner) { return; }

      ApplyHoverPreview(_cells[cellIndex] , _lastRenderedState.ActivePlayerId , _lastRenderedState.NextTileValue);
    }

    public void HandleCellHoverLeave(byte cellIndex)
    {
      if(_hoveredCellIndex != cellIndex) { return; }

      _hoveredCellIndex = NoHoveredCellIndex;

      if(_cells == null || !_hasRenderedInitialState || cellIndex >= ProximityGameState.TotalCells) { return; }

      if(_lastRenderedState.Owners[cellIndex] == ProximityGameState.EmptyOwner) { ApplyCellVisual(_cells[cellIndex] , ProximityGameState.EmptyOwner , ProximityGameState.EmptyOwner); }
    }

    public void RenderState(in ProximityGameState state)
    {
      _hasReceivedState = true;

      if(_cells == null || _cells.Length != ProximityGameState.TotalCells)
      {
        _lastRenderedState = state;
        return;
      }

      bool hasNextTileOrPlayerChanged = !_hasRenderedInitialState || state.NextTileValue != _lastRenderedState.NextTileValue || state.ActivePlayerId != _lastRenderedState.ActivePlayerId;
      bool hasHoveredCellRedrawn = false;

      for(int i = 0 ; i < ProximityGameState.TotalCells ; i++)
      {
        byte owner = state.Owners[i];
        byte value = state.Values[i];

        if(!_hasRenderedInitialState || owner != _lastRenderedState.Owners[i] || value != _lastRenderedState.Values[i])
        {
          ApplyCellVisual(_cells[i] , owner , value);

          if(i == _hoveredCellIndex) { hasHoveredCellRedrawn = true; }
        }
      }

      if(hasNextTileOrPlayerChanged) { ApplyNextTilePreview(state.ActivePlayerId , state.NextTileValue); }

      _lastRenderedState = state;
      _hasRenderedInitialState = true;

      if(_hoveredCellIndex != NoHoveredCellIndex && state.Owners[_hoveredCellIndex] == ProximityGameState.EmptyOwner && (hasHoveredCellRedrawn || hasNextTileOrPlayerChanged)) { ApplyHoverPreview(_cells[_hoveredCellIndex] , state.ActivePlayerId , state.NextTileValue); }
    }

    private void HandleUIReload(PanelRenderer panelRenderer , VisualElement rootElement , int version)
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

    private VisualElement BuildNextTileHeader()
    {
      var headerRow = new VisualElement();
      headerRow.style.flexDirection = FlexDirection.Row;
      headerRow.style.alignItems = Align.Center;
      headerRow.style.marginBottom = HeaderSpacingPixels;

      var captionLabel = new Label(NextTileCaptionText);
      captionLabel.style.color = new StyleColor(_player2TextColour);
      captionLabel.style.fontSize = HeaderFontSize;
      captionLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
      captionLabel.style.marginRight = HeaderLabelMarginRightPixels;

      _nextTilePreviewLabel = new Label();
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
      
      if(!_showBuiltInNextTileHeader)
      {
        headerRow.style.display = DisplayStyle.None;
      }
      
      return headerRow;
    }

    private VisualElement BuildBoardGrid()
    {
      _boardGridElement = new VisualElement { name = BoardGridName };
      _boardGridElement.style.flexDirection = FlexDirection.Column;
      _boardGridElement.style.backgroundColor = new StyleColor(_boardFrameColour);
      _boardGridElement.style.paddingLeft = BoardFramePaddingPixels;
      _boardGridElement.style.paddingRight = BoardFramePaddingPixels;
      _boardGridElement.style.paddingTop = BoardFramePaddingPixels;
      _boardGridElement.style.paddingBottom = BoardFramePaddingPixels;
      _boardGridElement.style.borderTopLeftRadius = BoardFrameRadiusPixels;
      _boardGridElement.style.borderTopRightRadius = BoardFrameRadiusPixels;
      _boardGridElement.style.borderBottomLeftRadius = BoardFrameRadiusPixels;
      _boardGridElement.style.borderBottomRightRadius = BoardFrameRadiusPixels;

      for(int row = 0 ; row < _rowCount ; row++)
      {
        var rowElement = new VisualElement();
        rowElement.style.flexDirection = FlexDirection.Row;

        for(int col = 0 ; col < ProximityGameState.Columns ; col++)
        {
          int index = (row * ProximityGameState.Columns) + col;
          var cell = new ProximityCellElement((byte)index , this , _emptyCellColour , _emptyTextColour);
          _cells[index] = cell;
          rowElement.Add(cell);
        }

        _boardGridElement.Add(rowElement);
      }

      return _boardGridElement;
    }

    private void ApplyCellVisual(ProximityCellElement cell , byte owner , byte value)
    {
      if(owner == ProximityGameState.Player1Id) { cell.SetVisual(value , _player1Colour , _player1TextColour); }
      else if(owner == ProximityGameState.Player2Id) { cell.SetVisual(value , _player2Colour , _player2TextColour); }
      else { cell.SetVisual(ProximityGameState.EmptyOwner , _emptyCellColour , _emptyTextColour); }
    }

    private void ApplyHoverPreview(ProximityCellElement cell , byte activePlayerId , byte nextTileValue)
    {
      Color baseBackground = activePlayerId == ProximityGameState.Player2Id ? _player2Colour : _player1Colour;
      Color baseText = activePlayerId == ProximityGameState.Player2Id ? _player2TextColour : _player1TextColour;
      var previewBackground = new Color(baseBackground.r , baseBackground.g , baseBackground.b , _hoverBackgroundAlpha);
      var previewText = new Color(baseText.r , baseText.g , baseText.b , _hoverTextAlpha);

      cell.SetVisual(nextTileValue , previewBackground , previewText);
    }

    private void ApplyNextTilePreview(byte activePlayerId , byte nextTileValue)
    {
      if(_nextTilePreviewLabel == null) { return; }

      Color backgroundColour = activePlayerId == ProximityGameState.Player2Id ? _player2Colour : _player1Colour;
      Color textColour = activePlayerId == ProximityGameState.Player2Id ? _player2TextColour : _player1TextColour;

      _nextTilePreviewLabel.style.backgroundColor = new StyleColor(backgroundColour);
      _nextTilePreviewLabel.style.color = new StyleColor(textColour);
      _nextTilePreviewLabel.text = TileValueTextCache.GetLabel(nextTileValue);
    }

    private void ReleaseCells()
    {
      if(_cells == null) { return; }

      for(int i = 0 ; i < _cells.Length ; i++) { _cells[i]?.Release(); }
    }
  }
}