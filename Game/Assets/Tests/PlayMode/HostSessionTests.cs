using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Vessels.Networking;
using Vessels.Roles.Crew;
using Vessels.Roles.Stations;
using Vessels.Ship;

namespace Vessels.Tests.PlayMode
{
    /// <summary>
    /// Phase 2, server side, in one process: a host in the real Main scene gets its crew member on a
    /// berth of the frigate, parented to it, and mans the helm through the server-validated station flow.
    /// Clients joining from other processes are covered by the manual test in README.md.
    /// </summary>
    public class HostSessionTests
    {
        private const string MainScene = "Main";
        private const ushort TestPort = 7790;
        private const float SpawnTimeoutSeconds = 5f;
        private const float BerthTolerance = 0.1f;
        private const float HelmSeconds = 1f;

        // Standing behind the helm console, looking down at its gauges (as in CrewOnBoardTests).
        private static readonly Vector3 BehindHelmConsole = new Vector3(0f, 4.5f, 9f);
        private static readonly Vector2 LookDownAtConsole = new Vector2(0f, -300f);

        private Keyboard keyboard;
        private readonly List<InputDevice> disabledDevices = new List<InputDevice>();
        private InputSettings.EditorInputBehaviorInPlayMode previousInputBehavior;
        private InputSettings.BackgroundBehavior previousBackgroundBehavior;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return SceneManager.LoadSceneAsync(MainScene);
            // Test runs usually leave the Game view, or the whole Editor, unfocused: either would otherwise
            // swallow the test keyboard's input.
            previousInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            previousBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;

            // Only the test keyboard drives the game: real devices are switched off for the test.
            foreach (var device in InputSystem.devices.Where(device => device.enabled).ToArray())
            {
                InputSystem.DisableDevice(device);
                disabledDevices.Add(device);
            }

            keyboard = InputSystem.AddDevice<Keyboard>();
            // A device added while the Editor is unfocused can start disabled.
            InputSystem.EnableDevice(keyboard);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputSystem.settings.editorInputBehaviorInPlayMode = previousInputBehavior;
            InputSystem.settings.backgroundBehavior = previousBackgroundBehavior;
            InputSystem.RemoveDevice(keyboard);
            foreach (var device in disabledDevices.Where(device => device.added))
            {
                InputSystem.EnableDevice(device);
            }

            disabledDevices.Clear();
            var network = NetworkManager.Singleton;
            if (network != null)
            {
                network.Shutdown();
                yield return null;
                Object.Destroy(network.gameObject);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator HostCrewSpawnsOnABerthAndCanSteer()
        {
            var session = Object.FindAnyObjectByType<SessionLauncher>();
            var ship = Object.FindAnyObjectByType<ShipController>();
            var network = NetworkManager.Singleton;

            Assert.IsTrue(session.StartHost(TestPort));
            Assert.AreEqual(SessionStatus.Hosting, session.Status);

            var deadline = Time.realtimeSinceStartup + SpawnTimeoutSeconds;
            while (network.LocalClient?.PlayerObject == null && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            var crew = network.LocalClient?.PlayerObject;
            Assert.IsNotNull(crew, "Host crew member did not spawn");
            Assert.AreEqual(ship.transform, crew.transform.parent, "Crew member should be parented to the ship");
            var berth = ship.GetComponent<ShipCrewBerths>().GetLocalPose(0);
            Assert.Less(Vector3.Distance(berth.position, crew.transform.localPosition), BerthTolerance,
                "Crew member should stand on the first berth");
            Assert.IsTrue(crew.GetComponentInChildren<Camera>().enabled, "Owner's camera should be on");
            Assert.IsTrue(crew.GetComponent<CrewInput>().enabled, "Owner's input should be on");

            // Walk up to the helm and man it.
            var controller = crew.GetComponent<CharacterController>();
            controller.enabled = false;
            crew.transform.SetLocalPositionAndRotation(BehindHelmConsole, Quaternion.identity);
            controller.enabled = true;
            crew.GetComponent<CrewLook>().AddLookInput(LookDownAtConsole);
            yield return null;

            var interactor = crew.GetComponent<CrewInteractor>();
            interactor.Interact();
            yield return null;
            Assert.IsInstanceOf<HelmStation>(interactor.ActiveStation, "Server should have granted the helm");

            // Hold W (throttle up) at the helm.
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return new WaitForSeconds(HelmSeconds);
            var input = crew.GetComponent<CrewInput>();
            var diagnostics = $"keyboard enabled {keyboard.enabled}, W pressed {keyboard.wKey.isPressed}, " +
                              $"throttle input {input.HelmThrottle}, focused {Application.isFocused}, " +
                              $"station {interactor.ActiveStation}";
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;

            Assert.Greater(ship.Helm.Throttle, 0f, $"Throttle should have moved ahead ({diagnostics})");

            interactor.Interact();
            yield return null;
            Assert.IsNull(interactor.ActiveStation, "Helm should have been released");
        }
    }
}
