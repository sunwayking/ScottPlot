namespace ScottPlot.Plottables;

public class Heatmap(double[,] intensities) : IPlottable, IHasColorAxis
{
    const double DefaultCellSize = 1;

    /// <summary>
    /// Data values for the heatmap.
    /// <see cref="Update"/> must be called after changing this array or editing its values.
    /// </summary>
    public double[,] Intensities { get; set; } = intensities;

    public bool IsVisible { get; set; } = true;
    public IAxes Axes { get; set; } = new Axes();
    private IColormap _colormap { get; set; } = new Colormaps.Viridis();
    public IColormap Colormap
    {
        get { return _colormap; }
        set
        {
            _colormap = value;
            Update();
        }
    }

    /// <summary>
    /// Indicates position of the data point relative to the rectangle used to represent it.
    /// An alignment of upper right means the rectangle will appear to the lower left of the point itself.
    /// </summary>
    private Alignment _cellAlignment { get; set; } = Alignment.MiddleCenter;
    public Alignment CellAlignment
    {
        get { return _cellAlignment; }
        set
        {
            _cellAlignment = value;
            Update();
        }
    }

    /// <summary>
    /// If defined, the this rectangle sets the axis boundaries of heatmap data.
    /// Note that the actual heatmap area is 1 cell larger than this rectangle.
    /// Assign <see cref="Rectangle"/> to set the edges of the heatmap rectangle.
    /// </summary>
    private CoordinateRect? _extent;
    public CoordinateRect? Extent
    {
        get { return _extent; }
        set
        {
            _extent = value;
            Update();
        }
    }

    /// <summary>
    /// If defined, the heatmap will be rendered within the edges of this rectangle.
    /// </summary>
    public CoordinateRect? Rectangle
    {
        set
        {
            if (value is null)
            {
                Extent = null;
                return;
            }

            CoordinateRect rect = value.Value;
            if (HasNoCells)
            {
                Extent = rect;
                return;
            }

            double cellWidth = rect.Width / Width;
            double cellHeight = rect.Height / Height;
            double left = Width == 1
                ? rect.Left + Math.Abs(cellWidth) * CellAlignment.HorizontalFraction()
                : rect.Left + cellWidth / 2;
            double right = Width == 1
                ? rect.Right + Math.Abs(cellWidth) * CellAlignment.HorizontalFraction()
                : rect.Right - cellWidth / 2;
            double bottom = Height == 1
                ? rect.Bottom + Math.Abs(cellHeight) * CellAlignment.VerticalFraction()
                : rect.Bottom + cellHeight / 2;
            double top = Height == 1
                ? rect.Top + Math.Abs(cellHeight) * CellAlignment.VerticalFraction()
                : rect.Top - cellHeight / 2;

            Extent = new(
                left,
                right,
                bottom,
                top);
        }
    }

    /// <summary>
    /// If defined, the this rectangle sets the axis boundaries of heatmap data.
    /// Note that the actual heatmap area is 1 cell larger than this rectangle.
    /// </summary>
    public CoordinateRect? Position { get => Extent; set => Extent = value; }

    /// <summary>
    /// This variable controls whether row 0 of the 2D source array is the top or bottom of the heatmap.
    /// When set to false (default), row 0 is the top of the heatmap.
    /// When set to true, row 0 of the source data will be displayed at the bottom.
    /// </summary>
    private bool _flipRows = false;
    public bool FlipVertically
    {
        get { return _flipRows; }
        set
        {
            _flipRows = value;
            Update();
        }
    }

    /// <summary>
    /// This variable controls whether the first sample in each column of the 2D source array is the left or right of the heatmap.
    /// When set to false (default), sample 0 is the left of the heatmap.
    /// When set to true, sample 0 of the source data will be displayed at the right.
    /// </summary>
    private bool _flipColumns = false;
    public bool FlipHorizontally
    {
        get { return _flipColumns; }
        set
        {
            _flipColumns = value;
            Update();
        }
    }

    public bool FlipColumns { get => FlipHorizontally; set => FlipHorizontally = value; }
    public bool FlipRows { get => FlipVertically; set => FlipVertically = value; }

