using Microsoft.Xna.Framework.Audio;
using SharpMod;

namespace Kompania.Android;

internal sealed class TrackerAudio : IRenderer, IDisposable
{
    private readonly DynamicSoundEffectInstance sound = new(48000, AudioChannels.Stereo);
    private readonly byte[] buffer = new byte[8192];
    private readonly List<(SoundEffect Effect, SoundEffectInstance Instance)> samples = [];
    public ModulePlayer Player { get; set; } = null!;

    public TrackerAudio() => sound.BufferNeeded += OnBufferNeeded;
    public void Init() { }
    public void PlayStart() => sound.Play();
    public void PlayStop() => sound.Stop();

    private void OnBufferNeeded(object? sender, EventArgs args)
    {
        for (var i = 0; i < 3; i++)
        {
            Player.GetBytes(buffer, buffer.Length);
            sound.SubmitBuffer(buffer);
        }
    }

    public void PlaySample(sbyte[] pcm, int frequency)
    {
        var bytes = new byte[pcm.Length * 2];
        for (var i = 0; i < pcm.Length; i++)
        {
            var sample = (short)(pcm[i] * 256);
            bytes[i * 2] = (byte)sample;
            bytes[i * 2 + 1] = (byte)(sample >> 8);
        }
        var effect = new SoundEffect(bytes, Math.Clamp(frequency, 8000, 48000), AudioChannels.Mono);
        var instance = effect.CreateInstance();
        samples.Add((effect, instance));
        instance.Play();
    }

    public void Update()
    {
        for (var i = samples.Count - 1; i >= 0; i--)
        {
            if (samples[i].Instance.State != SoundState.Stopped) continue;
            samples[i].Instance.Dispose();
            samples[i].Effect.Dispose();
            samples.RemoveAt(i);
        }
    }

    public void Pause()
    {
        sound.Pause();
        foreach (var sample in samples) sample.Instance.Pause();
    }

    public void Resume()
    {
        if (sound.State == SoundState.Paused) sound.Resume();
        foreach (var sample in samples)
            if (sample.Instance.State == SoundState.Paused) sample.Instance.Resume();
    }

    public void Dispose()
    {
        sound.BufferNeeded -= OnBufferNeeded;
        sound.Dispose();
        foreach (var sample in samples)
        {
            sample.Instance.Dispose();
            sample.Effect.Dispose();
        }
    }
}
