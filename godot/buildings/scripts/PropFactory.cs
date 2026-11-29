using Godot;
using static SecondCrownBuildings.Parts;

namespace SecondCrownBuildings;

/// <summary>
/// Small low-poly props that sit on tiles next to the buildings, built at the same scale
/// (a person is about 0.32 tall, a tile is 2 x 2):
///   Well            stone ring, roofed winch, swinging bucket; water ripples (faster in rain, frozen in snow)
///   MarketStall     counter with goods, striped awning with swaying flaps, crates and a basket
///   Campfire        stone ring, log teepee, cooking tripod, log seats; flickering flames, embers, smoke, light
///   BoundaryBanner  pointed stake on a rock cairn with a fluttering two-colour banner
/// Animations use the same Parts.Wave tags as the buildings, so Ambient drives them. Weather props
/// (snow, ice, puddles) use the same helpers too.
/// </summary>
public static class PropFactory
{
    public static readonly string[] Kinds = { "Well", "MarketStall", "Campfire", "BoundaryBanner" };

    public static Node3D Create(string kind) => kind switch
    {
        "Well" => Well(),
        "MarketStall" => MarketStall(),
        "Campfire" => Campfire(),
        "BoundaryBanner" => BoundaryBanner(),
        _ => null,
    };

    // ---------------------------------------------------------------- well

    private static Node3D Well()
    {
        var root = new Node3D { Name = "Well" };

        // Stone ring with a lighter lip; the water sits just inside the lip so it reads as recessed.
        Cyl(root, "Ring", 0.115f, 0.12f, 0.1f, new Vector3(0f, 0.05f, 0f), "stone", 10);
        for (int i = 0; i < 5; i++)
        {
            float a = i * Mathf.Tau / 5f + 0.3f;
            Box(root, $"Block{i}", new Vector3(0.05f, 0.025f, 0.012f), new Vector3(Mathf.Cos(a) * 0.118f, 0.03f + (i % 2) * 0.035f, Mathf.Sin(a) * 0.118f),
                "quarry_rock", new Vector3(0f, -Mathf.RadToDeg(a) + 90f, 0f));
        }
        Cyl(root, "Water", 0.09f, 0.09f, 0.004f, new Vector3(0f, 0.101f, 0f), "water", 10);
        Ring(root, "Lip", 0.088f, 0.128f, new Vector3(0f, 0.104f, 0f), "keep_tower", 12).Scale = new Vector3(1f, 0.5f, 1f);
        foreach (float phase in new[] { 0f, 0.5f })
        {
            var ripple = Wave(Group(root, $"Ripple{phase:0.0}", new Vector3(0f, 0.104f, 0f)), "ripple", 0f, 0.55f, phase);
            Ring(ripple, "Ring", 0.07f, 0.078f, Vector3.Zero, "ripple", 14).Scale = new Vector3(1f, 0.15f, 1f);
        }
        SnowDisc(root, "Ice", new Vector3(0f, 0.103f, 0f), 0.09f);

        // Posts, roof and winch.
        foreach (float x in new[] { -0.105f, 0.105f })
            Box(root, $"Post{(x < 0 ? "W" : "E")}", new Vector3(0.018f, 0.25f, 0.018f), new Vector3(x, 0.215f, 0f), "lumber_post");
        var roofSize = new Vector3(0.2f, 0.085f, 0.3f);
        var roof = Group(root, "RoofFrame", new Vector3(0f, 0.38f, 0f), new Vector3(0f, 90f, 0f));
        Prism(roof, "Roof", roofSize, Vector3.Zero, "farm_roof");
        SnowPrism(roof, "SnowRoof", roofSize);
        Cyl(root, "Axle", 0.009f, 0.009f, 0.23f, new Vector3(0f, 0.3f, 0f), "lumber_wood", 6, new Vector3(0f, 0f, 90f));
        Box(root, "Crank", new Vector3(0.008f, 0.04f, 0.008f), new Vector3(0.124f, 0.285f, 0f), "metal");
        Box(root, "CrankGrip", new Vector3(0.008f, 0.008f, 0.025f), new Vector3(0.128f, 0.265f, 0.012f), "lumber_post");

        // Bucket on a rope, swinging gently.
        var bucket = Wave(Group(root, "Bucket", new Vector3(0f, 0.3f, 0f)), "sway", 6f, 1.3f, 0.4f, Vector3.Right);
        Cyl(bucket, "Rope", 0.003f, 0.003f, 0.1f, new Vector3(0f, -0.05f, 0f), "quarry_rope", 4);
        Cyl(bucket, "Pail", 0.026f, 0.021f, 0.036f, new Vector3(0f, -0.115f, 0f), "lumber_wood", 8);
        Cyl(bucket, "Band", 0.0275f, 0.0275f, 0.006f, new Vector3(0f, -0.105f, 0f), "metal", 8);

        // A second bucket and a trough on the ground.
        Cyl(root, "SpareBucket", 0.024f, 0.02f, 0.034f, new Vector3(0.17f, 0.017f, 0.07f), "lumber_wood", 8);
        Box(root, "Trough", new Vector3(0.14f, 0.035f, 0.05f), new Vector3(-0.19f, 0.018f, 0.05f), "lumber_wood", new Vector3(0f, 20f, 0f));
        Box(root, "TroughWater", new Vector3(0.12f, 0.004f, 0.035f), new Vector3(-0.19f, 0.036f, 0.05f), "water", new Vector3(0f, 20f, 0f));

        Puddle(root, "PuddleWell", new Vector3(0.1f, 0f, 0.15f), 0.09f, 0.05f, -10f);
        return root;
    }

