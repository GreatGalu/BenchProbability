using System.Drawing;
using System.Windows.Forms;

namespace BenchProbability.Forms;

/// <summary>
/// Diseño visual del formulario principal: pestañas, controles y disposición.
/// Esta parte no contiene lógica matemática; sólo construye la interfaz.
/// </summary>
public partial class MainForm : Form
{
    // ───────────── Paleta sobria: azul marino, gris pizarra, cian y esmeralda ─────────────
    private static readonly Color ColorNavy = Color.FromArgb(11, 31, 58);
    private static readonly Color ColorPanel = Color.FromArgb(17, 43, 77);
    private static readonly Color ColorInput = Color.FromArgb(27, 58, 94);
    private static readonly Color ColorOutput = Color.FromArgb(8, 23, 43);
    private static readonly Color ColorText = Color.FromArgb(230, 238, 245);
    private static readonly Color ColorSlate = Color.FromArgb(169, 188, 208);
    private static readonly Color ColorCyan = Color.FromArgb(34, 211, 238);
    private static readonly Color ColorEmerald = Color.FromArgb(16, 185, 129);
    private static readonly Color ColorButton = Color.FromArgb(27, 74, 110);

    // ───────────── Contenedores principales ─────────────
    private TabControl tabControl = null!;
    private TabPage tabNormal = null!;
    private TabPage tabChiSquare = null!;
    private TabPage tabFisher = null!;
    private TabPage tabBinomial = null!;
    private TabPage tabHypergeometric = null!;
    private TabPage tabPoisson = null!;

    // ───────────── Normal ─────────────
    private TextBox txtNormalMu = null!;
    private TextBox txtNormalSigma = null!;
    private TextBox txtNormalRefMin = null!;
    private TextBox txtNormalRefMax = null!;
    private TextBox txtNormalPoint = null!;
    private Button btnNormalCalcPoint = null!;
    private Button btnNormalCalcIntervals = null!;
    private Button btnNormalAddInterval = null!;
    private Button btnNormalDeleteInterval = null!;
    private Button btnNormalLoadExample = null!;
    private Button btnNormalClear = null!;
    private DataGridView dgvNormalIntervals = null!;
    private RichTextBox rtbNormal = null!;

    // ───────────── Chi-Cuadrada ─────────────
    private TextBox txtChiNu = null!;
    private TextBox txtChiX = null!;
    private TextBox txtChiSampleSize = null!;
    private TextBox txtChiSampleVariance = null!;
    private TextBox txtChiReferenceVariance = null!;
    private Button btnChiTransfer = null!;
    private Button btnChiCalculate = null!;
    private Button btnChiExample = null!;
    private Button btnChiClear = null!;
    private RichTextBox rtbChi = null!;

    // ───────────── F de Fisher-Snedecor ─────────────
    private TextBox txtFNu1 = null!;
    private TextBox txtFNu2 = null!;
    private TextBox txtFX = null!;
    private TextBox txtFVarianceOne = null!;
    private TextBox txtFVarianceTwo = null!;
    private Button btnFTransfer = null!;
    private Button btnFCalculate = null!;
    private Button btnFExample = null!;
    private Button btnFClear = null!;
    private RichTextBox rtbF = null!;

