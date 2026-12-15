using System;
using System.Windows;
using System.Windows.Controls;

namespace LotterySimulator;

/// <summary>
/// Wraps children into rows like a <see cref="WrapPanel"/>, but:
/// - rows always fill the available width (items in a row share it equally), and
/// - every item in a row is stretched to the same height.
/// The number of columns adapts to the available width based on
/// <see cref="ItemMinWidth"/>.
/// </summary>
public sealed class StretchWrapPanel : Panel
{
    public static readonly DependencyProperty ItemMinWidthProperty =
        DependencyProperty.Register(
            nameof(ItemMinWidth),
            typeof(double),
            typeof(StretchWrapPanel),
            new FrameworkPropertyMetadata(240.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty ItemMinHeightProperty =
        DependencyProperty.Register(
            nameof(ItemMinHeight),
            typeof(double),
            typeof(StretchWrapPanel),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty SpacingProperty =
        DependencyProperty.Register(
            nameof(Spacing),
            typeof(double),
            typeof(StretchWrapPanel),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public double ItemMinWidth
    {
        get => (double)GetValue(ItemMinWidthProperty);
        set => SetValue(ItemMinWidthProperty, value);
    }

    public double ItemMinHeight
    {
        get => (double)GetValue(ItemMinHeightProperty);
        set => SetValue(ItemMinHeightProperty, value);
    }

    public double Spacing
    {
        get => (double)GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        int count = InternalChildren.Count;
        if (count == 0)
            return new Size(0, 0);

        double spacing = Math.Max(0, Spacing);
        double minWidth = Math.Max(1, ItemMinWidth);
        double minRowHeight = Math.Max(0, ItemMinHeight);

        bool unconstrained = double.IsInfinity(availableSize.Width);
        double availableWidth = unconstrained
            ? (minWidth * count) + (spacing * (count - 1))
            : Math.Max(0, availableSize.Width);

        int columns = ChooseColumns(count, availableWidth, minWidth, spacing);
        double itemWidth = Math.Max(0, (availableWidth - (spacing * (columns - 1))) / columns);

        double totalHeight = 0;
        for (int start = 0; start < count; start += columns)
        {
            int end = Math.Min(start + columns, count);
            double rowHeight = minRowHeight;
            for (int i = start; i < end; i++)
            {
                UIElement child = InternalChildren[i];
                child.Measure(new Size(itemWidth, double.PositiveInfinity));
                rowHeight = Math.Max(rowHeight, child.DesiredSize.Height);
            }

            totalHeight += rowHeight;
            if (end < count)
                totalHeight += spacing;
        }

        double desiredWidth = unconstrained
            ? (columns * minWidth) + (spacing * (columns - 1))
            : availableWidth;
        return new Size(desiredWidth, totalHeight);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        int count = InternalChildren.Count;
        if (count == 0)
            return finalSize;

        double spacing = Math.Max(0, Spacing);
        double minWidth = Math.Max(1, ItemMinWidth);
        double minRowHeight = Math.Max(0, ItemMinHeight);
        double availableWidth = Math.Max(0, finalSize.Width);

        int columns = ChooseColumns(count, availableWidth, minWidth, spacing);
        double itemWidth = Math.Max(0, (availableWidth - (spacing * (columns - 1))) / columns);

        double y = 0;
        for (int start = 0; start < count; start += columns)
        {
            int end = Math.Min(start + columns, count);
            double rowHeight = minRowHeight;
            for (int i = start; i < end; i++)
                rowHeight = Math.Max(rowHeight, InternalChildren[i].DesiredSize.Height);

            for (int i = start; i < end; i++)
            {
                double x = (i - start) * (itemWidth + spacing);
                InternalChildren[i].Arrange(new Rect(x, y, itemWidth, rowHeight));
            }

            y += rowHeight + spacing;
        }

        return finalSize;
    }

    private static int ChooseColumns(int itemCount, double availableWidth, double minWidth, double spacing)
    {
        int maxColumns = (int)Math.Floor((availableWidth + spacing) / (minWidth + spacing));
        maxColumns = Math.Clamp(maxColumns, 1, itemCount);

        // Prefer a column count that also fills the last row (6 stat cards -> 6, 3,
        // 2 or 1 columns), as long as it keeps at least half the available columns.
        for (int candidate = maxColumns; candidate >= 1; candidate--)
        {
            if (itemCount % candidate == 0 && candidate * 2 >= maxColumns)
                return candidate;
        }

        return maxColumns;
    }
}
