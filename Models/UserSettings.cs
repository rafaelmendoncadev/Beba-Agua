using SQLite;

namespace Beba_Agua.Models
{
    public class UserSettings
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        public int DailyGoalMl { get; set; } = 2000;

        public bool ReminderEnabled { get; set; } = true;

        public int ReminderIntervalMinutes { get; set; } = 60;

        public int ReminderStartHour { get; set; } = 8;

        public int ReminderStartMinute { get; set; } = 0;

        public int ReminderEndHour { get; set; } = 22;

        public int ReminderEndMinute { get; set; } = 0;

        public int PreferredCupSizeId { get; set; } = 0;
    }
}
