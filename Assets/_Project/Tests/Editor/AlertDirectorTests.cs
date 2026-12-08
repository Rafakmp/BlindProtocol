using BlindProtocol.Core;
using NUnit.Framework;

namespace BlindProtocol.Tests
{
    public sealed class AlertDirectorTests
    {
        [Test]
        public void IncidentTypesUseCentralRatesAndReportActualAmount()
        {
            AlertDirector director = new();
            AlertIncident observed = default;
            director.IncidentReported += incident => observed = incident;

            director.Report(AlertIncidentType.Noise, .5f);

            Assert.That(director.Value, Is.EqualTo(6f));
            Assert.That(observed.Type, Is.EqualTo(AlertIncidentType.Noise));
            Assert.That(observed.Amount, Is.EqualTo(6f));
        }

        [Test]
        public void RedAlertStillActivatesOnlyOnceAcrossIncidents()
        {
            AlertDirector director = new();
            int activations = 0;
            director.RedAlertActivated += () => activations++;

            for (int index = 0; index < 10; index++) director.Report(AlertIncidentType.ChemicalBreakage);

            Assert.That(director.IsRedAlert, Is.True);
            Assert.That(director.Value, Is.EqualTo(100f));
            Assert.That(activations, Is.EqualTo(1));
        }
    }
}
