using Avalonia.Controls;
using ScottPlot;
using System;

namespace AvaloniaAndroidMultiTouchDemo.Views;

public partial class MainView : UserControl
{
    private const int SampleCount = 20_000;
    private const double SampleRate = 1_000;

    public MainView()
    {
        InitializeComponent();
        ConfigurePlot();
        ResetButton.Click += (_, _) => ResetView();
    }

    private void ConfigurePlot()
    {
        AvaPlot.HandlePointerEvents = true;
        AvaPlot.EnableTouchGestures = true;
        AvaPlot.HandleTouchGestureEvents = true;

        double[] ys1 = GenerateWaveform(SampleCount, frequency: 7, amplitude: 1.0, phase: 0);
        double[] ys2 = GenerateWaveform(SampleCount, frequency: 13, amplitude: 0.35, phase: 0.18);

        AvaPlot.Plot.Add.Signal(ys1, period: 1.0 / SampleRate, color: Colors.Navy);
        AvaPlot.Plot.Add.Signal(ys2, period: 1.0 / SampleRate, color: Colors.DarkOrange);
        AvaPlot.Plot.Title("Waveform");
        AvaPlot.Plot.XLabel("Time (s)");
        AvaPlot.Plot.YLabel("Amplitude");
        AvaPlot.Plot.Axes.Margins(0.02, 0.12);

        ResetView();
    }

    private void ResetView()
    {
        AvaPlot.Plot.Axes.AutoScale();
        AvaPlot.Refresh();
    }

    private static double[] GenerateWaveform(int count, double frequency, double amplitude, double phase)
    {
        double[] ys = new double[count];

        for (int i = 0; i < ys.Length; i++)
        {
            double time = i / SampleRate;
            double carrier = Math.Sin(2 * Math.PI * frequency * time + phase);
            double harmonic = 0.18 * Math.Sin(2 * Math.PI * frequency * 3 * time + phase * 0.5);
            double envelope = 1 + 0.12 * Math.Sin(2 * Math.PI * 0.45 * time);
            ys[i] = amplitude * envelope * (carrier + harmonic);
        }

        return ys;
    }
}
