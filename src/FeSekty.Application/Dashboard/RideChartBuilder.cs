using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace FeSekty.Dashboard;

internal static class RideChartBuilder
{
    public static string Normalize(string? period)
    {
        var p = (period ?? "week").Trim().ToLowerInvariant();
        return p is "month" or "year" ? p : "week";
    }

    /// <summary>Start of the window for a period: this week (Monday), current month, or current year.</summary>
    public static DateTime GetStart(string period, DateTime now)
    {
        var today = now.Date;
        return period switch
        {
            "month" => new DateTime(today.Year, today.Month, 1),
            "year" => new DateTime(today.Year, 1, 1),
            _ => today.AddDays(-(((int)today.DayOfWeek + 6) % 7))
        };
    }

    /// <summary>Start of the period before the current one (previous week, month or year).</summary>
    public static DateTime GetPreviousStart(string period, DateTime now)
    {
        var start = GetStart(period, now);
        return period switch
        {
            "month" => start.AddMonths(-1),
            "year" => start.AddYears(-1),
            _ => start.AddDays(-7)
        };
    }

    /// <summary>Growth in percent from previous to current; 100 when there was nothing before.</summary>
    public static double Growth(double current, double previous)
    {
        if (previous <= 0)
        {
            return current > 0 ? 100 : 0;
        }
        return Math.Round(100.0 * (current - previous) / previous, 1);
    }

    public static RidesChartDto Build(string period, DateTime now, IEnumerable<DateTime> times)
    {
        var culture = CultureInfo.CurrentUICulture;
        var start = GetStart(period, now);
        var chart = new RidesChartDto { Period = period };
        var list = times.ToList();

        if (period == "year")
        {
            for (var m = 1; m <= now.Month; m++)
            {
                chart.Labels.Add(culture.DateTimeFormat.GetAbbreviatedMonthName(m));
                chart.Counts.Add(list.Count(t => t.Year == start.Year && t.Month == m));
            }
            return chart;
        }

        // A week always shows Mon..Sun (future days are zero); a month runs up to today.
        var end = period == "week" ? start.AddDays(6) : now.Date;
        for (var day = start; day <= end; day = day.AddDays(1))
        {
            chart.Labels.Add(period == "week" ? day.ToString("ddd", culture) : day.Day.ToString(culture));
            chart.Counts.Add(list.Count(t => t.Date == day));
        }
        return chart;
    }
}
