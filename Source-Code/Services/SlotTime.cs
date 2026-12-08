using Project_MVC.Models;

namespace Project_MVC.Services
{
    /// <summary>
    /// Helpers for slot times. A slot may end at midnight (EndTime 00:00), which means
    /// the end of that slot's date, e.g. 11 PM – 12 AM.
    /// </summary>
    public static class SlotTime
    {
        public static DateTime Start(DateOnly date, TimeOnly start) => date.ToDateTime(start);

        public static DateTime End(DateOnly date, TimeOnly start, TimeOnly end) =>
            end <= start ? date.AddDays(1).ToDateTime(end) : date.ToDateTime(end);

        public static DateTime Start(TimeSlot slot) => Start(slot.Date, slot.StartTime);
        public static DateTime End(TimeSlot slot) => End(slot.Date, slot.StartTime, slot.EndTime);

        /// <summary>A valid slot ends after it starts, or exactly at midnight.</summary>
        public static bool IsValidRange(TimeOnly start, TimeOnly end) =>
            end > start || (end == TimeOnly.MinValue && start != TimeOnly.MinValue);

        public static bool Overlaps(DateTime aStart, DateTime aEnd, DateTime bStart, DateTime bEnd) =>
            aStart < bEnd && bStart < aEnd;

        public static string Hour(TimeOnly time) =>
            time.Minute == 0 ? time.ToString("h tt") : time.ToString("h:mm tt");

        public static string Label(TimeOnly start, TimeOnly end) => $"{Hour(start)} – {Hour(end)}";

        /// <summary>
        /// Label for a set of booked hours, merging hours that follow each other:
        /// e.g. "4 PM – 6 PM, 8 PM – 9 PM".
        /// </summary>
        public static string RangesLabel(IEnumerable<TimeSlot> slots)
        {
            var ordered = slots.OrderBy(Start).ToList();
            var parts = new List<string>();
            var i = 0;
            while (i < ordered.Count)
            {
                var first = ordered[i];
                var last = first;
                while (i + 1 < ordered.Count && End(last) == Start(ordered[i + 1]))
                    last = ordered[++i];
                parts.Add(Label(first.StartTime, last.EndTime));
                i++;
            }
            return string.Join(", ", parts);
        }

        public static string Period(TimeOnly start, TimeOnly end)
        {
            var a = start.ToString("tt");
            var b = end.ToString("tt");
            return a == b ? a : $"{a}–{b}";
        }

        public static string ShortLabel(TimeOnly start, TimeOnly end)
        {
            static string H(TimeOnly t) => t.Minute == 0 ? t.ToString("%h") : t.ToString("h:mm");
            return $"{H(start)}–{H(end)}";
        }
    }
}
