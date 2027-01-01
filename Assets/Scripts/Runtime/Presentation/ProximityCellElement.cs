namespace Runtime.Presentation
{
  using State;
  using System;
  using UnityEngine;
  using UnityEngine.UIElements;

  public sealed class ProximityCellElement : Button
  {
    private const float ArmedBorderWidthPixels = 2f;
    private const float CellCornerRadiusPixels = 4f;
    private const float CellFontSize = 26f;
    private const float CellHalfGapPixels = 2f;
    private const float CellSizePixels = 76f;
    private const byte WarmUpTileValue = 1;
    private const float ZeroPixels = 0f;

    private readonly byte _cellIndex;
    private readonly ProximityBoardView _ownerView;
    private readonly EventCallback<PointerCancelEvent> _pointerCancelCallback;
    private readonly EventCallback<PointerDownEvent> _pointerDownCallback;
    private readonly EventCallback<PointerEnterEvent> _pointerEnterCallback;
    private readonly EventCallback<PointerLeaveEvent> _pointerLeaveCallback;
    private readonly EventCallback<PointerUpEvent> _pointerUpCallback;

    private bool _isTouchArmed;
    private bool _lastPointerWasTouch;

    public byte CellIndex => _cellIndex;
    public string DisplayedText => text;
    public Color DisplayedBackgroundColour => style.backgroundColor.value;
    public Color DisplayedTextColour => style.color.value;
    public bool IsTouchArmed => _isTouchArmed;

    public ProximityCellElement(byte cellIndex , ProximityBoardView ownerView , Color initialBackground , Color initialTextColour)
    {
      _cellIndex = cellIndex;
      _ownerView = ownerView;
      _pointerCancelCallback = HandlePointerCancel;
      _pointerDownCallback = HandlePointerDown;
      _pointerEnterCallback = HandlePointerEnter;
      _pointerLeaveCallback = HandlePointerLeave;
      _pointerUpCallback = HandlePointerUp;

      focusable = false;

      ApplyMetrics(CellSizePixels , CellHalfGapPixels , CellFontSize , CellCornerRadiusPixels);
      style.flexGrow = ZeroPixels;
      style.flexShrink = ZeroPixels;
      style.overflow = Overflow.Hidden;
      style.whiteSpace = WhiteSpace.NoWrap;
      style.paddingLeft = ZeroPixels;
      style.paddingRight = ZeroPixels;
      style.paddingTop = ZeroPixels;
      style.paddingBottom = ZeroPixels;
      SetTouchArmed(false , Color.clear);
      style.backgroundImage = new StyleBackground(StyleKeyword.None);
      style.unityTextAlign = TextAnchor.MiddleCenter;
      style.unityFontStyleAndWeight = FontStyle.Bold;

      SetVisual(WarmUpTileValue , initialBackground , initialTextColour);
      SetVisual(ProximityGameState.EmptyOwner , initialBackground , initialTextColour);

      clicked += HandleClicked;
      RegisterCallback<PointerDownEvent>(_pointerDownCallback , TrickleDown.TrickleDown);
      RegisterCallback<PointerUpEvent>(_pointerUpCallback , TrickleDown.TrickleDown);
      RegisterCallback<PointerCancelEvent>(_pointerCancelCallback);
      RegisterCallback<PointerEnterEvent>(_pointerEnterCallback);
      RegisterCallback<PointerLeaveEvent>(_pointerLeaveCallback);
    }

    public void ApplyMetrics(float cellSizePixels , float halfGapPixels , float fontSizePixels , float cornerRadiusPixels)
    {
      style.width = cellSizePixels;
      style.height = cellSizePixels;
      style.minWidth = cellSizePixels;
      style.maxWidth = cellSizePixels;
      style.minHeight = cellSizePixels;
      style.maxHeight = cellSizePixels;
      style.marginLeft = halfGapPixels;
      style.marginRight = halfGapPixels;
      style.marginTop = halfGapPixels;
      style.marginBottom = halfGapPixels;
      style.fontSize = fontSizePixels;
      style.borderTopLeftRadius = cornerRadiusPixels;
      style.borderTopRightRadius = cornerRadiusPixels;
      style.borderBottomLeftRadius = cornerRadiusPixels;
      style.borderBottomRightRadius = cornerRadiusPixels;
    }

    public void SetVisual(byte tileValue , Color backgroundColour , Color textColour)
    {
      style.backgroundColor = new StyleColor(backgroundColour);
      style.color = new StyleColor(textColour);
      text = TileValueTextCache.GetLabel(tileValue);
    }

    public void SetTouchArmed(bool isArmed , Color armedBorderColour)
    {
      _isTouchArmed = isArmed;
      float borderWidth = isArmed ? ArmedBorderWidthPixels : ZeroPixels;
      style.borderLeftWidth = borderWidth;
      style.borderRightWidth = borderWidth;
      style.borderTopWidth = borderWidth;
      style.borderBottomWidth = borderWidth;

      if(!isArmed) { return; }

      StyleColor borderColour = new(armedBorderColour);
      style.borderLeftColor = borderColour;
      style.borderRightColor = borderColour;
      style.borderTopColor = borderColour;
      style.borderBottomColor = borderColour;
    }

    public void InvokeClick()
    {
      _lastPointerWasTouch = false;
      HandleClicked();
    }

    public void InvokeTouchTap()
    {
      _lastPointerWasTouch = true;
      HandleClicked();
    }

    public void InvokePointerEnter() { _ownerView?.HandleCellHoverEnter(_cellIndex); }

    public void InvokePointerLeave() { _ownerView?.HandleCellHoverLeave(_cellIndex); }

    public void Release()
    {
      clicked -= HandleClicked;
      UnregisterCallback<PointerDownEvent>(_pointerDownCallback , TrickleDown.TrickleDown);
      UnregisterCallback<PointerUpEvent>(_pointerUpCallback , TrickleDown.TrickleDown);
      UnregisterCallback<PointerCancelEvent>(_pointerCancelCallback);
      UnregisterCallback<PointerEnterEvent>(_pointerEnterCallback);
      UnregisterCallback<PointerLeaveEvent>(_pointerLeaveCallback);
    }

    private void HandleClicked()
    {
      bool isTouch = _lastPointerWasTouch;
      _lastPointerWasTouch = false;

      if(isTouch) { _ownerView?.HandleTouchCellTap(_cellIndex); }
      else { _ownerView?.SubmitCellSelection(_cellIndex); }
    }

    private void HandlePointerDown(PointerDownEvent evt) => _lastPointerWasTouch = IsTouchPointer(evt.pointerType);

    private void HandlePointerUp(PointerUpEvent evt) => _lastPointerWasTouch = IsTouchPointer(evt.pointerType);

    private void HandlePointerCancel(PointerCancelEvent _) => _lastPointerWasTouch = false;

    private void HandlePointerEnter(PointerEnterEvent evt)
    {
      if(IsTouchPointer(evt.pointerType)) { return; }

      _ownerView?.HandleCellHoverEnter(_cellIndex);
    }

    private void HandlePointerLeave(PointerLeaveEvent evt)
    {
      if(IsTouchPointer(evt.pointerType)) { return; }

      _ownerView?.HandleCellHoverLeave(_cellIndex);
    }

    private static bool IsTouchPointer(string pointerType) => string.Equals(pointerType , UnityEngine.UIElements.PointerType.touch , StringComparison.Ordinal) || string.Equals(pointerType , UnityEngine.UIElements.PointerType.pen , StringComparison.Ordinal);
  }
}