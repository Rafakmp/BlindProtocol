using System;
using BlindProtocol.Core;
using NUnit.Framework;

namespace BlindProtocol.Tests
{
    public sealed class ObjectiveStateTests
    {
        [Test]
        public void Completion_CountsEachKnownObjectiveOnce()
        {
            ObjectiveState state = CreateState();

            Assert.That(state.CompleteComputer("pc-a"), Is.True);
            Assert.That(state.CompleteComputer("pc-a"), Is.False);
            Assert.That(state.CompleteChemical("chemical-a"), Is.True);

            Assert.That(state.CompletedComputers, Is.EqualTo(1));
            Assert.That(state.CompletedChemicals, Is.EqualTo(1));
        }

        [Test]
        public void Completion_RejectsUnknownOrEmptyIds()
        {
            ObjectiveState state = CreateState();

            Assert.That(state.CompleteComputer("pc-unknown"), Is.False);
            Assert.That(state.CompleteChemical(string.Empty), Is.False);
            Assert.That(state.CompletedComputers, Is.Zero);
            Assert.That(state.CompletedChemicals, Is.Zero);
        }

        [Test]
        public void IsComplete_RequiresEveryComputerAndChemical()
        {
            ObjectiveState state = CreateState();
            state.CompleteComputer("pc-a");
            state.CompleteComputer("pc-b");
            state.CompleteChemical("chemical-a");

            Assert.That(state.IsComplete, Is.False);

            state.CompleteChemical("chemical-special");

            Assert.That(state.IsComplete, Is.True);
        }

        [Test]
        public void Reset_ClearsAllProgress()
        {
            ObjectiveState state = CreateState();
            state.CompleteComputer("pc-a");
            state.CompleteChemical("chemical-a");

            state.Reset();

            Assert.That(state.CompletedComputers, Is.Zero);
            Assert.That(state.CompletedChemicals, Is.Zero);
            Assert.That(state.IsComplete, Is.False);
        }

        [Test]
        public void Constructor_RejectsDuplicateIds()
        {
            Assert.Throws<ArgumentException>(() => new ObjectiveState(
                new[] { "pc-a", "pc-a" },
                new[] { "chemical-a" }));
        }

        private static ObjectiveState CreateState() => new(
            new[] { "pc-a", "pc-b" },
            new[] { "chemical-a", "chemical-special" });
    }
}

namespace BlindProtocol.Tests
{
    public sealed class AuthoritativeSessionStateTests
    {
        [Test]
        public void ReconnectCannotStealAnOccupiedConnectionAndUnknownCommandsFailClosed()
        {
            BlindProtocol.Multiplayer.AuthoritativeSessionState state=RunningLobby(3);
            state.Disconnect(1,1);
            Assert.That(state.TryJoin("agent-1",2,false,2,out _,out _),Is.False);
            Assert.That(state.ValidateCommand(2,1,(BlindProtocol.Multiplayer.MultiplayerCommandType)999,"pc-alpha"),Is.EqualTo(BlindProtocol.Multiplayer.CommandRejection.InvalidTarget));
            Assert.That(state.TryJoin("agent-1",7,false,100,out _,out _),Is.False);
        }
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void SupportsHackerAndOneToThreeAgents(int playerCount)
        {
            BlindProtocol.Multiplayer.AuthoritativeSessionState state = CreateLobby(playerCount);
            for (ulong id = 0; id < (ulong)playerCount; id++) Assert.That(state.SetReady(id, true), Is.True);
            Assert.That(state.TryStart(0), Is.True);
            Assert.That(state.Phase, Is.EqualTo(BlindProtocol.Multiplayer.MultiplayerSessionPhase.Running));
        }

        [Test]
        public void RejectsLateJoinButAllowsAuthenticatedReconnectWithinGrace()
        {
            BlindProtocol.Multiplayer.AuthoritativeSessionState state = CreateLobby(2);
            state.SetReady(0, true);
            state.SetReady(1, true);
            state.TryStart(0);
            Assert.That(state.TryJoin("late", 2, false, 1, out _, out _), Is.False);
            state.Disconnect(1, 2);
            Assert.That(state.TryJoin("agent-1", 7, false, 30, out BlindProtocol.Multiplayer.MultiplayerPlayerSlot restored, out _), Is.True);
            Assert.That(restored.AgentNumber, Is.EqualTo(1));
        }

        [Test]
        public void HostLossEndsSession()
        {
            BlindProtocol.Multiplayer.AuthoritativeSessionState state = CreateLobby(2);
            state.Disconnect(0, 5);
            Assert.That(state.Phase, Is.EqualTo(BlindProtocol.Multiplayer.MultiplayerSessionPhase.HostLost));
        }

        [Test]
        public void RejectsDuplicateAndForgedRoleCommands()
        {
            BlindProtocol.Multiplayer.AuthoritativeSessionState state = RunningLobby(2);
            Assert.That(state.ValidateCommand(1, 1, BlindProtocol.Multiplayer.MultiplayerCommandType.RequestHack, "pc-alpha"), Is.EqualTo(BlindProtocol.Multiplayer.CommandRejection.None));
            Assert.That(state.ValidateCommand(1, 1, BlindProtocol.Multiplayer.MultiplayerCommandType.RequestHack, "pc-alpha"), Is.EqualTo(BlindProtocol.Multiplayer.CommandRejection.DuplicateOrStale));
            Assert.That(state.ValidateCommand(1, 2, BlindProtocol.Multiplayer.MultiplayerCommandType.ControlDoor, "door-a"), Is.EqualTo(BlindProtocol.Multiplayer.CommandRejection.WrongRole));
            Assert.That(state.ValidateCommand(99, 1, BlindProtocol.Multiplayer.MultiplayerCommandType.RequestHack, "pc-alpha"), Is.EqualTo(BlindProtocol.Multiplayer.CommandRejection.UnknownConnection));
        }

        [Test]
        public void SameAgentCannotCompleteTwoManSwitch()
        {
            BlindProtocol.Multiplayer.AuthoritativeSessionState state = RunningLobby(3);
            Assert.That(state.TryActivateConsole(1, 1, "console-left", 10, out _), Is.True);
            Assert.That(state.TryActivateConsole(1, 2, "console-right", 11, out _), Is.False);
            Assert.That(state.SwitchComplete, Is.False);
            Assert.That(state.TryActivateConsole(2, 1, "console-right", 12, out _), Is.True);
            Assert.That(state.SwitchComplete, Is.True);
        }

        private static BlindProtocol.Multiplayer.AuthoritativeSessionState CreateLobby(int players)
        {
            BlindProtocol.Multiplayer.AuthoritativeSessionState state = new();
            Assert.That(state.TryJoin("hacker", 0, true, 0, out _, out _), Is.True);
            for (ulong id = 1; id < (ulong)players; id++)
                Assert.That(state.TryJoin("agent-" + id, id, false, 0, out _, out _), Is.True);
            return state;
        }

        private static BlindProtocol.Multiplayer.AuthoritativeSessionState RunningLobby(int players)
        {
            BlindProtocol.Multiplayer.AuthoritativeSessionState state = CreateLobby(players);
            for (ulong id = 0; id < (ulong)players; id++) state.SetReady(id, true);
            state.TryStart(0);
            return state;
        }
    }
}
