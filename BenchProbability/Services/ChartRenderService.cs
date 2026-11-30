using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace BenchProbability.Services;

/// <summary>
/// Modo de tema visual para el renderizado de gráficas.
/// </summary>
public enum ChartThemeMode
{
    /// <summary>Tema oscuro "Graphite &amp; Sage" para visualización en pantalla.</summary>
    DarkUi,

    /// <summary>Tema claro de alto contraste sobre fondo blanco para exportación e impresión.</summary>
    LightExport
}

/// <summary>
/// Genera gráficas como <see cref="Bitmap"/> con System.Drawing nativo.
/// Soporta tema oscuro para pantalla y tema claro para exportación a Excel/PNG.
/// </summary>
public sealed class ChartRenderService
{
    private const int DefaultWidth = 1200;
    private const int DefaultHeight = 700;
    private const int Samples = 600;

    private sealed record ChartPalette(
        Color CanvasBackground,
        Color? CanvasBorder,
        Color Grid,
        Color Axes,
        Color TickText,
        Color TitleText,
        Color CaptionText,
        Color CurveStroke,
        float StrokeWidth,
        Color ShadeFill,
        Color BarNormalFill,
        Color BarHighlightFill,
        Color[] ComparisonPalette);

    private static readonly ChartPalette DarkPalette = new(
        CanvasBackground: Color.FromArgb(16, 17, 18),        // #101112
        CanvasBorder: null,
        Grid: Color.FromArgb(30, 32, 35),                    // #1E2023
        Axes: Color.FromArgb(75, 85, 99),                    // #4B5563
        TickText: Color.FromArgb(156, 163, 175),             // #9CA3AF
        TitleText: Color.FromArgb(221, 226, 198),            // #DDE2C6
        CaptionText: Color.FromArgb(221, 226, 198),          // #DDE2C6
        CurveStroke: Color.FromArgb(221, 226, 198),          // #DDE2C6
        StrokeWidth: 2.2f,
        ShadeFill: Color.FromArgb(60, 221, 226, 198),
        BarNormalFill: Color.FromArgb(27, 29, 31),           // #1B1D1F
        BarHighlightFill: Color.FromArgb(175, 221, 226, 198),
        ComparisonPalette: new[]
        {
            Color.FromArgb(221, 226, 198), // #DDE2C6
            Color.FromArgb(122, 168, 140), // #7AA88C
            Color.FromArgb(147, 197, 253), // #93C5FD
            Color.FromArgb(251, 191, 36),  // #FBBF24
            Color.FromArgb(248, 113, 113)  // #F87171
        });

    private static readonly ChartPalette LightPalette = new(
        CanvasBackground: Color.White,                       // #FFFFFF
        CanvasBorder: Color.FromArgb(209, 213, 219),         // #D1D5DB
        Grid: Color.FromArgb(229, 231, 235),                 // #E5E7EB
        Axes: Color.FromArgb(55, 65, 81),                    // #374151
        TickText: Color.FromArgb(17, 24, 39),                // #111827
        TitleText: Color.FromArgb(17, 24, 39),               // #111827
        CaptionText: Color.FromArgb(55, 65, 81),             // #374151
        CurveStroke: Color.FromArgb(27, 67, 50),             // #1B4332
        StrokeWidth: 2.4f,
        ShadeFill: Color.FromArgb(75, 45, 106, 79),
        BarNormalFill: Color.FromArgb(243, 244, 246),        // #F3F4F6
        BarHighlightFill: Color.FromArgb(120, 45, 106, 79),
        ComparisonPalette: new[]
        {
            Color.FromArgb(27, 67, 50),   // #1B4332
            Color.FromArgb(29, 78, 216),  // #1D4ED8
            Color.FromArgb(180, 83, 9),   // #B45309
            Color.FromArgb(153, 27, 27),  // #991B1B
            Color.FromArgb(67, 56, 202)   // #4338CA
        });

    private static ChartPalette GetPalette(ChartThemeMode theme)
        => theme == ChartThemeMode.LightExport ? LightPalette : DarkPalette;

