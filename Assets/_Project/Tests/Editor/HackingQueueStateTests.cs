using BlindProtocol.Core;
using NUnit.Framework;

namespace BlindProtocol.Tests
{
    public sealed class HackingQueueStateTests
    {
        [Test]
        public void RequestsSupportPrioritizationAndOnlyOneActiveRequest()
        {
            HackingQueueState state = CreateState();
            state.Request("pc-a", "agent-1");
            state.Request("pc-b", "agent-2");

            Assert.That(state.Activate("pc-b"), Is.True);
            Assert.That(state.Active.ComputerId, Is.EqualTo("pc-b"));
            Assert.That(state.Active.AgentId, Is.EqualTo("agent-2"));
            Assert.That(state.Activate("pc-a"), Is.False);
            Assert.That(state.Pending.Count, Is.EqualTo(1));
        }

        [Test]
        public void DuplicateUnknownAndCompletedRequestsAreRejected()
        {
            HackingQueueState state = CreateState();
            Assert.That(state.Request("unknown", "agent-1"), Is.False);
            Assert.That(state.Request("pc-a", "agent-1"), Is.True);
            Assert.That(state.Request("pc-a", "agent-2"), Is.False);
            state.Activate("pc-a");
            state.CompleteActive();
            Assert.That(state.Request("pc-a", "agent-2"), Is.False);
        }

        [Test]
        public void CancelCanRequeueActiveRequest()
        {
            HackingQueueState state = CreateState();
            state.Request("pc-a", "agent-1");
            state.Activate("pc-a");

            Assert.That(state.CancelActive(true), Is.True);
            Assert.That(state.Active, Is.Null);
            Assert.That(state.Pending.Count, Is.EqualTo(1));
        }

        [Test]
        public void PendingRequestsCanBePrioritizedAndCancelledWithoutDuplication()
        {
            HackingQueueState state = CreateState();
            state.Request("pc-a", "agent-1");
            state.Request("pc-b", "agent-2");

            Assert.That(state.Prioritize("pc-b"), Is.True);
            Assert.That(state.Pending[0].ComputerId, Is.EqualTo("pc-b"));
            Assert.That(state.Pending[0].Priority, Is.GreaterThan(0));
            Assert.That(state.CancelPending("pc-b"), Is.True);
            Assert.That(state.Pending.Count, Is.EqualTo(1));
            Assert.That(state.Request("pc-b", "agent-3"), Is.True);
        }

        private static HackingQueueState CreateState() => new(new[] { "pc-a", "pc-b" });
    }
}
