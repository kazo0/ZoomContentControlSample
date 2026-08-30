using System.Diagnostics;
using System.Globalization;
using Uno.Toolkit.UI;

namespace ZoomContentControlSample;

// Test hook: drives a ZoomContentControl from an env var, for shells that cannot
// inject real pointer input. e.g. ZCC_SCRIPT="wait:2000;zoom:+0.2;wait:500;center"
// ops: wait:<ms> | zoom:+d | zoom:-d | zoom:=v | pan:dx,dy | fit | center | reset
//    | zoomto:<v>,<ms> | panby:<dx>,<dy>,<ms>  (eased over wall-clock time, for recordings)
//    | focus:<n>  (only where the view passes a focus callback, e.g. the XAML tab's ComboBox)
internal static class ZccScript
{
    public static async void Run(ZoomContentControl zoomer, string envVar, Action<int>? focus = null)
    {
        try
        {
            if (Environment.GetEnvironmentVariable(envVar) is not { Length: > 0 } script) return;

            foreach (var step in script.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var parts = step.Split(':', 2);
                var arg = parts.Length > 1 ? parts[1] : "";
                switch (parts[0])
                {
                    case "wait": await Task.Delay(int.Parse(arg, CultureInfo.InvariantCulture)); break;
                    case "zoom" when arg.StartsWith('='): zoomer.ZoomLevel = double.Parse(arg[1..], CultureInfo.InvariantCulture); break;
                    case "zoom": zoomer.ZoomLevel += double.Parse(arg, CultureInfo.InvariantCulture); break;
                    case "pan" when arg.Split(',') is [var dx, var dy]:
                        zoomer.HorizontalScrollValue += double.Parse(dx, CultureInfo.InvariantCulture);
                        zoomer.VerticalScrollValue += double.Parse(dy, CultureInfo.InvariantCulture);
                        break;
                    case "zoomto" when arg.Split(',') is [var v, var ms]:
                    {
                        var from = zoomer.ZoomLevel;
                        var to = double.Parse(v, CultureInfo.InvariantCulture);
                        await Animate(int.Parse(ms, CultureInfo.InvariantCulture), e => zoomer.ZoomLevel = from + (to - from) * e);
                        break;
                    }
                    case "panby" when arg.Split(',') is [var dx, var dy, var ms]:
                    {
                        var (x0, y0) = (zoomer.HorizontalScrollValue, zoomer.VerticalScrollValue);
                        var (tx, ty) = (double.Parse(dx, CultureInfo.InvariantCulture), double.Parse(dy, CultureInfo.InvariantCulture));
                        await Animate(int.Parse(ms, CultureInfo.InvariantCulture), e =>
                        {
                            zoomer.HorizontalScrollValue = x0 + tx * e;
                            zoomer.VerticalScrollValue = y0 + ty * e;
                        });
                        break;
                    }
                    case "focus" when focus is not null: focus(int.Parse(arg, CultureInfo.InvariantCulture)); break;
                    case "fit": zoomer.FitToCanvas(); break;
                    case "center": zoomer.CenterContent(); break;
                    case "reset": zoomer.ResetViewport(); break;
                }
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"{envVar} failed: {ex}");
        }
    }

    // Applies an ease-in-out progress [0..1] derived from elapsed wall-clock time, so
    // Task.Delay jitter shifts the sampling instants but never the motion curve.
    private static async Task Animate(int durationMs, Action<double> apply)
    {
        var sw = Stopwatch.StartNew();
        while (true)
        {
            var t = Math.Min(1.0, sw.ElapsedMilliseconds / (double)durationMs);
            apply(t < 0.5 ? 2 * t * t : 1 - Math.Pow(-2 * t + 2, 2) / 2);
            if (t >= 1) break;
            await Task.Delay(8);
        }
    }
}
