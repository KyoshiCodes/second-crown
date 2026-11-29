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
    private static readonly HashSet<string> LightTint = new()
    {
        "skin", "keep_gold", "keep_banner",
        "cloth_militia", "cloth_spear", "cloth_archer", "cloth_scout", "steel",
        "cloth_skirm", "cloth_knight", "barding", "horse_grey",
        "cloth_warden", "cloth_ranger", "cloth_cavalry", "cloth_lancer", "cloth_champion", "cloth_halberd",
        "cloth_stalker", "cloth_dune", "cloth_steppe", "cloth_reef", "salt", "plate", "horse_sand", "horse_black", "whitewash", "copper",
    };
    private static readonly HashSet<string> SkipTint = new()
    {
        "window", "flame", "march", "march_posted", "snow", "puddle",
    };

    public static void Init()
    {
        if (Entries.Count > 0) return;

        // Ground & scenery
        Add("board", new Color(0.28f, 0.21f, 0.15f));
        Add("grass", new Color(0.40f, 0.57f, 0.30f), snow: true);
        Add("grass_alt", new Color(0.35f, 0.52f, 0.27f), snow: true);
        Add("dirt", new Color(0.54f, 0.43f, 0.30f));
        Add("leaf", new Color(0.26f, 0.49f, 0.24f), snow: true);
        Add("pine", new Color(0.15f, 0.37f, 0.22f), snow: true);
        Add("trunk", new Color(0.36f, 0.25f, 0.16f));

        // Farm (earth tones)
        Add("farm_wall", new Color(0.66f, 0.38f, 0.24f));
        Add("farm_roof", new Color(0.36f, 0.24f, 0.17f), snow: true);
        Add("farm_silo", new Color(0.76f, 0.64f, 0.46f));
        Add("farm_door", new Color(0.30f, 0.19f, 0.12f));
        Add("soil", new Color(0.35f, 0.23f, 0.14f));
        Add("crop", new Color(0.45f, 0.54f, 0.22f), snow: true);
        Add("wheat", new Color(0.86f, 0.70f, 0.30f), snow: true);

        // Cottage (warm wood)
        Add("cottage_wall", new Color(0.82f, 0.67f, 0.48f));
        Add("cottage_timber", new Color(0.46f, 0.27f, 0.15f));
        Add("cottage_roof", new Color(0.76f, 0.52f, 0.24f), snow: true);
        Add("cottage_chimney", new Color(0.58f, 0.38f, 0.30f));
        Add("cottage_door", new Color(0.34f, 0.20f, 0.11f));

        // Lumber camp (green-brown)
        Add("lumber_roof", new Color(0.24f, 0.42f, 0.26f), snow: true);
        Add("lumber_post", new Color(0.28f, 0.21f, 0.14f));
        Add("lumber_wood", new Color(0.49f, 0.39f, 0.25f));
        Add("log", new Color(0.37f, 0.26f, 0.16f));
        Add("metal", new Color(0.68f, 0.71f, 0.75f), roughness: 0.45f);

        // Quarry (gray)
        Add("quarry_rock", new Color(0.47f, 0.50f, 0.53f));
        Add("quarry_dark", new Color(0.29f, 0.32f, 0.35f));
        Add("quarry_block", new Color(0.66f, 0.69f, 0.72f));
        Add("quarry_crane", new Color(0.42f, 0.40f, 0.38f));
        Add("quarry_rope", new Color(0.24f, 0.25f, 0.27f));

        // Keep (stone / gold)
        Add("keep_stone", new Color(0.64f, 0.62f, 0.56f));
        Add("keep_tower", new Color(0.77f, 0.74f, 0.67f));
        Add("keep_roof", new Color(0.26f, 0.27f, 0.32f), snow: true);
        Add("keep_gold", new Color(0.88f, 0.70f, 0.22f), roughness: 0.48f);
        Add("keep_gate", new Color(0.28f, 0.20f, 0.14f));

        Add("keep_banner", new Color(0.66f, 0.13f, 0.14f));
        Add("keep_slit", new Color(0.10f, 0.10f, 0.12f));
        Add("keep_yard", new Color(0.58f, 0.50f, 0.38f));

        // Detail props shared across buildings
        Add("stone", new Color(0.52f, 0.50f, 0.46f));
        Add("farm_trim", new Color(0.88f, 0.84f, 0.76f), snow: true);
        Add("fence", new Color(0.52f, 0.40f, 0.27f));
        Add("cottage_shutter", new Color(0.30f, 0.46f, 0.44f));
        Add("flower", new Color(0.82f, 0.28f, 0.34f));
        Add("sawdust", new Color(0.83f, 0.70f, 0.48f), snow: true);
        Add("water", new Color(0.24f, 0.44f, 0.58f), roughness: 0.12f);
        Add("ripple", new Color(0.82f, 0.93f, 1.0f), roughness: 0.15f);
        Add("awning", new Color(0.92f, 0.88f, 0.78f), snow: true);
        Add("ash", new Color(0.22f, 0.20f, 0.19f));

        // Wear props
        Add("moss", new Color(0.30f, 0.48f, 0.18f));
        Add("crack", new Color(0.14f, 0.12f, 0.10f));
        Add("plank_new", new Color(0.74f, 0.60f, 0.40f));
        Add("scorch", new Color(0.09f, 0.08f, 0.08f));
        Add("hole", new Color(0.05f, 0.04f, 0.04f));
        Add("rubble", new Color(0.46f, 0.43f, 0.39f), snow: true);
        Add("dirt_stain", new Color(0.30f, 0.23f, 0.15f));
        Add("fade_warm", new Color(0.72f, 0.58f, 0.44f));
        Add("fade_cool", new Color(0.55f, 0.57f, 0.53f));

        // Weather props (only visible in their weather)
        Add("snow", new Color(0.95f, 0.97f, 1.0f), snow: true, roughness: 0.85f);
        Add("puddle", new Color(0.22f, 0.30f, 0.40f), roughness: 0.03f);
        Get("puddle").Metallic = 0.45f;

        // Units
        Add("skin", new Color(0.85f, 0.66f, 0.50f));
        Add("cloth_militia", new Color(0.62f, 0.48f, 0.28f));
        Add("cloth_spear", new Color(0.24f, 0.36f, 0.62f));
        Add("cloth_archer", new Color(0.26f, 0.45f, 0.26f));
        Add("cloth_scout", new Color(0.66f, 0.18f, 0.18f));
        Add("trousers", new Color(0.30f, 0.24f, 0.19f));
        Add("leather", new Color(0.36f, 0.24f, 0.14f));
        Add("steel", new Color(0.72f, 0.74f, 0.78f), roughness: 0.4f);
        Add("shaft", new Color(0.55f, 0.42f, 0.26f));
        Add("horse", new Color(0.48f, 0.31f, 0.18f));
        Add("horse_mane", new Color(0.16f, 0.11f, 0.08f));
        Add("cloth_skirm", new Color(0.20f, 0.54f, 0.52f));
        Add("cloth_knight", new Color(0.88f, 0.86f, 0.80f));
        Add("barding", new Color(0.18f, 0.28f, 0.62f));
        Add("horse_grey", new Color(0.66f, 0.64f, 0.62f));
        Add("bandage", new Color(0.90f, 0.87f, 0.80f));

        // Units added with the 6x6 board
        Add("cloth_warden", new Color(0.30f, 0.34f, 0.42f));
        Add("cloth_ranger", new Color(0.18f, 0.34f, 0.22f));
        Add("cloth_cavalry", new Color(0.56f, 0.22f, 0.16f));
        Add("cloth_lancer", new Color(0.20f, 0.44f, 0.30f));
        Add("cloth_champion", new Color(0.42f, 0.14f, 0.38f));
        Add("cloth_halberd", new Color(0.86f, 0.68f, 0.20f));
        Add("cloth_stalker", new Color(0.40f, 0.31f, 0.19f));
        Add("cloth_dune", new Color(0.88f, 0.80f, 0.62f));
        Add("cloth_steppe", new Color(0.62f, 0.36f, 0.20f));
        Add("cloth_reef", new Color(0.20f, 0.42f, 0.58f));
        Add("salt", new Color(0.88f, 0.90f, 0.86f));
        Add("fur", new Color(0.44f, 0.33f, 0.22f), snow: true);
        Add("plate", new Color(0.52f, 0.55f, 0.60f), roughness: 0.38f);
        Add("horse_sand", new Color(0.80f, 0.64f, 0.38f));
        Add("horse_black", new Color(0.17f, 0.15f, 0.14f));

        // Buildings added with the 6x6 board
        Add("slate", new Color(0.30f, 0.33f, 0.40f), snow: true);
        Add("thatch", new Color(0.70f, 0.57f, 0.32f), snow: true);
        Add("whitewash", new Color(0.90f, 0.88f, 0.82f));
        Add("chapel_stone", new Color(0.72f, 0.68f, 0.60f));
        Add("copper", new Color(0.36f, 0.62f, 0.55f), snow: true, roughness: 0.5f);

        // Siege engine
        Add("siege_wood", new Color(0.44f, 0.32f, 0.20f));
        Add("siege_dark", new Color(0.27f, 0.19f, 0.12f));
        Add("siege_rope", new Color(0.62f, 0.54f, 0.38f));

        // March path markers (unshaded-looking: emission keeps them bright at night)
        Add("march", new Color(1.0f, 0.82f, 0.36f), roughness: 0.5f);
        var march = Get("march");
        march.EmissionEnabled = true;
        march.Emission = new Color(1.0f, 0.74f, 0.28f);
        march.EmissionEnergyMultiplier = 1.4f;
        Add("march_posted", new Color(0.55f, 0.92f, 0.50f), roughness: 0.5f);
        var posted = Get("march_posted");
        posted.EmissionEnabled = true;
        posted.Emission = new Color(0.45f, 0.95f, 0.45f);
        posted.EmissionEnergyMultiplier = 1.2f;

        // Torch flames always glow
        Add("flame", new Color(1.0f, 0.62f, 0.20f));
        var flame = Get("flame");
        flame.EmissionEnabled = true;
        flame.Emission = new Color(1.0f, 0.55f, 0.15f);
        flame.EmissionEnergyMultiplier = 2.2f;

        // Windows glow at night (emission energy is tweened by SkyController).
        Add("window", new Color(0.20f, 0.25f, 0.32f), roughness: 0.3f);
        var window = Get("window");
        window.EmissionEnabled = true;
        window.Emission = new Color(1.0f, 0.72f, 0.30f);
        window.EmissionEnergyMultiplier = 0f;
    }

    public static StandardMaterial3D Get(string key) => Entries[key].Mat;

    /// <summary>Tint every shared material for the given weather. Clear restores base colours.</summary>
    public static void ApplyWeather(Weather weather)
    {
        var rainTint = new Color(0.22f, 0.31f, 0.44f);
        var snowWhite = new Color(0.95f, 0.97f, 1.0f);
        var snowFrost = new Color(0.80f, 0.89f, 0.99f);
        foreach (var (key, e) in Entries)
        {
            Color c = e.Base;
            float rough = e.BaseRoughness;
            if (!SkipTint.Contains(key))
            {
                bool light = LightTint.Contains(key);
                switch (weather)
                {
                    case Weather.Rain:
                        c = light
                            ? c.Darkened(0.16f).Lerp(rainTint, 0.16f)
                            : c.Darkened(0.28f).Lerp(rainTint, 0.28f);
                        rough = Mathf.Min(rough, light ? 0.26f : 0.22f);
                        break;
                    case Weather.Snow:
                        // Roofs and ground frost cleanly while snow-cap meshes carry full buildup.
                        c = e.CatchesSnow ? c.Lerp(snowWhite, 0.68f) : c.Lerp(snowFrost, light ? 0.14f : 0.24f);
                        rough = Mathf.Min(rough, 0.76f);
                        break;
                }
            }
            e.Mat.AlbedoColor = c;
            e.Mat.Roughness = rough;
        }
    }

    private static void Add(string key, Color color, bool snow = false, float roughness = 0.92f)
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
