using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Android.Widget;
using AndroidX.AppCompat.App;
using AndroidX.Core.App;
using AndroidX.Core.Content;
using Beba_Agua.Data;
using Beba_Agua.Fragments;
using Beba_Agua.Services;
using Android.Content;
using Google.Android.Material.BottomNavigation;
using Google.Android.Material.Navigation;

namespace Beba_Agua
{
    [Activity(Label = "@string/app_name", MainLauncher = true, Theme = "@style/AppTheme", Icon = "@mipmap/appicon", RoundIcon = "@mipmap/appicon_round")]
    public class MainActivity : AppCompatActivity
    {
        private BottomNavigationView? _bottomNav;
        private HomeFragment? _homeFragment;
        private HistoryFragment? _historyFragment;
        private SettingsFragment? _settingsFragment;
        private AndroidX.Fragment.App.Fragment? _activeFragment;

        protected override async void OnCreate(Bundle? savedInstanceState)
        {
            try
            {
                base.OnCreate(savedInstanceState);

                var dbPath = System.IO.Path.Combine(
                    System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),
                    "beba_agua.db3");
                await Database.InitializeAsync(dbPath);

                SetContentView(Resource.Layout.activity_main);

                _bottomNav = FindViewById<BottomNavigationView>(Resource.Id.bottom_navigation);

                if (_bottomNav != null)
                {
                    _bottomNav.ItemSelected += OnNavItemSelected;

                    if (savedInstanceState == null)
                    {
                        _bottomNav.SelectedItemId = Resource.Id.nav_home;
                    }
                }

                RequestNotificationPermission();
                ReminderService.CreateNotificationChannel(this);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"MainActivity OnCreate error: {ex}");
                Toast.MakeText(this, $"Erro: {ex.Message}", ToastLength.Long)?.Show();
            }
        }

        protected override void OnResume()
        {
            try
            {
                base.OnResume();
                UpdateWidget();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"OnResume error: {ex}");
            }
        }

        private void RequestNotificationPermission()
        {
            if (Build.VERSION.SdkInt >= BuildVersionCodes.Tiramisu)
            {
                if (ContextCompat.CheckSelfPermission(this, Android.Manifest.Permission.PostNotifications) != Permission.Granted)
                {
                    ActivityCompat.RequestPermissions(this, new[] { Android.Manifest.Permission.PostNotifications }, 100);
                }
            }
        }

        private void OnNavItemSelected(object? sender, NavigationBarView.ItemSelectedEventArgs e)
        {
            try
            {
                var fragment = GetOrCreateFragment(e.Item.ItemId);
                if (fragment != null)
                {
                    ShowFragment(fragment);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"NavItemSelected error: {ex}");
            }
        }

        private AndroidX.Fragment.App.Fragment? GetOrCreateFragment(int itemId)
        {
            return itemId switch
            {
                Resource.Id.nav_home => _homeFragment ??= new HomeFragment(),
                Resource.Id.nav_history => _historyFragment ??= new HistoryFragment(),
                Resource.Id.nav_settings => _settingsFragment ??= new SettingsFragment(),
                _ => null
            };
        }

        private void ShowFragment(AndroidX.Fragment.App.Fragment fragment)
        {
            try
            {
                if (SupportFragmentManager == null) return;

                var transaction = SupportFragmentManager.BeginTransaction();
                if (transaction == null) return;

                if (_activeFragment != null && _activeFragment != fragment && _activeFragment.IsAdded)
                {
                    transaction.Hide(_activeFragment);
                }

                if (fragment.IsAdded)
                {
                    transaction.Show(fragment);
                }
                else if (!fragment.IsAdded)
                {
                    transaction.Add(Resource.Id.fragment_container, fragment);
                }

                _activeFragment = fragment;
                transaction.CommitAllowingStateLoss();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ShowFragment error: {ex}");
            }
        }

        private void UpdateWidget()
        {
            try
            {
                var intent = new Intent(this, typeof(Widget.WaterWidgetProvider));
                intent.SetAction(Android.Appwidget.AppWidgetManager.ActionAppwidgetUpdate);
                SendBroadcast(intent);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"UpdateWidget error: {ex}");
            }
        }
    }
}
