using System;

namespace BlindProtocol.Core
{
    public sealed class AlertState
    {
        public const float Minimum = 0f;
        public const float Maximum = 100f;

        public float Value { get; private set; }
        public bool IsRedAlert { get; private set; }

        public event Action<float> ValueChanged;
        public event Action RedAlertActivated;

        public void Add(float amount)
        {
            if (amount <= 0f || IsRedAlert)
            {
                return;
            }

            float nextValue = Math.Clamp(Value + amount, Minimum, Maximum);
            if (Math.Abs(nextValue - Value) < float.Epsilon)
            {
                return;
            }

            Value = nextValue;
            ValueChanged?.Invoke(Value);

            if (Value < Maximum)
            {
                return;
            }

            IsRedAlert = true;
            RedAlertActivated?.Invoke();
        }

        public void Reset()
        {
            Value = Minimum;
            IsRedAlert = false;
            ValueChanged?.Invoke(Value);
        }
    }
}
