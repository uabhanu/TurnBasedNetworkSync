namespace Runtime.Presentation
{
  using System;
  using UnityEngine;

  public readonly struct SafeAreaInsets : IEquatable<SafeAreaInsets>
  {
    private const float ZeroPixels = 0f;

    public static readonly SafeAreaInsets Zero = new(ZeroPixels , ZeroPixels , ZeroPixels , ZeroPixels);

    public readonly float Left;
    public readonly float Right;
    public readonly float Top;
    public readonly float Bottom;

    public float HorizontalTotal => Left + Right;
    public float VerticalTotal => Top + Bottom;

    public SafeAreaInsets(float left , float right , float top , float bottom)
    {
      Left = left;
      Right = right;
      Top = top;
      Bottom = bottom;
    }

    public bool Equals(SafeAreaInsets other) => Left.Equals(other.Left) && Right.Equals(other.Right) && Top.Equals(other.Top) && Bottom.Equals(other.Bottom);

    public override bool Equals(object obj) => obj is SafeAreaInsets other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(Left , Right , Top , Bottom);

    public static bool operator ==(SafeAreaInsets left , SafeAreaInsets right) => left.Equals(right);

    public static bool operator !=(SafeAreaInsets left , SafeAreaInsets right) => !left.Equals(right);
  }

  public readonly struct ViewportLayoutMetrics : IEquatable<ViewportLayoutMetrics>
  {
    public readonly float PanelWidth;
    public readonly float PanelHeight;
    public readonly float UsableWidth;
    public readonly float UsableHeight;
    public readonly SafeAreaInsets SafeArea;
    public readonly bool IsCompact;
    public readonly bool IsPortrait;

    public ViewportLayoutMetrics(float panelWidth , float panelHeight , SafeAreaInsets safeArea , bool isCompact , bool isPortrait)
    {
      PanelWidth = panelWidth;
      PanelHeight = panelHeight;
      SafeArea = safeArea;
      UsableWidth = Mathf.Max(0f , panelWidth - safeArea.HorizontalTotal);
      UsableHeight = Mathf.Max(0f , panelHeight - safeArea.VerticalTotal);
      IsCompact = isCompact;
      IsPortrait = isPortrait;
    }

    public bool Equals(ViewportLayoutMetrics other) => PanelWidth.Equals(other.PanelWidth) && PanelHeight.Equals(other.PanelHeight) && SafeArea.Equals(other.SafeArea) && IsCompact == other.IsCompact && IsPortrait == other.IsPortrait;

    public override bool Equals(object obj) => obj is ViewportLayoutMetrics other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(PanelWidth , PanelHeight , SafeArea , IsCompact , IsPortrait);

    public static bool operator ==(ViewportLayoutMetrics left , ViewportLayoutMetrics right) => left.Equals(right);

    public static bool operator !=(ViewportLayoutMetrics left , ViewportLayoutMetrics right) => !left.Equals(right);
  }

  public readonly struct BoardLayoutMetrics : IEquatable<BoardLayoutMetrics>
  {
    public readonly float CellSizePixels;
    public readonly float CellHalfGapPixels;
    public readonly float CellFontSizePixels;
    public readonly float CellCornerRadiusPixels;
    public readonly float BoardFramePaddingPixels;
    public readonly float ReservedTopPixels;
    public readonly float ReservedBottomPixels;
    public readonly float HorizontalPaddingPixels;

    public BoardLayoutMetrics(float cellSizePixels , float cellHalfGapPixels , float cellFontSizePixels , float cellCornerRadiusPixels , float boardFramePaddingPixels , float reservedTopPixels , float reservedBottomPixels , float horizontalPaddingPixels)
    {
      CellSizePixels = cellSizePixels;
      CellHalfGapPixels = cellHalfGapPixels;
      CellFontSizePixels = cellFontSizePixels;
      CellCornerRadiusPixels = cellCornerRadiusPixels;
      BoardFramePaddingPixels = boardFramePaddingPixels;
      ReservedTopPixels = reservedTopPixels;
      ReservedBottomPixels = reservedBottomPixels;
      HorizontalPaddingPixels = horizontalPaddingPixels;
    }

    public bool Equals(BoardLayoutMetrics other) => CellSizePixels.Equals(other.CellSizePixels) && CellHalfGapPixels.Equals(other.CellHalfGapPixels) && CellFontSizePixels.Equals(other.CellFontSizePixels) && CellCornerRadiusPixels.Equals(other.CellCornerRadiusPixels) && BoardFramePaddingPixels.Equals(other.BoardFramePaddingPixels) && ReservedTopPixels.Equals(other.ReservedTopPixels) && ReservedBottomPixels.Equals(other.ReservedBottomPixels) && HorizontalPaddingPixels.Equals(other.HorizontalPaddingPixels);

    public override bool Equals(object obj) => obj is BoardLayoutMetrics other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(CellSizePixels , CellHalfGapPixels , CellFontSizePixels , CellCornerRadiusPixels , BoardFramePaddingPixels , ReservedTopPixels , ReservedBottomPixels , HorizontalPaddingPixels);

    public static bool operator ==(BoardLayoutMetrics left , BoardLayoutMetrics right) => left.Equals(right);

    public static bool operator !=(BoardLayoutMetrics left , BoardLayoutMetrics right) => !left.Equals(right);
  }

  public static class ResponsiveLayoutCalculator
  {
    public const float CompactHeightThresholdPixels = 540f;
    public const float CompactWidthThresholdPixels = 680f;
    public const float DefaultBoardFramePaddingPixels = 6f;
    public const float DefaultCellCornerRadiusPixels = 4f;
    public const float DefaultCellFontSizePixels = 26f;
    public const float DefaultCellHalfGapPixels = 2f;
    public const float DefaultCellSizePixels = 76f;

    private const float BuiltInHeaderReserveCompactPixels = 64f;
    private const float BuiltInHeaderReserveDesktopPixels = 84f;
    private const float CellCornerRadiusRatio = 0.06f;
    private const float CellFontSizeRatio = 0.35f;
    private const float CellHalfGapRatio = 0.03f;
    private const float CompactBoardFramePaddingPixels = 4f;
    private const float CompactBoardHorizontalPaddingPixels = 8f;
    private const float CompactHudBottomReservePixels = 68f;
    private const float CompactHudTopReservePixels = 104f;
    private const float DesktopBoardHorizontalPaddingPixels = 16f;
    private const float DesktopHudBottomReservePixels = 88f;
    private const float DesktopHudTopReservePixels = 136f;
    private const float DoubleMultiplier = 2f;
    private const float MaxSafeAreaRatioPerEdge = 0.25f;
    private const float MinCellCornerRadiusPixels = 2f;
    private const float MinCellFontSizePixels = 10f;
    private const float MinCellHalfGapPixels = 2f;
    private const float MinCellSizePixels = 16f;
    private const float MinDimensionPixels = 1f;
    private const float MinRatio = 0f;
    private const float ZeroPixels = 0f;

    public static readonly BoardLayoutMetrics DefaultBoardLayout = new(DefaultCellSizePixels , DefaultCellHalfGapPixels , DefaultCellFontSizePixels , DefaultCellCornerRadiusPixels , DefaultBoardFramePaddingPixels , ZeroPixels , ZeroPixels , ZeroPixels);

    public static SafeAreaInsets ComputeSafeAreaInsets(float panelWidth , float panelHeight , Rect screenSafeArea , int screenWidth , int screenHeight)
    {
      if(!IsValidPositiveDimension(panelWidth) || !IsValidPositiveDimension(panelHeight) || screenWidth <= 0 || screenHeight <= 0) { return SafeAreaInsets.Zero; }

      if(screenSafeArea.width <= ZeroPixels || screenSafeArea.height <= ZeroPixels) { return SafeAreaInsets.Zero; }

      float widthF = screenWidth;
      float heightF = screenHeight;

      float leftRatio = Mathf.Clamp(screenSafeArea.xMin / widthF , MinRatio , MaxSafeAreaRatioPerEdge);
      float rightRatio = Mathf.Clamp((widthF - screenSafeArea.xMax) / widthF , MinRatio , MaxSafeAreaRatioPerEdge);
      float bottomRatio = Mathf.Clamp(screenSafeArea.yMin / heightF , MinRatio , MaxSafeAreaRatioPerEdge);
      float topRatio = Mathf.Clamp((heightF - screenSafeArea.yMax) / heightF , MinRatio , MaxSafeAreaRatioPerEdge);

      return new(Mathf.Round(leftRatio * panelWidth) , Mathf.Round(rightRatio * panelWidth) , Mathf.Round(topRatio * panelHeight) , Mathf.Round(bottomRatio * panelHeight));
    }

    public static ViewportLayoutMetrics ComputeViewportMetrics(float panelWidth , float panelHeight , Rect screenSafeArea , int screenWidth , int screenHeight)
    {
      if(!IsValidPositiveDimension(panelWidth) || !IsValidPositiveDimension(panelHeight)) { return new(ZeroPixels , ZeroPixels , SafeAreaInsets.Zero , isCompact : false , isPortrait : false); }

      SafeAreaInsets insets = ComputeSafeAreaInsets(panelWidth , panelHeight , screenSafeArea , screenWidth , screenHeight);
      float usableWidth = Mathf.Max(ZeroPixels , panelWidth - insets.HorizontalTotal);
      float usableHeight = Mathf.Max(ZeroPixels , panelHeight - insets.VerticalTotal);
      bool isPortrait = usableHeight > usableWidth;
      bool isCompact = usableWidth < CompactWidthThresholdPixels || usableHeight < CompactHeightThresholdPixels;

      return new(panelWidth , panelHeight , insets , isCompact , isPortrait);
    }

    public static BoardLayoutMetrics ComputeBoardLayout(in ViewportLayoutMetrics viewport , int columns , int rows , bool showBuiltInHeader)
    {
      if(!IsValidPositiveDimension(viewport.PanelWidth) || !IsValidPositiveDimension(viewport.PanelHeight) || columns <= 0 || rows <= 0) { return DefaultBoardLayout; }

      float framePadding = viewport.IsCompact ? CompactBoardFramePaddingPixels : DefaultBoardFramePaddingPixels;
      float horizontalPadding = viewport.IsCompact ? CompactBoardHorizontalPaddingPixels : DesktopBoardHorizontalPaddingPixels;
      float reservedTop;
      float reservedBottom;

      if(showBuiltInHeader)
      {
        reservedTop = viewport.IsCompact ? BuiltInHeaderReserveCompactPixels : BuiltInHeaderReserveDesktopPixels;
        reservedBottom = viewport.IsCompact ? CompactBoardHorizontalPaddingPixels : DesktopBoardHorizontalPaddingPixels;
      }
      else
      {
        reservedTop = viewport.IsCompact ? CompactHudTopReservePixels : DesktopHudTopReservePixels;
        reservedBottom = viewport.IsCompact ? CompactHudBottomReservePixels : DesktopHudBottomReservePixels;
      }

      float availableWidth = Mathf.Max(MinDimensionPixels , viewport.UsableWidth - (DoubleMultiplier * horizontalPadding) - (DoubleMultiplier * framePadding));
      float availableHeight = Mathf.Max(MinDimensionPixels , viewport.UsableHeight - reservedTop - reservedBottom - (DoubleMultiplier * framePadding));

      float rawPitch = Mathf.Min(availableWidth / columns , availableHeight / rows);
      float halfGap = Mathf.Clamp(Mathf.Floor(rawPitch * CellHalfGapRatio) , MinCellHalfGapPixels , DefaultCellHalfGapPixels);
      float cellSize = Mathf.Clamp(Mathf.Floor(rawPitch - (DoubleMultiplier * halfGap)) , MinCellSizePixels , DefaultCellSizePixels);
      float fontSize = Mathf.Clamp(Mathf.Round(cellSize * CellFontSizeRatio) , MinCellFontSizePixels , DefaultCellFontSizePixels);
      float cornerRadius = Mathf.Clamp(Mathf.Round(cellSize * CellCornerRadiusRatio) , MinCellCornerRadiusPixels , DefaultCellCornerRadiusPixels);

      return new(cellSize , halfGap , fontSize , cornerRadius , framePadding , reservedTop , reservedBottom , horizontalPadding);
    }

    private static bool IsValidPositiveDimension(float value) => !float.IsNaN(value) && !float.IsInfinity(value) && value >= MinDimensionPixels;
  }
}