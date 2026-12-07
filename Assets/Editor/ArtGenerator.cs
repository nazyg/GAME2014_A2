// ArtGenerator.cs
// GAME2014 Assignment 2 - editor script
// we made our own pixel art with code: every sprite is drawn here and saved as a png in Assets/Art
// characters are small text maps (one letter = one colour), the rest is drawn with rectangles and circles

using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class ArtGenerator
{
    public const string ArtDir = "Assets/Art";

    // our palette (one letter for each colour)
    private static readonly Dictionary<char, Color32> Palette = new Dictionary<char, Color32>
    {
        { '.', new Color32(0, 0, 0, 0) },
        { 'k', new Color32(26, 28, 44, 255) },     // outline
        { 'p', new Color32(93, 39, 93, 255) },     // purple
        { 'r', new Color32(177, 62, 83, 255) },    // red
        { 'R', new Color32(228, 59, 68, 255) },    // bright red
        { 'o', new Color32(239, 125, 87, 255) },   // orange
        { 'y', new Color32(255, 205, 117, 255) },  // yellow
        { 'l', new Color32(167, 240, 112, 255) },  // lime
        { 'g', new Color32(56, 183, 100, 255) },   // green
        { 't', new Color32(37, 113, 121, 255) },   // teal
        { 'n', new Color32(41, 54, 111, 255) },    // navy
        { 'b', new Color32(59, 93, 201, 255) },    // blue
        { 's', new Color32(65, 166, 246, 255) },   // sky
        { 'c', new Color32(115, 239, 247, 255) },  // cyan
        { 'w', new Color32(244, 244, 244, 255) },  // white
        { 'i', new Color32(148, 176, 194, 255) },  // light grey
        { 'd', new Color32(86, 108, 134, 255) },   // grey
        { 'D', new Color32(51, 60, 87, 255) },     // dark grey
        { 'B', new Color32(20, 18, 32, 255) },     // almost black
    };

    private static Color32 C(char c) { return Palette[c]; }

    private static Color32 A(char c, float alpha)
    {
        Color32 col = Palette[c];
        col.a = (byte)(alpha * 255);
        return col;
    }

    // small drawing canvas, (0,0) is the top left like in paint
    private class Pix
    {
        public readonly int W, H;
        private readonly Color32[] px;

        public Pix(int w, int h) { W = w; H = h; px = new Color32[w * h]; }

        public void Set(int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            px[(H - 1 - y) * W + x] = c;
        }

        public Color32 Get(int x, int y) { return px[(H - 1 - y) * W + x]; }

        public void Rect(int x, int y, int w, int h, Color32 c)
        {
            for (int j = y; j < y + h; j++)
                for (int i = x; i < x + w; i++) Set(i, j, c);
        }

        public void Box(int x, int y, int w, int h, Color32 fill, Color32 border)
        {
            Rect(x, y, w, h, border);
            Rect(x + 1, y + 1, w - 2, h - 2, fill);
        }

        public void Circle(float cx, float cy, float r, Color32 c)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    if (dx * dx + dy * dy <= r * r) Set(x, y, c);
                }
        }

        public void Ellipse(float cx, float cy, float rx, float ry, Color32 c)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) Set(x, y, c);
                }
        }

        public void Line(int x0, int y0, int x1, int y1, Color32 c)
        {
            int dx = Mathf.Abs(x1 - x0), dy = -Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx + dy;
            while (true)
            {
                Set(x0, y0, c);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }

        // draws a text map, one char = one pixel
        public void Map(string[] rows, int ox = 0, int oy = 0)
        {
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                {
                    char ch = rows[y][x];
                    if (ch == '.' || !Palette.ContainsKey(ch)) continue;
                    Set(ox + x, oy + y, Palette[ch]);
                }
        }

        // dark outline around everything that is not empty
        public void Outline(Color32 c)
        {
            var copy = (Color32[])px.Clone();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (copy[(H - 1 - y) * W + x].a > 0) continue;
                    bool near = false;
                    for (int j = -1; j <= 1 && !near; j++)
                        for (int i = -1; i <= 1 && !near; i++)
                        {
                            if (Mathf.Abs(i) + Mathf.Abs(j) != 1) continue;
                            int nx = x + i, ny = y + j;
                            if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
                            if (copy[(H - 1 - ny) * W + nx].a > 200) near = true;
                        }
                    if (near) Set(x, y, c);
                }
        }

        public void Save(string folder, string name)
        {
            string dir = ArtDir + "/" + folder;
            Directory.CreateDirectory(dir);
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(dir + "/" + name + ".png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }

    public static void GenerateAll()
    {
        Player();
        Enemies();
        Items();
        LevelPieces();
        Effects();
        Backgrounds();
        UI();
    }

    // ---------------- player (astronaut, 12x16, looks right) ----------------
    private static readonly string[] AstroTop =
    {
        "...kkkkk....",
        "..kwwwwwk...",
        ".kwwwwwwwk..",
        ".kwwkkkkkk..",
        ".kwkccccsk..",
        ".kwkcwcssk..",
        ".kwkkkkkkk..",
        "kkkwwwwwk...",
        "kdkwwRwwwk..",
        "kdkwwwwiwk..",
        "kdkwwwwiwk..",
        "kkkwwwwwk...",
    };

    private static readonly string[] AstroShootArms =
    {
        "kkkwwwwwk...",
        "kdkwwRwwwk..",
        "kdkwwwwiiiDD",
        "kdkwwwwkkkk.",
        "kkkwwwwwk...",
    };

    private static readonly string[][] AstroLegs =
    {
        new[] { "..kwwwwwk...", "..kwk.kwk...", "..kwk.kwk...", "..kkk.kkk..." },   // 0 idle
        new[] { "..kwwwwwk...", ".kwwk.kwk...", "kwwk...kwk..", "kkk.....kk.." },   // 1 run a
        new[] { "..kwwwwwk...", "..kwkkwk....", "..kwwwk.....", "..kkkk......" },   // 2 run b
        new[] { "..kwwwwwk...", "...kwkwwk...", "..kwk..kwwk.", "..kk....kkk." },   // 3 run c
        new[] { "..kwwwwwk...", "...kwwk.....", "...kwwk.....", "...kkkk....." },   // 4 run d
        new[] { "..kwwwwwk...", "..kwwkwwk...", "...kk.kk....", "............" },   // 5 jump
        new[] { "..kwwwwwk...", ".kwk...kwk..", "kwk.....kwk.", "kk.......kk." },   // 6 fall
    };

    private static void Astronaut(string name, int legs, bool shoot, bool glint, int bodyDrop)
    {
        var p = new Pix(12, 16);
        // body moves 1px down for the idle breathing frame
        p.Map(AstroTop, 0, bodyDrop);
        if (glint) p.Map(new[] { "....cccw.", }, 1, 5 + bodyDrop);
        if (shoot) p.Map(AstroShootArms, 0, 7 + bodyDrop);
        p.Map(AstroLegs[legs], 0, 12);
        p.Save("Player", name);
    }

    private static void Player()
    {
        Astronaut("player_idle_0", 0, false, false, 0);
        Astronaut("player_idle_1", 0, false, true, 0);
        Astronaut("player_run_0", 1, false, false, 0);
        Astronaut("player_run_1", 2, false, false, 0);
        Astronaut("player_run_2", 3, false, false, 0);
        Astronaut("player_run_3", 4, false, false, 0);
        Astronaut("player_jump", 5, false, false, 0);
        Astronaut("player_fall", 6, false, false, 0);
        Astronaut("player_shoot", 0, true, false, 0);

        // laser bolt
        var b = new Pix(8, 3);
        b.Rect(0, 1, 8, 1, C('c'));
        b.Rect(2, 0, 6, 3, A('c', 0.5f));
        b.Rect(3, 1, 5, 1, C('w'));
        b.Save("Player", "bullet_player");

        // shield bubble
        var s = new Pix(24, 24);
        s.Circle(12, 12, 11.5f, A('s', 0.55f));
        s.Circle(12, 12, 10.5f, A('s', 0.18f));
        s.Rect(6, 5, 3, 1, A('w', 0.8f));
        s.Rect(5, 6, 1, 3, A('w', 0.8f));
        s.Save("Player", "shield_bubble");
    }

    // ---------------- enemies ----------------
    private static void Enemies()
    {
        // security robot 14x14, looks right
        string[] robotTop =
        {
            ".....kkkk.....",
            "....kiiiik....",
            "...kiiiiiik...",
            "...kikkkkik...",
            "...kikkEEik...",
            "...kiiiiiik...",
            "....kkkkkk....",
            "..kkdddddddk..",
            ".kidddLLdddik.",
            ".kidddLLdddik.",
            "..kdddddddk...",
            "..kkkkkkkkk...",
        };
        string[] treadA = { ".kDkDkDkDkDk..", "..kkkkkkkkk..." };
        string[] treadB = { ".kkDkDkDkDkk..", "..kkkkkkkkk..." };

        RobotFrame("robot_walk_0", robotTop, treadA, 'R', 'g');
        RobotFrame("robot_walk_1", robotTop, treadB, 'R', 'g');
        RobotFrame("robot_alert_0", robotTop, treadA, 'y', 'R');
        RobotFrame("robot_alert_1", robotTop, treadA, 'R', 'o');

        // drone 14x10, looks right
        string[] drone =
        {
            "..............",
            "..k......k....",
            ".kkkkkkkkkkk..",
            "kddddddddddk..",
            "kdiiiiiikEEk..",
            "kdiiiiiikEEk..",
            "kddddddddddk..",
            ".kkkkkkkkkk...",
            "...k.....k....",
            "..kk.....kk...",
        };
        DroneFrame("drone_0", drone, "ccccc..ccccc..", 'R');
        DroneFrame("drone_1", drone, ".ccc....ccc...", 'R');
        DroneFrame("drone_alert_0", drone, "ccccc..ccccc..", 'y');
        DroneFrame("drone_alert_1", drone, ".ccc....ccc...", 'R');

        // turret base 12x12
        string[] turret =
        {
            "............",
            "............",
            "....kkkk....",
            "...kddddk...",
            "..kdiiiidk..",
            "..kdiEEidk..",
            "..kdiiiidk..",
            ".kkkkkkkkkk.",
            ".kDDDDDDDDk.",
            "kDdDdDdDdDDk",
            "kDDDDDDDDDDk",
            "kkkkkkkkkkkk",
        };
        TurretFrame("turret_0", turret, 'r');
        TurretFrame("turret_1", turret, 'R');
        TurretFrame("turret_alert_0", turret, 'y');
        TurretFrame("turret_alert_1", turret, 'R');

        var barrel = new Pix(10, 4);
        barrel.Map(new[] { "kkkkkkkkk.", "kiiiiiiidk", "kddddddddk", "kkkkkkkkk." });
        barrel.Save("Enemies", "turret_barrel");

        // enemy bullet
        var eb = new Pix(5, 5);
        eb.Circle(2.5f, 2.5f, 2.5f, C('R'));
        eb.Circle(2.5f, 2.5f, 1.3f, C('y'));
        eb.Save("Enemies", "bullet_enemy");
    }

    private static string[] Recolor(string[] rows, char from, char to)
    {
        var result = new string[rows.Length];
        for (int i = 0; i < rows.Length; i++) result[i] = rows[i].Replace(from, to);
        return result;
    }

    private static void RobotFrame(string name, string[] top, string[] tread, char eye, char light)
    {
        var p = new Pix(14, 14);
        p.Map(Recolor(Recolor(top, 'E', eye), 'L', light));
        p.Map(tread, 0, 12);
        p.Save("Enemies", name);
    }

    private static void DroneFrame(string name, string[] body, string props, char eye)
    {
        var p = new Pix(14, 10);
        p.Map(Recolor(body, 'E', eye));
        p.Map(new[] { props });
        p.Save("Enemies", name);
    }

    private static void TurretFrame(string name, string[] rows, char eye)
    {
        var p = new Pix(12, 12);
        p.Map(Recolor(rows, 'E', eye));
        p.Save("Enemies", name);
    }

    // ---------------- pickups and crate ----------------
    private static void Items()
    {
        // data chip spinning: draw it narrower each frame
        float[] widths = { 4.5f, 3f, 1.2f, 3f };
        for (int f = 0; f < 4; f++)
        {
            var p = new Pix(10, 10);
            p.Ellipse(5, 5, widths[f] + 0.5f, 5f, C('k'));
            p.Ellipse(5, 5, widths[f] - 0.5f, 4f, C('y'));
            if (widths[f] > 2f)
            {
                p.Ellipse(5, 5, widths[f] - 2f, 2.5f, C('o'));
                p.Rect(4, 3, 2, 4, C('y'));
            }
            p.Save("Items", "chip_" + f);
        }

        var health = new Pix(10, 10);
        health.Map(new[]
        {
            ".kkkkkkkk.",
            "kwwwwwwwwk",
            "kwwwRRwwwk",
            "kwwwRRwwwk",
            "kwRRRRRRwk",
            "kwRRRRRRwk",
            "kwwwRRwwwk",
            "kwwwRRwwwk",
            "kiiiiiiiik",
            ".kkkkkkkk.",
        });
        health.Save("Items", "pickup_health");

        var shield = new Pix(10, 10);
        shield.Circle(5, 5, 5, C('k'));
        shield.Circle(5, 5, 4, C('b'));
        shield.Circle(5, 5, 2.8f, C('s'));
        shield.Rect(3, 2, 2, 1, C('w'));
        shield.Rect(2, 3, 1, 2, C('w'));
        shield.Save("Items", "pickup_shield");

        var triple = new Pix(10, 10);
        triple.Map(new[]
        {
            ".kkkkkkkk.",
            "knnnnnnnnk",
            "knnnnnccnk",
            "knnnnccnnk",
            "knccccccck",
            "knnnnccnnk",
            "knnnnnccnk",
            "knnnnnnnnk",
            "koooooooook",
            ".kkkkkkkk.",
        });
        triple.Save("Items", "pickup_triple");

        var rapid = new Pix(10, 10);
        rapid.Map(new[]
        {
            ".kkkkkkkk.",
            "knnnnyynnk",
            "knnnyynnnk",
            "knnyynnnnk",
            "knyyyyyynk",
            "knnnnyynnk",
            "knnnyynnnk",
            "knnyynnnnk",
            "kyyyyyyyyk",
            ".kkkkkkkk.",
        });
        rapid.Save("Items", "pickup_rapid");

        // supply crate 16x16
        var crate = new Pix(16, 16);
        crate.Box(0, 0, 16, 16, C('d'), C('k'));
        crate.Rect(1, 1, 14, 2, C('i'));
        crate.Rect(2, 4, 12, 10, C('D'));
        crate.Line(2, 4, 13, 13, C('y'));
        crate.Line(13, 4, 2, 13, C('y'));
        crate.Line(3, 4, 13, 12, C('o'));
        crate.Line(12, 4, 2, 12, C('o'));
        crate.Rect(1, 14, 14, 1, C('D'));
        crate.Save("Items", "crate");
    }

    // ---------------- tiles, platforms, hazards ----------------
    private static void LevelPieces()
    {
        // ground tiles for each level: top tile + fill tile
        GroundTiles("hangar", 'd', 'D', 'i', 'k');
        GroundTiles("reactor", 'p', 'r', 'o', 'k');
        GroundTiles("hull", 'n', 'B', 's', 'k');

        // moving platform: grey with hazard stripes and a blue light
        var mov = new Pix(48, 8);
        mov.Box(0, 0, 48, 8, C('d'), C('k'));
        mov.Rect(1, 1, 46, 1, C('i'));
        for (int x = 1; x < 9; x++) mov.Rect(x, 2, 1, 5, ((x / 2) % 2 == 0) ? C('y') : C('k'));
        for (int x = 39; x < 47; x++) mov.Rect(x, 2, 1, 5, ((x / 2) % 2 == 0) ? C('y') : C('k'));
        mov.Rect(20, 3, 8, 3, C('n'));
        mov.Rect(21, 4, 6, 1, C('c'));
        mov.Save("Level", "plat_moving");

        // collapsing platform: rusty with cracks
        var col = new Pix(48, 8);
        col.Box(0, 0, 48, 8, C('r'), C('k'));
        col.Rect(1, 1, 46, 1, C('o'));
        col.Line(8, 1, 11, 6, C('k'));
        col.Line(11, 6, 14, 3, C('k'));
        col.Line(25, 1, 23, 6, C('k'));
        col.Line(34, 2, 38, 6, C('k'));
        col.Line(38, 6, 41, 4, C('k'));
        for (int x = 4; x < 48; x += 9) col.Set(x, 5, C('p'));
        col.Save("Level", "plat_collapsing");

        // floating anti gravity platform (2 frames, glow pulses)
        for (int f = 0; f < 2; f++)
        {
            var fl = new Pix(48, 12);
            fl.Box(0, 0, 48, 8, C('p'), C('k'));
            fl.Rect(1, 1, 46, 1, C('i'));
            fl.Rect(6, 3, 36, 2, C('t'));
            fl.Rect(8, 3, 32, 1, C('c'));
            // glow under it
            float a = f == 0 ? 0.55f : 0.3f;
            fl.Rect(6, 8, 36, 1, A('c', a));
            fl.Rect(10, 9, 28, 1, A('c', a * 0.7f));
            fl.Rect(14, 10, 20, 1, A('c', a * 0.4f));
            fl.Save("Level", "plat_floating_" + f);
        }

        // flip platform: safe blue top, spikes are a separate child
        var flip = new Pix(48, 8);
        flip.Box(0, 0, 48, 8, C('b'), C('k'));
        flip.Rect(1, 1, 46, 1, C('s'));
        flip.Rect(1, 6, 46, 1, C('n'));
        for (int x = 4; x < 46; x += 8) flip.Rect(x, 3, 3, 2, C('c'));
        flip.Save("Level", "plat_flip");

        // exploding platform: dark with red lights (2 frames)
        for (int f = 0; f < 2; f++)
        {
            var ex = new Pix(48, 8);
            ex.Box(0, 0, 48, 8, C('D'), C('k'));
            ex.Rect(1, 1, 46, 1, C('d'));
            char light = f == 0 ? 'r' : 'y';
            for (int x = 5; x < 46; x += 10) ex.Rect(x, 3, 4, 3, C(light));
            ex.Save("Level", "plat_exploding_" + f);
        }

        // bounce pad 16x8 (closed and open spring)
        var pad0 = new Pix(16, 8);
        pad0.Box(0, 3, 16, 5, C('D'), C('k'));
        pad0.Box(1, 1, 14, 3, C('g'), C('k'));
        pad0.Rect(2, 1, 12, 1, C('l'));
        pad0.Save("Level", "bounce_0");
        var pad1 = new Pix(16, 8);
        pad1.Box(0, 5, 16, 3, C('D'), C('k'));
        pad1.Line(4, 2, 11, 5, C('i'));
        pad1.Line(11, 2, 4, 5, C('i'));
        pad1.Box(1, 0, 14, 3, C('g'), C('k'));
        pad1.Rect(2, 0, 12, 1, C('l'));
        pad1.Save("Level", "bounce_1");

        // spikes 16x8 (tiled)
        var sp = new Pix(16, 8);
        for (int s = 0; s < 2; s++)
        {
            int ox = s * 8;
            for (int y = 0; y < 8; y++)
            {
                int half = y / 2;
                sp.Rect(ox + 4 - half, y, half * 2, 1, C('i'));
            }
            sp.Line(ox + 4, 0, ox, 7, C('k'));
            sp.Line(ox + 3, 0, ox + 7, 7, C('k'));
            sp.Set(ox + 3, 1, C('w'));
        }
        sp.Rect(0, 7, 16, 1, C('D'));
        sp.Outline(C('k'));
        sp.Save("Level", "spikes");

        // laser emitter and beam
        var em = new Pix(12, 6);
        em.Box(0, 0, 12, 6, C('d'), C('k'));
        em.Rect(1, 1, 10, 1, C('i'));
        em.Rect(4, 3, 4, 3, C('R'));
        em.Save("Level", "laser_emitter");
        for (int f = 0; f < 2; f++)
        {
            var beam = new Pix(6, 16);
            beam.Rect(0, 0, 6, 16, A('R', 0.35f));
            beam.Rect(1, 0, 4, 16, C('R'));
            beam.Rect(2, 0, 2, 16, f == 0 ? C('w') : C('y'));
            for (int y = f * 2; y < 16; y += 5) beam.Set(f == 0 ? 1 : 4, y, C('w'));
            beam.Save("Level", "laser_beam_" + f);
        }

        // electric floor: base strip and two arc frames (tiled)
        var eBase = new Pix(16, 4);
        eBase.Box(0, 0, 16, 4, C('D'), C('k'));
        eBase.Rect(2, 1, 3, 2, C('y'));
        eBase.Rect(10, 1, 3, 2, C('y'));
        eBase.Save("Level", "electric_base");
        for (int f = 0; f < 2; f++)
        {
            var arc = new Pix(16, 8);
            int[] ys = f == 0 ? new[] { 6, 2, 5, 1, 6, 3, 7, 2 } : new[] { 2, 6, 1, 5, 3, 7, 2, 6 };
            for (int i = 0; i < 7; i++)
            {
                arc.Line(i * 2 + 1, ys[i], i * 2 + 3, ys[i + 1], C('c'));
            }
            for (int i = 0; i < 7; i += 2) arc.Set(i * 2 + 1, ys[i], C('w'));
            arc.Save("Level", "electric_arc_" + f);
        }

        // checkpoint beacon 8x24: off, on a, on b
        string[] lights = { "d", "l", "g" };
        for (int f = 0; f < 3; f++)
        {
            var cp = new Pix(8, 24);
            cp.Box(2, 6, 4, 16, C('d'), C('k'));
            cp.Rect(3, 7, 1, 14, C('i'));
            cp.Box(0, 21, 8, 3, C('D'), C('k'));
            char lc = lights[f][0];
            cp.Circle(4, 3.5f, 3.5f, C('k'));
            cp.Circle(4, 3.5f, 2.5f, C(lc));
            if (f > 0) cp.Set(3, 2, C('w'));
            cp.Save("Level", "checkpoint_" + f);
        }

        // escape pod 32x32 (2 frames, light blinks)
        for (int f = 0; f < 2; f++)
        {
            var pod = new Pix(32, 32);
            pod.Ellipse(16, 16, 13, 15.5f, C('k'));
            pod.Ellipse(16, 16, 12, 14.5f, C('i'));
            pod.Ellipse(16, 17, 10, 12.5f, C('d'));
            pod.Circle(16, 12, 6, C('k'));
            pod.Circle(16, 12, 5, C('t'));
            pod.Circle(16, 12, 3.5f, C('c'));
            pod.Rect(14, 9, 2, 2, C('w'));
            pod.Rect(8, 22, 16, 2, C('y'));
            pod.Rect(10, 22, 2, 2, C('k'));
            pod.Rect(15, 22, 2, 2, C('k'));
            pod.Rect(20, 22, 2, 2, C('k'));
            pod.Rect(6, 29, 20, 3, C('D'));
            pod.Circle(16, 2.5f, 2.5f, f == 0 ? C('l') : C('g'));
            pod.Save("Level", "exit_pod_" + f);
        }
    }

    private static void GroundTiles(string name, char baseC, char dark, char light, char line)
    {
        // top tile has a bright edge
        var top = new Pix(16, 16);
        top.Rect(0, 0, 16, 16, C(baseC));
        top.Rect(0, 0, 16, 2, C(light));
        top.Rect(0, 2, 16, 1, C(line));
        top.Rect(0, 15, 16, 1, C(dark));
        top.Rect(15, 3, 1, 13, C(dark));
        top.Set(3, 6, C(light)); top.Set(12, 6, C(light));
        top.Set(3, 12, C(dark)); top.Set(12, 12, C(dark));
        top.Rect(6, 8, 4, 2, C(dark));
        top.Save("Level", "tile_" + name + "_top");

        // fill tile, darker plates
        var fill = new Pix(16, 16);
        fill.Rect(0, 0, 16, 16, C(dark));
        fill.Rect(1, 1, 14, 14, C(baseC));
        fill.Rect(1, 1, 14, 1, C(light));
        fill.Set(3, 3, C(dark)); fill.Set(12, 3, C(dark));
        fill.Set(3, 12, C(dark)); fill.Set(12, 12, C(dark));
        fill.Save("Level", "tile_" + name + "_fill");
    }

    // ---------------- effects ----------------
    private static void Effects()
    {
        // explosion 24x24, 6 frames
        for (int f = 0; f < 6; f++)
        {
            var p = new Pix(24, 24);
            float t = f / 5f;
            float r = 4f + t * 8f;
            if (f < 4)
            {
                p.Circle(12, 12, r, C(f < 2 ? 'o' : 'r'));
                p.Circle(12, 12, r * 0.7f, C('y'));
                p.Circle(12, 12, r * 0.35f * (1f - t), C('w'));
            }
            // smoke puffs at the end
            if (f >= 2)
            {
                var rng = new System.Random(f);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    float d = r * 0.8f;
                    p.Circle(12 + Mathf.Cos(a) * d, 12 + Mathf.Sin(a) * d, 2.5f + (float)rng.NextDouble() * 1.5f,
                        A('D', 1f - (f - 2) / 4f));
                }
            }
            p.Save("Effects", "explosion_" + f);
        }
    }

    // ---------------- backgrounds 320x180 ----------------
    private static void Backgrounds()
    {
        var rng = new System.Random(2014);

        // hangar: dark wall panels, pipes and warning lights
        var h = new Pix(320, 180);
        Gradient(h, new Color32(30, 36, 62, 255), new Color32(18, 20, 34, 255));
        for (int x = 0; x < 320; x += 40)
            for (int y = 10; y < 160; y += 50)
            {
                h.Rect(x + 2, y, 36, 46, new Color32(38, 46, 76, 255));
                h.Rect(x + 2, y, 36, 1, new Color32(56, 68, 104, 255));
                h.Rect(x + 4, y + 40, 6, 2, new Color32(26, 30, 50, 255));
            }
        h.Rect(0, 60, 320, 4, new Color32(60, 72, 100, 255));
        h.Rect(0, 64, 320, 1, new Color32(20, 22, 36, 255));
        h.Rect(0, 120, 320, 6, new Color32(52, 62, 90, 255));
        for (int x = 15; x < 320; x += 80) h.Rect(x, 56, 4, 3, C('y'));
        for (int x = 0; x < 320; x += 20) h.Rect(x, 166, 10, 14, new Color32(34, 30, 20, 255));
        for (int x = 10; x < 320; x += 20) h.Rect(x, 166, 10, 14, new Color32(70, 60, 30, 255));
        h.Save("Backgrounds", "bg_hangar");

        // reactor: red glow, big core in the middle, vertical pipes
        var r = new Pix(320, 180);
        Gradient(r, new Color32(30, 14, 30, 255), new Color32(80, 26, 40, 255));
        r.Circle(160, 95, 70, new Color32(110, 36, 50, 255));
        r.Circle(160, 95, 50, new Color32(160, 60, 60, 255));
        r.Circle(160, 95, 34, new Color32(220, 110, 80, 255));
        r.Circle(160, 95, 20, new Color32(255, 200, 120, 255));
        for (int x = 8; x < 320; x += 36)
        {
            if (Mathf.Abs(x - 160) < 80) continue;
            r.Rect(x, 0, 8, 180, new Color32(50, 24, 40, 255));
            r.Rect(x + 1, 0, 2, 180, new Color32(80, 40, 56, 255));
            for (int y = 20; y < 180; y += 40) r.Rect(x - 2, y, 12, 4, new Color32(40, 18, 30, 255));
        }
        r.Rect(0, 30, 320, 3, new Color32(60, 28, 44, 255));
        r.Save("Backgrounds", "bg_reactor");

        // space: stars and a planet
        var s = new Pix(320, 180);
        Gradient(s, new Color32(8, 8, 20, 255), new Color32(24, 20, 48, 255));
        for (int i = 0; i < 260; i++)
        {
            int x = rng.Next(320), y = rng.Next(180);
            int kind = rng.Next(10);
            Color32 c = kind < 6 ? new Color32(120, 130, 160, 255) : kind < 9 ? C('w') : C('c');
            s.Set(x, y, c);
            if (kind == 9) { s.Set(x + 1, y, A('c', 0.4f)); s.Set(x - 1, y, A('c', 0.4f)); s.Set(x, y + 1, A('c', 0.4f)); s.Set(x, y - 1, A('c', 0.4f)); }
        }
        s.Circle(250, 140, 46, new Color32(37, 113, 121, 255));
        s.Circle(244, 134, 40, new Color32(56, 150, 130, 255));
        s.Circle(236, 126, 18, new Color32(90, 180, 140, 255));
        s.Ellipse(250, 140, 70, 8, A('y', 0.35f));
        s.Circle(60, 40, 10, new Color32(93, 39, 93, 255));
        s.Circle(57, 37, 7, new Color32(130, 60, 120, 255));
        s.Save("Backgrounds", "bg_space");
    }

    private static void Gradient(Pix p, Color32 top, Color32 bottom)
    {
        for (int y = 0; y < p.H; y++)
        {
            // banded gradient so it looks pixel art
            float t = Mathf.Floor(y / (float)p.H * 8f) / 7f;
            p.Rect(0, y, p.W, 1, Color32.Lerp(top, bottom, t));
        }
    }

    // ---------------- ui ----------------
    private static void UI()
    {
        // button (9 slice)
        var btn = new Pix(16, 16);
        btn.Rect(1, 0, 14, 16, C('c'));
        btn.Rect(0, 1, 16, 14, C('c'));
        btn.Rect(1, 1, 14, 14, C('n'));
        btn.Rect(2, 2, 12, 2, C('b'));
        btn.Rect(1, 13, 14, 2, C('B'));
        btn.Save("UI", "ui_button");

        // panel (9 slice)
        var panel = new Pix(16, 16);
        panel.Rect(1, 0, 14, 16, C('d'));
        panel.Rect(0, 1, 16, 14, C('d'));
        panel.Rect(1, 1, 14, 14, A('B', 0.85f));
        panel.Rect(2, 2, 2, 2, C('d'));
        panel.Rect(12, 2, 2, 2, C('d'));
        panel.Rect(2, 12, 2, 2, C('d'));
        panel.Rect(12, 12, 2, 2, C('d'));
        panel.Save("UI", "ui_panel");

        // white pixel for bars and overlays
        var white = new Pix(4, 4);
        white.Rect(0, 0, 4, 4, C('w'));
        white.Save("UI", "ui_white");

        // joystick
        var jb = new Pix(64, 64);
        jb.Circle(32, 32, 32, A('i', 0.5f));
        jb.Circle(32, 32, 29, A('B', 0.35f));
        jb.Rect(30, 6, 4, 4, A('w', 0.6f));
        jb.Rect(30, 54, 4, 4, A('w', 0.6f));
        jb.Rect(6, 30, 4, 4, A('w', 0.6f));
        jb.Rect(54, 30, 4, 4, A('w', 0.6f));
        jb.Save("UI", "ui_joystick_bg");
        var jh = new Pix(32, 32);
        jh.Circle(16, 16, 16, A('k', 0.8f));
        jh.Circle(16, 16, 14, A('i', 0.9f));
        jh.Circle(14, 13, 8, A('w', 0.9f));
        jh.Save("UI", "ui_joystick_handle");

        // jump button: green circle with an up arrow
        var jump = new Pix(32, 32);
        jump.Circle(16, 16, 16, A('k', 0.7f));
        jump.Circle(16, 16, 14, A('g', 0.85f));
        for (int y = 0; y < 8; y++) jump.Rect(16 - y, 8 + y, y * 2, 1, C('w'));
        jump.Rect(13, 16, 6, 8, C('w'));
        jump.Save("UI", "ui_btn_jump");

        // fire button: red circle with a crosshair
        var fire = new Pix(32, 32);
        fire.Circle(16, 16, 16, A('k', 0.7f));
        fire.Circle(16, 16, 14, A('R', 0.85f));
        fire.Circle(16, 16, 8, C('w'));
        fire.Circle(16, 16, 6, A('R', 1f));
        fire.Rect(15, 5, 2, 22, C('w'));
        fire.Rect(5, 15, 22, 2, C('w'));
        fire.Circle(16, 16, 2, C('w'));
        fire.Save("UI", "ui_btn_fire");

        // pause icon
        var pause = new Pix(16, 16);
        pause.Rect(1, 0, 14, 16, C('c'));
        pause.Rect(0, 1, 16, 14, C('c'));
        pause.Rect(1, 1, 14, 14, C('n'));
        pause.Rect(4, 4, 3, 8, C('w'));
        pause.Rect(9, 4, 3, 8, C('w'));
        pause.Save("UI", "ui_btn_pause");

        // heart 8x8
        var heart = new Pix(9, 8);
        heart.Map(new[]
        {
            ".kk...kk.",
            "kRRk.kRRk",
            "kRwRkRRRk",
            "kRRRRRRRk",
            ".kRRRRRk.",
            "..kRRRk..",
            "...kRk...",
            "....k....",
        });
        heart.Save("UI", "icon_heart");

        // star 9x9 (cleared level / achievements)
        var star = new Pix(9, 9);
        star.Map(new[]
        {
            "....k....",
            "...kyk...",
            "kkkkyykkk",
            "kyyyyyyok",
            ".kyyyyok.",
            "..kyyyk..",
            ".kyykyyk.",
            ".kykkkyk.",
            ".kk...kk.",
        });
        star.Save("UI", "icon_star");

        // finger (instructions)
        var finger = new Pix(10, 12);
        finger.Map(new[]
        {
            "...kk.....",
            "..kwwk....",
            "..kwwk....",
            "..kwwkkk..",
            "..kwwkwwkk",
            "kkkwwkwwkwk",
            "kwkwwwwwwwk",
            "kwwwwwwwwwk",
            ".kwwwwwwwk.",
            ".kwwwwwwwk.",
            "..kwwwwwk..",
            "..kkkkkkk..",
        });
        finger.Save("UI", "icon_finger");
    }
}
