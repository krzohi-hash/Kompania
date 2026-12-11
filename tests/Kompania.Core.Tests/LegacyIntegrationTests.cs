using System.IO.Compression;
using AmigaNet.Amos;
using AmigaNet.Amos.MemoryBanks;
using AmigaNet.Amos.Screens;
using AmigaNet.Amos.Screens.Amal;
using AmigaNet.Legion;
using AmigaNet.Types.Graphics;
using SharpMod;
using Xunit;

namespace Kompania.Core.Tests;

public sealed class LegacyIntegrationTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "kompania-tests-" + Guid.NewGuid());

    public LegacyIntegrationTests() =>
        ZipFile.ExtractToDirectory(Path.Combine(AppContext.BaseDirectory, "game-data.zip"), root);

    [Theory]
    [InlineData("pl")]
    [InlineData("en")]
    public void PackagedResourcesAndSaveRoundTripWorkWithoutWorkingDirectoryChanges(string language)
    {
        var saves = Path.Combine(root, "saves");
        Directory.CreateDirectory(saves);
        var path = Path.Combine(saves, "zapis 1");
        var game = new Legion(language, Path.Combine(root, "data", language),
            Path.Combine(root, "original"), new TestEngine(), saves);
        game.DZIEN = 42;
        game.ARMIA[1, 1, 1] = 123;
        game.Save(path, "Android test");
        game.DZIEN = 0;
        game.ARMIA[1, 1, 1] = 0;
        game.Load(path);
        Assert.Equal(42, game.DZIEN);
        Assert.Equal(123, game.ARMIA[1, 1, 1]);
        var data = new Data("WCZYTAJ_BRON",
            File.ReadAllText(Path.Combine(root, "data", language, "WCZYTAJ_BRON")));
        Assert.NotEmpty(data.ReadS());
        Assert.NotNull(ModuleLoader.Instance.LoadModule(Path.Combine(root, "original", "mod.intro")));
    }

    [Fact]
    public void FrameDrivenAmalAdvancesOncePerFrameAndStopsWithoutThreads()
    {
        var engine = new TestEngine();
        var banks = new MemoryBanksManager(engine);
        var screens = new ScreensManager(Path.Combine(root, "original"), banks, engine);
        screens.ScreenOpen(0, 320, 200, 32, PixelMode.Lowres);
        banks.Set(1, 1, new ImageData("test", new[] { Pixel.White }, 1, 1));
        screens.Bob(1, 10, 10, 1);
        screens.AmalRun(1, 1, new AmalBuilder().Move(20, 10, 2).Compile());
        Assert.Equal(10, screens.Screens[0].Bobs[0].X);
        screens.AdvanceFrameAnimations();
        Assert.Equal(20, screens.Screens[0].Bobs[0].X);
        screens.AdvanceFrameAnimations();
        Assert.Equal(30, screens.Screens[0].Bobs[0].X);
        screens.AdvanceFrameAnimations();
        screens.AmalRun(1, 1, new AmalBuilder().Move(20, 10, 2).Compile());
        screens.AmalOff();
        screens.AdvanceFrameAnimations();
        Assert.Equal(30, screens.Screens[0].Bobs[0].X);
    }

    public void Dispose() => Directory.Delete(root, true);

    private sealed class TestEngine : IGameEngine
    {
        public bool FrameDrivenAmal => true;
        public bool IsTrackLoop { get; set; }
        public void LoadTrack(string fileName) { }
        public void PlayTrack() { }
        public void StopTrack() { }
        public void PlaySample(sbyte[] pcm, int frequencyHz) { }
        public void HideCursor() { }
        public void ShowCursor() { }
        public void ChangeMouseCursor(ImageData cursorImage) { }
        public void WaitVbl() { }
        public int GetKeyPressed() => 0;
        public string GetInkey() => "";
        public int GetScancode() => 0;
        public void ClearKey() { }
        public int GetMousePosX() => 0;
        public int GetMousePosY() => 0;
        public int GetMouseKey() => 0;
        public int GetMouseClick() => 0;
    }
}
