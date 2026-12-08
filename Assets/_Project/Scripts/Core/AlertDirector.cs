using System;
using System.Collections.Generic;

namespace BlindProtocol.Core
{
    public enum AlertIncidentType
    {
        Sight,
        FlashlightExposure,
        Noise,
        SecurityFailure,
        ChemistryFailure,
        ChemicalBreakage
    }

    public readonly struct AlertIncident
    {
        public AlertIncidentType Type { get; }
        public float Amount { get; }

        public AlertIncident(AlertIncidentType type, float amount)
        {
            Type = type;
            Amount = amount;
        }
    }

    public sealed class AlertDirector
    {
        private readonly AlertState state;
        private readonly IReadOnlyDictionary<AlertIncidentType, float> rates;

        public float Value => state.Value;
        public bool IsRedAlert => state.IsRedAlert;
        public float IncidentMultiplier { get; private set; } = 1f;

        public void SetIncidentMultiplier(float multiplier)
        {
            if (float.IsNaN(multiplier) || float.IsInfinity(multiplier) || multiplier <= 0f)
                throw new ArgumentOutOfRangeException(nameof(multiplier));
            IncidentMultiplier = multiplier;
        }

        public event Action<AlertIncident> IncidentReported;
        public event Action<float> ValueChanged
        {
            add => state.ValueChanged += value;
            remove => state.ValueChanged -= value;
        }
        public event Action RedAlertActivated
        {
            add => state.RedAlertActivated += value;
            remove => state.RedAlertActivated -= value;
        }

        public AlertDirector(AlertState state = null)
        {
            this.state = state ?? new AlertState();
            rates = new Dictionary<AlertIncidentType, float>
            {
                [AlertIncidentType.Sight] = 18f,
                [AlertIncidentType.FlashlightExposure] = 10f,
                [AlertIncidentType.Noise] = 12f,
                [AlertIncidentType.SecurityFailure] = 8f,
                [AlertIncidentType.ChemistryFailure] = 8f,
                [AlertIncidentType.ChemicalBreakage] = 35f
            };
        }

        public void Report(AlertIncidentType type, float severity = 1f)
        {
            if (severity <= 0f || float.IsNaN(severity) || float.IsInfinity(severity) || IsRedAlert) return;
            float amount = rates[type] * severity * IncidentMultiplier;
            state.Add(amount);
            IncidentReported?.Invoke(new AlertIncident(type, amount));
        }

        public void AddRaw(float amount) => state.Add(amount);
        public void Reset() => state.Reset();
    }
}
