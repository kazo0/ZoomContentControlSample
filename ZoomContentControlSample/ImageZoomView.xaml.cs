using Uno.Toolkit.UI;

namespace ZoomContentControlSample;

public sealed partial class ImageZoomView : UserControl
{
    private const double ZoomStep = 0.2;

    public ImageZoomView()
    {
        this.InitializeComponent();
        UpdateZoomText(Zoomer.ZoomLevel);
        ZccScript.Run(Zoomer, "ZCC_SCRIPT");
    }

    // The control clamps for you, but guarding keeps the button's intent obvious.
    private void OnZoomInClick(object sender, RoutedEventArgs e)
    {
        if (Zoomer.ZoomLevel < Zoomer.MaxZoomLevel)
        {
            Zoomer.ZoomLevel += ZoomStep;
        }
    }

    private void OnZoomOutClick(object sender, RoutedEventArgs e)
    {
        if (Zoomer.ZoomLevel > Zoomer.MinZoomLevel)
        {
            Zoomer.ZoomLevel -= ZoomStep;
        }
    }

    // FitToCanvas() picks the ZoomLevel that makes the content fit the viewport.
    private void OnFitClick(object sender, RoutedEventArgs e) => Zoomer.FitToCanvas();

    // CenterContent() only moves the pan offset; the zoom level is left alone.
    private void OnCenterClick(object sender, RoutedEventArgs e) => Zoomer.CenterContent();

    // ResetViewport() == ResetZoom() + CenterContent(): back to 100%, re-centered.
    private void OnResetClick(object sender, RoutedEventArgs e) => Zoomer.ResetViewport();

    private void OnZoomLevelChanged(object sender, ZoomContentControl.ZoomLevelChangedEventArgs e)
        => UpdateZoomText(e.NewZoomLevel);

    private void UpdateZoomText(double zoomLevel)
        => ZoomText.Text = $"{zoomLevel * 100:0}%";
}
