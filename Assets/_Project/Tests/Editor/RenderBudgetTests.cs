using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BlindProtocol.Tests
{
    // BP-10 guard: the PC render settings stay within the budget chosen for Intel UHD 770.
    // Raise a limit only together with a new frame-time measurement.
    public sealed class RenderBudgetTests
    {
        [Test]
        public void PipelineAssetStaysWithinTheIntegratedGraphicsBudget()
        {
            SerializedObject pipeline = Load("Assets/Settings/PC_RPAsset.asset");

            Assert.That(Property(pipeline, "m_RenderScale").floatValue, Is.LessThanOrEqualTo(1f));
            Assert.That(Property(pipeline, "m_MSAA").intValue, Is.LessThanOrEqualTo(1));
            Assert.That(Property(pipeline, "m_MainLightShadowmapResolution").intValue, Is.LessThanOrEqualTo(1024));
            Assert.That(Property(pipeline, "m_ShadowCascadeCount").intValue, Is.LessThanOrEqualTo(2));
            Assert.That(Property(pipeline, "m_ShadowDistance").floatValue, Is.LessThanOrEqualTo(30f));
            Assert.That(Property(pipeline, "m_AdditionalLightShadowsSupported").boolValue, Is.False);
            Assert.That(Property(pipeline, "m_AdditionalLightsPerObjectLimit").intValue, Is.LessThanOrEqualTo(4));
            Assert.That(Property(pipeline, "m_RequireOpaqueTexture").boolValue, Is.False);
        }

        [Test]
        public void AmbientOcclusionRunsAtHalfResolution()
        {
            Object feature = AssetDatabase.LoadAllAssetsAtPath("Assets/Settings/PC_Renderer.asset")
                .FirstOrDefault(asset => asset != null && asset.name == "ScreenSpaceAmbientOcclusion");
            if (feature == null) Assert.Pass("Ambient occlusion is not part of the renderer.");
            Assert.That(Property(new SerializedObject(feature), "m_Settings.Downsample").boolValue, Is.True);
        }

        private static SerializedObject Load(string path)
        {
            Object asset = AssetDatabase.LoadMainAssetAtPath(path);
            Assert.That(asset, Is.Not.Null, path);
            return new SerializedObject(asset);
        }

        private static SerializedProperty Property(SerializedObject owner, string name)
        {
            SerializedProperty property = owner.FindProperty(name);
            Assert.That(property, Is.Not.Null, name);
            return property;
        }
    }
}
