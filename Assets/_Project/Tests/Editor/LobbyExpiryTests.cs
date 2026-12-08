using BlindProtocol.Multiplayer;
using NUnit.Framework;

namespace BlindProtocol.Tests
{
    public sealed class LobbyExpiryTests
    {
        [Test]
        public void ExpiredLobbySlotCanBeReplacedWithoutDuplicateAgentNumbers()
        {
            AuthoritativeSessionState state = new();
            Assert.That(state.TryJoin("host",0,true,0,out _,out _),Is.True);
            Assert.That(state.TryJoin("a",1,false,0,out _,out _),Is.True);
            Assert.That(state.TryJoin("b",2,false,0,out _,out _),Is.True);
            Assert.That(state.TryJoin("c",3,false,0,out _,out _),Is.True);
            state.Disconnect(1,0);
            Assert.That(state.ExpireDisconnectedLobbySlots(30),Is.Zero);
            Assert.That(state.ExpireDisconnectedLobbySlots(61),Is.EqualTo(1));
            Assert.That(state.TryJoin("d",4,false,61,out var slot,out _),Is.True);
            Assert.That(slot.AgentNumber,Is.EqualTo(1));
            Assert.That(state.Players.Count,Is.EqualTo(4));
        }

        [Test]
        public void RunningMissionDoesNotDeleteDisconnectedIdentity()
        {
            AuthoritativeSessionState state = new();
            state.TryJoin("host",0,true,0,out _,out _);
            state.TryJoin("agent",1,false,0,out _,out _);
            state.SetReady(0,true); state.SetReady(1,true);
            Assert.That(state.TryStart(0),Is.True);
            state.Disconnect(1,0);
            Assert.That(state.ExpireDisconnectedLobbySlots(100),Is.Zero);
            Assert.That(state.Players.Count,Is.EqualTo(2));
        }
    }
}
