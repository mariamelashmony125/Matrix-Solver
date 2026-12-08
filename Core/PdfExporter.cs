using System.Text;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace MatrixSolver.Core;

// Saves a text report as a simple PDF (Courier font, A4 pages).
// It uses PdfPig, the same library that is already used for importing PDFs.
public static class PdfExporter
{
    private const int FontSize = 9;
    private const int LineHeight = 12;
    private const int Margin = 40;
    private const int PageHeight = 842;     // A4 height in points
    private const int MaxCharsPerLine = 90; // Courier 9pt: about 5.4 points per character

    public static void Save(string path, string reportText)
    {
        // 1) Cut the report into lines that fit on the page.
        var lines = new List<string>();
        foreach (string rawLine in reportText.Replace("\r", "").Split('\n'))
        {
            string line = ToAscii(rawLine);
            if (line.Length == 0) { lines.Add(""); continue; }
            while (line.Length > MaxCharsPerLine)
            {
                lines.Add(line.Substring(0, MaxCharsPerLine));
                line = line.Substring(MaxCharsPerLine);
            }
            lines.Add(line);
        }

        // 2) Write the lines page by page.
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Courier);
        int linesPerPage = (PageHeight - 2 * Margin) / LineHeight;

        for (int start = 0; start < lines.Count; start += linesPerPage)
        {
            PdfPageBuilder page = builder.AddPage(PageSize.A4);
            int y = PageHeight - Margin;
            for (int i = start; i < Math.Min(start + linesPerPage, lines.Count); i++)
            {
                if (lines[i].Length > 0)
                    page.AddText(lines[i], FontSize, new PdfPoint(Margin, y), font);
                y -= LineHeight;
            }
        }

        File.WriteAllBytes(path, builder.Build());
    }

    // The standard PDF fonts only know basic characters, so replace the special math symbols.
    private static string ToAscii(string text)
    {
        var result = new StringBuilder();
        foreach (char ch in text)
        {
            if (ch == '→') result.Append("->");
            else if (ch == '↔') result.Append("<->");
            else if (ch == '−' || ch == '–') result.Append('-');
            else if (ch == '·' || ch == '×') result.Append('*');
            else if (ch == '÷') result.Append('/');
            else if (ch >= ' ' && ch <= '~') result.Append(ch);
            else result.Append('?');
        }
        return result.ToString();
    }
}
