using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Hourglass.Tests.Content
{
    /// <summary>
    /// Measures C# source text for the size limits (02-CODE_RULES §2a) without a compiler. The text is blanked first
    /// (<see cref="SourceBlanker"/>); then, outside any body, a brace block is
    /// a body when its header declares a method, constructor, operator or accessor, or when the member's expression
    /// opens a lambda block. A misread shows up as unbalanced braces, and <see cref="Methods"/> throws on those, so
    /// a long body can never hide behind a scanning error.
    /// </summary>
    public static class SourceMeasure
    {
        private static readonly HashSet<string> Statements = new HashSet<string>
        {
            "if", "for", "foreach", "while", "switch", "catch", "using", "lock", "else", "do", "try", "finally",
            "fixed", "checked", "unchecked", "return", "new", "when"
        };

        private static readonly HashSet<string> Accessors = new HashSet<string> { "get", "set", "init", "add", "remove" };

        private static readonly Regex Whitespace = new Regex(@"\s+");
        private static readonly Regex TrailingGenerics = new Regex(@"<[^<>]*>$");
        private static readonly Regex TrailingName = new Regex(@"([A-Za-z_][A-Za-z0-9_]*)$");
        private static readonly Regex TrailingOperator = new Regex(@"\boperator\s*([^\sA-Za-z0-9_]+|true|false)$");
        private static readonly Regex HeaderEnd = new Regex(@"\)\s*(:\s*(base|this)\s*\(|where\s)");
        private static readonly Regex AccessorHeader = new Regex(@"^((public|private|protected|internal)\s+)*(get|set|init|add|remove)$");

        public static int LineCount(string text)
        {
            int lines = 1;
            foreach (char c in text)
            {
                if (c == '\n')
                {
                    lines++;
                }
            }

            return text.EndsWith("\n") ? lines - 1 : lines;
        }

        /// <summary>Every measured body in file order. Throws <see cref="FormatException"/> when braces do not balance.</summary>
        public static List<MethodBody> Methods(string text)
        {
            var scanner = new BodyScanner(SourceBlanker.Blank(text));
            scanner.Run();
            if (!scanner.IsBalanced)
            {
                throw new FormatException("braces or parentheses do not balance after blanking literals; " +
                                          "SourceMeasure misread this file, so its bodies cannot be trusted");
            }

            return scanner.Bodies;
        }

        /// <summary>The member name when a block header declares a body; otherwise null.</summary>
        private static string DeclaredName(string header)
        {
            string h = StripAttributes(Whitespace.Replace(header, " ").Trim());
            Match accessor = AccessorHeader.Match(h);
            if (accessor.Success)
            {
                return accessor.Groups[3].Value;
            }

            if (h.Contains("=>"))
            {
                return LambdaMemberName(h);
            }

            Match end = HeaderEnd.Match(h);
            string signature = end.Success ? h.Substring(0, end.Index + 1) : h;
            if (!signature.EndsWith(")") || StartsWithStatement(signature))
            {
                return null;
            }

            int open = LastGroupStart(signature);
            string before = signature.Substring(0, open).TrimEnd();
            return before.Contains("=") ? null : NameAtEnd(before);
        }

        /// <summary>A member whose expression opens a block (<c>X => Get(() => {</c>, <c>_f = () => {</c>).</summary>
        private static string LambdaMemberName(string h)
        {
            int cut = h.IndexOf("=>", StringComparison.Ordinal);
            int parens = 0;
            for (int i = 0; i < cut; i++)
            {
                parens += h[i] == '(' ? 1 : h[i] == ')' ? -1 : 0;
                // A field's "=" ends the name; a default value's "=" inside a parameter list does not.
                if (parens == 0 && h[i] == '=' && h[i + 1] != '=' && (i == 0 || "!<>=".IndexOf(h[i - 1]) < 0))
                {
                    cut = i;
                    break;
                }
            }

            string before = h.Substring(0, cut).TrimEnd();
            if (before.EndsWith(")"))
            {
                before = before.Substring(0, LastGroupStart(before)).TrimEnd();
            }

            return StartsWithStatement(before) ? null : NameAtEnd(before);
        }

        private static string NameAtEnd(string before)
        {
            Match op = TrailingOperator.Match(before);
            if (op.Success)
            {
                return "operator" + op.Groups[1].Value;
            }

            Match name = TrailingName.Match(TrailingGenerics.Replace(before, string.Empty).TrimEnd());
            return name.Success && !Statements.Contains(name.Value) ? name.Value : null;
        }

        /// <summary>Index of the "(" that opens the last top-level parenthesis group of a text ending in ")".</summary>
        private static int LastGroupStart(string h)
        {
            int depth = 0;
            for (int i = h.Length - 1; i >= 0; i--)
            {
                depth += h[i] == ')' ? 1 : h[i] == '(' ? -1 : 0;
                if (depth == 0)
                {
                    return i;
                }
            }

            return 0;
        }

        private static bool StartsWithStatement(string h)
        {
            int end = 0;
            while (end < h.Length && char.IsLetter(h[end]))
            {
                end++;
            }

            return Statements.Contains(h.Substring(0, end));
        }

        private static string StripAttributes(string h)
        {
            while (h.StartsWith("["))
            {
                int depth = 0;
                int close = -1;
                for (int i = 0; i < h.Length && close < 0; i++)
                {
                    depth += h[i] == '[' ? 1 : h[i] == ']' ? -1 : 0;
                    close = depth == 0 ? i : -1;
                }

                if (close < 0)
                {
                    return h;
                }

                h = h.Substring(close + 1).TrimStart();
            }

            return h;
        }

        /// <summary>One pass over blanked code: brace and parenthesis depth, and the header text before each "{".</summary>
        private sealed class BodyScanner
        {
            private readonly string _code;
            private int _depth;
            private int _parens;
            private int _line = 1;
            private int _headerStart;
            private int _bodyDepth = -1;
            private int _bodyLine;
            private string _bodyName;

            public List<MethodBody> Bodies { get; } = new List<MethodBody>();

            public bool IsBalanced => _depth == 0 && _parens == 0 && _bodyName == null;

            public BodyScanner(string code)
            {
                _code = code;
            }

            public void Run()
            {
                for (int i = 0; i < _code.Length; i++)
                {
                    char c = _code[i];
                    _line += c == '\n' ? 1 : 0;
                    _parens += c == '(' ? 1 : c == ')' ? -1 : 0;
                    if (c == '{')
                    {
                        Open(i);
                    }
                    else if (c == '}')
                    {
                        Close(i);
                    }
                    else if (c == ';' && _parens == 0)
                    {
                        SkipHeader(i);
                    }
                }
            }

            private void Open(int i)
            {
                if (_bodyName == null)
                {
                    string header = _code.Substring(_headerStart, i - _headerStart);
                    // Inside an argument list only a lambda opens a body; `base(new X { Y = 1 })` is an initializer.
                    string name = _parens == 0 || header.Contains("=>") ? DeclaredName(header) : null;
                    if (name != null)
                    {
                        _bodyName = name;
                        _bodyDepth = _depth;
                        _bodyLine = _line;
                    }
                }

                _depth++;
                if (_parens == 0)
                {
                    SkipHeader(i);
                }
            }

            private void Close(int i)
            {
                _depth--;
                if (_bodyName != null && _depth == _bodyDepth)
                {
                    Bodies.Add(new MethodBody(_bodyName, _bodyLine, _line - _bodyLine + 1));
                    _bodyName = null;
                }

                if (_parens == 0)
                {
                    SkipHeader(i);
                }
            }

            /// <summary>Outside a body, the next header starts after this character.</summary>
            private void SkipHeader(int i)
            {
                if (_bodyName == null)
                {
                    _headerStart = i + 1;
                }
            }
        }
    }
}