    /// <summary>
    /// If true, pixels in the final image will be interpolated to give the heatmap a smooth appearance.
    /// If false, the heatmap will appear as individual rectangles with sharp edges.
    /// </summary>
    private bool _smooth { get; set; } = false;
    public bool Smooth
    {
        get { return _smooth; }
        set
        {
            _smooth = value;
            Update();
        }
    }

    /// <summary>
    /// Actual extent of the heatmap bitmap after alignment has been applied
    /// </summary>
    public CoordinateRect GetAlignedExtent()
    {
        if (HasNoCells)
            return CoordinateRect.Empty;

        double xOffset = Math.Abs(CellWidth) * CellAlignment.HorizontalFraction();
        double yOffset = Math.Abs(CellHeight) * CellAlignment.VerticalFraction();
        Coordinates cellOffset = new(-xOffset, -yOffset);
        return GetExtentOrDefault().WithTranslation(cellOffset);
    }

    /// <summary>
    /// Extent used at render time.
    /// Supplies the user-provided extent if available, 
    /// otherwise a heatmap centered at the origin with cell size 1.
    /// </summary>
    private CoordinateRect GetExtentOrDefault()
    {
        if (Extent.HasValue)
        {
            var extent = Extent.Value;
            //user will provide the extends to the data. The image will be one cell wider and taller so we need to add that on (it is being added on in teh default case).
            double cellwidth = GetCellSize(extent.Left, extent.Right, Width);
            double cellheight = GetCellSize(extent.Bottom, extent.Top, Height);
            extent.Right = GetUnalignedEnd(extent.Left, extent.Right, Width, cellwidth);
            extent.Top = GetUnalignedEnd(extent.Bottom, extent.Top, Height, cellheight);

            return extent;
        }

        return new CoordinateRect(
            left: 0,
            right: Width,
            bottom: 0,
            top: Height);
    }

    private static double GetCellSize(double start, double end, int cellCount)
    {
        if (cellCount <= 0)
            return 0;

        if (cellCount == 1)
        {
            double cellSize = end - start;
            return cellSize == 0 ? DefaultCellSize : cellSize;
        }

        return (end - start) / (cellCount - 1);
    }

    private static double GetUnalignedEnd(double start, double end, int cellCount, double cellSize)
    {
        if (cellCount <= 0)
            return start;

        if (cellCount == 1)
            return start + cellSize;

        return end + cellSize;
    }

    /// <summary>
    /// Width of a single cell from the heatmap (in coordinate units)
    /// </summary>
    public double CellWidth
    {
        get
        {
            return Width == 0 ? 0 : GetExtentOrDefault().Width / Width;
        }
        set
        {
            var rect = GetExtentOrDefault();
            double left = rect.Left;
            double right = rect.Left + value * Width;
            double bottom = rect.Bottom;
            double top = rect.Top;
            Extent = new(left, right, bottom, top);
        }
    }

    /// <summary>
    /// Height of a single cell from the heatmap (in coordinate units)
    /// </summary>
    public double CellHeight
    {
        get
        {
            return Height == 0 ? 0 : GetExtentOrDefault().Height / Height;
        }
        set
        {
            var rect = GetExtentOrDefault();
            double left = rect.Left;
            double right = rect.Right;
            double bottom = rect.Bottom;
            double top = rect.Bottom + value * Height;
            Extent = new(left, right, bottom, top);
        }
    }

    /// <summary>
    /// Defines what color will be used to fill cells containing NaN.
    /// </summary>
    public Color NaNCellColor
    {
        get => _NaNCellColor;
        set
        {
            _NaNCellColor = value;
            Update();
        }
    }
    private Color _NaNCellColor = Colors.Transparent;

    private byte[,]? _alphaMap;

    /// <summary>
    /// If present, this array defines transparency for each cell in the heatmap.
    /// Values range from 0 (transparent) through 255 (opaque).
    /// </summary>
    public byte[,]? AlphaMap
    {
        get => _alphaMap;
        set
        {
            if (value?.GetLength(0) != Height)
                throw new Exception("AlphaMap height must match the height of the Intensity map.");

            if (value?.GetLength(1) != Width)
                throw new Exception("AlphaMap width must match the width of the Intensity map.");

            _alphaMap = value;

            Update();
        }
    }

    private double _Opacity = 1;

