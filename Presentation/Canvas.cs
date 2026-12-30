using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using FontStashSharp;

namespace VoidRelay;

internal sealed class Canvas : IDisposable
{
    public GameLanguage Language { get; set; } = GameLanguage.German;
    public readonly SpriteBatch Batch;
    private readonly Texture2D pixel, disc, halo, ring;
    private readonly FontSystem fontSystem;
    private readonly Dictionary<int, SpriteFontBase> readableFonts = [];
    private readonly Dictionary<string, TextureAtlas> sprites = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Texture2D> spriteFiles = new(StringComparer.OrdinalIgnoreCase);
    private readonly Texture2D floorTile;

    public Canvas(GraphicsDevice graphics)
    {
        Batch = new SpriteBatch(graphics);
        pixel = Make(graphics, 1, 1, (_, _) => Color.White);
        disc = Radial(graphics, radius => Math.Clamp((1 - radius) * 35, 0, 1));
        halo = Radial(graphics, radius => MathF.Pow(Math.Max(0, 1 - radius), 2.1f));
        ring = Radial(graphics, radius => Math.Clamp(1 - Math.Abs(radius - .89f) * 12, 0, 1));
        string fontPath = Path.Combine(AppContext.BaseDirectory, "Content", "Fonts", "Rajdhani-Medium.ttf");
        fontSystem = new FontSystem();
        fontSystem.AddFont(File.ReadAllBytes(fontPath));
        LoadSprites(graphics);
        sprites.Add("SoftPuffs", new TextureAtlas(MakeSoftPuffAtlas(graphics), 4, 2));
        sprites.Add("AcidPuddles", new TextureAtlas(MakeAcidPuddleAtlas(graphics), AcidPuddle.VariantCount, 1));
        WarmGameplayTextures(graphics);
        floorTile = LoadFloorTile(graphics);
    }

    public void Box(Rectangle rect, Color color) => Batch.Draw(pixel, rect, color);

    public void Frame(Rectangle rect, Color color, int width = 1)
    {
        Box(new Rectangle(rect.Left, rect.Top, rect.Width, width), color);
        Box(new Rectangle(rect.Left, rect.Bottom - width, rect.Width, width), color);
        Box(new Rectangle(rect.Left, rect.Top, width, rect.Height), color);
        Box(new Rectangle(rect.Right - width, rect.Top, width, rect.Height), color);
    }

    public void Line(Vector2 from, Vector2 to, float width, Color color)
    {
        var vector = to - from;
        Batch.Draw(pixel, from, null, color, Geometry.Angle(vector), new Vector2(0, .5f),
            new Vector2(vector.Length(), width), SpriteEffects.None, 0);
    }

    public void Rect(Vector2 center, Vector2 size, float rotation, Color color) =>
        Batch.Draw(pixel, center, null, color, rotation, new Vector2(.5f), size, SpriteEffects.None, 0);

    public void Disc(Vector2 center, float size, Color color) => Spot(disc, center, new Vector2(size), color);
    public void Oval(Vector2 center, Vector2 size, Color color) => Spot(disc, center, size, color);
    public void Halo(Vector2 center, float size, Color color, float strength = 1) =>
        Spot(halo, center, new Vector2(size), color * Math.Clamp(strength, 0, 1));
    public void Ring(Vector2 center, float size, Color color) => Spot(ring, center, new Vector2(size), color);

    public void Sprite(string name, int variant, Vector2 center, Vector2 size, float rotation, Color tint)
    {
        if (!sprites.TryGetValue(name, out var variants) || variants is null)
            return;
        int index = Math.Abs(variant % (variants.Columns * variants.Rows));
        int column = index % variants.Columns;
        int row = index / variants.Columns;
        int left = column * variants.Texture.Width / variants.Columns;
        int top = row * variants.Texture.Height / variants.Rows;
        int right = (column + 1) * variants.Texture.Width / variants.Columns;
        int bottom = (row + 1) * variants.Texture.Height / variants.Rows;
        var source = new Rectangle(left, top, right - left, bottom - top);
        var sourceSize = new Vector2(source.Width, source.Height);
        Batch.Draw(variants.Texture, center, source, tint, rotation, sourceSize * .5f,
            size / sourceSize, SpriteEffects.None, 0);
    }

