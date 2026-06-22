using Android.OS;
using Android.Views;
using Android.Widget;
using AndroidX.AppCompat.App;
using AndroidX.Core.Content;
using Beba_Agua.Data;
using Beba_Agua.Models;
using Beba_Agua.Services;

namespace Beba_Agua.Fragments
{
    public class SettingsFragment : AndroidX.Fragment.App.Fragment
    {
        private EditText _editGoal = null!;
        private Switch _switchReminders = null!;
        private EditText _editInterval = null!;
        private Button _btnSave = null!;
        private Button _btnAddCup = null!;
        private LinearLayout _cupListContainer = null!;

        public override View? OnCreateView(LayoutInflater inflater, ViewGroup? container, Bundle? savedInstanceState)
        {
            return inflater.Inflate(Resource.Layout.fragment_settings, container, false);
        }

        public override void OnViewCreated(View view, Bundle? savedInstanceState)
        {
            base.OnViewCreated(view, savedInstanceState);

            _editGoal = view.FindViewById<EditText>(Resource.Id.edit_goal)!;
            _switchReminders = view.FindViewById<Switch>(Resource.Id.switch_reminders)!;
            _editInterval = view.FindViewById<EditText>(Resource.Id.edit_interval)!;
            _btnSave = view.FindViewById<Button>(Resource.Id.btn_save_settings)!;
            _btnAddCup = view.FindViewById<Button>(Resource.Id.btn_add_cup)!;
            _cupListContainer = view.FindViewById<LinearLayout>(Resource.Id.cup_list_container)!;

            _btnSave.Click += async (_, _) => await SaveSettingsAsync();
            _btnAddCup.Click += (_, _) => ShowAddCupDialog();
        }

        public override async void OnResume()
        {
            base.OnResume();
            await LoadSettingsAsync();
        }

        private async System.Threading.Tasks.Task LoadSettingsAsync()
        {
            var db = Database.Instance;
            var settings = await db.GetSettingsAsync();

            _editGoal.Text = settings.DailyGoalMl.ToString();
            _switchReminders.Checked = settings.ReminderEnabled;
            _editInterval.Text = settings.ReminderIntervalMinutes.ToString();

            await LoadCupSizesAsync();
        }

        private async System.Threading.Tasks.Task LoadCupSizesAsync()
        {
            var db = Database.Instance;
            var cups = await db.GetCupSizesAsync();

            _cupListContainer.RemoveAllViews();

            foreach (var cup in cups)
            {
                var row = new LinearLayout(Activity)
                {
                    Orientation = Orientation.Horizontal,
                    LayoutParameters = new LinearLayout.LayoutParams(
                        LinearLayout.LayoutParams.MatchParent,
                        LinearLayout.LayoutParams.WrapContent)
                };
                row.SetPadding(0, 8, 0, 8);

                var txtInfo = new TextView(Activity)
                {
                    Text = $"{cup.Name} - {cup.AmountMl} ml",
                    LayoutParameters = new LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WrapContent, 1f),
                    TextSize = 16
                };
                var colorValue = ContextCompat.GetColor(Activity!, Resource.Color.text_primary);
                txtInfo.SetTextColor(new Android.Graphics.Color(colorValue));

                var btnDelete = new Button(Activity)
                {
                    Text = "X",
                    LayoutParameters = new LinearLayout.LayoutParams(
                        LinearLayout.LayoutParams.WrapContent,
                        LinearLayout.LayoutParams.WrapContent)
                };
                btnDelete.Click += async (_, _) =>
                {
                    await Database.Instance.DeleteCupSizeAsync(cup);
                    await LoadCupSizesAsync();
                };

                row.AddView(txtInfo);
                row.AddView(btnDelete);
                _cupListContainer.AddView(row);
            }
        }

        private async System.Threading.Tasks.Task SaveSettingsAsync()
        {
            if (!int.TryParse(_editGoal.Text, out var goal) || goal <= 0)
            {
                Toast.MakeText(Activity, "Meta inválida", ToastLength.Short)?.Show();
                return;
            }

            if (!int.TryParse(_editInterval.Text, out var interval) || interval <= 0)
            {
                Toast.MakeText(Activity, "Intervalo inválido", ToastLength.Short)?.Show();
                return;
            }

            var db = Database.Instance;
            var settings = await db.GetSettingsAsync();

            settings.DailyGoalMl = goal;
            settings.ReminderEnabled = _switchReminders.Checked;
            settings.ReminderIntervalMinutes = interval;

            await db.UpdateSettingsAsync(settings);

            Toast.MakeText(Activity, "Configurações salvas!", ToastLength.Short)?.Show();

            if (settings.ReminderEnabled)
            {
                ReminderService.ScheduleReminder(Activity!, settings.ReminderIntervalMinutes);
            }
            else
            {
                ReminderService.CancelReminder(Activity!);
            }
        }

        private void ShowAddCupDialog()
        {
            var dialog = new AndroidX.AppCompat.App.AlertDialog.Builder(Activity!);
            dialog.SetTitle(Resource.String.add_cup_size);

            var layout = new LinearLayout(Activity)
            {
                Orientation = Orientation.Vertical
            };
            layout.SetPadding(48, 32, 48, 0);

            var editName = new EditText(Activity)
            {
                Hint = Activity!.GetString(Resource.String.cup_name)
            };
            editName.SetMinLines(1);

            var editAmount = new EditText(Activity)
            {
                Hint = Activity!.GetString(Resource.String.cup_amount_ml),
                InputType = Android.Text.InputTypes.ClassNumber
            };
            editAmount.SetMinLines(1);

            layout.AddView(editName);
            layout.AddView(editAmount);

            dialog.SetView(layout);

            dialog.SetPositiveButton(Resource.String.save, async (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(editName.Text)) return;
                if (!int.TryParse(editAmount.Text, out var amount) || amount <= 0) return;

                await Database.Instance.InsertCupSizeAsync(new CupSize
                {
                    Name = editName.Text,
                    AmountMl = amount
                });

                await LoadCupSizesAsync();
            });

            dialog.SetNegativeButton(Resource.String.cancel, (_, _) => { });
            dialog.Show();
        }
    }
}