    /// <summary>
    /// Controls the opacity of the entire heatmap from 0 (transparent) to 1 (opaque)
    /// </summary>
    public double Opacity
    {
        get => _Opacity;
        set
        {
            _Opacity = NumericConversion.Clamp(value, 0, 1);
            Update();
        }
    }

    /// <summary>
    /// Height of the heatmap data (rows)
    /// </summary>
    int Height => Intensities.GetLength(0);

    /// <summary>
    /// Width of the heatmap data (columns)
    /// </summary>
    int Width => Intensities.GetLength(1);

    bool HasNoCells => Height == 0 || Width == 0;

    /// <summary>
    /// Generated and stored when <see cref="Update"/> is called
    /// </summary>
    private Color[] CellColors = null!;

    /// <summary>
    /// Generated and stored when <see cref="Update"/> is called
    /// </summary>
    private uint[] PremultipliedCellColors = null!;

    /// <summary>
    /// Generated and stored when calling <see cref="Render"/>,
    /// and cleared when calling <see cref="Update"/> due to updates.
    /// </summary>
    private SKBitmap? Bitmap = null;

    /// <summary>
    /// Change this to customize how heatmap values are rendered
    /// </summary>
    public IRenderStrategy RenderStrategy { get; set; } = new RenderStrategies.Bitmap();

    ~Heatmap()
    {
        Bitmap?.Dispose();
    }

    /// <summary>
    /// Return heatmap as an array of ARGB values,
    /// scaled according to the heatmap setting,
    /// and in the order necessary to create a bitmap.
    /// </summary>
    private Color[] GetCellColors()
    {
        Range range = ManualRange ?? DataRange;
        Color[] colors = new Color[Intensities.Length];

        // the XOR here disables flipping when the flip property and the extent is inverted.
        CoordinateRect rect = GetExtentOrDefault();
        bool FlipY = FlipVertically ^ rect.IsInvertedY;
        bool FlipX = FlipHorizontally ^ rect.IsInvertedX;

        for (int y = 0; y < Height; y++)
        {
            int rowOffset = FlipY ? (Height - 1 - y) * Width : y * Width;
            for (int x = 0; x < Width; x++)
            {
                int xIndex = FlipX ? (Width - 1 - x) : x;

                // Make NaN cells transparent
                if (double.IsNaN(Intensities[y, xIndex]))
                {
                    colors[rowOffset + x] = NaNCellColor;
                    continue;
                }

                Color cellColor = Colormap.GetColor(Intensities[y, xIndex], range);

                if (AlphaMap is not null)
                    cellColor = cellColor.WithAlpha(AlphaMap[y, xIndex]);

                if (Opacity != 1)
                    cellColor = cellColor.WithAlpha((byte)(cellColor.Alpha * Opacity));

                colors[rowOffset + x] = cellColor;
            }
        }

        return colors;
    }

    /// <summary>
    /// Regenerate the image using the present settings and data in <see cref="Intensities"/>
    /// </summary>
    public void Update()
    {
        DataRange = GetDataRangeOrDefault();
        CellColors = GetCellColors();
        PremultipliedCellColors = CellColors.Select(x => x.PremultipliedARGB).ToArray();
        Bitmap?.Dispose();
        Bitmap = null;
    }

    private Range GetDataRangeOrDefault()
    {
        if (HasNoCells)
            return new Range(0, 1);

        double min = double.PositiveInfinity;
        double max = double.NegativeInfinity;

        foreach (double value in Intensities)
        {
            if (double.IsNaN(value))
                continue;

            min = Math.Min(min, value);
            max = Math.Max(max, value);
        }

        return NumericConversion.AreReal(min, max)
            ? new Range(min, max)
            : new Range(0, 1);
    }

    public AxisLimits GetAxisLimits()
    {
        if (HasNoCells)
            return AxisLimits.NoLimits;

        return new(GetAlignedExtent());
    }

    /// <summary>
    /// Return the position in the array beneath the given point
    /// </summary>
    public (int x, int y) GetIndexes(Coordinates coordinates)
    {
        if (HasNoCells)
            return (-1, -1);

        CoordinateRect rect = GetAlignedExtent();

        double distanceFromLeft = coordinates.X - rect.Left;
        int xIndex = (int)Math.Floor(distanceFromLeft / CellWidth);

        double distanceFromTop = rect.Top - coordinates.Y;
        int yIndex = (int)Math.Floor(distanceFromTop / CellHeight);

        CoordinateRect unalignedExtent = GetExtentOrDefault();
        if (FlipHorizontally ^ unalignedExtent.IsInvertedX)
            xIndex = Width - 1 - xIndex;

        if (FlipVertically ^ unalignedExtent.IsInvertedY)
            yIndex = Height - 1 - yIndex;

        return (xIndex, yIndex);
    }

