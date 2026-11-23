using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace VoidRelay;

internal sealed class BlockbenchRenderer : IDisposable
{
    private const float CameraTilt = WeaponRig.CameraTilt;
    private static readonly float GroundDepthScale = 1 / MathF.Cos(CameraTilt);
    private static readonly Color[] Palette =
    [
        new(49, 66, 78), new(61, 150, 166), new(37, 65, 79), new(69, 126, 103),
        new(78, 226, 231), new(166, 123, 224), new(199, 180, 141), new(215, 112, 115)
    ];
    private static readonly Color[][] AlienPalettes =
    [
        [new(41, 58, 54), new(57, 112, 82), new(29, 54, 48), new(76, 151, 91),
         new(123, 255, 143), new(198, 237, 116), new(181, 173, 133), new(205, 112, 84)],
        [new(49, 44, 52), new(166, 94, 49), new(72, 47, 66), new(202, 128, 57),
         new(255, 215, 94), new(226, 86, 72), new(204, 180, 138), new(223, 136, 76)],
        [new(44, 42, 62), new(79, 65, 104), new(35, 36, 57), new(114, 83, 158),
         new(183, 135, 255), new(241, 102, 207), new(199, 180, 141), new(215, 112, 142)],
        [new(55, 62, 65), new(117, 89, 54), new(42, 48, 55), new(203, 132, 54),
         new(255, 195, 76), new(255, 225, 141), new(204, 185, 151), new(223, 97, 73)],
        [new(50, 43, 61), new(105, 61, 87), new(42, 37, 59), new(161, 69, 114),
         new(255, 84, 156), new(174, 99, 235), new(208, 185, 178), new(229, 76, 111)]
    ];

    private readonly GraphicsDevice graphics;
    private readonly BasicEffect effect;
    private readonly BasicEffect shadowEffect;
    private readonly RenderTarget2D shadowMask;
    private readonly ShadowBuffer shadowBuffer = new();
    private readonly Dictionary<string, ModelAsset> assets = new(StringComparer.OrdinalIgnoreCase);
    private readonly VertexPositionNormalColor[] propVertices;
    private readonly VertexPositionNormalColorTexture[] texturedPropVertices;
    private readonly Dictionary<string, Texture2D> propTextures = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, (float Metallic, float Roughness)> materialSettings = new(StringComparer.OrdinalIgnoreCase);
    private readonly int[] propIndices;

    public BlockbenchRenderer(GraphicsDevice graphics)
    {
        this.graphics = graphics;
        effect = new BasicEffect(graphics)
        {
            VertexColorEnabled = true,
            LightingEnabled = true,
            TextureEnabled = false,
            PreferPerPixelLighting = false,
            AmbientLightColor = new Vector3(.37f),
            DiffuseColor = new Vector3(.93f),
            SpecularColor = new Vector3(.56f),
            SpecularPower = 18
        };
        effect.DirectionalLight0.Enabled = true;
        effect.DirectionalLight0.Direction = Vector3.Normalize(new Vector3(-.48f, -1, .31f));
        effect.DirectionalLight0.DiffuseColor = new Vector3(.94f, .98f, 1);
        effect.DirectionalLight0.SpecularColor = new Vector3(.74f, .86f, 1);
        effect.DirectionalLight1.Enabled = true;
        effect.DirectionalLight1.Direction = Vector3.Normalize(new Vector3(.5f, -.36f, -.7f));
        effect.DirectionalLight1.DiffuseColor = new Vector3(.2f, .39f, .48f);
        shadowEffect = new BasicEffect(graphics)
        {
            VertexColorEnabled = true,
            LightingEnabled = false,
            World = Matrix.Identity,
            View = Matrix.Identity,
            Projection = Matrix.Identity
        };
        shadowMask = new RenderTarget2D(graphics, Camera.Width, Camera.Height, false,
            SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.DiscardContents);
        (propVertices, propIndices) = CreateUnitProp();
        texturedPropVertices = CreateTexturedUnitProp();
        LoadMaterialSettings();

        Load("Marine", "Marine_01.bbmodel");
        Load("Drone", "Alien_Drone_01.bbmodel");
        Load("Skitter", "Alien_Skitter_01.bbmodel");
        Load("Alien", "Alien_DorsalSpitter_01.bbmodel");
        Load("Sentinel", "Alien_Sentinel_01.bbmodel");
        Load("Warden", "Alien_Warden_01.bbmodel");
        foreach (var weapon in Enum.GetValues<WeaponKind>())
            Load($"Weapon_{weapon}", $"Weapon_{WeaponFile(weapon)}_01.bbmodel");
    }

