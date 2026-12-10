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

    /// <summary>
    /// BP-11: a short, deterministic 3-symbol sequence lock that the Hacker must solve before
    /// a terminal hack can start or a chemical synthesis can be authorized. The rules are the same
    /// in offline solo play and online play; in online play the host (which is the Hacker) owns the
    /// result. Puzzle state is never broadcast as a separate message — it drives the existing terminal-
    /// and chemical-authority paths below it.
    /// </summary>
    public enum PuzzleSymbol
    {
        Circle = 0,
        Triangle = 1,
        Square = 2,
        Cross = 3,
    }

    public enum PuzzleTarget
    {
        Terminal = 0,
        Chemistry = 1,
    }

    public enum PuzzleResult
    {
        Rejected = 0,
        Wrong = 1,
        Progressed = 2,
        Solved = 3,
    }

    public sealed class HackingPuzzleState
    {
        public const int Length = 3;
        public const float DurationSeconds = 10f;
        public PuzzleTarget Target { get; private set; }
        public string TargetId { get; private set; }
        public int Step { get; private set; }
        public int Attempts { get; private set; }
        public float Remaining { get; private set; }
        public bool Active { get; private set; }
        public bool Expired { get; private set; }
        public bool Solved { get; private set; }
        public string Message { get; private set; }

        private readonly List<PuzzleSymbol> expected = new(Length);
        private readonly List<string> clues = new(Length);

        public IReadOnlyList<PuzzleSymbol> Expected => expected;
        public IReadOnlyList<string> Clues => clues;
        public string TargetLabel { get; private set; }

        public bool Begin(PuzzleTarget target, string targetId, string targetLabel)
        {
            if (Active || string.IsNullOrWhiteSpace(targetId) || string.IsNullOrWhiteSpace(targetLabel))
                return false;
            Target = target;
            TargetId = targetId;
            TargetLabel = targetLabel;
            expected.Clear();
            expected.AddRange(PuzzleSolver.Sequence(target, targetId));
            clues.Clear();
            for (int index = 0; index < Length; index++)
                clues.Add(PuzzleSolver.Clue(expected[index]));
            Step = 0;
            Attempts = 0;
            Remaining = DurationSeconds;
            Expired = false;
            Solved = false;
            Active = true;
            Message = "Enter the next symbol.";
            return true;
        }

        /// <summary>Set the target label after Begin so the HUD can show the correct station/computer name.</summary>
        public void SetTargetLabel(string label)
        {
            if (!Active) return;
            TargetLabel = label;
        }

        public PuzzleResult Submit(PuzzleSymbol symbol)
        {
            if (!Active)
                return PuzzleResult.Rejected;
            if (Solved)
                return PuzzleResult.Rejected;
            if (Expired)
                return PuzzleResult.Rejected;

            if (symbol != expected[Step])
            {
                int start = Step;
                for (int index = 0; index <= start; index++)
                    if (expected[index] == symbol)
                        return PuzzleResult.Rejected;
                Step = 0;
                Attempts++;
                Message = "Wrong symbol. Reset the sequence.";
                return PuzzleResult.Wrong;
            }

            Step++;
            if (Step >= Length)
            {
                Solved = true;
                Message = $"Sequence accepted. {TargetLabel} is authorized.";
                return PuzzleResult.Solved;
            }

            Message = $"Correct. Enter the next symbol.";
            return PuzzleResult.Progressed;
        }

        public bool Tick(float deltaTime)
        {
            if (!Active)
                return false;
            Remaining -= deltaTime;
            if (Remaining > 0f)
                return false;
            Expired = true;
            Message = "Sequence timed out. The request stays queued.";
            Active = false;
            TargetId = null;
            return true;
        }

        public void Cancel()
        {
            Active = false;
            Expired = false;
            Solved = false;
            if (TargetId != null)
            {
                TargetId = null;
                Message = "Sequence cancelled. The request stays queued.";
            }
        }

        private static class PuzzleSolver
        {
            public static IReadOnlyList<PuzzleSymbol> Sequence(PuzzleTarget target, string id)
            {
                int hash = Hash("");
                foreach (char c in id)
                    hash = (hash ^ c) * 16777619;
                hash %= 24;
                PuzzleSymbol[] symbols = new[] { PuzzleSymbol.Circle, PuzzleSymbol.Triangle, PuzzleSymbol.Square, PuzzleSymbol.Cross };
                return ArgumentPermutation(symbols, hash);
            }

            private static int Hash(string text)
            {
                unchecked
                {
                    uint value = 2166136261;
                    foreach (char c in text)
                    {
                        value ^= c;
                        value *= 16777619;
                    }
                    return (int)value;
                }
            }

            private static IReadOnlyList<PuzzleSymbol> ArgumentPermutation(PuzzleSymbol[] source, int index)
            {
                PuzzleSymbol[] result = new PuzzleSymbol[3];
                PuzzleSymbol[] rotated = new PuzzleSymbol[4];
                for (int i = 0; i < 4; i++)
                    rotated[i] = source[(i + index) % 4];
                for (int i = 0; i < 3; i++)
                    result[i] = rotated[i];
                return result;
            }

            private static readonly Dictionary<PuzzleSymbol, string> ClueTexts = new(SymbolEqualityComparer.Ordinal)
            {
                [PuzzleSymbol.Circle] = "CIRCLE // no straight edge",
                [PuzzleSymbol.Triangle] = "TRIANGLE // three straight edges",
                [PuzzleSymbol.Square] = "SQUARE // four straight edges",
                [PuzzleSymbol.Cross] = "CROSS // two crossing lines",
            };

            public static string Clue(PuzzleSymbol symbol) => ClueTexts[symbol];
        }

        private sealed class SymbolEqualityComparer : IEqualityComparer<PuzzleSymbol>
        {
            public static readonly SymbolEqualityComparer Ordinal = new();

            public bool Equals(PuzzleSymbol x, PuzzleSymbol y) => x == y;
            public int GetHashCode(PuzzleSymbol obj) => (int)obj;
        }
    }
}
