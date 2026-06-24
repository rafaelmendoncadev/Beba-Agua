using Android.App;
using Android.Content;
using Beba_Agua.Data;

namespace Beba_Agua.Services
{
    [BroadcastReceiver(Enabled = true, Exported = false)]
    public class ReminderReceiver : BroadcastReceiver
    {
        public override void OnReceive(Context? context, Intent? intent)
        {
            if (context == null) return;

            try
            {
                if (IsDailyGoalReached())
                {
                    ReminderService.ScheduleNextReminder(context);
                    return;
                }

                var cupMl = ReminderService.LoadCupMlFromPrefs(context);
                ReminderService.ShowReminder(context, cupMl);
                ReminderService.ScheduleNextReminder(context);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ReminderReceiver error: {ex}");
            }
        }

        private static bool IsDailyGoalReached()
        {
            try
            {
                Database.InitializeAsync(Database.GetDatabasePath()).GetAwaiter().GetResult();
                var db = Database.Instance;
                var total = db.GetTodayTotalMlAsync().GetAwaiter().GetResult();
                var settings = db.GetSettingsAsync().GetAwaiter().GetResult();
                return total >= settings.DailyGoalMl;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"IsDailyGoalReached error: {ex}");
                return false;
            }
        }
    }
}
