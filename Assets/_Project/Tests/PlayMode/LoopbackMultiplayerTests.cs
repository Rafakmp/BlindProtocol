using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using BlindProtocol.Core;
using BlindProtocol.Multiplayer;
using NUnit.Framework;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace BlindProtocol.Tests
{
    // The game hosts as the Hacker; a bare network client in the same process plays the Field Agent
    // over the loopback adapter. This covers host authority and the wire format. It does not cover
    // Relay, a second computer, or how the game itself renders a snapshot as a client.
    public sealed class LoopbackMultiplayerTests
    {
        private const ushort Port = 17877;
        private PrototypeGameManager manager;
        private MultiplayerSessionController session;
        private NetworkManager client;
        private GameplaySnapshot latest;
        private uint sequence;

        [UnitySetUp]
        public IEnumerator Boot()
        {
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("SampleScene");
            M1LabBootstrap.SuppressMainMenu = true;
            M1LabBootstrap.EnsureBuilt();
            manager = Object.FindAnyObjectByType<PrototypeGameManager>();
            session = Object.FindAnyObjectByType<MultiplayerSessionController>();
            latest = null;
            sequence = 0;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Shutdown()
        {
            Time.timeScale = 1f;
            if (client != null)
            {
                client.Shutdown();
                yield return Wait(() => client == null || !client.ShutdownInProgress, "client shutdown");
                Object.Destroy(client.gameObject);
            }
            if (session != null && session.HasSession) session.Leave();
            yield return new WaitForSecondsRealtime(.3f);
            if (NetworkManager.Singleton != null) Object.Destroy(NetworkManager.Singleton.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator HostRunsAFullMatchForARemoteAgentAndReopensTheLobby()
        {
            session.HostLan(Port);
            yield return Wait(() => session.IsOnline && session.IsHost && !session.IsBusy, "host start: " + session.Status);
            yield return ConnectAgent();

            // Both players, including the host, ready up before the match can start.
            Send(MultiplayerCommandType.Ready, value: 1);
            yield return Wait(() => latest.Authority.Players.Any(player => player.Role == MultiplayerRole.Agent && player.Ready), "agent ready");
            Assert.That(session.CanStart, Is.False, "The host is not ready yet.");
            session.SetReady(true);
            Assert.That(session.CanStart, Is.True);
            session.StartMatch();
            yield return Wait(() => latest.Authority.Phase == MultiplayerSessionPhase.Running, "match running");
            foreach (PrototypeGuard guard in manager.Guards) guard.enabled = false;
            string agentId = latest.LocalAgentId;
            uint firstRevision = Pose(agentId).CorrectionRevision;

            // The remote Agent's terminal request reaches the host and comes back in the snapshot.
            PrototypeComputer alpha = manager.Computers.Find(item => item.Id == "pc-alpha");
            MoveAgent(agentId, alpha.transform.position);
            Send(MultiplayerCommandType.RequestHack, alpha.Id);
            yield return Wait(() => latest.PendingHackIds != null && latest.PendingHackIds.Contains(alpha.Id), "queued hack in snapshot");

            Send(MultiplayerCommandType.SelectHack, alpha.Id);
            yield return new WaitForSecondsRealtime(.4f);
            Assert.That(manager.ActiveHack, Is.Null, "An Agent cannot start a hack for the Hacker.");

            Assert.That(manager.BeginHackPuzzle(alpha), Is.True);
            yield return Wait(() => latest.PuzzleComputerId == alpha.Id, "sequence lock in snapshot");
            SolveLock();
            manager.CompleteActiveHack();

            PrototypeComputer beta = manager.Computers.Find(item => item.Id == "pc-beta");
            MoveAgent(agentId, beta.transform.position);
            Send(MultiplayerCommandType.RequestHack, beta.Id);
            yield return Wait(() => latest.PendingHackIds != null && latest.PendingHackIds.Contains(beta.Id), "second request");
            Assert.That(manager.BeginHackPuzzle(beta), Is.True);
            SolveLock();
            manager.CompleteActiveHack();

            // Chemistry: the Agent acts, the Hacker authorizes and reads the recipe.
            PrototypeChemicalStation station = manager.Stations.Find(item => item.Id == "chemical-a");
            MoveAgent(agentId, station.transform.position);
            Send(MultiplayerCommandType.StartChemical, station.Id);
            yield return Wait(() => station.WaitingForHacker, "synthesis request");
            manager.ConfirmChemical(station);
            ChemicalReagent[] recipe = manager.GetRecipeForHacker(station).ToArray();
            Assert.That(recipe, Is.Not.Empty);
            foreach (ChemicalReagent reagent in recipe) Send(MultiplayerCommandType.SubmitChemical, station.Id, (int)reagent);
            yield return Wait(() => station.ReadyToCarry, "synthesis complete");
            Send(MultiplayerCommandType.PickUpChemical, station.Id);
            yield return Wait(() => latest.CarryingId == station.Id, "carrying");
            MoveAgent(agentId, manager.ExtractionPosition);
            Send(MultiplayerCommandType.DeliverChemical);
            yield return Wait(() => latest.MissionComplete && latest.EscapeActive, "objectives complete");

            // Only the remote Agent's position counts, not the host's own body.
            CharacterController hostBody = manager.Agent.GetComponent<CharacterController>();
            hostBody.enabled = false;
            manager.Agent.transform.position = manager.ExitPosition;
            hostBody.enabled = true;
            yield return new WaitForSecondsRealtime(.4f);
            Assert.That(manager.EscapeComplete, Is.False);

            MoveAgent(agentId, manager.ExitPosition);
            yield return Wait(() => latest.EscapeComplete, "escape in snapshot");
            Assert.That(latest.CampaignComplete, Is.True);
            Assert.That(latest.MissionFailed, Is.False);
            yield return Wait(() => latest.Authority.Phase == MultiplayerSessionPhase.Completed, "session completed");

            // Rematch in the same room.
            Assert.That(session.CanReturnToLobby, Is.True);
            session.ReturnToLobby();
            yield return Wait(() => latest.Authority.Phase == MultiplayerSessionPhase.Lobby, "back in lobby");
            Assert.That(latest.EscapeComplete, Is.False);
            Assert.That(latest.CampaignComplete, Is.False);
            Assert.That(latest.Authority.Players.Any(player => player.Ready), Is.False);
            Send(MultiplayerCommandType.Ready, value: 1);
            yield return Wait(() => latest.Authority.Players.Any(player => player.Role == MultiplayerRole.Agent && player.Ready), "ready again");
            session.SetReady(true);
            session.StartMatch();
            yield return Wait(() => latest.Authority.Phase == MultiplayerSessionPhase.Running, "second match");
            Assert.That(PoseCorrectionProtocol.NeedsApply(Pose(agentId).CorrectionRevision, firstRevision), Is.True,
                "The client must be moved back to spawn for the rematch.");

            // Sprinting: poses that network jitter delivers together must be accepted, and guards must hear them.
            Vector3 spawn = manager.Layout.AgentSpawn;
            uint revision = Pose(agentId).CorrectionRevision;
            float alertBefore = manager.Alert;
            yield return new WaitForSecondsRealtime(.4f);
            for (int step = 1; step <= 3; step++) SendPose(spawn + Vector3.right * (.7f * step), revision, 4);
            Vector3 destination = spawn + Vector3.right * 2.1f;
            yield return Wait(() => Vector3.Distance(Pose(agentId).Position, destination) < .05f, "sprint poses accepted");
            Assert.That(Pose(agentId).CorrectionRevision, Is.EqualTo(revision), "A sprinting Agent was pulled back.");
            Assert.That(manager.Alert, Is.GreaterThan(alertBefore), "Remote sprinting made no noise.");

            // One countdown, owned by the host, ending in the same failure for the client.
            manager.AddAlert(100f);
            yield return Wait(() => latest.EscapeActive, "countdown in snapshot");
            float remaining = latest.EscapeRemaining;
            yield return new WaitForSecondsRealtime(.6f);
            Assert.That(latest.EscapeRemaining, Is.LessThan(remaining));
            Assert.That(latest.EscapeRemaining, Is.EqualTo(manager.EscapeRemainingSeconds).Within(.5f));
            Time.timeScale = 100f;
            yield return Wait(() => latest.MissionFailed, "failure in snapshot");
            Time.timeScale = 1f;
            Assert.That(latest.EscapeComplete, Is.False);
            Assert.That(latest.FailureReason, Is.Not.Empty);
            session.ReturnToLobby();
            yield return Wait(() => latest.Authority.Phase == MultiplayerSessionPhase.Lobby && !latest.MissionFailed, "lobby after failure");
        }

        private IEnumerator ConnectAgent()
        {
            GameObject owner = new("Loopback test client");
            UnityTransport transport = owner.AddComponent<UnityTransport>();
            client = owner.AddComponent<NetworkManager>();
            client.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                ConnectionApproval = true,
                ProtocolVersion = 3,
                EnableSceneManagement = false,
                ConnectionData = Encoding.UTF8.GetBytes("loopback-test-agent")
            };
            transport.SetConnectionData("127.0.0.1", Port);
            Assert.That(client.StartClient(), Is.True);
            client.CustomMessagingManager.RegisterNamedMessageHandler("bp-snapshot-v1", (ulong sender, FastBufferReader reader) =>
            {
                reader.ReadValueSafe(out string json);
                latest = JsonUtility.FromJson<GameplaySnapshot>(json);
            });
            yield return Wait(() => client.IsConnectedClient && latest?.Authority != null, "client connect");
        }

        private void SendPose(Vector3 position, uint revision, int flags)
        {
            string json = JsonUtility.ToJson(new MultiplayerCommand
            {
                Type = MultiplayerCommandType.AgentPose, Position = position, CorrectionRevision = revision,
                IntValue = flags, Sequence = ++sequence
            });
            using FastBufferWriter writer = new(FastBufferWriter.GetWriteSize(json), Allocator.Temp);
            writer.WriteValueSafe(json);
            client.CustomMessagingManager.SendNamedMessage("bp-command-v1", NetworkManager.ServerClientId, writer,
                NetworkDelivery.ReliableFragmentedSequenced);
        }

        private void Send(MultiplayerCommandType type, string target = null, int value = 0)
        {
            string json = JsonUtility.ToJson(new MultiplayerCommand { Type = type, TargetId = target, IntValue = value, Sequence = ++sequence });
            using FastBufferWriter writer = new(FastBufferWriter.GetWriteSize(json), Allocator.Temp);
            writer.WriteValueSafe(json);
            client.CustomMessagingManager.SendNamedMessage("bp-command-v1", NetworkManager.ServerClientId, writer,
                NetworkDelivery.ReliableFragmentedSequenced);
        }

        // Walking is covered by the offline tests; here the host's record of the Agent is moved directly.
        private Dictionary<string, TransformSnapshot> Poses() => (Dictionary<string, TransformSnapshot>)
            typeof(MultiplayerSessionController).GetField("agentPoses", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(session);

        private TransformSnapshot Pose(string id) => Poses()[id];

        private void MoveAgent(string id, Vector3 position)
        {
            Vector3 ground = new(position.x, 0f, position.z);
            Pose(id).Position = ground;
        }

        private void SolveLock()
        {
            PuzzleSymbol[] code = manager.Puzzle.Code.ToArray();
            foreach (PuzzleSymbol symbol in code) manager.SubmitPuzzleSymbol(symbol);
        }

        private static IEnumerator Wait(Func<bool> condition, string what)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 10d;
            while (!condition())
            {
                if (Time.realtimeSinceStartupAsDouble > deadline) Assert.Fail("Timed out waiting for " + what);
                yield return null;
            }
        }
    }
}
