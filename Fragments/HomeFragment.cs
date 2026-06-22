using Android.OS;
using Android.Views;
using Android.Widget;
using AndroidX.RecyclerView.Widget;
using Beba_Agua.Adapters;
using Beba_Agua.Data;
using Beba_Agua.Models;

namespace Beba_Agua.Fragments
{
    public class HomeFragment : AndroidX.Fragment.App.Fragment
    {
        private ProgressBar _progressRing = null!;
        private TextView _txtCurrentMl = null!;
        private TextView _txtGoalLabel = null!;
        private TextView _txtGoalReached = null!;
        private RecyclerView _recyclerCups = null!;
        private RecyclerView _recyclerTodayLogs = null!;
        private CupSizeAdapter _cupAdapter = null!;
        private LogEntryAdapter _logAdapter = null!;
        private List<CupSize> _cupSizes = new();
        private List<WaterLog> _todayLogs = new();

        public override View? OnCreateView(LayoutInflater inflater, ViewGroup? container, Bundle? savedInstanceState)
        {
            return inflater.Inflate(Resource.Layout.fragment_home, container, false);
        }

        public override void OnViewCreated(View view, Bundle? savedInstanceState)
        {
            base.OnViewCreated(view, savedInstanceState);

            _progressRing = view.FindViewById<ProgressBar>(Resource.Id.progress_ring)!;
            _txtCurrentMl = view.FindViewById<TextView>(Resource.Id.txt_current_ml)!;
            _txtGoalLabel = view.FindViewById<TextView>(Resource.Id.txt_goal_label)!;
            _txtGoalReached = view.FindViewById<TextView>(Resource.Id.txt_goal_reached)!;

            _recyclerCups = view.FindViewById<RecyclerView>(Resource.Id.recycler_cups)!;
            _recyclerCups.SetLayoutManager(new LinearLayoutManager(Activity, LinearLayoutManager.Horizontal, false));
            _cupAdapter = new CupSizeAdapter(_cupSizes, OnCupSelected);
            _recyclerCups.SetAdapter(_cupAdapter);

            _recyclerTodayLogs = view.FindViewById<RecyclerView>(Resource.Id.recycler_today_logs)!;
            _recyclerTodayLogs.SetLayoutManager(new LinearLayoutManager(Activity));
            _logAdapter = new LogEntryAdapter(_todayLogs);
            _recyclerTodayLogs.SetAdapter(_logAdapter);
        }

        public override async void OnResume()
        {
            base.OnResume();
            await RefreshDataAsync();
        }

        private async System.Threading.Tasks.Task RefreshDataAsync()
        {
            if (Activity == null) return;

            var db = Database.Instance;
            var settings = await db.GetSettingsAsync();
            var todayLogs = await db.GetTodayLogsAsync();
            var todayTotal = todayLogs.Sum(l => l.AmountMl);
            var cupSizes = await db.GetCupSizesAsync();

            _cupSizes.Clear();
            _cupSizes.AddRange(cupSizes);
            _cupAdapter.NotifyDataSetChanged();

            _todayLogs.Clear();
            _todayLogs.AddRange(todayLogs);
            _logAdapter.NotifyDataSetChanged();

            _txtCurrentMl.Text = todayTotal.ToString();
            _txtGoalLabel.Text = $"de {settings.DailyGoalMl} ml";

            var progress = Math.Min(100, (int)((float)todayTotal / settings.DailyGoalMl * 100));
            _progressRing.Progress = progress;

            if (todayTotal >= settings.DailyGoalMl)
            {
                _txtGoalReached.Visibility = ViewStates.Visible;
            }
            else
            {
                _txtGoalReached.Visibility = ViewStates.Gone;
            }
        }

        private async void OnCupSelected(CupSize cup)
        {
            var log = new WaterLog
            {
                AmountMl = cup.AmountMl,
                Timestamp = DateTime.Now
            };

            await Database.Instance.InsertWaterLogAsync(log);

            Toast.MakeText(Activity, Resource.String.water_logged, ToastLength.Short)?.Show();

            await RefreshDataAsync();

            UpdateWidget();
        }

        private void UpdateWidget()
        {
            if (Activity == null) return;
            var intent = new Android.Content.Intent(Activity, typeof(Widget.WaterWidgetProvider));
            intent.SetAction(Android.Appwidget.AppWidgetManager.ActionAppwidgetUpdate);
            Activity.SendBroadcast(intent);
        }
    }
}