    private void Load(string id, string fileName)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Content", "Models", fileName);
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;
        var drawParts = new List<MeshPart>();
        var bones = new Dictionary<string, BoneData>(StringComparer.OrdinalIgnoreCase);
        foreach (var group in root.GetProperty("groups").EnumerateArray())
        {
            string name = group.GetProperty("name").GetString()!;
            if (!IsBone(id, name))
                continue;
            var origin = group.GetProperty("origin").EnumerateArray().Select(value => value.GetSingle()).ToArray();
            bones[name] = new BoneData(new Vector3(origin[0], origin[1], origin[2]));
        }

        foreach (var element in root.GetProperty("elements").EnumerateArray())
        {
            string elementId = element.GetProperty("uuid").GetString()!;
            string bone = ParentBoneForElement(root, elementId, bones);
            var positions = new Dictionary<string, Vector3>();
            foreach (var entry in element.GetProperty("vertices").EnumerateObject())
            {
                var value = entry.Value.EnumerateArray().Select(number => number.GetSingle()).ToArray();
                positions.Add(entry.Name, new Vector3(value[0], value[1], value[2]));
            }

            var vertices = new List<VertexPositionNormalColor>();
            var indices = new List<int>();
            int colorIndex = element.TryGetProperty("color", out var tint) ? tint.GetInt32() % Palette.Length : 0;
            Color color = MaterialColor(id, colorIndex);
            foreach (var face in element.GetProperty("faces").EnumerateObject())
            {
                var polygon = face.Value.GetProperty("vertices").EnumerateArray()
                    .Select(name => positions[name.GetString()!]).ToArray();
                for (int triangle = 1; triangle < polygon.Length - 1; triangle++)
                {
                    Vector3 normal = Vector3.Normalize(Vector3.Cross(
                        polygon[triangle] - polygon[0], polygon[triangle + 1] - polygon[0]));
                    int first = vertices.Count;
                    vertices.Add(new VertexPositionNormalColor(polygon[0], normal, color));
                    vertices.Add(new VertexPositionNormalColor(polygon[triangle], normal, color));
                    vertices.Add(new VertexPositionNormalColor(polygon[triangle + 1], normal, color));
                    indices.Add(first);
                    indices.Add(first + 1);
                    indices.Add(first + 2);
                }
            }
            if (vertices.Count > 0)
                drawParts.Add(new MeshPart(bone, colorIndex, vertices.ToArray(), indices.ToArray()));
        }