    public MainForm()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        Text = "BenchProbability — Calculadora de distribuciones de probabilidad";
        Size = new Size(1120, 800);
        MinimumSize = new Size(960, 680);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9F);
        BackColor = ColorNavy;
        ForeColor = ColorText;

        tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI Semibold", 9.5F),
            Padding = new Point(14, 6)
        };

        // La Distribución Normal es la primera pestaña (y la activa por defecto).
        BuildNormalTab();
        BuildChiSquareTab();
        BuildFisherTab();
        BuildBinomialTab();
        BuildHypergeometricTab();
        BuildPoissonTab();

        Controls.Add(tabControl);
        ResumeLayout(false);
    }

    // ═══════════════════════════════ PESTAÑA NORMAL ═══════════════════════════════

    private void BuildNormalTab()
    {
        var inputs = CreateInputGrid();
        txtNormalMu = AddInput(inputs, "Media μ:", "170");
        txtNormalSigma = AddInput(inputs, "Desviación estándar σ:", "30");
        txtNormalRefMin = AddInput(inputs, "Referencia x mín:", "130");
        txtNormalRefMax = AddInput(inputs, "Referencia x máx:", "240");
        txtNormalPoint = AddInput(inputs, "Valor puntual x:", "200");

        btnNormalCalcPoint = CreateButton("Calcular punto", OnNormalCalcPoint);
        btnNormalCalcIntervals = CreateButton("Calcular intervalos", OnNormalCalcIntervals);
        btnNormalLoadExample = CreateButton("Cargar ejemplo del profe", OnNormalLoadExample);
        btnNormalClear = CreateButton("Limpiar", OnNormalClear);

        dgvNormalIntervals = CreateIntervalGrid();
        btnNormalAddInterval = CreateButton("Agregar intervalo", OnNormalAddInterval);
        btnNormalDeleteInterval = CreateButton("Eliminar seleccionado", OnNormalDeleteInterval);

        rtbNormal = CreateOutput();

        var root = CreateRoot(
            new RowStyle(SizeType.AutoSize),       // 0 entradas
            new RowStyle(SizeType.AutoSize),       // 1 botones de punto/ejemplo
            new RowStyle(SizeType.AutoSize),       // 2 etiqueta de intervalos
            new RowStyle(SizeType.Percent, 32F),   // 3 tabla de intervalos
            new RowStyle(SizeType.AutoSize),       // 4 botones de intervalos
            new RowStyle(SizeType.Percent, 68F));  // 5 salida paso a paso

        root.Controls.Add(inputs, 0, 0);
        root.Controls.Add(CreateButtonRow(btnNormalCalcPoint, btnNormalCalcIntervals, btnNormalLoadExample, btnNormalClear), 0, 1);
        root.Controls.Add(CreateHint("Intervalos [a, b] — edite las celdas directamente; todos se calculan con un solo clic."), 0, 2);
        root.Controls.Add(dgvNormalIntervals, 0, 3);
        root.Controls.Add(CreateButtonRow(btnNormalAddInterval, btnNormalDeleteInterval), 0, 4);
        root.Controls.Add(rtbNormal, 0, 5);

        tabNormal = CreateTabPage("Normal", root);
        tabControl.TabPages.Add(tabNormal);
    }

    private DataGridView CreateIntervalGrid()
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            EditMode = DataGridViewEditMode.EditOnEnter,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = ColorOutput,
            BorderStyle = BorderStyle.None,
            GridColor = ColorPanel,
            ForeColor = ColorText,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = ColorInput,
                ForeColor = ColorText,
                SelectionBackColor = ColorButton,
                SelectionForeColor = ColorCyan,
                Alignment = DataGridViewContentAlignment.MiddleLeft
            },
            ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = ColorPanel,
                ForeColor = ColorCyan,
                Font = new Font("Segoe UI Semibold", 9F)
            },
            EnableHeadersVisualStyles = false
        };

        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colA", HeaderText = "a (límite inferior)" });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colB", HeaderText = "b (límite superior)" });
        return grid;
    }

    // ═══════════════════════════════ PESTAÑA CHI-CUADRADA ═══════════════════════════════

    private void BuildChiSquareTab()
    {
        var inputs = CreateInputGrid();
        txtChiNu = AddInput(inputs, "Grados de libertad ν:", "10");
        txtChiX = AddInput(inputs, "Valor x:", "15");

        var auxGrid = CreateInputGrid();
        txtChiSampleSize = AddInput(auxGrid, "Tamaño de muestra n:", "20");
        txtChiSampleVariance = AddInput(auxGrid, "Varianza muestral S²:", "4.5");
        txtChiReferenceVariance = AddInput(auxGrid, "Varianza de referencia σ₀²:", "2");
        btnChiTransfer = CreateButton("Calcular χ² y transferir a x", OnChiTransfer);
        AddFullWidth(auxGrid, btnChiTransfer);
        var auxGroup = CreateGroup("Estadístico auxiliar χ² = (n − 1)·S² / σ₀²", auxGrid);

        btnChiCalculate = CreateButton("Calcular", OnChiCalculate);
        btnChiExample = CreateButton("Cargar ejemplo", OnChiExample);
        btnChiClear = CreateButton("Limpiar", OnChiClear);
        rtbChi = CreateOutput();

        var root = CreateRoot(
            new RowStyle(SizeType.AutoSize),
            new RowStyle(SizeType.AutoSize),
            new RowStyle(SizeType.AutoSize),
            new RowStyle(SizeType.Percent, 100F));

        root.Controls.Add(inputs, 0, 0);
        root.Controls.Add(auxGroup, 0, 1);
        root.Controls.Add(CreateButtonRow(btnChiCalculate, btnChiExample, btnChiClear), 0, 2);
        root.Controls.Add(rtbChi, 0, 3);

        tabChiSquare = CreateTabPage("Chi-Cuadrada", root);
        tabControl.TabPages.Add(tabChiSquare);
    }

    // ═══════════════════════════════ PESTAÑA F DE FISHER ═══════════════════════════════

    private void BuildFisherTab()
    {
        var inputs = CreateInputGrid();
        txtFNu1 = AddInput(inputs, "Grados de libertad ν₁:", "5");
        txtFNu2 = AddInput(inputs, "Grados de libertad ν₂:", "10");
        txtFX = AddInput(inputs, "Valor x:", "2.5");

        var auxGrid = CreateInputGrid();
        txtFVarianceOne = AddInput(auxGrid, "Varianza muestral S₁²:", "8");
        txtFVarianceTwo = AddInput(auxGrid, "Varianza muestral S₂²:", "4");
        btnFTransfer = CreateButton("Calcular F y transferir a x", OnFTransfer);
        AddFullWidth(auxGrid, btnFTransfer);
        var auxGroup = CreateGroup("Estadístico auxiliar F = S₁² / S₂²", auxGrid);

        btnFCalculate = CreateButton("Calcular", OnFCalculate);
        btnFExample = CreateButton("Cargar ejemplo", OnFExample);
        btnFClear = CreateButton("Limpiar", OnFClear);
        rtbF = CreateOutput();

        var root = CreateRoot(
            new RowStyle(SizeType.AutoSize),
            new RowStyle(SizeType.AutoSize),
            new RowStyle(SizeType.AutoSize),
            new RowStyle(SizeType.Percent, 100F));

        root.Controls.Add(inputs, 0, 0);
        root.Controls.Add(auxGroup, 0, 1);
        root.Controls.Add(CreateButtonRow(btnFCalculate, btnFExample, btnFClear), 0, 2);
        root.Controls.Add(rtbF, 0, 3);

        tabFisher = CreateTabPage("F de Fisher-Snedecor", root);
        tabControl.TabPages.Add(tabFisher);
    }

    // ═══════════════════════════════ AYUDANTES DE CONSTRUCCIÓN ═══════════════════════════════

    private static TableLayoutPanel CreateRoot(params RowStyle[] rows)
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = rows.Length,
            BackColor = ColorPanel,
            Padding = new Padding(12),
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        foreach (var row in rows)
        {
            root.RowStyles.Add(row);
        }
        return root;
    }

    private static TableLayoutPanel CreateInputGrid()
    {
        var grid = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            Dock = DockStyle.Top,
            BackColor = ColorPanel,
            Padding = new Padding(4)
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        return grid;
    }

    private static TextBox AddInput(TableLayoutPanel grid, string labelText, string defaultValue)
    {
        int row = grid.RowCount;
        grid.RowCount = row + 1;

        grid.Controls.Add(new Label
        {
            Text = labelText,
            AutoSize = true,
            ForeColor = ColorSlate,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(6, 8, 6, 4)
        }, 0, row);

        var box = new TextBox
        {
            Text = defaultValue,
            Width = 200,
            BackColor = ColorInput,
            ForeColor = ColorText,
            BorderStyle = BorderStyle.FixedSingle,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(3, 4, 3, 4)
        };
        grid.Controls.Add(box, 1, row);
        return box;
    }

    private static void AddFullWidth(TableLayoutPanel grid, Control control)
    {
        int row = grid.RowCount;
        grid.RowCount = row + 1;
        grid.Controls.Add(control, 0, row);
        grid.SetColumnSpan(control, 2);
    }

    private static GroupBox CreateGroup(string title, Control content)
    {
        var group = new GroupBox
        {
            Text = title,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Top,
            ForeColor = ColorCyan,
            BackColor = ColorPanel,
            Padding = new Padding(8),
            Font = new Font("Segoe UI Semibold", 9F),
            Margin = new Padding(0, 8, 0, 8)
        };
        group.Controls.Add(content);
        return group;
    }

    private static FlowLayoutPanel CreateButtonRow(params Button[] buttons)
    {
        var row = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            BackColor = ColorPanel,
            Margin = new Padding(0, 6, 0, 6)
        };
        row.Controls.AddRange(buttons);
        return row;
    }

    private static Button CreateButton(string text, EventHandler onClick)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            Height = 32,
            Padding = new Padding(10, 0, 10, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = ColorButton,
            ForeColor = ColorText,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 0, 8, 0)
        };
        button.FlatAppearance.BorderColor = ColorCyan;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.MouseOverBackColor = ColorEmerald;
        button.Click += onClick;
        return button;
    }

    private static Label CreateHint(string text)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            ForeColor = ColorSlate,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Italic),
            Margin = new Padding(4, 6, 4, 2)
        };
    }

    private static RichTextBox CreateOutput()
    {
        return new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            Font = new Font("Consolas", 10F),
            BackColor = ColorOutput,
            ForeColor = ColorText,
            BorderStyle = BorderStyle.FixedSingle,
            WordWrap = false,
            ScrollBars = RichTextBoxScrollBars.Both,
            Margin = new Padding(0, 6, 0, 0)
        };
    }

    private static TabPage CreateTabPage(string title, Control content)
    {
        var page = new TabPage(title)
        {
            BackColor = ColorPanel,
            ForeColor = ColorText,
            Padding = new Padding(4)
        };
        content.Dock = DockStyle.Fill;
        page.Controls.Add(content);
        return page;
    }
}
