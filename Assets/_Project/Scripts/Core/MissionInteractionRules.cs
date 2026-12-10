using System;

namespace BlindProtocol.Core
{
    public enum TerminalPhase { NotRequired, Available, Requested, Processing, Complete }

    // Pure rules for terminal prompts, HUD labels and duplicate-request feedback.
    // Gameplay state stays in PrototypeGameManager; these helpers only read it.
    public static class TerminalStateRules
    {
        public static TerminalPhase Phase(bool required, bool complete, bool processing, bool requested)
        {
            if (!required) return TerminalPhase.NotRequired;
            if (complete) return TerminalPhase.Complete;
            if (processing) return TerminalPhase.Processing;
            return requested ? TerminalPhase.Requested : TerminalPhase.Available;
        }

        public static bool CanRequest(TerminalPhase phase) => phase == TerminalPhase.Available;

        public static string Prompt(TerminalPhase phase, string name, string interactKey, int queuePosition, float progressPercent)
        {
            switch (phase)
            {
                case TerminalPhase.NotRequired:
                    return name + " // NOT REQUIRED IN THIS MISSION";
                case TerminalPhase.Complete:
                    return name + " // HACKED // OBJECTIVE COMPLETE";
                case TerminalPhase.Processing:
                    return name + " // HACKER WORKING " + progressPercent.ToString("0") + "%";
                case TerminalPhase.Requested:
                    return name + " // REQUEST PENDING // QUEUE " + Math.Max(1, queuePosition);
                default:
                    return "[" + interactKey + "] REQUEST HACK // " + name;
            }
        }

        public static string Rejection(TerminalPhase phase, string name) => phase switch
        {
            TerminalPhase.Complete => name + " is already hacked. No new request is needed.",
            TerminalPhase.Processing => name + " is being processed by the Hacker. Wait for completion.",
            TerminalPhase.Requested => name + " request is already in the queue.",
            TerminalPhase.NotRequired => name + " is not a target in this mission.",
            _ => string.Empty
        };
    }

    // Short-mission tutorial progress. Each step reads a real mission state change.
    public static class TutorialRules
    {
        public const int ShortStepCount = 6;

        public readonly struct ShortState
        {
            public readonly bool IntakeRequested;
            public readonly bool IntakeComplete;
            public readonly bool ArchiveComplete;
            public readonly bool SynthesisReady;
            public readonly bool Delivered;
            public readonly bool Extracted;

            public ShortState(bool intakeRequested, bool intakeComplete, bool archiveComplete,
                bool synthesisReady, bool delivered, bool extracted)
            {
                IntakeRequested = intakeRequested;
                IntakeComplete = intakeComplete;
                ArchiveComplete = archiveComplete;
                SynthesisReady = synthesisReady;
                Delivered = delivered;
                Extracted = extracted;
            }
        }

        // Returns the first step that is not complete, or ShortStepCount when the mission is done.
        // A step completed before its instruction appears is skipped, so the tutorial never sticks.
        public static int EvaluateShort(ShortState state)
        {
            bool[] satisfied =
            {
                state.IntakeRequested,
                state.IntakeComplete,
                state.ArchiveComplete,
                state.SynthesisReady,
                state.Delivered,
                state.Extracted
            };
            for (int index = 0; index < satisfied.Length; index++)
                if (!satisfied[index]) return index;
            return ShortStepCount;
        }
    }

    // The offline short mission lets one player hold both roles.
    public static class LocalRoleRules
    {
        public static bool CanToggleHackerView(bool online, bool menuOpen) => !online && !menuOpen;
        public static string RoleLabel(bool hackerView) => hackerView ? "HACKER" : "FIELD AGENT";
        public static string RoleHint(bool hackerView) => hackerView
            ? "TAB: BACK TO THE FIELD AGENT"
            : "TAB: OPEN HACKER TOOLS";
    }
}
