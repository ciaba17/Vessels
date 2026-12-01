using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Vessels.Core.Sea;
using Vessels.Roles.Crew;
using Vessels.Ship.Movement;
using static Vessels.Editor.PrototypeAssetUtility;

namespace Vessels.Editor
{
    /// <summary>
    /// Regenerates the phase 1 prototype content: configs (only created if missing, so tuning is kept),
    /// materials, the frigate and crew member prefabs, and the Main scene layout.
    /// </summary>
    public static class PrototypeSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";
        private const string ConfigFolder = "Assets/Config";
        private const string MaterialFolder = "Assets/Art/Materials";
        private const string FrigatePrefabPath = "Assets/Prefabs/Ships/Frigate.prefab";
        private const string CrewPrefabPath = "Assets/Prefabs/Crew/CrewMember.prefab";

        private const string SeaName = "Sea";
        private const string SeaFarName = "FarSea";
        private const string CrosshairName = "Crosshair";
        private const string LegacyCameraName = "Main Camera";
        private const string BridgeSpawnPath = "SpawnPoints/Bridge";

        private const float FarSeaSize = 4000f;
        private const float PlaneMeshSize = 10f;
        private const float FarSeaClearance = 0.05f;
        private const float CrosshairSize = 4f;

        [MenuItem("Vessels/Build Phase 1 Prototype")]
        public static void BuildAll()
        {
            // Open the scene first: opening it later unloads the assets created below and drops references.
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var sea = LoadOrCreate<SeaConfig>($"{ConfigFolder}/SeaConfig.asset");
            var movement = LoadOrCreate<ShipMovementConfig>($"{ConfigFolder}/FrigateMovement.asset");
            var waveMotion = LoadOrCreate<ShipWaveMotionConfig>($"{ConfigFolder}/FrigateWaveMotion.asset");
            var crew = LoadOrCreate<CrewMovementConfig>($"{ConfigFolder}/CrewMovement.asset");

            var materials = FrigateMaterials.CreateOrUpdate(MaterialFolder);
            var seaMaterial = LitMaterial(MaterialFolder, "Sea", new Color(0.04f, 0.18f, 0.3f), 0.9f);

            var frigatePrefab = FrigatePrefabBuilder.Build(FrigatePrefabPath, movement, waveMotion, sea, materials);
            var crewPrefab = CrewMemberPrefabBuilder.Build(CrewPrefabPath, crew);
            AssetDatabase.SaveAssets();

            BuildScene(scene, frigatePrefab, crewPrefab, sea, seaMaterial);
        }

        private static void BuildScene(
            Scene scene, GameObject frigatePrefab, GameObject crewPrefab, SeaConfig sea, Material seaMaterial)
        {
            foreach (var name in new[] { LegacyCameraName, SeaName, frigatePrefab.name, CrosshairName })
            {
                var existing = GameObject.Find(name);
                if (existing != null)
                {
                    Object.DestroyImmediate(existing);
                }
            }

            BuildSea(sea, seaMaterial);

            var frigate = (GameObject)PrefabUtility.InstantiatePrefab(frigatePrefab, scene);
            var spawn = frigate.transform.Find(BridgeSpawnPath);
            var crew = (GameObject)PrefabUtility.InstantiatePrefab(crewPrefab, frigate.transform);
            crew.transform.SetLocalPositionAndRotation(spawn.localPosition, spawn.localRotation);

            BuildCrosshair();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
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

        private static void BuildCrosshair()
        {
            var canvasObject = new GameObject(CrosshairName, typeof(Canvas), typeof(CanvasScaler));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var dot = new GameObject("Dot", typeof(RectTransform), typeof(Image));
            dot.transform.SetParent(canvasObject.transform, worldPositionStays: false);
            var rect = (RectTransform)dot.transform;
            rect.sizeDelta = new Vector2(CrosshairSize, CrosshairSize);
            dot.GetComponent<Image>().raycastTarget = false;
        }
    }
}
