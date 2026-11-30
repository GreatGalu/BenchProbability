namespace BenchProbability.Forms;

/// <summary>
/// Definición de campos de las pestañas discretas (Binomial, Hipergeométrica y Poisson).
/// </summary>
public partial class MainForm
{
    private void BuildBinomialTab()
    {
        BuildDistributionTab(
            distribution: "binomial",
            title: "Binomial",
            mainFields: new[]
            {
                new FieldSpec("trials", "Número de ensayos n", "10"),
                new FieldSpec("p", "Probabilidad de éxito p (opcional)", "0.3"),
                new FieldSpec("mu", "Media μ (opcional)", ""),
                new FieldSpec("k", "Número de éxitos k (opcional)", "4")
            },
            auxFields: Array.Empty<FieldSpec>(),
            auxTitle: string.Empty,
            transferText: string.Empty,
            exampleText: "Cargar ejemplo",
            includeIntervals: false);
    }

    private void BuildHypergeometricTab()
    {
        BuildDistributionTab(
            distribution: "hypergeometric",
            title: "Hipergeométrica",
            mainFields: new[]
            {
                new FieldSpec("population", "Población N", "50"),
                new FieldSpec("successes", "Éxitos en la población K", "10"),
                new FieldSpec("sample", "Tamaño de muestra n", "8"),
                new FieldSpec("k", "Éxitos en la muestra k (opcional)", "2")
            },
            auxFields: Array.Empty<FieldSpec>(),
            auxTitle: string.Empty,
            transferText: string.Empty,
            exampleText: "Cargar ejemplo",
            includeIntervals: false);
    }

    private void BuildPoissonTab()
    {
        BuildDistributionTab(
            distribution: "poisson",
            title: "Poisson",
            mainFields: new[]
            {
                new FieldSpec("lambda", "Tasa media λ (opcional)", "3"),
                new FieldSpec("probability", "P(X ≤ k) para despejar λ (opcional)", ""),
                new FieldSpec("k", "Número de eventos k (opcional)", "2")
            },
            auxFields: Array.Empty<FieldSpec>(),
            auxTitle: string.Empty,
            transferText: string.Empty,
            exampleText: "Cargar ejemplo",
            includeIntervals: false);
    }
}
