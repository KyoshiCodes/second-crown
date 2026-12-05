using System;
using Godot;

namespace SecondCrownShell;

public enum ShellActionSound { Train, Build, War }

/// <summary>
/// The shell's audio foundation (child of <see cref="ShellApp"/>). More layers and effects can be added here later.
/// Sounds are built in code as small <see cref="AudioStreamWav"/>
/// resources when the shell starts, so the project ships no audio files. Seeded, so they are the same on every run.
///
///   Ambient · <see cref="AmbientSeconds"/>-second seamless loop: soft wind (filtered noise that swells and settles) over a
///             low, quiet drone. Plays on outdoor scenes (<see cref="SceneBackdrop.Outdoor"/>: sign-in, welcome, Home,
///             Map, Combat, Skills…) and fades out over <see cref="FadeSeconds"/> on indoor ones (Research, Bank,
///             Guild, Settings…), where it pauses until the next outdoor scene.
///   Water   · a quieter loop that plays only on Map / Board.
///   Click   · a short soft wooden tick on every button press (any <see cref="BaseButton"/>, hooked as it enters the tree).
///   Actions · one-shots for confirmed training, construction and war actions when the shell supports them.
///
/// The Settings → Volume slider (0–100, saved in <see cref="ShellSession"/>) scales every player's linear gain:
/// its base gain × volume / 100, so 100 is full and 0 is <see cref="SilentDb"/> (silent; nothing is heard). The saved
/// volume is applied before the first sound plays. Nothing here touches game state or sends anything.
/// </summary>
public partial class ShellAudio : Node
{
    public const int MixRate = 22050;
    public const float AmbientSeconds = 6f;
    public const float ClickSeconds = 0.05f;
    public const float FadeSeconds = 1.2f;
    /// <summary>Base gains at volume 100.</summary>
    public const float AmbientGain = 0.45f;
    public const float MapWaterGain = 0.18f;
    public const float ClickGain = 0.35f;
    public const float TrainGain = 0.32f;
    public const float BuildGain = 0.36f;
    public const float WarGain = 0.30f;
    /// <summary>Volume in dB used for "off" (volume 0, or the ambient fully faded).</summary>
    public const float SilentDb = -80f;
    public const string MissingNote = "A sound could not be loaded, so audio is muted. The client works normally without it.";

    public AudioStreamPlayer Ambient { get; private set; }
    public AudioStreamPlayer MapWater { get; private set; }
    public AudioStreamPlayer Click { get; private set; }
    public AudioStreamPlayer Train { get; private set; }
    public AudioStreamPlayer Build { get; private set; }
    public AudioStreamPlayer War { get; private set; }

    /// <summary>Stream builders (overridable in self-checks to simulate a missing sound).</summary>
    public Func<AudioStream> AmbientSource { get; set; } = BuildAmbient;
    public Func<AudioStream> ClickSource { get; set; } = BuildClick;
    public Func<AudioStream> MapWaterSource { get; set; } = BuildMapWater;
    public Func<AudioStream> TrainSource { get; set; } = BuildTrain;
    public Func<AudioStream> BuildSource { get; set; } = BuildConstruction;
    public Func<AudioStream> WarSource { get; set; } = BuildWar;

    /// <summary>True when a sound stream could not be loaded or audio failed to start.</summary>
    public bool Unavailable { get; internal set; }

    /// <summary>Short player-facing note shown in Settings when <see cref="Unavailable"/> is true.</summary>
    public string StatusNote { get; internal set; } = "";

    /// <summary>The volume last applied, 0–100.</summary>
    public int Volume { get; private set; } = PlayerOptions.DefaultVolume;

    /// <summary>True on an outdoor scene: the ambient loop is playing or fading in.</summary>
    public bool Outdoor { get; private set; }

    /// <summary>The ambient fade, 0 (indoors, paused) to 1 (outdoors, full).</summary>
    public float Fade { get; private set; }

    /// <summary>How many button presses played the click (the self-check counts these).</summary>
    public int Clicks { get; private set; }

