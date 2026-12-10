using System;
using System.Collections.Generic;
using System.Linq;

namespace BlindProtocol.Core
{
    // Campaign progression over the missions that are actually configured. The game currently has one
    // mission (its Short and Full variants are chosen by team size), so finishing it finishes the campaign.
    // Only the authority records results; failures record nothing.
    public sealed class CampaignState
    {
        public static readonly string[] ConfiguredMissions = { "facility-heist" };

        private readonly string[] missions;
        private readonly HashSet<string> completed = new(StringComparer.Ordinal);

        public CampaignState(IEnumerable<string> missionIds)
        {
            missions = (missionIds ?? throw new ArgumentNullException(nameof(missionIds))).Distinct(StringComparer.Ordinal).ToArray();
            if (missions.Length == 0 || missions.Any(string.IsNullOrWhiteSpace))
                throw new ArgumentException("A campaign needs at least one named mission.", nameof(missionIds));
        }

        public int Total => missions.Length;
        public int CompletedCount => completed.Count;
        public bool Complete => completed.Count == missions.Length;
        // The first mission still to be finished, or null when the campaign is done.
        public string CurrentMission => missions.FirstOrDefault(id => !completed.Contains(id));

        // True exactly once: for the success that finishes the last remaining mission.
        public bool RegisterMissionSuccess(string missionId)
        {
            if (missionId == null || !missions.Contains(missionId) || !completed.Add(missionId)) return false;
            return Complete;
        }

        public void Reset() => completed.Clear();
    }
}
