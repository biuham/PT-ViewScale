using System.Globalization;
using System.Text;

namespace PTViewScale.QuickCommand;

public static class QuickCommandCatalog
{
    public static IReadOnlyList<QuickCommandItem> Filter(IReadOnlyList<QuickCommandItem> items, string? query)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0 || string.IsNullOrWhiteSpace(query))
            return items;

        string normQuery = NormalizeForSearch(query);
        if (normQuery.Length == 0)
            return items;

        string[] tokens = normQuery.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0)
            return items;

        var matches = new List<(int Tier, int Index, QuickCommandItem Item)>();

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            string normTitle = NormalizeForSearch(item.Title);
            string normSubtitle = NormalizeForSearch(item.Subtitle);
            string normKeywords = NormalizeForSearch(item.Keywords);
            string normBadge = NormalizeForSearch(item.BadgeText);

            bool allTokensMatch = true;
            for (int t = 0; t < tokens.Length; t++)
            {
                string token = tokens[t];
                if (!normTitle.Contains(token, StringComparison.Ordinal) &&
                    !normSubtitle.Contains(token, StringComparison.Ordinal) &&
                    !normKeywords.Contains(token, StringComparison.Ordinal) &&
                    !normBadge.Contains(token, StringComparison.Ordinal))
                {
                    allTokensMatch = false;
                    break;
                }
            }

            if (!allTokensMatch)
                continue;

            int tier;
            if (normTitle.StartsWith(normQuery, StringComparison.Ordinal))
            {
                tier = 0;
            }
            else if (normTitle.Contains(normQuery, StringComparison.Ordinal))
            {
                tier = 1;
            }
            else
            {
                bool allInTitle = true;
                for (int t = 0; t < tokens.Length; t++)
                {
                    if (!normTitle.Contains(tokens[t], StringComparison.Ordinal))
                    {
                        allInTitle = false;
                        break;
                    }
                }
                tier = allInTitle ? 2 : 3;
            }

            matches.Add((tier, i, item));
        }

        matches.Sort(static (a, b) =>
        {
            int cmp = a.Tier.CompareTo(b.Tier);
            return cmp != 0 ? cmp : a.Index.CompareTo(b.Index);
        });

        var result = new QuickCommandItem[matches.Count];
        for (int i = 0; i < matches.Count; i++)
            result[i] = matches[i].Item;

        return result;
    }

    public static (bool Ok, string Summary) RunSelfCheck()
    {
        try
        {
            Action noop = static () => { };
            var items = new QuickCommandItem[]
            {
                new("kw-only", QuickCommandCategory.Tools, "Cài đặt khác", "Tùy chọn phụ", "me cung", null, false, noop),
                new("sub-title", QuickCommandCategory.Viewport, "Chế độ Mê cung", "Tỷ lệ siêu rộng", "ultrawide", null, false, noop),
                new("prefix-maze", QuickCommandCategory.Viewport, "Mê cung 64:9", "Mở rộng tầm nhìn", "maze wide", "64:9", true, noop),
                new("recovery", QuickCommandCategory.Recovery, "Khôi phục khẩn cấp", "Đưa cửa sổ về mặc định", "reset restore", null, false, noop),
                new("focus", QuickCommandCategory.FocusMode, "Focus Mode", "Giữ con trỏ trong game", "khoa chuot lock", "ON", true, noop),
                new("res", QuickCommandCategory.Viewport, "Độ phân giải", "Thay đổi kích thước", "resolution", null, false, noop)
            };

            var all = Filter(items, "   ");
            if (all.Count != items.Length || !ReferenceEquals(all[0], items[0]) || !ReferenceEquals(all[^1], items[^1]))
                return (false, "Empty/whitespace query did not return all items in original order.");

            var mazeHits = Filter(items, "me cung");
            if (mazeHits.Count != 3 || mazeHits[0].Id != "prefix-maze" || mazeHits[1].Id != "sub-title" || mazeHits[2].Id != "kw-only")
                return (false, $"Prefix/diacritic ranking failed for 'me cung': got [{string.Join(", ", mazeHits.Select(x => x.Id))}].");

            var recoveryHits = Filter(items, "khoi phuc");
            if (recoveryHits.Count != 1 || recoveryHits[0].Id != "recovery")
                return (false, "Vietnamese diacritic-insensitive search failed for 'khoi phuc'.");

            var focusHits = Filter(items, "focus khoa");
            if (focusHits.Count != 1 || focusHits[0].Id != "focus")
                return (false, "Multi-token AND matching across Title and Keywords failed for 'focus khoa'.");

            var dStrokeHits = Filter(items, "do phan giai");
            if (dStrokeHits.Count != 1 || dStrokeHits[0].Id != "res")
                return (false, "Vietnamese đ/Đ normalization failed for 'do phan giai'.");

            var emptyHits = Filter(items, "khong-ton-tai-xyz");
            if (emptyHits.Count != 0)
                return (false, "Non-matching query did not return an empty list.");

            return (true, "QuickCommandCatalog self-check passed (6/6 checks).");
        }
        catch (Exception ex)
        {
            return (false, $"QuickCommandCatalog self-check threw {ex.GetType().Name}: {ex.Message}");
        }
    }

    internal static string NormalizeForSearch(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        string decomposed = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        bool prevSpace = true;

        for (int i = 0; i < decomposed.Length; i++)
        {
            char c = decomposed[i];
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                continue;

            if (c is 'đ' or 'Đ')
                c = 'd';
            else
                c = char.ToLowerInvariant(c);

            if (char.IsWhiteSpace(c))
            {
                if (!prevSpace)
                {
                    sb.Append(' ');
                    prevSpace = true;
                }
            }
            else
            {
                sb.Append(c);
                prevSpace = false;
            }
        }

        if (sb.Length > 0 && sb[^1] == ' ')
            sb.Length--;

        return sb.ToString();
    }
}
