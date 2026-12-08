using System;
using System.Collections.Generic;

namespace BlindProtocol.Core
{
    public enum MissionVariant { Short, Full }

    public sealed class MissionPlan
    {
        public static readonly MissionPlan Short = new(MissionVariant.Short,
            new[] { "pc-alpha", "pc-beta" }, new[] { "chemical-a" });
        public static readonly MissionPlan Full = new(MissionVariant.Full,
            new[] { "pc-alpha", "pc-beta", "pc-gamma" }, new[] { "chemical-a", "chemical-b", "chemical-special" });
        public MissionVariant Variant { get; }
        public IReadOnlyList<string> Computers { get; }
        public IReadOnlyList<string> Chemicals { get; }
        public bool RequiresTwoAgents => Variant == MissionVariant.Full;

        private MissionPlan(MissionVariant variant, string[] computers, string[] chemicals)
        { Variant = variant; Computers = Array.AsReadOnly(computers); Chemicals = Array.AsReadOnly(chemicals); }

        public static MissionPlan ForAgents(int count) => count switch
        {
            1 => Short, 2 or 3 => Full,
            _ => throw new ArgumentOutOfRangeException(nameof(count), "Missions require one to three Field Agents.")
        };
    }
}
