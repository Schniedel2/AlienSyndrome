using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace VoidRelay;

internal sealed class BlockbenchRenderer : IDisposable
{
    private static float CameraTilt => WeaponRig.CameraTilt;
    private static float GroundDepthScale => 1 / MathF.Cos(CameraTilt);
    private const float NormalEpsilonSquared = 1e-14f;
    private static readonly Color[] Palette =
    [
        new(49, 66, 78), new(61, 150, 166), new(37, 65, 79), new(69, 126, 103),
        new(78, 226, 231), new(166, 123, 224), new(199, 180, 141), new(215, 112, 115)
    ];
    private static readonly Color[][] BarrelPalettes =
    [
        [new(70, 66, 62), new(235, 169, 55), new(35, 39, 42), new(136, 86, 55),
         new(255, 196, 88), new(42, 44, 44), new(170, 153, 119), new(208, 88, 60)],
        [new(49, 67, 56), new(127, 227, 70), new(32, 43, 38), new(83, 125, 67),
         new(178, 255, 104), new(40, 56, 42), new(146, 175, 110), new(214, 121, 72)],
        [new(76, 74, 57), new(225, 194, 74), new(43, 46, 39), new(143, 124, 67),
         new(255, 224, 105), new(55, 57, 47), new(176, 163, 111), new(218, 133, 69)]
    ];
    private static readonly Color[] GrenadeWeaponPalette =
    [
        new(50, 59, 64), new(211, 142, 52), new(32, 39, 43), new(109, 82, 51),
        new(255, 178, 67), new(130, 95, 51), new(166, 153, 126), new(201, 93, 58)
    ];

    private readonly GraphicsDevice graphics;
    private readonly BasicEffect effect;
    private readonly BasicEffect shadowEffect;
    private readonly RenderTarget2D shadowMask;
    private readonly ShadowBuffer shadowBuffer = new();
    private VertexPositionNormalColorTexture[] liftSurface = [];
    private readonly Dictionary<string, ModelAsset> assets = new(StringComparer.OrdinalIgnoreCase);
    private readonly ModelAsset[] playerMarineAssets = new ModelAsset[DeathmatchRules.MaxPlayers];
    private readonly ModelAsset[] teamMarineAssets = new ModelAsset[2];
    private readonly VertexPositionNormalColor[] propVertices;
    private readonly VertexPositionNormalColor[] shieldSphereTriangles;
    private readonly VertexPositionNormalColor[] shieldVisibleTriangles;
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
        shieldSphereTriangles = CreateUnitShieldSphere();
        shieldVisibleTriangles = new VertexPositionNormalColor[shieldSphereTriangles.Length];
        texturedPropVertices = CreateTexturedUnitProp();
        LoadMaterialSettings();