    // ---------------------------------------------------------------- market stall

    private static Node3D MarketStall()
    {
        var root = new Node3D { Name = "MarketStall" };

        foreach (var (x, z, h) in new[] { (-0.18f, -0.11f, 0.34f), (0.18f, -0.11f, 0.34f), (-0.18f, 0.12f, 0.28f), (0.18f, 0.12f, 0.28f) })
            Box(root, $"Post{x:0.00}{z:0.00}", new Vector3(0.016f, h, 0.016f), new Vector3(x, h / 2f, z), "lumber_post");

        // Counter with a plank front, goods on top.
        Box(root, "Counter", new Vector3(0.39f, 0.022f, 0.12f), new Vector3(0f, 0.12f, 0.07f), "lumber_wood");
        Box(root, "Front", new Vector3(0.38f, 0.1f, 0.012f), new Vector3(0f, 0.06f, 0.128f), "fence");
        Box(root, "FrontTrim", new Vector3(0.385f, 0.012f, 0.014f), new Vector3(0f, 0.1f, 0.13f), "farm_trim");
        for (int i = 0; i < 5; i++)
            Sphere(root, $"Apple{i}", 0.013f, new Vector3(-0.15f + (i % 3) * 0.024f, 0.144f + (i / 3) * 0.016f, 0.05f + (i % 2) * 0.02f), "flower");
        for (int i = 0; i < 3; i++)
            Sphere(root, $"Cabbage{i}", 0.019f, new Vector3(-0.04f + i * 0.035f, 0.148f, 0.07f), "crop");
        for (int i = 0; i < 2; i++)
            Lump(root, $"Loaf{i}", 0.022f, new Vector3(0.1f + i * 0.045f, 0.142f, 0.06f), new Vector3(1.4f, 0.6f, 0.8f), "wheat", 20f * i);
        Cyl(root, "ClothBolt", 0.014f, 0.014f, 0.08f, new Vector3(0.12f, 0.145f, 0.105f), "cloth_skirm", 6, new Vector3(0f, 0f, 90f));

        // Crates and sacks behind the counter, a basket in front.
        Box(root, "CrateA", new Vector3(0.08f, 0.07f, 0.08f), new Vector3(-0.11f, 0.035f, -0.06f), "lumber_wood", new Vector3(0f, 8f, 0f));
        Box(root, "CrateB", new Vector3(0.07f, 0.06f, 0.07f), new Vector3(-0.1f, 0.1f, -0.06f), "plank_new", new Vector3(0f, -12f, 0f));
        Lump(root, "Sack", 0.04f, new Vector3(0.1f, 0.035f, -0.05f), new Vector3(1f, 1.1f, 0.9f), "farm_silo");
        Cyl(root, "Basket", 0.035f, 0.028f, 0.04f, new Vector3(0.24f, 0.02f, 0.2f), "fence", 8);
        for (int i = 0; i < 3; i++)
            Sphere(root, $"BasketApple{i}", 0.012f, new Vector3(0.232f + i * 0.01f, 0.044f, 0.195f + (i % 2) * 0.012f), "flower");

        // Striped awning sloping down to the front, with swaying flaps along its front edge.
        var awningSize = new Vector3(0.46f, 0.012f, 0.32f);
        var awning = Group(root, "Awning", new Vector3(0f, 0.32f, 0.005f), new Vector3(11f, 0f, 0f));
        for (int i = 0; i < 4; i++)
            Box(awning, $"Stripe{i}", new Vector3(awningSize.X / 4f, awningSize.Y, awningSize.Z), new Vector3(-awningSize.X * 0.375f + i * awningSize.X / 4f, 0f, 0f),
                i % 2 == 0 ? "keep_banner" : "awning");
        SnowSlab(awning, "SnowAwning", new Vector3(0f, 0.006f, 0f), new Vector2(awningSize.X, awningSize.Z - 0.02f), 0.025f);
        for (int i = 0; i < 4; i++)
        {
            var flap = Wave(Group(awning, $"Flap{i}", new Vector3(-awningSize.X * 0.375f + i * awningSize.X / 4f, -0.004f, awningSize.Z / 2f)),
                "sway", 9f, 2.1f, i * 0.9f, Vector3.Right);
            Box(flap, "Cloth", new Vector3(awningSize.X / 4f - 0.004f, 0.045f, 0.006f), new Vector3(0f, -0.022f, 0f), i % 2 == 0 ? "awning" : "keep_banner");
        }

        // Hanging sign on the front-left post.
        var sign = Wave(Group(root, "Sign", new Vector3(-0.21f, 0.24f, 0.12f)), "sway", 5f, 1.6f, 1.2f, Vector3.Back);
        Box(sign, "Board", new Vector3(0.006f, 0.04f, 0.06f), new Vector3(-0.012f, -0.03f, 0f), "keep_gold");

        Puddle(root, "PuddleStall", new Vector3(-0.05f, 0f, 0.24f), 0.1f, 0.05f, 8f);
        return root;
    }

