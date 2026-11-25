using System;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyTargetName
    {
        internal static string Normalize(string rawName)
        {
            if (string.IsNullOrEmpty(rawName))
            {
                return string.Empty;
            }

            var name = rawName.Trim();
            if (name.StartsWith("[", StringComparison.Ordinal))
            {
                var closingBracket = name.IndexOf(
                    "] ",
                    StringComparison.Ordinal);
                if (closingBracket >= 0)
                {
                    name = name.Substring(closingBracket + 2);
                }
            }
            else if (name.StartsWith("#", StringComparison.Ordinal))
            {
                var firstSpace = name.IndexOf(' ');
                if (firstSpace > 1 &&
                    int.TryParse(
                        name.Substring(1, firstSpace - 1),
                        out _))
                {
                    name = name.Substring(firstSpace + 1);
                }
            }

            while (true)
            {
                var changed = false;
                const string CloneSuffix = "(Clone)";
                if (name.EndsWith(CloneSuffix, StringComparison.Ordinal))
                {
                    name = name
                        .Substring(0, name.Length - CloneSuffix.Length)
                        .TrimEnd();
                    changed = true;
                }

                if (name.EndsWith(")", StringComparison.Ordinal))
                {
                    var suffixStart = name.LastIndexOf(
                        " (",
                        StringComparison.Ordinal);
                    if (suffixStart >= 0)
                    {
                        var suffix = name.Substring(
                            suffixStart + 2,
                            name.Length - suffixStart - 3);
                        if (IsBatchSuffix(suffix))
                        {
                            name = name
                                .Substring(0, suffixStart)
                                .TrimEnd();
                            changed = true;
                        }
                    }
                }

                if (!changed)
                {
                    return name;
                }
            }
        }

        private static bool IsBatchSuffix(string suffix)
        {
            if (string.IsNullOrEmpty(suffix))
            {
                return false;
            }

            var slash = suffix.IndexOf('/');
            if (slash >= 0)
            {
                if (slash == 0 || slash == suffix.Length - 1)
                {
                    return false;
                }

                return IsDigits(suffix, 0, slash) &&
                    IsDigits(
                        suffix,
                        slash + 1,
                        suffix.Length - slash - 1);
            }

            return IsDigits(suffix, 0, suffix.Length);
        }

        private static bool IsDigits(
            string text,
            int start,
            int length)
        {
            if (length <= 0)
            {
                return false;
            }

            for (var index = start;
                 index < start + length;
                 index++)
            {
                if (!char.IsDigit(text[index]))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