        Load("Marine", "Marine_01.bbmodel");
        for (int slot = 0; slot < playerMarineAssets.Length; slot++)
            playerMarineAssets[slot] = TintMarine(assets["Marine"], Fighter.ColorForSlot(slot));
        for (int team = 0; team < teamMarineAssets.Length; team++)
            teamMarineAssets[team] = TintMarine(assets["Marine"], Fighter.TeamColorFor(team));
        Load("Drone", "Alien_Drone_01.bbmodel", textured: true);
        Load("Skitter", "Alien_Skitter_01.bbmodel", textured: true);
        Load("Alien", "Alien_DorsalSpitter_01.bbmodel", textured: true);
        Load("Sentinel", "Alien_Sentinel_01.bbmodel", textured: true);
        Load("Warden", "Alien_Warden_01.bbmodel", textured: true);
        Load("Titan", "Alien_Warden_01.bbmodel", textured: true);
        Load("Bastion", "Alien_Bastion_01.bbmodel", textured: true);
        Load("Prism", "Alien_Sentinel_01.bbmodel", textured: true);
        Load("Oculith", "Alien_Oculith_01.bbmodel", textured: true);
        Load("Riftweaver", "Alien_Riftweber_01.bbmodel", textured: true);
        Load("Nebelrochen", "Alien_Nebelrochen_01.bbmodel", textured: true);
        foreach (var weapon in Enum.GetValues<WeaponKind>())
            Load($"Weapon_{weapon}", $"Weapon_{WeaponFile(weapon)}_01.bbmodel");
        foreach (var kind in Enum.GetValues<BarrelKind>())
            Load(BarrelModel(kind), $"Barrel_{kind}_01.bbmodel");
        foreach (var prop in Enum.GetValues<EnvironmentProp>())
            Load($"Env_{prop}", $"Env_{prop}.bbmodel", textured: true);
    }

    private void Load(string id, string fileName, bool textured = false)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Content", "Models", fileName);
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;
        int uvWidth = textured ? root.GetProperty("resolution").GetProperty("width").GetInt32() : 1;
        int uvHeight = textured ? root.GetProperty("resolution").GetProperty("height").GetInt32() : 1;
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
            string bone = ParentBoneForElement(root, elementId, bones, textured);
            var positions = new Dictionary<string, Vector3>();
            foreach (var entry in element.GetProperty("vertices").EnumerateObject())
            {
                var value = entry.Value.EnumerateArray().Select(number => number.GetSingle()).ToArray();
                positions.Add(entry.Name, new Vector3(value[0], value[1], value[2]));
            }

            var vertices = new List<VertexPositionNormalColor>();
            List<VertexPositionNormalColorTexture>? surface = textured ? [] : null;
            var indices = new List<int>();
            int colorIndex = element.TryGetProperty("color", out var tint) ? tint.GetInt32() % Palette.Length : 0;
            Color color = textured ? Color.White : MaterialColor(id, colorIndex);
            var faces = element.GetProperty("faces");
            var smoothNormals = element.TryGetProperty("shading", out var shading) &&
                shading.ValueKind == JsonValueKind.String && shading.GetString() == "smooth"
                ? CalculateSmoothNormals(faces, positions) : null;
            foreach (var face in faces.EnumerateObject())
            {
                var corners = face.Value.GetProperty("vertices").EnumerateArray()
                    .Select(name => name.GetString()!).ToArray();
                if (textured && corners.Length is not (3 or 4))
                    throw new InvalidDataException($"{fileName}: mesh face {face.Name} must have 3 or 4 vertices.");
                var polygon = corners.Select(name => positions[name]).ToArray();
                var uv = surface is not null ? face.Value.GetProperty("uv") : default;
                for (int triangle = 1; triangle < polygon.Length - 1; triangle++)
                {
                    Vector3 normal = Vector3.Cross(polygon[triangle] - polygon[0], polygon[triangle + 1] - polygon[0]);
                    if (normal.LengthSquared() < NormalEpsilonSquared)
                        continue;
                    normal = Vector3.Normalize(normal);
                    AddCorner(0, normal);
                    AddCorner(triangle, normal);
                    AddCorner(triangle + 1, normal);
                }

                void AddCorner(int corner, Vector3 normal)
                {
                    if (smoothNormals is not null && smoothNormals.TryGetValue(corners[corner], out Vector3 smooth))
                        normal = smooth;
                    indices.Add(vertices.Count);
                    Vector3 point = polygon[corner];
                    vertices.Add(new VertexPositionNormalColor(point, normal, color));
                    if (surface is not null)
                    {
                        JsonElement pixel = uv.GetProperty(corners[corner]);
                        surface.Add(new VertexPositionNormalColorTexture(point, normal, color,
                            new Vector2(pixel[0].GetSingle() / uvWidth, pixel[1].GetSingle() / uvHeight)));
                    }
                }
            }
            if (vertices.Count > 0)
                drawParts.Add(new MeshPart(bone, colorIndex, vertices.ToArray(), indices.ToArray(), surface?.ToArray()));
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
        Texture2D? texture = null;
        if (textured)
        {
            const string pngPrefix = "data:image/png;base64,";
            string source = root.GetProperty("textures")[0].GetProperty("source").GetString()!;
            if (!source.StartsWith(pngPrefix, StringComparison.Ordinal))
                throw new InvalidDataException($"{fileName}: expected an embedded PNG atlas.");
            using var png = new MemoryStream(Convert.FromBase64String(source[pngPrefix.Length..]));
            texture = Texture2D.FromStream(graphics, png);
            drawParts = drawParts.GroupBy(part => (part.Bone, part.ColorIndex)).Select(group =>
            {
                var batch = group.ToArray();
                var surface = batch.SelectMany(part => part.Surface!).ToArray();
                return new MeshPart(group.Key.Bone, group.Key.ColorIndex,
                    batch.SelectMany(part => part.Vertices).ToArray(),
                    Enumerable.Range(0, surface.Length).ToArray(), surface);
            }).ToList();
        }
        assets.Add(id, new ModelAsset(id, drawParts, locators, bones, texture));
    }

    private static Dictionary<string, Vector3> CalculateSmoothNormals(JsonElement faces,
        Dictionary<string, Vector3> positions)
    {
        var sums = new Dictionary<string, Vector3>();
        foreach (var face in faces.EnumerateObject())
        {
            var corners = face.Value.GetProperty("vertices").EnumerateArray()
                .Select(vertex => vertex.GetString()!).ToArray();
            if (corners.Length < 3)
                continue;

            Vector3 first = positions[corners[0]];
            Vector3 normal = Vector3.Zero;
            for (int i = 1; i < corners.Length - 1; i++)
                normal += Vector3.Cross(positions[corners[i]] - first, positions[corners[i + 1]] - first);
            if (normal.LengthSquared() < NormalEpsilonSquared)
                continue;

            // Count each polygon once so the quad diagonal cannot bias shared normals.
            normal.Normalize();
            foreach (string corner in corners.Distinct())
                sums[corner] = sums.GetValueOrDefault(corner) + normal;
        }

        var normals = new Dictionary<string, Vector3>(sums.Count);
        foreach (var (corner, sum) in sums)
            if (sum.LengthSquared() >= NormalEpsilonSquared)
                normals.Add(corner, Vector3.Normalize(sum));
        return normals;
    }

    private static ModelAsset TintMarine(ModelAsset source, Color identity)
    {
        float[] strengths = [.16f, .72f, .12f, .56f, .84f, .68f, .18f, .6f];
        var parts = source.Parts.Select(mesh =>
        {
            float strength = strengths[mesh.ColorIndex];
            var vertices = mesh.Vertices.Select(vertex => new VertexPositionNormalColor(
                vertex.Position, vertex.Normal, Color.Lerp(vertex.Color, identity, strength))).ToArray();
            return mesh with { Vertices = vertices };
        }).ToList();
        return source with { Parts = parts };
    }

    public void Draw(IReadOnlyList<Fighter> players, IReadOnlyList<Alien> aliens,
        Camera camera, float time, bool arena, bool teamMode)
    {
        SetCamera(camera);
        graphics.DepthStencilState = DepthStencilState.Default;
        graphics.RasterizerState = RasterizerState.CullCounterClockwise;
        graphics.BlendState = BlendState.Opaque;

        foreach (var player in players)
        {
            if (arena && player.SpawnSafeTime > 0 && ((int)(time * 12) & 1) == 0)
                continue;
            float walk = player.Alive ? player.Walk : 0;
            Matrix pose = MarinePose(player, time, out Matrix fall);
            DrawAsset("Marine", pose, camera, walk, player.HitFlash, player.Recoil,
                modelOverride: teamMode ? teamMarineAssets[player.Team] : playerMarineAssets[player.Slot]);
            string weapon = $"Weapon_{player.Weapon}";
            Matrix weaponPose = WeaponPose(player, fall, time);
            DrawAsset(weapon, weaponPose, camera, 0, player.HitFlash);
        }

        // The creature meshes have outward winding. Marines and weapons use the legacy convention.
        graphics.RasterizerState = RasterizerState.CullClockwise;
        foreach (var alien in aliens)
        {
            string model = AlienModel(alien.Kind);
            Matrix pose = AlienPose(alien, time);
            DrawAsset(model, pose, camera, AlienAnimationPhase(alien), alien.HitFlash,
                movement: alien.MoveBlend, attack: alien.AttackMotion, telegraph: AlienVisualTelegraph(alien));
        }
        graphics.DepthStencilState = DepthStencilState.None;
        graphics.RasterizerState = RasterizerState.CullCounterClockwise;
        effect.World = Matrix.Identity;
    }

    public void DrawShields(IReadOnlyList<Fighter> players, Camera camera, float time)
    {
        SetCamera(camera);
        graphics.DepthStencilState = DepthStencilState.None;
        graphics.RasterizerState = RasterizerState.CullNone;
        graphics.BlendState = BlendState.AlphaBlend;
        effect.LightingEnabled = true;
        effect.VertexColorEnabled = true;
        effect.TextureEnabled = false;
        effect.Texture = null;
        effect.SpecularColor = new Vector3(.92f, .97f, 1f);
        effect.SpecularPower = 42;

        foreach (var fighter in players)
        {
            if (!fighter.Alive || fighter.ShieldTime <= 0 || fighter.Shield == ShieldKind.None)
                continue;
            Rectangle view = camera.WorldBounds(100);
            if (!view.Contains(fighter.Position.ToPoint()))
                continue;

            float radius = fighter.Shield switch
            {
                ShieldKind.Directional => 63,
                ShieldKind.RotatingRing => 43,
                _ => 38
            };
            const float waistHeight = 28;
            float verticalRadius = radius;
            float pulse = 1 + MathF.Sin(time * 6 + fighter.Slot) * .025f;
            float integrity = Shields.HasHealth(fighter.Shield)
                ? Math.Clamp(fighter.ShieldHealth / Shields.MaxHealth(fighter.Shield), 0, 1) : 1;
            float alpha = fighter.Shield switch
            {
                ShieldKind.Directional => .19f,
                ShieldKind.Buffer => .18f,
                _ => .15f
            } * (.55f + .45f * integrity) +
                .39f * Math.Clamp(fighter.ShieldFlash / .2f, 0, 1);
            Color tint = Shields.Color(fighter.Shield);
            effect.DiffuseColor = tint.ToVector3();
            effect.EmissiveColor = tint.ToVector3() * .23f;
            effect.Alpha = Math.Clamp(alpha + MathF.Sin(time * 4 + fighter.Slot) * .018f, .08f, .72f);

            bool directional = fighter.Shield == ShieldKind.Directional;
            bool rotatingGap = fighter.Shield == ShieldKind.RotatingRing;
            int vertexCount = BuildShieldSurface(fighter, time, directional, rotatingGap);
            if (vertexCount == 0)
                continue;

            effect.World = Matrix.CreateScale(radius * pulse, verticalRadius * pulse,
                    radius * GroundDepthScale * pulse) *
                Matrix.CreateTranslation(fighter.Position.X, waistHeight,
                    fighter.Position.Y * GroundDepthScale);
            foreach (var pass in effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                graphics.DrawUserPrimitives(PrimitiveType.TriangleList, shieldVisibleTriangles, 0, vertexCount / 3);
            }
        }

        graphics.BlendState = BlendState.Opaque;
        graphics.RasterizerState = RasterizerState.CullCounterClockwise;
        graphics.DepthStencilState = DepthStencilState.None;
        effect.World = Matrix.Identity;
        effect.DiffuseColor = new Vector3(.93f);
        effect.EmissiveColor = Vector3.Zero;
        effect.Alpha = 1;
        effect.SpecularColor = new Vector3(.56f);
        effect.SpecularPower = 18;
    }

    private int BuildShieldSurface(Fighter fighter, float time, bool directional, bool rotatingGap)
    {
        int output = 0;
        float rotation = time * 3.125f + fighter.Slot * .73f;
        Vector2 forward = Geometry.Unit(fighter.Aim);
        for (int i = 0; i < shieldSphereTriangles.Length; i += 3)
        {
            Vector3 center = (shieldSphereTriangles[i].Position + shieldSphereTriangles[i + 1].Position +
                shieldSphereTriangles[i + 2].Position) / 3;
            Vector2 ground = new(center.X, center.Z);
            if (directional && Vector2.Dot(ground, forward) < 0)
                continue;
            if (rotatingGap && ground.LengthSquared() > .0001f)
            {
                float angle = MathF.Atan2(ground.Y, ground.X);
                if (fighter.ShieldGaps.Any(gap =>
                    MathF.Abs(MathHelper.WrapAngle(angle - rotation - gap)) < MathHelper.ToRadians(15)))
                    continue;
            }
            shieldVisibleTriangles[output++] = shieldSphereTriangles[i];
            shieldVisibleTriangles[output++] = shieldSphereTriangles[i + 1];
            shieldVisibleTriangles[output++] = shieldSphereTriangles[i + 2];
        }
        return output;
    }

    private static VertexPositionNormalColor[] CreateUnitShieldSphere()
    {
        const int slices = 28;
        const int stacks = 16;
        var triangles = new VertexPositionNormalColor[slices * stacks * 6];
        int output = 0;
        for (int stack = 0; stack < stacks; stack++)
        {
            float top = MathHelper.Pi * stack / stacks;
            float bottom = MathHelper.Pi * (stack + 1) / stacks;
            for (int slice = 0; slice < slices; slice++)
            {
                float left = MathHelper.TwoPi * slice / slices;
                float right = MathHelper.TwoPi * (slice + 1) / slices;
                Vector3 a = SpherePoint(top, left);
                Vector3 b = SpherePoint(top, right);
                Vector3 c = SpherePoint(bottom, left);
                Vector3 d = SpherePoint(bottom, right);
                triangles[output++] = new VertexPositionNormalColor(a, a, Color.White);
                triangles[output++] = new VertexPositionNormalColor(c, c, Color.White);
                triangles[output++] = new VertexPositionNormalColor(b, b, Color.White);
                triangles[output++] = new VertexPositionNormalColor(b, b, Color.White);
                triangles[output++] = new VertexPositionNormalColor(c, c, Color.White);
                triangles[output++] = new VertexPositionNormalColor(d, d, Color.White);
            }
        }
        return triangles;
    }

    private static Vector3 SpherePoint(float latitude, float longitude)
    {
        float ring = MathF.Sin(latitude);
        return new Vector3(ring * MathF.Cos(longitude), MathF.Cos(latitude), ring * MathF.Sin(longitude));
    }

    public void DrawGroundShadows(IReadOnlyList<Fighter> players, IReadOnlyList<Alien> aliens,
        Level level, Camera camera, float time, SpriteBatch batch)
    {
        shadowBuffer.Clear();
        Rectangle view = camera.WorldBounds(180);
        foreach (var player in players)
        {
            if (!view.Contains(player.Position.ToPoint()) ||
                player.SpawnSafeTime > 0 && ((int)(time * 12) & 1) == 0)
                continue;
            Matrix marine = MarinePose(player, time, out Matrix fall);
            AddModelShadow("Marine", marine, player.Alive ? player.Walk : 0, camera, shadowBuffer, player.Recoil);
            AddModelShadow($"Weapon_{player.Weapon}", WeaponPose(player, fall, time), 0, camera, shadowBuffer);
        }
        foreach (var alien in aliens)
            if (view.Contains(alien.Position.ToPoint()))
                AddModelShadow(AlienModel(alien.Kind), AlienPose(alien, time),
                    AlienAnimationPhase(alien), camera, shadowBuffer, movement: alien.MoveBlend,
                    attack: alien.AttackMotion, telegraph: AlienVisualTelegraph(alien));
        foreach (var cube in level.Obstacles)
        {
            Rectangle bounds = cube.Bounds;
            if (!view.Intersects(bounds))
                continue;
            if (cube.Model is EnvironmentProp prop)
            {
                AddModelShadow($"Env_{prop}", EnvironmentWorld(prop, bounds, cube.Height, cube.PreserveModelRatio),
                    PlacedPropPhase(prop, time), camera, shadowBuffer);
                continue;
            }
            Matrix world = Matrix.CreateScale(bounds.Width, cube.Height, bounds.Height * GroundDepthScale) *
                Matrix.CreateTranslation(bounds.Center.X, cube.Height / 2, bounds.Center.Y * GroundDepthScale);
            AddShadowVertices(propVertices, propIndices, world, camera, shadowBuffer);
        }
        foreach (var decoration in level.Decorations)
            if (view.Intersects(decoration.Bounds) && decoration.Model is EnvironmentProp prop)
                AddModelShadow($"Env_{prop}", EnvironmentWorld(prop, decoration.Bounds, decoration.Height,
                    decoration.PreserveModelRatio), PlacedPropPhase(prop, time), camera, shadowBuffer);
        for (int i = 0; i < level.Gates.Length; i++)
        {
            Rectangle bounds = level.Gates[i];
            if (view.Intersects(bounds))
                AddModelShadow("Env_Airlock", EnvironmentWorld(EnvironmentProp.Airlock, bounds, Level.GateHeight),
                    level.GateTravel(i), camera, shadowBuffer);
        }
        foreach (var barrier in level.Barriers)
            if (!barrier.Destroyed && view.Intersects(barrier.Layout.Bounds))
            {
                var layout = barrier.Layout;
                AddModelShadow($"Env_{layout.Model}", EnvironmentWorld(layout.Model, layout.Bounds, layout.Height),
                    barrier.Elevation, camera, shadowBuffer);
            }
        foreach (var barrel in level.Barrels)
        {
            if (!barrel.Active || !view.Contains(barrel.Position.ToPoint()))
                continue;
            AddModelShadow(BarrelModel(barrel.Kind), BarrelWorld(barrel), 0, camera, shadowBuffer);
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
        {
            if (IsRetractedDoor(model, mesh.Bone, phase))
                continue;
            Matrix transform = BoneMotion(model, mesh.Bone, phase, recoil, movement, attack, telegraph) * world;
            if (mesh.Bone == "lift_panel" && mesh.Surface is { } surface && phase < 1)
            {
                int count = ClipLiftSurface(surface, phase);
                for (int i = 0; i < count; i++)
                    vertices.Add(ShadowPoint(liftSurface[i].Position, transform, camera));
            }
            else
                AddShadowVertices(mesh.Vertices, mesh.Indices, transform, camera, vertices);
        }
    }

    private static void AddShadowVertices(VertexPositionNormalColor[] source, int[] indices, Matrix world,
        Camera camera, ShadowBuffer output)
    {
        for (int i = 0; i < indices.Length; i++)
            output.Add(ShadowPoint(source[indices[i]].Position, world, camera));
    }

    private static VertexPositionColor ShadowPoint(Vector3 source, Matrix world, Camera camera)
    {
        Vector3 point = Vector3.Transform(source, world);
        float height = Math.Max(0, point.Y);
        point.X -= height * .48f;
        point.Z += height * .31f;
        Vector2 screen = camera.ToScreen(new Vector2(point.X, point.Z * MathF.Cos(CameraTilt)));
        return new VertexPositionColor(new Vector3(screen.X / Camera.Width * 2 - 1,
            1 - screen.Y / Camera.Height * 2, .5f), Color.White);
    }

    private int ClipLiftSurface(VertexPositionNormalColorTexture[] source, float elevation)
    {
        if (elevation <= 0)
            return 0;
        if (liftSurface.Length < source.Length * 2)
            liftSurface = new VertexPositionNormalColorTexture[source.Length * 2];

        // The translated part of the panel below deck must be absent in both geometry passes.
        float deck = 1 - elevation;
        Span<VertexPositionNormalColorTexture> polygon = stackalloc VertexPositionNormalColorTexture[4];
        int written = 0;
        for (int index = 0; index < source.Length; index += 3)
        {
            int count = 0;
            var previous = source[index + 2];
            for (int corner = 0; corner < 3; corner++)
            {
                var current = source[index + corner];
                bool inside = current.Position.Y >= deck;
                if (inside != (previous.Position.Y >= deck))
                {
                    float fraction = (deck - previous.Position.Y) / (current.Position.Y - previous.Position.Y);
                    polygon[count++] = new VertexPositionNormalColorTexture(
                        Vector3.Lerp(previous.Position, current.Position, fraction), current.Normal,
                        Color.Lerp(previous.Color, current.Color, fraction),
                        Vector2.Lerp(previous.TextureCoordinate, current.TextureCoordinate, fraction));
                }
                if (inside)
                    polygon[count++] = current;
                previous = current;
            }
            for (int corner = 1; corner + 1 < count; corner++)
            {
                liftSurface[written++] = polygon[0];
                liftSurface[written++] = polygon[corner];
                liftSurface[written++] = polygon[corner + 1];
            }
        }
        return written;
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

    public void DrawLevel(Level level, Camera camera, float time)
    {
        // DrawLevel runs before Draw each frame. Set the current camera here too so
        // props cannot inherit the previous frame's 3D view/projection matrices.
        SetCamera(camera);
        Rectangle view = camera.WorldBounds(180);
        graphics.DepthStencilState = DepthStencilState.Default;
        graphics.RasterizerState = RasterizerState.CullNone;
        graphics.BlendState = BlendState.Opaque;
        foreach (var cube in level.Obstacles)
        {
            var bounds = cube.Bounds;
            if (!view.Intersects(bounds))
                continue;
            if (cube.Model is EnvironmentProp prop)
                DrawAsset($"Env_{prop}", EnvironmentWorld(prop, bounds, cube.Height, cube.PreserveModelRatio),
                    camera, PlacedPropPhase(prop, time), checkCenter: false);
            else
                DrawProp(bounds, cube.Height, cube.Kind);
        }
        foreach (var decoration in level.Decorations)
            if (view.Intersects(decoration.Bounds) && decoration.Model is EnvironmentProp prop)
                DrawAsset($"Env_{prop}", EnvironmentWorld(prop, decoration.Bounds, decoration.Height,
                    decoration.PreserveModelRatio), camera, PlacedPropPhase(prop, time), checkCenter: false);
        for (int i = 0; i < level.Gates.Length; i++)
        {
            Rectangle bounds = level.Gates[i];
            if (view.Intersects(bounds))
                DrawAsset("Env_Airlock", EnvironmentWorld(EnvironmentProp.Airlock, bounds, Level.GateHeight), camera,
                    level.GateTravel(i), checkCenter: false);
        }
        foreach (var barrier in level.Barriers)
            if (!barrier.Destroyed && view.Intersects(barrier.Layout.Bounds))
            {
                var layout = barrier.Layout;
                DrawAsset($"Env_{layout.Model}", EnvironmentWorld(layout.Model, layout.Bounds, layout.Height),
                    camera, barrier.Elevation, barrier.HitFlash, checkCenter: false);
            }
        foreach (var barrel in level.Barrels)
        {
            if (!barrel.Active || !view.Contains(barrel.Position.ToPoint()))
                continue;
            DrawAsset(BarrelModel(barrel.Kind), BarrelWorld(barrel), camera, hitFlash: barrel.HitFlash);
        }
        effect.World = Matrix.Identity;
        graphics.DepthStencilState = DepthStencilState.None;
    }

    private void SetCamera(Camera camera)
    {
        effect.View = camera.View;
        effect.Projection = camera.Projection;
    }

    private static Matrix BarrelWorld(HazardBarrel barrel) =>
        Matrix.CreateScale(1.42f, 1.42f, 1.42f * GroundDepthScale) *
        Matrix.CreateTranslation(barrel.Position.X, 0, barrel.Position.Y * GroundDepthScale);

    private static string BarrelModel(BarrelKind kind) => $"Barrel_{kind}";

    // Placed fans use elapsed time. Doors and lift panels use explicit travel from Level.
    private static float PlacedPropPhase(EnvironmentProp prop, float time) =>
        prop == EnvironmentProp.Fan ? time : 0;

    private static Matrix EnvironmentWorld(EnvironmentProp prop, Rectangle bounds, float height,
        bool preserveModelRatio = false)
    {
        Matrix direction = bounds.Height > bounds.Width * 1.3f
            ? Matrix.CreateRotationY(-MathHelper.PiOver2) : Matrix.Identity;
        if (preserveModelRatio)
            return direction * Matrix.CreateScale(height, height, height * GroundDepthScale) *
                Matrix.CreateTranslation(bounds.Center.X, 0, bounds.Center.Y * GroundDepthScale);

        int span = prop switch
        {
            EnvironmentProp.BaseWall => 3,
            EnvironmentProp.FortifiedWall => 4,
            _ => 1
        };
        return Matrix.CreateScale(1f / span, 1, 1) * direction *
            Matrix.CreateScale(bounds.Width, height, bounds.Height * GroundDepthScale) *
            Matrix.CreateTranslation(bounds.Center.X, 0, bounds.Center.Y * GroundDepthScale);
    }

    public bool TryProjectEnvironmentGlow(SolidCube placement, EnvironmentProp prop, Camera camera, out Vector2 position)
    {
        ModelAsset model = assets[$"Env_{prop}"];
        if (model.Locators.TryGetValue("fx_glow", out var locator))
        {
            Matrix world = locator.Local * EnvironmentWorld(prop, placement.Bounds, placement.Height,
                placement.PreserveModelRatio);
            position = camera.ProjectToGround(world.Translation);
            return true;
        }
        position = default;
        return false;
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
    private void DrawProp(Rectangle bounds, float height, ObstacleKind kind)
    {
        int stable = Math.Abs(unchecked(bounds.X * 73856093 ^ bounds.Y * 19349663 ^ bounds.Width * 83492791 ^ bounds.Height));
        string[] variants = kind switch
        {
            ObstacleKind.CargoContainer => ["steel-01", "steel-02", "rust-01"],
            ObstacleKind.ReinforcedWall => ["concrete-01", "concrete-02", "iron-01"],
            ObstacleKind.RelayStructure => ["metal-01", "metal-02", "steel-02"],
            _ => ["steel-01", "metal-01", "iron-01", "rust-02"]
        };
        DrawPropMesh(bounds, height, variants[stable % variants.Length]);

        int rib = Math.Clamp(Math.Min(bounds.Width, bounds.Height) / 8, 5, 15);
        float detailHeight = Math.Clamp(height * .14f, 4, 9);
        string accent = kind == ObstacleKind.RelayStructure ? "steel-01" : "metal-02";
        switch (kind)
        {
            case ObstacleKind.CargoContainer:
                for (int i = 0; i < 5; i++)
                {
                    int x = bounds.X + rib + i * Math.Max(rib + 2, (bounds.Width - rib * 2) / 5);
                    DrawPropMesh(new Rectangle(x, bounds.Y + rib, rib, bounds.Height - rib * 2),
                        detailHeight, accent, height * .83f);
                }
                DrawPropMesh(new Rectangle(bounds.X + rib, bounds.Y + rib, bounds.Width - rib * 2, rib),
                    detailHeight, "steel-02", height * .86f);
                break;
            case ObstacleKind.ReinforcedWall:
                DrawPropMesh(new Rectangle(bounds.X + rib, bounds.Y + rib, bounds.Width - rib * 2, rib),
                    detailHeight, "iron-01", height * .82f);
                DrawPropMesh(new Rectangle(bounds.X + rib, bounds.Bottom - rib * 2, bounds.Width - rib * 2, rib),
                    detailHeight, "iron-01", height * .82f);
                for (int i = 1; i < 4; i++)
                {
                    int x = bounds.X + bounds.Width * i / 4;
                    DrawPropMesh(new Rectangle(x - rib / 2, bounds.Y + rib, rib, bounds.Height - rib * 2),
                        detailHeight, accent, height * .82f);
                }
                break;
            case ObstacleKind.RelayStructure:
                int coreWidth = Math.Max(rib * 2, bounds.Width / 3);
                int coreDepth = Math.Max(rib * 2, bounds.Height / 3);
                DrawPropMesh(new Rectangle(bounds.Center.X - coreWidth / 2, bounds.Center.Y - coreDepth / 2,
                    coreWidth, coreDepth), Math.Max(8, height * .38f), "metal-01", height * .62f);
                for (int x = 0; x < 2; x++)
                for (int y = 0; y < 2; y++)
                {
                    int px = bounds.X + rib + x * Math.Max(rib, bounds.Width - rib * 2);
                    int py = bounds.Y + rib + y * Math.Max(rib, bounds.Height - rib * 2);
                    DrawPropMesh(new Rectangle(px, py, rib, rib), detailHeight, "steel-01", height * .73f);
                }
                break;
            default:
                DrawPropMesh(new Rectangle(bounds.X + rib, bounds.Center.Y - rib / 2,
                    bounds.Width - rib * 2, rib), detailHeight, "metal-02", height * .82f);
                break;
        }
    }

    private void DrawPropMesh(Rectangle bounds, float height, string material, float elevation = 0)
    {
        if (!propTextures.TryGetValue(material, out var texture))
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Content", "Textures", "Shared", material + ".png");
            using var stream = File.OpenRead(path);
            texture = Texture2D.FromStream(graphics, stream);
            propTextures.Add(material, texture);
        }
        effect.World = Matrix.CreateScale(bounds.Width, height, bounds.Height * GroundDepthScale) *
            Matrix.CreateTranslation(bounds.Center.X, elevation + height / 2, bounds.Center.Y * GroundDepthScale);
        effect.Texture = texture;
        effect.TextureEnabled = true;
        effect.DiffuseColor = new Vector3(.76f);
        var settings = MaterialSettings(material);
        float metallic = settings.Metallic, roughness = settings.Roughness;
        effect.SpecularColor = Vector3.Lerp(new Vector3(.075f, .09f, .10f), new Vector3(.29f, .33f, .39f), metallic);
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
        float hitFlash = 0, float recoil = 0, float movement = 1, float attack = 0, float telegraph = 0,
        ModelAsset? modelOverride = null, bool checkCenter = true)
    {
        Rectangle view = camera.WorldBounds(100);
        var worldPosition = new Vector2(world.M41, world.M43 * MathF.Cos(CameraTilt));
        if (checkCenter && !view.Contains(worldPosition.ToPoint()))
            return;

        effect.World = world;
        var asset = modelOverride ?? assets[name];
        effect.Texture = asset.Texture;
        effect.TextureEnabled = asset.Texture is not null;
        bool textured = asset.Texture is not null;
        float hit = Math.Clamp(hitFlash * 7, 0, 1);
        Vector3 diffuse = new(textured ? .76f : .93f);
        Vector3 lightTint = asset.Id switch
        {
            "Sentinel" => new(1f, .69f, .24f),
            "Warden" => new(1f, .30f, .51f),
            "Titan" => new(.29f, .85f, 1f),
            "Prism" => new(.69f, .36f, 1f),
            _ => Vector3.One
        };
        foreach (var mesh in asset.Parts)
        {
            if (IsRetractedDoor(asset, mesh.Bone, animationPhase))
                continue;
            var surface = mesh.Surface;
            int vertexCount = surface?.Length ?? 0;
            if (mesh.Bone == "lift_panel" && surface is not null && animationPhase < 1)
            {
                vertexCount = ClipLiftSurface(surface, animationPhase);
                if (vertexCount == 0)
                    continue;
                surface = liftSurface;
            }
            effect.World = BoneMotion(asset, mesh.Bone, animationPhase, recoil, movement, attack, telegraph) * world;
            bool luminous = mesh.ColorIndex is 4 or 5;
            Vector3 tint = luminous
                ? (mesh.ColorIndex == 5 ? Vector3.Lerp(lightTint, Vector3.One, .35f) : lightTint)
                : mesh.ColorIndex is 1 or 3 ? Vector3.Lerp(lightTint, Vector3.One, .64f) : Vector3.One;
            effect.DiffuseColor = Vector3.Lerp(diffuse * tint, Vector3.One, hit);
            string? paletteMaterial = AlienPaletteMaterial(asset.Id, mesh.ColorIndex);
            bool metal = mesh.ColorIndex is 0 or 1 or 2 ||
                asset.Id.StartsWith("Barrel_", StringComparison.Ordinal) && mesh.ColorIndex == 6;
            if (paletteMaterial is not null)
            {
                var settings = MaterialSettings(paletteMaterial);
                effect.SpecularColor = Vector3.Lerp(new Vector3(.075f, .09f, .10f),
                    new Vector3(.42f, .48f, .56f), settings.Metallic);
                effect.SpecularPower = MathHelper.Lerp(7, 56, 1 - settings.Roughness);
            }
            else
            {
                effect.SpecularColor = textured
                    ? (metal ? new Vector3(.28f, .31f, .34f) : new Vector3(.06f))
                    : (metal ? new Vector3(.8f, .88f, .94f) : new Vector3(.13f, .18f, .2f));
                effect.SpecularPower = metal ? 38 : 9;
            }
            effect.EmissiveColor = hitFlash > .01f ? new Vector3(Math.Clamp(hitFlash * 3, 0, 1)) :
                asset.Id == "Bastion" && mesh.ColorIndex is 4 or 5 ?
                    new Vector3(.46f + BastionCharge(telegraph, attack) * 1.15f) :
                textured && luminous ? tint * .65f :
                MaterialEmission(asset.Id, mesh.ColorIndex);
            foreach (var pass in effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                if (surface is not null)
                    graphics.DrawUserPrimitives(PrimitiveType.TriangleList, surface, 0, vertexCount / 3);
                else
                    graphics.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, mesh.Vertices, 0, mesh.Vertices.Length,
                        mesh.Indices, 0, mesh.Indices.Length / 3);
            }
        }
        effect.DiffuseColor = new Vector3(.93f);
        effect.EmissiveColor = Vector3.Zero;
        effect.TextureEnabled = false;
        effect.Texture = null;
    }

    private static string? AlienPaletteMaterial(string asset, int colorIndex)
    {
        if (asset is not ("Drone" or "Skitter" or "Alien" or "Sentinel" or "Warden" or "Titan" or "Bastion" or
            "Prism" or "Oculith" or "Riftweaver" or "Nebelrochen"))
            return null;
        return colorIndex switch
        {
            0 or 3 or 6 or 7 => "alien-organic",
            1 => "alien-carapace",
            2 => "alien-chitin",
            _ => null
        };
    }

    private static Vector3 MaterialEmission(string asset, int colorIndex) => asset switch
    {
        "Weapon_Grenade" when colorIndex == 4 => new Vector3(.72f, .29f, .035f),
        "Barrel_Acid" when colorIndex == 4 => new Vector3(.12f, .58f, .025f),
        "Barrel_Gas" when colorIndex == 4 => new Vector3(.55f, .34f, .025f),
        _ => colorIndex switch
        {
            4 => new Vector3(.2f, .7f, .76f),
            5 => new Vector3(.48f, .12f, .48f),
            _ => Vector3.Zero
        }
    };

    // Both volleys count down to zero. Hold the plates open until recoil takes over.
    private static float BastionCharge(float telegraph, float attack) =>
        telegraph > 0 ? MathHelper.SmoothStep(0, 1, 1 - telegraph / .76f) : attack;

    private static Matrix BastionMotion(string bone, Vector3 pivot, float phase, float movement,
        float attack, float telegraph)
    {
        float side = bone.EndsWith("_left", StringComparison.Ordinal) ? -1 : 1;
        float stride = phase * 11;
        float charge = BastionCharge(telegraph, attack);
        float breath = MathF.Sin(phase * 3.2f);
        Matrix rotation = Matrix.Identity;
        float lift = 0;
        switch (bone)
        {
            case "leg_front_left" or "leg_front_right" or "leg_middle_left" or "leg_middle_right"
                or "leg_rear_left" or "leg_rear_right":
                // Alternating tripods. Roll about the hip to lift only the swinging feet.
                float step = bone.StartsWith("leg_middle", StringComparison.Ordinal) ? -side : side;
                rotation = Matrix.CreateRotationZ(side * Math.Max(0, step * MathF.Cos(stride)) * movement * .18f)
                    * Matrix.CreateRotationY(side * step * MathF.Sin(stride) * movement * .31f);
                break;
            case "limb_left" or "limb_right":
                rotation = Matrix.CreateRotationY(side * (.045f * breath - .27f * charge + .4f * attack))
                    * Matrix.CreateRotationX(.07f * breath + .3f * charge - .52f * attack);
                break;
            case "mantle_left" or "mantle_right":
                rotation = Matrix.CreateRotationZ(-side * (.03f + .024f * breath + .57f * charge));
                lift = .16f * breath;
                break;
            case "head":
                rotation = Matrix.CreateRotationX(.05f * breath - .14f * charge + .22f * attack)
                    * Matrix.CreateRotationY(.08f * MathF.Sin(phase * 2.2f));
                break;
            case "carapace":
                lift = .16f * breath + .17f * movement * MathF.Sin(stride * 2) + .6f * charge;
                break;
            default:
                return Matrix.Identity;
        }
        return Matrix.CreateTranslation(-pivot) * rotation * Matrix.CreateTranslation(pivot + Vector3.UnitY * lift);
    }

    private static Matrix BoneMotion(ModelAsset model, string bone, float phase, float recoil = 0,
        float movement = 1, float attack = 0, float telegraph = 0)
    {
        if (!model.Bones.TryGetValue(bone, out var data))
            return Matrix.Identity;
        if (model.Id == "Bastion")
            return BastionMotion(bone, data.Pivot, phase, movement, attack, telegraph);
        if (model.Id == "Env_Fan" && bone == "rotor")
            return Matrix.CreateTranslation(-data.Pivot) *
                Matrix.CreateRotationY(phase * MathHelper.TwoPi * 1.25f) * Matrix.CreateTranslation(data.Pivot);
        if (bone == "lift_panel")
            return Matrix.CreateTranslation(0, phase - 1, 0);
        if (model.Id == "Env_Airlock" && bone is "door_left" or "door_right")
        {
            // The panels slide into their pockets. Scale the exposed part around the jamb
            // so the hidden section cannot show through the thin wall or cast a shadow.
            float jamb = bone == "door_left" ? -Level.GatePanelHalfSpan : Level.GatePanelHalfSpan;
            return Matrix.CreateTranslation(-jamb, 0, 0) * Matrix.CreateScale(Math.Max(.001f, 1 - phase), 1, 1) *
                Matrix.CreateTranslation(jamb, 0, 0);
        }
        if (model.Id == "Oculith" && bone.StartsWith("tentacle_", StringComparison.Ordinal))
        {
            int index = int.TryParse(bone.AsSpan("tentacle_".Length), out int parsed) ? parsed - 1 : 0;
            float wave = phase * 1.7f + index * MathHelper.TwoPi / 8;
            float yaw = MathF.Sin(wave) * (.045f + movement * .075f) + attack * .055f + telegraph * .035f;
            float pitch = MathF.Cos(wave * .82f) * (.035f + movement * .075f) + attack * .14f;
            float roll = MathF.Sin(wave * .67f + .5f) * (.025f + movement * .055f);
            return Matrix.CreateTranslation(-data.Pivot) * Matrix.CreateRotationY(yaw) *
                Matrix.CreateRotationX(pitch) * Matrix.CreateRotationZ(roll) * Matrix.CreateTranslation(data.Pivot);
        }
        if (model.Id == "Riftweaver" && bone.StartsWith("leg_", StringComparison.Ordinal))
        {
            int hash = bone.Aggregate(0, (value, character) => (value * 31 + character) & 7);
            float side = bone.EndsWith("_left", StringComparison.Ordinal) ? -1 : 1;
            float wave = phase * 2.4f + hash * MathHelper.PiOver4 + (side < 0 ? MathHelper.Pi : 0);
            float knee = bone.Contains("knee", StringComparison.Ordinal) ? .55f : 1;
            float yaw = MathF.Sin(wave) * movement * .18f * knee + attack * .08f * side;
            float roll = MathF.Max(0, MathF.Cos(wave)) * movement * .095f * knee;
            return Matrix.CreateTranslation(-data.Pivot) * Matrix.CreateRotationY(yaw) *
                Matrix.CreateRotationZ(side * roll) * Matrix.CreateTranslation(data.Pivot);
        }
        if (model.Id == "Nebelrochen" && bone is "wing_left" or "wing_right")
        {
            float side = bone.EndsWith("_left", StringComparison.Ordinal) ? -1 : 1;
            float flap = MathF.Sin(phase * 2.8f + side * .25f) * (.05f + movement * .14f) +
                attack * .18f + telegraph * .07f;
            return Matrix.CreateTranslation(-data.Pivot) * Matrix.CreateRotationZ(side * flap) *
                Matrix.CreateRotationY(side * MathF.Sin(phase * 1.4f) * .045f) * Matrix.CreateTranslation(data.Pivot);
        }
        if (model.Id == "Nebelrochen" && bone is "tail_fin_left" or "tail_fin_right" or "oral_fin_left" or "oral_fin_right")
        {
            float side = bone.EndsWith("_left", StringComparison.Ordinal) ? -1 : 1;
            float flick = MathF.Sin(phase * 3.2f + side * .65f) * (.08f + movement * .11f) + attack * .16f;
            return Matrix.CreateTranslation(-data.Pivot) * Matrix.CreateRotationY(side * flick) *
                Matrix.CreateRotationX(MathF.Cos(phase * 2.1f + side) * .045f) * Matrix.CreateTranslation(data.Pivot);
        }
        bool alien = model.Bones.ContainsKey("carapace");
        if (alien)
        {
            float speciesTempo = model.Id switch
            {
                "Skitter" => 1.22f,
                "Sentinel" or "Prism" => .86f,
                "Warden" or "Titan" or "Bastion" => .68f,
                _ => 1f
            };
            float gait = phase * 5.4f * speciesTempo;
            float idle = MathF.Sin(phase * 2.1f);
            float yaw = 0, pitch = 0, roll = 0, bob = 0;
            switch (bone.ToLowerInvariant())
            {
                case "leg_front_left" or "leg_front_right" or "leg_middle_left" or "leg_middle_right"
                    or "leg_rear_left" or "leg_rear_right":
                    float side = bone.EndsWith("_left", StringComparison.Ordinal) ? -1 : 1;
                    bool middle = bone.StartsWith("leg_middle", StringComparison.Ordinal);
                    bool rear = bone.StartsWith("leg_rear", StringComparison.Ordinal);
                    bool oppositePhase = middle || rear && model.Id != "Skitter";
                    float step = gait + ((side < 0) != oppositePhase ? MathHelper.Pi : 0);
                    yaw = side * MathF.Sin(step) * movement * (model.Id == "Skitter" ? .33f : .26f);
                    roll = side * MathF.Max(0, MathF.Cos(step)) * movement * .18f;
                    break;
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
            if (MathF.Abs(yaw) < .001f && MathF.Abs(pitch) < .001f && MathF.Abs(roll) < .001f && MathF.Abs(bob) < .001f)
                return Matrix.Identity;
            return Matrix.CreateTranslation(-data.Pivot) * Matrix.CreateRotationZ(roll) * Matrix.CreateRotationY(yaw) *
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
        if (asset == "Bastion" && name is "mantle_left" or "mantle_right")
            return true;
        if (asset is "Oculith" or "Riftweaver" or "Nebelrochen")
            return name is "carapace" or "head" or "tail" ||
                name.StartsWith("leg_", StringComparison.Ordinal) || name.StartsWith("tentacle_", StringComparison.Ordinal) ||
                name.StartsWith("wing_", StringComparison.Ordinal) || name.StartsWith("tail_fin_", StringComparison.Ordinal) ||
                name.StartsWith("oral_fin_", StringComparison.Ordinal) || name.StartsWith("jaw_", StringComparison.Ordinal) ||
                name.StartsWith("spinneret_", StringComparison.Ordinal);
        if (asset is "Alien" or "Drone" or "Skitter" or "Sentinel" or "Warden" or "Titan" or "Bastion" or "Prism")
            return name is "carapace" or "head" or "limb_left" or "limb_right" or "tail" ||
                name.StartsWith("leg_", StringComparison.Ordinal);
        if (asset.StartsWith("Env_", StringComparison.Ordinal))
            return name is "rotor" or "door_left" or "door_right" or "lift_panel";
        return name is "receiver" or "barrel" or "grip";
    }

    private static bool IsRetractedDoor(ModelAsset model, string bone, float phase) =>
        model.Id == "Env_Airlock" && phase >= 1 && bone is "door_left" or "door_right";

    private static Color MaterialColor(string asset, int colorIndex) => asset switch
    {
        "Barrel_Explosive" => BarrelPalettes[0][colorIndex],
        "Barrel_Acid" => BarrelPalettes[1][colorIndex],
        "Barrel_Gas" => BarrelPalettes[2][colorIndex],
        "Weapon_Grenade" => GrenadeWeaponPalette[colorIndex],
        _ => Palette[colorIndex]
    };

    private static string ParentBoneForElement(JsonElement root, string elementId, Dictionary<string, BoneData> bones,
        bool useDirectBone)
    {
        foreach (var group in root.GetProperty("groups").EnumerateArray())
        {
            if (!group.GetProperty("children").EnumerateArray().Any(child => child.GetString() == elementId))
                continue;
            string name = group.GetProperty("name").GetString()!;
            if (useDirectBone && bones.ContainsKey(name))
                return name;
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
        WeaponKind.Grenade => "GrenadePistol",
        WeaponKind.LaserMinigun => "LaserMinigun",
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

    public Vector2 ProjectLocator(string modelName, string anchor, Vector2 position, Vector2 aim, Camera camera,
        float modelScale = WeaponRig.ModelScale, float animationPhase = 0,
        float movement = 1, float attack = 0, float telegraph = 0)
    {
        var model = assets[modelName];
        var locator = model.Locators[anchor];
        var world = locator.Local * BoneMotion(model, locator.Bone, animationPhase, 0, movement, attack, telegraph) *
            ModelTransform(position, aim, modelScale);
        return camera.ProjectToGround(Vector3.Transform(Vector3.Zero, world));
    }

    public static string AlienModel(AlienKind kind) => kind switch
    {
        AlienKind.Drone => "Drone",
        AlienKind.Skitter => "Skitter",
        AlienKind.Sentinel => "Sentinel",
        AlienKind.Warden => "Warden",
        AlienKind.Titan => "Titan",
        AlienKind.Bastion or AlienKind.Colossus => "Bastion",
        AlienKind.Prism => "Prism",
        AlienKind.Oculith => "Oculith",
        AlienKind.Riftweaver => "Riftweaver",
        AlienKind.Nebelrochen => "Nebelrochen",
        _ => "Alien"
    };

    public static float AlienAnimationPhase(Alien alien) => alien.Animation * (alien.Kind switch
    {
        AlienKind.Skitter => 1.65f,
        AlienKind.Spitter => .88f,
        AlienKind.Sentinel => 1.12f,
        AlienKind.Warden => .76f,
        AlienKind.Titan => .72f,
        AlienKind.Bastion => .64f,
        AlienKind.Colossus => .44f,
        AlienKind.Prism => 1.24f,
        AlienKind.Oculith => 1.35f,
        AlienKind.Riftweaver => .92f,
        AlienKind.Nebelrochen => .78f,
        _ => 1f
    });

    public static float AlienVisualTelegraph(Alien alien)
    {
        if (alien.Kind != AlienKind.Colossus)
            return alien.Telegraph;
        if (alien.Telegraph > 0)
            return alien.Telegraph * .76f / Session.ColossusWarning(alien);
        if (alien.ColossusExposed)
            return .001f;
        return 0;
    }

    public static float AlienScale(AlienKind kind) => kind switch
    {
        AlienKind.Drone => 1.5f,
        AlienKind.Skitter => 1.3f,
        AlienKind.Spitter => WeaponRig.ModelScale,
        AlienKind.Sentinel => 2.1f,
        AlienKind.Warden => 2.8f,
        AlienKind.Titan => 2.35f,
        AlienKind.Bastion => 3.2f,
        AlienKind.Colossus => LeviathanLayout.ColossusScale,
        AlienKind.Prism => 2.55f,
        AlienKind.Oculith => .62f,
        AlienKind.Riftweaver => 1.7f,
        AlienKind.Nebelrochen => 1.7f,
        _ => WeaponRig.ModelScale
    };

    public Vector2 LocateWeaponMuzzle(Fighter player, float time, Camera camera)
    {
        string weapon = $"Weapon_{player.Weapon}";
        var muzzle = Anchor(weapon, "muzzle_weapon", WeaponRig.WeaponMuzzle);
        var weaponPose = WeaponPose(player, Matrix.Identity, time);
        var world = Vector3.Transform(new Vector3(muzzle.M41, muzzle.M42, muzzle.M43), weaponPose);
        return camera.ProjectToGround(world);
    }

    public void Dispose()
    {
        shadowMask.Dispose();
        foreach (var texture in propTextures.Values) texture.Dispose();
        foreach (var asset in assets.Values) asset.Texture?.Dispose();
        shadowEffect.Dispose();
        effect.Dispose();
    }

    private sealed record ModelAsset(string Id, List<MeshPart> Parts, Dictionary<string, Locator> Locators,
        Dictionary<string, BoneData> Bones, Texture2D? Texture);
    private sealed record Locator(Matrix Local, string Bone);
    private sealed record BoneData(Vector3 Pivot);
    private sealed record MeshPart(string Bone, int ColorIndex, VertexPositionNormalColor[] Vertices, int[] Indices,
        VertexPositionNormalColorTexture[]? Surface);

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