    /// <summary>
    /// Gráfica de una densidad continua con área sombreada opcional entre [shadeFrom, shadeTo].
    /// </summary>
    public Bitmap RenderContinuous(
        Func<double, double> density,
        double xMin,
        double xMax,
        double? shadeFrom,
        double? shadeTo,
        double? mean,
        string title,
        string caption,
        int width = DefaultWidth,
        int height = DefaultHeight,
        ChartThemeMode theme = ChartThemeMode.DarkUi)
    {
        if (xMax <= xMin)
        {
            throw new ArgumentException("El rango de la gráfica debe cumplir xMin < xMax.");
        }

        ChartPalette palette = GetPalette(theme);
        var xs = new double[Samples + 1];
        var ys = new double[Samples + 1];
        double maxY = 0;
        for (int i = 0; i <= Samples; i++)
        {
            xs[i] = xMin + (xMax - xMin) * i / Samples;
            double y = density(xs[i]);
            ys[i] = double.IsFinite(y) ? y : 0;
            maxY = Math.Max(maxY, ys[i]);
        }
        if (maxY <= 0) maxY = 1;

        var bitmap = CreateCanvas(width, height, palette, out Graphics g, out Rectangle plot);
        using (g)
        {
            DrawAxes(g, plot, palette, xMin, xMax, 0, maxY * 1.1, 8, 4);
            if (mean.HasValue && mean.Value >= xMin && mean.Value <= xMax)
            {
                DrawVerticalDashed(g, plot, palette, xMin, xMax, mean.Value, "μ", 0, maxY * 1.1);
            }

            if (shadeFrom.HasValue || shadeTo.HasValue)
            {
                double from = shadeFrom ?? xMin;
                double to = shadeTo ?? xMax;
                from = Math.Clamp(from, xMin, xMax);
                to = Math.Clamp(to, xMin, xMax);
                var polygon = new List<PointF>();
                polygon.Add(ToPoint(plot, xMin, xMax, from, 0, 0, maxY * 1.1));
                for (int i = 0; i <= Samples; i++)
                {
                    if (xs[i] < from || xs[i] > to) continue;
                    polygon.Add(ToPoint(plot, xMin, xMax, xs[i], ys[i], 0, maxY * 1.1));
                }
                polygon.Add(ToPoint(plot, xMin, xMax, to, 0, 0, maxY * 1.1));
                if (polygon.Count > 2)
                {
                    using var brush = new SolidBrush(palette.ShadeFill);
                    g.FillPolygon(brush, polygon.ToArray());
                }

                DrawVerticalSolid(g, plot, palette, xMin, xMax, from, 0, maxY * 1.1);
                DrawVerticalSolid(g, plot, palette, xMin, xMax, to, 0, maxY * 1.1);
            }

            var curve = new PointF[Samples + 1];
            for (int i = 0; i <= Samples; i++)
            {
                curve[i] = ToPoint(plot, xMin, xMax, xs[i], ys[i], 0, maxY * 1.1);
            }
            using (var pen = new Pen(palette.CurveStroke, palette.StrokeWidth))
            {
                g.DrawLines(pen, curve);
            }

            DrawHeader(g, palette, title, caption);
        }

        return bitmap;
    }

    /// <summary>
    /// Diagrama de barras de una función de masa discreta, con resaltado de [highlightFrom, highlightTo].
    /// </summary>
    public Bitmap RenderDiscrete(
        int firstValue,
        IReadOnlyList<double> masses,
        int? highlightFrom,
        int? highlightTo,
        string title,
        string caption,
        int width = DefaultWidth,
        int height = DefaultHeight,
        ChartThemeMode theme = ChartThemeMode.DarkUi)
    {
        if (masses.Count == 0)
        {
            throw new ArgumentException("No hay valores para graficar.");
        }

        ChartPalette palette = GetPalette(theme);
        double maxY = masses.Max();
        if (maxY <= 0) maxY = 1;
        double yTop = maxY * 1.15;
        int lastValue = firstValue + masses.Count - 1;

        var bitmap = CreateCanvas(width, height, palette, out Graphics g, out Rectangle plot);
        using (g)
        {
            DrawAxes(g, plot, palette, firstValue - 0.5, lastValue + 0.5, 0, yTop, Math.Min(masses.Count, 12), 4);

            double slot = (double)plot.Width / masses.Count;
            double barWidth = Math.Max(2, slot * 0.7);

            using var borderPen = new Pen(palette.CurveStroke, palette.StrokeWidth);
            for (int i = 0; i < masses.Count; i++)
            {
                int value = firstValue + i;
                bool highlighted = highlightFrom.HasValue && highlightTo.HasValue
                                   && value >= highlightFrom.Value && value <= highlightTo.Value;

                float cx = (float)(plot.Left + slot * (i + 0.5));
                float barHeight = (float)(masses[i] / yTop * plot.Height);
                var rect = new RectangleF((float)(cx - barWidth / 2), plot.Bottom - barHeight, (float)barWidth, barHeight);

                using var fillBrush = new SolidBrush(highlighted ? palette.BarHighlightFill : palette.BarNormalFill);
                g.FillRectangle(fillBrush, rect);
                g.DrawRectangle(borderPen, rect.X, rect.Y, rect.Width, rect.Height);
            }

            DrawHeader(g, palette, title, caption);
        }

        return bitmap;
    }

