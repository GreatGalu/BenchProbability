using System.Drawing;
using System.Drawing.Imaging;
using ClosedXML.Excel;
using BenchProbability.Models;

namespace BenchProbability.Services;

/// <summary>
/// Exporta resultados, parámetros, gráfica y desarrollo paso a paso a un libro .xlsx
/// usando ClosedXML (sin Office Interop) con tema claro profesional.
/// </summary>
public sealed class ExcelExportService
{
    private const int ExportChartWidth = 1000;
    private const int ExportChartHeight = 560;

    private static readonly XLColor AccentGreen = XLColor.FromHtml("#1B4332");
    private static readonly XLColor WhiteColor = XLColor.FromHtml("#FFFFFF");
    private static readonly XLColor AlternateRowColor = XLColor.FromHtml("#F9FAFB");
    private static readonly XLColor TextDarkColor = XLColor.FromHtml("#111827");
    private static readonly XLColor BorderLightColor = XLColor.FromHtml("#D1D5DB");

    /// <summary>
    /// Crea el libro con dos hojas: "Resultados y Gráfica" y "Paso a Paso",
    /// solicitando la gráfica en modo claro de alta resolución (1000 x 560).
    /// </summary>
    public void Export(
        string filePath,
        DistributionReport report,
        Func<ChartThemeMode, int, int, Bitmap> renderChart,
        string stepsText,
        string sheetTitle)
    {
        using var workbook = new XLWorkbook();

        var summary = workbook.Worksheets.Add("Resultados y Gráfica");
        BuildSummarySheet(summary, report, sheetTitle);

        using var chart = renderChart(ChartThemeMode.LightExport, ExportChartWidth, ExportChartHeight);
        AddChart(summary, chart);

        var steps = workbook.Worksheets.Add("Paso a Paso");
        BuildStepsSheet(steps, stepsText);

        workbook.SaveAs(filePath);
    }

    private static void BuildSummarySheet(IXLWorksheet ws, DistributionReport report, string sheetTitle)
    {
        ws.ShowGridLines = false;
        ws.Column(1).Width = 40;
        ws.Column(2).Width = 22;
        ws.Column(3).Width = 18;

        ws.Cell("A1").Value = "BenchProbability — " + sheetTitle;
        ws.Cell("A1").Style.Font.Bold = true;
        ws.Cell("A1").Style.Font.FontSize = 14;
        ws.Cell("A1").Style.Font.FontColor = AccentGreen;

        ws.Cell("A2").Value = "Fecha de exportación:";
        ws.Cell("A2").Style.Font.Bold = true;
        ws.Cell("A2").Style.Font.FontColor = AccentGreen;
        ws.Cell("B2").Value = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
        ws.Cell("B2").Style.Font.FontColor = TextDarkColor;

        ws.Cell("A3").Value = "Distribución:";
        ws.Cell("A3").Style.Font.Bold = true;
        ws.Cell("A3").Style.Font.FontColor = AccentGreen;
        ws.Cell("B3").Value = report.DistributionName;
        ws.Cell("B3").Style.Font.FontColor = TextDarkColor;

        int row = 5;
        row = WriteTable(ws, row, "Resultados de probabilidad", new[] { "Evento", "Probabilidad", "Porcentaje" },
            report.Probabilities.Select(p => new object[] { p.Label, p.Value, p.Percentage / 100.0 }).ToList(),
            new[] { "@", "0.000000", "0.0000%" });

        row += 2;
        WriteTable(ws, row, "Parámetros estadísticos", new[] { "Parámetro", "Valor", "Nota" },
            report.Parameters.Select(p => new object[]
            {
                p.Name,
                p.Value.HasValue ? (object)p.Value.Value : "No definida",
                p.Note ?? string.Empty
            }).ToList(),
            new[] { "@", "0.000000", "@" });
    }

    private static int WriteTable(IXLWorksheet ws, int startRow, string title, string[] headers, List<object[]> rows, string[] formats)
    {
        ws.Cell(startRow, 1).Value = title;
        ws.Cell(startRow, 1).Style.Font.Bold = true;
        ws.Cell(startRow, 1).Style.Font.FontColor = AccentGreen;

        int headerRow = startRow + 1;
        for (int c = 0; c < headers.Length; c++)
        {
            var cell = ws.Cell(headerRow, c + 1);
            cell.Value = headers[c];
            cell.Style.Fill.BackgroundColor = AccentGreen;
            cell.Style.Font.FontColor = WhiteColor;
            cell.Style.Font.Bold = true;
        }

        for (int r = 0; r < rows.Count; r++)
        {
            XLColor rowBackground = r % 2 == 1 ? AlternateRowColor : WhiteColor;
            for (int c = 0; c < headers.Length; c++)
            {
                var cell = ws.Cell(headerRow + 1 + r, c + 1);
                cell.Value = XLCellValue.FromObject(rows[r][c]);
                cell.Style.NumberFormat.Format = formats[c];
                cell.Style.Fill.BackgroundColor = rowBackground;
                cell.Style.Font.FontColor = TextDarkColor;
            }
        }

        int lastRow = headerRow + Math.Max(rows.Count, 0);
        var range = ws.Range(headerRow, 1, lastRow, headers.Length);
        range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        range.Style.Border.OutsideBorderColor = BorderLightColor;
        range.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        range.Style.Border.InsideBorderColor = BorderLightColor;

        return lastRow + 1;
    }

    private static void AddChart(IXLWorksheet ws, Bitmap chart)
    {
        using var stream = new MemoryStream();
        chart.Save(stream, ImageFormat.Png);
        stream.Position = 0;

        ws.AddPicture(stream)
          .MoveTo(ws.Cell(5, 5))
          .Scale(0.65);
    }

    private static void BuildStepsSheet(IXLWorksheet ws, string stepsText)
    {
        ws.ShowGridLines = false;
        ws.Column(1).Width = 120;

        var lines = stepsText.Replace("\r\n", "\n").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            var cell = ws.Cell(i + 1, 1);
            cell.Value = lines[i];
            cell.Style.Font.FontName = "Consolas";
            cell.Style.Font.FontColor = TextDarkColor;
            cell.Style.Fill.BackgroundColor = WhiteColor;
        }
    }
}
