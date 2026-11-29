 using System.Globalization;
using System.Text;
using BenchProbability.Models;
using BenchProbability.Services;

namespace BenchProbability.Forms;

public partial class MainForm
{
    private readonly NormalDistributionService _normalService = new();
    private readonly ChiSquareDistributionService _chiSquareService = new();
    private readonly FisherDistributionService _fisherService = new();
    private readonly DiscreteDistributionService _discreteService = new();

    private const string ValidationTitle = "Datos no válidos";

    private void OnNormalCalcPoint(object? sender, EventArgs e)
    {
        if (!TryReadDouble(txtNormalMu, "μ", out double mu)) return;
        if (!TryReadDouble(txtNormalSigma, "σ", out double sigma)) return;
        if (!TryReadDouble(txtNormalPoint, "x", out double x)) return;

        try
        {
            var report = _normalService.BuildPointReport(x, mu, sigma);
            rtbNormal.Text = RenderReport(report);
        }
        catch (ArgumentException ex)
        {
            ShowValidation(ex.Message);
        }
    }

    private void OnNormalCalcIntervals(object? sender, EventArgs e)
    {
        if (!TryReadDouble(txtNormalMu, "μ", out double mu)) return;
        if (!TryReadDouble(txtNormalSigma, "σ", out double sigma)) return;
        if (!TryReadDouble(txtNormalRefMin, "referencia x mín", out double refMin)) return;
        if (!TryReadDouble(txtNormalRefMax, "referencia x máx", out double refMax)) return;

        if (refMin >= refMax)
        {
            ShowValidation("El rango de referencia debe cumplir x mín < x máx.");
            return;
        }

        var intervals = new List<(double A, double B)>();
        for (int i = 0; i < dgvNormalIntervals.Rows.Count; i++)
        {
            var row = dgvNormalIntervals.Rows[i];
            if (row.IsNewRow) continue;

            string aText = Convert.ToString(row.Cells["colA"].Value) ?? string.Empty;
            string bText = Convert.ToString(row.Cells["colB"].Value) ?? string.Empty;

            if (!TryParseDouble(aText, out double a) || !TryParseDouble(bText, out double b))
            {
                ShowValidation($"La fila {i + 1} de la tabla de intervalos debe tener valores numéricos en a y b.");
                return;
            }

            if (a > b)
            {
                ShowValidation($"En la fila {i + 1} se cumple que a > b. Debe ser a ≤ b.");
                return;
            }

            if (a < refMin || b > refMax)
            {
                ShowValidation(
                    $"El intervalo [{Fmt(a)}, {Fmt(b)}] de la fila {i + 1} está fuera del rango de referencia " +
                    $"[{Fmt(refMin)}, {Fmt(refMax)}].");
                return;
            }

            intervals.Add((a, b));
        }

        if (intervals.Count == 0)
        {
            ShowValidation("Agregue al menos un intervalo [a, b] en la tabla.");
            return;
        }

        try
        {
            var report = _normalService.BuildIntervalReport(intervals, mu, sigma);
            rtbNormal.Text = RenderReport(report);
        }
        catch (ArgumentException ex)
        {
            ShowValidation(ex.Message);
        }
    }

    private void OnNormalAddInterval(object? sender, EventArgs e)
    {
        int index = dgvNormalIntervals.Rows.Add(string.Empty, string.Empty);
        dgvNormalIntervals.ClearSelection();
        dgvNormalIntervals.Rows[index].Selected = true;
        dgvNormalIntervals.CurrentCell = dgvNormalIntervals.Rows[index].Cells[0];
        dgvNormalIntervals.BeginEdit(true);
    }

    private void OnNormalDeleteInterval(object? sender, EventArgs e)
    {
        if (dgvNormalIntervals.SelectedRows.Count == 0) return;

        var row = dgvNormalIntervals.SelectedRows[0];
        if (!row.IsNewRow)
        {
            dgvNormalIntervals.Rows.Remove(row);
        }
    }

