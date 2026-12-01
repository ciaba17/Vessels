using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;
using Vessels.Roles.Crew;
using static Vessels.Editor.PrototypeAssetUtility;

namespace Vessels.Editor
{
    /// <summary>
    /// Builds the first-person crew member: character controller, motor, look, input and interaction,
    /// a placeholder body that other players see, and the network components. The owner moves its own
    /// crew member (owner-authoritative network transform in ship-local space); input, camera and audio
    /// listener start disabled and are switched on only for the owner when it spawns.
    /// </summary>
    internal static class CrewMemberPrefabBuilder
    {
        private const string MainCameraTag = "MainCamera";
        private const float Height = 1.8f;
        private const float Radius = 0.35f;
        private const float StepOffset = 0.35f;
        private const float SlopeLimit = 45f;
        private const float SkinWidth = 0.04f;
        private const float EyeHeight = 1.65f;
        private const float NearClip = 0.05f;
        private const float FieldOfView = 70f;
        private const float BodyDiameter = 0.6f;
        private const float VisorWidth = 0.35f;
        private const float VisorHeight = 0.12f;
        private const float VisorDepth = 0.1f;
        private const float VisorForward = 0.27f;
        private const float CrosshairSize = 4f;

        public static GameObject Build(string prefabPath, CrewMovementConfig config, Material bodyMaterial,
            Material visorMaterial)
        {
            var root = new GameObject("CrewMember");
            try
            {
                root.AddComponent<NetworkObject>();

                var controller = root.AddComponent<CharacterController>();
                controller.height = Height;
                controller.radius = Radius;
                // The capsule rests one skin width above the floor: lifting it by that much keeps the
                // transform's origin exactly on the deck, so a crew member placed on a deck is already at rest.
                controller.center = new Vector3(0f, Height * 0.5f + SkinWidth, 0f);
                controller.stepOffset = StepOffset;
                controller.slopeLimit = SlopeLimit;
                controller.skinWidth = SkinWidth;
                controller.minMoveDistance = 0f;

                var pivot = Child("CameraPivot", root.transform, new Vector3(0f, EyeHeight, 0f));
                pivot.tag = MainCameraTag;
                var camera = pivot.AddComponent<Camera>();
                camera.nearClipPlane = NearClip;
                camera.fieldOfView = FieldOfView;
                var listener = pivot.AddComponent<AudioListener>();
                camera.enabled = false;
                listener.enabled = false;

                var bodyRenderers = BuildBody(root.transform, bodyMaterial, visorMaterial);
                var crosshair = BuildCrosshair(root.transform);

                var motor = root.AddComponent<CrewMotor>();
                var look = root.AddComponent<CrewLook>();
                var interactor = root.AddComponent<CrewInteractor>();
                var input = root.AddComponent<CrewInput>();

                SetReference(motor, "config", config);
                SetReference(look, "config", config);
                SetReference(look, "cameraPivot", pivot.transform);
                SetReference(interactor, "config", config);
                SetReference(interactor, "motor", motor);
                SetReference(interactor, "look", look);
                SetReference(interactor, "input", input);
                SetReference(input, "motor", motor);
                SetReference(input, "look", look);
                SetReference(input, "interactor", interactor);
                input.enabled = false;

                AddNetworkTransform(root);
                var presence = root.AddComponent<CrewNetworkPresence>();
                SetReferences(presence, "ownerOnly", new Object[] { input, motor, camera, listener, crosshair });
                SetReferences(presence, "body", bodyRenderers);

                EnsureFolder(System.IO.Path.GetDirectoryName(prefabPath));
                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Object[] BuildBody(Transform root, Material bodyMaterial, Material visorMaterial)
        {
            var body = Primitive(PrimitiveType.Capsule, "Body", root, new Vector3(0f, Height * 0.5f, 0f),
                new Vector3(BodyDiameter, Height * 0.5f, BodyDiameter), Quaternion.identity, bodyMaterial, collider: false);
            // Shows which way the crew member faces.
            var visor = Box("Visor", root, new Vector3(0f, EyeHeight, VisorForward),
                new Vector3(VisorWidth, VisorHeight, VisorDepth), Quaternion.identity, visorMaterial, collider: false);
            return new Object[] { body.GetComponent<Renderer>(), visor.GetComponent<Renderer>() };
        }

        /// <summary>Screen-space dot at the centre of the owner's view, for aiming at stations.</summary>
        private static Canvas BuildCrosshair(Transform root)
        {
            var canvasObject = new GameObject("Crosshair", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
            canvasObject.transform.SetParent(root, worldPositionStays: false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.enabled = false;
            var dot = new GameObject("Dot", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            dot.transform.SetParent(canvasObject.transform, worldPositionStays: false);
            ((RectTransform)dot.transform).sizeDelta = new Vector2(CrosshairSize, CrosshairSize);
            dot.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            return canvas;
        }

        /// <summary>Owner-authoritative, in the ship's space; position and heading only.</summary>
        private static void AddNetworkTransform(GameObject root)
        {
            var networkTransform = root.AddComponent<NetworkTransform>();
            networkTransform.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
            networkTransform.InLocalSpace = true;
            networkTransform.SyncRotAngleX = false;
            networkTransform.SyncRotAngleZ = false;
            networkTransform.SyncScaleX = false;
            networkTransform.SyncScaleY = false;
            networkTransform.SyncScaleZ = false;
        }
    }
}
