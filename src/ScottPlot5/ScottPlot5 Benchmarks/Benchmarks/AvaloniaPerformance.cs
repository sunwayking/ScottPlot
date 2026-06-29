using Avalonia.Threading;
using BenchmarkDotNet.Attributes;
using SkiaSharp;

namespace ScottPlotBench.Benchmarks;

public class AvaloniaRefresh
{
    [Params(1_000)]
    public int Calls { get; set; }

    private ScottPlot.Avalonia.AvaPlot AvaPlot = null!;

    [GlobalSetup]
    public void GlobalSetup()
    {
        AvaPlot = new();
        Dispatcher.UIThread.RunJobs(DispatcherPriority.Background);
    }

    [GlobalCleanup]
    public void GlobalCleanup()
    {
        Dispatcher.UIThread.RunJobs(DispatcherPriority.Background);
    }

    [Benchmark]
    public void BurstRefreshRequests()
    {
        for (int i = 0; i < Calls; i++)
        {
            AvaPlot.Refresh();
        }

        Dispatcher.UIThread.RunJobs(DispatcherPriority.Background);
    }
}

public class AvaloniaRenderLayer
{
    private ScottPlot.Plot Plot = null!;
    private ScottPlot.IMultiplot Multiplot = null!;
    private SKSurface Surface = null!;
    private ScottPlot.PixelRect Rect;

    [Params(10_000)]
    public int Points { get; set; }

    [GlobalSetup]
    public void GlobalSetup()
    {
        Plot = new();
        Multiplot = new ScottPlot.Multiplot(Plot);
        Surface = ScottPlot.Drawing.CreateSurface(800, 600);
        Rect = new(0, 800, 600, 0);

        ScottPlot.RandomDataGenerator gen = new(0);
        double[] xs = gen.RandomSample(Points);
        double[] ys = gen.RandomSample(Points);
        Plot.Add.ScatterLine(xs, ys);
        Plot.Render(Surface);
    }

    [GlobalCleanup]
    public void GlobalCleanup()
    {
        Surface.Dispose();
    }

    [Benchmark(Baseline = true)]
    public void CurrentSaveLayerPath()
    {
        using SKAutoCanvasRestore _ = new(Surface.Canvas, false);
        Surface.Canvas.SaveLayer();
        Multiplot.Render(Surface.Canvas, Rect);
    }

    [Benchmark]
    public void DirectPlotRenderPath()
    {
        using SKAutoCanvasRestore _ = new(Surface.Canvas, false);
        Plot.Render(Surface.Canvas, Rect);
    }
}

public class InteractiveHandleLookup
{
    private ScottPlot.Plot Plot = null!;

    [Params(1_000)]
    public int Plottables { get; set; }

    [GlobalSetup]
    public void GlobalSetup()
    {
        Plot = new();

        for (int i = 0; i < Plottables; i++)
        {
            Plot.Add.Marker(i, i);
        }

        Plot.RenderInMemory();
    }

    [Benchmark]
    public ScottPlot.InteractiveHandle GetInteractiveHandleWithoutHandles()
    {
        return Plot.GetInteractiveHandle(200, 150)!;
    }
}