    private void OnNormalLoadExample(object? sender, EventArgs e)
    {
        // Ejemplo del profesor: μ = 170, σ = 30, referencia [130, 240].
        txtNormalMu.Text = "170";
        txtNormalSigma.Text = "30";
        txtNormalRefMin.Text = "130";
        txtNormalRefMax.Text = "240";

        dgvNormalIntervals.Rows.Clear();
        dgvNormalIntervals.Rows.Add("170", "200");
        dgvNormalIntervals.Rows.Add("170", "220");
        dgvNormalIntervals.Rows.Add("170", "240");
        dgvNormalIntervals.Rows.Add("130", "170");

        OnNormalCalcIntervals(sender, e);
    }

    private void OnNormalClear(object? sender, EventArgs e)
    {
        txtNormalMu.Text = string.Empty;
        txtNormalSigma.Text = string.Empty;
        txtNormalRefMin.Text = string.Empty;
        txtNormalRefMax.Text = string.Empty;
        txtNormalPoint.Text = string.Empty;
        dgvNormalIntervals.Rows.Clear();
        rtbNormal.Clear();
    }

    // ═══════════════════════════════ CHI-CUADRADA ═══════════════════════════════

    private void OnChiTransfer(object? sender, EventArgs e)
    {
        if (!TryReadInt(txtChiSampleSize, "tamaño de muestra n", out int n)) return;
        if (!TryReadDouble(txtChiSampleVariance, "varianza muestral S²", out double s2)) return;
        if (!TryReadDouble(txtChiReferenceVariance, "varianza de referencia σ₀²", out double sigma0Sq)) return;

        try
        {
            double statistic = _chiSquareService.ComputeStatistic(n, s2, sigma0Sq);
            txtChiX.Text = Fmt(statistic);
        }
        catch (ArgumentException ex)
        {
            ShowValidation(ex.Message);
        }
    }

    private void OnChiCalculate(object? sender, EventArgs e)
    {
        if (!TryReadInt(txtChiNu, "grados de libertad ν", out int nu)) return;
        if (!TryReadDouble(txtChiX, "valor x", out double x)) return;

        try
        {
            rtbChi.Text = RenderReport(_chiSquareService.BuildReport(x, nu));
        }
        catch (ArgumentException ex)
        {
            ShowValidation(ex.Message);
        }
    }

    private void OnChiExample(object? sender, EventArgs e)
    {
        // Ejemplo clásico: P(χ² ≥ 18.307) con ν = 10 (cola de 5 %).
        txtChiNu.Text = "10";
        txtChiX.Text = "18.307";
        txtChiSampleSize.Text = "11";
        txtChiSampleVariance.Text = "2.5";
        txtChiReferenceVariance.Text = "1";
        OnChiCalculate(sender, e);
    }

    private void OnChiClear(object? sender, EventArgs e)
    {
        txtChiNu.Text = string.Empty;
        txtChiX.Text = string.Empty;
        txtChiSampleSize.Text = string.Empty;
        txtChiSampleVariance.Text = string.Empty;
        txtChiReferenceVariance.Text = string.Empty;
        rtbChi.Clear();
    }

    // ═══════════════════════════════ F DE FISHER ═══════════════════════════════

    private void OnFTransfer(object? sender, EventArgs e)
    {
        if (!TryReadDouble(txtFVarianceOne, "varianza muestral S₁²", out double s1)) return;
        if (!TryReadDouble(txtFVarianceTwo, "varianza muestral S₂²", out double s2)) return;

        try
        {
            txtFX.Text = Fmt(_fisherService.ComputeStatistic(s1, s2));
        }
        catch (ArgumentException ex)
        {
            ShowValidation(ex.Message);
        }
    }

