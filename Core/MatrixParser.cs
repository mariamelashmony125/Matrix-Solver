using System.Globalization;
using System.Text.RegularExpressions;

namespace MatrixSolver.Core;

public static class MatrixParser
{
    // Reads a number such as 3, -2.5 or a fraction like 1/2. Returns false if the text is not a valid number.
    public static bool TryParseNumber(string text, out double value)
    {
        value = 0;
        text = text.Trim();
        int slash = text.IndexOf('/');
        if (slash > 0)
        {
            bool topOk = double.TryParse(text.Substring(0, slash), NumberStyles.Float, CultureInfo.InvariantCulture, out double top);
            bool bottomOk = double.TryParse(text.Substring(slash + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out double bottom);
            if (!topOk || !bottomOk || Math.Abs(bottom) < 1e-12) return false;
            value = top / bottom;
        }
        else if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
        {
            return false;
        }
        return double.IsFinite(value);
    }

    // Checks a variable name such as x, y, a, x1. Must start with a letter.
    public static bool IsValidVariableName(string name) =>
        Regex.IsMatch(name, @"^[A-Za-z][A-Za-z0-9]*$");

    public static Matrix ParseMatrixText(string text)
    {
        var rows = new List<double[]>();
        foreach (string raw in text.Split(new[] { '\r', '\n', ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string line = raw.Trim();
            if (line.Length == 0) continue;
            string[] parts = Regex.Split(line, @"[\s,]+").Where(p => p.Length > 0).ToArray();
            var row = new List<double>();
            foreach (string part in parts)
            {
                if (!TryParseNumber(part, out double value))
                    throw new FormatException($"'{part}' is not a valid number. Use a dot for decimal values.");
                row.Add(value);
            }
            rows.Add(row.ToArray());
        }
        return Matrix.FromRows(rows);
    }

    // Converts equations like "2x + 3y = 5" into an augmented matrix.
    // variableNames receives the names in the order they first appear (x, y, ...).
    public static Matrix ParseEquations(string text, out List<string> variableNames)
    {
        var equations = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                            .Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
        if (equations.Count == 0) throw new ArgumentException("Enter at least one equation.");

        var parsed = equations.Select(ParseEquation).ToList();
        var variables = new List<string>();
        variableNames = variables;
        foreach (var equation in parsed)
            foreach (string variable in equation.Keys)
                // "#rhs" is only the internal name of the constants, it is NOT a variable.
                if (variable != "#rhs" && !variables.Contains(variable, StringComparer.OrdinalIgnoreCase))
                    variables.Add(variable);

        if (variables.Count == 0)
            throw new FormatException("No variables were found. Example: 2x + 3y = 5");

        var values = new double[equations.Count, variables.Count + 1];
        for (int r = 0; r < parsed.Count; r++)
        {
            for (int c = 0; c < variables.Count; c++)
                values[r, c] = parsed[r].GetValueOrDefault(variables[c]);
            // Move variable terms to the left and constants to the right.
            values[r, variables.Count] = parsed[r].GetValueOrDefault("#rhs");
        }
        return new Matrix(values);
    }

    private static Dictionary<string, double> ParseEquation(string equation)
    {
        string[] sides = Regex.Replace(equation, @"\s+", "").Split('=');
        if (sides.Length != 2 || sides.Any(s => s.Length == 0))
            throw new FormatException($"'{equation}' must contain exactly one '=' with an expression on each side.");

        var left = ParseExpression(sides[0]);
        var right = ParseExpression(sides[1]);
        var result = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

        foreach (string key in left.Keys.Concat(right.Keys).Where(k => k != "#constant")
                     .Distinct(StringComparer.OrdinalIgnoreCase))
            result[key] = left.GetValueOrDefault(key) - right.GetValueOrDefault(key);

        result["#rhs"] = right.GetValueOrDefault("#constant") - left.GetValueOrDefault("#constant");
        return result;
    }

    private static Dictionary<string, double> ParseExpression(string expression)
    {
        // Supported linear terms: 2x, -x, +3.5y, 4, -2, 2*x.
        var result = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var matches = Regex.Matches(expression, @"[+-]?[^+-]+");
        if (matches.Count == 0) throw new FormatException($"Cannot read expression '{expression}'.");

        int consumed = 0;
        foreach (Match match in matches)
        {
            if (match.Index != consumed)
                throw new FormatException($"Cannot read expression '{expression}'.");
            consumed += match.Length;
            string term = match.Value;
            int sign = 1;
            if (term[0] == '+') term = term[1..];
            else if (term[0] == '-') { sign = -1; term = term[1..]; }
            if (term.Length == 0) throw new FormatException("A sign must be followed by a number or variable.");

            term = term.Replace("*", "");
            var variableMatch = Regex.Match(term, @"^((?:\d+(?:\.\d*)?|\.\d+)?)([A-Za-z][A-Za-z0-9]*)$");
            if (variableMatch.Success)
            {
                string number = variableMatch.Groups[1].Value;
                string variable = variableMatch.Groups[2].Value;
                double coefficient = number.Length == 0 ? 1 :
                    double.Parse(number, CultureInfo.InvariantCulture);
                result[variable] = result.GetValueOrDefault(variable) + sign * coefficient;
            }
            else if (double.TryParse(term, NumberStyles.Float, CultureInfo.InvariantCulture, out double constant))
            {
                result["#constant"] = result.GetValueOrDefault("#constant") + sign * constant;
            }
            else
            {
                throw new FormatException($"Invalid term '{match.Value}' in '{expression}'. Use linear terms such as 2x, -y or 4.");
            }
        }
        if (consumed != expression.Length)
            throw new FormatException($"Cannot read expression '{expression}'.");
        return result;
    }
}
