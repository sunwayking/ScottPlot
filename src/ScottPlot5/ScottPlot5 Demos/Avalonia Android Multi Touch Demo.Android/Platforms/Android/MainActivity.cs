using Android.App;
using Android.Content.PM;
using Avalonia.Android;

namespace AvaloniaAndroidMultiTouchDemo.Android;

[Activity(
    Label = "ScottPlot Multi Touch",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/app_icon",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity
{
}
