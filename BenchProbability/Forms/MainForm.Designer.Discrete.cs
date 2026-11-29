using System.Drawing;
using System.Windows.Forms;

namespace BenchProbability.Forms;

/// <summary>
/// Diseño visual de las pestañas de distribuciones discretas
/// (Binomial, Hipergeométrica y Poisson).
/// </summary>
public partial class MainForm
{
    // ───────────── Controles de Binomial ─────────────
    private TextBox txtBinN = null!;
    private TextBox txtBinP = null!;
    private TextBox txtBinK = null!;
    private Button btnBinCalculate = null!;
    private Button btnBinExample = null!;
    private Button btnBinClear = null!;
    private RichTextBox rtbBin = null!;

    // ───────────── Controles de Hipergeométrica ─────────────
    private TextBox txtHypPopulation = null!;
    private TextBox txtHypSuccesses = null!;
    private TextBox txtHypSample = null!;
    private TextBox txtHypSampleSuccesses = null!;
    private Button btnHypCalculate = null!;
    private Button btnHypExample = null!;
    private Button btnHypClear = null!;
    private RichTextBox rtbHyp = null!;

    // ───────────── Controles de Poisson ─────────────
    private TextBox txtPoisLambda = null!;
    private TextBox txtPoisK = null!;
    private Button btnPoisCalculate = null!;
    private Button btnPoisExample = null!;
    private Button btnPoisClear = null!;
    private RichTextBox rtbPois = null!;

    // ═══════════════════════════════ PESTAÑA BINOMIAL ═══════════════════════════════

    private void BuildBinomialTab()
    {
        var inputs = CreateInputGrid();
        txtBinN = AddInput(inputs, "Número de ensayos n:", "10");
        txtBinP = AddInput(inputs, "Probabilidad de éxito p:", "0.3");
        txtBinK = AddInput(inputs, "Número de éxitos k:", "4");

        btnBinCalculate = CreateButton("Calcular", OnBinCalculate);
        btnBinExample = CreateButton("Cargar ejemplo", OnBinExample);
        btnBinClear = CreateButton("Limpiar", OnBinClear);
        rtbBin = CreateOutput();

        var root = CreateRoot(
            new RowStyle(SizeType.AutoSize),
            new RowStyle(SizeType.AutoSize),
            new RowStyle(SizeType.Percent, 100F));

        root.Controls.Add(inputs, 0, 0);
        root.Controls.Add(CreateButtonRow(btnBinCalculate, btnBinExample, btnBinClear), 0, 1);
        root.Controls.Add(rtbBin, 0, 2);

        tabBinomial = CreateTabPage("Binomial", root);
        tabControl.TabPages.Add(tabBinomial);
    }

    // ═══════════════════════════════ PESTAÑA HIPERGEOMÉTRICA ═══════════════════════════════

    private void BuildHypergeometricTab()
    {
        var inputs = CreateInputGrid();
        txtHypPopulation = AddInput(inputs, "Población N:", "50");
        txtHypSuccesses = AddInput(inputs, "Éxitos en la población K:", "10");
        txtHypSample = AddInput(inputs, "Tamaño de muestra n:", "8");
        txtHypSampleSuccesses = AddInput(inputs, "Éxitos en la muestra k:", "2");

        btnHypCalculate = CreateButton("Calcular", OnHypCalculate);
        btnHypExample = CreateButton("Cargar ejemplo", OnHypExample);
        btnHypClear = CreateButton("Limpiar", OnHypClear);
        rtbHyp = CreateOutput();

        var root = CreateRoot(
            new RowStyle(SizeType.AutoSize),
            new RowStyle(SizeType.AutoSize),
            new RowStyle(SizeType.Percent, 100F));

        root.Controls.Add(inputs, 0, 0);
        root.Controls.Add(CreateButtonRow(btnHypCalculate, btnHypExample, btnHypClear), 0, 1);
        root.Controls.Add(rtbHyp, 0, 2);

        tabHypergeometric = CreateTabPage("Hipergeométrica", root);
        tabControl.TabPages.Add(tabHypergeometric);
    }

    // ═══════════════════════════════ PESTAÑA POISSON ═══════════════════════════════

    private void BuildPoissonTab()
    {
        var inputs = CreateInputGrid();
        txtPoisLambda = AddInput(inputs, "Tasa media λ:", "3");
        txtPoisK = AddInput(inputs, "Número de eventos k:", "2");

        btnPoisCalculate = CreateButton("Calcular", OnPoisCalculate);
        btnPoisExample = CreateButton("Cargar ejemplo", OnPoisExample);
        btnPoisClear = CreateButton("Limpiar", OnPoisClear);
        rtbPois = CreateOutput();

        var root = CreateRoot(
            new RowStyle(SizeType.AutoSize),
            new RowStyle(SizeType.AutoSize),
            new RowStyle(SizeType.Percent, 100F));

        root.Controls.Add(inputs, 0, 0);
        root.Controls.Add(CreateButtonRow(btnPoisCalculate, btnPoisExample, btnPoisClear), 0, 1);
        root.Controls.Add(rtbPois, 0, 2);

        tabPoisson = CreateTabPage("Poisson", root);
        tabControl.TabPages.Add(tabPoisson);
    }
}