    /// <summary>
    /// Return the value of the cell beneath the given point.
    /// Returns NaN if the point is outside the heatmap area.
    /// </summary>
    public double GetValue(Coordinates coordinates)
    {
        CoordinateRect rect = GetAlignedExtent();

        if (!rect.Contains(coordinates))
            return double.NaN;

        (int xIndex, int yIndex) = GetIndexes(coordinates);

        if (xIndex < 0 || xIndex >= Width || yIndex < 0 || yIndex >= Height)
            return double.NaN;

        return Intensities[yIndex, xIndex];
    }

    public IEnumerable<LegendItem> LegendItems => Enumerable.Empty<LegendItem>();

    public Range GetRange()
    {
        if (CellColors is null)
            Update();

        return ManualRange ?? DataRange;
    }

    /// <summary>
    /// Range of values spanned by the data the last time it was updated
    /// </summary>
    public Range DataRange { get; private set; }


    /// <summary>
    /// If supplied, the colormap will span this range of values
    /// </summary>
    public Range? ManualRange
    {
        get => _ManualRange;
        set
        {
            _ManualRange = value;
            Update();
        }
    }
    private Range? _ManualRange = null;

    public virtual void Render(RenderPack rp)
    {
        if (HasNoCells)
            return;

        if (CellColors is null)
        {
            // Updating is required before rendering to update colors, generate bitmap, etc.
            // If not called manually before the first render it gets called automatically.
            Update();
        }

        RenderStrategy.Render(rp, this);
    }

    public interface IRenderStrategy
    {
        void Render(RenderPack rp, Heatmap hm);
    }

    public static class RenderStrategies
    {
        /// <summary>
        /// Create a bitmap in memory sized the same as the heatmap data, 
        /// fill its pixels with colors according to the data and colormap,
        /// then render the heatmap as an image. This enables features like
        /// smoothing on most (but not all) platforms.
        /// </summary>
        public class Bitmap() : IRenderStrategy
        {
            public void Render(RenderPack rp, Heatmap hm)
            {
                hm.Bitmap ??= Drawing.BitmapFromArgbs(hm.PremultipliedCellColors, hm.Width, hm.Height);

                // disable anti-aliasing for crisp edges
                rp.Paint.IsAntialias = hm.Smooth;

                // filter controls resize anti-aliasing
                rp.Paint.ResizeFilter = hm.Smooth ? ResizeFilter.Bicubic : ResizeFilter.NearestNeighbor;

                PixelRect rect = hm.Axes.GetPixelRect(hm.GetAlignedExtent());
                Drawing.DrawImage(rp.Canvas, hm.Bitmap, rect, rp.Paint);
            }
        }

        /// <summary>
        /// Render cells as a distinct rectangles instead of pixels on a single bitmap.
        /// This is very inefficient, but may be required for some platforms (like SVG)
        /// where low-pixel bitmaps are rendered with smoothing by default.
        /// </summary>
        public class Rectangles : IRenderStrategy
        {
            readonly FillStyle FillStyle = new() { AntiAlias = false };

            public void Render(RenderPack rp, Heatmap hm)
            {
                CoordinateRect rect = hm.GetAlignedExtent();
                for (int h = 0; h < hm.Height; h++)
                {
                    var offsetY = (hm.Height - 1 - h) * hm.CellHeight;
                    for (int w = 0; w < hm.Width; w++)
                    {
                        double offsetX = w * hm.CellWidth;
                        PixelRect cellRect = hm.Axes.GetPixelRect(new(
                            rect.Left + offsetX,
                            rect.Left + offsetX + hm.CellWidth,
                            rect.Bottom + offsetY,
                            rect.Bottom + offsetY + hm.CellHeight));
                        FillStyle.Color = hm.CellColors[h * hm.Width + w];
                        Drawing.FillRectangle(rp.Canvas, cellRect, rp.Paint, FillStyle);
                    }
                }
            }
        }
    }
}
