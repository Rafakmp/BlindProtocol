using BlindProtocol.Core;
using NUnit.Framework;

namespace BlindProtocol.Tests
{
    public sealed class EscapeStateTests
    {
        [Test]
        public void CameraOutagesRotateAndNeverDisableEveryCamera()
        {
            EscapeState state = new();
            state.Begin(0d);

            Assert.That(state.GetCameraAvailability(0, 3, 1d).Operational, Is.False);
            Assert.That(state.GetCameraAvailability(1, 3, 1d).Operational, Is.True);
            Assert.That(state.GetCameraAvailability(0, 3, 5d).Operational, Is.True);
            Assert.That(state.GetCameraAvailability(1, 3, 11d).Operational, Is.False);
        }

        [Test]
        public void DoorFailuresAndCooldownsAreBoundedAndRecover()
        {
            EscapeState state = new();
            state.Begin(0d);

            Assert.That(state.TryControlDoor("door-a", 0d), Is.EqualTo(DoorControlResult.Success));
            Assert.That(state.TryControlDoor("door-a", 1d), Is.EqualTo(DoorControlResult.Cooldown));
            Assert.That(state.TryControlDoor("door-b", 2d), Is.EqualTo(DoorControlResult.Success));
            Assert.That(state.TryControlDoor("door-c", 4d), Is.EqualTo(DoorControlResult.TemporaryFailure));
            Assert.That(state.TryControlDoor("door-c", 5d), Is.EqualTo(DoorControlResult.TemporaryFailure));
            Assert.That(state.TryControlDoor("door-c", 7.1d), Is.EqualTo(DoorControlResult.Success));
        }

        [Test]
        public void CountdownStartsOnceWithRedAlertAndNeverBeforeIt()
        {
            EscapeState state = new();
            Assert.That(state.RemainingSeconds(0d), Is.EqualTo(0f));
            Assert.That(state.Expire(999d), Is.False, "No failure without red alert.");

            state.Begin(10d);
            Assert.That(state.RemainingSeconds(10d), Is.EqualTo(120f));
            Assert.That(state.RemainingSeconds(40d), Is.EqualTo(90f));

            state.Begin(50d);
            Assert.That(state.RemainingSeconds(40d), Is.EqualTo(90f), "A repeated Begin must not restart the countdown.");
            Assert.That(state.StartedAt, Is.EqualTo(10d));
        }

        [Test]
        public void CountdownExpiryFailsOnceAndBlocksCompletion()
        {
            EscapeState state = new();
            state.Begin(0d);

            Assert.That(state.Expire(119.9d), Is.False);
            Assert.That(state.Failed, Is.False);
            Assert.That(state.Expire(120d), Is.True);
            Assert.That(state.Failed, Is.True);
            Assert.That(state.FailureReason, Is.Not.Empty);
            Assert.That(state.Expire(200d), Is.False, "Failure must trigger once.");
            Assert.That(state.TryComplete(true), Is.False, "A failed mission cannot be completed.");
            Assert.That(state.Complete, Is.False);
            Assert.That(state.RemainingSeconds(130d), Is.EqualTo(0f));
        }

        [Test]
        public void CompletedEscapeNeverFailsAfterwards()
        {
            EscapeState state = new();
            state.Begin(0d);
            Assert.That(state.TryComplete(true), Is.True);
            Assert.That(state.Expire(500d), Is.False);
            Assert.That(state.Failed, Is.False);
            Assert.That(state.Complete, Is.True);
        }

        [Test]
        public void ResetClearsFailureAndCountdown()
        {
            EscapeState state = new();
            state.Begin(0d);
            Assert.That(state.Expire(121d), Is.True);
            state.Reset();

            Assert.That(state.Failed, Is.False);
            Assert.That(state.Active, Is.False);
            Assert.That(state.FailureReason, Is.Empty);
            Assert.That(state.RemainingSeconds(500d), Is.EqualTo(0f));
            state.Begin(500d);
            Assert.That(state.RemainingSeconds(500d), Is.EqualTo(120f));
        }

        [Test]
        public void EscapeRequiresActiveRedAlertAndCompletedObjectives()
        {
            EscapeState state = new();
            Assert.That(state.TryComplete(true), Is.False);
            state.Begin(10d);
            Assert.That(state.TryComplete(false), Is.False);
            Assert.That(state.TryComplete(true), Is.True);
            Assert.That(state.TryComplete(true), Is.False);
            Assert.That(state.Complete, Is.True);
        }
    }
}
