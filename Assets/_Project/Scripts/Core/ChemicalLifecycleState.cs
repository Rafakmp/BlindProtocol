using System;
using System.Collections.Generic;

namespace BlindProtocol.Core
{
    public enum ChemicalStatus
    {
        Locked,
        Available,
        WaitingForHacker,
        AwaitingInput,
        ReadyToCarry,
        Carried,
        Delivered,
        Broken
    }

    public enum ChemicalReagent
    {
        Alpha,
        Beta,
        Gamma
    }

    public enum ChemicalInputResult
    {
        Rejected,
        Accepted,
        Completed,
        Failed
    }

    public sealed class ChemicalRecipe
    {
        public string ChemicalId { get; }
        public IReadOnlyList<ChemicalReagent> Reagents { get; }

        public ChemicalRecipe(string chemicalId, params ChemicalReagent[] reagents)
        {
            if (string.IsNullOrWhiteSpace(chemicalId) || reagents == null || reagents.Length == 0)
            {
                throw new ArgumentException("A chemical recipe requires an ID and at least one reagent.");
            }

            ChemicalId = chemicalId;
            Reagents = Array.AsReadOnly((ChemicalReagent[])reagents.Clone());
        }
    }

    public sealed class ChemicalLifecycleState
    {
        private readonly Dictionary<string, ChemicalStatus> states;
        private readonly Dictionary<string, ChemicalRecipe> recipes;
        private readonly Dictionary<string, int> inputProgress = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> carriedByAgent = new(StringComparer.Ordinal);

        public int BreakageCount { get; private set; }
        public int FailedInputCount { get; private set; }
        public string CarriedChemicalId => GetCarried("agent-local-01");
        public string GetCarried(string agentId) => carriedByAgent.TryGetValue(agentId, out string id) ? id : null;

        public event Action<string, ChemicalStatus> StateChanged;
        public event Action<int> ChemicalBroken;
        public event Action BreakageLimitReached;

        public ChemicalLifecycleState(IEnumerable<string> availableIds, string lockedId, IEnumerable<ChemicalRecipe> configuredRecipes = null)
        {
            states = new Dictionary<string, ChemicalStatus>(StringComparer.Ordinal);
            foreach (string id in availableIds ?? throw new ArgumentNullException(nameof(availableIds)))
            {
                AddUnique(id, ChemicalStatus.Available);
            }

            AddUnique(lockedId, ChemicalStatus.Locked);
            recipes = CreateRecipes(configuredRecipes);
        }

        public ChemicalStatus GetStatus(string id) => states.TryGetValue(id, out ChemicalStatus status) ? status : throw new ArgumentException("Unknown chemical ID.", nameof(id));
        public bool Unlock(string id) => Transition(id, ChemicalStatus.Locked, ChemicalStatus.Available);
        public bool RequestSynthesis(string id)
        {
            if (!states.TryGetValue(id, out ChemicalStatus current) || (current != ChemicalStatus.Available && current != ChemicalStatus.Broken))
            {
                return false;
            }

            Set(id, ChemicalStatus.WaitingForHacker);
            return true;
        }
        public bool AuthorizeSynthesis(string id)
        {
            if (!Transition(id, ChemicalStatus.WaitingForHacker, ChemicalStatus.AwaitingInput))
            {
                return false;
            }

            inputProgress[id] = 0;
            return true;
        }

        public IReadOnlyList<ChemicalReagent> GetRecipe(string id) => recipes.TryGetValue(id, out ChemicalRecipe recipe)
            ? recipe.Reagents
            : throw new ArgumentException("Unknown chemical ID.", nameof(id));

        public int GetInputProgress(string id) => inputProgress.TryGetValue(id, out int progress) ? progress : 0;

        public ChemicalInputResult SubmitInput(string id, ChemicalReagent reagent)
        {
            if (!states.TryGetValue(id, out ChemicalStatus status) || status != ChemicalStatus.AwaitingInput)
            {
                return ChemicalInputResult.Rejected;
            }

            ChemicalRecipe recipe = recipes[id];
            int progress = GetInputProgress(id);
            if (recipe.Reagents[progress] != reagent)
            {
                inputProgress[id] = 0;
                FailedInputCount++;
                return ChemicalInputResult.Failed;
            }

            progress++;
            inputProgress[id] = progress;
            if (progress < recipe.Reagents.Count)
            {
                return ChemicalInputResult.Accepted;
            }

            Set(id, ChemicalStatus.ReadyToCarry);
            return ChemicalInputResult.Completed;
        }

        public bool PickUp(string id, string agentId = "agent-local-01")
        {
            if (string.IsNullOrWhiteSpace(agentId) || GetCarried(agentId) != null || !Transition(id, ChemicalStatus.ReadyToCarry, ChemicalStatus.Carried))
            {
                return false;
            }

            carriedByAgent.Add(agentId, id);
            return true;
        }

        public string DeliverCarried(string agentId = "agent-local-01")
        {
            string carriedId = GetCarried(agentId);
            if (carriedId == null)
            {
                return null;
            }

            string id = carriedId;
            carriedByAgent.Remove(agentId);
            Set(id, ChemicalStatus.Delivered);
            return id;
        }

        public string BreakCarried(string agentId = "agent-local-01")
        {
            string carriedId = GetCarried(agentId);
            if (carriedId == null)
            {
                return null;
            }

            string id = carriedId;
            carriedByAgent.Remove(agentId);
            Set(id, ChemicalStatus.Broken);
            BreakageCount++;
            ChemicalBroken?.Invoke(BreakageCount);
            if (BreakageCount == 3)
            {
                BreakageLimitReached?.Invoke();
            }

            return id;
        }

        private bool Transition(string id, ChemicalStatus expected, ChemicalStatus next)
        {
            if (!states.TryGetValue(id, out ChemicalStatus current) || current != expected)
            {
                return false;
            }

            Set(id, next);
            return true;
        }

        private void Set(string id, ChemicalStatus status)
        {
            states[id] = status;
            StateChanged?.Invoke(id, status);
        }

        private void AddUnique(string id, ChemicalStatus status)
        {
            if (string.IsNullOrWhiteSpace(id) || !states.TryAdd(id, status))
            {
                throw new ArgumentException("Chemical IDs must be non-empty and unique.");
            }
        }

        private Dictionary<string, ChemicalRecipe> CreateRecipes(IEnumerable<ChemicalRecipe> configuredRecipes)
        {
            Dictionary<string, ChemicalRecipe> result = new(StringComparer.Ordinal);
            if (configuredRecipes != null)
            {
                foreach (ChemicalRecipe recipe in configuredRecipes)
                {
                    if (recipe == null || !states.ContainsKey(recipe.ChemicalId) || !result.TryAdd(recipe.ChemicalId, recipe))
                    {
                        throw new ArgumentException("Recipes must reference each configured chemical exactly once.", nameof(configuredRecipes));
                    }
                }
            }

            foreach (string id in states.Keys)
            {
                if (!result.ContainsKey(id))
                {
                    result.Add(id, new ChemicalRecipe(id, ChemicalReagent.Alpha));
                }
            }

            return result;
        }
    }
}
