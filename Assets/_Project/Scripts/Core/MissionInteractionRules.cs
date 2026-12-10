using System;
using UnityEngine;

namespace BlindProtocol.Core
{
    public enum TerminalPhase { NotRequired, Available, Requested, Processing, Complete }

    // BP-05: the exit airlock fills the south-east corner of the Dispatch room. Its door faces the
    // room, and an Agent has extracted once they have walked through it into the chamber.
    public static class ExitAirlockRules
    {
        public const float WestOffset = 6f;      // chamber west wall, from the room centre
        public const float DoorOffsetZ = -6f;    // door wall
        public const float EastOffset = 11.82f;  // inner face of the room side wall
        public const float SouthOffset = -10.82f; // inner face of the room portal wall
        public const float DoorWidth = 2.4f;

        public static Vector3 DoorPosition(Vector3 room) => room + new Vector3((WestOffset + EastOffset) * .5f, 0f, DoorOffsetZ);

        public static Vector3 ChamberPosition(Vector3 room) =>
            room + new Vector3((WestOffset + EastOffset) * .5f, 0f, (DoorOffsetZ + SouthOffset) * .5f);

        public static bool IsThrough(Vector3 room, Vector3 position)
        {
            Vector3 local = position - room;
            return local.x > WestOffset && local.x < EastOffset
                && local.z < DoorOffsetZ - .45f && local.z > SouthOffset - .2f
                && local.y > -.5f && local.y < 2.5f;
        }
    }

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

    // Container lifecycle as one phase, so one prompt and one rejection cover every state.
    // The manager owns the state; these helpers only read it and stay testable without a scene.
    public enum ContainerPhase
    {
        NotRequired, Locked, Available, AwaitingAuthorization, AwaitingReagents, ReadyToCarry, InTransit, Delivered
    }

    public static class ContainerStateRules
    {
        public static ContainerPhase Phase(bool required, bool delivered, bool inTransit, bool readyToCarry,
            bool awaitingReagents, bool awaitingAuthorization, bool locked)
        {
            if (!required) return ContainerPhase.NotRequired;
            if (delivered) return ContainerPhase.Delivered;
            if (inTransit) return ContainerPhase.InTransit;
            if (readyToCarry) return ContainerPhase.ReadyToCarry;
            if (awaitingReagents) return ContainerPhase.AwaitingReagents;
            if (awaitingAuthorization) return ContainerPhase.AwaitingAuthorization;
            return locked ? ContainerPhase.Locked : ContainerPhase.Available;
        }

        public static bool CanStartSynthesis(ContainerPhase phase) => phase == ContainerPhase.Available;
        public static bool CanPickUp(ContainerPhase phase) => phase == ContainerPhase.ReadyToCarry;

        // Every phase names the exact next control, so a player never has to guess.
        public static string Prompt(ContainerPhase phase, string name, string interactKey, int progress, int total,
            string reagentKeys)
        {
            switch (phase)
            {
                case ContainerPhase.NotRequired:
                    return name + " // NOT REQUIRED IN THIS MISSION";
                case ContainerPhase.Locked:
                    return name + " // LOCKED // SPECIAL REAGENT NEEDS THE TWO-AGENT SWITCH";
                case ContainerPhase.Delivered:
                    return name + " // DELIVERED // OBJECTIVE COMPLETE";
                case ContainerPhase.InTransit:
                    return name + " // CONTAINER IN TRANSIT // WALK IT TO DISPATCH";
                case ContainerPhase.ReadyToCarry:
                    return "[" + interactKey + "] CARRY CONTAINER // " + name;
                case ContainerPhase.AwaitingReagents:
                    return name + " // AUTHORIZED // " + progress + " OF " + Math.Max(1, total)
                        + " REAGENTS // ENTER " + reagentKeys;
                case ContainerPhase.AwaitingAuthorization:
                    return name + " // REQUEST SENT // [TAB] HACKER VIEW: AUTHORIZE";
                default:
                    return "[" + interactKey + "] REQUEST SYNTHESIS // " + name;
            }
        }

        // An accepted interaction returns an empty string; every other phase explains what is missing.
        public static string Rejection(ContainerPhase phase, string name) => phase switch
        {
            ContainerPhase.NotRequired => name + " is not a target in this mission.",
            ContainerPhase.Locked => name + " is locked. The special reagent needs the two-Agent switch.",
            ContainerPhase.AwaitingAuthorization => name + " request is pending. Press Tab for Hacker view and authorize it.",
            ContainerPhase.AwaitingReagents => name + " is authorized. Enter the reagent sequence with the reagent keys.",
            ContainerPhase.InTransit => "A container is already in transit. Deliver it at Dispatch first.",
            ContainerPhase.Delivered => name + " is already delivered.",
            _ => string.Empty
        };
    }

    // BP-07: one projection for the map graphic and the room labels, so the two can never disagree.
    // Pure math, testable without a scene.
    public static class MapProjection
    {
        public static Vector2 Normalize(Vector3 world, Vector2 minimum, Vector2 maximum) => new(
            Mathf.InverseLerp(minimum.x, maximum.x, world.x),
            Mathf.InverseLerp(minimum.y, maximum.y, world.z));

        // Largest aspect-correct rectangle that fits inside the available space, centred.
        public static Rect Fit(Rect available, float worldWidth, float worldHeight)
        {
            if (available.width <= .01f || available.height <= .01f || worldWidth <= .01f || worldHeight <= .01f)
                return available;
            float aspect = worldWidth / worldHeight;
            float width = available.width;
            float height = available.height;
            if (width / height > aspect) width = height * aspect; else height = width / aspect;
            return new Rect(available.center.x - width * .5f, available.center.y - height * .5f, width, height);
        }

        public static Vector2 ToMap(Rect map, Vector2 normalized) => new(
            Mathf.Lerp(map.xMin, map.xMax, Mathf.Clamp01(normalized.x)),
            Mathf.Lerp(map.yMin, map.yMax, Mathf.Clamp01(normalized.y)));

        // Label width follows the room size in the map, clamped so the text always fits in the room.
        public static Rect LabelRect(Rect map, Vector2 normalized, float roomWidthWorld, float worldWidth,
            float height, float minWidth, float maxWidth)
        {
            float width = Mathf.Clamp(map.width * roomWidthWorld / Mathf.Max(.01f, worldWidth), minWidth, maxWidth);
            Vector2 center = ToMap(map, normalized);
            return new Rect(center.x - width * .5f, center.y - height * .5f, width, height);
        }
    }
}
