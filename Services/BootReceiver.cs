using Android.App;
using Android.Content;

namespace Beba_Agua.Services
{
    [BroadcastReceiver(Enabled = true, Exported = true)]
    [IntentFilter(new[] { Intent.ActionBootCompleted })]
    public class BootReceiver : BroadcastReceiver
    {
        public override void OnReceive(Context? context, Intent? intent)
        {
            if (context == null || intent?.Action != Intent.ActionBootCompleted)
                return;

            try
            {
                ReminderService.SyncFromDatabaseAsync(context).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"BootReceiver error: {ex}");
            }
        }
    }
}