    private void OnFCalculate(object? sender, EventArgs e)
    {
        if (!TryReadInt(txtFNu1, "grados de libertad ν₁", out int d1)) return;
        if (!TryReadInt(txtFNu2, "grados de libertad ν₂", out int d2)) return;
        if (!TryReadDouble(txtFX, "valor x", out double x)) return;

        try
        {
            rtbF.Text = RenderReport(_fisherService.BuildReport(x, d1, d2));
        }
        catch (ArgumentException ex)
        {
            ShowValidation(ex.Message);
        }
    }

    private void OnFExample(object? sender, EventArgs e)
    {
        // Ejemplo: P(F ≥ 3.33) con ν₁ = 5 y ν₂ = 10 (cola de aprox. 5 %).
        txtFNu1.Text = "5";
        txtFNu2.Text = "10";
        txtFX.Text = "3.33";
        txtFVarianceOne.Text = "12";
        txtFVarianceTwo.Text = "4";
        OnFCalculate(sender, e);
    }

    private void OnFClear(object? sender, EventArgs e)
    {
        txtFNu1.Text = string.Empty;
        txtFNu2.Text = string.Empty;
        txtFX.Text = string.Empty;
        txtFVarianceOne.Text = string.Empty;
        txtFVarianceTwo.Text = string.Empty;
        rtbF.Clear();
    }

    // ═══════════════════════════════ BINOMIAL ═══════════════════════════════

    private void OnBinCalculate(object? sender, EventArgs e)
    {
        if (!TryReadInt(txtBinN, "número de ensayos n", out int n)) return;
        if (!TryReadDouble(txtBinP, "probabilidad p", out double p)) return;
        if (!TryReadInt(txtBinK, "número de éxitos k", out int k)) return;

        if (k < 0 || k > n)
        {
            ShowValidation("El número de éxitos k debe cumplir 0 ≤ k ≤ n.");
            return;
        }

        try
        {
            rtbBin.Text = RenderReport(_discreteService.BuildBinomialReport(k, n, p));
        }
        catch (ArgumentException ex)
        {
            ShowValidation(ex.Message);
        }
    }

    private void OnBinExample(object? sender, EventArgs e)
    {
        // Ejemplo clásico: 20 lanzamientos de una moneda cargada, k = 12 caras.
        txtBinN.Text = "20";
        txtBinP.Text = "0.5";
        txtBinK.Text = "12";
        OnBinCalculate(sender, e);
    }

    private void OnBinClear(object? sender, EventArgs e)
    {
        txtBinN.Text = string.Empty;
        txtBinP.Text = string.Empty;
        txtBinK.Text = string.Empty;
        rtbBin.Clear();
    }

    // ═══════════════════════════════ HIPERGEOMÉTRICA ═══════════════════════════════

    private void OnHypCalculate(object? sender, EventArgs e)
    {
        if (!TryReadInt(txtHypPopulation, "población N", out int bigN)) return;
        if (!TryReadInt(txtHypSuccesses, "éxitos en la población K", out int bigK)) return;
        if (!TryReadInt(txtHypSample, "tamaño de muestra n", out int n)) return;
        if (!TryReadInt(txtHypSampleSuccesses, "éxitos en la muestra k", out int k)) return;

        try
        {
            // La validación estricta del rango válido vive en el servicio.
            rtbHyp.Text = RenderReport(_discreteService.BuildHypergeometricReport(k, bigN, bigK, n));
        }
        catch (ArgumentException ex)
        {
            ShowValidation(ex.Message);
        }
    }

    private void OnHypExample(object? sender, EventArgs e)
    {
        // Ejemplo: muestra de 4 piezas de un lote de 20, de las cuales 5 son defectuosas; k = 2.
        txtHypPopulation.Text = "20";
        txtHypSuccesses.Text = "5";
        txtHypSample.Text = "4";
        txtHypSampleSuccesses.Text = "2";
        OnHypCalculate(sender, e);
    }

    private void OnHypClear(object? sender, EventArgs e)
    {
        txtHypPopulation.Text = string.Empty;
        txtHypSuccesses.Text = string.Empty;
        txtHypSample.Text = string.Empty;
        txtHypSampleSuccesses.Text = string.Empty;
        rtbHyp.Clear();
    }

