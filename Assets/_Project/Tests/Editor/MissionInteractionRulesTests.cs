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
        public void ContainerAvailableShowsTheInteractControl()
        {
            ContainerPhase phase = ContainerStateRules.Phase(true, false, false, false, false, false, false);
            string prompt = ContainerStateRules.Prompt(phase, "Analysis reagent", "E", 0, 3, "1 2 3");
            Assert.That(phase, Is.EqualTo(ContainerPhase.Available));
            Assert.That(prompt, Does.Contain("[E] REQUEST SYNTHESIS"));
            Assert.That(ContainerStateRules.CanStartSynthesis(phase), Is.True);
            Assert.That(ContainerStateRules.Rejection(phase, "Analysis reagent"), Is.Empty);
        }

        [Test]
        public void PendingContainerRequestExplainsTheHackerStep()
        {
            ContainerPhase phase = ContainerStateRules.Phase(true, false, false, false, false, true, false);
            string prompt = ContainerStateRules.Prompt(phase, "Analysis reagent", "E", 0, 3, "1 2 3");
            Assert.That(phase, Is.EqualTo(ContainerPhase.AwaitingAuthorization));
            Assert.That(prompt, Does.Contain("TAB"));
            Assert.That(prompt, Does.Contain("AUTHORIZE"));
            Assert.That(ContainerStateRules.CanStartSynthesis(phase), Is.False);
            Assert.That(ContainerStateRules.Rejection(phase, "Analysis reagent"), Does.Contain("Tab"));
        }

        [Test]
        public void AuthorizedContainerShowsProgressAndReagentKeys()
        {
            ContainerPhase phase = ContainerStateRules.Phase(true, false, false, false, true, false, false);
            string prompt = ContainerStateRules.Prompt(phase, "Analysis reagent", "E", 1, 3, "1 2 3");
            Assert.That(phase, Is.EqualTo(ContainerPhase.AwaitingReagents));
            Assert.That(prompt, Does.Contain("1 OF 3"));
            Assert.That(prompt, Does.Contain("1 2 3"));
            Assert.That(ContainerStateRules.Rejection(phase, "Analysis reagent"), Does.Contain("reagent"));
        }

        [Test]
        public void ReadyContainerCanBeCarriedButNotReRequested()
        {
            ContainerPhase phase = ContainerStateRules.Phase(true, false, false, true, false, false, false);
            string prompt = ContainerStateRules.Prompt(phase, "Analysis reagent", "E", 3, 3, "1 2 3");
            Assert.That(phase, Is.EqualTo(ContainerPhase.ReadyToCarry));
            Assert.That(prompt, Does.Contain("[E] CARRY CONTAINER"));
            Assert.That(ContainerStateRules.CanPickUp(phase), Is.True);
            Assert.That(ContainerStateRules.CanStartSynthesis(phase), Is.False);
        }

        [Test]
        public void TerminalContainerStatesNeverAskAgainAndAlwaysExplain()
        {
            foreach (ContainerPhase phase in new[]
            {
                ContainerPhase.NotRequired, ContainerPhase.Locked, ContainerPhase.InTransit, ContainerPhase.Delivered
            })
            {
                string prompt = ContainerStateRules.Prompt(phase, "Analysis reagent", "E", 0, 3, "1 2 3");
                Assert.That(prompt, Does.Not.Contain("REQUEST SYNTHESIS"), phase.ToString());
                Assert.That(ContainerStateRules.Rejection(phase, "Analysis reagent"), Is.Not.Empty, phase.ToString());
            }
        }

        [Test]
        public void ContainerPhaseKeepsTheLatestMissionState()
        {
            Assert.That(ContainerStateRules.Phase(false, true, true, true, true, true, true), Is.EqualTo(ContainerPhase.NotRequired));
            Assert.That(ContainerStateRules.Phase(true, true, true, true, true, true, true), Is.EqualTo(ContainerPhase.Delivered));
            Assert.That(ContainerStateRules.Phase(true, false, true, true, true, true, true), Is.EqualTo(ContainerPhase.InTransit));
            Assert.That(ContainerStateRules.Phase(true, false, false, true, true, true, true), Is.EqualTo(ContainerPhase.ReadyToCarry));
            Assert.That(ContainerStateRules.Phase(true, false, false, false, true, true, true), Is.EqualTo(ContainerPhase.AwaitingReagents));
            Assert.That(ContainerStateRules.Phase(true, false, false, false, false, true, true), Is.EqualTo(ContainerPhase.AwaitingAuthorization));
            Assert.That(ContainerStateRules.Phase(true, false, false, false, false, false, true), Is.EqualTo(ContainerPhase.Locked));
            Assert.That(ContainerStateRules.Phase(true, false, false, false, false, false, false), Is.EqualTo(ContainerPhase.Available));
        }

        [Test]
        public void MapProjectionPlacesRoomsAndKeepsTheMapAspect()
        {
            UnityEngine.Rect available = new(0f, 0f, 1000f, 400f);
            UnityEngine.Rect map = MapProjection.Fit(available, 96f, 72f);

            Assert.That(map.height, Is.EqualTo(400f).Within(.01f), "The map fills the constrained axis.");
            Assert.That(map.width / map.height, Is.EqualTo(96f / 72f).Within(.001f));
            Assert.That(map.center, Is.EqualTo(available.center));
            Assert.That(map.width, Is.LessThanOrEqualTo(available.width));
        }

        [Test]
        public void MapProjectionNormalizesWorldCornersAndCentres()
        {
            UnityEngine.Vector2 min = new(-48f, -36f);
            UnityEngine.Vector2 max = new(48f, 36f);

            UnityEngine.Vector2 corner = MapProjection.Normalize(new UnityEngine.Vector3(-48f, 0f, -36f), min, max);
            Assert.That(corner.x, Is.EqualTo(0f).Within(.001f));
            Assert.That(corner.y, Is.EqualTo(0f).Within(.001f));

            UnityEngine.Vector2 centre = MapProjection.Normalize(UnityEngine.Vector3.zero, min, max);
            Assert.That(centre.x, Is.EqualTo(.5f).Within(.001f));
            Assert.That(centre.y, Is.EqualTo(.5f).Within(.001f));

            UnityEngine.Rect map = new(-480f, -360f, 960f, 720f);
            UnityEngine.Vector2 point = MapProjection.ToMap(map, centre);
            Assert.That(point.x, Is.EqualTo(0f).Within(.001f));
            Assert.That(point.y, Is.EqualTo(0f).Within(.001f));
        }

        [Test]
        public void MapLabelStaysInsideTheMapAndInsideItsRoomWidth()
        {
            UnityEngine.Rect map = new(-480f, -360f, 960f, 720f);
            UnityEngine.Rect label = MapProjection.LabelRect(map, new UnityEngine.Vector2(.5f, .5f), 23.5f, 96f, 18f, 58f, 190f);

            Assert.That(label.width, Is.EqualTo(190f).Within(.01f), "The label is clamped to the maximum width.");
            Assert.That(map.Contains(label.min), Is.True);
            Assert.That(map.Contains(label.max), Is.True);

            UnityEngine.Rect edge = MapProjection.LabelRect(map, new UnityEngine.Vector2(0f, 0f), 23.5f, 96f, 18f, 300f, 400f);
            Assert.That(edge.width, Is.EqualTo(300f), "The minimum wins when the text needs more width.");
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
