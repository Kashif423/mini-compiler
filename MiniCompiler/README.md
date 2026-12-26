# Mini Compiler (C# Windows Forms)

## Run
Open `MiniCompiler.csproj` in Visual Studio 2022 (.NET 8, ".NET desktop development") and press F5.

## Use
Choose a grammar, choose an example (or type your own code), press **Compile**, then open the tabs.
If a phase fails, the yellow box shows the error and the later phases do not run.

## Language
- Arithmetic: `x = 2 + 3 * 4;` or `2 + 3;`  (+ - * /, brackets, unary minus, int and float)
- Parentheses: `(()())`  (round brackets only)
- Declaration: `int a = 5, b = a * 2;`  `float f;`  `char c = 'x';`
- `//` starts a comment. There is no if/while/input.

## Viva guide
| Requirement | File | Explain it like this |
|---|---|---|
| Lexer | Lexer.cs | Reads characters one by one and groups them into tokens. |
| Symbol table | HashSymbolTable.cs | Hash table with chaining: name, type, value, line. |
| LL(1) | Grammar.cs, LL1Parser.cs | FIRST/FOLLOW build table M. A stack expands non-terminals and matches terminals. Left recursion is removed. |
| LR(1) | LR1Parser.cs | Items with lookahead, closure and goto build ACTION/GOTO. Then shift and reduce. |
| Semantic (SDT) | SemanticAnalyzer.cs | On each LR reduce, an action computes type and value and emits three address code. |
| Optimisation | Optimizer.cs | Algebraic simplification, propagation, constant folding, dead code elimination. |
| Code generation | CodeGenerator.cs | Each instruction becomes LOAD, operation, STORE on register R1. |

Semantic errors: undeclared variable, redeclaration, type mismatch, division by zero,
arithmetic on char, overflow, left side of `=` not a variable.

Parentheses have no values, so the SDT counts `pairs` and `depth`, and code is generated for those.

Every value is written in the source, so the optimiser can often reduce code to plain assignments.
