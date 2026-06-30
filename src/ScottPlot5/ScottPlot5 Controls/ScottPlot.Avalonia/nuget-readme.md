**[ScottPlot](https://scottplot.net) is a free and open-source plotting library for .NET** that makes it easy to interactively display large datasets.

[![](https://raw.githubusercontent.com/ScottPlot/ScottPlot/master/dev/graphics/ScottPlot.gif)](https://scottplot.net)

## Avalonia Quickstart

* https://scottplot.net/quickstart/avalonia/

## Touch Gestures

`AvaPlot` supports Avalonia touch gestures for touch and pen input:

* Pinch to zoom around the gesture origin.
* Double tap to autoscale the plot under the tap.
* Long press to show the context menu.

Set `EnableTouchGestures` to `false` to disable these gestures. Set `HandleTouchGestureEvents` to `false` if parent controls must also receive handled gesture events. Set `HandlePointerEvents` to `true` in mobile apps when pointer press, move, and release events should not bubble to parent controls.
