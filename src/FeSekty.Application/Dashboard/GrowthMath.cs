using System;

namespace FeSekty.Dashboard;

internal static class GrowthMath
{
    /// <summary>Growth of a total that gained <paramref name="added"/> items on top of <paramref name="before"/>.</summary>
    public static int Percent(int added, int before)
    {
        return before > 0 ? (int)Math.Round(added * 100.0 / before) : (added > 0 ? 100 : 0);
    }
}
