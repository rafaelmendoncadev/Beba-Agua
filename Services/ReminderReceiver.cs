using Android.App;
using Android.Content;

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
                ReminderService.ShowReminder(context);
                ReminderService.ScheduleNextReminder(context);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ReminderReceiver error: {ex}");
            }
        }
    }
}
