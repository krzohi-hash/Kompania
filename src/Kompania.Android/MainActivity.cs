using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Text;
using Android.Util;
using Android.Views;
using Android.Views.InputMethods;
using Android.Widget;
using Microsoft.Xna.Framework;

namespace Kompania.Android;

[Activity(Name = "pl.kompania.legion.MainActivity", Label = "Kompania",
    MainLauncher = true, Exported = true, ScreenOrientation = ScreenOrientation.SensorLandscape,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize |
                           ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden)]
public sealed class MainActivity : AndroidGameActivity
{
    private KompaniaGame? game;
    private EditText? keyboard;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        Window!.SetSoftInputMode(SoftInput.StateAlwaysHidden | SoftInput.AdjustNothing);
        try
        {
            var root = GameAssets.Prepare(this);
            var bounds = WindowManager!.CurrentWindowMetrics.Bounds;
            game = new KompaniaGame(root, FilesDir!.AbsolutePath, bounds.Width(), bounds.Height(),
                Resources!.DisplayMetrics!.Density, ShowFailure);
            var view = game.Services.GetService(typeof(View)) as View
                ?? throw new InvalidOperationException("MonoGame did not create an Android view.");
            var layout = new FrameLayout(this);
            layout.AddView(view);
            keyboard = new EditText(this)
            {
                InputType = InputTypes.ClassText | InputTypes.TextFlagNoSuggestions,
                ImeOptions = ImeAction.Done
            };
            keyboard.SetSingleLine(true);
            keyboard.SetTextColor(global::Android.Graphics.Color.White);
            keyboard.SetBackgroundColor(global::Android.Graphics.Color.DarkGray);
            keyboard.Visibility = ViewStates.Gone;
            keyboard.EditorAction += (_, args) =>
            {
                if (args.ActionId != ImeAction.Done && args.Event?.KeyCode != Keycode.Enter) return;
                game.SubmitText(keyboard.Text ?? "");
                keyboard.Text = "";
                keyboard.Visibility = ViewStates.Gone;
                var input = (InputMethodManager)GetSystemService(InputMethodService)!;
                input.HideSoftInputFromWindow(keyboard.WindowToken, HideSoftInputFlags.None);
                view.RequestFocus();
                args.Handled = true;
            };
            layout.AddView(keyboard, new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent, GravityFlags.Top));
            var textButton = new Button(this) { Text = "ABC" };
            textButton.Click += (_, _) => ShowKeyboard();
            layout.AddView(textButton, new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent,
                GravityFlags.Bottom | GravityFlags.Right));
            SetContentView(layout);
            view.FocusableInTouchMode = true;
            view.RequestFocus();
            game.Run();
        }
        catch (Exception error) when (error is IOException or InvalidOperationException or UnauthorizedAccessException)
        {
            ShowFailure(error);
        }
    }

    private void ShowKeyboard() => RunOnUiThread(() =>
    {
        keyboard!.Visibility = ViewStates.Visible;
        keyboard.RequestFocus();
        ((InputMethodManager)GetSystemService(InputMethodService)!)
            .ShowSoftInput(keyboard, ShowFlags.Implicit);
    });

    private void ShowFailure(Exception error)
    {
        Log.Error("Kompania", error.ToString());
        RunOnUiThread(() => new AlertDialog.Builder(this)!
            .SetTitle("Kompania: blad")!
            .SetMessage(error.ToString())!
            .SetCancelable(false)!
            .SetPositiveButton("Zamknij", (_, _) => Finish())!
            .Show());
    }

    protected override void OnPause()
    {
        game?.PauseGame();
        base.OnPause();
    }

    protected override void OnResume()
    {
        base.OnResume();
        game?.ResumeGame();
    }

    protected override void OnDestroy()
    {
        game?.Dispose();
        base.OnDestroy();
    }
}
