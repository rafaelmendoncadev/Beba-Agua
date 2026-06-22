using Android.Views;
using Android.Widget;
using AndroidX.RecyclerView.Widget;
using Beba_Agua.Models;

namespace Beba_Agua.Adapters
{
    public class LogEntryAdapter : RecyclerView.Adapter
    {
        private readonly List<WaterLog> _logs;

        public override int ItemCount => _logs.Count;

        public LogEntryAdapter(List<WaterLog> logs)
        {
            _logs = logs;
        }

        public override RecyclerView.ViewHolder OnCreateViewHolder(ViewGroup parent, int viewType)
        {
            var view = LayoutInflater.From(parent.Context)!
                .Inflate(Resource.Layout.item_log_entry, parent, false);
            return new LogEntryViewHolder(view);
        }

        public override void OnBindViewHolder(RecyclerView.ViewHolder holder, int position)
        {
            if (holder is LogEntryViewHolder vh)
                vh.Bind(_logs[position]);
        }

        public void UpdateData(List<WaterLog> newLogs)
        {
            _logs.Clear();
            _logs.AddRange(newLogs);
            NotifyDataSetChanged();
        }

        private class LogEntryViewHolder : RecyclerView.ViewHolder
        {
            private readonly TextView _txtTime;
            private readonly TextView _txtAmount;

            public LogEntryViewHolder(View itemView) : base(itemView)
            {
                _txtTime = itemView.FindViewById<TextView>(Resource.Id.txt_log_time)!;
                _txtAmount = itemView.FindViewById<TextView>(Resource.Id.txt_log_amount)!;
            }

            public void Bind(WaterLog log)
            {
                _txtTime.Text = log.Timestamp.ToString("HH:mm");
                _txtAmount.Text = $"{log.AmountMl} ml";
            }
        }
    }
}
