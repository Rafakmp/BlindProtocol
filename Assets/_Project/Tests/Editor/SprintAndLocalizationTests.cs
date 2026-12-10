using BlindProtocol.Multiplayer;
using BlindProtocol.UI;
using NUnit.Framework;

namespace BlindProtocol.Tests
{
    public sealed class SprintAndLocalizationTests
    {
        [Test]
        public void BunchedSprintPosesAreAcceptedButTeleportsAreNot()
        {
            MovementBudget budget = new();
            Assert.IsTrue(budget.TryMove(.7, 10.0, 7.5));
            // Network jitter: three sprint steps held up, then delivered together.
            Assert.IsTrue(budget.TryMove(.7, 10.4, 7.5));
            Assert.IsTrue(budget.TryMove(.7, 10.401, 7.5));
            Assert.IsTrue(budget.TryMove(.7, 10.402, 7.5));
            Assert.IsFalse(budget.TryMove(6.0, 10.5, 7.5));
        }

        [Test]
        public void SustainedOverspeedRunsOutOfBudget()
        {
            MovementBudget budget = new();
            bool rejected = false;
            for (int step = 0; step < 40; step++) rejected |= !budget.TryMove(1.5, step * .1, 7.5);
            Assert.IsTrue(rejected);
        }

        [TestCase("SETTINGS", "AJUSTES")]
        [TestCase("RED ALERT   1:47", "ALERTA ROJA   1:47")]
        [TestCase("[E] REQUEST HACK // Intake terminal", "[E] PEDIR HACKEO // Terminal de Admisi\u00F3n")]
        [TestCase("MISSION FAILED", "MISI\u00D3N FALLIDA")]
        [TestCase("an untranslated string 42", "an untranslated string 42")]
        public void SpanishTranslatesWholeStringsPatternsAndSegments(string english, string spanish) =>
            Assert.AreEqual(spanish, Localization.ToSpanish(english));
    }
}