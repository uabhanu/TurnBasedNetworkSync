namespace Runtime.Presentation
{
  using State;
  using UnityEngine;
  using UnityEngine.UIElements;

  public sealed class ProximityCellElement : Button
  {
    private const float ZeroPixels = 0f;
    private const float CellSizePixels = 76f;
    private const float CellHalfGapPixels = 2f;
    private const float CellCornerRadiusPixels = 4f;
    private const float CellFontSize = 26f;
    private const byte WarmUpTileValue = 1;

    private readonly byte _cellIndex;
    private readonly ProximityBoardView _ownerView;
    private readonly EventCallback<PointerEnterEvent> _pointerEnterCallback;
    private readonly EventCallback<PointerLeaveEvent> _pointerLeaveCallback;

    public byte CellIndex => _cellIndex;
    public string DisplayedText => text;
    public Color DisplayedBackgroundColour => style.backgroundColor.value;
    public Color DisplayedTextColour => style.color.value;

    public ProximityCellElement(byte cellIndex , ProximityBoardView ownerView , Color initialBackground , Color initialTextColour)
    {
      _cellIndex = cellIndex;
      _ownerView = ownerView;
      _pointerEnterCallback = HandlePointerEnter;
      _pointerLeaveCallback = HandlePointerLeave;

      focusable = false;

      style.width = CellSizePixels;
      style.height = CellSizePixels;
      style.marginLeft = CellHalfGapPixels;
      style.marginRight = CellHalfGapPixels;
      style.marginTop = CellHalfGapPixels;
      style.marginBottom = CellHalfGapPixels;
      style.paddingLeft = ZeroPixels;
      style.paddingRight = ZeroPixels;
      style.paddingTop = ZeroPixels;
      style.paddingBottom = ZeroPixels;
      style.borderLeftWidth = ZeroPixels;
      style.borderRightWidth = ZeroPixels;
      style.borderTopWidth = ZeroPixels;
      style.borderBottomWidth = ZeroPixels;
      style.borderTopLeftRadius = CellCornerRadiusPixels;
      style.borderTopRightRadius = CellCornerRadiusPixels;
      style.borderBottomLeftRadius = CellCornerRadiusPixels;
      style.borderBottomRightRadius = CellCornerRadiusPixels;
      style.backgroundImage = new StyleBackground(StyleKeyword.None);
      style.unityTextAlign = TextAnchor.MiddleCenter;
      style.unityFontStyleAndWeight = FontStyle.Bold;
      style.fontSize = CellFontSize;

      SetVisual(WarmUpTileValue , initialBackground , initialTextColour);
      SetVisual(ProximityGameState.EmptyOwner , initialBackground , initialTextColour);

      clicked += HandleClicked;
      RegisterCallback<PointerEnterEvent>(_pointerEnterCallback);
      RegisterCallback<PointerLeaveEvent>(_pointerLeaveCallback);
    }

    public void SetVisual(byte tileValue , Color backgroundColour , Color textColour)
    {
      style.backgroundColor = new StyleColor(backgroundColour);
      style.color = new StyleColor(textColour);
      text = TileValueTextCache.GetLabel(tileValue);
    }

    public void InvokeClick() { HandleClicked(); }

    public void InvokePointerEnter() { _ownerView?.HandleCellHoverEnter(_cellIndex); }

    public void InvokePointerLeave() { _ownerView?.HandleCellHoverLeave(_cellIndex); }

    public void Release()
    {
      clicked -= HandleClicked;
      UnregisterCallback<PointerEnterEvent>(_pointerEnterCallback);
      UnregisterCallback<PointerLeaveEvent>(_pointerLeaveCallback);
    }

    private void HandleClicked() { _ownerView?.SubmitCellSelection(_cellIndex); }

    private void HandlePointerEnter(PointerEnterEvent _) { _ownerView?.HandleCellHoverEnter(_cellIndex); }

    private void HandlePointerLeave(PointerLeaveEvent _) { _ownerView?.HandleCellHoverLeave(_cellIndex); }
  }
}