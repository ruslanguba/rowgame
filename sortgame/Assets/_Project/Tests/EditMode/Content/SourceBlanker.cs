using System;
using System.Text;

namespace Hourglass.Tests.Content
{
    /// <summary>
    /// Blanks what is not code before the size gate scans it: comments, preprocessor lines and literals, including
    /// verbatim strings and the literals nested inside interpolation holes (the holes themselves stay code-aware so
    /// their braces never leak). Newlines are kept, so line numbers survive.
    /// </summary>
    public static class SourceBlanker
    {
        /// <summary>Replaces comments, preprocessor lines and literals with spaces, keeping every newline.</summary>
        public static string Blank(string text)
        {
            var result = new StringBuilder(text.Length);
            int i = 0;
            while (i < text.Length)
            {
                int end = LiteralEnd(text, i);
                if (end == i)
                {
                    result.Append(text[i]);
                    i++;
                    continue;
                }

                for (int k = i; k < end; k++)
                {
                    result.Append(text[k] == '\n' ? '\n' : ' ');
                }

                i = end;
            }

            return result.ToString();
        }

        /// <summary>End of the comment, directive or literal starting at <paramref name="i"/>, or <paramref name="i"/>.</summary>
        private static int LiteralEnd(string text, int i)
        {
            char c = text[i];
            char next = i + 1 < text.Length ? text[i + 1] : '\0';
            if ((c == '/' && next == '/') || (c == '#' && StartsLine(text, i)))
            {
                int newline = text.IndexOf('\n', i);
                return newline < 0 ? text.Length : newline;
            }

            if (c == '/' && next == '*')
            {
                int close = text.IndexOf("*/", i + 2, StringComparison.Ordinal);
                return close < 0 ? text.Length : close + 2;
            }

            if (c == '\'')
            {
                int k = i + 1;
                while (k < text.Length && text[k] != '\'')
                {
                    k += text[k] == '\\' ? 2 : 1;
                }

                return Math.Min(k + 1, text.Length);
            }

            return c == '"' || ((c == '$' || c == '@') && (next == '"' || next == '$' || next == '@'))
                ? StringEnd(text, i)
                : i;
        }

        private static bool StartsLine(string text, int i)
        {
            for (int k = i - 1; k >= 0 && text[k] != '\n'; k--)
            {
                if (!char.IsWhiteSpace(text[k]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>End of a string literal; holes of an interpolated string are code with literals of their own.</summary>
        private static int StringEnd(string text, int i)
        {
            bool verbatim = false;
            bool interpolated = false;
            while (text[i] == '$' || text[i] == '@')
            {
                verbatim |= text[i] == '@';
                interpolated |= text[i] == '$';
                i++;
            }

            int k = i + 1;
            while (k < text.Length)
            {
                char c = text[k];
                char next = k + 1 < text.Length ? text[k + 1] : '\0';
                if (interpolated && c == '{')
                {
                    k = next == '{' ? k + 2 : HoleEnd(text, k + 1);
                }
                else if (!verbatim && c == '\\')
                {
                    k += 2;
                }
                else if (c == '"' && verbatim && next == '"')
                {
                    k += 2;
                }
                else if (c == '"')
                {
                    return k + 1;
                }
                else
                {
                    k++;
                }
            }

            return text.Length;
        }

        /// <summary>Index just after the "}" that closes an interpolation hole starting at <paramref name="k"/>.</summary>
        private static int HoleEnd(string text, int k)
        {
            int depth = 1;
            while (k < text.Length)
            {
                int end = LiteralEnd(text, k);
                if (end != k)
                {
                    k = end;
                    continue;
                }

                depth += text[k] == '{' ? 1 : text[k] == '}' ? -1 : 0;
                k++;
                if (depth == 0)
                {
                    return k;
                }
            }

            return text.Length;
        }
    }
}
