using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class FogOfWar : MonoBehaviour
{
    [Header("안개 타일맵")]
    [SerializeField] private Tilemap fogTilemap;

    [SerializeField] private Sprite fogSprite;

    [Header("플레이어 시야")]
    [SerializeField, Min(1)]
    private int visionRange = 6;

    [Header("탐색 지역 어두움")]
    [SerializeField, Range(0f, 1f)]
    private float exploredDarkness = 0.6f;

    private Tilemap floorTilemap;
    private Tilemap wallTilemap;

    private GridUnit player;
    private List<GridUnit> enemies;

    private Tile unexploredTile;
    private Tile exploredTile;

    private bool initialized;

    private readonly HashSet<Vector3Int> mapCells =
        new HashSet<Vector3Int>();

    private HashSet<Vector3Int> visibleCells =
        new HashSet<Vector3Int>();

    private readonly HashSet<Vector3Int> exploredCells =
        new HashSet<Vector3Int>();

    public int VisionRange => visionRange;

    public void Initialize(
        Tilemap floor,
        Tilemap wall,
        GridUnit playerUnit,
        List<GridUnit> enemyUnits
    )
    {
        if (initialized)
            return;

        if (fogTilemap == null ||
            fogSprite == null ||
            fogTilemap == floor ||
            fogTilemap == wall)
        {
            Debug.LogError(
                "FogOfWar의 Tilemap 및 Sprite 연결을 확인하세요."
            );

            return;
        }

        floorTilemap = floor;
        wallTilemap = wall;

        player = playerUnit;
        enemies = enemyUnits;

        unexploredTile = CreateFogTile(1f);

        exploredTile = CreateFogTile(
            exploredDarkness
        );

        fogTilemap.ClearAllTiles();

        mapCells.Clear();
        visibleCells.Clear();
        exploredCells.Clear();

        CollectMapCells(floorTilemap);
        CollectMapCells(wallTilemap);

        foreach (Vector3Int cell in mapCells)
        {
            fogTilemap.SetTile(
                cell,
                unexploredTile
            );
        }

        initialized = true;

        RefreshVision();
    }

    // 안개 타일 생성
    private Tile CreateFogTile(float alpha)
    {
        Tile tile =
            ScriptableObject.CreateInstance<Tile>();

        tile.sprite = fogSprite;

        tile.color = new Color(
            0f, 0f, 0f, alpha
        );

        tile.colliderType =
            Tile.ColliderType.None;

        return tile;
    }

    private void CollectMapCells(Tilemap tilemap)
    {
        foreach (Vector3Int cell
                 in tilemap.cellBounds.allPositionsWithin)
        {
            if (cell.z != 0)
                continue;

            if (tilemap.HasTile(cell))
            {
                mapCells.Add(cell);
            }
        }
    }

    public void RefreshVision()
    {
        if (!initialized || player == null)
            return;

        Vector3Int playerCell =
            player.CurrentCell;

        HashSet<Vector3Int> nextVisibleCells =
            new HashSet<Vector3Int>();

        for (int x = -visionRange;
             x <= visionRange;
             x++)
        {
            for (int y = -visionRange;
                 y <= visionRange;
                 y++)
            {
                Vector3Int target =
                    playerCell +
                    new Vector3Int(x, y, 0);

                if (!mapCells.Contains(target))
                    continue;

                if (!GridSight.CanSee(
                    playerCell,
                    target,
                    visionRange,
                    floorTilemap,
                    wallTilemap))
                {
                    continue;
                }

                nextVisibleCells.Add(target);
                exploredCells.Add(target);
            }
        }

        foreach (Vector3Int cell in visibleCells)
        {
            if (!nextVisibleCells.Contains(cell))
            {
                fogTilemap.SetTile(
                    cell,
                    exploredTile
                );
            }
        }

        foreach (Vector3Int cell in nextVisibleCells)
        {
            if (!visibleCells.Contains(cell))
            {
                fogTilemap.SetTile(cell, null);
            }
        }

        visibleCells = nextVisibleCells;

        RefreshEnemyVisibility();

        WorldItem.RefreshVisibility(
            floorTilemap,
            IsVisible
        );
    }

    private void RefreshEnemyVisibility()
    {
        foreach (GridUnit enemy in enemies)
        {
            if (enemy == null || !enemy.IsAlive)
                continue;

            bool visible = IsVisible(
                enemy.CurrentCell
            );

            enemy.SetVisible(visible);
        }
    }

    public bool IsVisible(Vector3Int cell)
    {
        return !initialized ||
               visibleCells.Contains(cell);
    }

    public bool IsExplored(Vector3Int cell)
    {
        return exploredCells.Contains(cell);
    }

    public void SetVisionRange(int range)
    {
        visionRange = Mathf.Max(1, range);

        RefreshVision();
    }

    private void OnDestroy()
    {
        if (unexploredTile != null)
            Destroy(unexploredTile);

        if (exploredTile != null)
            Destroy(exploredTile);
    }
}