using System.Globalization;
using System.Text;

namespace Liber.Domain.Common;

/// <summary>Folds text so that "eli ve nino" finds "Əli və Nino".</summary>
public static class SearchText
{
    public static string Fold(string text)
    {
        var result = new StringBuilder(text.Length);
        foreach (var character in Lower(text).Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) is UnicodeCategory.NonSpacingMark || IsApostrophe(character))
                continue;
            if (char.IsLetterOrDigit(character)) result.Append(character);
            else if (result.Length > 0 && result[^1] != ' ') result.Append(' ');
        }
        return result.ToString().TrimEnd();
    }

    public static string[] Words(string? text) =>
        text is null ? [] : Fold(text).Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct().Take(8).ToArray();

    // Dotted and dotless i are one letter here, and ə has no Unicode decomposition to e.
    private static string Lower(string text) => text
        .Replace('İ', 'i').Replace('I', 'i').Replace('ı', 'i')
        .Replace('Ə', 'e').Replace('ə', 'e')
        .Replace("ß", "ss")
        .ToLowerInvariant();

    private static bool IsApostrophe(char character) => character is '\'' or '’' or '‘' or 'ʼ' or '`';
}
