using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Moewenhappen.Alpha2;

// Original pixel art. Every visible pixel is drawn here; no borrowed game assets.
public static class PixelArt
{
    public static readonly Color Ink = new("#493c40"), Dark = new("#534638"), Cream = new("#fff0cb"), Paper = new("#f6ddb0"), Wood = new("#a8754d"), LightWood = new("#d7a76c"), Green = new("#668c59"), Mint = new("#a9c78f"), Peach = new("#d98b70"), Gold = new("#edbe65"), Water = new("#699da2"), Sky = new("#b0d3c1");
    private static readonly Dictionary<char, string[]> Glyphs = new();
    static PixelArt()
    {
        string[] map = [
            "A:01110/10001/10001/11111/10001/10001/10001", "B:11110/10001/10001/11110/10001/10001/11110", "C:01111/10000/10000/10000/10000/10000/01111",
            "D:11110/10001/10001/10001/10001/10001/11110", "E:11111/10000/10000/11110/10000/10000/11111", "F:11111/10000/10000/11110/10000/10000/10000",
            "G:01111/10000/10000/10111/10001/10001/01110", "H:10001/10001/10001/11111/10001/10001/10001", "I:01110/00100/00100/00100/00100/00100/01110",
            "J:00111/00010/00010/00010/10010/10010/01100", "K:10001/10010/10100/11000/10100/10010/10001", "L:10000/10000/10000/10000/10000/10000/11111",
            "M:10001/11011/10101/10101/10001/10001/10001", "N:10001/11001/11001/10101/10011/10011/10001", "O:01110/10001/10001/10001/10001/10001/01110",
            "P:11110/10001/10001/11110/10000/10000/10000", "Q:01110/10001/10001/10001/10101/10010/01101", "R:11110/10001/10001/11110/10100/10010/10001",
            "S:01111/10000/10000/01110/00001/00001/11110", "T:11111/00100/00100/00100/00100/00100/00100", "U:10001/10001/10001/10001/10001/10001/01110",
            "V:10001/10001/10001/10001/10001/01010/00100", "W:10001/10001/10001/10101/10101/10101/01010", "X:10001/10001/01010/00100/01010/10001/10001",
            "Y:10001/10001/01010/00100/00100/00100/00100", "Z:11111/00001/00010/00100/01000/10000/11111",
            "0:01110/10001/10011/10101/11001/10001/01110", "1:00100/01100/00100/00100/00100/00100/01110", "2:01110/10001/00001/00010/00100/01000/11111",
            "3:11110/00001/00001/01110/00001/00001/11110", "4:00010/00110/01010/10010/11111/00010/00010", "5:11111/10000/10000/11110/00001/00001/11110",
            "6:01110/10000/10000/11110/10001/10001/01110", "7:11111/00001/00010/00100/01000/01000/01000", "8:01110/10001/10001/01110/10001/10001/01110", "9:01110/10001/10001/01111/00001/00001/01110",
            ".:00000/00000/00000/00000/00000/00110/00110", ",:00000/00000/00000/00000/00110/00110/00100", "!:00100/00100/00100/00100/00100/00000/00100",
            "?:01110/10001/00001/00010/00100/00000/00100", "-:00000/00000/00000/11111/00000/00000/00000", "+:00000/00100/00100/11111/00100/00100/00000",
            "/:00001/00001/00010/00100/01000/10000/10000", ":00000/00100/00100/00000/00100/00100/00000", "%:11001/11010/00100/00100/01000/10110/00110",
            ">:10000/01000/00100/00010/00100/01000/10000", "<:00001/00010/00100/01000/00100/00010/00001", "(:00010/00100/01000/01000/01000/00100/00010", "):01000/00100/00010/00010/00010/00100/01000",
            "*:00100/10101/01110/11111/01110/10101/00100", "=:00000/00000/11111/00000/11111/00000/00000", "#:01010/11111/01010/01010/11111/01010/00000",
            "Ä:01010/00000/01110/10001/11111/10001/10001", "Ö:01010/00000/01110/10001/10001/10001/01110", "Ü:01010/00000/10001/10001/10001/10001/01110"
        ];
        foreach (string entry in map) { int colon = entry.IndexOf(':'); if (colon == 0) Glyphs[':'] = entry[1..].Split('/'); else Glyphs[entry[0]] = entry[(colon + 1)..].Split('/'); }
    }
    public static void R(CanvasItem c, float x, float y, float w, float h, Color color) => c.DrawRect(new Rect2(Mathf.Round(x), Mathf.Round(y), Mathf.Round(w), Mathf.Round(h)), color);
    public static void Box(CanvasItem c, Rect2 rect, Color fill, bool inset = false)
    {
        float x = rect.Position.X, y = rect.Position.Y, w = rect.Size.X, h = rect.Size.Y;
        R(c, x + 3, y + 5, w, h, new Color("#483c3d", .35f));
        R(c, x + 3, y, w - 6, h, Ink); R(c, x, y + 3, w, h - 6, Ink);
        R(c, x + 3, y + 3, w - 6, h - 6, fill);
        R(c, x + 4, y + 4, w - 8, 2, inset ? fill.Darkened(.2f) : fill.Lightened(.25f));
        R(c, x + 4, y + h - 6, w - 8, 2, fill.Darkened(.18f));
    }
    public static int TextWidth(string text, int scale = 1) => text.ToUpperInvariant().Replace("ß", "SS").Length * 6 * scale;
    public static void Text(CanvasItem c, string text, Vector2 at, Color color, int scale = 1, bool shadow = false)
    {
        text = text.ToUpperInvariant().Replace("ß", "SS").Replace('·', '-').Replace('→', '>').Replace('✓', '+').Replace('☆', '*').Replace('♥', '*');
        if (shadow) Text(c, text, at + Vector2.One * scale, Ink, scale);
        int i = 0;
        foreach (char letter in text)
        {
            if (Glyphs.TryGetValue(letter, out var rows))
                for (int y = 0; y < rows.Length; y++) for (int x = 0; x < rows[y].Length; x++) if (rows[y][x] == '1') R(c, at.X + (i * 6 + x) * scale, at.Y + y * scale, scale, scale, color);
            i++;
        }
    }
    public static void Wrapped(CanvasItem c, string text, Vector2 at, int width, Color color, int scale = 1, int spacing = 5)
    {
        int limit = width / (6 * scale); string line = ""; float y = at.Y;
        foreach (string word in text.Split(' '))
        {
            if (line.Length + word.Length + 1 > limit && line.Length > 0) { Text(c, line, new Vector2(at.X, y), color, scale); y += 7 * scale + spacing; line = ""; }
            line += (line.Length > 0 ? " " : "") + word;
        }
        Text(c, line, new Vector2(at.X, y), color, scale);
    }
    public static void Sprite(CanvasItem c, string kind, Vector2 position, int scale = 1, Color? tint = null)
    {
        var a = tint ?? LightWood;
        c.DrawSetTransform(position.Round(), 0, Vector2.One * scale);
        void r(int x, int y, int w, int h, Color col) => R(c, x, y, w, h, col);
        var white = Cream; var edge = Ink;
        if (kind is "cup" or "coffee" or "glass" or "mug")
        {
            r(7, 7, 18, 21, edge); r(9, 9, 14, 17, kind == "glass" ? Sky : a); r(10, 26, 12, 3, edge);
            r(6, 5, 20, 4, white); r(14, 12, 5, 7, white);
            if (kind == "cup") { r(19, 0, 2, 6, Peach); r(19, 0, 7, 2, Peach); }
            if (kind is "coffee" or "mug") { r(25, 10, 5, 12, edge); r(25, 13, 3, 6, white); r(11, 0, 2, 3, Mint); }
            if (kind == "glass") r(10, 17, 12, 7, Water);
        }
        else if (kind is "box" or "bag" or "picnic" or "tray")
        {
            r(3, 10, 26, 18, edge); r(5, 12, 22, 14, a); r(5, 6, 22, 7, edge); r(7, 8, 18, 3, a.Lightened(.2f));
            r(14, 7, 4, 11, Paper); r(8, 23, 6, 2, a.Darkened(.15f));
            if (kind == "bag") { r(10, 2, 12, 5, edge); r(12, 4, 8, 4, Cream); }
            if (kind == "picnic") { for (int x = 6; x < 26; x += 5) r(x, 12, 2, 14, Paper); r(5, 17, 22, 2, Paper); }
            if (kind == "tray") { r(5, 5, 22, 22, a); r(8, 8, 16, 16, a.Darkened(.2f)); }
        }
        else if (kind == "napkin")
        {
            r(3, 9, 26, 19, edge); r(5, 7, 24, 18, a); r(3, 5, 24, 18, edge); r(5, 7, 20, 14, white);
            for (int i = 0; i < 10; i++) r(5 + i * 2, 7 + i, 2, 1, a);
        }
        else if (kind is "sauce" or "milk" or "cola" or "orange" or "lemon")
        {
            r(8, 8, 18, 22, edge); r(10, 10, 14, 18, a); r(11, 4, 12, 6, edge); r(13, 1, 8, 5, a.Darkened(.25f));
            r(11, 15, 12, 8, white); r(15, 16, 5, 6, a);
            if (kind == "milk") { r(8, 8, 18, 4, white); r(11, 2, 12, 5, white); }
            else if (kind != "sauce") { r(25, 6, 5, 7, edge); r(25, 8, 3, 3, white); }
        }
        else if (kind.StartsWith("fries"))
        {
            for (int i = 0; i < 4; i++) { r(7 + i * 5, 2 + i % 2 * 3, 4, 14, Gold); r(7 + i * 5, 2 + i % 2 * 3, 1, 14, LightWood); }
            r(4, 11, 25, 17, edge); r(6, 13, 21, 13, a); r(8, 26, 17, 4, edge); r(10, 26, 13, 2, a); r(13, 17, 8, 7, white);
        }
        else if (kind.Contains("burger") || kind == "veggie")
        {
            r(7, 4, 18, 3, edge); r(4, 7, 24, 6, edge); r(6, 7, 20, 5, Gold); r(9, 5, 14, 4, Gold);
            r(7, 9, 2, 1, white); r(18, 7, 2, 1, white); r(23, 10, 2, 1, white);
            r(3, 14, 26, 3, Green); r(6, 17, 22, 3, Peach); r(4, 20, 25, 4, kind == "veggie" ? Green : kind == "fishburger" ? Paper : Dark);
            r(5, 25, 23, 4, Gold); r(7, 29, 19, 2, edge);
            if (kind == "cheeseburger") { r(4, 18, 25, 3, Gold); r(9, 21, 4, 3, Gold); }
        }
        else if (kind is "tomato" or "lettuce" or "onion" or "orangefruit")
        {
            r(8, 7, 17, 22, edge); r(4, 11, 25, 14, edge); r(7, 10, 19, 15, a); r(10, 8, 12, 19, a);
            r(11, 12, 3, 3, a.Lightened(.3f)); r(13, 4, 6, 6, Green); r(10, 6, 12, 3, Green);
            if (kind == "lettuce") { r(8, 17, 17, 2, Green); r(15, 9, 2, 19, Green); }
        }
        else if (kind is "carrot" or "cucumber" or "fish")
        {
            for (int i = 0; i < 6; i++) { r(5 + i * 3, 22 - i * 3, 7, kind == "carrot" ? 5 + i : 8, edge); r(6 + i * 3, 23 - i * 3, 5, kind == "carrot" ? 3 + i : 6, a); }
            if (kind == "carrot") { r(23, 0, 3, 9, Green); r(26, 3, 5, 3, Green); }
            if (kind == "fish") { r(2, 23, 6, 8, a); r(23, 8, 2, 2, edge); }
        }
        else if (kind == "cheese")
        {
            r(3, 15, 26, 13, edge); r(5, 15, 22, 11, Gold); r(7, 12, 20, 4, Gold); r(13, 8, 14, 5, Gold);
            r(7, 20, 3, 3, LightWood); r(17, 17, 4, 3, LightWood); r(22, 23, 3, 2, LightWood);
        }
        else if (kind == "eggs")
        {
            r(2, 17, 28, 11, a.Darkened(.25f)); r(4, 22, 24, 7, a);
            for (int i = 0; i < 3; i++) { r(5 + i * 8, 10, 6, 13, edge); r(6 + i * 8, 9, 4, 13, white); }
        }
        else if (kind == "plate")
        {
            r(5, 6, 23, 21, edge); r(2, 10, 29, 13, edge); r(7, 5, 19, 24, edge); r(5, 9, 23, 15, white); r(8, 7, 17, 20, white); r(9, 12, 15, 11, a);
        }
        else if (kind == "cake")
        {
            r(4, 13, 25, 16, edge); r(6, 16, 21, 11, Gold); r(6, 17, 21, 3, Peach); r(6, 22, 21, 2, Peach);
            r(4, 10, 25, 6, white); r(9, 7, 17, 4, white); r(17, 3, 6, 6, Peach); r(20, 1, 2, 4, Green);
        }
        else if (kind == "coin") { r(8, 4, 16, 24, Dark); r(4, 8, 24, 16, Dark); r(8, 6, 16, 20, Gold); r(6, 9, 20, 14, Gold); r(13, 10, 5, 12, LightWood); r(14, 10, 2, 10, Cream); }
        else if (kind == "gull")
        {
            r(3, 16, 23, 11, white); r(7, 12, 17, 15, white); r(20, 6, 9, 16, white); r(27, 12, 5, 4, Gold);
            r(24, 9, 2, 2, edge); r(6, 18, 12, 6, Sky); r(10, 27, 2, 4, Gold); r(21, 27, 2, 4, Gold); r(19, 3, 11, 4, Peach);
        }
        else if (kind == "plant")
        {
            r(13, 9, 3, 16, Green); r(4, 5, 12, 8, Green); r(16, 10, 12, 8, Green); r(7, 3, 8, 5, Mint); r(19, 9, 7, 5, Mint);
            r(8, 22, 17, 8, edge); r(10, 24, 13, 6, Peach); r(7, 20, 19, 4, LightWood);
        }
        else if (kind == "star") { r(14, 2, 4, 26, Gold); r(3, 11, 26, 7, Gold); r(8, 7, 17, 17, Gold); r(8, 23, 5, 6, Gold); r(20, 23, 5, 6, Gold); r(11, 12, 2, 2, white); }
        else if (kind == "heart") { r(3, 6, 10, 12, Peach); r(19, 6, 10, 12, Peach); r(7, 10, 18, 14, Peach); r(12, 23, 8, 5, Peach); r(14, 28, 4, 3, Peach); }
        else { r(7, 8, 19, 20, edge); r(9, 10, 15, 16, a); r(13, 14, 7, 8, white); }
        c.DrawSetTransform(Vector2.Zero);
    }
    public static void Person(CanvasItem c, Vector2 at, double animation, int outfit, bool walking, int facing = 0)
    {
        int step = walking ? (int)(animation * 9) % 4 : 0;
        Color shirt = new[] { Green, Peach, Water, new Color("#a287b3") }[Math.Clamp(outfit, 0, 3)];
        c.DrawSetTransform(at.Round());
        R(c, -14, 0, 28, 5, new Color("#54413b", .22f));
        R(c, -9, -14, 7, 17 + (step == 1 ? 2 : 0), Dark); R(c, 3, -14, 7, 17 + (step == 3 ? 2 : 0), Dark);
        R(c, -12, -29, 25, 20, Ink); R(c, -10, -28, 21, 17, shirt); R(c, -7, -24, 15, 15, Paper); R(c, -3, -18, 8, 5, LightWood);
        R(c, -16, -24 + (step == 1 ? -2 : 0), 6, 13, new Color("#e2a67b")); R(c, 12, -24 + (step == 3 ? -2 : 0), 6, 13, new Color("#e2a67b"));
        R(c, -11, -45, 24, 19, Ink); R(c, -9, -43, 20, 16, new Color("#e9b68b")); R(c, -11, -46, 24, 8, new Color("#825039"));
        R(c, -12, -47, 25, 6, shirt.Darkened(.1f)); R(c, -8, -51, 17, 6, shirt); R(c, facing == 1 ? -15 : 2, -43, 17, 3, shirt.Darkened(.2f));
        if (facing != 2) { R(c, -5, -35, 2, 3, Ink); R(c, 5, -35, 2, 3, Ink); R(c, 0, -30, 3, 1, Peach); }
        else R(c, -9, -39, 20, 10, new Color("#825039"));
        c.DrawSetTransform(Vector2.Zero);
    }
    public static void Cursor(CanvasItem c, Vector2 at, string kind, Color color)
    {
        if (kind is "star" or "leaf") { Sprite(c, kind == "star" ? "star" : "plant", at, 1, color); return; }
        c.DrawSetTransform(at.Round());
        if (kind == "fork")
        {
            for (int x = 0; x < 13; x += 5) { R(c, x, 0, 4, 12, Cream); R(c, x + 1, 1, 2, 10, color); }
            R(c, 0, 11, 14, 5, Cream); R(c, 5, 14, 5, 12, Cream); R(c, 6, 13, 3, 12, color);
        }
        else
        {
            for (int y = 0; y < 19; y++) R(c, 0, y, kind == "wing" ? Math.Max(3, 20 - y) : Math.Min(19, y + 2), 1, Cream);
            for (int y = 2; y < 16; y++) R(c, 2, y, kind == "wing" ? Math.Max(1, 15 - y) : Math.Min(14, y - 1), 1, color);
            R(c, 7, 15, 5, 10, Cream); R(c, 8, 16, 3, 8, color);
        }
        c.DrawSetTransform(Vector2.Zero);
    }
}
