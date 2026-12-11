using AmigaNet.Amos;
using AmigaNet.Legion;
using AmigaNet.Types.Graphics;
using Kompania.Core.Input;
using Kompania.Core.Runtime;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input.Touch;
using SharpMod;
using SharpMod.DSP;
using System.Collections.Concurrent;
using NumericsVector = System.Numerics.Vector2;

namespace Kompania.Android;

internal sealed class KompaniaGame : Game, IGameEngine
{
    private readonly string assetRoot;
    private readonly string privateRoot;
    private readonly float density;
    private readonly Action<Exception> reportFailure;
    private readonly GameViewport viewport = new();
    private readonly TouchPointer touch;
    private readonly ConcurrentQueue<Action> actions = new();
    private readonly ConcurrentQueue<int> clicks = new();
    private readonly ConcurrentQueue<(string Text, int Key)> text = new();
    private readonly object audioGate = new();
    private readonly object inputGate = new();
    private readonly GraphicsDeviceManager graphics;
    private readonly RasterizerState scissor = new() { ScissorTestEnable = true };
    private Legion? legion;
    private GameWorker? worker;
    private LegionRenderer? renderer;
    private SpriteBatch? batch;
    private TrackerAudio? audio;
    private ModulePlayer? player;
    private volatile int mouseX, mouseY, mouseButtons, lastKey;
    private volatile bool paused, failed, trackLoop;
    public bool FrameDrivenAmal => true;

