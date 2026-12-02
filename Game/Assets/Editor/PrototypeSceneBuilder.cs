using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Vessels.Core.Sea;
using Vessels.Networking;
using Vessels.Roles.Crew;
using Vessels.Ship.Movement;
using Vessels.Ship.Networking;
using static Vessels.Editor.PrototypeAssetUtility;

namespace Vessels.Editor
{
    /// <summary>
    /// Regenerates the prototype content: configs (only created if missing, so tuning is kept), the UI
    /// string table (entries only added if missing), materials, the frigate and crew member prefabs, and
    /// the Main scene: sea, frigate, standby camera, network manager and connect menu.
    /// </summary>
    public static class PrototypeSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";
        private const string ConfigFolder = "Assets/Config";
        private const string MaterialFolder = "Assets/Art/Materials";
        private const string FrigatePrefabPath = "Assets/Prefabs/Ships/Frigate.prefab";
        private const string CrewPrefabPath = "Assets/Prefabs/Crew/CrewMember.prefab";
        private const string NetworkPrefabsPath = "Assets/DefaultNetworkPrefabs.asset";

        private const string SeaName = "Sea";
        private const string SeaFarName = "FarSea";
        private const string StandbyCameraName = "StandbyCamera";
        private const string NetworkManagerName = "NetworkManager";
        private const string MainCameraTag = "MainCamera";

        // Names of objects from earlier versions of the scene, removed on rebuild.
        private static readonly string[] LegacyObjectNames = { "Main Camera", "Crosshair" };

        private const float FarSeaSize = 4000f;
        private const float PlaneMeshSize = 10f;
        private const float FarSeaClearance = 0.05f;

        // Standby view: off the frigate's starboard quarter, looking at the bridge.
        private static readonly Vector3 StandbyCameraPosition = new Vector3(38f, 18f, -42f);
        private static readonly Vector3 StandbyCameraTarget = new Vector3(0f, 5f, 4f);

        [MenuItem("Vessels/Build Prototype")]
        public static void BuildAll()
        {
            // Open the scene first: opening it later unloads the assets created below and drops references.
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var sea = LoadOrCreate<SeaConfig>($"{ConfigFolder}/SeaConfig.asset");
            var movement = LoadOrCreate<ShipMovementConfig>($"{ConfigFolder}/FrigateMovement.asset");
            var waveMotion = LoadOrCreate<ShipWaveMotionConfig>($"{ConfigFolder}/FrigateWaveMotion.asset");
            var shipNetwork = LoadOrCreate<ShipNetworkConfig>($"{ConfigFolder}/ShipNetwork.asset");
            var crew = LoadOrCreate<CrewMovementConfig>($"{ConfigFolder}/CrewMovement.asset");
            var session = LoadOrCreate<SessionConfig>($"{ConfigFolder}/Session.asset");
            UiStrings.EnsureTable();

            var materials = FrigateMaterials.CreateOrUpdate(MaterialFolder);
            var seaMaterial = LitMaterial(MaterialFolder, "Sea", new Color(0.04f, 0.18f, 0.3f), 0.9f);
            var crewBody = LitMaterial(MaterialFolder, "CrewBody", new Color(0.2f, 0.3f, 0.45f), 0.3f);
            var crewVisor = LitMaterial(MaterialFolder, "CrewVisor", new Color(0.95f, 0.75f, 0.2f), 0.6f);

            var frigatePrefab = FrigatePrefabBuilder.Build(FrigatePrefabPath, movement, waveMotion, sea, shipNetwork,
                materials);
            var crewPrefab = CrewMemberPrefabBuilder.Build(CrewPrefabPath, crew, crewBody, crewVisor);
            AssetDatabase.SaveAssets();

            BuildScene(scene, frigatePrefab, crewPrefab, sea, seaMaterial, session);
        }

        private static void BuildScene(Scene scene, GameObject frigatePrefab, GameObject crewPrefab, SeaConfig sea,
            Material seaMaterial, SessionConfig sessionConfig)
        {
            var generated = new[]
            {
                SeaName, frigatePrefab.name, StandbyCameraName, NetworkManagerName, ConnectMenuBuilder.CanvasName,
                ConnectMenuBuilder.EventSystemName,
            };
            foreach (var name in generated)
            {
                DestroyIfPresent(name);
            }

            foreach (var name in LegacyObjectNames)
            {
                DestroyIfPresent(name);
            }

            BuildSea(sea, seaMaterial);
            PrefabUtility.InstantiatePrefab(frigatePrefab, scene);
            BuildStandbyCamera();
            var session = BuildNetworkManager(crewPrefab, sessionConfig);
            ConnectMenuBuilder.Build(session);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void DestroyIfPresent(string name)
        {
            var existing = GameObject.Find(name);
            if (existing != null)
            {
                Object.DestroyImmediate(existing);
            }
        }

        private static void BuildSea(SeaConfig sea, Material seaMaterial)
        {
            var seaObject = new GameObject(SeaName);
            seaObject.AddComponent<MeshFilter>();
            seaObject.AddComponent<MeshRenderer>().sharedMaterial = seaMaterial;
            var surface = seaObject.AddComponent<SeaSurface>();
            SetReference(surface, "sea", sea);

            // Flat plane to the horizon, just below the lowest trough so it never shows through the waves.
            var farY = -WaveField.MaxAmplitude(sea.Waves) - FarSeaClearance;
            var farScale = FarSeaSize / PlaneMeshSize;
            Primitive(PrimitiveType.Plane, SeaFarName, seaObject.transform, new Vector3(0f, farY, 0f),
                new Vector3(farScale, 1f, farScale), Quaternion.identity, seaMaterial, collider: false);
        }

        private static void BuildStandbyCamera()
        {
            var cameraObject = new GameObject(StandbyCameraName) { tag = MainCameraTag };
            cameraObject.transform.SetPositionAndRotation(StandbyCameraPosition,
                Quaternion.LookRotation(StandbyCameraTarget - StandbyCameraPosition));
            var view = cameraObject.AddComponent<Camera>();
            var listener = cameraObject.AddComponent<AudioListener>();
            var standby = cameraObject.AddComponent<StandbyCamera>();
            SetReference(standby, "view", view);
            SetReference(standby, "listener", listener);
        }

        private static SessionLauncher BuildNetworkManager(GameObject crewPrefab, SessionConfig sessionConfig)
        {
            var managerObject = new GameObject(NetworkManagerName);
            var transport = managerObject.AddComponent<UnityTransport>();
            var network = managerObject.AddComponent<NetworkManager>();
            network.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                ConnectionApproval = true,
                EnableSceneManagement = true,
            };

            var prefabs = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(NetworkPrefabsPath);
            if (prefabs == null)
            {
                throw new System.InvalidOperationException(
                    $"Netcode's generated prefab list is missing at {NetworkPrefabsPath}");
            }

            network.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(prefabs);

            var session = managerObject.AddComponent<SessionLauncher>();
            SetReference(session, "network", network);
            SetReference(session, "transport", transport);
            SetReference(session, "config", sessionConfig);

            var spawner = managerObject.AddComponent<CrewSpawner>();
            SetReference(spawner, "network", network);
            SetReference(spawner, "crewPrefab", crewPrefab.GetComponent<NetworkObject>());

            SetReference(managerObject.AddComponent<NetworkSeaClock>(), "network", network);
            return session;
        }
    }
}
