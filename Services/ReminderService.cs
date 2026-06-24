using Android.App;
using Android.Content;
using Android.Media;
using Android.OS;
using Beba_Agua.Data;
using Beba_Agua.Models;

namespace Beba_Agua.Services
{
    public static class ReminderService
    {
        private const string ChannelId = "water_reminders";
        private const string ChannelName = "Lembretes de água";
        private const string ChannelDesc = "Lembretes para beber água";
        private const int NotificationId = 1001;
        private const int AlarmRequestCode = 1001;
        private const int ReminderActivityRequestCode = 1002;
        private const string PrefsName = "beba_agua_prefs";

        private const string KeyReminderActive = "reminder_active";
        private const string KeyDailyGoalMl = "daily_goal_ml";
        private const string KeyStartHour = "reminder_start_hour";
        private const string KeyStartMinute = "reminder_start_minute";
        private const string KeyEndHour = "reminder_end_hour";
        private const string KeyEndMinute = "reminder_end_minute";
        private const string KeyIntervalMinutes = "reminder_interval_minutes";
        private const string KeyCupMl = "reminder_cup_ml";

        public static void CreateNotificationChannel(Context context)
        {
#pragma warning disable CA1416
            if (Build.VERSION.SdkInt < BuildVersionCodes.O)
                return;

            var soundUri = RingtoneManager.GetDefaultUri(RingtoneType.Notification);
            var audioAttributes = new AudioAttributes.Builder()
                .SetUsage(AudioUsageKind.Notification)
                .SetContentType(AudioContentType.Sonification)
                .Build();

            var channel = new NotificationChannel(ChannelId, ChannelName, NotificationImportance.High)
            {
                Description = ChannelDesc
            };
            channel.SetSound(soundUri, audioAttributes);
            channel.EnableVibration(true);

            var notificationManager = context.GetSystemService(Context.NotificationService) as NotificationManager;
            notificationManager?.CreateNotificationChannel(channel);
#pragma warning restore CA1416
        }

        public static async Task SyncFromDatabaseAsync(Context context)
        {
            try
            {
                await Database.InitializeAsync(Database.GetDatabasePath());
                var db = Database.Instance;
                var settings = await db.GetSettingsAsync();
                var cupMl = await db.GetPreferredCupMlAsync(settings);
                var schedule = ReminderSchedule.Calculate(settings, cupMl);

                if (settings.ReminderEnabled)
                    ScheduleReminder(context, settings, schedule, cupMl);
                else
                    CancelAlarm(context);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SyncFromDatabaseAsync error: {ex}");
            }
        }

        public static void SaveSettingsToPrefs(Context context, UserSettings settings, ReminderSchedule schedule, int cupMl)
        {
            var prefs = context.GetSharedPreferences(PrefsName, FileCreationMode.Private);
            prefs?.Edit()?
                .PutBoolean(KeyReminderActive, settings.ReminderEnabled)?
                .PutInt(KeyDailyGoalMl, settings.DailyGoalMl)?
                .PutInt(KeyStartHour, settings.ReminderStartHour)?
                .PutInt(KeyStartMinute, settings.ReminderStartMinute)?
                .PutInt(KeyEndHour, settings.ReminderEndHour)?
                .PutInt(KeyEndMinute, settings.ReminderEndMinute)?
                .PutInt(KeyIntervalMinutes, schedule.IntervalMinutes)?
                .PutInt(KeyCupMl, cupMl)?
                .Apply();
        }

        public static UserSettings LoadSettingsFromPrefs(Context context)
        {
            var prefs = context.GetSharedPreferences(PrefsName, FileCreationMode.Private);
            return new UserSettings
            {
                ReminderEnabled = prefs?.GetBoolean(KeyReminderActive, true) ?? true,
                DailyGoalMl = prefs?.GetInt(KeyDailyGoalMl, 2000) ?? 2000,
                ReminderStartHour = prefs?.GetInt(KeyStartHour, 8) ?? 8,
                ReminderStartMinute = prefs?.GetInt(KeyStartMinute, 0) ?? 0,
                ReminderEndHour = prefs?.GetInt(KeyEndHour, 22) ?? 22,
                ReminderEndMinute = prefs?.GetInt(KeyEndMinute, 0) ?? 0,
                ReminderIntervalMinutes = prefs?.GetInt(KeyIntervalMinutes, 60) ?? 60
            };
        }

        public static int LoadCupMlFromPrefs(Context context)
        {
            var prefs = context.GetSharedPreferences(PrefsName, FileCreationMode.Private);
            return prefs?.GetInt(KeyCupMl, 250) ?? 250;
        }

        public static void ScheduleReminder(Context context, UserSettings settings, ReminderSchedule schedule, int cupMl)
        {
            CancelAlarm(context);
            SaveSettingsToPrefs(context, settings, schedule, cupMl);

            if (!settings.ReminderEnabled)
                return;

            ScheduleNextReminder(context);
        }

