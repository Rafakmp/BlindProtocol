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
