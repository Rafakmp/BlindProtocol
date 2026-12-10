using BlindProtocol.Core;
using NUnit.Framework;
using UnityEngine;

namespace BlindProtocol.Tests
{
    public sealed class GuardGaitTests
    {
        [Test]
        public void StandingStillKeepsTheLegsStraight()
        {
            GaitPose pose = GuardGait.Evaluate(1.3f, 0f);
            Assert.That(pose.LeftHip, Is.EqualTo(0f).Within(.001f));
            Assert.That(pose.RightKnee, Is.EqualTo(0f).Within(.001f));
        }

        [Test]
        public void LegsAlternateAndArmsOpposeThem()
        {
            GaitPose pose = GuardGait.Evaluate(Mathf.PI * .5f, 2f);
            Assert.That(pose.LeftHip, Is.LessThan(0f), "Left leg forward.");
            Assert.That(pose.RightHip, Is.GreaterThan(0f), "Right leg back.");
            Assert.That(pose.LeftArm, Is.GreaterThan(0f), "Left arm back while the left leg is forward.");
        }

        [Test]
        public void RunningStridesFurtherAndLeansMoreThanWalking()
        {
            Assert.That(GuardGait.Swing(3.8f), Is.GreaterThan(GuardGait.Swing(2.1f)));
            Assert.That(GuardGait.CycleLength(3.8f), Is.GreaterThan(GuardGait.CycleLength(2.1f)));
            Assert.That(GuardGait.Evaluate(0f, 3.8f).Lean, Is.GreaterThan(GuardGait.Evaluate(0f, 2.1f).Lean));
        }

        [Test]
        public void OnlyPursuitUsesFullSpeed()
        {
            Assert.That(GuardGait.SpeedFactor(GuardState.Chasing), Is.EqualTo(1f));
            Assert.That(GuardGait.SpeedFactor(GuardState.RedAlert), Is.EqualTo(1f));
            Assert.That(GuardGait.SpeedFactor(GuardState.Patrol), Is.LessThan(GuardGait.SpeedFactor(GuardState.Searching)));
            Assert.That(GuardGait.SpeedFactor(GuardState.Searching), Is.LessThan(1f));
        }
    }
}