    /// <summary>Problems met while starting or playing sound. The self-check expects none.</summary>
    public int Failures { get; private set; }

    private Tween _fadeTween;
    private bool _onMap;
    private bool _hookedTree;
    private static readonly StringName Hooked = "sc_click_hooked";

    public override void _Ready()
    {
        try
        {
            var ambientStream = AmbientSource?.Invoke();
            var clickStream = ClickSource?.Invoke();
            var mapWaterStream = MapWaterSource?.Invoke();
            var trainStream = TrainSource?.Invoke();
            var buildStream = BuildSource?.Invoke();
            var warStream = WarSource?.Invoke();
            if (ambientStream == null || clickStream == null || mapWaterStream == null ||
                trainStream == null || buildStream == null || warStream == null)
            {
                Unavailable = true;
                StatusNote = MissingNote;
                Failures++;
                GD.PushWarning("A shell sound could not be loaded; continuing muted.");
                return;
            }
            Ambient = AddPlayer("AmbientPlayer", ambientStream);
            Click = AddPlayer("ClickPlayer", clickStream, polyphony: 3);
            MapWater = AddPlayer("MapWaterPlayer", mapWaterStream);
            Train = AddPlayer("TrainPlayer", trainStream);
            Build = AddPlayer("BuildPlayer", buildStream);
            War = AddPlayer("WarPlayer", warStream);
        }
        catch (Exception ex)
        {
            Unavailable = true;
            StatusNote = MissingNote;
            Failures++;
            GD.PushWarning($"Shell audio failed to start ({ex.Message}); continuing muted.");
            return;
        }
        ApplyVolume();
        GetTree().NodeAdded += OnNodeAdded;
        _hookedTree = true;
        HookButtons(GetTree().Root);
    }

    private AudioStreamPlayer AddPlayer(string name, AudioStream stream, int polyphony = 1)
    {
        var player = new AudioStreamPlayer { Name = name, Stream = stream, VolumeDb = SilentDb, MaxPolyphony = polyphony };
        AddChild(player);
        return player;
    }

    public override void _ExitTree()
    {
        if (_hookedTree && GetTree() != null)
        {
            GetTree().NodeAdded -= OnNodeAdded;
            _hookedTree = false;
        }
    }

    /// <summary>Sets the volume (0–100) on all players at once. Called at start with the saved value and on every move
    /// of the Settings slider.</summary>
    public void SetVolume(int volume)
    {
        Volume = PlayerOptions.ClampVolume(volume);
        ApplyVolume();
    }

    /// <summary>The scene changed: fade the ambient in outdoors, out indoors.</summary>
    public void SetOutdoor(bool outdoor, bool instant = false)
    {
        if (Unavailable || Ambient?.Stream == null) return;
        bool changed = outdoor != Outdoor;
        Outdoor = outdoor;
        if (outdoor && (!Ambient.Playing || Ambient.StreamPaused))
        {
            Ambient.StreamPaused = false;
            if (!Ambient.Playing) TryPlay(Ambient);
        }
        if (!changed && !instant) return;
        _fadeTween?.Kill();
        float target = outdoor ? 1f : 0f;
        if (instant || !IsInsideTree())
        {
            SetFade(target);
            return;
        }
        _fadeTween = CreateTween();
        _fadeTween.TweenMethod(Callable.From<float>(SetFade), Fade, target, FadeSeconds * Math.Abs(target - Fade));
    }

    /// <summary>The Map / Board layer follows the active panel, independently of the shared outdoor backdrop.</summary>
    public void SetMap(bool onMap)
    {
        if (Unavailable || MapWater?.Stream == null || onMap == _onMap) return;
        _onMap = onMap;
        ApplyVolume();
        if (onMap) TryPlay(MapWater);
        else MapWater.Stop();
    }

    /// <summary>The linear gain a player at <paramref name="baseGain"/> gets at <paramref name="volume"/> (0–100).</summary>
    public static float Gain(float baseGain, int volume) => baseGain * PlayerOptions.ClampVolume(volume) / 100f;