        public static void ScheduleNextReminder(Context context)
        {
            var settings = LoadSettingsFromPrefs(context);
            if (!settings.ReminderEnabled)
                return;

            var cupMl = LoadCupMlFromPrefs(context);
            var schedule = ReminderSchedule.Calculate(settings, cupMl);
            var nextTime = schedule.GetNextReminderTime(DateTime.Now);
            if (nextTime == null)
                return;

            var alarmManager = context.GetSystemService(Context.AlarmService) as AlarmManager;
            if (alarmManager == null)
                return;

            var intent = new Intent(context, typeof(ReminderReceiver));
            var pendingIntent = PendingIntent.GetBroadcast(
                context,
                AlarmRequestCode,
                intent,
                PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;

            var triggerAtMillis = new DateTimeOffset(nextTime.Value).ToUnixTimeMilliseconds();

#pragma warning disable CA1416
            if (Build.VERSION.SdkInt >= BuildVersionCodes.M)
            {
                if (Build.VERSION.SdkInt >= BuildVersionCodes.S && !alarmManager.CanScheduleExactAlarms())
                {
                    alarmManager.SetAndAllowWhileIdle(AlarmType.RtcWakeup, triggerAtMillis, pendingIntent);
                }
                else
                {
                    alarmManager.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, triggerAtMillis, pendingIntent);
                }
            }
            else
            {
                alarmManager.SetExact(AlarmType.RtcWakeup, triggerAtMillis, pendingIntent);
            }
#pragma warning restore CA1416
        }

        public static void CancelAlarm(Context context)
        {
            var alarmManager = context.GetSystemService(Context.AlarmService) as AlarmManager;
            if (alarmManager == null)
                return;

            var intent = new Intent(context, typeof(ReminderReceiver));
            var pendingIntent = PendingIntent.GetBroadcast(
                context,
                AlarmRequestCode,
                intent,
                PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;

            alarmManager.Cancel(pendingIntent);
        }

        public static void CancelReminder(Context context)
        {
            CancelAlarm(context);

            var prefs = context.GetSharedPreferences(PrefsName, FileCreationMode.Private);
            prefs?.Edit()?.PutBoolean(KeyReminderActive, false)?.Apply();
        }

        public static bool CanScheduleExactAlarms(Context context)
        {
#pragma warning disable CA1416
            if (Build.VERSION.SdkInt < BuildVersionCodes.S)
                return true;

            var alarmManager = context.GetSystemService(Context.AlarmService) as AlarmManager;
            return alarmManager?.CanScheduleExactAlarms() ?? false;
#pragma warning restore CA1416
        }

        public static void RequestExactAlarmPermission(Context context)
        {
#pragma warning disable CA1416
            if (Build.VERSION.SdkInt < BuildVersionCodes.S)
                return;

            var intent = new Intent(Android.Provider.Settings.ActionRequestScheduleExactAlarm);
            intent.SetData(Android.Net.Uri.Parse($"package:{context.PackageName}"));
            intent.SetFlags(ActivityFlags.NewTask);
            context.StartActivity(intent);
#pragma warning restore CA1416
        }

        public static void ShowReminder(Context context, int cupMl = 0)
        {
            CreateNotificationChannel(context);

            if (cupMl <= 0)
                cupMl = LoadCupMlFromPrefs(context);

            var activityIntent = CreateReminderActivityIntent(context);
            var fullScreenPendingIntent = PendingIntent.GetActivity(
                context,
                ReminderActivityRequestCode,
                activityIntent,
                PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;

            try
            {
                context.StartActivity(activityIntent);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"StartActivity failed: {ex}");
            }

#pragma warning disable CA1416
            var notificationText = context.GetString(Resource.String.notification_text_with_amount, cupMl);
            var notificationBuilder = new Notification.Builder(context, ChannelId)
                .SetContentTitle(context.GetString(Resource.String.notification_title))
                .SetContentText(notificationText)
                .SetSmallIcon(Resource.Drawable.ic_water_drop)
                .SetContentIntent(fullScreenPendingIntent)
                .SetAutoCancel(true)
                .SetCategory(Notification.CategoryAlarm)
                .SetPriority((int)NotificationPriority.High);

            if (Build.VERSION.SdkInt >= BuildVersionCodes.Q)
            {
                notificationBuilder.SetFullScreenIntent(fullScreenPendingIntent, true);
            }

            var notification = notificationBuilder.Build();
#pragma warning restore CA1416

            var notificationManager = context.GetSystemService(Context.NotificationService) as NotificationManager;
            notificationManager?.Notify(NotificationId, notification);
        }

        public static void CancelReminderNotification(Context context)
        {
            var notificationManager = context.GetSystemService(Context.NotificationService) as NotificationManager;
            notificationManager?.Cancel(NotificationId);
        }

        private static Intent CreateReminderActivityIntent(Context context)
        {
            var activityIntent = new Intent(context, typeof(ReminderActivity));
            activityIntent.SetFlags(
                ActivityFlags.NewTask |
                ActivityFlags.ClearTop |
                ActivityFlags.SingleTop |
                ActivityFlags.ReorderToFront);
            return activityIntent;
        }
    }
}
