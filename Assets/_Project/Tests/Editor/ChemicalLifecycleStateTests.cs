using BlindProtocol.Core;
using NUnit.Framework;

namespace BlindProtocol.Tests
{
    public sealed class ChemicalLifecycleStateTests
    {
        [Test]
        public void CarriersCannotDeliverOrBreakAnotherAgentsContainer()
        {
            ChemicalLifecycleState state = new(new[] { "a", "b" }, "special");
            foreach (string id in new[] { "a", "b" })
            {
                state.RequestSynthesis(id);
                state.AuthorizeSynthesis(id);
                state.SubmitInput(id, ChemicalReagent.Alpha);
            }
            Assert.That(state.PickUp("a", "agent-one"), Is.True);
            Assert.That(state.PickUp("b", "agent-two"), Is.True);
            Assert.That(state.DeliverCarried("intruder"), Is.Null);
            Assert.That(state.BreakCarried("intruder"), Is.Null);
            Assert.That(state.GetCarried("agent-one"), Is.EqualTo("a"));
            Assert.That(state.DeliverCarried("agent-two"), Is.EqualTo("b"));
            Assert.That(state.GetCarried("agent-one"), Is.EqualTo("a"));
        }
        [Test]
        public void ValidLifecycleReachesDeliveryOnce()
        {
            ChemicalLifecycleState state = CreateState();
            Assert.That(state.RequestSynthesis("chemical-a"), Is.True);
            Assert.That(state.AuthorizeSynthesis("chemical-a"), Is.True);
            Assert.That(state.SubmitInput("chemical-a", ChemicalReagent.Alpha), Is.EqualTo(ChemicalInputResult.Completed));
            Assert.That(state.PickUp("chemical-a"), Is.True);
            Assert.That(state.DeliverCarried(), Is.EqualTo("chemical-a"));
            Assert.That(state.GetStatus("chemical-a"), Is.EqualTo(ChemicalStatus.Delivered));
            Assert.That(state.DeliverCarried(), Is.Null);
        }

        [Test]
        public void LockedChemicalRequiresUnlock()
        {
            ChemicalLifecycleState state = CreateState();
            Assert.That(state.RequestSynthesis("chemical-special"), Is.False);
            Assert.That(state.Unlock("chemical-special"), Is.True);
            Assert.That(state.RequestSynthesis("chemical-special"), Is.True);
        }

        [Test]
        public void OnlyOneChemicalCanBeCarried()
        {
            ChemicalLifecycleState state = CreateState();
            Prepare(state, "chemical-a");
            Prepare(state, "chemical-b");
            Assert.That(state.PickUp("chemical-a"), Is.True);
            Assert.That(state.PickUp("chemical-b"), Is.False);
        }

        [Test]
        public void ThirdBreakageTriggersLimitOnce()
        {
            ChemicalLifecycleState state = CreateState();
            int activations = 0;
            state.BreakageLimitReached += () => activations++;

            Break(state, "chemical-a");
            ChemicalLifecycleState second = CreateState();
            second.BreakageLimitReached += () => activations++;
            Break(second, "chemical-a");
            Break(second, "chemical-b");
            second.Unlock("chemical-special");
            Break(second, "chemical-special");

            Assert.That(second.BreakageCount, Is.EqualTo(3));
            Assert.That(activations, Is.EqualTo(1));
        }

        [Test]
        public void BrokenChemicalCanBeSynthesizedAgain()
        {
            ChemicalLifecycleState state = CreateState();
            Break(state, "chemical-a");

            Assert.That(state.RequestSynthesis("chemical-a"), Is.True);
            Assert.That(state.GetStatus("chemical-a"), Is.EqualTo(ChemicalStatus.WaitingForHacker));
        }

        [Test]
        public void OrderedInputFailureResetsProgressAndCanRetry()
        {
            ChemicalLifecycleState state = new(
                new[] { "chemical-a" },
                "chemical-special",
                new[]
                {
                    new ChemicalRecipe("chemical-a", ChemicalReagent.Alpha, ChemicalReagent.Beta),
                    new ChemicalRecipe("chemical-special", ChemicalReagent.Gamma)
                });
            state.RequestSynthesis("chemical-a");
            state.AuthorizeSynthesis("chemical-a");

            Assert.That(state.SubmitInput("chemical-a", ChemicalReagent.Beta), Is.EqualTo(ChemicalInputResult.Failed));
            Assert.That(state.GetInputProgress("chemical-a"), Is.Zero);
            Assert.That(state.SubmitInput("chemical-a", ChemicalReagent.Alpha), Is.EqualTo(ChemicalInputResult.Accepted));
            Assert.That(state.SubmitInput("chemical-a", ChemicalReagent.Beta), Is.EqualTo(ChemicalInputResult.Completed));
            Assert.That(state.GetStatus("chemical-a"), Is.EqualTo(ChemicalStatus.ReadyToCarry));
        }

        private static ChemicalLifecycleState CreateState() => new(new[] { "chemical-a", "chemical-b" }, "chemical-special");
        private static void Prepare(ChemicalLifecycleState state, string id) { state.RequestSynthesis(id); state.AuthorizeSynthesis(id); state.SubmitInput(id, ChemicalReagent.Alpha); }
        private static void Break(ChemicalLifecycleState state, string id) { Prepare(state, id); Assert.That(state.PickUp(id), Is.True); Assert.That(state.BreakCarried(), Is.EqualTo(id)); }
    }
}
