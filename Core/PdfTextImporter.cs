using UglyToad.PdfPig;

namespace MatrixSolver.Core;

public static class PdfTextImporter
{
    public static string ExtractText(string path)
    {
        using var document = PdfDocument.Open(path);
        return string.Join(Environment.NewLine, document.GetPages().Select(page => page.Text));
    }
}
