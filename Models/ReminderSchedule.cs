namespace Beba_Agua.Models
{
    public class ReminderSchedule
    {
        public int DrinkCount { get; init; }
        public int IntervalMinutes { get; init; }
        public TimeSpan StartTime { get; init; }
        public TimeSpan EndTime { get; init; }

        public static ReminderSchedule Calculate(UserSettings settings, int defaultCupMl = 250)
        {
            var start = new TimeSpan(settings.ReminderStartHour, settings.ReminderStartMinute, 0);
            var end = new TimeSpan(settings.ReminderEndHour, settings.ReminderEndMinute, 0);

            var activeMinutes = end > start
                ? (int)(end - start).TotalMinutes
                : (int)(TimeSpan.FromDays(1) - start + end).TotalMinutes;

            if (activeMinutes <= 0)
                activeMinutes = 60;

            var drinkCount = Math.Max(1, (int)Math.Ceiling((double)settings.DailyGoalMl / defaultCupMl));
            var intervalMinutes = Math.Max(15, activeMinutes / drinkCount);
            drinkCount = Math.Max(1, activeMinutes / intervalMinutes);

            return new ReminderSchedule
            {
                DrinkCount = drinkCount,
                IntervalMinutes = intervalMinutes,
                StartTime = start,
                EndTime = end
            };
        }

        public DateTime? GetNextReminderTime(DateTime from)
        {
            var date = from.Date;
            var startToday = date.Add(StartTime);
            var endToday = EndTime > StartTime
                ? date.Add(EndTime)
                : date.AddDays(1).Add(EndTime);

            if (from >= endToday)
            {
                startToday = date.AddDays(1).Add(StartTime);
                endToday = EndTime > StartTime
                    ? date.AddDays(1).Add(EndTime)
                    : date.AddDays(2).Add(EndTime);
            }

            var next = from < startToday ? startToday : from;

            if (next > endToday)
                return null;

            if (next == from && from >= startToday)
            {
                var minutesSinceStart = (int)(from - startToday).TotalMinutes;
                var intervalsPassed = minutesSinceStart / IntervalMinutes + 1;
                next = startToday.AddMinutes(intervalsPassed * IntervalMinutes);
            }

            if (next > endToday)
                return null;

            return next;
        }
    }
}
