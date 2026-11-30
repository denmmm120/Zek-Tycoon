using System.Text;

public static class NameFilter
{
    private static readonly string[] LatinStems =
    {
        "fuck", "fuk", "fck", "shit", "bitch", "cunt", "dick", "cocksuck", "pussy", "whore", "slut", "bastard", "asshole",
        "nigg", "faggot", "retard", "rapist", "porn", "penis", "vagina", "dildo", "nazi", "hitler",
        "hijodeputa", "putita", "mierda", "cabron", "pendej", "joder", "verga", "maricon",
        "scheiss", "fotze", "arschloch", "hure", "wichser", "schlampe", "hurensohn",
        "cazzo", "merda", "puttana", "stronz", "vaffanc", "troia", "minchia",
        "kurw", "chuj", "huj", "pierdol", "jeban", "pizd", "skurwy", "dziwk",
        "xuy", "xyu", "pizda", "blyat", "blya", "yeban", "suka", "mudak", "pidor", "pidar", "gandon", "zalup"
    };

    private static readonly string[] ReservedPrefixes =
    {
        "admin", "moderator", "support", "official", "developer", "адмін", "админ", "модератор", "підтримка", "поддержка"
    };

    private static readonly string[] CyrillicStems =
    {
        "хуй", "хуе", "хуё", "хуя", "хую", "пизд", "пізд", "бля", "ебат", "ебан", "ебал", "єбан", "ёб", "сука", "суки",
        "мудак", "гандон", "пидор", "підор", "пидар", "залуп", "шлюх", "курв", "дроч", "манда", "гнид", "чмо",
        "нацист", "гитлер", "гітлер"
    };

    private static readonly string[] OtherStems = { "操你", "傻逼", "妈的", "他妈", "婊子", "鸡巴", "屄" };

    public static bool IsAllowed(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;

        string lower = name.ToLowerInvariant();
        foreach (string stem in OtherStems)
            if (lower.Contains(stem)) return false;

        EnsureNormalizedStems();

        string latin = Normalize(lower, toLatin: true);
        foreach (string stem in latinNormalized)
            if (stem.Length > 0 && latin.Contains(stem)) return false;

        string cyrillic = Normalize(lower, toLatin: false);
        foreach (string stem in cyrillicNormalized)
            if (stem.Length > 0 && cyrillic.Contains(stem)) return false;

        foreach (string prefix in reservedNormalized)
            if (prefix.Length > 0 && (latin.StartsWith(prefix) || cyrillic.StartsWith(prefix))) return false;

        return true;
    }

    private static string[] latinNormalized;
    private static string[] cyrillicNormalized;
    private static string[] reservedNormalized;

    private static void EnsureNormalizedStems()
    {
        if (latinNormalized != null) return;
        latinNormalized = System.Array.ConvertAll(LatinStems, s => Normalize(s.ToLowerInvariant(), toLatin: true));
        cyrillicNormalized = System.Array.ConvertAll(CyrillicStems, s => Normalize(s.ToLowerInvariant(), toLatin: false));
        reservedNormalized = System.Array.ConvertAll(ReservedPrefixes, s =>
        {
            bool cyr = s.Length > 0 && s[0] >= 'а' && s[0] <= 'я' || s.Length > 0 && (s[0] == 'і' || s[0] == 'ї' || s[0] == 'є');
            return Normalize(s.ToLowerInvariant(), toLatin: !cyr);
        });
    }

    public static string ForDisplay(string name, string replacement) => IsAllowed(name) ? name : replacement;

    private static string Normalize(string lower, bool toLatin)
    {
        var builder = new StringBuilder(lower.Length);
        char previous = '\0';
        foreach (char raw in lower)
        {
            char c = Leet(raw);
            if (!char.IsLetter(c)) continue;
            c = toLatin ? ToLatin(c) : ToCyrillic(c);
            if (c == previous) continue;
            builder.Append(c);
            previous = c;
        }
        return builder.ToString();
    }

    private static char Leet(char c)
    {
        switch (c)
        {
            case '0': return 'o';
            case '1': case '!': case '|': return 'i';
            case '3': return 'e';
            case '4': case '@': return 'a';
            case '5': case '$': return 's';
            case '7': return 't';
            case '8': return 'b';
            default: return c;
        }
    }

    private static char ToLatin(char c)
    {
        switch (c)
        {
            case 'а': return 'a';
            case 'в': return 'b';
            case 'е': case 'є': case 'ё': return 'e';
            case 'і': case 'ї': case 'и': return 'i';
            case 'к': return 'k';
            case 'м': return 'm';
            case 'н': return 'h';
            case 'о': return 'o';
            case 'р': return 'p';
            case 'с': return 'c';
            case 'т': return 't';
            case 'у': return 'y';
            case 'х': return 'x';
            case 'з': return 'z';
            case 'д': return 'd';
            case 'л': return 'l';
            default: return c;
        }
    }

    private static char ToCyrillic(char c)
    {
        switch (c)
        {
            case 'a': return 'а';
            case 'b': return 'в';
            case 'e': return 'е';
            case 'i': return 'і';
            case 'k': return 'к';
            case 'm': return 'м';
            case 'h': return 'н';
            case 'o': return 'о';
            case 'p': return 'р';
            case 'c': return 'с';
            case 't': return 'т';
            case 'y': return 'у';
            case 'x': return 'х';
            case 'z': return 'з';
            case 'd': return 'д';
            case 'l': return 'л';
            case 'u': return 'и';
            case 'g': return 'г';
            case 'f': return 'ф';
            case 'r': return 'р';
            default: return c;
        }
    }
}
