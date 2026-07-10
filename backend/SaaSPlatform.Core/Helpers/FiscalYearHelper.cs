using System;

namespace SaaSPlatform.Core.Helpers
{
    public static class FiscalYearHelper
    {
        public static string GetFiscalYear(DateTime adDate, string calendarSystem, string fiscalYearStartMonth)
        {
            if (fiscalYearStartMonth == "January")
            {
                if (calendarSystem == "BS")
                {
                    string bsDateStr = CalendarHelper.ConvertToBs(adDate);
                    int bsYear = int.Parse(bsDateStr.Split('-')[0]);
                    return $"FY {bsYear}";
                }
                return $"FY {adDate.Year}";
            }
            else
            {
                if (calendarSystem == "BS")
                {
                    string bsDateStr = CalendarHelper.ConvertToBs(adDate);
                    var parts = bsDateStr.Split('-');
                    int bsYear = int.Parse(parts[0]);
                    int bsMonth = int.Parse(parts[1]);
                    return bsMonth >= 4 ? $"FY {bsYear}/{bsYear + 1}" : $"FY {bsYear - 1}/{bsYear}";
                }
                else
                {
                    bool isAfterMidJuly = adDate.Month > 7 || (adDate.Month == 7 && adDate.Day >= 16);
                    return isAfterMidJuly ? $"FY {adDate.Year}/{adDate.Year + 1}" : $"FY {adDate.Year - 1}/{adDate.Year}";
                }
            }
        }
    }
}