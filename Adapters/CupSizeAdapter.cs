using Android.Views;
using Android.Widget;
using AndroidX.RecyclerView.Widget;
using Beba_Agua.Models;

namespace Beba_Agua.Adapters
{
    public class CupSizeAdapter : RecyclerView.Adapter
    {
        private readonly List<CupSize> _cupSizes;
        private readonly Action<CupSize> _onCupSelected;

        public override int ItemCount => _cupSizes.Count;

        public CupSizeAdapter(List<CupSize> cupSizes, Action<CupSize> onCupSelected)
        {
            _cupSizes = cupSizes;
            _onCupSelected = onCupSelected;
        }

        public override RecyclerView.ViewHolder OnCreateViewHolder(ViewGroup parent, int viewType)
        {
            var view = LayoutInflater.From(parent.Context)!
                .Inflate(Resource.Layout.item_cup_size, parent, false);
            return new CupSizeViewHolder(view, _onCupSelected);
        }

        public override void OnBindViewHolder(RecyclerView.ViewHolder holder, int position)
        {
            if (holder is CupSizeViewHolder vh)
                vh.Bind(_cupSizes[position]);
        }

        public void UpdateData(List<CupSize> newCupSizes)
        {
            _cupSizes.Clear();
            _cupSizes.AddRange(newCupSizes);
            NotifyDataSetChanged();
        }

        private class CupSizeViewHolder : RecyclerView.ViewHolder
        {
            private readonly ImageButton _btnCup;
            private readonly TextView _txtName;
            private readonly TextView _txtAmount;
            private readonly Action<CupSize> _onCupSelected;
            private CupSize? _currentCup;

            public CupSizeViewHolder(View itemView, Action<CupSize> onCupSelected) : base(itemView)
            {
                _btnCup = itemView.FindViewById<ImageButton>(Resource.Id.btn_cup)!;
                _txtName = itemView.FindViewById<TextView>(Resource.Id.txt_cup_name)!;
                _txtAmount = itemView.FindViewById<TextView>(Resource.Id.txt_cup_amount)!;
                _onCupSelected = onCupSelected;

                _btnCup.Click += (_, _) =>
                {
                    if (_currentCup != null)
                        _onCupSelected(_currentCup);
                };
            }

            public void Bind(CupSize cup)
            {
                _currentCup = cup;
                _txtName.Text = cup.Name;
                _txtAmount.Text = $"{cup.AmountMl} ml";
            }
        }
    }
}
