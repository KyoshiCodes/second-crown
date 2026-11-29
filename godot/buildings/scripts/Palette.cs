using System.Collections.Generic;
using Godot;

namespace SecondCrownBuildings;

public enum Weather { Clear, Rain, Snow }

/// <summary>
/// Shared flat-colour materials. One material per key, reused by every part,
/// so a weather tint is one pass over this table (and glTF export stays small).
/// </summary>
public static class Palette
{
    private sealed record Entry(StandardMaterial3D Mat, Color Base, float BaseRoughness, bool CatchesSnow);

    private static readonly Dictionary<string, Entry> Entries = new();

    public static void Init()
    {
        if (Entries.Count > 0) return;

        // Ground
        Add("board", new Color(0.36f, 0.27f, 0.18f));
        Add("grass", new Color(0.42f, 0.62f, 0.30f), snow: true);
        Add("grass_alt", new Color(0.38f, 0.57f, 0.27f), snow: true);
        Add("dirt", new Color(0.55f, 0.42f, 0.28f));
        Add("soil", new Color(0.40f, 0.28f, 0.18f));
        Add("crop", new Color(0.35f, 0.58f, 0.22f), snow: true);
        Add("wheat", new Color(0.86f, 0.74f, 0.36f), snow: true);
        Add("leaf", new Color(0.24f, 0.48f, 0.24f), snow: true);
        Add("pine", new Color(0.16f, 0.36f, 0.24f), snow: true);
        Add("trunk", new Color(0.38f, 0.26f, 0.16f));

        // Buildings
        Add("barn_red", new Color(0.66f, 0.20f, 0.16f));
        Add("plaster", new Color(0.90f, 0.85f, 0.72f));
        Add("timber", new Color(0.34f, 0.22f, 0.14f));
        Add("wood", new Color(0.58f, 0.42f, 0.26f));
        Add("log", new Color(0.46f, 0.32f, 0.20f));
        Add("door", new Color(0.30f, 0.20f, 0.12f));
        Add("roof_dark", new Color(0.28f, 0.24f, 0.24f), snow: true);
        Add("roof_thatch", new Color(0.72f, 0.58f, 0.32f), snow: true);
        Add("slate", new Color(0.26f, 0.30f, 0.40f), snow: true);
        Add("stone", new Color(0.58f, 0.57f, 0.54f));
        Add("stone_light", new Color(0.72f, 0.70f, 0.66f));
        Add("stone_dark", new Color(0.40f, 0.39f, 0.38f));
        Add("metal", new Color(0.62f, 0.64f, 0.68f), roughness: 0.4f);
        Add("banner", new Color(0.18f, 0.30f, 0.62f));

        // Windows glow at night (emission energy is tweened by SkyController).
        Add("window", new Color(0.22f, 0.26f, 0.32f), roughness: 0.3f);
        var window = Get("window");
        window.EmissionEnabled = true;
        window.Emission = new Color(1.0f, 0.74f, 0.38f);
        window.EmissionEnergyMultiplier = 0f;
    }

    public static StandardMaterial3D Get(string key) => Entries[key].Mat;

    /// <summary>Tint every shared material for the given weather. Clear restores base colours.</summary>
    public static void ApplyWeather(Weather weather)
    {
        var snowWhite = new Color(0.94f, 0.96f, 1.0f);
        foreach (var e in Entries.Values)
        {
            Color c = e.Base;
            float rough = e.BaseRoughness;
            switch (weather)
            {
                case Weather.Rain:
                    c = c.Darkened(0.18f);       // wet surfaces read darker
                    rough = Mathf.Min(rough, 0.35f); // and a little shinier
                    break;
                case Weather.Snow:
                    c = c.Lerp(snowWhite, e.CatchesSnow ? 0.7f : 0.08f);
                    break;
            }
            e.Mat.AlbedoColor = c;
            e.Mat.Roughness = rough;
        }
    }

    private static void Add(string key, Color color, bool snow = false, float roughness = 0.9f)
    {
        var mat = new StandardMaterial3D
        {
            ResourceName = key,
            AlbedoColor = color,
            Roughness = roughness,
            Metallic = 0f,
        };
        Entries[key] = new Entry(mat, color, roughness, snow);
    }
}
