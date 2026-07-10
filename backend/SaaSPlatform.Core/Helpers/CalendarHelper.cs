using System;
using System.Collections.Generic;

namespace SaaSPlatform.Core.Helpers
{
    public static class CalendarHelper
    {
        private class BsYearData
        {
            public int Year { get; set; }
            public DateTime AdStartDate { get; set; }
            public int[] MonthDays { get; set; } = new int[12];
        }

        private static readonly Dictionary<int, BsYearData> YearMapping = new();

        static CalendarHelper()
        {
            YearMapping[2075] = new BsYearData { Year = 2075, AdStartDate = new DateTime(2018, 4, 14), MonthDays = new int[] { 31, 31, 31, 32, 31, 31, 30, 29, 30, 29, 30, 30 } };
            YearMapping[2076] = new BsYearData { Year = 2076, AdStartDate = new DateTime(2019, 4, 14), MonthDays = new int[] { 31, 31, 32, 31, 31, 30, 30, 29, 30, 29, 30, 30 } };
            YearMapping[2077] = new BsYearData { Year = 2077, AdStartDate = new DateTime(2020, 4, 13), MonthDays = new int[] { 31, 32, 31, 32, 31, 30, 30, 29, 29, 30, 29, 30 } };
            YearMapping[2078] = new BsYearData { Year = 2078, AdStartDate = new DateTime(2021, 4, 14), MonthDays = new int[] { 31, 31, 31, 32, 31, 31, 30, 29, 30, 29, 30, 30 } };
            YearMapping[2079] = new BsYearData { Year = 2079, AdStartDate = new DateTime(2022, 4, 14), MonthDays = new int[] { 31, 31, 32, 31, 31, 30, 30, 29, 30, 29, 30, 30 } };
            YearMapping[2080] = new BsYearData { Year = 2080, AdStartDate = new DateTime(2023, 4, 14), MonthDays = new int[] { 31, 31, 32, 31, 31, 30, 30, 29, 30, 29, 30, 30 } };
            YearMapping[2081] = new BsYearData { Year = 2081, AdStartDate = new DateTime(2024, 4, 13), MonthDays = new int[] { 31, 32, 31, 32, 31, 30, 30, 29, 30, 29, 30, 30 } };
            YearMapping[2082] = new BsYearData { Year = 2082, AdStartDate = new DateTime(2025, 4, 14), MonthDays = new int[] { 31, 31, 32, 32, 31, 30, 30, 29, 30, 29, 30, 30 } };
            YearMapping[2083] = new BsYearData { Year = 2083, AdStartDate = new DateTime(2026, 4, 14), MonthDays = new int[] { 31, 31, 32, 32, 31, 30, 30, 29, 30, 29, 30, 30 } };
            YearMapping[2084] = new BsYearData { Year = 2084, AdStartDate = new DateTime(2027, 4, 14), MonthDays = new int[] { 31, 32, 31, 32, 31, 30, 30, 29, 30, 29, 30, 30 } };
            YearMapping[2085] = new BsYearData { Year = 2085, AdStartDate = new DateTime(2028, 4, 13), MonthDays = new int[] { 31, 32, 31, 32, 31, 30, 30, 29, 30, 29, 30, 30 } };
        }

        public static string ConvertToBs(DateTime adDate)
        {
            var dateOnly = adDate.Date;
            int bsYear = -1;
            BsYearData? selectedYear = null;
            foreach (var kvp in YearMapping)
            {
                var nextBsYearStart = kvp.Value.AdStartDate.AddDays(GetTotalDaysInYear(kvp.Key));
                if (dateOnly >= kvp.Value.AdStartDate && dateOnly < nextBsYearStart)
                {
                    bsYear = kvp.Key;
                    selectedYear = kvp.Value;
                    break;
                }
            }
            if (selectedYear == null)
            {
                var approxBsDate = dateOnly.AddYears(56).AddMonths(8).AddDays(15);
                return $"{approxBsDate.Year}-{approxBsDate.Month:D2}-{approxBsDate.Day:D2}";
            }
            var elapsedDays = (dateOnly - selectedYear.AdStartDate).Days;
            int bsMonth = 1;
            int bsDay = 1;
            int tempDays = elapsedDays;
            for (int i = 0; i < 12; i++)
            {
                int daysInMonth = selectedYear.MonthDays[i];
                if (tempDays < daysInMonth)
                {
                    bsMonth = i + 1;
                    bsDay = tempDays + 1;
                    break;
                }
                tempDays -= daysInMonth;
            }
            return $"{bsYear}-{bsMonth:D2}-{bsDay:D2}";
        }

        public static DateTime ConvertToAd(string bsDateString)
        {
            var parts = bsDateString.Split('-');
            int bsYear = int.Parse(parts[0]);
            int bsMonth = int.Parse(parts[1]);
            int bsDay = int.Parse(parts[2]);
            if (!YearMapping.TryGetValue(bsYear, out var yearData))
            {
                var approxAdYear = bsYear - 57;
                int adMonth = (bsMonth + 3);
                int adYear = approxAdYear;
                if (adMonth > 12) { adMonth -= 12; adYear += 1; }
                return new DateTime(adYear, adMonth, Math.Min(bsDay, 28));
            }
            int daysOffset = 0;
            for (int i = 0; i < bsMonth - 1; i++) { daysOffset += yearData.MonthDays[i]; }
            daysOffset += (bsDay - 1);
            return yearData.AdStartDate.AddDays(daysOffset);
        }

        private static int GetTotalDaysInYear(int year)
        {
            if (YearMapping.TryGetValue(year, out var val))
            {
                int sum = 0;
                foreach (var d in val.MonthDays) sum += d;
                return sum;
            }
            return 365;
        }
    }
}