using BlindProtocol.Core;
using NUnit.Framework;
using UnityEngine;

namespace BlindProtocol.Tests
{
    public sealed class GuardStateModelTests
    {
        [Test]
        public void SightBuildsSuspicionThenChasesAndInvestigatesLastKnownPosition()
        {
            GuardStateModel model = new();
            Vector3 seenAt = new(4f, 0f, 2f);

            model.ObserveSight(seenAt, 1f);
            Assert.That(model.State, Is.EqualTo(GuardState.Chasing));
            Assert.That(model.LastKnownPosition, Is.EqualTo(seenAt));
            Assert.That(model.LastSource, Is.EqualTo(GuardPerceptionSource.Sight));

            model.TickWithoutContact(2.1f);
            Assert.That(model.State, Is.EqualTo(GuardState.Investigating));
        }

        [Test]
        public void FlashlightAndNoiseUseDistinctPerceptionSources()
        {
            GuardStateModel model = new();
            model.ObserveFlashlight(Vector3.right, 1f);
            Assert.That(model.State, Is.EqualTo(GuardState.Investigating));
            Assert.That(model.LastSource, Is.EqualTo(GuardPerceptionSource.Flashlight));

            model.HearNoise(Vector3.forward, .5f);
            Assert.That(model.LastSource, Is.EqualTo(GuardPerceptionSource.Noise));
            Assert.That(model.LastKnownPosition, Is.EqualTo(Vector3.forward));
        }

        [Test]
        public void InvestigationExpiresBackToPatrol()
        {
            GuardStateModel model = new();
            model.HearNoise(Vector3.one, .5f);
            model.TickWithoutContact(7.1f);

            Assert.That(model.State, Is.EqualTo(GuardState.Patrol));
            Assert.That(model.HasLastKnownPosition, Is.False);
        }

        [Test]
        public void RedAlertIsTerminalForNormalPerceptionUpdates()
        {
            GuardStateModel model = new();
            model.ActivateRedAlert();
            model.TickWithoutContact(100f);
            model.HearNoise(Vector3.zero, 1f);
            model.ObserveSight(Vector3.one, 2f);
            model.ObserveFlashlight(Vector3.one, 2f);

            Assert.That(model.State, Is.EqualTo(GuardState.RedAlert));
        }
    }
}
