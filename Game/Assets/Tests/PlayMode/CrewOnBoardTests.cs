using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Vessels.Roles.Crew;
using Vessels.Roles.Stations;
using Vessels.Ship;

namespace Vessels.Tests.PlayMode
{
    /// <summary>
    /// Phase 1 acceptance: crew on board stay put while the ship manoeuvres, and can walk from the bridge
    /// to the engine room while it turns and accelerates.
    /// </summary>
    public class CrewOnBoardTests
    {
        private const string FrigatePrefabPath = "Assets/Prefabs/Ships/Frigate.prefab";
        private const string CrewPrefabPath = "Assets/Prefabs/Crew/CrewMember.prefab";
        private const string BridgeSpawnPath = "SpawnPoints/Bridge";

        private const float TimeScale = 2f;
        private const float SettleSeconds = 0.5f;
        private const float FullAhead = 1f;
        private const float HardStarboard = 1f;

        private const float MaxDriftWhileStanding = 0.02f;
        private const float ManoeuvreSeconds = 10f;
        private const float MinHeadingChangeDegrees = 10f;

        // Standing behind the helm console, looking down at its gauges.
        private static readonly Vector3 BehindHelmConsole = new Vector3(0f, 4.5f, 9f);
        private static readonly Vector2 LookDownAtConsole = new Vector2(0f, -300f);

        private const float WaypointReachedDistance = 0.4f;
        private const float WalkTimeoutSeconds = 40f;
        private const float LowerDeckHeight = 1.5f;
        private const float DeckHeightTolerance = 0.2f;

        // Bridge -> radio room -> aft deck -> ramp down -> hall -> engine room, in ship-local X/Z.
        // Mirrors the layout in FrigatePrefabBuilder.
        private static readonly Vector2[] BridgeToEngineRoom =
        {
            new Vector2(0f, 5f),
            new Vector2(0f, 2.5f),
            new Vector2(0f, -1f),
            new Vector2(-4.35f, -1.5f),
            new Vector2(-4.35f, -8.6f),
            new Vector2(-1.5f, -11f),
            new Vector2(0f, -15f),
            new Vector2(0f, -17.5f),
            new Vector2(0f, -22f),
        };

        private GameObject ship;
        private GameObject crew;
        private float previousTimeScale;

        [SetUp]
        public void SetUp()
        {
#if UNITY_EDITOR
            previousTimeScale = Time.timeScale;
            Time.timeScale = TimeScale;

            var shipPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(FrigatePrefabPath);
            var crewPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(CrewPrefabPath);
            ship = Object.Instantiate(shipPrefab, Vector3.zero, Quaternion.identity);
            var spawn = ship.transform.Find(BridgeSpawnPath);
            crew = Object.Instantiate(crewPrefab, ship.transform);
            crew.transform.SetLocalPositionAndRotation(spawn.localPosition, spawn.localRotation);
            // Tests steer the crew member directly instead of through device input.
            crew.GetComponent<CrewInput>().enabled = false;
#else
            Assert.Ignore("Needs the Editor to load prefabs.");
#endif
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = previousTimeScale;
            Object.Destroy(ship);
        }

        [UnityTest]
        public IEnumerator StandingCrewDoesNotSlideWhileShipTurnsAndAccelerates()
        {
            var controller = ship.GetComponent<ShipController>();
            yield return new WaitForSeconds(SettleSeconds);
            var startLocalPosition = crew.transform.localPosition;
            var startHeading = controller.Motion.HeadingDegrees;

            controller.SetHelmOrder(FullAhead, HardStarboard);
            yield return new WaitForSeconds(ManoeuvreSeconds);

            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(startHeading, controller.Motion.HeadingDegrees)),
                MinHeadingChangeDegrees, "Ship should have turned");
            var drift = Vector3.Distance(startLocalPosition, crew.transform.localPosition);
            Assert.Less(drift, MaxDriftWhileStanding,
                $"Crew slid {drift:F4} m on the deck, from {startLocalPosition:F4} to {crew.transform.localPosition:F4}");
        }

        [UnityTest]
        public IEnumerator CrewCanWalkFromBridgeToEngineRoomWhileShipManoeuvres()
        {
            var controller = ship.GetComponent<ShipController>();
            var motor = crew.GetComponent<CrewMotor>();
            var look = crew.GetComponent<CrewLook>();
            yield return new WaitForSeconds(SettleSeconds);

            controller.SetHelmOrder(FullAhead, HardStarboard);
            var startTime = Time.time;
            var waypoint = 0;

            while (waypoint < BridgeToEngineRoom.Length && Time.time - startTime < WalkTimeoutSeconds)
            {
                var local = crew.transform.localPosition;
                var toTarget = BridgeToEngineRoom[waypoint] - new Vector2(local.x, local.z);
                if (toTarget.magnitude < WaypointReachedDistance)
                {
                    waypoint++;
                    continue;
                }

                look.FaceLocalDirection(new Vector3(toTarget.x, 0f, toTarget.y));
                motor.SetMoveInput(Vector2.up, sprint: false);
                yield return null;
            }

            motor.SetMoveInput(Vector2.zero, sprint: false);
            Assert.AreEqual(BridgeToEngineRoom.Length, waypoint,
                $"Stuck before waypoint {waypoint} at local {crew.transform.localPosition}");
            Assert.AreEqual(LowerDeckHeight, crew.transform.localPosition.y, DeckHeightTolerance,
                "Crew should be standing on the engine room floor");
            Assert.Greater(controller.Motion.Speed, 0f, "Ship should be under way");
        }

        [UnityTest]
        public IEnumerator CrewCanManAndLeaveTheHelm()
        {
            var interactor = crew.GetComponent<CrewInteractor>();
            var motor = crew.GetComponent<CrewMotor>();
            var characterController = crew.GetComponent<CharacterController>();
            characterController.enabled = false;
            crew.transform.SetLocalPositionAndRotation(BehindHelmConsole, Quaternion.identity);
            characterController.enabled = true;
            crew.GetComponent<CrewLook>().AddLookInput(LookDownAtConsole);
            yield return null;

            interactor.Interact();

            Assert.IsInstanceOf<HelmStation>(interactor.ActiveStation);
            Assert.IsTrue(motor.MovementLocked);

            interactor.Interact();

            Assert.IsNull(interactor.ActiveStation);
            Assert.IsFalse(motor.MovementLocked);
        }
    }
}
