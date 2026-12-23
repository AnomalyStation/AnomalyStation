namespace Anomaly.Core.Locale;

/// <summary>
/// A language's rule for choosing a word form by a number, written as gettext's <c>Plural-Forms</c> expression
/// (<c>nplurals=3; plural=(n%10==1 &amp;&amp; n%100!=11 ? 0 : ...);</c>), so a new language brings its rule as data: the
/// expression for every language is published in the gettext manual. The expression is C's integer arithmetic over
/// <c>n</c> with <c>?:</c>, <c>||</c>, <c>&amp;&amp;</c>, comparisons, <c>+ - * / %</c>, <c>!</c> and parentheses.
/// </summary>
public sealed class PluralRule
{
    /// <summary>English and every language with one form for 1 and another for the rest.</summary>
    public const string OneOther = "nplurals=2; plural=(n != 1);";

    readonly string _src;
    int _pos;
    long _n;

    /// <summary>How many forms the language has.</summary>
    public int Count { get; }

    public PluralRule(string pluralForms)
    {
        string text = string.IsNullOrWhiteSpace(pluralForms) ? OneOther : pluralForms;
        int count = 2, at = text.IndexOf("nplurals", StringComparison.Ordinal);
        if (at >= 0)
        {
            int eq = text.IndexOf('=', at), semi = text.IndexOf(';', at);
            if (eq > 0 && semi > eq) int.TryParse(text.AsSpan(eq + 1, semi - eq - 1).Trim(), out count);
        }
        Count = Math.Max(1, count);
        at = text.IndexOf("plural=", StringComparison.Ordinal);
        _src = at < 0 ? "0" : text.Substring(at + 7).TrimEnd().TrimEnd(';');
        Index(1);       // a malformed expression fails here, at load, not in the middle of a round
    }

    /// <summary>The index of the form for <paramref name="n"/>, within <c>0..Count-1</c>. A fraction uses its whole part.</summary>
    public int Index(double n)
    {
        lock (this)
        {
            _n = (long)Math.Abs(Math.Truncate(n));
            _pos = 0;
            long value = Ternary();
            Skip();
            if (_pos != _src.Length) throw new FormatException("Plural-Forms: unexpected '" + _src.Substring(_pos) + "'");
            return (int)Math.Clamp(value, 0, Count - 1);
        }
    }

    void Skip() { while (_pos < _src.Length && char.IsWhiteSpace(_src[_pos])) _pos++; }

    bool Eat(string op)
    {
        Skip();
        if (string.CompareOrdinal(_src, _pos, op, 0, op.Length) != 0) return false;
        _pos += op.Length;
        return true;
    }

    long Ternary()
    {
        long cond = Or();
        if (!Eat("?")) return cond;
        long a = Ternary();
        if (!Eat(":")) throw new FormatException("Plural-Forms: ':' expected");
        long b = Ternary();
        return cond != 0 ? a : b;
    }

    long Or() { long v = And(); while (Eat("||")) { long r = And(); v = (v != 0 || r != 0) ? 1 : 0; } return v; }
    long And() { long v = Equal(); while (Eat("&&")) { long r = Equal(); v = (v != 0 && r != 0) ? 1 : 0; } return v; }

    long Equal()
    {
        long v = Compare();
        while (true)
        {
            if (Eat("==")) v = v == Compare() ? 1 : 0;
            else if (Eat("!=")) v = v != Compare() ? 1 : 0;
            else return v;
        }
    }

    long Compare()
    {
        long v = Sum();
        while (true)
        {
            if (Eat("<=")) v = v <= Sum() ? 1 : 0;
            else if (Eat(">=")) v = v >= Sum() ? 1 : 0;
            else if (Eat("<")) v = v < Sum() ? 1 : 0;
            else if (Eat(">")) v = v > Sum() ? 1 : 0;
            else return v;
        }
    }

    long Sum()
    {
        long v = Product();
        while (true)
        {
            if (Eat("+")) v += Product();
            else if (Eat("-")) v -= Product();
            else return v;
        }
    }

    long Product()
    {
        long v = Unary();
        while (true)
        {
            if (Eat("*")) v *= Unary();
            else if (Eat("/")) { long d = Unary(); v = d == 0 ? 0 : v / d; }
            else if (Eat("%")) { long d = Unary(); v = d == 0 ? 0 : v % d; }
            else return v;
        }
    }

    long Unary()
    {
        Skip();
        // "!=" never starts a unary expression, so a lone '!' is negation
        if (_pos < _src.Length && _src[_pos] == '!') { _pos++; return Unary() == 0 ? 1 : 0; }
        if (Eat("(")) { long v = Ternary(); if (!Eat(")")) throw new FormatException("Plural-Forms: ')' expected"); return v; }
        if (Eat("n")) return _n;
        int start = _pos;
        while (_pos < _src.Length && char.IsAsciiDigit(_src[_pos])) _pos++;
        if (_pos == start) throw new FormatException("Plural-Forms: unexpected '" + _src.Substring(start) + "'");
        return long.Parse(_src.AsSpan(start, _pos - start));
    }
}
