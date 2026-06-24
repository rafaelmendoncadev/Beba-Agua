using Android.App;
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
        private Button _btnReminderStart = null!;
        private Button _btnReminderEnd = null!;
        private TextView _txtReminderSchedule = null!;
        private Button _btnSave = null!;
        private Button _btnTestReminder = null!;
        private Button _btnAddCup = null!;
        private LinearLayout _cupListContainer = null!;
        private Spinner _spinnerPreferredCup = null!;

        private int _startHour = 8;
        private int _startMinute = 0;
        private int _endHour = 22;
        private int _endMinute = 0;
        private List<CupSize> _cupSizes = new();

        public override View? OnCreateView(LayoutInflater inflater, ViewGroup? container, Bundle? savedInstanceState)
        {
            return inflater.Inflate(Resource.Layout.fragment_settings, container, false);
        }

        public override void OnViewCreated(View view, Bundle? savedInstanceState)
        {
            base.OnViewCreated(view, savedInstanceState);

            _editGoal = view.FindViewById<EditText>(Resource.Id.edit_goal)!;
            _switchReminders = view.FindViewById<Switch>(Resource.Id.switch_reminders)!;
            _btnReminderStart = view.FindViewById<Button>(Resource.Id.btn_reminder_start)!;
            _btnReminderEnd = view.FindViewById<Button>(Resource.Id.btn_reminder_end)!;
            _txtReminderSchedule = view.FindViewById<TextView>(Resource.Id.txt_reminder_schedule)!;
            _btnSave = view.FindViewById<Button>(Resource.Id.btn_save_settings)!;
            _btnTestReminder = view.FindViewById<Button>(Resource.Id.btn_test_reminder)!;
            _btnAddCup = view.FindViewById<Button>(Resource.Id.btn_add_cup)!;
            _cupListContainer = view.FindViewById<LinearLayout>(Resource.Id.cup_list_container)!;
            _spinnerPreferredCup = view.FindViewById<Spinner>(Resource.Id.spinner_preferred_cup)!;

            _btnSave.Click += async (_, _) => await SaveSettingsAsync();
            _btnTestReminder.Click += (_, _) => TestReminderNow();
            _btnAddCup.Click += (_, _) => ShowAddCupDialog();
            _btnReminderStart.Click += (_, _) => ShowTimePicker(true);
            _btnReminderEnd.Click += (_, _) => ShowTimePicker(false);
            _editGoal.TextChanged += (_, _) => UpdateSchedulePreview();
            _switchReminders.CheckedChange += (_, _) => UpdateSchedulePreview();
            _spinnerPreferredCup.ItemSelected += (_, _) => UpdateSchedulePreview();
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
            _startHour = settings.ReminderStartHour;
            _startMinute = settings.ReminderStartMinute;
            _endHour = settings.ReminderEndHour;
            _endMinute = settings.ReminderEndMinute;

            UpdateTimeButtons();
            await LoadCupSizesAsync(settings.PreferredCupSizeId);
            UpdateSchedulePreview();
        }

        private void UpdateTimeButtons()
        {
            _btnReminderStart.Text = FormatTime(_startHour, _startMinute);
            _btnReminderEnd.Text = FormatTime(_endHour, _endMinute);
        }

        private static string FormatTime(int hour, int minute)
            => $"{hour:D2}:{minute:D2}";

        private void ShowTimePicker(bool isStart)
        {
            var dialog = new TimePickerDialog(
                Activity,
                (_, e) =>
                {
                    if (isStart)
                    {
                        _startHour = e.HourOfDay;
                        _startMinute = e.Minute;
                    }
                    else
                    {
                        _endHour = e.HourOfDay;
                        _endMinute = e.Minute;
                    }

                    UpdateTimeButtons();
                    UpdateSchedulePreview();
                },
                isStart ? _startHour : _endHour,
                isStart ? _startMinute : _endMinute,
                true);

            dialog.Show();
        }

        private int GetSelectedCupMl()
        {
            var position = _spinnerPreferredCup.SelectedItemPosition;
            if (position >= 0 && position < _cupSizes.Count)
                return _cupSizes[position].AmountMl;
            return 250;
        }

        private CupSize? GetSelectedCup()
        {
            var position = _spinnerPreferredCup.SelectedItemPosition;
            if (position >= 0 && position < _cupSizes.Count)
                return _cupSizes[position];
            return null;
        }

        private void UpdateSchedulePreview()
        {
            if (!int.TryParse(_editGoal.Text, out var goal) || goal <= 0)
            {
                _txtReminderSchedule.Text = string.Empty;
                return;
            }

            var cupMl = GetSelectedCupMl();
            var settings = new UserSettings
            {
                DailyGoalMl = goal,
                ReminderStartHour = _startHour,
                ReminderStartMinute = _startMinute,
                ReminderEndHour = _endHour,
                ReminderEndMinute = _endMinute
            };

            var schedule = ReminderSchedule.Calculate(settings, cupMl);
            _txtReminderSchedule.Text = Activity!.GetString(
                Resource.String.reminder_schedule_info,
                FormatTime(_startHour, _startMinute),
                FormatTime(_endHour, _endMinute),
                schedule.DrinkCount,
                schedule.IntervalMinutes,
                cupMl)!;
        }

        private async System.Threading.Tasks.Task LoadCupSizesAsync(int preferredCupSizeId)
        {
            var db = Database.Instance;
            _cupSizes = await db.GetCupSizesAsync();

            _cupListContainer.RemoveAllViews();

            foreach (var cup in _cupSizes)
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
                    if (GetSelectedCup()?.Id == cup.Id && _cupSizes.Count > 1)
                    {
                        Toast.MakeText(Activity, "Selecione outro copo padrão antes de excluir", ToastLength.Short)?.Show();
                        return;
                    }

                    await Database.Instance.DeleteCupSizeAsync(cup);
                    await LoadSettingsAsync();
                };

                row.AddView(txtInfo);
                row.AddView(btnDelete);
                _cupListContainer.AddView(row);
            }

            var labels = _cupSizes.Select(c => $"{c.Name} ({c.AmountMl} ml)").ToList();
            var adapter = new ArrayAdapter<string>(Activity!, Android.Resource.Layout.SimpleSpinnerItem, labels);
            adapter.SetDropDownViewResource(Android.Resource.Layout.SimpleSpinnerDropDownItem);
            _spinnerPreferredCup.Adapter = adapter;

            var preferredIndex = _cupSizes.FindIndex(c => c.Id == preferredCupSizeId);
            if (preferredIndex >= 0)
                _spinnerPreferredCup.SetSelection(preferredIndex);
            else if (_cupSizes.Count > 0)
                _spinnerPreferredCup.SetSelection(0);
        }

        private async System.Threading.Tasks.Task SaveSettingsAsync()
        {
            if (!int.TryParse(_editGoal.Text, out var goal) || goal <= 0)
            {
                Toast.MakeText(Activity, "Meta inválida", ToastLength.Short)?.Show();
                return;
            }

            if (_cupSizes.Count == 0)
            {
                Toast.MakeText(Activity, "Adicione pelo menos um tamanho de copo", ToastLength.Short)?.Show();
                return;
            }

            var startMinutes = _startHour * 60 + _startMinute;
            var endMinutes = _endHour * 60 + _endMinute;
            if (startMinutes == endMinutes)
            {
                Toast.MakeText(Activity, "Os horários de início e término devem ser diferentes", ToastLength.Short)?.Show();
                return;
            }

            var selectedCup = GetSelectedCup();
            if (selectedCup == null)
            {
                Toast.MakeText(Activity, "Selecione um copo ou garrafa padrão", ToastLength.Short)?.Show();
                return;
            }

            var cupMl = selectedCup.AmountMl;
            var db = Database.Instance;
            var settings = await db.GetSettingsAsync();
            var schedule = ReminderSchedule.Calculate(new UserSettings
            {
                DailyGoalMl = goal,
                ReminderStartHour = _startHour,
                ReminderStartMinute = _startMinute,
                ReminderEndHour = _endHour,
                ReminderEndMinute = _endMinute
            }, cupMl);

            settings.DailyGoalMl = goal;
            settings.ReminderEnabled = _switchReminders.Checked;
            settings.ReminderStartHour = _startHour;
            settings.ReminderStartMinute = _startMinute;
            settings.ReminderEndHour = _endHour;
            settings.ReminderEndMinute = _endMinute;
            settings.ReminderIntervalMinutes = schedule.IntervalMinutes;
            settings.PreferredCupSizeId = selectedCup.Id;

            await db.UpdateSettingsAsync(settings);

            Toast.MakeText(Activity, "Configurações salvas!", ToastLength.Short)?.Show();

            if (settings.ReminderEnabled)
            {
                ReminderService.ScheduleReminder(Activity!, settings, schedule, cupMl);

                if (!ReminderService.CanScheduleExactAlarms(Activity!))
                {
                    Toast.MakeText(Activity, Resource.String.exact_alarm_permission_needed, ToastLength.Long)?.Show();
                    ReminderService.RequestExactAlarmPermission(Activity!);
                }
            }
            else
            {
                ReminderService.CancelReminder(Activity!);
            }
        }

        private void TestReminderNow()
        {
            var cupMl = GetSelectedCupMl();
            ReminderService.ShowReminder(Activity!, cupMl);
            Toast.MakeText(Activity, Resource.String.test_reminder_sent, ToastLength.Short)?.Show();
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

                await LoadSettingsAsync();
            });

            dialog.SetNegativeButton(Resource.String.cancel, (_, _) => { });
            dialog.Show();
        }
    }
}