    /// <summary>
    /// Superpone varias curvas continuas con leyenda, para la pestaña de comparación de casos.
    /// </summary>
    public Bitmap RenderComparison(
        IReadOnlyList<(string Legend, Func<double, double> Density)> series,
        double xMin,
        double xMax,
        string title,
        int width = DefaultWidth,
        int height = DefaultHeight,
        ChartThemeMode theme = ChartThemeMode.DarkUi)
    {
        if (series.Count == 0)
        {
            throw new ArgumentException("No hay casos guardados para comparar.");
        }
        if (xMax <= xMin)
        {
            throw new ArgumentException("El rango de la comparación debe cumplir xMin < xMax.");
        }

        ChartPalette palette = GetPalette(theme);
        var samples = new double[series.Count][];
        double maxY = 0;
        for (int s = 0; s < series.Count; s++)
        {
            samples[s] = new double[Samples + 1];
            for (int i = 0; i <= Samples; i++)
            {
                double x = xMin + (xMax - xMin) * i / Samples;
                double y = series[s].Density(x);
                samples[s][i] = double.IsFinite(y) ? y : 0;
                maxY = Math.Max(maxY, samples[s][i]);
            }
        }
        if (maxY <= 0) maxY = 1;
        double yTop = maxY * 1.1;

        var bitmap = CreateCanvas(width, height, palette, out Graphics g, out Rectangle plot);
        using (g)
        {
            DrawAxes(g, plot, palette, xMin, xMax, 0, yTop, 8, 4);

            for (int s = 0; s < series.Count; s++)
            {
                var points = new PointF[Samples + 1];
                for (int i = 0; i <= Samples; i++)
                {
                    double x = xMin + (xMax - xMin) * i / Samples;
                    points[i] = ToPoint(plot, xMin, xMax, x, samples[s][i], 0, yTop);
                }

                Color color = palette.ComparisonPalette[s % palette.ComparisonPalette.Length];
                using var pen = new Pen(color, palette.StrokeWidth);
                g.DrawLines(pen, points);
            }

            DrawLegend(g, plot, palette, series.Select(x => x.Legend).ToList());
            DrawHeader(g, palette, title, string.Empty);
        }

        return bitmap;
    }

    // ───────────────────────────── AYUDANTES DE DIBUJO ─────────────────────────────

    private static Bitmap CreateCanvas(int width, int height, ChartPalette palette, out Graphics g, out Rectangle plot)
    {
        var bitmap = new Bitmap(width, height);
        g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        g.Clear(palette.CanvasBackground);

        if (palette.CanvasBorder.HasValue)
        {
            using var borderPen = new Pen(palette.CanvasBorder.Value, 1f);
            g.DrawRectangle(borderPen, 0, 0, width - 1, height - 1);
        }

        plot = new Rectangle(90, 110, width - 140, height - 170);
        return bitmap;
    }

    private static void DrawHeader(Graphics g, ChartPalette palette, string title, string caption)
    {
        using var titleFont = new Font("Segoe UI Semibold", 16f);
        using var captionFont = new Font("Segoe UI", 11f);
        using var titleBrush = new SolidBrush(palette.TitleText);
        using var captionBrush = new SolidBrush(palette.CaptionText);

        g.DrawString(title, titleFont, titleBrush, 24, 18);
        if (!string.IsNullOrWhiteSpace(caption))
        {
            g.DrawString(caption, captionFont, captionBrush, 24, 62);
        }
    }

