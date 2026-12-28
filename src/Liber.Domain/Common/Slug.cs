using System.Text;

namespace Liber.Domain.Common;

public static class Slug
{
    private const int MaxLength = 100;

    private static readonly Dictionary<char, string> Cyrillic = new()
    {
        ['а'] = "a", ['б'] = "b", ['в'] = "v", ['г'] = "g", ['д'] = "d", ['е'] = "e", ['ж'] = "zh", ['з'] = "z", ['и'] = "i",
        ['к'] = "k", ['л'] = "l", ['м'] = "m", ['н'] = "n", ['о'] = "o", ['п'] = "p", ['р'] = "r", ['с'] = "s", ['т'] = "t",
        ['у'] = "u", ['ф'] = "f", ['х'] = "kh", ['ц'] = "ts", ['ч'] = "ch", ['ш'] = "sh", ['щ'] = "shch", ['ъ'] = "", ['ы'] = "y",
        ['ь'] = "", ['э'] = "e", ['ю'] = "yu", ['я'] = "ya"
    };

    /// <summary>Returns lowercase ASCII words joined by hyphens, or the fallback when none remain.</summary>
    public static string Create(string text, string fallback)
    {
        var words = new List<string>();
        var length = 0;
        foreach (var word in SearchText.Fold(text).Split(' ').Select(ToAscii).Where(w => w.Length > 0))
        {
            if (length + word.Length > MaxLength && words.Count > 0) break;
            words.Add(word.Length > MaxLength ? word[..MaxLength] : word);
            length += word.Length + 1;
        }
        return words.Count > 0 ? string.Join('-', words) : fallback;
    }

    public static string MakeUnique(string slug, IReadOnlyCollection<string> taken)
    {
        if (!taken.Contains(slug)) return slug;
        var number = 2;
        while (taken.Contains($"{slug}-{number}")) number++;
        return $"{slug}-{number}";
    }

    private static string ToAscii(string word)
    {
        var result = new StringBuilder(word.Length);
        foreach (var character in word)
        {
            if (char.IsAsciiLetterOrDigit(character)) result.Append(character);
            else if (Cyrillic.TryGetValue(character, out var latin)) result.Append(latin);
        }
        return result.ToString();
    }
}
