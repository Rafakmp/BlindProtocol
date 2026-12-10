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
            Assert.That(model.State, Is.EqualTo(GuardState.Searching), "Lost pursuit searches the last known area.");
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
        public void InvestigationSearchesThenReturnsToPatrol()
        {
            GuardStateModel model = new();
            model.HearNoise(Vector3.one, .5f);
            Assert.That(model.State, Is.EqualTo(GuardState.Investigating));

            model.TickWithoutContact(7.1f);
            Assert.That(model.State, Is.EqualTo(GuardState.Searching));

            model.TickWithoutContact(GuardStateModel.SearchSeconds + .1f);
            Assert.That(model.State, Is.EqualTo(GuardState.ReturningToPatrol));

            model.TickWithoutContact(GuardStateModel.ReturnSeconds + .1f);
            Assert.That(model.State, Is.EqualTo(GuardState.Patrol));
            Assert.That(model.HasLastKnownPosition, Is.False);
        }

        [Test]
        public void SearchingNeverLastsForeverAndStaysBounded()
        {
            GuardStateModel model = new();
            model.HearNoise(new Vector3(2f, 0f, 2f), .5f);
            model.TickWithoutContact(7.1f);
            Assert.That(model.State, Is.EqualTo(GuardState.Searching));

            for (int step = 0; step < GuardStateModel.SearchPointCount; step++)
            {
                Vector3 point = model.SearchPoint(step);
                Vector3 offset = point - model.LastKnownPosition;
                offset.y = 0f;
                Assert.That(offset.magnitude, Is.LessThanOrEqualTo(GuardStateModel.SearchRadius + .01f));
            }
            Assert.That(model.SearchPoint(0), Is.Not.EqualTo(model.SearchPoint(1)));

            model.TickWithoutContact(GuardStateModel.SearchSeconds + .1f);
            Assert.That(model.State, Is.EqualTo(GuardState.ReturningToPatrol), "Searching is time limited.");
        }

        [Test]
        public void LowSuspicionReturnsToPatrolWithoutEnteringRooms()
        {
            GuardStateModel model = new();
            model.ObserveSight(new Vector3(9f, 0f, 9f), .1f);
            Assert.That(model.State, Is.EqualTo(GuardState.Suspicious));
            Assert.That(model.Suspicion, Is.LessThan(55f));

            model.TickWithoutContact(7.1f);
            Assert.That(model.State, Is.EqualTo(GuardState.Patrol));
            Assert.That(model.HasLastKnownPosition, Is.False);
        }

        [Test]
        public void FlashlightNeverDowngradesAnActivePursuit()
        {
            GuardStateModel model = new();
            for (int index = 0; index < 10; index++) model.ObserveFlashlight(Vector3.forward, .25f);
            Assert.That(model.State, Is.EqualTo(GuardState.Chasing));

            model.ObserveFlashlight(Vector3.forward, 1f);
            Assert.That(model.State, Is.EqualTo(GuardState.Chasing), "Repeated exposure must not drop the guard back to investigation.");
        }

        [Test]
        public void SearchingRestartsWhenThePlayerIsSeenAgain()
        {
            GuardStateModel model = new();
            for (int index = 0; index < 2; index++) model.ObserveSight(Vector3.one, .5f);
            Assert.That(model.State, Is.EqualTo(GuardState.Chasing));
            model.TickWithoutContact(2.1f);
            Assert.That(model.State, Is.EqualTo(GuardState.Searching));

            model.ObserveSight(Vector3.right, .5f);
            Assert.That(model.State, Is.EqualTo(GuardState.Chasing));
            Assert.That(model.LastKnownPosition, Is.EqualTo(Vector3.right));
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
