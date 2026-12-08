using System;
using UnityEngine;

namespace BlindProtocol.Core
{
    public enum MissionDifficulty { Relaxed, Standard, Intense }

    [Serializable]
    public sealed class DifficultyProfile
    {
        public MissionDifficulty difficulty;
        [Range(.1f, 2f)] public float alertMultiplier = 1f;
        [Range(1f, 4.4f)] public float guardSpeed = 3.8f;
        [Min(1f)] public float hackingSeconds = 6f;
        [Min(1f)] public float synchronizationSeconds = 8f;
    }

    [CreateAssetMenu(menuName = "Blind Protocol/Mission Configuration")]
    public sealed class MissionConfiguration : ScriptableObject
    {
        public const string DifficultyKey = "bp.settings.difficulty";
        [SerializeField] private DifficultyProfile[] profiles =
        {
            new() { difficulty=MissionDifficulty.Relaxed, alertMultiplier=.65f, guardSpeed=3.2f, hackingSeconds=5f, synchronizationSeconds=12f },
            new() { difficulty=MissionDifficulty.Standard },
            new() { difficulty=MissionDifficulty.Intense, alertMultiplier=1.3f, guardSpeed=4.2f, hackingSeconds=8f, synchronizationSeconds=6f }
        };
        [SerializeField] private ChemicalReagent[] analysis = { ChemicalReagent.Alpha, ChemicalReagent.Beta, ChemicalReagent.Gamma };
        [SerializeField] private ChemicalReagent[] bioprocess = { ChemicalReagent.Gamma, ChemicalReagent.Alpha, ChemicalReagent.Beta };
        [SerializeField] private ChemicalReagent[] containment = { ChemicalReagent.Beta, ChemicalReagent.Gamma, ChemicalReagent.Alpha, ChemicalReagent.Gamma };

        public static MissionDifficulty Selected => (MissionDifficulty)Mathf.Clamp(PlayerPrefs.GetInt(DifficultyKey, 1), 0, 2);

        public DifficultyProfile GetProfile(MissionDifficulty difficulty)
        {
            DifficultyProfile profile = Array.Find(profiles, candidate => candidate != null && candidate.difficulty == difficulty);
            if (profile == null || !Valid(profile.alertMultiplier, .1f, 2f) || !Valid(profile.guardSpeed, 1f, 4.4f)
                || !Valid(profile.hackingSeconds, 1f, 60f) || !Valid(profile.synchronizationSeconds, 1f, 60f))
                throw new InvalidOperationException("Invalid or missing difficulty profile: " + difficulty);
            // Runtime copies protect active missions from later preference/asset edits.
            return new DifficultyProfile { difficulty=difficulty, alertMultiplier=profile.alertMultiplier, guardSpeed=profile.guardSpeed,
                hackingSeconds=profile.hackingSeconds, synchronizationSeconds=profile.synchronizationSeconds };
        }

        private static bool Valid(float value, float min, float max) => !float.IsNaN(value) && value >= min && value <= max;

        public ChemicalRecipe[] CreateRecipes()
        {
            foreach (ChemicalReagent[] sequence in new[] { analysis, bioprocess, containment })
            {
                if (sequence == null || sequence.Length == 0 || sequence.Length > 12) throw new InvalidOperationException("Invalid reagent sequence length.");
                foreach (ChemicalReagent reagent in sequence)
                    if (!Enum.IsDefined(typeof(ChemicalReagent), reagent)) throw new InvalidOperationException("Unknown reagent in mission configuration.");
            }
            return new[] { new ChemicalRecipe("chemical-a", analysis), new ChemicalRecipe("chemical-b", bioprocess), new ChemicalRecipe("chemical-special", containment) };
        }
    }
}
