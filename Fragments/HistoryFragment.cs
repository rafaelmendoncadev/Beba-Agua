using Android.OS;
using Android.Views;
using Android.Widget;
using AndroidX.Core.Content;
using AndroidX.RecyclerView.Widget;
using Beba_Agua.Data;

namespace Beba_Agua.Fragments
{
    public class HistoryFragment : AndroidX.Fragment.App.Fragment
    {
        private RecyclerView _recyclerHistory = null!;
        private HistoryAdapter _historyAdapter = null!;
        private List<HistoryDay> _historyDays = new();

        public override View? OnCreateView(LayoutInflater inflater, ViewGroup? container, Bundle? savedInstanceState)
        {
            return inflater.Inflate(Resource.Layout.fragment_history, container, false);
        }

        public override void OnViewCreated(View view, Bundle? savedInstanceState)
        {
            base.OnViewCreated(view, savedInstanceState);

            _recyclerHistory = view.FindViewById<RecyclerView>(Resource.Id.recycler_history)!;
            _recyclerHistory.SetLayoutManager(new LinearLayoutManager(Activity));
            _historyAdapter = new HistoryAdapter(_historyDays);
            _recyclerHistory.SetAdapter(_historyAdapter);
        }

        public override async void OnResume()
        {
            base.OnResume();
            await LoadHistoryAsync();
        }

        private async System.Threading.Tasks.Task LoadHistoryAsync()
        {
            if (Activity == null) return;

            var db = Database.Instance;
            var settings = await db.GetSettingsAsync();
            var dailyTotals = await db.GetDailyTotalsAsync(30);

            _historyDays.Clear();
            foreach (var kvp in dailyTotals)
            {
                _historyDays.Add(new HistoryDay
                {
                    Date = kvp.Key,
                    TotalMl = kvp.Value,
                    GoalMl = settings.DailyGoalMl
                });
            }

            _historyAdapter.NotifyDataSetChanged();
        }

        private class HistoryDay
        {
            public DateTime Date { get; set; }
            public int TotalMl { get; set; }
            public int GoalMl { get; set; }
        }

        private class HistoryAdapter : RecyclerView.Adapter
        {
            private readonly List<HistoryDay> _days;
            public override int ItemCount => _days.Count;

            public HistoryAdapter(List<HistoryDay> days)
            {
                _days = days;
            }

            public override RecyclerView.ViewHolder OnCreateViewHolder(ViewGroup parent, int viewType)
            {
                var view = LayoutInflater.From(parent.Context)!
                    .Inflate(Resource.Layout.item_history_day, parent, false);
                return new HistoryViewHolder(view);
            }

            public override void OnBindViewHolder(RecyclerView.ViewHolder holder, int position)
            {
                if (holder is HistoryViewHolder vh)
                    vh.Bind(_days[position]);
            }

            private class HistoryViewHolder : RecyclerView.ViewHolder
            {
                private readonly TextView _txtDate;
                private readonly TextView _txtTotal;
                private readonly ProgressBar _progressBar;

                public HistoryViewHolder(View itemView) : base(itemView)
                {
                    _txtDate = itemView.FindViewById<TextView>(Resource.Id.txt_history_date)!;
                    _txtTotal = itemView.FindViewById<TextView>(Resource.Id.txt_history_total)!;
                    _progressBar = itemView.FindViewById<ProgressBar>(Resource.Id.progress_history)!;
                }

                public void Bind(HistoryDay day)
                {
                    _txtDate.Text = day.Date.ToString("dd/MM/yyyy");
                    _txtTotal.Text = $"{day.TotalMl} / {day.GoalMl} ml";

                    var progress = day.GoalMl > 0
                        ? Math.Min(100, (int)((float)day.TotalMl / day.GoalMl * 100))
                        : 0;
                    _progressBar.Progress = progress;

                    var colorRes = day.TotalMl >= day.GoalMl
                        ? Resource.Color.success_green
                        : Resource.Color.text_primary;
                    var colorValue = ContextCompat.GetColor(ItemView.Context!, colorRes);
                    _txtTotal.SetTextColor(new Android.Graphics.Color(colorValue));
                }
            }
        }
    }
}
