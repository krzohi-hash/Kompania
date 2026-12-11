using Android.Content;
using System.IO.Compression;

namespace Kompania.Android;

internal static class GameAssets
{
    public static string Prepare(Context context)
    {
        var files = context.FilesDir?.AbsolutePath
            ?? throw new IOException("Android did not provide app-private storage.");
        var destination = Path.Combine(files, "game-data");
        // Stage each launch so APK updates cannot leave stale or partial game data.
        // Saves live outside this tree.
        var staging = Path.Combine(files, "game-data-staging");
        var previous = Path.Combine(files, "game-data-previous");
        if (!Directory.Exists(destination) && Directory.Exists(previous))
            Directory.Move(previous, destination);
        else if (Directory.Exists(previous))
            Directory.Delete(previous, true);
        if (Directory.Exists(staging)) Directory.Delete(staging, true);
        Directory.CreateDirectory(staging);
        using (var stream = context.Assets!.Open("game-data.zip"))
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Read))
            archive.ExtractToDirectory(staging);

        foreach (var required in new[]
        {
            "original/fonts/garnet/16",
            "original/fonts/defender2/8",
            "original/fonts/Bodacious/8C.Bodacious-Normal42",
            "original/mapa",
            "data/pl/WCZYTAJ_BRON",
            "data/en/WCZYTAJ_BRON"
        })
            if (!File.Exists(Path.Combine(staging, required)))
                throw new FileNotFoundException($"Packaged Legion data is incomplete: {required}");

        if (Directory.Exists(destination)) Directory.Move(destination, previous);
        Directory.Move(staging, destination);
        if (Directory.Exists(previous)) Directory.Delete(previous, true);
        return destination;
    }
}
