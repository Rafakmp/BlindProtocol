using System;
using System.Collections.Generic;
using System.Linq;

namespace BlindProtocol.Core
{
    public sealed class HackingRequest
    {
        public string ComputerId { get; }
        public string AgentId { get; }
        public int Priority { get; internal set; }

        public HackingRequest(string computerId, string agentId)
        {
            ComputerId = computerId;
            AgentId = agentId;
        }
    }

    public sealed class HackingQueueState
    {
        private readonly List<HackingRequest> pending = new();
        private readonly HashSet<string> knownComputers;
        private readonly HashSet<string> completed = new(StringComparer.Ordinal);

        public IReadOnlyList<HackingRequest> Pending => pending;
        public HackingRequest Active { get; private set; }

        public event Action Changed;

        public HackingQueueState(IEnumerable<string> computerIds)
        {
            knownComputers = new HashSet<string>(computerIds ?? throw new ArgumentNullException(nameof(computerIds)), StringComparer.Ordinal);
            if (knownComputers.Count == 0)
            {
                throw new ArgumentException("At least one computer ID is required.", nameof(computerIds));
            }
        }

        public bool Request(string computerId, string agentId)
        {
            if (!IsValidId(computerId) || string.IsNullOrWhiteSpace(agentId) || completed.Contains(computerId) || Contains(computerId))
            {
                return false;
            }

            pending.Add(new HackingRequest(computerId, agentId));
            Changed?.Invoke();
            return true;
        }

        public bool Activate(string computerId)
        {
            if (Active != null)
            {
                return false;
            }

            int index = pending.FindIndex(request => request.ComputerId == computerId);
            if (index < 0)
            {
                return false;
            }

            Active = pending[index];
            pending.RemoveAt(index);
            Changed?.Invoke();
            return true;
        }

        public bool Prioritize(string computerId)
        {
            int index = pending.FindIndex(request => request.ComputerId == computerId);
            if (index < 0)
            {
                return false;
            }

            int highestPriority = pending.Count == 0 ? 0 : pending.Max(request => request.Priority);
            HackingRequest request = pending[index];
            request.Priority = highestPriority + 1;
            pending.RemoveAt(index);
            pending.Insert(0, request);
            Changed?.Invoke();
            return true;
        }

        public bool CancelPending(string computerId)
        {
            int index = pending.FindIndex(request => request.ComputerId == computerId);
            if (index < 0)
            {
                return false;
            }

            pending.RemoveAt(index);
            Changed?.Invoke();
            return true;
        }

        public string CompleteActive()
        {
            if (Active == null)
            {
                return null;
            }

            string computerId = Active.ComputerId;
            completed.Add(computerId);
            Active = null;
            Changed?.Invoke();
            return computerId;
        }

        public bool CancelActive(bool requeue)
        {
            if (Active == null)
            {
                return false;
            }

            if (requeue)
            {
                pending.Add(Active);
            }

            Active = null;
            Changed?.Invoke();
            return true;
        }

        public void Reset()
        {
            pending.Clear();
            completed.Clear();
            Active = null;
            Changed?.Invoke();
        }

        private bool Contains(string computerId) => Active?.ComputerId == computerId || pending.Exists(request => request.ComputerId == computerId);
        private bool IsValidId(string computerId) => !string.IsNullOrWhiteSpace(computerId) && knownComputers.Contains(computerId);
    }
}
