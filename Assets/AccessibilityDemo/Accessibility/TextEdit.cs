namespace AccessibilityDemo
{
    /// <summary>Text field edit analysis for screen reader announcements.</summary>
    public static class TextEdit
    {
        /// <summary>
        /// The contiguous piece removed from <paramref name="before"/> to get <paramref name="after"/>,
        /// or "" when the change is not a pure deletion (typing, replacing a selection, no change).
        /// </summary>
        public static string DeletedText(string before, string after)
        {
            before ??= "";
            after ??= "";
            int removed = before.Length - after.Length;
            if (removed <= 0)
                return "";
            int prefix = 0;
            while (prefix < after.Length && before[prefix] == after[prefix])
                prefix++;
            if (before.Remove(prefix, removed) != after)
                return "";
            return before.Substring(prefix, removed);
        }
    }
}
