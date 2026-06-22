using Android.App;
using Android.Runtime;

namespace Beba_Agua
{
    [Application]
    public class BebaAguaApp : Application
    {
        public BebaAguaApp(IntPtr handle, JniHandleOwnership transfer) : base(handle, transfer)
        {
        }

        public override void OnCreate()
        {
            base.OnCreate();
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            AndroidEnvironment.UnhandledExceptionRaiser += OnUnhandledExceptionRaiser;
        }

        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Unhandled exception: {ex}");
            }
        }

        private void OnUnhandledExceptionRaiser(object? sender, RaiseThrowableEventArgs e)
        {
            System.Diagnostics.Debug.WriteLine($"Unhandled exception raiser: {e.Exception}");
        }
    }
}
