using System;
using BlindProtocol.Core;
using NUnit.Framework;

namespace BlindProtocol.Tests
{
    public sealed class CampaignStateTests
    {
        [Test]
        public void TheShippedCampaignHasOneMissionAndItIsTheFinalOne()
        {
            CampaignState campaign = new(CampaignState.ConfiguredMissions);
            Assert.That(campaign.Total, Is.EqualTo(1));
            Assert.That(campaign.RegisterMissionSuccess(campaign.CurrentMission), Is.True);
            Assert.That(campaign.Complete, Is.True);
        }

        [Test]
        public void AnIntermediateMissionDoesNotCompleteTheCampaign()
        {
            // Test-only mission list. The game itself configures one mission.
            CampaignState campaign = new(new[] { "first", "second" });

            Assert.That(campaign.RegisterMissionSuccess("first"), Is.False);
            Assert.That(campaign.Complete, Is.False);
            Assert.That(campaign.CurrentMission, Is.EqualTo("second"));
            Assert.That(campaign.RegisterMissionSuccess("second"), Is.True);
            Assert.That(campaign.Complete, Is.True);
        }

        [Test]
        public void DuplicateAndUnknownSuccessEventsAreIgnored()
        {
            CampaignState campaign = new(new[] { "first", "second" });
            campaign.RegisterMissionSuccess("first");
            Assert.That(campaign.RegisterMissionSuccess("first"), Is.False);
            Assert.That(campaign.RegisterMissionSuccess("not-a-mission"), Is.False);
            Assert.That(campaign.CompletedCount, Is.EqualTo(1));

            Assert.That(campaign.RegisterMissionSuccess("second"), Is.True);
            Assert.That(campaign.RegisterMissionSuccess("second"), Is.False, "Victory triggers once.");
        }

        [Test]
        public void AFailedMissionRecordsNothing()
        {
            EscapeState escape = new();
            escape.Begin(10f);
            escape.Expire(10d + EscapeState.CountdownSeconds);
            CampaignState campaign = new(CampaignState.ConfiguredMissions);

            Assert.That(escape.Failed, Is.True);
            Assert.That(escape.TryComplete(true), Is.False, "A failed mission can never also succeed.");
            Assert.That(campaign.CompletedCount, Is.Zero);
            Assert.That(campaign.Complete, Is.False);
        }

        [Test]
        public void ReplayStartsTheCampaignOver()
        {
            CampaignState campaign = new(CampaignState.ConfiguredMissions);
            campaign.RegisterMissionSuccess(campaign.CurrentMission);
            campaign.Reset();

            Assert.That(campaign.Complete, Is.False);
            Assert.That(campaign.CompletedCount, Is.Zero);
            Assert.That(campaign.RegisterMissionSuccess(campaign.CurrentMission), Is.True);
        }

        [Test]
        public void AnEmptyCampaignIsRejected()
        {
            Assert.Throws<ArgumentException>(() => new CampaignState(Array.Empty<string>()));
        }
    }
}
