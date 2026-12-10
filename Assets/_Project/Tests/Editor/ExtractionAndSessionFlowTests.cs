using System;
using BlindProtocol.Core;
using BlindProtocol.Multiplayer;
using NUnit.Framework;
using UnityEngine;

namespace BlindProtocol.Tests
{
    public sealed class ExtractionAndSessionFlowTests
    {
        private static readonly Vector3 Dispatch = new(32f, 0f, -18f);

        [Test]
        public void OnlyPositionsBeyondTheExitDoorCountAsEscaped()
        {
            Vector3 door = ExitAirlockRules.DoorPosition(Dispatch);

            Assert.That(ExitAirlockRules.IsThrough(Dispatch, ExitAirlockRules.ChamberPosition(Dispatch)), Is.True);
            Assert.That(ExitAirlockRules.IsThrough(Dispatch, door + Vector3.forward), Is.False, "Room side of the door.");
            Assert.That(ExitAirlockRules.IsThrough(Dispatch, door), Is.False, "Standing in the doorway.");
            Assert.That(ExitAirlockRules.IsThrough(Dispatch, Dispatch), Is.False);
            Assert.That(ExitAirlockRules.IsThrough(Dispatch, ExitAirlockRules.ChamberPosition(Dispatch) + Vector3.up * 5f), Is.False);
            Assert.That(ExitAirlockRules.IsThrough(Dispatch, ExitAirlockRules.ChamberPosition(Dispatch) + Vector3.left * 5f), Is.False);
        }

        [Test]
        public void HostReturnsAFinishedMatchToTheLobbyForARematch()
        {
            AuthoritativeSessionState state = new();
            Assert.That(state.TryJoin("host", 0, true, 0, out _, out _), Is.True);
            Assert.That(state.TryJoin("agent", 1, false, 0, out _, out _), Is.True);
            Assert.That(state.ReturnToLobby(0), Is.False, "Already in the lobby.");
            state.SetReady(0, true);
            state.SetReady(1, true);
            Assert.That(state.TryStart(0), Is.True);
            state.Complete();

            Assert.That(state.ReturnToLobby(1), Is.False, "Only the host may reset the room.");
            Assert.That(state.ReturnToLobby(0), Is.True);
            Assert.That(state.Phase, Is.EqualTo(MultiplayerSessionPhase.Lobby));
            Assert.That(state.TryStart(0), Is.False, "Everyone must ready up again.");
            state.SetReady(0, true);
            state.SetReady(1, true);
            Assert.That(state.TryStart(0), Is.True);
        }

        [Test]
        public void ConnectionErrorsAreWrittenForPlayers()
        {
            Assert.That(ConnectionErrorText.Describe("SessionNotFound", "x", false), Does.Contain("code"));
            Assert.That(ConnectionErrorText.Describe("Unknown", "Session is full", false), Does.Contain("full"));
            Assert.That(ConnectionErrorText.Describe("Unknown", "lobby not found", false), Does.Contain("No open room"));
            Assert.That(ConnectionErrorText.Describe("SessionNotFound", "x", true), Does.Contain("internet"));
            Assert.That(ConnectionErrorText.Describe(nameof(TimeoutException), "x", false), Does.Contain("too long"));
            Assert.That(ConnectionErrorText.Describe(nameof(ArgumentException), "Enter a room code.", false), Is.EqualTo("Enter a room code."));
        }
    }
}
