using Avalonia;
using Avalonia.Skia;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Threading;
using SkiaSharp;

using Controls = Avalonia.Controls;
using Avalonia.Interactivity;
using System.Collections.Generic;
using System.Threading;

namespace ScottPlot.Avalonia;

public class AvaPlot : Controls.Control, IPlotControl
{
    public Plot Plot { get; internal set; }
    public IMultiplot Multiplot { get; set; }
    public IPlotMenu? Menu { get; set; }
    public Interactivity.UserInputProcessor UserInputProcessor { get; }

    public GRContext? GRContext => null;

    /// <summary>
    /// Prevent mouse wheel events from bubbling up to parent controls (e.g., ScrollViewer)
    /// </summary>
    public bool HandleMouseWheelEvent { get; set; } = true;

    /// <summary>
    /// Prevent pointer press, move, and release events from bubbling to parent controls.
    /// This is disabled by default because applications often subscribe to AvaPlot pointer events.
    /// </summary>
    public bool HandlePointerEvents { get; set; } = false;

    /// <summary>
    /// Enables Avalonia touch gestures such as pinch zoom, touch double-tap autoscale, and long-press context menus.
    /// </summary>
    public bool EnableTouchGestures { get; set; } = true;

    /// <summary>
    /// Prevent handled touch gesture events from bubbling to parent controls.
    /// </summary>
    public bool HandleTouchGestureEvents { get; set; } = true;

    public float DisplayScale { get; set; }

    private int RefreshQueued = 0;
    private long RenderVersion = 0;
    private double PreviousPinchScale = 1;
    private readonly HashSet<int> ActiveTouchPointers = new();
    private bool SuppressTouchHolding = false;

    public AvaPlot()
    {
        Plot = new() { PlotControl = this };
        Multiplot = new Multiplot(Plot);
        ClipToBounds = true;
        DisplayScale = DetectDisplayScale();
        UserInputProcessor = new(this);
        Menu = new AvaPlotMenu(this);
        Focusable = true; // Required for keyboard events
        InputElement.SetIsHoldingEnabled(this, true);
        GestureRecognizers.Add(new PinchGestureRecognizer());
        Pinch += OnPinch;
        PinchEnded += OnPinchEnded;
        Refresh();
    }

    private class CustomDrawOp : ICustomDrawOperation
    {
        private readonly IMultiplot Multiplot;
        private readonly long RenderVersion;

        public Rect Bounds { get; }
        public bool HitTest(Point p) => true;
        public bool Equals(ICustomDrawOperation? other)
        {
            return other is CustomDrawOp op
                && op.Bounds == Bounds
                && ReferenceEquals(op.Multiplot, Multiplot)
                && op.RenderVersion == RenderVersion;
        }

        public CustomDrawOp(Rect bounds, IMultiplot multiplot, long renderVersion)
        {
            Multiplot = multiplot;
            Bounds = bounds;
            RenderVersion = renderVersion;
        }

        public void Dispose()
        {
            // No-op
        }

        public void Render(ImmediateDrawingContext context)
        {
            var leaseFeature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
            if (leaseFeature is null) return;

            using var lease = leaseFeature.Lease();
            PixelRect rect = new(0, (float)Bounds.Width, (float)Bounds.Height, 0);

            using SKAutoCanvasRestore _ = new(lease.SkCanvas, false);
            lease.SkCanvas.SaveLayer();
            Multiplot.Render(lease.SkCanvas, rect);
        }
    }

    public override void Render(DrawingContext context)
    {
        Rect controlBounds = new(Bounds.Size);
        CustomDrawOp customDrawOp = new(controlBounds, Multiplot, Interlocked.Read(ref RenderVersion));
        context.Custom(customDrawOp);
    }

    public void Reset()
    {
        Plot plot = new() { PlotControl = this };
        Reset(plot);
    }

    public void Reset(Plot plot)
    {
        Plot oldPlot = Plot;
        Plot = plot;
        oldPlot?.Dispose();
        Multiplot.Reset(plot);
    }

    public void Refresh()
    {
        if (Interlocked.Exchange(ref RefreshQueued, 1) == 1)
            return;

        Interlocked.Increment(ref RenderVersion);

        Dispatcher.UIThread.InvokeAsync(() =>
        {
            try
            {
                InvalidateVisual();
            }
            finally
            {
                Interlocked.Exchange(ref RefreshQueued, 0);
            }
        }, DispatcherPriority.Background);
    }

