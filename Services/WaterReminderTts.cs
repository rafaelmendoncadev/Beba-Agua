using Android.Content;
using Android.Speech.Tts;

namespace Beba_Agua.Services
{
    public class WaterReminderTts : Java.Lang.Object, TextToSpeech.IOnInitListener
    {
        private TextToSpeech? _tts;
        private readonly Context _context;

        public WaterReminderTts(Context context)
        {
            _context = context.ApplicationContext ?? context;
            _tts = new TextToSpeech(_context, this);
        }

        public void OnInit(OperationResult status)
        {
            if (status != OperationResult.Success || _tts == null)
                return;

            _tts.SetLanguage(new Java.Util.Locale("pt", "BR"));
            _tts.Speak("Hora de beber água", QueueMode.Flush, null, "water_reminder");
        }
    }
}
