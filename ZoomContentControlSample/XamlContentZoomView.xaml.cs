using Uno.Toolkit.UI;

namespace ZoomContentControlSample;

public sealed partial class XamlContentZoomView : UserControl
{
    private int _clicks;

    public XamlContentZoomView()
    {
        this.InitializeComponent();
        UpdateZoomText(Zoomer.ZoomLevel);
        ZccScript.Run(Zoomer, "ZCC_SCRIPT_XAML", i => FocusSelector.SelectedIndex = i);
    }

    private void OnFitClick(object sender, RoutedEventArgs e) => Zoomer.FitToCanvas();

    private void OnResetClick(object sender, RoutedEventArgs e) => Zoomer.ResetViewport();

    // Proof that the content stays live: this is a real Button inside the zoomed tree.
    private void OnCounterClick(object sender, RoutedEventArgs e)
    {
        _clicks++;
        CounterButton.Content = $"Clicked {_clicks} times";
    }

    // Setting ElementOnFocus calls SetLocalFocus() for you; null clears it.
    // The target has to be a loaded descendant of the content, otherwise it's ignored.
    private void OnFocusSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        Zoomer.ElementOnFocus = FocusSelector.SelectedIndex switch
        {
            1 => ShellNode,
            2 => CounterNode,
            3 => ShapesNode,
            _ => null,
        };
    }

    private void OnZoomLevelChanged(object sender, ZoomContentControl.ZoomLevelChangedEventArgs e)
        => UpdateZoomText(e.NewZoomLevel);

    private void UpdateZoomText(double zoomLevel)
        => ZoomText.Text = $"{zoomLevel * 100:0}%";
}
