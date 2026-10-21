using System.Windows;
using System.Windows.Controls;

namespace v2rayN.Base;

public class SettingItem : Panel
{
    private UIElement? Title => Children.Cast<UIElement>().FirstOrDefault(c =>
        c is TextBlock || (c is Panel p && p.Children.OfType<TextBlock>().Any()));

    protected override Size MeasureOverride(Size avail)
    {
        var title = Title;
        double used = 0;
        double h = 0;

        foreach (var c in Children.Cast<UIElement>())
        {
            if (c == title)
            {
                continue;
            }

            c.Measure(new Size(Math.Max(0, avail.Width - used), avail.Height));
            used += c.DesiredSize.Width;
            h = Math.Max(h, c.DesiredSize.Height);
        }

        if (title is not null)
        {
            title.Measure(new Size(Math.Max(0, avail.Width - used), avail.Height));
            used += title.DesiredSize.Width;
            h = Math.Max(h, title.DesiredSize.Height);
        }

        return new Size(double.IsInfinity(avail.Width) ? used : avail.Width, h);
    }

    protected override Size ArrangeOverride(Size size)
    {
        var title = Title;
        double others = 0;

        foreach (var c in Children.Cast<UIElement>())
        {
            if (c != title)
            {
                others += c.DesiredSize.Width;
            }
        }

        var titleWidth = Math.Max(0, size.Width - others);
        double x = 0;

        foreach (var c in Children.Cast<UIElement>())
        {
            var w = c == title ? titleWidth : c.DesiredSize.Width;
            c.Arrange(new Rect(x, 0, w, size.Height));
            x += w;
        }

        return size;
    }
}
