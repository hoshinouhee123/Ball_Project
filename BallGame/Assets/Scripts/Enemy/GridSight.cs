using UnityEngine;
using UnityEngine.Tilemaps;

public static class GridSight
{
    public static int Distance(
        Vector3Int a,
        Vector3Int b
    )
    {
        return Mathf.Abs(a.x - b.x) +
               Mathf.Abs(a.y - b.y);
    }

    private static bool BlocksSight(
        Vector3Int cell,
        Tilemap floor,
        Tilemap wall
    )
    {
        if (wall.HasTile(cell))
            return true;

        if (!floor.HasTile(cell))
            return true;

        return false;
    }
    public static bool HasLineOfSight(
        Vector3Int start,
        Vector3Int target,
        Tilemap floor,
        Tilemap wall
    )
    {
        if (start == target)
            return true;

        if (!floor.HasTile(target) &&
            !wall.HasTile(target))
        {
            return false;
        }

        int dx = target.x - start.x;
        int dy = target.y - start.y;

        int nx = Mathf.Abs(dx);
        int ny = Mathf.Abs(dy);

        int sx = System.Math.Sign(dx);
        int sy = System.Math.Sign(dy);

        int x = start.x;
        int y = start.y;

        int ix = 0;
        int iy = 0;

        while (ix < nx || iy < ny)
        {
            int horizontal = (1 + 2 * ix) * ny;
            int vertical = (1 + 2 * iy) * nx;

            if (horizontal == vertical)
            {
                Vector3Int sideA =
                    new Vector3Int(x + sx, y, 0);

                Vector3Int sideB =
                    new Vector3Int(x, y + sy, 0);

                if (BlocksSight(sideA, floor, wall) &&
                    BlocksSight(sideB, floor, wall))
                {
                    return false;
                }

                x += sx;
                y += sy;

                ix++;
                iy++;
            }
            else if (horizontal < vertical)
            {
                x += sx;
                ix++;
            }
            else
            {
                y += sy;
                iy++;
            }

            Vector3Int cell =
                new Vector3Int(x, y, 0);

            if (cell == target)
                return true;

            if (BlocksSight(cell, floor, wall))
                return false;
        }

        return true;
    }

    public static bool CanSee(
        Vector3Int start,
        Vector3Int target,
        int range,
        Tilemap floor,
        Tilemap wall
    )
    {
        if (Distance(start, target) > range)
            return false;

        return HasLineOfSight(
            start,
            target,
            floor,
            wall
        );
    }
}