namespace ScottPlotTests.RenderTests.Plottable;

internal class HeatmapTests
{
    [Test]
    public void Test_Heatmap_SvgGradient()
    {
        ScottPlot.Plot plot = new();
        double[,] data = {
            { 1, 2, 3 },
            { 4, 5, 6 },
            { 7, 8, 9 },
        };

        var heatmap = plot.Add.Heatmap(data);
        plot.Title("default");
        plot.SaveTestSvg(400, 300, "default");

        heatmap.RenderStrategy = new ScottPlot.Plottables.Heatmap.RenderStrategies.Rectangles();
        plot.Title("RenderCellsAsRectangles");
        plot.SaveTestSvg(400, 300, "enabled");
    }

    [Test]
    public void Test_Heatmap_AllNaN_DoesNotThrow()
    {
        ScottPlot.Plot plot = new();
        plot.Add.Heatmap(new double[,]
        {
            { double.NaN, double.NaN },
            { double.NaN, double.NaN },
        });

        plot.Should().RenderInMemoryWithoutThrowing();
    }

    [Test]
    public void Test_Heatmap_AllNaNWithColorbar_DoesNotThrow()
    {
        ScottPlot.Plot plot = new();
        ScottPlot.Plottables.Heatmap heatmap = plot.Add.Heatmap(new double[,]
        {
            { double.NaN, double.NaN },
            { double.NaN, double.NaN },
        });
        plot.Add.ColorBar(heatmap);

        plot.Should().RenderInMemoryWithoutThrowing();
    }

    [Test]
    public void Test_Heatmap_Empty_DoesNotThrow()
    {
        ScottPlot.Plot plot = new();
        plot.Add.Heatmap(new double[0, 0]);

        plot.Should().RenderInMemoryWithoutThrowing();
    }

    [Test]
    public void Test_Heatmap_GetValue_EdgesOutside()
    {
        double[,] data = {
            { 1, 2, 3 },
            { 4, 5, 6 },
            { 7, 8, 9 },
        };

        ScottPlot.Plottables.Heatmap heatmap = new(data);
        heatmap.CellAlignment = ScottPlot.Alignment.LowerLeft;

        double.IsNaN(heatmap.GetValue(new ScottPlot.Coordinates(3, 1))).Should().BeTrue();
        double.IsNaN(heatmap.GetValue(new ScottPlot.Coordinates(1, 0))).Should().BeTrue();
        heatmap.GetValue(new ScottPlot.Coordinates(2.999, 2.999)).Should().Be(3);
    }

    [Test]
    public void Test_Heatmap_GetValue_Flipped()
    {
        double[,] data = {
            { 1, 2, 3 },
            { 4, 5, 6 },
            { 7, 8, 9 },
        };

        ScottPlot.Plottables.Heatmap heatmap = new(data);
        heatmap.CellAlignment = ScottPlot.Alignment.LowerLeft;
        heatmap.FlipHorizontally = true;
        heatmap.FlipVertically = true;

        heatmap.GetValue(new ScottPlot.Coordinates(.5, .5)).Should().Be(3);
        heatmap.GetValue(new ScottPlot.Coordinates(2.5, 2.5)).Should().Be(7);
    }

    [Test]
    public void Test_Heatmap_Rectangle_OneRow()
    {
        double[,] data = {
            { 1, 2, 3 },
        };

        ScottPlot.Plottables.Heatmap heatmap = new(data);
        heatmap.Rectangle = new ScottPlot.CoordinateRect(10, 40, 50, 60);

        ScottPlot.CoordinateRect extent = heatmap.GetAlignedExtent();
        extent.Left.Should().Be(10);
        extent.Right.Should().Be(40);
        extent.Bottom.Should().Be(50);
        extent.Top.Should().Be(60);
    }

    [Test]
    public void Test_Heatmap_Rectangle_OneColumn()
    {
        double[,] data = {
            { 1 },
            { 2 },
            { 3 },
        };

        ScottPlot.Plottables.Heatmap heatmap = new(data);
        heatmap.Rectangle = new ScottPlot.CoordinateRect(10, 40, 50, 80);

        ScottPlot.CoordinateRect extent = heatmap.GetAlignedExtent();
        extent.Left.Should().Be(10);
        extent.Right.Should().Be(40);
        extent.Bottom.Should().Be(50);
        extent.Top.Should().Be(80);
    }

    [Test]
    public void Test_Heatmap_RectanglesRenderStrategy_PreservesAlpha()
    {
        ScottPlot.Plot plot = new();
        ScottPlot.Plottables.Heatmap heatmap = plot.Add.Heatmap(new double[,]
        {
            { 1 },
        });
        heatmap.CellAlignment = ScottPlot.Alignment.LowerLeft;
        heatmap.Colormap = new ScottPlot.Colormaps.CustomPalette([ScottPlot.Colors.Red.WithAlpha(128)]);
        heatmap.RenderStrategy = new ScottPlot.Plottables.Heatmap.RenderStrategies.Rectangles();

        string svg = plot.GetSvgXml(100, 100);

        svg.Should().Contain("fill-opacity=\"0.501960");
        svg.Should().Contain("fill=\"red\"");
    }
}
