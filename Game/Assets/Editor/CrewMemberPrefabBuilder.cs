using UnityEditor;
using UnityEngine;
using Vessels.Roles.Crew;
using static Vessels.Editor.PrototypeAssetUtility;

namespace Vessels.Editor
{
    /// <summary>Builds the first-person crew member: character controller, motor, look, input and interaction.</summary>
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

        public static GameObject Build(string prefabPath, CrewMovementConfig config)
        {
            var root = new GameObject("CrewMember");
            try
            {
                var controller = root.AddComponent<CharacterController>();
                controller.height = Height;
                controller.radius = Radius;
                controller.center = new Vector3(0f, Height * 0.5f, 0f);
                controller.stepOffset = StepOffset;
                controller.slopeLimit = SlopeLimit;
                controller.skinWidth = SkinWidth;
                controller.minMoveDistance = 0f;

                var pivot = Child("CameraPivot", root.transform, new Vector3(0f, EyeHeight, 0f));
                pivot.tag = MainCameraTag;
                var camera = pivot.AddComponent<Camera>();
                camera.nearClipPlane = NearClip;
                camera.fieldOfView = FieldOfView;
                pivot.AddComponent<AudioListener>();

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

                EnsureFolder(System.IO.Path.GetDirectoryName(prefabPath));
                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
