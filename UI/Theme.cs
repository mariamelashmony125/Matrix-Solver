using System.Drawing;

namespace MatrixSolver.UI;

// All colors and fonts of the program live here, so every page looks the same.
internal static class Theme
{
    // Main palette
    public static readonly Color Forest = Color.FromArgb(0x17, 0x3F, 0x3A);      // #173F3A
    public static readonly Color Sage = Color.FromArgb(0xA7, 0xC4, 0xA0);        // #A7C4A0
    public static readonly Color Cream = Color.FromArgb(0xF2, 0xEF, 0xE6);       // #F2EFE6
    public static readonly Color Beige = Color.FromArgb(0xE9, 0xDC, 0xCF);       // #E9DCCF
    public static readonly Color Terracotta = Color.FromArgb(0xD9, 0xA1, 0x7C);  // #D9A17C

    // Roles
    public static readonly Color Background = Cream;
    public static readonly Color Surface = Color.FromArgb(0xFB, 0xF9, 0xF4);     // a lighter cream for cards
    public static readonly Color Text = Forest;
    public static readonly Color Muted = Color.FromArgb(0x5F, 0x74, 0x6E);
    public static readonly Color Border = Color.FromArgb(0xD8, 0xCE, 0xBF);

    // Matrix highlighting
    public static readonly Color RowHighlight = Color.FromArgb(0xDF, 0xEA, 0xDB);     // light sage
    public static readonly Color ColumnHighlight = Color.FromArgb(0xEC, 0xF2, 0xE8);  // very light sage
    public static readonly Color PivotHighlight = Terracotta;
    public static readonly Color TargetHighlight = Beige;

    // Result banners
    public static readonly Color UniqueColor = Sage;
    public static readonly Color InfiniteColor = Beige;
    public static readonly Color NoSolutionColor = Terracotta;

    // Fonts
    public static Font Heading(float size = 16) => new Font("Segoe UI", size, FontStyle.Bold);
    public static Font Body(float size = 10) => new Font("Segoe UI", size);
    public static Font Mono(float size = 11) => new Font("Consolas", size);
}
