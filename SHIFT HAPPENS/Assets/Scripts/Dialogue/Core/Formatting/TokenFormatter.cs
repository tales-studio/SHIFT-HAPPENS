using System.Text.RegularExpressions;

namespace ShiftHappens.Dialogue
{
    public sealed class TokenFormatter : ILineFormatter
    {
        private static readonly Regex TokenPattern = new Regex(@"\{(\w+)\}");

        private readonly ITokenResolver resolver;
        private readonly string marker;
        private readonly MatchEvaluator evaluator;

        public TokenFormatter(ITokenResolver resolver, string marker = "")
        {
            this.resolver = resolver;
            this.marker = marker ?? string.Empty;
            evaluator = Resolve;
        }

        public string Format(string line)
        {
            if (resolver == null || string.IsNullOrEmpty(line)) return line;

            return TokenPattern.Replace(line, evaluator);
        }

        private string Resolve(Match match)
        {
            return resolver.TryResolve(match.Groups[1].Value, out string value) ? marker + value + marker : match.Value;
        }
    }
}