        var locators = new Dictionary<string, Locator>(StringComparer.OrdinalIgnoreCase);
        foreach (var group in root.GetProperty("groups").EnumerateArray())
        {
            string name = group.GetProperty("name").GetString()!;
            if (!name.StartsWith("mount_", StringComparison.Ordinal) &&
                !name.StartsWith("muzzle_", StringComparison.Ordinal) &&
                !name.StartsWith("fx_", StringComparison.Ordinal) &&
                !name.Equals("hit_center", StringComparison.Ordinal))
                continue;
            string idValue = group.GetProperty("uuid").GetString()!;
            var position = group.GetProperty("origin").EnumerateArray().Select(value => value.GetSingle()).ToArray();
            var rotation = group.GetProperty("rotation").EnumerateArray().Select(value => value.GetSingle()).ToArray();
            var orient = Matrix.CreateFromYawPitchRoll(
                MathHelper.ToRadians(rotation[1]), MathHelper.ToRadians(rotation[0]), MathHelper.ToRadians(rotation[2]));
            string parentBone = ParentBone(root, idValue, bones);
            locators[name] = new Locator(orient * Matrix.CreateTranslation(position[0], position[1], position[2]), parentBone);
        }
        assets.Add(id, new ModelAsset(id, drawParts, locators, bones));
    }

    public void Draw(IReadOnlyList<Fighter> players, IReadOnlyList<Alien> aliens,
        Camera camera, float time, bool arena)
    {
        // The 3D projection fills the complete render target, so its center must match the 2D transform focus.
        var center = camera.ToWorld(Camera.ScreenCenter);
        float worldWidth = Camera.Width / camera.Zoom;
        float worldHeight = Camera.Height / camera.Zoom;
        const float cameraDistance = 2400;
        var target = new Vector3(center.X, 0, center.Y * GroundDepthScale);
        var eye = target + new Vector3(0,
            cameraDistance * MathF.Cos(CameraTilt), cameraDistance * MathF.Sin(CameraTilt));
        var up = new Vector3(0, MathF.Sin(CameraTilt), -MathF.Cos(CameraTilt));
        effect.View = Matrix.CreateLookAt(eye, target, up);
        effect.Projection = Matrix.CreateOrthographic(worldWidth, worldHeight, 1, 4800);
        graphics.DepthStencilState = DepthStencilState.Default;
        graphics.RasterizerState = RasterizerState.CullCounterClockwise;
        graphics.BlendState = BlendState.Opaque;

        foreach (var player in players)
        {
            float walk = player.Alive ? player.Walk : 0;
            Matrix pose = MarinePose(player, time, out Matrix fall);
            DrawAsset("Marine", pose, camera, walk, player.HitFlash, player.Recoil);
            string weapon = $"Weapon_{player.Weapon}";
        Matrix weaponPose = WeaponPose(player, fall, time);
            DrawAsset(weapon, weaponPose, camera, 0, player.HitFlash);
        }

        foreach (var alien in aliens)
        {
            string model = AlienModel(alien.Kind);
            float modelScale = AlienScale(alien.Kind);
            Matrix pose = AlienPose(alien, time);
            DrawAsset(model, pose, camera, AlienAnimationPhase(alien), alien.HitFlash,
                movement: alien.MoveBlend, attack: alien.AttackMotion, telegraph: alien.Telegraph);
        }
        graphics.DepthStencilState = DepthStencilState.None;
        graphics.RasterizerState = RasterizerState.CullCounterClockwise;
        effect.World = Matrix.Identity;
    }

    public void DrawGroundShadows(IReadOnlyList<Fighter> players, IReadOnlyList<Alien> aliens,
        Level level, Camera camera, float time, SpriteBatch batch)
    {
        shadowBuffer.Clear();
        var first = camera.ToWorld(Vector2.Zero) - new Vector2(180);
        var last = camera.ToWorld(new Vector2(Camera.Width, Camera.Height)) + new Vector2(180);
        foreach (var player in players)
        {
            if (!InView(player.Position, first, last))
                continue;
            Matrix marine = MarinePose(player, time, out Matrix fall);
            AddModelShadow("Marine", marine, player.Alive ? player.Walk : 0, camera, shadowBuffer, player.Recoil);
            AddModelShadow($"Weapon_{player.Weapon}", WeaponPose(player, fall, time), 0, camera, shadowBuffer);
        }
        foreach (var alien in aliens)
            if (InView(alien.Position, first, last))
                AddModelShadow(AlienModel(alien.Kind), AlienPose(alien, time),
                    AlienAnimationPhase(alien), camera, shadowBuffer, movement: alien.MoveBlend,
                    attack: alien.AttackMotion, telegraph: alien.Telegraph);
        foreach (var cube in level.Obstacles)
        {
            Rectangle bounds = cube.Bounds;
            if (bounds.Right < first.X || bounds.Left > last.X || bounds.Bottom < first.Y || bounds.Top > last.Y)
                continue;
            Matrix world = Matrix.CreateScale(bounds.Width, cube.Height, bounds.Height * GroundDepthScale) *
                Matrix.CreateTranslation(bounds.Center.X, cube.Height / 2, bounds.Center.Y * GroundDepthScale);
            AddShadowVertices(propVertices, propIndices, world, camera, shadowBuffer);
        }
        if (shadowBuffer.Count == 0)
            return;

        var previousTargets = graphics.GetRenderTargets();
        graphics.SetRenderTarget(shadowMask);
        graphics.Clear(Color.Transparent);
        graphics.DepthStencilState = DepthStencilState.None;
        graphics.RasterizerState = RasterizerState.CullNone;
        graphics.BlendState = BlendState.Opaque;
        foreach (var pass in shadowEffect.CurrentTechnique.Passes)
        {
            pass.Apply();
            graphics.DrawUserPrimitives(PrimitiveType.TriangleList, shadowBuffer.Vertices, 0, shadowBuffer.Count / 3);
        }
        graphics.SetRenderTargets(previousTargets);

        batch.Begin(blendState: BlendState.AlphaBlend, samplerState: SamplerState.LinearClamp);
        foreach (var (x, y) in new[] { (-2, 0), (2, 0), (0, -2), (0, 2) })
            batch.Draw(shadowMask, new Rectangle(x, y, Camera.Width, Camera.Height), new Color(0, 0, 0, 17));
        batch.Draw(shadowMask, Vector2.Zero, new Color(0, 0, 0, 42));
        batch.End();
    }

    private void AddModelShadow(string name, Matrix world, float phase, Camera camera,
        ShadowBuffer vertices, float recoil = 0, float movement = 1, float attack = 0, float telegraph = 0)
    {
        ModelAsset model = assets[name];
        foreach (var mesh in model.Parts)
            AddShadowVertices(mesh.Vertices, mesh.Indices,
                BoneMotion(model, mesh.Bone, phase, recoil, movement, attack, telegraph) * world, camera, vertices);
    }

    private static void AddShadowVertices(VertexPositionNormalColor[] source, int[] indices, Matrix world,
        Camera camera, ShadowBuffer output)
    {
        Vector3 lightRay = Vector3.Normalize(new Vector3(-.48f, -1f, .31f));
        for (int i = 0; i < indices.Length; i++)
        {
            Vector3 point = Vector3.Transform(source[indices[i]].Position, world);
            float distance = point.Y > 0 ? -point.Y / lightRay.Y : 0;
            point += lightRay * distance;
            var ground = new Vector2(point.X, point.Z * MathF.Cos(CameraTilt));
            Vector2 screen = Vector2.Transform(ground, camera.Transform);
            var clip = new Vector3(screen.X / Camera.Width * 2 - 1,
                1 - screen.Y / Camera.Height * 2, .5f);
            output.Add(new VertexPositionColor(clip, Color.White));
        }
    }

    private static bool InView(Vector2 position, Vector2 first, Vector2 last) =>
        position.X >= first.X && position.X <= last.X && position.Y >= first.Y && position.Y <= last.Y;

    private Matrix MarinePose(Fighter player, float time, out Matrix fall)
    {
        float revive = Math.Clamp(player.Revive / Session.ReviveTime, 0, 1);
        float fallAngle = player.Alive ? 0 : MathHelper.PiOver2 * (1 - revive);
        fall = Matrix.CreateRotationX(fallAngle);
        var actor = ModelTransform(player.Position, player.Aim);
        if (player.Alive)
            actor = Matrix.CreateTranslation(0, MathF.Sin(time * 2.4f + player.Slot) * .24f, 0) * actor;
        return fall * actor;
    }

    private Matrix WeaponPose(Fighter player, Matrix fall, float time)
    {
        string weapon = $"Weapon_{player.Weapon}";
        var hand = Anchor(weapon, "mount_hand", WeaponRig.WeaponHand);
        var weaponToHand = Matrix.CreateTranslation(-hand.M41, -hand.M42, -hand.M43);
        float kick = player.Alive ? player.Recoil * 1.2f : 0;
        float bob = player.Alive ? MathF.Sin(time * 2.4f + player.Slot) * .24f : 0;
        return weaponToHand * Anchor("Marine", "mount_weapon_primary", WeaponRig.MarinePrimaryHand,
                player.Walk, player.Recoil) * Matrix.CreateTranslation(0, 0, kick) * fall *
            Matrix.CreateTranslation(0, bob, 0) *
            ModelTransform(player.Position, player.Aim);
    }

    private Matrix AlienPose(Alien alien, float time)
    {
        var pose = ModelTransform(alien.Position, alien.Aim, AlienScale(alien.Kind));
        float breathing = 1 + MathF.Sin(time * 3.1f + alien.Position.X * .016f) * .012f;
        return Matrix.CreateScale(1, breathing, 1) * pose;
    }

    public void DrawLevel(Level level, Camera camera)
    {
        var first = camera.ToWorld(Vector2.Zero) - new Vector2(180);
        var last = camera.ToWorld(new Vector2(Camera.Width, Camera.Height)) + new Vector2(180);
        graphics.DepthStencilState = DepthStencilState.Default;
        graphics.RasterizerState = RasterizerState.CullNone;
        graphics.BlendState = BlendState.Opaque;
        foreach (var cube in level.Obstacles)
        {
            var bounds = cube.Bounds;
            if (bounds.Right >= first.X && bounds.Left <= last.X && bounds.Bottom >= first.Y && bounds.Top <= last.Y)
                DrawProp(bounds, cube.Height);
        }
        effect.World = Matrix.Identity;
        graphics.DepthStencilState = DepthStencilState.None;
    }

    private void LoadMaterialSettings()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Content", "Textures", "Shared", "materials.json");
        if (!File.Exists(path)) return;
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        if (!document.RootElement.TryGetProperty("materials", out var entries)) return;
        foreach (var entry in entries.EnumerateObject())
        {
            float Read(string name, float fallback) => entry.Value.TryGetProperty(name, out var value) && value.TryGetSingle(out float number)
                ? Math.Clamp(number, 0, 1) : fallback;
            materialSettings[entry.Name] = (Read("metallic", 0), Read("roughness", .8f));
        }
    }

    private (float Metallic, float Roughness) MaterialSettings(string textureName)
    {
        string family = textureName.Contains('-') ? textureName[..textureName.LastIndexOf('-')] : textureName;
        return materialSettings.TryGetValue(family, out var settings) ? settings : (0, .8f);
    }
    private void DrawProp(Rectangle bounds, float height)
    {
        string[] variants = height >= 28
            ? ["steel-01", "steel-02", "metal-01", "iron-01", "rust-01"]
            : ["concrete-01", "concrete-02", "concrete-03", "metal-02", "rust-02"];
        int stable = Math.Abs(unchecked(bounds.X * 73856093 ^ bounds.Y * 19349663 ^ bounds.Width * 83492791 ^ bounds.Height));
        string material = variants[stable % variants.Length];
        if (!propTextures.TryGetValue(material, out var texture))
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Content", "Textures", "Shared", material + ".png");
            using var stream = File.OpenRead(path);
            texture = Texture2D.FromStream(graphics, stream);
            propTextures.Add(material, texture);
        }
        effect.World = Matrix.CreateScale(bounds.Width, height, bounds.Height * GroundDepthScale) *
            Matrix.CreateTranslation(bounds.Center.X, height / 2, bounds.Center.Y * GroundDepthScale);
        effect.Texture = texture;
        effect.TextureEnabled = true;
        effect.DiffuseColor = new Vector3(.96f);
        var settings = MaterialSettings(material);
        float metallic = settings.Metallic, roughness = settings.Roughness;
        effect.SpecularColor = Vector3.Lerp(new Vector3(.15f, .18f, .2f), new Vector3(.85f, .92f, 1f), metallic);
        effect.SpecularPower = MathHelper.Lerp(7, 56, 1 - roughness);
        graphics.SamplerStates[0] = SamplerState.LinearClamp;
        foreach (var pass in effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            graphics.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, texturedPropVertices, 0,
                texturedPropVertices.Length, propIndices, 0, propIndices.Length / 3);
        }
        effect.TextureEnabled = false;
        effect.Texture = null;
        effect.SpecularColor = new Vector3(.56f);
        effect.SpecularPower = 18;
        effect.DiffuseColor = new Vector3(.93f);
    }
    private static (VertexPositionNormalColor[] Vertices, int[] Indices) CreateUnitProp()
    {
        var vertices = new List<VertexPositionNormalColor>(24);
        var indices = new List<int>(36);
        Color[] faceColors = [new(76, 101, 116), new(32, 49, 62), new(50, 70, 83), new(28, 42, 55), new(43, 64, 78), new(59, 83, 98)];
        Vector3[][] faces =
        [
            [new(-.5f,.5f,-.5f),new(.5f,.5f,-.5f),new(.5f,.5f,.5f),new(-.5f,.5f,.5f)],
            [new(-.5f,-.5f,.5f),new(.5f,-.5f,.5f),new(.5f,-.5f,-.5f),new(-.5f,-.5f,-.5f)],
            [new(-.5f,-.5f,.5f),new(-.5f,-.5f,-.5f),new(-.5f,.5f,-.5f),new(-.5f,.5f,.5f)],
            [new(.5f,-.5f,-.5f),new(.5f,-.5f,.5f),new(.5f,.5f,.5f),new(.5f,.5f,-.5f)],
            [new(-.5f,-.5f,-.5f),new(.5f,-.5f,-.5f),new(.5f,.5f,-.5f),new(-.5f,.5f,-.5f)],
            [new(.5f,-.5f,.5f),new(-.5f,-.5f,.5f),new(-.5f,.5f,.5f),new(.5f,.5f,.5f)]
        ];
        Vector3[] normals = [Vector3.UnitY, -Vector3.UnitY, -Vector3.UnitX, Vector3.UnitX, -Vector3.UnitZ, Vector3.UnitZ];
        foreach (var (face, index) in faces.Select((face, index) => (face, index)))
        {
            int start = vertices.Count;
            foreach (var point in face)
                vertices.Add(new VertexPositionNormalColor(point, normals[index], faceColors[index]));
            indices.AddRange([start, start + 1, start + 2, start, start + 2, start + 3]);
        }
        return (vertices.ToArray(), indices.ToArray());
    }

    private static VertexPositionNormalColorTexture[] CreateTexturedUnitProp()
    {
        Color[] faceColors = [Color.White, new(100, 100, 100), new(176, 176, 176), new(142, 142, 142), new(166, 166, 166), new(190, 190, 190)];
        Vector3[][] faces =
        [
            [new(-.5f,.5f,-.5f),new(.5f,.5f,-.5f),new(.5f,.5f,.5f),new(-.5f,.5f,.5f)],
            [new(-.5f,-.5f,.5f),new(.5f,-.5f,.5f),new(.5f,-.5f,-.5f),new(-.5f,-.5f,-.5f)],
            [new(-.5f,-.5f,.5f),new(-.5f,-.5f,-.5f),new(-.5f,.5f,-.5f),new(-.5f,.5f,.5f)],
            [new(.5f,-.5f,-.5f),new(.5f,-.5f,.5f),new(.5f,.5f,.5f),new(.5f,.5f,-.5f)],
            [new(-.5f,-.5f,-.5f),new(.5f,-.5f,-.5f),new(.5f,.5f,-.5f),new(-.5f,.5f,-.5f)],
            [new(.5f,-.5f,.5f),new(-.5f,-.5f,.5f),new(-.5f,.5f,.5f),new(.5f,.5f,.5f)]
        ];
        Vector3[] normals = [Vector3.UnitY, -Vector3.UnitY, -Vector3.UnitX, Vector3.UnitX, -Vector3.UnitZ, Vector3.UnitZ];
        var vertices = new List<VertexPositionNormalColorTexture>(24);
        foreach (var (face, index) in faces.Select((face, index) => (face, index)))
        foreach (var point in face)
        {
            Vector2 uv = index < 2 ? new Vector2(point.X + .5f, point.Z + .5f) :
                index < 4 ? new Vector2(point.Z + .5f, point.Y + .5f) :
                new Vector2(point.X + .5f, point.Y + .5f);
            vertices.Add(new VertexPositionNormalColorTexture(point, normals[index], faceColors[index], uv));
        }
        return vertices.ToArray();
    }
    private Matrix Anchor(string asset, string name, Vector3 fallback, float animationPhase = 0, float recoil = 0)
    {
        var model = assets[asset];
        if (!model.Locators.TryGetValue(name, out var locator))
            return Matrix.CreateTranslation(fallback);
        return locator.Local * BoneMotion(model, locator.Bone, animationPhase, recoil);
    }

    private void DrawAsset(string name, Matrix world, Camera camera, float animationPhase = 0,
        float hitFlash = 0, float recoil = 0, float movement = 1, float attack = 0, float telegraph = 0)
    {
        var viewStart = camera.ToWorld(Vector2.Zero) - new Vector2(100);
        var viewEnd = camera.ToWorld(new Vector2(Camera.Width, Camera.Height)) + new Vector2(100);
        var worldPosition = new Vector2(world.M41, world.M43);
        if (worldPosition.X < viewStart.X || worldPosition.X > viewEnd.X ||
            worldPosition.Y < viewStart.Y || worldPosition.Y > viewEnd.Y)
            return;

        effect.World = world;
        var asset = assets[name];
        effect.DiffuseColor = Vector3.Lerp(new Vector3(.93f), Vector3.One, Math.Clamp(hitFlash * 7, 0, 1));
        foreach (var mesh in asset.Parts)
        {
            effect.World = BoneMotion(asset, mesh.Bone, animationPhase, recoil, movement, attack, telegraph) * world;
            bool metal = mesh.ColorIndex is 0 or 1 or 2;
            effect.SpecularColor = metal ? new Vector3(.8f, .88f, .94f) : new Vector3(.13f, .18f, .2f);
            effect.SpecularPower = metal ? 38 : 9;
            effect.EmissiveColor = hitFlash > .01f ? new Vector3(Math.Clamp(hitFlash * 3, 0, 1)) : mesh.ColorIndex switch
            {
                4 => new Vector3(.2f, .7f, .76f),
                5 => new Vector3(.48f, .12f, .48f),
                _ => Vector3.Zero
            };
            foreach (var pass in effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                graphics.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, mesh.Vertices, 0, mesh.Vertices.Length,
                    mesh.Indices, 0, mesh.Indices.Length / 3);
            }
        }
        effect.DiffuseColor = new Vector3(.93f);
        effect.EmissiveColor = Vector3.Zero;
    }

    private static Matrix BoneMotion(ModelAsset model, string bone, float phase, float recoil = 0,
        float movement = 1, float attack = 0, float telegraph = 0)
    {
        if (!model.Bones.TryGetValue(bone, out var data))
            return Matrix.Identity;
        bool alien = model.Bones.ContainsKey("carapace");
        if (alien)
        {
            float speciesTempo = model.Id switch
            {
                "Skitter" => 1.22f,
                "Sentinel" => .86f,
                "Warden" => .68f,
                _ => 1f
            };
            float gait = phase * 5.4f * speciesTempo;
            float idle = MathF.Sin(phase * 2.1f);
            float yaw = 0, pitch = 0, bob = 0;
            switch (bone.ToLowerInvariant())
            {
                case "limb_left":
                    yaw = MathF.Sin(gait) * (.08f + movement * .48f) - attack * .13f;
                    pitch = MathF.Max(0, MathF.Cos(gait)) * (.025f + movement * .19f) + attack * .12f;
                    break;
                case "limb_right":
                    yaw = MathF.Sin(gait + MathHelper.Pi) * (.08f + movement * .48f) + attack * .13f;
                    pitch = MathF.Max(0, MathF.Cos(gait + MathHelper.Pi)) * (.025f + movement * .19f) + attack * .12f;
                    break;
                case "carapace":
                    yaw = MathF.Sin(phase * 1.4f) * (.025f + movement * .035f) + telegraph * .08f;
                    bob = idle * .12f + MathF.Sin(gait * 2) * movement * .2f - telegraph * .28f;
                    break;
                case "head":
                    yaw = MathF.Sin(phase * 1.8f + .7f) * .12f;
                    pitch = MathF.Sin(phase * 2.4f) * .065f - attack * .24f - telegraph * .15f;
                    break;
                case "tail":
                    yaw = MathF.Sin(phase * 1.65f) * (.15f + movement * .13f) + attack * .24f;
                    pitch = MathF.Sin(phase * 3.1f) * .035f;
                    break;
            }
            if (MathF.Abs(yaw) < .001f && MathF.Abs(pitch) < .001f && MathF.Abs(bob) < .001f)
                return Matrix.Identity;
            return Matrix.CreateTranslation(-data.Pivot) * Matrix.CreateRotationY(yaw) *
                Matrix.CreateRotationX(pitch) * Matrix.CreateTranslation(data.Pivot) *
                Matrix.CreateTranslation(0, bob, 0);
        }
        float swing = MathF.Sin(phase * (alien ? 2.7f : .42f)) * (alien ? .2f : .23f);
        Vector3 axis = Vector3.UnitY;
        float angle = 0;
        float handKick = 0;
        switch (bone.ToLowerInvariant())
        {
            case "arm_left":
                angle = swing; axis = Vector3.UnitX; break;
            case "arm_right":
                angle = -swing * .14f; axis = Vector3.UnitX; handKick = recoil * 1.2f; break;
            case "leg_left":
                angle = -swing; axis = Vector3.UnitX; break;
            case "leg_right":
                angle = swing; axis = Vector3.UnitX; break;
            case "limb_left":
                angle = -swing * .85f; axis = Vector3.UnitX; break;
            case "limb_right":
                angle = swing * .85f; axis = Vector3.UnitX; break;
            case "head":
                if (alien) { angle = MathF.Sin(phase * 2.1f) * .035f; axis = Vector3.UnitX; }
                break;
            case "tail":
                angle = MathF.Sin(phase * 1.65f) * .14f; axis = Vector3.UnitY; break;
        }
        if (MathF.Abs(angle) < .001f && handKick < .001f)
            return Matrix.Identity;
        return Matrix.CreateTranslation(-data.Pivot) * Matrix.CreateFromAxisAngle(axis, angle) *
            Matrix.CreateTranslation(data.Pivot) * Matrix.CreateTranslation(0, 0, handKick);
    }

    private static bool IsBone(string asset, string name)
    {
        if (name.Equals("root", StringComparison.OrdinalIgnoreCase))
            return true;
        if (asset.Equals("Marine", StringComparison.OrdinalIgnoreCase))
            return name is "torso" or "helmet" or "arm_left" or "arm_right" or "leg_left" or "leg_right" or "pack";
        if (asset is "Alien" or "Drone" or "Skitter" or "Sentinel" or "Warden")
            return name is "carapace" or "head" or "limb_left" or "limb_right" or "tail";
        return name is "receiver" or "barrel" or "grip";
    }

    private static Color MaterialColor(string asset, int colorIndex) => asset switch
    {
        "Drone" => AlienPalettes[0][colorIndex],
        "Skitter" => AlienPalettes[1][colorIndex],
        "Alien" => AlienPalettes[2][colorIndex],
        "Sentinel" => AlienPalettes[3][colorIndex],
        "Warden" => AlienPalettes[4][colorIndex],
        _ => Palette[colorIndex]
    };

    private static string ParentBoneForElement(JsonElement root, string elementId, Dictionary<string, BoneData> bones)
    {
        foreach (var group in root.GetProperty("groups").EnumerateArray())
        {
            if (!group.GetProperty("children").EnumerateArray().Any(child => child.GetString() == elementId))
                continue;
            string groupId = group.GetProperty("uuid").GetString()!;
            return ParentBone(root, groupId, bones);
        }
        return "root";
    }

    private static string ParentBone(JsonElement root, string childId, Dictionary<string, BoneData> bones)
    {
        foreach (var group in root.GetProperty("groups").EnumerateArray())
        {
            string name = group.GetProperty("name").GetString()!;
            if (bones.ContainsKey(name) && group.GetProperty("children").EnumerateArray()
                    .Any(child => child.GetString() == childId))
                return name;
        }
        return "root";
    }

    private static Matrix ModelTransform(Vector2 position, Vector2 aim, float modelScale = WeaponRig.ModelScale) =>
        Matrix.CreateRotationY(ActorYaw(aim)) *
        Matrix.CreateScale(modelScale, modelScale, modelScale * GroundDepthScale) *
        Matrix.CreateTranslation(position.X, 0, position.Y * GroundDepthScale);

    private static Matrix ActorPose(Vector2 position, Vector2 aim, Vector3 offset) =>
        Matrix.CreateRotationY(ActorYaw(aim)) *
        Matrix.CreateScale(WeaponRig.ModelScale, WeaponRig.ModelScale, WeaponRig.ModelScale * GroundDepthScale) *
        Matrix.CreateTranslation(position.X + offset.X, offset.Y, position.Y * GroundDepthScale + offset.Z);

    private static float ActorYaw(Vector2 aim) =>
        aim.LengthSquared() < .0001f ? 0 : MathF.Atan2(-aim.Y, aim.X) - MathHelper.PiOver2;

    private static string WeaponFile(WeaponKind kind) => kind switch
    {
        WeaponKind.Pulse => "PulsePistol",
        WeaponKind.Burst => "BurstSMG",
        WeaponKind.Scatter => "Scattergun",
        WeaponKind.Rail => "RailLance",
        WeaponKind.Flame => "FlameProjector",
        WeaponKind.Arc => "ArcCoil",
        WeaponKind.Rocket => "Starbreaker",
        _ => "SporeLauncher"
    };

    public Vector3 Locate(string model, string anchor, Vector3 position, Vector2 aim)
    {
        var asset = assets[model];
        var local = asset.Locators[anchor];
        var world = local.Local * BoneMotion(asset, local.Bone, 0) *
            ModelTransform(new Vector2(position.X, position.Y), aim);
        return new Vector3(world.M41, world.M42, world.M43);
    }

    public Vector2 ProjectLocator(string modelName, string anchor, Vector2 position, Vector2 aim,
        float modelScale = WeaponRig.ModelScale, float animationPhase = 0,
        float movement = 1, float attack = 0, float telegraph = 0)
    {
        var model = assets[modelName];
        var locator = model.Locators[anchor];
        var world = locator.Local * BoneMotion(model, locator.Bone, animationPhase, 0, movement, attack, telegraph) *
            ModelTransform(position, aim, modelScale);
        return new Vector2(world.M41, world.M43 * MathF.Cos(CameraTilt) - world.M42 * MathF.Sin(CameraTilt));
    }

    public static string AlienModel(AlienKind kind) => kind switch
    {
        AlienKind.Drone => "Drone",
        AlienKind.Skitter => "Skitter",
        AlienKind.Sentinel => "Sentinel",
        AlienKind.Warden => "Warden",
        _ => "Alien"
    };

    public static float AlienAnimationPhase(Alien alien) => alien.Animation * (alien.Kind switch
    {
        AlienKind.Skitter => 1.65f,
        AlienKind.Spitter => .88f,
        AlienKind.Sentinel => 1.12f,
        AlienKind.Warden => .76f,
        _ => 1f
    });

    public static float AlienScale(AlienKind kind) => kind switch
    {
        AlienKind.Drone => 1.5f,
        AlienKind.Skitter => 1.3f,
        AlienKind.Spitter => WeaponRig.ModelScale,
        AlienKind.Sentinel => 2.1f,
        AlienKind.Warden => 2.8f,
        _ => WeaponRig.ModelScale
    };

    public Vector2 LocateWeaponMuzzle(Fighter player, float time = 0)
    {
        string weapon = $"Weapon_{player.Weapon}";
        var muzzle = Anchor(weapon, "muzzle_weapon", WeaponRig.WeaponMuzzle);
        var weaponPose = WeaponPose(player, Matrix.Identity, time);
        var world = Vector3.Transform(new Vector3(muzzle.M41, muzzle.M42, muzzle.M43), weaponPose);
        return new Vector2(world.X,
            world.Z * MathF.Cos(CameraTilt) - world.Y * MathF.Sin(CameraTilt));
    }

    public void Dispose()
    {
        shadowMask.Dispose();
        foreach (var texture in propTextures.Values) texture.Dispose();
        shadowEffect.Dispose();
        effect.Dispose();
    }

    private sealed record ModelAsset(string Id, List<MeshPart> Parts, Dictionary<string, Locator> Locators,
        Dictionary<string, BoneData> Bones);
    private sealed record Locator(Matrix Local, string Bone);
    private sealed record BoneData(Vector3 Pivot);
    private sealed record MeshPart(string Bone, int ColorIndex, VertexPositionNormalColor[] Vertices, int[] Indices);

    private sealed class ShadowBuffer
    {
        public VertexPositionColor[] Vertices = new VertexPositionColor[65536];
        public int Count { get; private set; }

        public void Clear() => Count = 0;

        public void Add(VertexPositionColor vertex)
        {
            if (Count == Vertices.Length)
                Array.Resize(ref Vertices, Vertices.Length * 2);
            Vertices[Count++] = vertex;
        }
    }
}

