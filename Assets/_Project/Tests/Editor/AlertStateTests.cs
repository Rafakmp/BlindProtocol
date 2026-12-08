using BlindProtocol.Core;
using NUnit.Framework;

namespace BlindProtocol.Tests
{
    public sealed class AlertStateTests
    {
        [Test]
        public void Add_ClampsAtMaximum_AndActivatesRedAlertOnce()
        {
            AlertState state = new AlertState();
            int activations = 0;
            state.RedAlertActivated += () => activations++;

            state.Add(60f);
            state.Add(60f);
            state.Add(10f);

            Assert.That(state.Value, Is.EqualTo(AlertState.Maximum));
            Assert.That(state.IsRedAlert, Is.True);
            Assert.That(activations, Is.EqualTo(1));
        }

        [Test]
        public void Add_IgnoresNonPositiveValues()
        {
            AlertState state = new AlertState();

            state.Add(-25f);
            state.Add(0f);

            Assert.That(state.Value, Is.EqualTo(AlertState.Minimum));
            Assert.That(state.IsRedAlert, Is.False);
        }

        [Test]
        public void Reset_ClearsValueAndRedAlert()
        {
            AlertState state = new AlertState();
            state.Add(AlertState.Maximum);

            state.Reset();

            Assert.That(state.Value, Is.EqualTo(AlertState.Minimum));
            Assert.That(state.IsRedAlert, Is.False);
        }
    }
}
