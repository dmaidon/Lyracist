// Edited on Dec 14, 2026 @ 16:08:00 -> Sync KnownSingers with database profiles, saved rotation reports, duet partners, and profile edits
using KSRotation.Services;
using Lyracist.Shared;

namespace KSRotation.ViewModels
{
    public partial class MainViewModel
    {
        public void LoadKnownSingers()
        {
            try
            {
                List<string> list = StringListStore.Load("ksrotation_singers.json", string.Empty, "singers_db.json");
                KnownSingers.Clear();
                foreach (var s in list.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(s))
                    {
                        continue;
                    }

                    string cleaned = RotationHelpers.NormalizeForComparison(NameFormatting.CleanSingerName(s));
                    if (!string.IsNullOrWhiteSpace(cleaned)
                        && NameFormatting.IsQualifyingDatabaseSingerName(cleaned)
                        && !KnownSingers.Any(existing => RotationHelpers.IsSameSingerName(existing, cleaned)))
                    {
                        KnownSingers.Add(cleaned);
                    }
                }
            }
            catch (Exception ex)
            {
                LoggerService.LogError("MainViewModel.LoadKnownSingers", ex);
            }
        }

        public void AddKnownSinger(string? name, bool isDistinctSingleName = false, bool persist = true)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            string cleaned = RotationHelpers.NormalizeForComparison(NameFormatting.CleanSingerName(name));
            if (string.IsNullOrWhiteSpace(cleaned)) return;
#if !MAUI
            // Deliberately using a name again lifts an earlier delete/rename.
            if (!IsTestMode) Lyracist.Services.Database.SingerHistoryService.RestoreSinger(cleaned);
#endif
            if (!NameFormatting.IsQualifyingDatabaseSingerName(cleaned, isDistinctSingleName)) return;
            if (KnownSingers.Any(s => RotationHelpers.IsSameSingerName(s, cleaned))) return;

            int insertAt = 0;
            while (insertAt < KnownSingers.Count &&
                   string.Compare(KnownSingers[insertAt], cleaned, StringComparison.OrdinalIgnoreCase) < 0)
            {
                insertAt++;
            }
            KnownSingers.Insert(insertAt, cleaned);
            if (persist)
            {
                SaveKnownSingers();
            }
        }

        /// <summary>
        /// Merges a batch of qualifying performer names (e.g. from <c>Data/singers.db</c>, saved rotation reports,
        /// or a live rotation snapshot) into <see cref="KnownSingers"/> and persists once if any new names were added.
        /// </summary>
        public int SyncKnownSingersFromEntries(IEnumerable<(string Name, bool IsDistinctSingleName)> entries, bool persist = true)
        {
            if (entries == null) return 0;

            int addedCount = 0;
#if !MAUI
            var removedNames = Lyracist.Services.Database.SingerHistoryService.GetRemovedSingerNames();
#endif
            foreach (var (rawName, isDistinct) in entries)
            {
                if (string.IsNullOrWhiteSpace(rawName)) continue;
                string cleaned = RotationHelpers.NormalizeForComparison(NameFormatting.CleanSingerName(rawName));
                if (string.IsNullOrWhiteSpace(cleaned)) continue;
                if (!NameFormatting.IsQualifyingDatabaseSingerName(cleaned, isDistinct)) continue;
#if !MAUI
                if (removedNames.Contains(cleaned)) continue;
#endif
                if (KnownSingers.Any(s => RotationHelpers.IsSameSingerName(s, cleaned))) continue;

                int insertAt = 0;
                while (insertAt < KnownSingers.Count &&
                       string.Compare(KnownSingers[insertAt], cleaned, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    insertAt++;
                }
                KnownSingers.Insert(insertAt, cleaned);
                addedCount++;
            }

            if (addedCount > 0 && persist)
            {
                SaveKnownSingers();
            }

            return addedCount;
        }

        public bool RemoveKnownSinger(string? name, bool persist = true)
        {
            if (string.IsNullOrWhiteSpace(name)) return false;
            string cleaned = RotationHelpers.NormalizeForComparison(NameFormatting.CleanSingerName(name));
            if (string.IsNullOrWhiteSpace(cleaned)) return false;

            bool removed = false;
            for (int i = KnownSingers.Count - 1; i >= 0; i--)
            {
                if (RotationHelpers.IsSameSingerName(KnownSingers[i], cleaned))
                {
                    KnownSingers.RemoveAt(i);
                    removed = true;
                }
            }

            if (removed && persist)
            {
                SaveKnownSingers();
            }

            return removed;
        }

        private void SaveKnownSingers()
        {
            if (IsTestMode) return; // Don't persist test mode singers to disk

            try
            {
                StringListStore.Save(KnownSingers, "ksrotation_singers.json");
            }
            catch (Exception ex)
            {
                LoggerService.LogError("MainViewModel.SaveKnownSingers", ex);
            }
        }

        public void FilterKnownSingers(string text)
        {
            FilteredSingers.Clear();
            if (string.IsNullOrWhiteSpace(text)
                || string.Equals(text, "New Singer", StringComparison.OrdinalIgnoreCase)
                || string.Equals(text, "Special Guest", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var s in KnownSingers)
                {
                    FilteredSingers.Add(s);
                }
            }
            else
            {
                var matches = KnownSingers
                    .Where(s => s.Contains(text, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                foreach (var s in matches)
                {
                    FilteredSingers.Add(s);
                }
            }
        }
    }
}
