using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace VoidRelay;

internal static class TeslaLightning
{
    private static readonly Color Glow = new(70, 132, 255);
    private static readonly Color Channel = new(134, 194, 255);
    private static readonly Color WhiteHot = new(232, 248, 255);

    public static void DrawStrikes(Canvas canvas, List<Arc> arcs, Camera camera)
    {
        bool drawing = false;
        foreach (Arc arc in arcs)
        {
            if (arc.Style != ArcStyle.TeslaStrike)
                continue;
            if (!drawing)
            {
                canvas.Batch.Begin(blendState: BlendState.Additive, samplerState: SamplerState.LinearClamp);
                drawing = true;
            }
            DrawStrike(canvas, arc, camera);
        }
        if (drawing)
            canvas.Batch.End();
    }

    private static void DrawStrike(Canvas canvas, Arc arc, Camera camera)
    {
        float age = arc.Duration - arc.Life;
        float firstFlash = 1 - Math.Clamp((age - .022f) / .064f, 0, 1);
        float echo = .43f * Math.Max(0, 1 - MathF.Abs(age - .108f) / .045f);
        float strength = Math.Max(firstFlash, echo);
        if (strength <= 0)
            return;

        Vector2 direction = Geometry.Unit(arc.To - arc.From);
        Vector2 side = new(-direction.Y, direction.X);
        float length = Vector2.Distance(arc.From, arc.To);
        float depthScale = 1 / MathF.Cos(WeaponRig.CameraTilt);
        float width = Math.Clamp(camera.Zoom, .65f, 1.3f);

        // Generate the same world-space channel for both flashes. Camera movement only changes its projection.
        uint seed = (uint)arc.ShapeSeed + 1u;
        Span<Vector3> main = stackalloc Vector3[17];
        main[0] = new(arc.From, arc.FromHeight);
        main[^1] = new(arc.To, arc.ToHeight);
        Split(main, 0, main.Length - 1, side, Math.Clamp(length * .21f, 12, 45), ref seed);

        Vector2 Project(Vector3 point) => camera.ToScreen3D(new Vector3(point.X, point.Z, point.Y * depthScale));
        Vector2 source = Project(main[0]);
        Vector2 impact = Project(main[^1]);
        canvas.Halo(source, 55 * width, Glow, strength * .60f);
        canvas.Halo(impact, 74 * width, Channel, strength * .87f);
        canvas.Disc(impact, 5 * width, WithOpacity(WhiteHot, strength));

        Span<Vector3> branch = stackalloc Vector3[5];
        Span<Vector3> twig = stackalloc Vector3[3];
        float branchSide = Next(ref seed) < .5f ? -1 : 1;
        for (int i = 0; i < 3; i++)
        {
            int root = 2 + i * 4 + (int)(Next(ref seed) * 3);
            float spread = Math.Clamp(length * (.14f + Next(ref seed) * .17f), 13, 61);
            float forward = spread * (.28f + Next(ref seed) * .81f);
            Vector2 offset = side * (spread * branchSide) + direction * forward;
            branch[0] = main[root];
            branch[^1] = branch[0] + new Vector3(offset, spread * (.22f + Next(ref seed) * .28f));
            Split(branch, 0, branch.Length - 1, side, spread * .29f, ref seed);
            DrawPath(canvas, branch, Project, width * .55f, strength * .62f, tapered: true);

            if (i == 1)
            {
                twig[0] = branch[2];
                Vector2 tip = side * (spread * .37f * branchSide) - direction * (spread * .28f);
                twig[^1] = twig[0] + new Vector3(tip, spread * .18f);
                Split(twig, 0, twig.Length - 1, side, spread * .14f, ref seed);
                DrawPath(canvas, twig, Project, width * .37f, strength * .42f, tapered: true);
            }
            branchSide = -branchSide;
        }

        DrawPath(canvas, main, Project, width, strength, tapered: false);
    }

    private static void DrawPath(Canvas canvas, ReadOnlySpan<Vector3> path, Func<Vector3, Vector2> project,
        float width, float strength, bool tapered)
    {
        Vector2 from = project(path[0]);
        for (int i = 1; i < path.Length; i++)
        {
            Vector2 to = project(path[i]);
            float segmentWidth = width;
            float opacity = strength;
            if (tapered)
            {
                float fade = 1 - .75f * (i - 1) / (path.Length - 1);
                segmentWidth *= fade;
                opacity *= fade;
            }
            canvas.Line(from, to, segmentWidth * 7f, WithOpacity(Glow, opacity * .19f));
            canvas.Line(from, to, segmentWidth * 3f, WithOpacity(Channel, opacity * .67f));
            canvas.Line(from, to, Math.Max(.7f, segmentWidth * 1.45f), WithOpacity(WhiteHot, opacity));
            from = to;
        }
    }

    private static void Split(Span<Vector3> path, int first, int last, Vector2 side, float spread, ref uint seed)
    {
        if (last - first < 2)
            return;
        int middle = (first + last) / 2;
        float along = .37f + .26f * Next(ref seed);
        float sign = Next(ref seed) < .5f ? -1 : 1;
        float offset = sign * (.48f + .52f * Next(ref seed)) * spread;
        float lift = (Next(ref seed) - .42f) * spread * .82f;
        path[middle] = Vector3.Lerp(path[first], path[last], along) + new Vector3(side * offset, lift);
        Split(path, first, middle, side, spread * .48f, ref seed);
        Split(path, middle, last, side, spread * .53f, ref seed);
    }

    private static float Next(ref uint seed)
    {
        seed ^= seed << 13;
        seed ^= seed >> 17;
        seed ^= seed << 5;
        return (seed >> 8) * (1f / 16_777_216f);
    }

    private static Color WithOpacity(Color color, float opacity) => new(color, opacity);
}
