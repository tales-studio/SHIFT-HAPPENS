using System.Collections.Generic;
using System.IO;
using System.Linq;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Identity;
using ShiftHappens.Locations.Naming;
using ShiftHappens.Locations.Shapes;
using ShiftHappens.Locations.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class LocationBaker
{
    private const string MenuPath = "Tools/Shift Happens/Bake Locations";

    private readonly struct Job
    {
        public readonly GenerationInput Input;
        public readonly LocationGenerator Generator;
        public readonly ulong Fingerprint;

        public Job(GenerationInput input, LocationGenerator generator, ulong fingerprint)
        {
            Input = input;
            Generator = generator;
            Fingerprint = fingerprint;
        }
    }

    [MenuItem(MenuPath)]
    private static void BakeFromMenu()
    {
        LocationSetup setup = FindSetup();
        if (setup == null)
        {
            Debug.LogError("Bake Locations: no LocationSetup in the open scenes.");
            return;
        }
        Bake(setup);
    }

    public static LocationSetup FindSetup() => Object.FindFirstObjectByType<LocationSetup>(FindObjectsInactive.Include);

    public static bool IsOutOfDate(LocationSetup setup) =>
        CanBake(setup) && IsOutOfDate(setup, Prepare(setup));

    public static void BakeIfOutOfDate(LocationSetup setup, string reason)
    {
        if (!CanBake(setup)) return;

        Job job = Prepare(setup);
        if (!IsOutOfDate(setup, job)) return;

        Debug.Log(reason, setup);
        Run(setup, job);
    }

    public static GenerationResult Bake(LocationSetup setup)
    {
        if (!CanBake(setup))
        {
            Debug.LogError("Bake Locations: the LocationSetup needs a Location Bake asset and a floor tilemap.", setup);
            return null;
        }
        return Run(setup, Prepare(setup));
    }

    private static bool IsOutOfDate(LocationSetup setup, Job job) =>
        !setup.Bake.HasMap || job.Fingerprint != setup.Bake.Fingerprint;

    private static GenerationResult Run(LocationSetup setup, Job job)
    {
        GenerationResult result = job.Generator.Generate(job.Input, CreateOutlines(setup));

        Undo.RecordObject(setup.Bake, "Bake Locations");
        setup.Bake.Store(result, job.Fingerprint);
        EditorUtility.SetDirty(setup.Bake);
        AssetDatabase.SaveAssetIfDirty(setup.Bake);

        Report(setup, result);
        LocationDirtyWatcher.MarkClean();
        return result;
    }

    public static List<RoomType> FindRoomTypes() =>
        AssetDatabase.FindAssets("t:RoomType")
            .Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(path => path)
            .Select(AssetDatabase.LoadAssetAtPath<RoomType>)
            .Where(type => type != null)
            .ToList();

    private static bool CanBake(LocationSetup setup) =>
        setup != null && setup.Bake != null && setup.FloorTilemap != null;

    private static Job Prepare(LocationSetup setup)
    {
        Tilemap floor = setup.FloorTilemap;
        List<Tilemap> blockers = TilemapColliderCellSource.FindBlockingTilemaps(floor.GetComponentInParent<Grid>());
        List<Collider2D> obstacles = setup.IncludePropColliders ? PropHintSource.CollidersInScene(setup.gameObject.scene, setup.PropFolder) : null;
        TilemapColliderCellSource tilemapCells = TilemapColliderCellSource.Build(floor, blockers, setup.CellSize, setup.MarginTiles, obstacles, StairTriggers());
        CellLayout layout = tilemapCells.Layout;
        var cells = new MaskedCellSource(tilemapCells, ExcludedArea.FromScene(layout));

        List<Hint> hints = TaskHintSource.FromScene(layout);
        hints.AddRange(PropHintSource.FromScene(setup.gameObject.scene, layout, setup.PropFolder));

        var input = new GenerationInput(
            cells,
            SceneConnectorSource.FromScene(layout, cells, setup.MaxDoorGrow),
            OpenSpaceAreaSource.FromScene(layout),
            hints,
            setup.Settings,
            setup.Bake.Snapshot(),
            setup.Overrides != null ? setup.Overrides.ToData() : OverrideData.Empty);

        List<RoomType> types = FindRoomTypes();
        List<RoomTypeInfo> infos = types.Select(type => type.ToInfo()).ToList();
        return new Job(input, LocationGenerator.CreateDefault(CreateNamer(types)), InputFingerprint.Of(input, infos));
    }

    private static RoomOutlines CreateOutlines(LocationSetup setup)
    {
        var walls = new WallGeometry(WallTilemaps(setup), ReadPixels);
        return new RoomOutlines(walls.IsWall, walls.IsWallArt);
    }

    private static TexturePixels ReadPixels(Texture2D texture)
    {
        string path = AssetDatabase.GetAssetPath(texture);
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;

        var copy = new Texture2D(2, 2);
        copy.LoadImage(File.ReadAllBytes(path));
        var image = new TexturePixels(copy.GetPixels32(), copy.width, copy.height);
        Object.DestroyImmediate(copy);
        return image;
    }

    private static IEnumerable<Tilemap> WallTilemaps(LocationSetup setup) =>
        setup.WallTilemaps.Count > 0
            ? setup.WallTilemaps
            : TilemapColliderCellSource.FindBlockingTilemaps(setup.FloorTilemap.GetComponentInParent<Grid>());

    private static List<Collider2D> StairTriggers() =>
        Object.FindObjectsByType<StairEntry>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .SelectMany(entry => entry.GetComponents<Collider2D>())
            .Where(collider => collider.isTrigger)
            .ToList();

    private static HintScoreNamer CreateNamer(List<RoomType> types) =>
        new HintScoreNamer(
            types.Where(type => type.Role == RoomTypeRole.Normal).Select(type => type.ToInfo()),
            types.FirstOrDefault(type => type.Role == RoomTypeRole.HallwayFallback)?.ToInfo(),
            types.FirstOrDefault(type => type.Role == RoomTypeRole.RoomFallback)?.ToInfo());

    private static void Report(LocationSetup setup, GenerationResult result)
    {
        LocationMap map = result.Map;
        Debug.Log($"Bake Locations: {map.FloorCount} floors, {map.Spaces.Count} spaces, {map.Connections.Count} connections, {result.Issues.Count} issues.", setup.Bake);
        foreach (GenerationIssue issue in result.Issues)
        {
            Vector2 at = map.Layout.CenterOf(issue.Cell);
            Debug.LogWarning($"Bake Locations: {issue.Message} at ({at.x:0.#}, {at.y:0.#}).", setup.Bake);
        }
    }
}
