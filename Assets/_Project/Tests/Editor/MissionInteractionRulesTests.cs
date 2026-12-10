using BlindProtocol.Core;
using NUnit.Framework;

namespace BlindProtocol.Tests
{
    // Regression cover for the three reported offline short-mission bugs.
    public sealed class MissionInteractionRulesTests
    {
        [Test]
        public void PendingTerminalNoLongerAsksForTheSameRequest()
        {
            TerminalPhase phase = TerminalStateRules.Phase(true, false, false, true);
            string prompt = TerminalStateRules.Prompt(phase, "Intake", "E", 1, 0f);
            Assert.That(phase, Is.EqualTo(TerminalPhase.Requested));
            Assert.That(prompt, Does.Contain("REQUEST PENDING"));
            Assert.That(prompt, Does.Not.Contain("REQUEST HACK"));
            Assert.That(TerminalStateRules.CanRequest(phase), Is.False);
        }

        [Test]
        public void ProcessingTerminalShowsHackerProgress()
        {
            string prompt = TerminalStateRules.Prompt(TerminalStateRules.Phase(true, false, true, false), "Intake", "E", 0, 42f);
            Assert.That(prompt, Does.Contain("HACKER WORKING 42%"));
            Assert.That(prompt, Does.Not.Contain("REQUEST HACK"));
        }

        [Test]
        public void CompletedTerminalReportsCompletionAndBlocksDuplicates()
        {
            TerminalPhase phase = TerminalStateRules.Phase(true, true, false, false);
            string prompt = TerminalStateRules.Prompt(phase, "Intake", "E", 0, 0f);
            Assert.That(phase, Is.EqualTo(TerminalPhase.Complete));
            Assert.That(prompt, Does.Contain("OBJECTIVE COMPLETE"));
            Assert.That(prompt, Does.Not.Contain("REQUEST HACK"));
            Assert.That(TerminalStateRules.CanRequest(phase), Is.False);
            Assert.That(TerminalStateRules.Rejection(phase, "Intake"), Is.Not.Empty);
        }

        [Test]
        public void UnavailableTerminalExplainsTheMissionRule()
        {
            string prompt = TerminalStateRules.Prompt(TerminalStateRules.Phase(false, false, false, false), "Bioprocess", "E", 0, 0f);
            Assert.That(prompt, Does.Contain("NOT REQUIRED"));
        }

        [Test]
        public void TutorialAdvancesWhenTheIntakeRequestIsSubmitted()
        {
            Assert.That(TutorialRules.EvaluateShort(new TutorialRules.ShortState(false, false, false, false, false, false)), Is.EqualTo(0));
            Assert.That(TutorialRules.EvaluateShort(new TutorialRules.ShortState(true, false, false, false, false, false)), Is.EqualTo(1));
        }

        [Test]
        public void TutorialFollowsRealMissionState()
        {
            Assert.That(TutorialRules.EvaluateShort(new TutorialRules.ShortState(true, true, false, false, false, false)), Is.EqualTo(2));
            Assert.That(TutorialRules.EvaluateShort(new TutorialRules.ShortState(true, true, true, false, false, false)), Is.EqualTo(3));
            Assert.That(TutorialRules.EvaluateShort(new TutorialRules.ShortState(true, true, true, true, false, false)), Is.EqualTo(4));
            Assert.That(TutorialRules.EvaluateShort(new TutorialRules.ShortState(true, true, true, true, true, false)), Is.EqualTo(5));
            Assert.That(TutorialRules.EvaluateShort(new TutorialRules.ShortState(true, true, true, true, true, true)), Is.EqualTo(TutorialRules.ShortStepCount));
        }

        [Test]
        public void TutorialNeverSticksWhenALaterActionCompletesFirst()
        {
            // The player delivered the container before the tutorial reached the step.
            Assert.That(TutorialRules.EvaluateShort(new TutorialRules.ShortState(false, true, true, true, true, false)), Is.EqualTo(0));
            Assert.That(TutorialRules.EvaluateShort(new TutorialRules.ShortState(true, true, true, true, true, false)), Is.EqualTo(5));
        }

        [Test]
        public void RoleSwitchIsOfflineOnly()
        {
            Assert.That(LocalRoleRules.CanToggleHackerView(false, false), Is.True);
            Assert.That(LocalRoleRules.CanToggleHackerView(true, false), Is.False);
            Assert.That(LocalRoleRules.CanToggleHackerView(false, true), Is.False);
        }

        [Test]
        public void RoleLabelAndHintMatchTheActiveMode()
        {
            Assert.That(LocalRoleRules.RoleLabel(false), Is.EqualTo("FIELD AGENT"));
            Assert.That(LocalRoleRules.RoleLabel(true), Is.EqualTo("HACKER"));
            Assert.That(LocalRoleRules.RoleHint(false), Does.Contain("TAB"));
            Assert.That(LocalRoleRules.RoleHint(true), Does.Contain("TAB"));
        }
    }
}
