using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace ClearSky.Weather.Controls;

public sealed class AdaptiveWrapPanel : Panel
{
    public double HorizontalSpacing { get; set; } = 16;

    public double VerticalSpacing { get; set; } = 8;

    protected override Size MeasureOverride(Size availableSize)
    {
        var availableWidth = double.IsFinite(availableSize.Width)
            ? Math.Max(0, availableSize.Width)
            : double.PositiveInfinity;
        var horizontalSpacing = Math.Max(0, HorizontalSpacing);
        var verticalSpacing = Math.Max(0, VerticalSpacing);
        var rowWidth = 0d;
        var rowHeight = 0d;
        var desiredWidth = 0d;
        var desiredHeight = 0d;

        foreach (var child in Children)
        {
            child.Measure(new Size(availableWidth, double.PositiveInfinity));
            var childWidth = double.IsFinite(availableWidth)
                ? Math.Min(child.DesiredSize.Width, availableWidth)
                : child.DesiredSize.Width;
            var requiredWidth = rowWidth > 0
                ? horizontalSpacing + childWidth
                : childWidth;

            if (rowWidth > 0 && rowWidth + requiredWidth > availableWidth)
            {
                desiredWidth = Math.Max(desiredWidth, rowWidth);
                desiredHeight += rowHeight + verticalSpacing;
                rowWidth = childWidth;
                rowHeight = child.DesiredSize.Height;
                continue;
            }

            rowWidth += requiredWidth;
            rowHeight = Math.Max(rowHeight, child.DesiredSize.Height);
        }

        desiredWidth = Math.Max(desiredWidth, rowWidth);
        desiredHeight += rowHeight;
        return new Size(
            double.IsFinite(availableWidth)
                ? Math.Min(desiredWidth, availableWidth)
                : desiredWidth,
            desiredHeight);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var availableWidth = Math.Max(0, finalSize.Width);
        var horizontalSpacing = Math.Max(0, HorizontalSpacing);
        var verticalSpacing = Math.Max(0, VerticalSpacing);
        var x = 0d;
        var y = 0d;
        var rowHeight = 0d;

        foreach (var child in Children)
        {
            var childWidth = Math.Min(child.DesiredSize.Width, availableWidth);
            var requiredWidth = x > 0
                ? horizontalSpacing + childWidth
                : childWidth;

            if (x > 0 && x + requiredWidth > availableWidth)
            {
                x = 0;
                y += rowHeight + verticalSpacing;
                rowHeight = 0;
            }

            if (x > 0)
            {
                x += horizontalSpacing;
            }

            child.Arrange(new Rect(x, y, childWidth, child.DesiredSize.Height));
            x += childWidth;
            rowHeight = Math.Max(rowHeight, child.DesiredSize.Height);
        }

        return new Size(finalSize.Width, y + rowHeight);
    }
}