    private static void DrawAxes(Graphics g, Rectangle plot, ChartPalette palette, double xMin, double xMax, double yMin, double yMax, int xTicks, int yTicks)
    {
        using var gridPen = new Pen(palette.Grid, 1f);
        using var axisPen = new Pen(palette.Axes, 1.5f);
        using var font = new Font("Segoe UI", 9f);
        using var textBrush = new SolidBrush(palette.TickText);

        for (int i = 0; i <= xTicks; i++)
        {
            double value = xMin + (xMax - xMin) * i / xTicks;
            PointF p = ToPoint(plot, xMin, xMax, value, yMin, yMin, yMax);
            g.DrawLine(gridPen, p.X, plot.Top, p.X, plot.Bottom);
            string text = value.ToString("0.##", CultureInfo.InvariantCulture);
            SizeF size = g.MeasureString(text, font);
            g.DrawString(text, font, textBrush, p.X - size.Width / 2, plot.Bottom + 6);
        }

        for (int i = 0; i <= yTicks; i++)
        {
            double value = yMin + (yMax - yMin) * i / yTicks;
            PointF p = ToPoint(plot, xMin, xMax, xMin, value, yMin, yMax);
            g.DrawLine(gridPen, plot.Left, p.Y, plot.Right, p.Y);
            string text = value.ToString("0.###", CultureInfo.InvariantCulture);
            SizeF size = g.MeasureString(text, font);
            g.DrawString(text, font, textBrush, plot.Left - size.Width - 8, p.Y - size.Height / 2);
        }

        g.DrawLine(axisPen, plot.Left, plot.Bottom, plot.Right, plot.Bottom);
        g.DrawLine(axisPen, plot.Left, plot.Top, plot.Left, plot.Bottom);
    }

    private static void DrawVerticalDashed(Graphics g, Rectangle plot, ChartPalette palette, double xMin, double xMax, double value, string label, double yMin, double yMax)
    {
        PointF top = ToPoint(plot, xMin, xMax, value, yMax, yMin, yMax);
        PointF bottom = ToPoint(plot, xMin, xMax, value, yMin, yMin, yMax);
        using var pen = new Pen(palette.TitleText, 1.2f) { DashStyle = DashStyle.Dash };
        g.DrawLine(pen, top, bottom);
        using var font = new Font("Segoe UI", 10f, FontStyle.Italic);
        using var brush = new SolidBrush(palette.TitleText);
        g.DrawString(label, font, brush, top.X + 4, top.Y);
    }

    private static void DrawVerticalSolid(Graphics g, Rectangle plot, ChartPalette palette, double xMin, double xMax, double value, double yMin, double yMax)
    {
        PointF top = ToPoint(plot, xMin, xMax, value, yMax, yMin, yMax);
        PointF bottom = ToPoint(plot, xMin, xMax, value, yMin, yMin, yMax);
        using var pen = new Pen(palette.CurveStroke, 1.5f);
        g.DrawLine(pen, top, bottom);
    }

    private static void DrawLegend(Graphics g, Rectangle plot, ChartPalette palette, IReadOnlyList<string> labels)
    {
        using var font = new Font("Segoe UI", 10f);
        using var textBrush = new SolidBrush(palette.TickText);
        float y = plot.Top + 10;
        for (int i = 0; i < labels.Count; i++)
        {
            Color color = palette.ComparisonPalette[i % palette.ComparisonPalette.Length];
            using var brush = new SolidBrush(color);
            g.FillRectangle(brush, plot.Right - 320, y + 5, 18, 10);
            g.DrawString(labels[i], font, textBrush, plot.Right - 296, y);
            y += 24;
        }
    }

    private static PointF ToPoint(Rectangle plot, double xMin, double xMax, double x, double y, double yMin, double yMax)
    {
        float px = (float)(plot.Left + (x - xMin) / (xMax - xMin) * plot.Width);
        float py = (float)(plot.Bottom - (y - yMin) / (yMax - yMin) * plot.Height);
        return new PointF(px, py);
    }
}
