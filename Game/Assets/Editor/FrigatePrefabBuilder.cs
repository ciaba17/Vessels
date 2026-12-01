using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using Vessels.Core.Sea;
using Vessels.Roles.Stations;
using Vessels.Ship;
using Vessels.Ship.Movement;
using Vessels.Ship.Networking;
using static Vessels.Editor.PrototypeAssetUtility;

namespace Vessels.Editor
{
    /// <summary>
    /// Builds the placeholder frigate from primitives: hull, main deck, bridge superstructure, a ramp to
    /// the lower deck, engine room, magazine, lights, the helm console, the crew spawn point and berths, and
    /// the network components that let the server drive it.
    /// Ship-local axes: +Z bow, +X starboard, Y = 0 at the waterline.
    /// </summary>
    internal static class FrigatePrefabBuilder
    {
        // Hull
        private const float HalfBeam = 6f;
        private const float SternZ = -28f;
        private const float BowZ = 28f;
        private const float KeelY = -3f;
        private const float Wall = 0.3f;
        private const float InnerHalfBeam = HalfBeam - Wall;

        // Decks
        private const float LowerDeckY = 1.5f;
        private const float MainDeckY = 4.5f;
        private const float DeckThickness = 0.3f;
        private const float DeckUndersideY = MainDeckY - DeckThickness;
        private const float BulwarkHeight = 1.1f;
        private const float RailHeight = 1.0f;

        // Doors
        private const float DoorHalfWidth = 1f;
        private const float DoorHeight = 2.2f;

        // Lower deck bulkheads (Z)
        private const float EngineRoomBulkheadZ = -16f;
        private const float MagazineBulkheadZ = 12f;
        private const float ForepeakBulkheadZ = 22f;

        // Ramp from the main deck (top, forward) down to the lower deck hall (bottom, aft), port side
        private const float RampOuterX = -InnerHalfBeam;
        private const float RampInnerX = -3f;
        private const float RampTopZ = -2f;
        private const float RampBottomZ = -8f;
        private const float RampThickness = 0.2f;
        private const float HatchAftZ = -7.5f;
        private const float HatchInnerX = -2.8f;

        // Superstructure
        private const float SuperHalfWidth = 4.5f;
        private const float SuperAftZ = 0f;
        private const float SuperForeZ = 12f;
        private const float SuperDividerZ = 5f;
        private const float SuperHeight = 3f;
        private const float SuperDoorHalfWidth = 0.8f;
        private const float WindowSill = 1.1f;
        private const float WindowTop = 2.5f;

        // Crew berths: a row across the bridge, behind the helm, facing the bow.
        private const float BerthZ = 8.5f;
        private static readonly float[] BerthX = { -2.4f, -0.8f, 0.8f, 2.4f };

        private const float BowLength = 6f;
        private const float BowDeckDrop = 0.05f;

