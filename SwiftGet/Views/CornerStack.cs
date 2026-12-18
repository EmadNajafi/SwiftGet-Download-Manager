using System.Windows;

namespace SwiftGet.Views;

/// <summary>Places notice windows in the bottom right corner, each above the previous one, so none covers another.</summary>
public static class CornerStack
{
    const double Gap = 12, Edge = 16;
    static readonly List<Window> Open = new();

    /// <summary>Call from the window's constructor.</summary>
    public static void Attach(Window w)
    {
        w.Loaded += (_, _) => { Open.Add(w); Arrange(); };
        w.SizeChanged += (_, _) => { if (Open.Contains(w)) Arrange(); };
        w.Closed += (_, _) => { Open.Remove(w); Arrange(); };
    }

    static void Arrange()
    {
        var area = SystemParameters.WorkArea;
        double right = area.Right - Edge, bottom = area.Bottom - Edge, columnWidth = 0;
        foreach (var w in Open)
        {
            // no room left above: continue in a new column beside this one
            if (bottom - w.ActualHeight < area.Top && columnWidth > 0)
            {
                right -= columnWidth + Gap;
                bottom = area.Bottom - Edge;
                columnWidth = 0;
            }
            w.Left = right - w.ActualWidth;
            w.Top = bottom - w.ActualHeight;
            bottom -= w.ActualHeight + Gap;
            columnWidth = Math.Max(columnWidth, w.ActualWidth);
        }
    }
}
