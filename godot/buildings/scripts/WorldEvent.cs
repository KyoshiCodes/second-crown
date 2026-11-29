using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Toggleable world events. Both ease their strength toward a weather target every frame, so a weather
/// change fades them smoothly, and both fade in when lit and fade out before freeing themselves.
/// Tagged "fx": never exported, never touched by Wear.
/// </summary>
public abstract partial class WorldEvent : Node3D
{
    /// <summary>Current strength 0..1 (eases toward <see cref="Target"/>).</summary>
    protected float K { get; private set; }
    protected float Time { get; private set; }
    private bool _dying;

    protected abstract float WeatherStrength(Weather w);
    protected abstract void Build();
    protected abstract void UpdateFx(float dt);

    private float Target => _dying ? 0f : WeatherStrength(WeatherFx.Current);

    public override void _Ready()
    {
        SetMeta("fx", true);
        Build();
    }

    /// <summary>Fade out, then free.</summary>
    public void End() => _dying = true;

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        Time += dt;
        K = Mathf.MoveToward(K, Target, dt * (_dying ? 1.6f : 0.7f));
        UpdateFx(dt);
        if (_dying && K <= 0.001f) QueueFree();
    }

    protected static StandardMaterial3D GlowMaterial(bool additive = true) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        BlendMode = additive ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix,
        VertexColorUseAsAlbedo = true,
    };
}