        public static GameObject Build(
            string prefabPath,
            ShipMovementConfig movement,
            ShipWaveMotionConfig waveMotion,
            SeaConfig sea,
            ShipNetworkConfig network,
            FrigateMaterials materials)
        {
            var root = new GameObject("Frigate");
            try
            {
                root.AddComponent<NetworkObject>();
                var controller = root.AddComponent<ShipController>();
                SetReference(controller, "movement", movement);
                SetReference(controller, "waveMotion", waveMotion);
                SetReference(controller, "sea", sea);
                SetReference(root.AddComponent<ShipNetworkSync>(), "config", network);

                BuildHull(root.transform, materials);
                BuildMainDeck(root.transform, materials);
                BuildLowerDeck(root.transform, materials);
                BuildSuperstructure(root.transform, materials);
                BuildHelm(root.transform, controller, materials);
                BuildTurret(root.transform, materials);
                BuildRoomAnchors(root.transform);

                var spawn = Child("SpawnPoints", root.transform, Vector3.zero);
                Child("Bridge", spawn.transform, new Vector3(0f, MainDeckY, BerthZ));
                BuildBerths(root, spawn.transform);

                EnsureFolder(System.IO.Path.GetDirectoryName(prefabPath));
                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildHull(Transform ship, FrigateMaterials m)
        {
            var hull = Child("Hull", ship, Vector3.zero).transform;
            // Solid underwater body; its top is the lower deck floor.
            Box("Bottom", hull, new Vector3(-HalfBeam, KeelY, SternZ), new Vector3(HalfBeam, LowerDeckY, BowZ), m.Hull);
            var sideTop = MainDeckY + BulwarkHeight;
            Box("SidePort", hull, new Vector3(-HalfBeam, LowerDeckY, SternZ), new Vector3(-InnerHalfBeam, sideTop, BowZ), m.Hull);
            Box("SideStarboard", hull, new Vector3(InnerHalfBeam, LowerDeckY, SternZ), new Vector3(HalfBeam, sideTop, BowZ), m.Hull);
            Box("Transom", hull, new Vector3(-HalfBeam, LowerDeckY, SternZ), new Vector3(HalfBeam, sideTop, SternZ + Wall), m.Hull);

            // Bow: a square prism turned 45° so its corners sit on the hull sides and the stem.
            var bowSide = HalfBeam * Mathf.Sqrt(2f);
            var bowTop = MainDeckY - BowDeckDrop;
            Box("Bow", hull, new Vector3(0f, (KeelY + bowTop) * 0.5f, BowZ), new Vector3(bowSide, bowTop - KeelY, bowSide),
                Quaternion.Euler(0f, 45f, 0f), m.Hull);
            var bowRailLength = BowLength * Mathf.Sqrt(2f);
            var bowRailY = bowTop + BulwarkHeight * 0.5f;
            Box("BowRailStarboard", hull, new Vector3(HalfBeam * 0.5f, bowRailY, BowZ + BowLength * 0.5f),
                new Vector3(Wall, BulwarkHeight, bowRailLength), Quaternion.Euler(0f, -45f, 0f), m.Hull);
            Box("BowRailPort", hull, new Vector3(-HalfBeam * 0.5f, bowRailY, BowZ + BowLength * 0.5f),
                new Vector3(Wall, BulwarkHeight, bowRailLength), Quaternion.Euler(0f, 45f, 0f), m.Hull);
        }

        private static void BuildMainDeck(Transform ship, FrigateMaterials m)
        {
            var deck = Child("MainDeck", ship, Vector3.zero).transform;
            Box("DeckForward", deck, new Vector3(-HalfBeam, DeckUndersideY, RampTopZ), new Vector3(HalfBeam, MainDeckY, BowZ), m.Deck);
            Box("DeckAft", deck, new Vector3(-HalfBeam, DeckUndersideY, SternZ), new Vector3(HalfBeam, MainDeckY, HatchAftZ), m.Deck);
            Box("DeckBesideHatch", deck, new Vector3(HatchInnerX, DeckUndersideY, HatchAftZ), new Vector3(HalfBeam, MainDeckY, RampTopZ), m.Deck);

            // Railing around the hatch, open on the forward side where the ramp starts.
            const float railThickness = 0.1f;
            Box("HatchRailInner", deck, new Vector3(HatchInnerX, MainDeckY, HatchAftZ),
                new Vector3(HatchInnerX + railThickness, MainDeckY + RailHeight, RampTopZ), m.Rail);
            Box("HatchRailAft", deck, new Vector3(-InnerHalfBeam, MainDeckY, HatchAftZ),
                new Vector3(HatchInnerX, MainDeckY + RailHeight, HatchAftZ + railThickness), m.Rail);

            // Ramp and its balustrade on the open (inner) side.
            var top = new Vector3(0f, MainDeckY, RampTopZ);
            var bottom = new Vector3(0f, LowerDeckY, RampBottomZ);
            var slope = top - bottom;
            var rotation = Quaternion.LookRotation(slope.normalized, Vector3.up);
            var up = rotation * Vector3.up;
            var middle = (top + bottom) * 0.5f;
            var rampCenter = middle - up * (RampThickness * 0.5f);
            rampCenter.x = (RampOuterX + RampInnerX) * 0.5f;
            Box("Ramp", deck, rampCenter, new Vector3(RampInnerX - RampOuterX, RampThickness, slope.magnitude), rotation, m.Rail);
            var balustradeCenter = middle + up * (RailHeight * 0.5f);
            balustradeCenter.x = RampInnerX + railThickness * 0.5f;
            Box("RampBalustrade", deck, balustradeCenter, new Vector3(railThickness, RailHeight, slope.magnitude), rotation, m.Rail);
        }

        private static void BuildLowerDeck(Transform ship, FrigateMaterials m)
        {
            var lower = Child("LowerDeck", ship, Vector3.zero).transform;
            BulkheadWithDoor("EngineRoomBulkhead", lower, EngineRoomBulkheadZ, m.Bulkhead);
            BulkheadWithDoor("MagazineBulkhead", lower, MagazineBulkheadZ, m.Bulkhead);
            Box("ForepeakBulkhead", lower, new Vector3(-InnerHalfBeam, LowerDeckY, ForepeakBulkheadZ - Wall * 0.5f),
                new Vector3(InnerHalfBeam, DeckUndersideY, ForepeakBulkheadZ + Wall * 0.5f), m.Bulkhead);

            // Floor colours tell rooms apart at a glance.
            FloorPatch("EngineRoomFloor", lower, SternZ + Wall, EngineRoomBulkheadZ, m.EngineRoom);
            FloorPatch("HallFloor", lower, EngineRoomBulkheadZ, MagazineBulkheadZ, m.Hall);
            FloorPatch("MagazineFloor", lower, MagazineBulkheadZ, ForepeakBulkheadZ, m.Magazine);

            // Engine room: two engine blocks either side of a central aisle.
            const float engineHalfWidth = 0.9f;
            const float engineHeight = 1.6f;
            const float engineCenterX = 2.6f;
            const float engineAftZ = -26f;
            const float engineForeZ = -19f;
            foreach (var side in new[] { -1f, 1f })
            {
                Box(side < 0f ? "EnginePort" : "EngineStarboard", lower,
                    new Vector3(side * engineCenterX - engineHalfWidth, LowerDeckY, engineAftZ),
                    new Vector3(side * engineCenterX + engineHalfWidth, LowerDeckY + engineHeight, engineForeZ), m.Machinery);
            }

            // Magazine: ammunition racks along both sides.
            const float rackDepth = 1.2f;
            const float rackHeight = 1.8f;
            Box("RackPort", lower, new Vector3(-InnerHalfBeam, LowerDeckY, 14f), new Vector3(-InnerHalfBeam + rackDepth, LowerDeckY + rackHeight, 20f), m.Machinery);
            Box("RackStarboard", lower, new Vector3(InnerHalfBeam - rackDepth, LowerDeckY, 14f), new Vector3(InnerHalfBeam, LowerDeckY + rackHeight, 20f), m.Machinery);

            var lights = Child("Lights", lower, Vector3.zero).transform;
            var lightY = DeckUndersideY - 0.3f;
            PointLight("EngineRoomLight", lights, new Vector3(0f, lightY, -22f), new Color(1f, 0.55f, 0.25f), 12f, 2.5f);
            PointLight("HallLightAft", lights, new Vector3(0f, lightY, -10f), Color.white, 10f, 1.5f);
            PointLight("HallLightMid", lights, new Vector3(0f, lightY, -1f), Color.white, 10f, 1.5f);
            PointLight("HallLightFore", lights, new Vector3(0f, lightY, 7f), Color.white, 10f, 1.5f);
            PointLight("MagazineLight", lights, new Vector3(0f, lightY, 17f), new Color(1f, 0.85f, 0.3f), 9f, 2f);
        }

        private static void BuildSuperstructure(Transform ship, FrigateMaterials m)
        {
            var super = Child("Superstructure", ship, Vector3.zero).transform;
            var floor = MainDeckY;
            var ceiling = MainDeckY + SuperHeight;
            var sill = floor + WindowSill;
            var lintel = floor + WindowTop;
            var w = SuperHalfWidth;

            WallWithDoor("AftWall", super, SuperAftZ + Wall * 0.5f, w, SuperDoorHalfWidth, floor, ceiling, m.Superstructure);
            WallWithDoor("BridgeDivider", super, SuperDividerZ, w, SuperDoorHalfWidth, floor, ceiling, m.Superstructure);

            foreach (var side in new[] { -1f, 1f })
            {
                var name = side < 0f ? "Port" : "Starboard";
                var inner = side * (w - Wall);
                var outer = side * w;
                var minX = Mathf.Min(inner, outer);
                var maxX = Mathf.Max(inner, outer);
                Box($"RadioWall{name}", super, new Vector3(minX, floor, SuperAftZ), new Vector3(maxX, ceiling, SuperDividerZ), m.Superstructure);
                Box($"BridgeWallLow{name}", super, new Vector3(minX, floor, SuperDividerZ), new Vector3(maxX, sill, SuperForeZ), m.Superstructure);
                Box($"BridgeWallHigh{name}", super, new Vector3(minX, lintel, SuperDividerZ), new Vector3(maxX, ceiling, SuperForeZ), m.Superstructure);
            }

            Box("FrontWallLow", super, new Vector3(-w, floor, SuperForeZ - Wall), new Vector3(w, sill, SuperForeZ), m.Superstructure);
            Box("FrontWallHigh", super, new Vector3(-w, lintel, SuperForeZ - Wall), new Vector3(w, ceiling, SuperForeZ), m.Superstructure);
            Box("Roof", super, new Vector3(-w, ceiling, SuperAftZ), new Vector3(w, ceiling + DeckThickness, SuperForeZ), m.Superstructure);

            FloorPatch("RadioRoomFloor", super, SuperAftZ + Wall, SuperDividerZ, m.RadioRoom, w - Wall, floor);
            FloorPatch("BridgeFloor", super, SuperDividerZ, SuperForeZ - Wall, m.Bridge, w - Wall, floor);

            // Radio console against the starboard wall (used from phase 3).
            Box("RadioConsole", super, new Vector3(w - Wall - 1.2f, floor, 1f), new Vector3(w - Wall, floor + 1f, 4f), m.RadioRoom);

            var lights = Child("Lights", super, Vector3.zero).transform;
            PointLight("BridgeLight", lights, new Vector3(0f, ceiling - 0.3f, 8.5f), new Color(0.85f, 0.92f, 1f), 9f, 1.5f);
            PointLight("RadioRoomLight", lights, new Vector3(0f, ceiling - 0.3f, 2.5f), new Color(0.6f, 1f, 0.7f), 6f, 1.5f);
        }

        private static void BuildHelm(Transform ship, ShipController controller, FrigateMaterials m)
        {
            const float consoleHeight = 1.1f;
            const float consoleZ = 10.4f;
            var consoleTop = MainDeckY + consoleHeight;

            var console = Box("HelmConsole", ship, new Vector3(0f, MainDeckY + consoleHeight * 0.5f, consoleZ),
                new Vector3(1.6f, consoleHeight, 0.7f), Quaternion.identity, m.Console);
            var station = console.AddComponent<HelmStation>();
            SetReference(station, "ship", controller);

            var gauges = Child("Gauges", ship, new Vector3(0f, consoleTop, consoleZ)).transform;

            var throttlePivot = Child("ThrottleLever", gauges, new Vector3(0.55f, 0f, 0f)).transform;
            Box("Handle", throttlePivot, new Vector3(0f, 0.2f, 0f), new Vector3(0.06f, 0.4f, 0.06f), Quaternion.identity, m.Lever, collider: false);

            var rudderNeedle = Gauge("RudderGauge", gauges, new Vector3(-0.4f, 0f, 0f), m);
            var speedNeedle = Gauge("SpeedGauge", gauges, new Vector3(0.05f, 0f, 0f), m);

            var indicators = gauges.gameObject.AddComponent<HelmIndicators>();
            SetReference(indicators, "ship", controller);
            SetReference(indicators, "throttleLever", throttlePivot);
            SetReference(indicators, "rudderNeedle", rudderNeedle);
            SetReference(indicators, "speedNeedle", speedNeedle);
        }

        private static Transform Gauge(string name, Transform parent, Vector3 position, FrigateMaterials m)
        {
            const float dialDiameter = 0.45f;
            const float dialThickness = 0.01f;
            const float needleLength = 0.2f;
            var gauge = Child(name, parent, position).transform;
            Primitive(PrimitiveType.Cylinder, "Dial", gauge, new Vector3(0f, dialThickness * 0.5f, 0f),
                new Vector3(dialDiameter, dialThickness * 0.5f, dialDiameter), Quaternion.identity, m.Dial, collider: false);
            var pivot = Child("Needle", gauge, new Vector3(0f, dialThickness * 1.5f, 0f)).transform;
            Box("Pointer", pivot, new Vector3(0f, 0f, needleLength * 0.5f), new Vector3(0.02f, 0.01f, needleLength),
                Quaternion.identity, m.Lever, collider: false);
            return pivot;
        }

        private static void BuildTurret(Transform ship, FrigateMaterials m)
        {
            const float turretZ = 18f;
            const float baseDiameter = 3.5f;
            const float baseHeight = 1.2f;
            const float barrelLength = 5f;
            var turret = Child("MainGun", ship, new Vector3(0f, MainDeckY, turretZ)).transform;
            Primitive(PrimitiveType.Cylinder, "Mount", turret, new Vector3(0f, baseHeight * 0.5f, 0f),
                new Vector3(baseDiameter, baseHeight * 0.5f, baseDiameter), Quaternion.identity, m.Superstructure);
            Box("Barrel", turret, new Vector3(0f, baseHeight * 0.7f, barrelLength * 0.5f + baseDiameter * 0.3f),
                new Vector3(0.3f, 0.3f, barrelLength), Quaternion.identity, m.Machinery);
        }

        private static void BuildBerths(GameObject ship, Transform spawnPoints)
        {
            var berths = new Object[BerthX.Length];
            for (var i = 0; i < BerthX.Length; i++)
            {
                berths[i] = Child($"Berth{i + 1}", spawnPoints, new Vector3(BerthX[i], MainDeckY, BerthZ)).transform;
            }

            SetReferences(ship.AddComponent<ShipCrewBerths>(), "berths", berths);
        }

        /// <summary>Named points at the centre of each room, for spawns, compartments and damage zones later.</summary>
        private static void BuildRoomAnchors(Transform ship)
        {
            var rooms = Child("Rooms", ship, Vector3.zero).transform;
            Child("Bridge", rooms, new Vector3(0f, MainDeckY, (SuperDividerZ + SuperForeZ) * 0.5f));
            Child("RadioRoom", rooms, new Vector3(0f, MainDeckY, (SuperAftZ + SuperDividerZ) * 0.5f));
            Child("Hall", rooms, new Vector3(0f, LowerDeckY, (EngineRoomBulkheadZ + MagazineBulkheadZ) * 0.5f));
            Child("EngineRoom", rooms, new Vector3(0f, LowerDeckY, (SternZ + EngineRoomBulkheadZ) * 0.5f));
            Child("Magazine", rooms, new Vector3(0f, LowerDeckY, (MagazineBulkheadZ + ForepeakBulkheadZ) * 0.5f));
        }

        private static void BulkheadWithDoor(string name, Transform parent, float z, Material material)
        {
            WallWithDoor(name, parent, z, InnerHalfBeam, DoorHalfWidth, LowerDeckY, DeckUndersideY, material);
        }

        private static void WallWithDoor(string name, Transform parent, float z, float halfWidth, float doorHalfWidth,
            float floor, float ceiling, Material material)
        {
            var near = z - Wall * 0.5f;
            var far = z + Wall * 0.5f;
            var wall = Child(name, parent, Vector3.zero).transform;
            Box("Port", wall, new Vector3(-halfWidth, floor, near), new Vector3(-doorHalfWidth, ceiling, far), material);
            Box("Starboard", wall, new Vector3(doorHalfWidth, floor, near), new Vector3(halfWidth, ceiling, far), material);
            Box("Lintel", wall, new Vector3(-doorHalfWidth, floor + DoorHeight, near), new Vector3(doorHalfWidth, ceiling, far), material);
        }

        private static void FloorPatch(string name, Transform parent, float aftZ, float foreZ, Material material,
            float halfWidth = InnerHalfBeam, float floorY = LowerDeckY)
        {
            const float patchThickness = 0.02f;
            const float patchLift = 0.01f;
            Box(name, parent, new Vector3(-halfWidth, floorY + patchLift - patchThickness, aftZ),
                new Vector3(halfWidth, floorY + patchLift, foreZ), material, collider: false);
        }
    }
}
