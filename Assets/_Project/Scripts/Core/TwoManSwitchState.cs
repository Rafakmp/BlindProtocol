using System;

namespace BlindProtocol.Core
{
    public sealed class TwoManSwitchState
    {
        public float SynchronizationWindow { get; }
        public string FirstConsoleId { get; private set; }
        public string FirstAgentId { get; private set; }
        public double Deadline { get; private set; }
        public bool IsComplete { get; private set; }

        public event Action Completed;
        public event Action ResetOccurred;

        public TwoManSwitchState(float synchronizationWindow)
        {
            if (synchronizationWindow <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(synchronizationWindow));
            }

            SynchronizationWindow = synchronizationWindow;
        }

        public bool Activate(string consoleId, string agentId, double now)
        {
            if (IsComplete || string.IsNullOrWhiteSpace(consoleId) || string.IsNullOrWhiteSpace(agentId))
            {
                return false;
            }

            Expire(now);
            if (FirstConsoleId == null)
            {
                FirstConsoleId = consoleId;
                FirstAgentId = agentId;
                Deadline = now + SynchronizationWindow;
                return true;
            }

            if (FirstConsoleId == consoleId || FirstAgentId == agentId || now > Deadline)
            {
                return false;
            }

            IsComplete = true;
            Completed?.Invoke();
            return true;
        }

        public bool Expire(double now)
        {
            if (IsComplete || FirstConsoleId == null || now <= Deadline)
            {
                return false;
            }

            ResetAttempt();
            return true;
        }

        public void ResetAll()
        {
            IsComplete = false;
            ResetAttempt();
        }

        private void ResetAttempt()
        {
            FirstConsoleId = null;
            FirstAgentId = null;
            Deadline = 0d;
            ResetOccurred?.Invoke();
        }
    }
}
