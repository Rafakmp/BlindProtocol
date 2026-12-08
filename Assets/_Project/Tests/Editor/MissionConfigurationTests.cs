using BlindProtocol.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BlindProtocol.Tests
{
    public sealed class MissionConfigurationTests
    {
        [Test]
        public void PackagedContentAndMissionAssetsArePresentAndValid()
        {
            LaboratoryContent content = Resources.Load<LaboratoryContent>("BlindProtocol/Laboratory");
            MissionConfiguration mission = Resources.Load<MissionConfiguration>("BlindProtocol/Mission");
            Assert.That(content, Is.Not.Null);
            Assert.That(mission, Is.Not.Null);
            Assert.That(content.CreateLayout().Rooms.Count, Is.EqualTo(6));
            Assert.That(mission.GetProfile(MissionDifficulty.Standard).hackingSeconds, Is.EqualTo(6));
        }

        [Test]
        public void NonFinitePatrolRouteIsRejected()
        {
            var content = ScriptableObject.CreateInstance<LaboratoryContent>();
            try
            {
                content.InitializeDefault();
                content.Guards[0].waypoints[0] = new Vector3(float.NaN, 0, 0);
                Assert.Throws<System.InvalidOperationException>(() => content.CreateLayout());
            }
            finally { Object.DestroyImmediate(content); }
        }

        [TestCase(MissionDifficulty.Relaxed)]
        [TestCase(MissionDifficulty.Standard)]
        [TestCase(MissionDifficulty.Intense)]
        public void PresetsAreValidAndSlowerThanUnburdenedAgent(MissionDifficulty difficulty)
        {
            var configuration = ScriptableObject.CreateInstance<MissionConfiguration>();
            try
            {
                var profile = configuration.GetProfile(difficulty);
                Assert.That(profile.guardSpeed, Is.LessThan(4.5f));
                Assert.That(profile.synchronizationSeconds, Is.GreaterThan(0));
                profile.guardSpeed = 99;
                Assert.That(configuration.GetProfile(difficulty).guardSpeed, Is.LessThan(4.5f), "Runtime profile must be a copy.");
                Assert.That(configuration.CreateRecipes().Length, Is.EqualTo(3));
            }
            finally { Object.DestroyImmediate(configuration); }
        }

        [Test]
        public void StandardPreservesExistingPacing()
        {
            var configuration = ScriptableObject.CreateInstance<MissionConfiguration>();
            try
            {
                var standard = configuration.GetProfile(MissionDifficulty.Standard);
                Assert.That(standard.alertMultiplier, Is.EqualTo(1));
                Assert.That(standard.guardSpeed, Is.EqualTo(3.8f));
                Assert.That(standard.hackingSeconds, Is.EqualTo(6));
                Assert.That(standard.synchronizationSeconds, Is.EqualTo(8));
            }
            finally { Object.DestroyImmediate(configuration); }
        }

        [Test]
        public void ContentSurvivesUnitySerializationWithoutChangingGeometryOrRoutes()
        {
            var content = ScriptableObject.CreateInstance<LaboratoryContent>();
            var loaded = ScriptableObject.CreateInstance<LaboratoryContent>();
            try
            {
                content.InitializeDefault();
                EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(content), loaded);
                LaboratoryLayout original = content.CreateLayout(), restored = loaded.CreateLayout();
                Assert.That(restored.Items.Count, Is.EqualTo(original.Items.Count));
                Assert.That(restored.Rooms.Count, Is.EqualTo(6));
                Assert.That(restored.Blocks.Count, Is.EqualTo(original.Blocks.Count));
                Assert.That(restored.AgentSpawn, Is.EqualTo(original.AgentSpawn));
                for (int index = 0; index < restored.Blocks.Count; index++)
                {
                    Assert.That(restored.Blocks[index].Position, Is.EqualTo(original.Blocks[index].Position));
                    Assert.That(restored.Blocks[index].Rotation, Is.EqualTo(original.Blocks[index].Rotation));
                    Assert.That(restored.Blocks[index].Navigation, Is.EqualTo(original.Blocks[index].Navigation));
                }
                for (int index = 0; index < 4; index++)
                    CollectionAssert.AreEqual(content.Guards[index].waypoints, loaded.Guards[index].waypoints);
            }
            finally { Object.DestroyImmediate(content); Object.DestroyImmediate(loaded); }
        }

        [Test]
        public void DifficultyScalesIncidentsWithoutChangingRawMissionCompletionAlert()
        {
            AlertDirector director = new();
            director.SetIncidentMultiplier(.5f);
            director.Report(AlertIncidentType.Noise);
            Assert.That(director.Value, Is.EqualTo(6f));
            director.AddRaw(100f);
            Assert.That(director.IsRedAlert, Is.True);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => director.SetIncidentMultiplier(float.NaN));
        }
    }
}
