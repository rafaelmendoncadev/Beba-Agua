using Android.App;
using Android.Appwidget;
using Android.Content;
using Android.Widget;
using Beba_Agua.Data;

namespace Beba_Agua.Widget
{
    [BroadcastReceiver(Label = "@string/widget_title", Icon = "@drawable/ic_water_drop", Exported = true)]
    [IntentFilter(new[] { AppWidgetManager.ActionAppwidgetUpdate })]
    [MetaData("android.appwidget.provider", Resource = "@xml/widget_info")]
    public class WaterWidgetProvider : AppWidgetProvider
    {
        public override void OnUpdate(Context? context, AppWidgetManager? appWidgetManager, int[]? appWidgetIds)
        {
            if (context == null || appWidgetManager == null || appWidgetIds == null) return;

            foreach (var widgetId in appWidgetIds)
            {
                try
                {
                    UpdateWidget(context, appWidgetManager, widgetId);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Widget update error: {ex}");
                }
            }
        }

        public static void UpdateWidget(Context context, AppWidgetManager appWidgetManager, int widgetId)
        {
            var views = new RemoteViews(context.PackageName, Resource.Layout.widget_water_progress);

            var dbPath = System.IO.Path.Combine(
                System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),
                "beba_agua.db3");

            var db = new SQLite.SQLiteConnection(dbPath);
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            var totalMl = db.Table<Models.WaterLog>()
                .Where(w => w.Timestamp >= today && w.Timestamp < tomorrow)
                .Sum(w => w.AmountMl);

            var settings = db.Table<Models.UserSettings>().FirstOrDefault();
            var goalMl = settings?.DailyGoalMl ?? 2000;

            views.SetTextViewText(Resource.Id.widget_progress_text,
                string.Format(context.GetString(Resource.String.widget_progress_text), totalMl, goalMl));

            var progress = goalMl > 0 ? Math.Min(100, (int)((float)totalMl / goalMl * 100)) : 0;
            views.SetProgressBar(Resource.Id.widget_progress_bar, 100, progress, false);

            var intent = new Intent(context, typeof(MainActivity));
            intent.SetFlags(ActivityFlags.ClearTop | ActivityFlags.SingleTop);
            var pendingIntent = PendingIntent.GetActivity(context, 0, intent,
                PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
            views.SetOnClickPendingIntent(Resource.Id.widget_root, pendingIntent);

            appWidgetManager.UpdateAppWidget(widgetId, views);
        }
    }
}
