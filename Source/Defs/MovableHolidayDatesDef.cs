using System;
using System.Collections.Generic;
using System.Globalization;
using Verse;

namespace DualSeasons
{
    public class MovableHolidayDatesDef : Def
    {
        public List<string> dates = new List<string>();

        [Unsaved(false)]
        private Dictionary<int, DateTime> cachedByYear;

        public override void ResolveReferences()
        {
            base.ResolveReferences();
            BuildCache();
        }

        public bool TryGetDateForYear(int year, out DateTime date)
        {
            if (cachedByYear == null)
            {
                BuildCache();
            }

            return cachedByYear.TryGetValue(year, out date);
        }

        private void BuildCache()
        {
            cachedByYear = new Dictionary<int, DateTime>();
            if (dates == null)
            {
                return;
            }

            for (int i = 0; i < dates.Count; i++)
            {
                string raw = dates[i];
                if (string.IsNullOrWhiteSpace(raw))
                {
                    continue;
                }

                if (DateTime.TryParseExact(
                        raw.Trim(),
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out DateTime parsed))
                {
                    cachedByYear[parsed.Year] = parsed.Date;
                }
                else
                {
                    Log.Warning("[DualSeasons] Invalid ISO date '" + raw + "' in MovableHolidayDatesDef '" + defName + "'.");
                }
            }
        }
    }
}
