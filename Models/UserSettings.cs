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
    }
}
