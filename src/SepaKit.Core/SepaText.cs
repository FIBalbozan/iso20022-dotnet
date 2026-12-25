using System.Collections.Frozen;
using System.Globalization;
using System.Text;

namespace SepaKit;

/// <summary>Works with the Latin character set that every bank in SEPA supports.</summary>
/// <remarks>The character set is defined in section 1.4 of the EPC implementation guidelines (EPC132-08).</remarks>
public static class SepaText
{
    private const string Punctuation = "/-?:().,'+ ";
    private const char Replacement = '.';

    // Characters that Unicode does not decompose into a base letter and a mark, or for which
    // another spelling is more common.
    private static readonly FrozenDictionary<char, string> Replacements = new Dictionary<char, string>
    {
        ['ä'] = "ae",
        ['ö'] = "oe",
        ['ü'] = "ue",
        ['ß'] = "ss",
        ['ẞ'] = "SS",
        ['Ä'] = "AE",
        ['Ö'] = "OE",
        ['Ü'] = "UE",
        ['æ'] = "ae",
        ['Æ'] = "AE",
        ['œ'] = "oe",
        ['Œ'] = "OE",
        ['ø'] = "oe",
        ['Ø'] = "OE",
        ['þ'] = "th",
        ['Þ'] = "TH",
        ['ð'] = "d",
        ['Ð'] = "D",
        ['đ'] = "d",
        ['Đ'] = "D",
        ['ł'] = "l",
        ['Ł'] = "L",
        ['ħ'] = "h",
        ['Ħ'] = "H",
        ['ı'] = "i",
        ['ŋ'] = "n",
        ['Ŋ'] = "N",
        ['&'] = "+",
        ['_'] = "-",
        ['–'] = "-",
        ['—'] = "-",
        ['"'] = "'",
        ['‘'] = "'",
        ['’'] = "'",
        ['“'] = "'",
        ['”'] = "'",
        ['„'] = "'",
        ['`'] = "'",
        ['['] = "(",
        [']'] = ")",
        ['{'] = "(",
        ['}'] = ")",
        [';'] = ",",
        ['\t'] = " ",
        ['\r'] = " ",
        ['\n'] = " ",
        ['\u00a0'] = " ",
    }.ToFrozenDictionary();

    /// <summary>
    /// Tells whether a text contains only <c>a-z A-Z 0-9 / - ? : ( ) . , ' +</c> and spaces.
    /// </summary>
    public static bool IsSupported(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return text.All(IsSupported);
    }

    /// <summary>
    /// Replaces unsupported characters by similar supported ones, for example <c>Müller &amp; Şahin</c>
    /// by <c>Mueller + Sahin</c>.
    /// </summary>
    /// <remarks>
    /// Only the Latin script is transliterated. Any other character, for example a Greek or Cyrillic
    /// letter, becomes a dot. The result can be longer than <paramref name="text"/>.
    /// </remarks>
    public static string Transliterate(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        // Compose first: "u" followed by a combining diaeresis must be handled like "ü".
        var composed = text.Normalize(NormalizationForm.FormC);
        var builder = new StringBuilder(composed.Length);
        for (var i = 0; i < composed.Length; i++)
        {
            var c = composed[i];
            if (IsSupported(c))
            {
                builder.Append(c);
            }
            else if (Replacements.TryGetValue(c, out var replacement))
            {
                builder.Append(IsStartOfCapitalizedWord(composed, i) ? Capitalize(replacement) : replacement);
            }
            else if (char.IsLowSurrogate(c) || CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                // The character before this one has already been handled.
            }
            else
            {
                builder.Append(RemoveMarks(c));
            }
        }

        return builder.ToString();
    }

    private static bool IsSupported(char c) =>
        char.IsAsciiLetterOrDigit(c) || Punctuation.Contains(c, StringComparison.Ordinal);

    // "Über" becomes "Ueber", but "ÜBER" becomes "UEBER".
    private static bool IsStartOfCapitalizedWord(string text, int index) =>
        char.IsUpper(text[index]) && index + 1 < text.Length && char.IsLower(text[index + 1]);

    private static string Capitalize(string text) => text[..1] + text[1..].ToLowerInvariant();

    private static char RemoveMarks(char c)
    {
        if (char.IsSurrogate(c))
        {
            return Replacement;
        }

        var baseCharacter = c.ToString().Normalize(NormalizationForm.FormD)[0];
        return IsSupported(baseCharacter) ? baseCharacter : Replacement;
    }
}
