using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ShiftHappens.Locations.Baking;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Identity;
using ShiftHappens.Locations.Naming;
using ShiftHappens.Locations.Shapes;
using ShiftHappens.Locations.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace ShiftHappens.Locations.Editor
{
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
            ILocationSetupTarget setup = FindSetup();
            if (setup == null)
            {
                Debug.LogError("Bake Locations: no location setup found in the open scenes.");
                return;
            }
            Bake(setup);
        }

        public static ILocationSetupTarget FindSetup() =>
            Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .OfType<ILocationSetupTarget>()
                .FirstOrDefault();

        public static bool IsOutOfDate(ILocationSetupTarget setup) =>
            CanBake(setup) && IsOutOfDate(setup, Prepare(setup));

        public static void BakeIfOutOfDate(ILocationSetupTarget setup, string reason)
        {
            if (!CanBake(setup)) return;

            Job job = Prepare(setup);
            if (!IsOutOfDate(setup, job)) return;

            Debug.Log(reason, setup.GameObject);
            Run(setup, job);
        }

        public static GenerationResult Bake(ILocationSetupTarget setup)
        {
            if (!CanBake(setup))
            {
                Debug.LogError("Bake Locations: the setup needs a Location Bake asset and a floor tilemap.", setup?.GameObject);
                return null;
            }
            return Run(setup, Prepare(setup));
        }

        public static List<RoomTypeEntry> FindRoomTypes() =>
            CreateProviders<IRoomTypeSource>()
                .SelectMany(source => source.CollectRoomTypes() ?? Enumerable.Empty<RoomTypeEntry>())
                .ToList();

        private static bool IsOutOfDate(ILocationSetupTarget setup, Job job) =>
            !setup.Bake.HasMap || job.Fingerprint != setup.Bake.Fingerprint;

        private static GenerationResult Run(ILocationSetupTarget setup, Job job)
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

        private static bool CanBake(ILocationSetupTarget setup) =>
            setup != null && setup.Bake != null && setup.FloorTilemap != null;

        private static Job Prepare(ILocationSetupTarget setup)
        {
            List<ILocationConnectorSource> connectorSources = CreateProviders<ILocationConnectorSource>();
            List<ILocationHintSource> hintSources = CreateProviders<ILocationHintSource>();

            Tilemap floor = setup.FloorTilemap;
            List<Tilemap> blockers = TilemapColliderCellSource.FindBlockingTilemaps(floor.GetComponentInParent<Grid>());
            List<Collider2D> obstacles = CollectObstacles(hintSources, setup);
            List<Collider2D> triggers = CollectBlockingTriggers(connectorSources, setup);
            TilemapColliderCellSource cells = TilemapColliderCellSource.Build(floor, blockers, setup.CellSize, setup.MarginTiles, obstacles, triggers, setup.IgnoredFloorTiles, setup.WallTiles);
            CellLayout layout = cells.Layout;

            var input = new GenerationInput(
                cells,
                CollectConnectors(connectorSources, setup, layout, cells),
                OpenSpaceAreaSource.FromScene(layout),
                CollectHints(hintSources, setup, layout),
                setup.Settings,
                setup.Bake.Snapshot(),
                setup.Overrides != null ? setup.Overrides.ToData() : OverrideData.Empty);

            List<RoomTypeEntry> types = FindRoomTypes();
            List<RoomTypeInfo> infos = types.Select(type => type.Info).ToList();
            return new Job(input, LocationGenerator.CreateDefault(CreateNamer(types)), InputFingerprint.Of(input, infos));
        }

        private static List<Connector> CollectConnectors(List<ILocationConnectorSource> sources, ILocationSetupTarget setup, CellLayout layout, ICellSource cells) =>
            sources.SelectMany(source => source.CollectConnectors(setup, layout, cells) ?? Enumerable.Empty<Connector>()).ToList();

        private static List<Collider2D> CollectBlockingTriggers(List<ILocationConnectorSource> sources, ILocationSetupTarget setup) =>
            sources.SelectMany(source => source.CollectBlockingTriggers(setup) ?? Enumerable.Empty<Collider2D>()).ToList();

        private static List<Hint> CollectHints(List<ILocationHintSource> sources, ILocationSetupTarget setup, CellLayout layout) =>
            sources.SelectMany(source => source.CollectHints(setup, layout) ?? Enumerable.Empty<Hint>()).ToList();

        private static List<Collider2D> CollectObstacles(List<ILocationHintSource> sources, ILocationSetupTarget setup) =>
            sources.SelectMany(source => source.CollectObstacles(setup) ?? Enumerable.Empty<Collider2D>()).ToList();

        internal static List<T> CreateProviders<T>() where T : class
        {
            var providers = new List<T>();
            foreach (Type type in TypeCache.GetTypesDerivedFrom<T>())
            {
                if (!type.IsAbstract && !type.IsInterface && type.GetConstructor(Type.EmptyTypes) != null)
                {
                    if (Activator.CreateInstance(type) is T instance) providers.Add(instance);
                }
            }
            return providers;
        }

        private static RoomOutlines CreateOutlines(ILocationSetupTarget setup)
        {
            List<SpriteRenderer> wallCovers = CreateProviders<ILocationWallCoverSource>()
                .SelectMany(source => source.CollectWallCovers(setup) ?? Array.Empty<SpriteRenderer>())
                .Where(renderer => renderer != null)
                .ToList();
            var walls = new WallGeometry(
                WallTilemaps(setup),
                ReadPixels,
                solidAlpha: 0.4f,
                extraTilemaps: ExtraWallTilemaps(setup),
                wallTiles: setup.WallTiles,
                ignoredTiles: setup.IgnoredFloorTiles,
                wallCoverSprites: wallCovers);
            return new RoomOutlines(
                walls.IsWall,
                walls.IsWallArt,
                isThinCap: walls.IsThinCap,
                isVoid: walls.IsIgnored,
                wallCaps: walls.HorizontalWallCaps(),
                verticalWallCaps: walls.VerticalWallCaps(),
                isWallCover: walls.IsWallCover);
        }

        private static IEnumerable<Tilemap> ExtraWallTilemaps(ILocationSetupTarget setup) =>
            GridTilemaps(setup).Where(tilemap => tilemap != setup.FloorTilemap);

        private static IEnumerable<Tilemap> GridTilemaps(ILocationSetupTarget setup)
        {
            Grid grid = setup.FloorTilemap.GetComponentInParent<Grid>();
            return grid != null ? grid.GetComponentsInChildren<Tilemap>(true) : Enumerable.Empty<Tilemap>();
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

        private static IEnumerable<Tilemap> WallTilemaps(ILocationSetupTarget setup) =>
            setup.WallTilemaps.Count > 0
                ? setup.WallTilemaps
                : TilemapColliderCellSource.FindBlockingTilemaps(setup.FloorTilemap.GetComponentInParent<Grid>());

        private static HintScoreNamer CreateNamer(List<RoomTypeEntry> types) =>
            new HintScoreNamer(
                types.Where(type => type.Role == RoomTypeRole.Normal).Select(type => type.Info),
                types.FirstOrDefault(type => type.Role == RoomTypeRole.HallwayFallback).Info,
                types.FirstOrDefault(type => type.Role == RoomTypeRole.RoomFallback).Info);

        private static void Report(ILocationSetupTarget setup, GenerationResult result)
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
}