internal readonly struct VertexPositionNormalColor : IVertexType
{
    public Vector3 Position { get; }
    public Vector3 Normal { get; }
    public Color Color { get; }
    public static readonly VertexDeclaration Declaration = new(
        new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
        new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
        new VertexElement(24, VertexElementFormat.Color, VertexElementUsage.Color, 0));

    public VertexPositionNormalColor(Vector3 position, Vector3 normal, Color color)
    {
        Position = position;
        Normal = normal;
        Color = color;
    }
    VertexDeclaration IVertexType.VertexDeclaration => Declaration;
}

internal readonly struct VertexPositionNormalColorTexture : IVertexType
{
    public Vector3 Position { get; }
    public Vector3 Normal { get; }
    public Color Color { get; }
    public Vector2 TextureCoordinate { get; }
    public static readonly VertexDeclaration Declaration = new(
        new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
        new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
        new VertexElement(24, VertexElementFormat.Color, VertexElementUsage.Color, 0),
        new VertexElement(28, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0));
    public VertexPositionNormalColorTexture(Vector3 position, Vector3 normal, Color color, Vector2 textureCoordinate)
    { Position = position; Normal = normal; Color = color; TextureCoordinate = textureCoordinate; }
    VertexDeclaration IVertexType.VertexDeclaration => Declaration;
}