    // ═══════════════════════════════ POISSON ═══════════════════════════════

    private void OnPoisCalculate(object? sender, EventArgs e)
    {
        if (!TryReadDouble(txtPoisLambda, "tasa media λ", out double lambda)) return;
        if (!TryReadInt(txtPoisK, "número de eventos k", out int k)) return;

        try
        {
            rtbPois.Text = RenderReport(_discreteService.BuildPoissonReport(k, lambda));
        }
        catch (ArgumentException ex)
        {
            ShowValidation(ex.Message);
        }
    }

    private void OnPoisExample(object? sender, EventArgs e)
    {
        // Ejemplo: en promedio llegan 3 llamadas por minuto; probabilidad de exactamente 2.
        txtPoisLambda.Text = "3";
        txtPoisK.Text = "2";
        OnPoisCalculate(sender, e);
    }

    private void OnPoisClear(object? sender, EventArgs e)
    {
        txtPoisLambda.Text = string.Empty;
        txtPoisK.Text = string.Empty;
        rtbPois.Clear();
    }

    // ═══════════════════════════════ AYUDANTES DE UI ═══════════════════════════════

    private static bool TryParseDouble(string text, out double value)
    {
        string normalized = (text ?? string.Empty).Trim().Replace(',', '.');
        return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private bool TryReadDouble(TextBox box, string fieldName, out double value)
    {
        if (TryParseDouble(box.Text, out value)) return true;

        ShowValidation($"Ingrese un número válido para {fieldName}.");
        box.Focus();
        return false;
    }

    private bool TryReadInt(TextBox box, string fieldName, out int value)
    {
        string normalized = (box.Text ?? string.Empty).Trim();
        if (int.TryParse(normalized, NumberStyles.Integer, CultureInfo.InvariantCulture, out value)) return true;

        ShowValidation($"Ingrese un número entero válido para {fieldName}.");
        box.Focus();
        return false;
    }

    private void ShowValidation(string message)
    {
        MessageBox.Show(this, message, ValidationTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private static string Fmt(double value)
    {
        return ReportFormatService.Number(value);
    }

    /// <summary>
    /// Convierte un reporte en texto monoespaciado, paso a paso.
    /// </summary>
    private static string RenderReport(DistributionReport report)
    {
        var sb = new StringBuilder();
        const int labelWidth = 34;

        sb.AppendLine($"═══ {report.DistributionName} ═══");
        sb.AppendLine();

        sb.AppendLine("1. FÓRMULA TEÓRICA");
        sb.AppendLine(report.TheoreticalFormula);
        sb.AppendLine();

        sb.AppendLine("2. SUSTITUCIÓN");
        sb.AppendLine(report.Substitution);
        sb.AppendLine();

        if (report.Notes.Count > 0)
        {
            sb.AppendLine("   Pasos intermedios:");
            foreach (string note in report.Notes)
            {
                sb.AppendLine("   " + note);
            }
            sb.AppendLine();
        }

        sb.AppendLine("3. RESULTADOS DE PROBABILIDAD");
        foreach (var result in report.Probabilities)
        {
            sb.AppendLine(
                $"   {result.Label.PadRight(labelWidth)} = {ReportFormatService.Probability(result.Value)}" +
                $"   ({ReportFormatService.Percent(result.Value)})");
        }
        sb.AppendLine();

        sb.AppendLine("4. PARÁMETROS ESTADÍSTICOS");
        foreach (var parameter in report.Parameters)
        {
            string valueText = parameter.Value.HasValue
                ? ReportFormatService.Probability(parameter.Value.Value)
                : (parameter.Note ?? "No definida");

            if (parameter.Value.HasValue && parameter.Note is not null)
            {
                valueText += "  " + parameter.Note;
            }

            sb.AppendLine($"   {parameter.Name.PadRight(labelWidth)} = {valueText}");
        }

        return sb.ToString();
    }
}
