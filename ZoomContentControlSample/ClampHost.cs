using Windows.Foundation;

namespace ZoomContentControlSample;

/// <summary>
/// Hands its child exactly the space it was offered, and never asks the parent for more.
/// </summary>
/// <remarks>
/// <see cref="Uno.Toolkit.UI.ZoomContentControl"/> reports its *content's* natural size as its own
/// desired size, because the OverflowContainer in its template measures the content unconstrained.
/// Drop it straight into a Grid star column and the column grows to fit a 2048px image instead of
/// clamping, which pushes everything next to it off screen. The toolkit's own sample sidesteps this
/// by giving the control a fixed Width/Height; this keeps it responsive instead.
/// </remarks>
public partial class ClampHost : Panel
{
    protected override Size MeasureOverride(Size availableSize)
    {
        var size = new Size(
            double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width,
            double.IsInfinity(availableSize.Height) ? 0 : availableSize.Height);

        foreach (var child in Children)
        {
            child.Measure(size);
        }

        return size;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var child in Children)
        {
            child.Arrange(new Rect(default, finalSize));
        }

        return finalSize;
    }
}
