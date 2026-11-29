namespace Hourglass.Tests.Content
{
    /// <summary>One measured body (method, constructor, operator, accessor or lambda member) of a source file.</summary>
    public readonly struct MethodBody
    {
        public string Name { get; }

        /// <summary>1-based line of the opening brace.</summary>
        public int Line { get; }

        /// <summary>Lines from the opening brace to the closing brace, both included.</summary>
        public int Length { get; }

        public MethodBody(string name, int line, int length)
        {
            Name = name;
            Line = line;
            Length = length;
        }
    }
}