    public KompaniaGame(string assetRoot, string privateRoot, int width, int height,
        float density, Action<Exception> reportFailure)
    {
        this.assetRoot = assetRoot;
        this.privateRoot = privateRoot;
        this.density = density;
        this.reportFailure = reportFailure;
        graphics = new GraphicsDeviceManager(this)
        {
            IsFullScreen = true,
            PreferredBackBufferWidth = Math.Max(width, height),
            PreferredBackBufferHeight = Math.Min(width, height),
            SupportedOrientations = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight
        };
        touch = new TouchPointer(viewport);
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 50);
    }

    protected override void LoadContent()
    {
        renderer = new LegionRenderer(GraphicsDevice);
        batch = new SpriteBatch(GraphicsDevice);
        audio = new TrackerAudio();
        var saves = Path.Combine(privateRoot, "saves");
        Directory.CreateDirectory(saves);
        var language = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pl"
            ? "pl" : "en";
        legion = new Legion(language, Path.Combine(assetRoot, "data", language),
            Path.Combine(assetRoot, "original"), this, saves);
        worker = new GameWorker(legion.Run);
        worker.Start();
    }

    protected override void Update(GameTime gameTime)
    {
        if (paused || failed) return;
        try
        {
            worker!.ThrowIfFailed();
            lock (inputGate)
            {
                viewport.Resize(GraphicsDevice.PresentationParameters.BackBufferWidth,
                    GraphicsDevice.PresentationParameters.BackBufferHeight);
                var contacts = TouchPanel.GetState()
                    .Where(t => t.State is TouchLocationState.Pressed or TouchLocationState.Moved)
                    .Select(t => new TouchContact(t.Id, new NumericsVector(t.Position.X, t.Position.Y)))
                    .ToArray();
                var pointer = touch.Update(contacts, gameTime.TotalGameTime, density);
                mouseX = (int)pointer.Position.X;
                mouseY = (int)pointer.Position.Y;
                mouseButtons = pointer.Buttons;
                if (pointer.Click != 0) clicks.Enqueue(pointer.Click);
            }
            lock (audioGate)
            {
                while (actions.TryDequeue(out var action)) action();
                audio!.Update();
            }
            base.Update(gameTime);
        }
        catch (Exception error) { Fail(error); }
    }

    protected override void Draw(GameTime gameTime)
    {
        if (paused || failed) return;
        try
        {
            worker!.BeginRender();
            ((AmigaNet.Amos.Screens.ScreensManager)legion!.ScreensManager).AdvanceFrameAnimations();
            var surface = renderer!.Render(legion.ScreensManager);
            GraphicsDevice.Clear(Color.Black);
            GraphicsDevice.ScissorRectangle = new Rectangle((int)viewport.Offset.X, (int)viewport.Offset.Y,
                (int)(GameViewport.LogicalWidth * viewport.Scale),
                (int)(GameViewport.LogicalHeight * viewport.Scale));
            var transform = Matrix.CreateTranslation(-viewport.Camera.X, -viewport.Camera.Y, 0) *
                Matrix.CreateScale(viewport.Scale * viewport.Zoom) *
                Matrix.CreateTranslation(viewport.Offset.X, viewport.Offset.Y, 0);
            batch!.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp,
                rasterizerState: scissor, transformMatrix: transform);
            batch.Draw(surface, Vector2.Zero, Color.White);
            batch.End();
            worker.EndRender();
            base.Draw(gameTime);
        }
        catch (Exception error)
        {
            Fail(error);
        }
    }

    private void Fail(Exception error)
    {
        failed = true;
        PauseGame();
        reportFailure(error);
    }

    public void PauseGame()
    {
        paused = true;
        worker?.Pause();
        ClearPointer();
        text.Clear();
        lastKey = 0;
        lock (audioGate) audio?.Pause();
    }

    public void ResumeGame()
    {
        if (failed) return;
        ClearPointer();
        lock (audioGate) audio?.Resume();
        worker?.Resume();
        paused = false;
    }

    private void ClearPointer()
    {
        lock (inputGate)
        {
            touch.CancelUntilReleased();
            mouseButtons = 0;
            clicks.Clear();
        }
    }

    public void SubmitText(string value)
    {
        foreach (var character in value) text.Enqueue((character.ToString(), character));
        text.Enqueue(("", 13));
    }

    public int GetKeyPressed() { worker?.Checkpoint(); return 0; }
    public string GetInkey()
    {
        worker?.Checkpoint();
        if (!text.TryDequeue(out var entry)) return "";
        lastKey = entry.Key;
        return entry.Text;
    }
    public int GetScancode() { worker?.Checkpoint(); return lastKey; }
    public void ClearKey() { worker?.Checkpoint(); text.Clear(); lastKey = 0; }
    public int GetMousePosX() { worker?.Checkpoint(); return mouseX; }
    public int GetMousePosY() { worker?.Checkpoint(); return mouseY; }
    public int GetMouseKey() { worker?.Checkpoint(); return mouseButtons; }
    public int GetMouseClick() { worker?.Checkpoint(); return clicks.TryDequeue(out var click) ? click : 0; }
    public void WaitVbl() => worker!.WaitForFrame();
    public void HideCursor() { }
    public void ShowCursor() { }
    public void ChangeMouseCursor(ImageData cursorImage) { }

    public void LoadTrack(string fileName)
    {
        worker?.Checkpoint();
        actions.Enqueue(() =>
        {
            if (player?.IsPlaying == true) player.Stop();
            player = new ModulePlayer(ModuleLoader.Instance.LoadModule(fileName));
            player.RegisterRenderer(audio!);
            player.DspAudioProcessor = new AudioProcessor(8192, 60);
            player.PlayerInstance.mp_loop = trackLoop;
        });
    }
    public bool IsTrackLoop
    {
        get { worker?.Checkpoint(); return trackLoop; }
        set
        {
            worker?.Checkpoint();
            trackLoop = value;
            actions.Enqueue(() =>
            {
                if (player is null) throw new InvalidOperationException("No tracker module is loaded.");
                player.PlayerInstance.mp_loop = value;
            });
        }
    }
    public void PlayTrack()
    {
        worker?.Checkpoint();
        actions.Enqueue(() => (player ?? throw new InvalidOperationException("No tracker module is loaded.")).Start());
    }
    public void StopTrack()
    {
        worker?.Checkpoint();
        actions.Enqueue(() =>
        {
            if (player?.IsPlaying == true) player.Stop();
        });
    }
    public void PlaySample(sbyte[] pcm, int frequencyHz)
    {
        worker?.Checkpoint();
        actions.Enqueue(() => audio!.PlaySample(pcm, frequencyHz));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            worker?.Dispose();
            lock (audioGate) audio?.Dispose();
            renderer?.Dispose();
            batch?.Dispose();
            scissor.Dispose();
        }
        base.Dispose(disposing);
    }
}
