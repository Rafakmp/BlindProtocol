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

        public bool MoveToBack(string computerId)
        {
            int index = pending.FindIndex(request => request.ComputerId == computerId);
            if (index < 0)
            {
                return false;
            }

            HackingRequest request = pending[index];
            request.Priority = 0;
            pending.RemoveAt(index);
            pending.Add(request);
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

    public enum PuzzleSymbol { Circle, Triangle, Square, Cross }

    public enum PuzzleResult { Rejected, Wrong, Failed, Progressed, Solved }

    // BP-11: the rules of the sequence lock. Pure state, so offline and online play share it.
    // A lock is a three-symbol code that must be entered in order before the time runs out.
    public sealed class HackingPuzzleState
    {
        public const int Length = 3;
        public const int SymbolCount = 4;
        public const float DurationSeconds = 9f;
        public const int MaxMistakes = 3;
        public const int MaxFailedLocks = 3;

        private readonly PuzzleSymbol[] code = new PuzzleSymbol[Length];
        private readonly Dictionary<string, int> failedLocks = new(StringComparer.Ordinal);

        public string TargetId { get; private set; }
        public bool Active => TargetId != null;
        public int Step { get; private set; }
        public int Mistakes { get; private set; }
        public float Remaining { get; private set; }
        public IReadOnlyList<PuzzleSymbol> Code => code;

        // One lock at a time: a second Begin is refused until this one ends.
        public bool Begin(string targetId, int seed)
        {
            if (Active || string.IsNullOrWhiteSpace(targetId)) return false;
            Random random = new(seed);
            for (int index = 0; index < Length; index++) code[index] = (PuzzleSymbol)random.Next(SymbolCount);
            TargetId = targetId;
            Step = 0;
            Mistakes = 0;
            Remaining = DurationSeconds;
            return true;
        }

        public PuzzleResult Submit(PuzzleSymbol symbol)
        {
            if (!Active) return PuzzleResult.Rejected;
            if (symbol != code[Step])
            {
                Step = 0;
                if (++Mistakes < MaxMistakes) return PuzzleResult.Wrong;
                TargetId = null;
                return PuzzleResult.Failed;
            }

            if (++Step < Length) return PuzzleResult.Progressed;
            TargetId = null;
            return PuzzleResult.Solved;
        }

        // True exactly once, on the tick that runs the lock out of time.
        public bool Tick(float deltaTime)
        {
            if (!Active || !(deltaTime > 0f)) return false;
            Remaining = Math.Max(0f, Remaining - deltaTime);
            if (Remaining > 0f) return false;
            TargetId = null;
            return true;
        }

        public void Cancel() => TargetId = null;

        public int RegisterFailure(string targetId)
        {
            failedLocks.TryGetValue(targetId, out int count);
            failedLocks[targetId] = ++count;
            return count;
        }

        public void ClearFailures(string targetId) => failedLocks.Remove(targetId);

        public void Reset()
        {
            Cancel();
            failedLocks.Clear();
        }
    }
}