    // ---------------------------------------------------------------- campfire

    private static Node3D Campfire()
    {
        var root = new Node3D { Name = "Campfire" };

        Cyl(root, "Ash", 0.065f, 0.07f, 0.008f, new Vector3(0f, 0.004f, 0f), "ash", 9);
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.Tau / 8f;
            Lump(root, $"Stone{i}", 0.022f, new Vector3(Mathf.Cos(a) * 0.08f, 0.012f, Mathf.Sin(a) * 0.08f), new Vector3(1.1f, 0.75f, 1f), "stone", i * 37f);
        }
        // Log teepee leaning in over the fire.
        for (int i = 0; i < 3; i++)
        {
            var leg = Group(root, $"LogFrame{i}", Vector3.Zero, new Vector3(0f, i * 120f, 0f));
            Cyl(leg, "Log", 0.009f, 0.011f, 0.1f, new Vector3(0.025f, 0.035f, 0f), "log", 6, new Vector3(0f, 0f, 35f));
        }
        Lump(root, "Embers", 0.035f, new Vector3(0f, 0.012f, 0f), new Vector3(1f, 0.4f, 1f), "flame");

        // Mesh flames (flicker like the Keep torches); particles and the light live in CampfireFx.
        var flames = Wave(Group(root, "Flames", new Vector3(0f, 0.02f, 0f)), "flicker", 0.35f, 6.5f, 0.7f);
        Cyl(flames, "FlameTall", 0f, 0.028f, 0.09f, new Vector3(0f, 0.045f, 0f), "flame", 5);
        Cyl(flames, "FlameA", 0f, 0.02f, 0.055f, new Vector3(0.022f, 0.028f, 0.01f), "flame", 5, new Vector3(0f, 0f, -14f));
        Cyl(flames, "FlameB", 0f, 0.018f, 0.05f, new Vector3(-0.018f, 0.025f, -0.012f), "flame", 5, new Vector3(12f, 0f, 10f));
        root.AddChild(new CampfireFx { Name = "CampfireFx", Position = new Vector3(0f, 0.04f, 0f) });

