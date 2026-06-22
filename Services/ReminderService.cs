using Android.App;
using Android.Content;
using Android.OS;

namespace Beba_Agua.Services
{
    public static class ReminderService
    {
        private const string ChannelId = "water_reminders";
        private const string ChannelName = "Lembretes de água";
        private const string ChannelDesc = "Lembretes para beber água";
        private const int NotificationId = 1001;

        public static void CreateNotificationChannel(Context context)
        {
#pragma warning disable CA1416
            if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
            {
                var channel = new NotificationChannel(ChannelId, ChannelName, NotificationImportance.Default)
                {
                    Description = ChannelDesc
                };

                var notificationManager = context.GetSystemService(Context.NotificationService) as NotificationManager;
                notificationManager?.CreateNotificationChannel(channel);
            }
#pragma warning restore CA1416
        }

        public static void ScheduleReminder(Context context, int intervalMinutes)
        {
            var alarmManager = context.GetSystemService(Context.AlarmService) as AlarmManager;
            if (alarmManager == null) return;

            var intent = new Intent(context, typeof(ReminderReceiver));
            var pendingIntent = PendingIntent.GetBroadcast(
                context,
                NotificationId,
                intent,
                PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;

            var intervalMs = intervalMinutes * 60 * 1000L;
            var triggerTime = Java.Lang.JavaSystem.CurrentTimeMillis() + intervalMs;

            alarmManager.SetRepeating(
                AlarmType.ElapsedRealtimeWakeup,
                triggerTime,
                intervalMs,
                pendingIntent);

            var prefs = context.GetSharedPreferences("beba_agua_prefs", FileCreationMode.Private);
            prefs?.Edit()?.PutBoolean("reminder_active", true)?.Apply();
        }

        public static void CancelReminder(Context context)
        {
            var alarmManager = context.GetSystemService(Context.AlarmService) as AlarmManager;
            if (alarmManager == null) return;

            var intent = new Intent(context, typeof(ReminderReceiver));
            var pendingIntent = PendingIntent.GetBroadcast(
                context,
                NotificationId,
                intent,
                PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;

            alarmManager.Cancel(pendingIntent);

            var prefs = context.GetSharedPreferences("beba_agua_prefs", FileCreationMode.Private);
            prefs?.Edit()?.PutBoolean("reminder_active", false)?.Apply();
        }

        public static void ShowReminderNotification(Context context)
        {
            CreateNotificationChannel(context);

            var mainIntent = new Intent(context, typeof(MainActivity));
            mainIntent.SetFlags(ActivityFlags.ClearTop | ActivityFlags.SingleTop);
            var pendingIntent = PendingIntent.GetActivity(
                context,
                0,
                mainIntent,
                PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;

#pragma warning disable CA1416
            var notification = new Notification.Builder(context, ChannelId)
                .SetContentTitle(context.GetString(Resource.String.notification_title))
                .SetContentText(context.GetString(Resource.String.notification_text))
                .SetSmallIcon(Resource.Drawable.ic_water_drop)
                .SetContentIntent(pendingIntent)
                .SetAutoCancel(true)
                .Build();
#pragma warning restore CA1416

            var notificationManager = context.GetSystemService(Context.NotificationService) as NotificationManager;
            notificationManager?.Notify(NotificationId, notification);
        }
    }
}