    /// <summary>A linear gain as player dB; zero (or near it) is <see cref="SilentDb"/>.</summary>
    public static float ToDb(float linear) => linear <= 0.0001f ? SilentDb : Mathf.Max(SilentDb, Mathf.LinearToDb(linear));

    /// <summary>True when <paramref name="player"/> cannot be heard.</summary>
    public static bool IsSilent(AudioStreamPlayer player) => player == null || player.VolumeDb <= SilentDb;

    /// <summary>Plays the click once (any button press lands here).</summary>
    public void PlayClick()
    {
        if (Click?.Stream == null) return;
        Clicks++;
        PlayOneShot(Click);
    }

    /// <summary>Call after a unit is queued, a build or upgrade is started, or war or a march is confirmed.</summary>
    public void PlayAction(ShellActionSound action) => PlayOneShot(action switch
    {
        ShellActionSound.Train => Train,
        ShellActionSound.Build => Build,
        ShellActionSound.War => War,
        _ => null,
    });

    private void PlayOneShot(AudioStreamPlayer player)
    {
        if (Unavailable || Volume == 0 || player?.Stream == null) return;
        TryPlay(player);
    }

    private void TryPlay(AudioStreamPlayer player)
    {
        try { player.Play(); }
        catch (Exception ex)
        {
            Failures++;
            GD.PushWarning($"Shell sound {player.Name} failed ({ex.Message}).");
        }
    }

    private void SetFade(float fade)
    {
        Fade = Mathf.Clamp(fade, 0f, 1f);
        ApplyVolume();
        if (Ambient != null && Fade <= 0f && !Outdoor && Ambient.Playing) Ambient.StreamPaused = true;
    }

    private void ApplyVolume()
    {
        if (Ambient != null) Ambient.VolumeDb = ToDb(Gain(AmbientGain, Volume) * Fade);
        if (MapWater != null) MapWater.VolumeDb = _onMap ? ToDb(Gain(MapWaterGain, Volume)) : SilentDb;
        if (Click != null) Click.VolumeDb = ToDb(Gain(ClickGain, Volume));
        if (Train != null) Train.VolumeDb = ToDb(Gain(TrainGain, Volume));
        if (Build != null) Build.VolumeDb = ToDb(Gain(BuildGain, Volume));
        if (War != null) War.VolumeDb = ToDb(Gain(WarGain, Volume));
    }

    private void OnNodeAdded(Node node)
    {
        if (node is BaseButton button) Hook(button);
    }

    private void HookButtons(Node node)
    {
        if (node is BaseButton button) Hook(button);
        foreach (var child in node.GetChildren()) HookButtons(child);
    }

    private void Hook(BaseButton button)
    {
        if (button.HasMeta(Hooked)) return;
        button.SetMeta(Hooked, true);
        button.Pressed += PlayClick;
    }

    // ---- generated sounds

    /// <summary>The ambient loop: wind and a low drone, 16-bit mono, looping with no seam.</summary>
    public static AudioStreamWav BuildAmbient()
    {
        int n = (int)(AmbientSeconds * MixRate);
        var wind = LoopNoise(n, seed: 2026, firstPass: 0.06f, secondPass: 0.12f);
        var samples = new float[n];
        for (int i = 0; i < n; i++)
        {
            double sec = (double)i / MixRate;
            // Gusts: swell twice per loop (whole cycles, so the loop stays seamless).
            double gust = 0.6 + 0.4 * (0.5 - 0.5 * Math.Cos(2 * Math.PI * sec * 2 / AmbientSeconds));
            // Drone: A2 and E3, whole cycles per loop, breathing slowly.
            double breathe = 0.7 + 0.3 * Math.Sin(2 * Math.PI * sec / AmbientSeconds);
            double drone = (Math.Sin(2 * Math.PI * 110 * sec) * 0.6 + Math.Sin(2 * Math.PI * 165 * sec) * 0.4) * 0.12 * breathe;
            samples[i] = (float)(wind[i] * 2.6 * gust + drone);
        }
        return Wav(samples, loop: true);
    }

