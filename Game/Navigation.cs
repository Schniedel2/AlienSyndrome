using Microsoft.Xna.Framework;

namespace VoidRelay;

internal sealed class Navigation(Level level)
{
    private const int Cell = 40;
    private readonly int columns = (level.Floor.Width + Cell - 1) / Cell;
    private readonly int rows = (level.Floor.Height + Cell - 1) / Cell;
    private readonly bool[] passable = new bool[((level.Floor.Width + Cell - 1) / Cell) *
        ((level.Floor.Height + Cell - 1) / Cell)];
    private readonly Dictionary<int, int[]> paths = [];
    private readonly Dictionary<int, int> targetCells = [];
    private int version = -1;

    public Vector2 Toward(Vector2 origin, Vector2 target, int targetId)
    {
        if (level.MovementPathClear(origin, target, 18))
            return Geometry.Unit(target - origin);
        if (version != level.Version)
        {
            version = level.Version;
            targetCells.Clear();
            for (int i = 0; i < passable.Length; i++)
                passable[i] = level.Free(Center(i), 20);
        }

        int end = NearestCell(target);
        if (end < 0 || !passable[end])
            return Geometry.Unit(target - origin);
        if (!paths.TryGetValue(targetId, out var field))
        {
            field = new int[passable.Length];
            paths.Add(targetId, field);
        }
        if (!targetCells.TryGetValue(targetId, out int prev) || prev != end)
        {
            Build(field, end);
            targetCells[targetId] = end;
        }

        int start = NearestCell(origin);
        if (start < 0)
            return Geometry.Unit(target - origin);

        int best = start;
        foreach (int neighbor in Neighbors(start))
            if (field[neighbor] >= 0 && (field[best] < 0 || field[neighbor] < field[best]) &&
                level.MovementPathClear(origin, Center(neighbor), 18))
                best = neighbor;
        if (best != start)
            return Geometry.Unit(Center(best) - origin);
        var center = Center(start);
        return Geometry.Unit(field[start] > 0 && Vector2.DistanceSquared(origin, center) > 4 ? center - origin : target - origin);
    }

    private int NearestCell(Vector2 position)
    {
        int x = (int)(position.X - level.Floor.X) / Cell;
        int y = (int)(position.Y - level.Floor.Y) / Cell;
        if (x < 0 || x >= columns || y < 0 || y >= rows)
            return -1;
        int index = x + y * columns;
        if (passable[index])
            return index;

        int nearest = -1;
        float distance = float.MaxValue;
        for (int dy = -1; dy <= 1; dy++)
        for (int dx = -1; dx <= 1; dx++)
        {
            int nx = x + dx;
            int ny = y + dy;
            if (nx < 0 || nx >= columns || ny < 0 || ny >= rows)
                continue;
            int neighbor = nx + ny * columns;
            float candidate = Vector2.DistanceSquared(position, Center(neighbor));
            if (passable[neighbor] && candidate < distance)
            {
                nearest = neighbor;
                distance = candidate;
            }
        }
        return nearest;
    }

    private void Build(int[] field, int end)
    {
        Array.Fill(field, -1);
        var queue = new Queue<int>();
        field[end] = 0;
        queue.Enqueue(end);
        while (queue.TryDequeue(out int cell))
        {
            foreach (int neighbor in Neighbors(cell))
            {
                if (!passable[neighbor] || field[neighbor] >= 0)
                    continue;
                field[neighbor] = field[cell] + 1;
                queue.Enqueue(neighbor);
            }
        }
    }

    private IEnumerable<int> Neighbors(int cell)
    {
        int x = cell % columns;
        if (x > 0) yield return cell - 1;
        if (x < columns - 1) yield return cell + 1;
        if (cell >= columns) yield return cell - columns;
        if (cell + columns < passable.Length) yield return cell + columns;
    }

    private Vector2 Center(int index) => new(level.Floor.X + (index % columns + .5f) * Cell,
        level.Floor.Y + (index / columns + .5f) * Cell);
}
