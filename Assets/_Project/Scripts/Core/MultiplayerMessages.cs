using System;
using BlindProtocol.Core;
using UnityEngine;

namespace BlindProtocol.Multiplayer
{
    [Serializable]
    public sealed class MultiplayerCommand
    {
        public MultiplayerCommandType Type;
        public uint Sequence;
        public uint CorrectionRevision;
        public string TargetId;
        public int IntValue;
        public Vector3 Position;
        public float Yaw;
    }

    [Serializable]
    public sealed class WorldObjectSnapshot
    {
        public string Id;
        public bool A;
        public bool B;
        public bool C;
        public bool D;
        public bool E;
        public bool F;
        public int Progress;
    }

    [Serializable]
    public sealed class TransformSnapshot
    {
        public string Id;
        public uint CorrectionRevision;
        public Vector3 Position;
        public float Yaw;
        public int State;
        public bool Flashlight;
        public bool Crouching;
    }

    [Serializable]
    public sealed class GameplaySnapshot
    {
        public ulong Revision;
        public string DifficultyName;
        public MissionVariant Variant;
        public float Alert;
        public bool RedAlert;
        public int CompletedPcs;
        public int CompletedChemicals;
        public int RequiredPcs;
        public int RequiredChemicals;
        public bool MissionComplete;
        public string FieldMessage;
        public string ActiveHackId;
        // BP-01 / BP-11: the host owns the queue and the sequence lock; clients only display them.
        public string[] PendingHackIds;
        public string PuzzleComputerId;
        public float ActiveHackProgress;
        public float ActiveHackRisk;
        public bool CarryingChemical;
        public string CarryingId;
        public int ChemicalBreakageCount;
        public bool LeftConsoleActive;
        public bool RightConsoleActive;
        public bool SwitchComplete;
        public bool EscapeActive;
        public bool EscapeComplete;
        // BP-04 / BP-05: the host owns the countdown; clients display its value and the failure.
        public float EscapeRemaining;
        public bool MissionFailed;
        public string FailureReason;
        public bool CampaignComplete;
        public float MissionSeconds;
        public WorldObjectSnapshot[] Doors;
        public WorldObjectSnapshot[] Computers;
        public WorldObjectSnapshot[] Stations;
        public TransformSnapshot[] Guards;
        public TransformSnapshot[] Agents;
        public MultiplayerAuthoritySnapshot Authority;
        public string LocalAgentId;
        public string ReconnectKey;
    }
}