        // Cooking tripod with a pot.
        for (int i = 0; i < 3; i++)
        {
            var leg = Group(root, $"Tripod{i}", Vector3.Zero, new Vector3(0f, i * 120f + 30f, 0f));
            Cyl(leg, "Leg", 0.004f, 0.004f, 0.22f, new Vector3(0.05f, 0.1f, 0f), "lumber_post", 4, new Vector3(0f, 0f, 14f));
        }
        Cyl(root, "PotChain", 0.002f, 0.002f, 0.05f, new Vector3(0f, 0.17f, 0f), "metal", 4);
        Cyl(root, "Pot", 0.028f, 0.022f, 0.035f, new Vector3(0f, 0.13f, 0f), "quarry_dark", 8);

        // Log seats and a little woodpile.
        foreach (var (x, z, yaw) in new[] { (-0.17f, 0.05f, 75f), (0.15f, 0.11f, -50f) })
        {
            var seat = Group(root, $"Seat{(x < 0 ? "W" : "E")}", new Vector3(x, 0f, z), new Vector3(0f, yaw, 0f));
            Cyl(seat, "Log", 0.022f, 0.022f, 0.15f, new Vector3(0f, 0.022f, 0f), "log", 7, new Vector3(0f, 0f, 90f));
            SnowSlab(seat, "Snow", new Vector3(0f, 0.04f, 0f), new Vector2(0.13f, 0.025f), 0.014f);
        }
        for (int i = 0; i < 3; i++)
            Cyl(root, $"Firewood{i}", 0.01f, 0.01f, 0.08f, new Vector3(0.02f + i * 0.021f, 0.01f + (i == 1 ? 0.017f : 0f), -0.16f), "log", 6, new Vector3(90f, 10f, 0f));
        return root;
    }

    // ---------------------------------------------------------------- boundary banner

    private static Node3D BoundaryBanner()
    {
        var root = new Node3D { Name = "BoundaryBanner" };

        // Small rock cairn holding the stake.
        Lump(root, "CairnA", 0.045f, new Vector3(0f, 0.02f, 0f), new Vector3(1.2f, 0.6f, 1.1f), "stone");
        Lump(root, "CairnB", 0.03f, new Vector3(0.03f, 0.045f, -0.01f), new Vector3(1f, 0.7f, 1f), "quarry_rock", 40f);
        Lump(root, "CairnC", 0.025f, new Vector3(-0.03f, 0.04f, 0.02f), new Vector3(1f, 0.7f, 1f), "stone", 75f);
        SnowDome(root, "SnowCairn", new Vector3(0f, 0.06f, 0f), 0.04f);

        Cyl(root, "Stake", 0.009f, 0.011f, 0.5f, new Vector3(0f, 0.25f, 0f), "lumber_post", 6);
        Cyl(root, "Point", 0f, 0.012f, 0.03f, new Vector3(0f, 0.515f, 0f), "metal", 6);
        Cyl(root, "Band", 0.013f, 0.013f, 0.012f, new Vector3(0f, 0.3f, 0f), "keep_gold", 6);

        // Three chained cloth segments that flutter like the Keep banner.
        Node3D seg = Group(root, "Flag", new Vector3(0.01f, 0.44f, 0f));
        for (int i = 0; i < 3; i++)
        {
            var next = Wave(Group(seg, $"FlagSeg{i}", new Vector3(i == 0 ? 0f : 0.055f, 0f, 0f)), "flutter", 13f + i * 6f, 5.8f, -i * 1.1f);
            Box(next, "Cloth", new Vector3(0.055f, 0.1f - i * 0.014f, 0.006f), new Vector3(0.0275f, 0f, 0f), i == 2 ? "keep_gold" : "keep_banner");
            seg = next;
        }
        return root;
    }
}
