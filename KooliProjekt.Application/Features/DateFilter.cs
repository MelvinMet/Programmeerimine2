using System;

namespace KooliProjekt.Application.Features
{
    internal static class DateFilter
    {
        // A date without a time includes the whole day. Keep explicit times inclusive.
        public static DateTime? InclusiveEnd(DateTime? end)
        {
            if (!end.HasValue || end.Value.TimeOfDay != TimeSpan.Zero) return end;
            return end.Value.AddTicks(TimeSpan.TicksPerDay - 1);
        }
    }
}