    /// <summary>A quiet wash of water in three ripples per loop.</summary>
    private static AudioStreamWav BuildMapWater()
    {
        int n = (int)(AmbientSeconds * MixRate);
        var noise = LoopNoise(n, seed: 2027, firstPass: 0.22f, secondPass: 0.18f);
        var samples = new float[n];
        for (int i = 0; i < n; i++)
        {
            double swell = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i * 3 / n);
            samples[i] = (float)(noise[i] * (0.3 + 0.9 * swell * swell));
        }
        return Wav(samples, loop: true);
    }

    private static float[] LoopNoise(int n, int seed, float firstPass, float secondPass)
    {
        int cross = MixRate / 2;
        var rng = new Random(seed);
        var noise = new float[n + cross];
        float low = 0f, lower = 0f;
        for (int i = 0; i < noise.Length; i++)
        {
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            low += (white - low) * firstPass;
            lower += (low - lower) * secondPass;
            noise[i] = lower;
        }
        // Crossfade the tail into the head so the loop point is seamless.
        for (int i = 0; i < cross; i++)
        {
            float t = (float)i / cross;
            noise[i] = noise[i] * t + noise[n + i] * (1f - t);
        }
        return noise;
    }

    /// <summary>The button click: a soft, short wooden tick.</summary>
    public static AudioStreamWav BuildClick()
    {
        int n = (int)(ClickSeconds * MixRate);
        var samples = new float[n];
        for (int i = 0; i < n; i++)
        {
            double sec = (double)i / MixRate;
            double attack = Math.Min(1.0, i / 22.0);
            double decay = Math.Exp(-sec * 90);
            samples[i] = (float)((Math.Sin(2 * Math.PI * 1150 * sec) * 0.7 + Math.Sin(2 * Math.PI * 2300 * sec) * 0.2) * attack * decay * 0.8);
        }
        return Wav(samples, loop: false);
    }

    private static AudioStreamWav BuildTrain() => OneShot(0.24, t =>
        0.38 * Strike(t, 620, 2.74, 22) + 0.42 * Strike(t - 0.08, 830, 2.41, 22));

    private static AudioStreamWav BuildConstruction() => OneShot(0.22, t =>
        0.47 * Strike(t, 170, 4.31, 39) + 0.52 * Strike(t - 0.095, 140, 3.87, 40));

    private static AudioStreamWav BuildWar() => OneShot(0.46, t =>
    {
        double phase = 2 * Math.PI * 165 * t;
        double swell = Math.Min(1.0, t / 0.045) * Math.Exp(-t * 3);
        return swell * (0.55 * Math.Sin(phase) + 0.20 * Math.Sin(2 * phase) + 0.09 * Math.Sin(3 * phase));
    });

    private static double Strike(double time, double pitch, double overtone, double decay)
    {
        if (time <= 0) return 0;
        double phase = 2 * Math.PI * pitch * time;
        double envelope = Math.Min(1.0, time / 0.004) * Math.Exp(-time * decay);
        return envelope * (0.7 * Math.Sin(phase) + 0.3 * Math.Sin(phase * overtone));
    }

    private static AudioStreamWav OneShot(double seconds, Func<double, double> sample)
    {
        var samples = new float[(int)(seconds * MixRate)];
        for (int i = 0; i < samples.Length; i++)
        {
            double t = (double)i / MixRate;
            double tail = Math.Min(1.0, (samples.Length - 1 - i) / (0.03 * MixRate));
            samples[i] = (float)(sample(t) * tail);
        }
        return Wav(samples, loop: false);
    }

    private static AudioStreamWav Wav(float[] samples, bool loop)
    {
        var data = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            short s = (short)Math.Clamp((int)(samples[i] * 32767f), short.MinValue, short.MaxValue);
            data[i * 2] = (byte)(s & 0xff);
            data[i * 2 + 1] = (byte)((s >> 8) & 0xff);
        }
        var wav = new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = MixRate,
            Stereo = false,
            Data = data,
        };
        if (loop)
        {
            wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            wav.LoopBegin = 0;
            wav.LoopEnd = samples.Length;
        }
        return wav;
    }
}
