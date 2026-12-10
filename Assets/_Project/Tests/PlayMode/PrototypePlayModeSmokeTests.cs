using System.Collections;
using BlindProtocol.Core;
using BlindProtocol.Player;
using BlindProtocol.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.AI;
using Unity.AI.Navigation;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlindProtocol.Tests
{
    public sealed class PrototypePlayModeSmokeTests
    {
        private InputSettings.BackgroundBehavior previousBackground;
        private InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;

        // Batch mode has no focused Game view, which otherwise swallows synthesized keyboard events.
        // Network snapshots re-apply input ownership about ten times a second; that must not brake the Agent.
        [Test]
        public void ReapplyingUnblockedInputKeepsSprintVelocity()
        {
            GameObject actor = new("Sprint actor");
            new GameObject("View").AddComponent<Camera>().transform.SetParent(actor.transform);
            BlindProtocol.Player.AgentController agent = actor.AddComponent<BlindProtocol.Player.AgentController>();
            System.Reflection.FieldInfo velocity = typeof(BlindProtocol.Player.AgentController)
                .GetField("planarVelocity", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            agent.SetInputBlocked(false);
            velocity.SetValue(agent, Vector3.forward * 7f);
            agent.SetInputBlocked(false);
            Assert.AreEqual(Vector3.forward * 7f, (Vector3)velocity.GetValue(agent));
            agent.SetInputBlocked(true);
            Assert.AreEqual(Vector3.zero, (Vector3)velocity.GetValue(agent));
            Object.DestroyImmediate(actor);
        }

        [UnityTest]
        public IEnumerator PatrollingGuardSwingsItsLegsWithBothSolesNearTheFloor()
        {
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("SampleScene");
            M1LabBootstrap.SuppressMainMenu = true;
            M1LabBootstrap.EnsureBuilt();
            PrototypeGameManager manager = Object.FindAnyObjectByType<PrototypeGameManager>();
            PrototypeGuard guard = manager.Guards[0];
            Transform hip = guard.transform.Find("Guard rig/Guard hip L");
            float widest = 0f, lowestSole = float.PositiveInfinity;
            float until = Time.time + 4f;
            while (Time.time < until)
            {
                yield return null;
                widest = Mathf.Max(widest, Quaternion.Angle(hip.localRotation, Quaternion.identity));
            }
            foreach (Renderer part in guard.GetComponentsInChildren<Renderer>())
                if (part.name.StartsWith("Guard boot")) lowestSole = Mathf.Min(lowestSole, part.bounds.min.y);
            Assert.That(widest, Is.GreaterThan(12f), "The legs did not move on patrol.");
            Assert.That(lowestSole, Is.InRange(-.12f, .16f), "The guard floats above or sinks into the floor.");
            Assert.That(guard.Locomotion.Agent.speed, Is.EqualTo(manager.Difficulty.guardSpeed * .55f).Within(.01f));
        }

        [SetUp]
        public void RouteInputToTheGame()
        {
            previousBackground = InputSystem.settings.backgroundBehavior;
            previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        [TearDown]
        public void RestoreInputSettings()
        {
            InputSystem.settings.backgroundBehavior = previousBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
        }

        [UnitySetUp]
        public IEnumerator FreshMission()
        {
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("SampleScene");
            M1LabBootstrap.SuppressMainMenu = true; // Boot menu would freeze time and block Agent input for gameplay tests.
            M1LabBootstrap.EnsureBuilt();
            Object.FindAnyObjectByType<PrototypeGameManager>().ConfigureMission(2); // Existing full-loop tests simulate the second Agent identity.
            yield return null;
        }

        [UnityTest, Order(0)]
        public IEnumerator EveryMissionWingAndObservationDeckAreReachable()
        {
            PrototypeGameManager manager = Object.FindAnyObjectByType<PrototypeGameManager>();
            foreach (PrototypeDoor door in manager.Doors) door.SetOpen(true);
            yield return new WaitForSeconds(.4f);
            Assert.That(manager.Layout.Rooms.Count, Is.EqualTo(6));
            foreach (LaboratoryItemDefinition item in manager.Layout.Items)
            {
                if (item.Kind is LaboratoryItemKind.SecurityCamera or LaboratoryItemKind.Door) continue;
                Vector3 approach=item.Position+Vector3.forward*2;
                approach.y=0;
                Assert.That(NavMesh.SamplePosition(approach,out NavMeshHit end,1,NavMesh.AllAreas),Is.True,item.Id);
                NavMeshPath path=new();
                Assert.That(NavMesh.CalculatePath(manager.Layout.AgentSpawn,end.position,NavMesh.AllAreas,path),Is.True,item.Id);
                Assert.That(path.status,Is.EqualTo(NavMeshPathStatus.PathComplete),item.Id);
            }
            NavMeshPath deck=new();
            Assert.That(NavMesh.CalculatePath(manager.Layout.AgentSpawn,new Vector3(0,3,-32),NavMesh.AllAreas,deck),Is.True);
            Assert.That(deck.status,Is.EqualTo(NavMeshPathStatus.PathComplete),"Observation deck access");
        }

        [UnityTest, Order(0)]
        public IEnumerator CrouchingLowersEyeAndCannotStandUnderLowCeiling()
        {
            PrototypeGameManager manager=Object.FindAnyObjectByType<PrototypeGameManager>();
            Keyboard keyboard=InputSystem.AddDevice<Keyboard>();
            Mouse mouse=InputSystem.AddDevice<Mouse>();
            GameObject roof=null;
            try
            {
                float standing=manager.Agent.GetComponentInChildren<Camera>().transform.localPosition.y;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.C));
                InputSystem.Update();
                for(int i=0;i<20;i++) { manager.Agent.SendMessage("Update"); yield return null; }
                Assert.That(manager.Agent.IsCrouching,Is.True);
                Assert.That(manager.Agent.GetComponentInChildren<Camera>().transform.localPosition.y,Is.LessThan(standing-.3f));
                roof=GameObject.CreatePrimitive(PrimitiveType.Cube);
                roof.transform.position=manager.Agent.transform.position+Vector3.up*1.5f;
                roof.transform.localScale=new Vector3(2,.2f,2);
                Physics.SyncTransforms();
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                InputSystem.Update();
                manager.Agent.SendMessage("Update");
                Assert.That(manager.Agent.IsCrouching,Is.True,"Standing must fail under a ceiling.");
            }
            finally
            {
                if(roof!=null)Object.Destroy(roof);
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
            }
        }
        [UnityTest, Order(0)]
        public IEnumerator BootstrapCreatesPlayableAgentAndCoreWorld()
        {
            yield return null;

            PrototypeGameManager manager = Object.FindAnyObjectByType<PrototypeGameManager>();
            Assert.That(manager, Is.Not.Null);
            Assert.That(manager.Agent, Is.Not.Null);
            Assert.That(manager.Agent.GetComponent<CharacterController>(), Is.Not.Null);
            Assert.That(manager.Agent.GetComponentInChildren<Camera>(), Is.Not.Null);
            Assert.That(manager.Agent.GetComponent<AgentInteraction>(), Is.Not.Null);
            Assert.That(manager.Doors.Count, Is.EqualTo(3));
            Assert.That(manager.Computers.Count, Is.EqualTo(3));
            Assert.That(manager.Guards.Count, Is.EqualTo(4));
            Assert.That(manager.Stations.Count, Is.EqualTo(3));
            Assert.That(manager.Cameras.Count, Is.EqualTo(3));
            Assert.That(manager.Layout.Blocks.Count, Is.GreaterThan(50));
        }

        [UnityTest, Order(0)]
        public IEnumerator LowCoverHidesCrouchedAgentButNotStandingHead()
        {
            PrototypeGameManager manager=Object.FindAnyObjectByType<PrototypeGameManager>();
            PrototypeGuard guard=manager.Guards[0];
            guard.enabled=false;
            guard.Locomotion.Agent.enabled=false;
            guard.transform.SetPositionAndRotation(new Vector3(-36,1,-26),Quaternion.identity);
            CharacterController body=manager.Agent.GetComponent<CharacterController>();
            body.enabled=false;
            manager.Agent.transform.position=new Vector3(-36,0,-22);
            body.enabled=true;
            GameObject cover=GameObject.CreatePrimitive(PrimitiveType.Cube);
            cover.transform.position=new Vector3(-36,.6f,-23.2f);
            cover.transform.localScale=new Vector3(3,1.2f,.4f);
            Physics.SyncTransforms();
            Assert.That(guard.Perception.CanSeeAgent(),Is.True,"Standing head should be visible over low cover.");
            body.height=1.1f;
            body.center=Vector3.up*.55f;
            Physics.SyncTransforms();
            Assert.That(guard.Perception.CanSeeAgent(),Is.False,"Crouched body must be occluded by cover.");
            Object.Destroy(cover);
            yield return null;
        }

        [UnityTest, Order(1)]
        public IEnumerator HackerLayoutOwnsSizedScrollableControlsAndOneEventSystem()
        {
            PrototypeGameManager manager=Object.FindAnyObjectByType<PrototypeGameManager>();
            manager.ToggleHackerView();
            yield return null;
            Canvas.ForceUpdateCanvases();
            PrototypeHudPresenter hud=manager.GetComponent<PrototypeHudPresenter>();
            ScrollRect scroll=hud.HackerPanel.GetComponentInChildren<ScrollRect>();
            Assert.That(scroll,Is.Not.Null);
            Assert.That(scroll.viewport.rect.width,Is.GreaterThan(100));
            Assert.That(scroll.content.rect.height,Is.GreaterThan(300));
            Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude).Length,Is.EqualTo(1));
            foreach(Button button in scroll.content.GetComponentsInChildren<Button>())
            {
                Assert.That(button.GetComponent<RectTransform>().rect.height,Is.GreaterThan(20),button.name);
                Assert.That(button.GetComponentInChildren<TMPro.TextMeshProUGUI>().text,Is.Not.Empty,button.name);
            }
            Assert.That(hud.MapGraphic.GetComponent<CanvasRenderer>(),Is.Not.Null);
            Assert.That(hud.MapGraphic.canvasRenderer.GetMesh().vertexCount,Is.GreaterThan(100),"Tactical geometry must actually render.");
            Assert.That(manager.Agent.InputBlocked,Is.True);
        }

        [UnityTest, Order(1)]
        public IEnumerator DevelopmentRoleToggleChangesViewWithoutChangingWorldState()
        {
            yield return null;

            PrototypeGameManager manager = Object.FindAnyObjectByType<PrototypeGameManager>();
            Assert.That(manager, Is.Not.Null);
            int doorCount = manager.Doors.Count;
            Assert.That(manager.HackerView, Is.False);

            manager.ToggleHackerView();

            Assert.That(manager.HackerView, Is.True);
            Assert.That(manager.Doors.Count, Is.EqualTo(doorCount));
            manager.ToggleHackerView();
            Assert.That(manager.HackerView, Is.False);
        }

        [UnityTest, Order(2)]
        public IEnumerator AgentMovementAndInteractionAreOperational()
        {
            yield return null;

            PrototypeGameManager manager = Object.FindAnyObjectByType<PrototypeGameManager>();
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                Vector3 start = manager.Agent.transform.position;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                InputSystem.Update();
                manager.Agent.SendMessage("Update");
                Assert.That(Vector3.Distance(start, manager.Agent.transform.position), Is.GreaterThan(0.001f));

                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();
                PrototypeComputer computer = manager.Computers[0];
                computer.Interact();
                Assert.That(manager.PendingHacks.Count, Is.EqualTo(1));
                Assert.That(manager.PendingHacks[0].ComputerId, Is.EqualTo(computer.Id));
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest, Order(1)]
        public IEnumerator RoleAndMenuOwnInputWithoutMovingTheAgent()
        {
            yield return null;
            PrototypeGameManager manager = Object.FindAnyObjectByType<PrototypeGameManager>();
            if (manager.HackerView) manager.ToggleHackerView();
            manager.ToggleHackerView();
            Assert.That(manager.Agent.InputBlocked, Is.True);
            Assert.That(Cursor.lockState, Is.EqualTo(CursorLockMode.None));
            Assert.That(manager.FieldInputAllowed, Is.False);
            manager.ToggleHackerView();
            manager.SetMenuOpen(true);
            Assert.That(manager.Agent.InputBlocked, Is.True);
            manager.SetMenuOpen(false);
            Assert.That(manager.Agent.InputBlocked, Is.False);
        }

        [UnityTest, Order(3)]
        public IEnumerator ShortMissionCompletesWithoutBiometricsAndResetClearsPriorProgress()
        {
            PrototypeGameManager manager = Object.FindAnyObjectByType<PrototypeGameManager>();
            manager.ConfigureMission(1);
            foreach (PrototypeComputer computer in manager.Computers)
            {
                manager.RequestHack(computer);
                if (!manager.IsRequiredComputer(computer.Id)) continue;
                manager.SelectHack(computer);
                manager.CompleteActiveHack();
            }
            CompleteChemical(manager, manager.Stations.Find(station => station.Id == "chemical-a"));
            Assert.That(manager.RequiredPcs, Is.EqualTo(2));
            Assert.That(manager.RequiredChemicals, Is.EqualTo(1));
            Assert.That(manager.SwitchComplete, Is.False);
            Assert.That(manager.MissionComplete, Is.True);
            Assert.That(manager.TryCompleteEscape(), Is.False, "Extraction must require the exit airlock.");
            PlaceAgent(manager, manager.ExitPosition);
            Assert.That(manager.TryCompleteEscape(), Is.True);
            manager.ConfigureMission(2);
            Assert.That(manager.RequiredChemicals, Is.EqualTo(3));
            Assert.That(manager.CompletedPcs, Is.Zero);
            Assert.That(manager.CompletedChemicals, Is.Zero);
            Assert.That(manager.EscapeActive, Is.False);
            Assert.That(manager.RedAlert, Is.False);
            Assert.That(manager.PendingHacks.Count, Is.Zero);
            yield return null;
        }

        [UnityTest, Order(3)]
        public IEnumerator CompleteOfflineObjectiveLoopCannotLoseOrDuplicateProgress()
        {
            yield return null;

            PrototypeGameManager manager = Object.FindAnyObjectByType<PrototypeGameManager>();
            for (int index = 0; index < manager.Computers.Count; index++)
            {
                PrototypeComputer computer = manager.Computers[index];
                manager.RequestHack(computer, $"agent-{index + 1}");
                manager.SelectHack(computer);
                manager.CompleteActiveHack();
                manager.CompleteActiveHack();
            }

            Assert.That(manager.CompletedPcs, Is.EqualTo(manager.RequiredPcs));
            CompleteChemical(manager, manager.Stations.Find(station => station.Id == "chemical-a"));
            CompleteChemical(manager, manager.Stations.Find(station => station.Id == "chemical-b"));

            manager.ActivateConsole(true, "agent-1");
            manager.ActivateConsole(false, "agent-2");
            Assert.That(manager.SwitchComplete, Is.True);
            CompleteChemical(manager, manager.Stations.Find(station => station.Id == "chemical-special"));

            Assert.That(manager.CompletedChemicals, Is.EqualTo(manager.RequiredChemicals));
            Assert.That(manager.MissionComplete, Is.True);
            Assert.That(manager.EscapeActive, Is.True,"Successful objectives must begin extraction without intentional container breakage.");
        }

        [UnityTest, Order(4)]
        public IEnumerator PhaseTwoNavigationRolesNoiseAndRedAlertAreOperational()
        {
            yield return null;

            PrototypeGameManager manager = Object.FindAnyObjectByType<PrototypeGameManager>();
            NavMeshSurface surface = Object.FindAnyObjectByType<NavMeshSurface>();
            Assert.That(surface, Is.Not.Null);
            Assert.That(surface.navMeshData, Is.Not.Null);
            Assert.That(manager.Guards.Count, Is.EqualTo(4));

            System.Collections.Generic.HashSet<GuardRole> roles = new();
            foreach (PrototypeGuard guard in manager.Guards)
            {
                roles.Add(guard.Role);
                Assert.That(guard.Locomotion.Agent.isOnNavMesh, Is.True, guard.DisplayName);
                Assert.That(guard.Locomotion.Agent.speed, Is.LessThan(manager.Agent.WalkSpeed));
                NavMeshPath path = new();
                Assert.That(guard.Locomotion.Agent.CalculatePath(guard.PatrolPath[1], path), Is.True, guard.DisplayName);
                Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete), guard.DisplayName);
            }
            Assert.That(roles.Count, Is.EqualTo(4));

            PrototypeGuard noiseTarget = manager.Guards[0];
            noiseTarget.HearNoise(noiseTarget.transform.position, 1f);
            Assert.That(noiseTarget.State, Is.EqualTo(GuardState.Investigating));

            PrototypeDoor door = manager.Doors[0];
            NavMeshObstacle obstacle = door.GetComponent<NavMeshObstacle>();
            Assert.That(obstacle.carving, Is.True);
            Assert.That(obstacle.enabled, Is.True);
            door.Toggle();
            Assert.That(obstacle.enabled, Is.False);

            manager.ReportIncident(AlertIncidentType.ChemicalBreakage);
            manager.ReportIncident(AlertIncidentType.ChemicalBreakage);
            manager.ReportIncident(AlertIncidentType.ChemicalBreakage);
            Assert.That(manager.RedAlert, Is.True);
            Assert.That(manager.RedAlertFeedbackActive, Is.True);
            Assert.That(manager.Guards, Has.All.Matches<PrototypeGuard>(guard => guard.State == GuardState.RedAlert));

            foreach (PrototypeGuard guard in manager.Guards)
                Assert.That(guard.PreviewDestination(), Is.Not.EqualTo(manager.Agent.transform.position), "Unseen Agents must not be tracked through walls.");
            PrototypeGuard specialist = manager.Guards.Find(guard => guard.Role == GuardRole.PatrolSpecialist);
            Assert.That(manager.EscapeActive, Is.True);
            Assert.That(specialist.PreviewDestination(), Is.Not.EqualTo(manager.Agent.transform.position));
        }

        [UnityTest, Order(5)]
        public IEnumerator PhaseThreeHackerUiDegradationAndEscapeLoopAreOperational()
        {
            yield return null;

            PrototypeGameManager manager = Object.FindAnyObjectByType<PrototypeGameManager>();
            PrototypeHudPresenter presenter = manager.GetComponent<PrototypeHudPresenter>();
            Assert.That(presenter, Is.Not.Null);
            Assert.That(Object.FindAnyObjectByType<Canvas>(), Is.Not.Null);
            Assert.That(Object.FindAnyObjectByType<EventSystem>(), Is.Not.Null);
            Assert.That(presenter.FieldPanel.activeSelf, Is.True);
            Assert.That(presenter.HackerPanel.activeSelf, Is.False);

            manager.ToggleHackerView();
            yield return null;
            Assert.That(presenter.FieldPanel.activeSelf, Is.False);
            Assert.That(presenter.HackerPanel.activeSelf, Is.True);
            Assert.That(presenter.MapGraphic, Is.Not.Null);
            int previousCamera = presenter.SelectedCameraIndex;
            presenter.SelectNextCamera();
            Assert.That(presenter.SelectedCameraIndex, Is.Not.EqualTo(previousCamera));

            manager.ReportIncident(AlertIncidentType.ChemicalBreakage);
            manager.ReportIncident(AlertIncidentType.ChemicalBreakage);
            manager.ReportIncident(AlertIncidentType.ChemicalBreakage);
            Assert.That(manager.EscapeActive, Is.True);
            Assert.That(manager.GetCameraAvailability(0).Operational, Is.False);
            Assert.That(manager.GetCameraAvailability(1).Operational, Is.True);
            Assert.That(manager.Guards.Find(guard => guard.Role == GuardRole.PatrolSpecialist).PreviewDestination(), Is.Not.EqualTo(manager.Agent.transform.position));

            PrototypeDoor first = manager.Doors[0];
            Assert.That(manager.ControlDoorFromHacker(first), Is.EqualTo(DoorControlResult.Success));
            Assert.That(manager.ControlDoorFromHacker(first), Is.EqualTo(DoorControlResult.Cooldown));
            Assert.That(manager.ControlDoorFromHacker(manager.Doors[1]), Is.EqualTo(DoorControlResult.Success));
            bool thirdDoorWasOpen = manager.Doors[2].IsOpen;
            Assert.That(manager.ControlDoorFromHacker(manager.Doors[2]), Is.EqualTo(DoorControlResult.TemporaryFailure));
            Assert.That(manager.Doors[2].IsOpen, Is.EqualTo(thirdDoorWasOpen));

            foreach (PrototypeComputer computer in manager.Computers)
            {
                manager.RequestHack(computer, "agent-1");
                manager.SelectHack(computer);
                manager.CompleteActiveHack();
            }
            CompleteChemical(manager, manager.Stations.Find(station => station.Id == "chemical-a"));
            CompleteChemical(manager, manager.Stations.Find(station => station.Id == "chemical-b"));
            manager.ActivateConsole(true, "agent-1");
            manager.ActivateConsole(false, "agent-2");
            CompleteChemical(manager, manager.Stations.Find(station => station.Id == "chemical-special"));

            // BP-05: objectives alone are not enough; the Agent must go through the exit airlock.
            PlaceAgent(manager, manager.ExtractionPosition);
            Assert.That(manager.AgentThroughExit, Is.False);
            Assert.That(manager.TryCompleteEscape(), Is.False, "Standing on the delivery pad is not an escape.");
            Assert.That(manager.EscapeComplete, Is.False);

            PlaceAgent(manager, manager.ExitPosition);
            Assert.That(manager.AgentThroughExit, Is.True);
            Assert.That(manager.TryCompleteEscape(), Is.True);
            Assert.That(manager.EscapeComplete, Is.True);
            Assert.That(manager.MissionFailed, Is.False, "A completed escape must not fail afterwards.");
            Assert.That(manager.TryCompleteEscape(), Is.False, "Completion triggers once.");
            Assert.That(manager.Guards, Has.All.Matches<PrototypeGuard>(guard => guard.Locomotion.Agent.isStopped));
        }

        [UnityTest, Order(6)]
        public IEnumerator SequenceLockGatesEveryTerminalHack()
        {
            yield return null;
            PrototypeGameManager manager = Object.FindAnyObjectByType<PrototypeGameManager>();
            manager.ConfigureMission(1);
            PrototypeComputer first = manager.Computers.Find(item => item.Id == "pc-alpha");
            PrototypeComputer second = manager.Computers.Find(item => item.Id == "pc-beta");

            Assert.That(manager.BeginHackPuzzle(first), Is.False, "No request means no lock.");
            manager.RequestHack(first);
            manager.RequestHack(second);
            Assert.That(manager.BeginHackPuzzle(first), Is.True);
            Assert.That(manager.BeginHackPuzzle(second), Is.False, "Only one lock at a time.");
            Assert.That(manager.ActiveHack, Is.Null, "The hack must not start before the lock is solved.");

            PuzzleSymbol wrong = (PuzzleSymbol)(((int)manager.Puzzle.Code[0] + 1) % HackingPuzzleState.SymbolCount);
            Assert.That(manager.SubmitPuzzleSymbol(wrong), Is.EqualTo(PuzzleResult.Wrong));
            Assert.That(manager.ActiveHack, Is.Null);

            SolveLock(manager);
            Assert.That(manager.ActiveHack, Is.EqualTo(first));
            Assert.That(manager.BeginHackPuzzle(second), Is.False, "A running hack keeps the next request queued.");
            manager.CompleteActiveHack();
            Assert.That(first.Completed, Is.True);

            // Failing the same lock repeatedly drops the request, so it cannot loop forever.
            float alertBefore = manager.Alert;
            for (int failure = 0; failure < HackingPuzzleState.MaxFailedLocks; failure++)
            {
                Assert.That(manager.BeginHackPuzzle(second), Is.True, "attempt " + failure);
                PuzzleSymbol bad = (PuzzleSymbol)(((int)manager.Puzzle.Code[0] + 1) % HackingPuzzleState.SymbolCount);
                for (int mistake = 0; mistake < HackingPuzzleState.MaxMistakes; mistake++) manager.SubmitPuzzleSymbol(bad);
                Assert.That(manager.Puzzle.Active, Is.False);
            }
            Assert.That(manager.GetQueuePosition(second.Id), Is.Zero);
            Assert.That(manager.Alert, Is.GreaterThan(alertBefore));
            Assert.That(second.Completed, Is.False);
        }

        [UnityTest, Order(7)]
        public IEnumerator ExitAirlockOpensThenFinalExtractionShowsVictoryAndReplayResets()
        {
            yield return null;
            PrototypeGameManager manager = Object.FindAnyObjectByType<PrototypeGameManager>();
            manager.ConfigureMission(1);
            Vector3 outside = manager.ExitDoor.transform.position;
            outside.y = 0f;
            Vector3 approach = outside + Vector3.forward * 1.2f;

            PlaceAgent(manager, approach);
            WalkSouth(manager, 2.4f);
            Assert.That(manager.AgentThroughExit, Is.False, "The locked door must block the Agent.");
            Assert.That(manager.Agent.transform.position.z, Is.GreaterThan(outside.z));

            CompleteShortObjectives(manager);
            yield return null;
            Assert.That(manager.ExitDoor.IsOpen, Is.True);
            Assert.That(manager.EscapeComplete, Is.False);
            Assert.That(GameObject.Find("VictoryPanel"), Is.Null);

            PlaceAgent(manager, approach);
            WalkSouth(manager, 2.4f);
            Assert.That(manager.AgentThroughExit, Is.True, "The open door must let the Agent walk through.");
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(manager.EscapeComplete, Is.True, "Walking through completes the mission without a key press.");
            Assert.That(manager.CampaignComplete, Is.True);
            Assert.That(manager.MissionFailed, Is.False);
            Assert.That(GameObject.Find("VictoryPanel"), Is.Not.Null);

            manager.ReplayCampaign();
            yield return new WaitForSecondsRealtime(.25f);
            manager = Object.FindAnyObjectByType<PrototypeGameManager>();
            Assert.That(manager.EscapeComplete, Is.False);
            Assert.That(manager.CampaignComplete, Is.False);
            Assert.That(manager.CompletedPcs, Is.Zero);
            Assert.That(GameObject.Find("VictoryPanel"), Is.Null);
        }

        private static void CompleteShortObjectives(PrototypeGameManager manager)
        {
            foreach (PrototypeComputer computer in manager.Computers)
            {
                if (!manager.IsRequiredComputer(computer.Id)) continue;
                manager.RequestHack(computer);
                Assert.That(manager.BeginHackPuzzle(computer), Is.True);
                SolveLock(manager);
                manager.CompleteActiveHack();
            }
            CompleteChemical(manager, manager.Stations.Find(station => station.Id == "chemical-a"));
            Assert.That(manager.MissionComplete, Is.True);
        }

        private static void SolveLock(PrototypeGameManager manager)
        {
            PuzzleSymbol[] code = new PuzzleSymbol[HackingPuzzleState.Length];
            for (int index = 0; index < code.Length; index++) code[index] = manager.Puzzle.Code[index];
            foreach (PuzzleSymbol symbol in code) manager.SubmitPuzzleSymbol(symbol);
        }

        private static void WalkSouth(PrototypeGameManager manager, float distance)
        {
            CharacterController body = manager.Agent.GetComponent<CharacterController>();
            for (float walked = 0f; walked < distance; walked += .1f) body.Move(new Vector3(0f, -.02f, -.1f));
            Physics.SyncTransforms();
        }

        private static void PlaceAgent(PrototypeGameManager manager, Vector3 position)
        {
            CharacterController body = manager.Agent.GetComponent<CharacterController>();
            body.enabled = false;
            manager.Agent.transform.position = position;
            body.enabled = true;
            Physics.SyncTransforms();
        }
        private static void CompleteChemical(PrototypeGameManager manager, PrototypeChemicalStation station)
        {
            if (manager.HackerView) manager.ToggleHackerView();
            manager.StartChemical(station);
            Assert.That(manager.GetRecipeForHacker(station), Is.Empty, "Recipe leaked to the Field Agent view.");

            manager.ToggleHackerView();
            manager.ConfirmChemical(station);
            ChemicalReagent[] recipe = new ChemicalReagent[manager.GetRecipeForHacker(station).Count];
            for (int index = 0; index < recipe.Length; index++) recipe[index] = manager.GetRecipeForHacker(station)[index];
            manager.ToggleHackerView();

            foreach (ChemicalReagent reagent in recipe) manager.SubmitChemicalInput(station, reagent);
            manager.PickUpChemical(station);
            manager.DeliverChemical();
            manager.DeliverChemical();
            Assert.That(station.Completed, Is.True);
        }
    }
}
