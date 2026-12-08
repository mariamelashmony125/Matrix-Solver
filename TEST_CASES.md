# Mathematical test cases

**Gaussian now makes every pivot a Leading One (Solve System only). Cases re-run after that change.**

**How these were tested:** the C# project could not be compiled here (no .NET SDK). The algorithm of
`GaussianSolver` / `MatrixParser` was ported line-by-line to Python (`TestScripts/algorithm_check.py`,
run with `python algorithm_check.py`) and these cases were run there. Results below were also checked by hand.
**The C# program itself, its screens and the PDF export have NOT been run.** Please re-run these cases in the real
application after building (type them in as described).

**Bug found and fixed (equations typed as text):** `MatrixParser.ParseEquations` counted the internal name `#rhs` (the constants) as a variable.
This made a second constants column, turned unique systems into "infinite" and printed `#rhs` in the result. Fixed in `Core/MatrixParser.cs`.
The Python check now mirrors the fixed C# code, and cases 1, 4, 6 must show NO variable called `#rhs` and the correct classification.

| # | Case (Solve System, input as equations) | Expected | Result of the algorithm check |
|---|---|---|---|
| 1 | Unique: `x + y + z = 6`, `2y + 5z = -4`, `2x + 5y - z = 27` | x=5, y=3, z=-2 | Unique: x=5, y=3, z=-2 (Gaussian and Gauss-Jordan agree) |
| 2 | Infinite: `x + 2y + z = 4`, `2x + 4y + 2z = 8`, `x - y = 1` | 1 free variable | Infinite: x = 2 − (1/3)t, y = 1 − (1/3)t, z = t |
| 3 | No solution: `x + y = 2`, `2x + 2y = 5` | contradiction | No solution (row 0 0 \| 1) |
| 4 | More equations than variables: `x + y = 3`, `x - y = 1`, `2x + y = 5` | x=2, y=1 | Unique: x=2, y=1 |
| 4b | Same, inconsistent: last equation `2x + y = 6` | none | No solution |
| 5 | Fewer equations than variables: `x + y + z = 6`, `y + 2z = 7` | infinite | Infinite: x = −1 + t, y = 7 − 2t, z = t |
| 6 | Zero entry / row swap: `y + z = 3`, `x + y = 2`, `2x + y + z = 5` | x=1, y=1, z=2 | Unique: y=1, z=2, x=1 (rows were swapped) |
| 6b | Custom names: `2a + 3b = 8`, `a - b = -1` | a=1, b=2 | Unique: a=1, b=2 |
| 6d | Zero pivot in column 1: `0x + y + z = 3`, `x + y = 2`, `2x + y + z = 5` | x=1, y=1, z=2 | Unique: x=1, y=1, z=2 (R1 ↔ R2 done first) |
| 6e | Free column in the middle: `x + y + z = 3`, `2x + 2y + 3z = 7` | y free | Infinite: x = 2 − t, y = t (free), z = 1 |
| 6c | All-zero system: `0x + 0y = 0` (twice) | both free | Infinite: x = t1, y = t2 |

## Reduce Matrix (no constants column)
REF now also makes every pivot a Leading One (1), with zeros below it. RREF additionally clears above each pivot.
In the program the last column of the grid is always the constants column, so the program also solves these as systems (the table below shows only the reduced matrices).

| # | Matrix | REF result | RREF result |
|---|---|---|---|
| 7 | 3×4 rectangular `[1 2 3 4; 2 4 6 9; 1 0 1 1]` | `[1 2 3 4; 0 1 1 3/2; 0 0 0 1]` | `[1 0 1 0; 0 1 1 0; 0 0 0 1]` |
| 8 | General matrix needing a swap `[0 0 2 4; 0 3 1 1; 1 1 1 1]` | `[1 1 1 1; 0 1 1/3 1/3; 0 0 1 2]` | `[1 0 0 -2/3; 0 1 0 -1/3; 0 0 1 2]` |
| 8b | 2×5 `[2 4 6 8 10; 1 2 3 5 6]` | `[1 2 3 4 5; 0 0 0 1 1]` | `[1 2 3 0 1; 0 0 0 1 1]` |
| 8c | Rank 1 `[1 2 3; 2 4 6; 3 6 9]` | `[1 2 3; 0 0 0; 0 0 0]` | same |

Full output: run the script. Not tested: UI, PDF export, PDF import, input-validation dialogs, Reset/Clear All.