    public void SpriteFromLeft(string name, int variant, Vector2 origin, Vector2 size, float rotation, Color tint)
    {
        if (!sprites.TryGetValue(name, out var atlas))
            return;
        int index = Math.Abs(variant % (atlas.Columns * atlas.Rows));
        int column = index % atlas.Columns;
        int row = index / atlas.Columns;
        int left = column * atlas.Texture.Width / atlas.Columns;
        int top = row * atlas.Texture.Height / atlas.Rows;
        int right = (column + 1) * atlas.Texture.Width / atlas.Columns;
        int bottom = (row + 1) * atlas.Texture.Height / atlas.Rows;
        var source = new Rectangle(left, top, right - left, bottom - top);
        var sourceSize = new Vector2(source.Width, source.Height);
        var pivot = new Vector2(source.Width * .1f, source.Height * .5f);
        Batch.Draw(atlas.Texture, origin, source, tint, rotation, pivot,
            size / sourceSize, SpriteEffects.None, 0);
    }

    public void SpriteFile(string relativePath, Vector2 center, Vector2 size, float rotation, Color tint)
    {
        if (!spriteFiles.TryGetValue(relativePath, out var texture))
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Content", "Sprites", relativePath);
            if (!File.Exists(path))
                return;
            texture = LoadSpriteFile(relativePath);
        }
        var sourceSize = new Vector2(texture.Width, texture.Height);
        Vector2 drawSize = relativePath.StartsWith("Marine/", StringComparison.OrdinalIgnoreCase)
            ? sourceSize * Math.Min(size.X / sourceSize.X, size.Y / sourceSize.Y) : size;
        Batch.Draw(texture, center, null, tint, rotation, sourceSize * .5f,
            drawSize / sourceSize, SpriteEffects.None, 0);
    }

    public void SpriteFileRegion(string relativePath, Rectangle source, Rectangle destination, Color tint)
    {
        if (!spriteFiles.TryGetValue(relativePath, out var texture))
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Content", "Sprites", relativePath);
            if (!File.Exists(path)) return;
            texture = LoadSpriteFile(relativePath);
        }
        Batch.Draw(texture, destination, source, tint);
    }

    public void TiledFloor(Rectangle area, int tileSize, Color tint)
    {
        int step = Math.Max(16, tileSize);
        int startX = area.Left - ((area.Left % step) + step) % step;
        int startY = area.Top - ((area.Top % step) + step) % step;
        for (int y = startY; y < area.Bottom; y += step)
        for (int x = startX; x < area.Right; x += step)
        {
            var destination = Rectangle.Intersect(new Rectangle(x, y, step, step), area);
            if (destination.Width <= 0 || destination.Height <= 0) continue;
            int sourceX = floorTile.Width * (destination.Left - x) / step;
            int sourceY = floorTile.Height * (destination.Top - y) / step;
            int sourceWidth = Math.Max(1, floorTile.Width * destination.Width / step);
            int sourceHeight = Math.Max(1, floorTile.Height * destination.Height / step);
            Batch.Draw(floorTile, destination, new Rectangle(sourceX, sourceY, sourceWidth, sourceHeight), tint);
        }
    }

    private static Texture2D LoadFloorTile(GraphicsDevice graphics)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Content", "Textures", "Floor", "deck-01.png");
        if (!File.Exists(path))
            return MakeSeamlessFloor(graphics);
        using var stream = File.OpenRead(path);
        return Texture2D.FromStream(graphics, stream);
    }

    private void WarmGameplayTextures(GraphicsDevice graphics)
    {
        string[] files =
        [
            "Marine/MarineTorso.png", "Marine/PulsePistol.png", "Marine/BurstSMG.png", "Marine/LaserMinigun.png", "Marine/Scattergun.png",
            "Marine/RailLance.png", "Marine/FlameProjector.png", "Marine/ArcCoil.png", "Marine/Starbreaker.png",
            "Marine/GrenadePistol.png",
            "Marine/SporeLauncher.png", "Projectiles/Pulse-01.png", "Projectiles/Burst-01.png",
            "Projectiles/Scatter-01.png", "Projectiles/Rail-01.png", "Projectiles/Flame-01.png",
            "Projectiles/Arc-01.png", "Projectiles/Rocket-01.png", "Projectiles/Spore-01.png",
            "Projectiles/Grenade-01.png"
        ];
        foreach (string file in files) LoadSpriteFile(file);

    }

    private Texture2D LoadSpriteFile(string relativePath)
    {
        if (spriteFiles.TryGetValue(relativePath, out var cached)) return cached;
        string path = Path.Combine(AppContext.BaseDirectory, "Content", "Sprites", relativePath);
        using var stream = File.OpenRead(path);
        var texture = Texture2D.FromStream(Batch.GraphicsDevice, stream);
        if (relativePath.StartsWith("Marine/", StringComparison.OrdinalIgnoreCase))
            texture = MakePickupCutout(texture);
        spriteFiles.Add(relativePath, texture);
        return texture;
    }
    private Texture2D MakePickupCutout(Texture2D source)
    {
        int width = source.Width, height = source.Height;
        int workingHeight = height > width * 1.2f ? (int)(height * .82f) : height;
        var pixels = new Color[width * height];
        source.GetData(pixels);
        bool Background(Color color) => color.A > 12 && Math.Min(color.R, Math.Min(color.G, color.B)) > 226 &&
            Math.Max(color.R, Math.Max(color.G, color.B)) - Math.Min(color.R, Math.Min(color.G, color.B)) < 27;
        var queue = new int[pixels.Length];
        int head = 0, tail = 0;
        void Enqueue(int index)
        {
            if (index < 0 || index / width >= workingHeight || pixels[index].A == 0 || !Background(pixels[index])) return;
            pixels[index] = Color.Transparent;
            queue[tail++] = index;
        }
        for (int x = 0; x < width; x++) { Enqueue(x); Enqueue((workingHeight - 1) * width + x); }
        for (int y = 1; y < workingHeight - 1; y++) { Enqueue(y * width); Enqueue(y * width + width - 1); }
        while (head < tail)
        {
            int index = queue[head++], x = index % width, y = index / width;
            for (int oy = -1; oy <= 1; oy++)
            for (int ox = -1; ox <= 1; ox++)
                if (ox != 0 || oy != 0) Enqueue((y + oy) * width + x + ox);
        }
        var seen = new bool[pixels.Length];
        var componentQueue = new int[pixels.Length];
        int bestCount = 0, left = width, top = height, right = 0, bottom = 0;
        for (int start = 0; start < width * workingHeight; start++)
        {
            if (seen[start] || pixels[start].A < 8) continue;
            int begin = 0, end = 0, minX = width, minY = height, maxX = 0, maxY = 0;
            seen[start] = true; componentQueue[end++] = start;
            while (begin < end)
            {
                int index = componentQueue[begin++], x = index % width, y = index / width;
                minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y);
                for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    int nx = x + ox, ny = y + oy;
                    if ((ox == 0 && oy == 0) || nx < 0 || ny < 0 || nx >= width || ny >= workingHeight) continue;
                    int next = ny * width + nx;
                    if (seen[next] || pixels[next].A < 8) continue;
                    seen[next] = true; componentQueue[end++] = next;
                }
            }
            if (end > bestCount) { bestCount = end; left = minX; top = minY; right = maxX; bottom = maxY; }
        }
        if (bestCount == 0) return source;
        const int padding = 5;
        left = Math.Max(0, left - padding); top = Math.Max(0, top - padding);
        right = Math.Min(width - 1, right + padding); bottom = Math.Min(workingHeight - 1, bottom + padding);
        int outWidth = right - left + 1, outHeight = bottom - top + 1;
        var cropped = new Color[outWidth * outHeight];
        for (int y = 0; y < outHeight; y++) Array.Copy(pixels, (top + y) * width + left, cropped, y * outWidth, outWidth);
        var result = new Texture2D(Batch.GraphicsDevice, outWidth, outHeight);
        result.SetData(cropped);
        source.Dispose();
        return result;
    }
    private void LoadSprites(GraphicsDevice graphics)
    {
        string folder = Path.Combine(AppContext.BaseDirectory, "Content", "Sprites", "ParticleAtlases");
        if (!Directory.Exists(folder))
            return;
        foreach (string type in new[] { "Smoke", "Flame", "FlamePuffs", "Sparks", "Glitter", "Explosion", "Muzzle" })
        {
            string path = Path.Combine(folder, $"{type}-Atlas.png");
            if (!File.Exists(path))
                continue;
            using var stream = File.OpenRead(path);
            sprites.Add(type, new TextureAtlas(Texture2D.FromStream(graphics, stream), 4, 2));
        }
    }

    public void Diamond(Vector2 center, float radius, Color color, float angle = MathHelper.PiOver4) =>
        Rect(center, new Vector2(radius * 1.414f), angle, color);

    public void Polygon(Vector2 center, float radius, int sides, float rotation, float width, Color color)
    {
        var prior = center + Geometry.Direction(rotation) * radius;
        for (int i = 1; i <= sides; i++)
        {
            var next = center + Geometry.Direction(rotation + i * MathHelper.TwoPi / sides) * radius;
            Line(prior, next, width, color);
            prior = next;
        }
    }

    public int TextWidth(string value, int scale) =>
        (int)MathF.Ceiling(TextFont(scale).MeasureString(GameText.Translate(value, Language)).X);

    public void Text(string value, int x, int y, int scale, Color color)
    {
        TextFont(scale).DrawText(Batch, GameText.Translate(value, Language), new Vector2(x, y), color);
    }

    private SpriteFontBase TextFont(int scale)
    {
        int size = Math.Max(1, scale) * 8 + 8;
        if (!readableFonts.TryGetValue(size, out var font))
            readableFonts.Add(size, font = fontSystem.GetFont(size));
        return font;
    }

    public void CenterText(string value, int x, int y, int scale, Color color) =>
        Text(value, x - TextWidth(value, scale) / 2, y, scale, color);

    private void Spot(Texture2D texture, Vector2 center, Vector2 size, Color color) =>
        Batch.Draw(texture, center, null, color, 0, new Vector2(texture.Width, texture.Height) * .5f,
            size / new Vector2(texture.Width, texture.Height), SpriteEffects.None, 0);

    private static Texture2D Radial(GraphicsDevice graphics, Func<float, float> opacity, bool premultiply = true)
    {
        const int size = 96;
        return Make(graphics, size, size, (x, y) =>
        {
            float radius = new Vector2(x - 47.5f, y - 47.5f).Length() / 47.5f;
            int value = (int)(opacity(radius) * 255);
            return premultiply ? new Color(value, value, value, value) : new Color(255, 255, 255, value);
        });
    }

    private static Texture2D MakeSeamlessFloor(GraphicsDevice graphics)
    {
        const int size = 128;
        return Make(graphics, size, size, (x, y) =>
        {
            float u = MathHelper.TwoPi * x / size, v = MathHelper.TwoPi * y / size;
            float grain = MathF.Sin(u * 5 + MathF.Cos(v * 3)) * 2.2f +
                MathF.Sin(v * 7 + MathF.Sin(u * 2)) * 1.7f + MathF.Cos((u + v) * 4) * 1.2f;
            int edgeX = Math.Min(x % 64, 64 - x % 64), edgeY = Math.Min(y % 64, 64 - y % 64);
            bool seam = edgeX <= 1 || edgeY <= 1;
            bool bolt = ((x % 64 is 6 or 57) && (y % 64 is 6 or 57));
            int light = (int)MathF.Round(grain);
            if (seam) return new Color(29, 45, 57);
            if (bolt) return new Color(137, 167, 179);
            return new Color((byte)Math.Clamp(69 + light, 0, 255), (byte)Math.Clamp(88 + light, 0, 255),
                (byte)Math.Clamp(103 + light, 0, 255));
        });
    }

    private static Texture2D MakeAcidPuddleAtlas(GraphicsDevice graphics)
    {
        const int cell = 224;
        return Make(graphics, cell * AcidPuddle.VariantCount, cell, (x, y) =>
        {
            int variant = x / cell;
            Vector2 at = new Vector2((x % cell + .5f) / cell, (y + .5f) / cell);
            at = (at * 2 - Vector2.One) * AcidPuddle.TextureExtent;
            float angle = Geometry.Angle(at);
            float edge = AcidPuddle.Edge(variant, angle);
            float depth = edge - at.Length();
            if (depth < -.007f)
                return Color.Transparent;

            float coverage = Math.Clamp((depth + .007f) / .014f, 0, 1);
            float thickness = Math.Clamp(depth * 8, 0, 1);
            // Bands follow the flow around the thicker parts of the spill.
            float flow = MathF.Sin(26 * at.X + 8 * MathF.Sin(5 * at.Y + variant)) *
                MathF.Cos(15 * at.Y - 3 * at.X);
            float grain = MathF.Sin(113 * at.X + 73 * at.Y) * MathF.Sin(89 * at.Y - 37 * at.X);
            float swirls = MathF.Pow(.5f + .5f * MathF.Sin(43 * depth + 2.4f * flow + 5 * at.Y), 8);
            float light = Math.Clamp(.36f + .22f * flow + .05f * grain + .20f * swirls, 0, 1);
            Color liquid = Color.Lerp(new Color(28, 62, 16), new Color(124, 191, 47), light);
            float rim = MathF.Exp(-MathF.Pow((depth - .017f) * 92, 2));
            float specular = rim * (.25f + .75f * MathF.Pow(.5f + .5f * MathF.Cos(angle - 1.8f), 3));
            liquid = Color.Lerp(liquid, new Color(195, 249, 115), specular * .72f);
            float opacity = coverage * (.43f + .42f * thickness + .13f * rim);
            return liquid * opacity;
        });
    }

    private static Texture2D MakeSoftPuffAtlas(GraphicsDevice graphics)
    {
        const int cell = 64, columns = 4, rows = 2;
        return Make(graphics, cell * columns, cell * rows, (x, y) =>
        {
            int column = x / cell, row = y / cell;
            int variant = row * columns + column;
            float localX = (x % cell + .5f - cell / 2f) / (cell / 2f);
            float localY = (y % cell + .5f - cell / 2f) / (cell / 2f);
            float radius = new Vector2(localX, localY).Length();
            float angle = MathF.Atan2(localY, localX);
            float edge = .8f + .035f * MathF.Sin(angle * 3 + variant * .73f) +
                .025f * MathF.Cos(angle * 5 - variant * .41f);
            float distance = radius / edge;
            float softEdge = Math.Clamp((1.08f - distance) * 4.8f, 0, 1);
            float cloud = .38f + .32f * MathF.Exp(-distance * distance * 3.4f) +
                .09f * MathF.Sin((localX * 8 + variant) * MathF.PI) * MathF.Sin((localY * 7 - variant) * MathF.PI);
            byte alpha = (byte)Math.Clamp((int)(softEdge * cloud * 158), 0, 158);
            return new Color(alpha, alpha, alpha, alpha);
        });
    }
    private static Texture2D Make(GraphicsDevice graphics, int width, int height, Func<int, int, Color> sample)
    {
        var data = new Color[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            data[x + y * width] = sample(x, y);
        var texture = new Texture2D(graphics, width, height);
        texture.SetData(data);
        return texture;
    }

    public void Dispose()
    {
        Batch.Dispose();
        pixel.Dispose();
        disc.Dispose();
        halo.Dispose();
        ring.Dispose();
        fontSystem.Dispose();
        foreach (var atlas in sprites.Values)
            atlas.Texture.Dispose();
        foreach (var texture in spriteFiles.Values)
            texture.Dispose();
        floorTile.Dispose();
    }

    private sealed record TextureAtlas(Texture2D Texture, int Columns, int Rows);
}
