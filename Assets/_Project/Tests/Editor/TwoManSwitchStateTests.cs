using BlindProtocol.Core;
using NUnit.Framework;

namespace BlindProtocol.Tests
{
    public sealed class TwoManSwitchStateTests
    {
        [Test]
        public void DifferentAgentsAndConsolesCompleteWithinWindow()
        {
            TwoManSwitchState state = new(5f);
            Assert.That(state.Activate("left", "agent-1", 10d), Is.True);
            Assert.That(state.Activate("right", "agent-2", 14d), Is.True);
            Assert.That(state.IsComplete, Is.True);
        }

        [Test]
        public void SameAgentOrConsoleCannotComplete()
        {
            TwoManSwitchState state = new(5f);
            state.Activate("left", "agent-1", 10d);
            Assert.That(state.Activate("right", "agent-1", 11d), Is.False);
            Assert.That(state.Activate("left", "agent-2", 11d), Is.False);
            Assert.That(state.IsComplete, Is.False);
        }

        [Test]
        public void ExpiredAttemptResets()
        {
            TwoManSwitchState state = new(5f);
            state.Activate("left", "agent-1", 10d);
            Assert.That(state.Expire(16d), Is.True);
            Assert.That(state.FirstConsoleId, Is.Null);
            Assert.That(state.Activate("right", "agent-2", 17d), Is.True);
            Assert.That(state.IsComplete, Is.False);
        }
    }
}
