using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Media;
using Android.OS;
using AndroidX.AppCompat.App;
using Beba_Agua.Services;
using AlertDialog = AndroidX.AppCompat.App.AlertDialog;

namespace Beba_Agua
{
    [Activity(
        Theme = "@style/ReminderDialogTheme",
        LaunchMode = LaunchMode.SingleTop,
        ShowWhenLocked = true,
        TurnScreenOn = true,
        ExcludeFromRecents = true,
        Exported = false)]
    public class ReminderActivity : AppCompatActivity
    {
        private AlertDialog? _dialog;
        private WaterReminderTts? _tts;
        private Ringtone? _ringtone;

        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            ReminderService.CancelReminderNotification(this);
            PlayNotificationSound();
            ShowReminderDialog();
            _tts = new WaterReminderTts(this);
        }

        protected override void OnNewIntent(Intent? intent)
        {
            base.OnNewIntent(intent);
            Intent = intent;
        }

        private void PlayNotificationSound()
        {
            var uri = RingtoneManager.GetDefaultUri(RingtoneType.Notification);
            _ringtone = RingtoneManager.GetRingtone(this, uri);
            _ringtone?.Play();
        }

        private void ShowReminderDialog()
        {
            if (_dialog?.IsShowing == true)
                return;

            _dialog = new AlertDialog.Builder(this)
                .SetTitle(Resource.String.notification_title)
                .SetMessage(Resource.String.notification_text)
                .SetCancelable(false)
                .SetPositiveButton(Resource.String.reminder_ok, (_, _) => Finish())
                .Create();

            _dialog.Show();
        }

        protected override void OnDestroy()
        {
            _ringtone?.Stop();
            _dialog?.Dismiss();
            base.OnDestroy();
        }
    }
}
