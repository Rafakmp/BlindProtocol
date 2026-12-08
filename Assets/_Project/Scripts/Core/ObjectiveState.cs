using System;
using System.Collections.Generic;

namespace BlindProtocol.Core
{
    public enum ObjectiveCategory
    {
        Computer,
        Chemical
    }

    public sealed class ObjectiveState
    {
        private readonly HashSet<string> requiredComputers;
        private readonly HashSet<string> requiredChemicals;
        private readonly HashSet<string> completedComputers = new();
        private readonly HashSet<string> completedChemicals = new();

        public int RequiredComputers => requiredComputers.Count;
        public int RequiredChemicals => requiredChemicals.Count;
        public int CompletedComputers => completedComputers.Count;
        public int CompletedChemicals => completedChemicals.Count;
        public bool IsComplete => CompletedComputers == RequiredComputers && CompletedChemicals == RequiredChemicals;

        public event Action<ObjectiveCategory, string> ObjectiveCompleted;
        public event Action ProgressReset;

        public ObjectiveState(IEnumerable<string> computerIds, IEnumerable<string> chemicalIds)
        {
            requiredComputers = CreateRequiredSet(computerIds, nameof(computerIds));
            requiredChemicals = CreateRequiredSet(chemicalIds, nameof(chemicalIds));
        }

        public bool CompleteComputer(string id) => Complete(id, requiredComputers, completedComputers, ObjectiveCategory.Computer);
        public bool CompleteChemical(string id) => Complete(id, requiredChemicals, completedChemicals, ObjectiveCategory.Chemical);
        public bool IsComputerComplete(string id) => completedComputers.Contains(id);
        public bool IsChemicalComplete(string id) => completedChemicals.Contains(id);

        public void Reset()
        {
            completedComputers.Clear();
            completedChemicals.Clear();
            ProgressReset?.Invoke();
        }

        private bool Complete(string id, HashSet<string> required, HashSet<string> completed, ObjectiveCategory category)
        {
            if (string.IsNullOrWhiteSpace(id) || !required.Contains(id) || !completed.Add(id))
            {
                return false;
            }

            ObjectiveCompleted?.Invoke(category, id);
            return true;
        }

        private static HashSet<string> CreateRequiredSet(IEnumerable<string> ids, string parameterName)
        {
            if (ids == null)
            {
                throw new ArgumentNullException(parameterName);
            }

            HashSet<string> result = new(StringComparer.Ordinal);
            foreach (string id in ids)
            {
                if (string.IsNullOrWhiteSpace(id) || !result.Add(id))
                {
                    throw new ArgumentException("Objective IDs must be non-empty and unique.", parameterName);
                }
            }

            if (result.Count == 0)
            {
                throw new ArgumentException("At least one objective ID is required.", parameterName);
            }

            return result;
        }
    }
}
