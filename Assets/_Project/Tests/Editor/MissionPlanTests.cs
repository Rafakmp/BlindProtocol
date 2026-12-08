using BlindProtocol.Core;
using NUnit.Framework;

namespace BlindProtocol.Tests
{
    public sealed class MissionPlanTests
    {
        [Test]
        public void OneAgentHasACompleteShortMissionWithoutSecondIdentity()
        {
            MissionPlan plan = MissionPlan.ForAgents(1);
            Assert.That(plan.Variant, Is.EqualTo(MissionVariant.Short));
            Assert.That(plan.RequiresTwoAgents, Is.False);
            Assert.That(plan.Computers.Count, Is.EqualTo(2));
            CollectionAssert.AreEqual(new[] { "chemical-a" }, plan.Chemicals);
            ObjectiveState objectives = new(plan.Computers, plan.Chemicals);
            foreach (string id in plan.Computers) Assert.That(objectives.CompleteComputer(id), Is.True);
            foreach (string id in plan.Chemicals) Assert.That(objectives.CompleteChemical(id), Is.True);
            Assert.That(objectives.IsComplete, Is.True);
            Assert.That(objectives.CompleteChemical("chemical-special"), Is.False);
            EscapeState escape = new();
            escape.Begin(0);
            Assert.That(escape.TryComplete(objectives.IsComplete), Is.True);
        }

        [TestCase(2)]
        [TestCase(3)]
        public void TwoOrThreeAgentsRequireFullMission(int count)
        {
            MissionPlan plan = MissionPlan.ForAgents(count);
            Assert.That(plan.Variant, Is.EqualTo(MissionVariant.Full));
            Assert.That(plan.RequiresTwoAgents, Is.True);
            Assert.That(plan.Computers.Count, Is.EqualTo(3));
            Assert.That(plan.Chemicals.Count, Is.EqualTo(3));
        }

        [TestCase(0)]
        [TestCase(4)]
        public void UnsupportedAgentCountIsRejected(int count) =>
            Assert.Throws<System.ArgumentOutOfRangeException>(() => MissionPlan.ForAgents(count));
    }
}