    public void ShowContextMenu(Pixel position)
    {
        Menu?.ShowContextMenu(position);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        Focus();
        TrackTouchPointer(e);
        Pixel pixel = e.ToPixel(this);
        PointerUpdateKind kind = e.GetCurrentPoint(this).Properties.PointerUpdateKind;
        UserInputProcessor.ProcessMouseDown(pixel, kind, e.KeyModifiers);
        e.Pointer.Capture(this);
        e.Handled = e.Handled || HandlePointerEvents;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        Pixel pixel = e.ToPixel(this);
        PointerUpdateKind kind = e.GetCurrentPoint(this).Properties.PointerUpdateKind;
        UserInputProcessor.ProcessMouseUp(pixel, kind, e.KeyModifiers);

        UntrackTouchPointer(e);
        e.Pointer.Capture(null);
        e.Handled = e.Handled || HandlePointerEvents;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        Pixel pixel = e.ToPixel(this);
        UserInputProcessor.ProcessMouseMove(pixel, e.KeyModifiers);
        e.Handled = e.Handled || HandlePointerEvents;
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        Pixel pixel = e.ToPixel(this);
        float delta = (float)e.Delta.Y; // This is now the correct behavior even if shift is held, see https://github.com/AvaloniaUI/Avalonia/pull/8628

        if (delta != 0)
        {
            UserInputProcessor.ProcessMouseWheel(pixel, delta, e.KeyModifiers);
        }

        e.Handled = HandleMouseWheelEvent;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        UntrackTouchPointer(e.Pointer);
        UserInputProcessor.ProcessLostFocus();
    }

    protected override void OnDoubleTapped(TappedEventArgs e)
    {
        base.OnDoubleTapped(e);

        if (!EnableTouchGestures || !UserInputProcessor.IsEnabled || !e.Pointer.Type.IsTouchOrPen())
            return;

        Pixel pixel = e.ToPixel(this);
        Plot? plot = this.GetPlotAtPixel(pixel);
        if (plot is null)
            return;

        Interactivity.MouseAxisManipulation.AutoScale(plot, pixel, false);
        Refresh();
        e.Handled = e.Handled || HandleTouchGestureEvents;
    }

    protected override void OnHolding(HoldingRoutedEventArgs e)
    {
        base.OnHolding(e);

        if (!EnableTouchGestures || !UserInputProcessor.IsEnabled || !e.PointerType.IsTouchOrPen())
            return;

        if (e.HoldingState != HoldingState.Started)
            return;

        if (SuppressTouchHolding)
        {
            e.Handled = e.Handled || HandleTouchGestureEvents;
            return;
        }

        ShowContextMenu(e.Position.ToPixel());
        e.Handled = e.Handled || HandleTouchGestureEvents;
    }

    private void OnPinch(object? sender, PinchEventArgs e)
    {
        if (!EnableTouchGestures || !UserInputProcessor.IsEnabled)
            return;

        SuppressTouchHolding = true;

        if (e.Scale <= 0 || double.IsNaN(e.Scale) || double.IsInfinity(e.Scale))
        {
            e.Handled = e.Handled || HandleTouchGestureEvents;
            return;
        }

        double scale = e.Scale / PreviousPinchScale;
        PreviousPinchScale = e.Scale;

        if (scale <= 0 || double.IsNaN(scale) || double.IsInfinity(scale))
        {
            e.Handled = e.Handled || HandleTouchGestureEvents;
            return;
        }

        Pixel pixel = e.ScaleOrigin.ToPixel();
        Plot? plot = this.GetPlotAtPixel(pixel);
        if (plot is null)
            return;

        Interactivity.MouseAxisManipulation.MouseWheelZoom(plot, scale, scale, pixel, false);
        Refresh();
        e.Handled = e.Handled || HandleTouchGestureEvents;
    }

    private void OnPinchEnded(object? sender, PinchEndedEventArgs e)
    {
        ResetPinchState();
        e.Handled = e.Handled || HandleTouchGestureEvents;
    }

    private void TrackTouchPointer(PointerEventArgs e)
    {
        if (e.Pointer.Type.IsTouchOrPen())
        {
            ActiveTouchPointers.Add(e.Pointer.Id);
            SuppressTouchHolding |= ActiveTouchPointers.Count > 1;
        }
    }

    private void UntrackTouchPointer(PointerEventArgs e)
    {
        UntrackTouchPointer(e.Pointer);
    }

    private void UntrackTouchPointer(IPointer pointer)
    {
        if (pointer.Type.IsTouchOrPen())
        {
            ActiveTouchPointers.Remove(pointer.Id);
        }

        if (ActiveTouchPointers.Count == 0)
        {
            ResetTouchGestureState();
        }
    }

    private void ResetTouchGestureState()
    {
        ActiveTouchPointers.Clear();
        ResetPinchState();
        SuppressTouchHolding = false;
    }

    private void ResetPinchState()
    {
        PreviousPinchScale = 1;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        UserInputProcessor.ProcessKeyDown(e);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        UserInputProcessor.ProcessKeyUp(e);
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        UserInputProcessor.ProcessLostFocus();
    }

    public float DetectDisplayScale()
    {
        // TODO: improve support for DPI scale detection
        // https://github.com/ScottPlot/ScottPlot/issues/2760
        return 1.0f;
    }

    public void SetCursor(Cursor cursor)
    {
        Cursor = cursor.GetCursor();
    }
}
