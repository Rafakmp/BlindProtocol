using BlindProtocol.Player;
using NUnit.Framework;
using UnityEngine;

namespace BlindProtocol.Tests
{
    public sealed class GameplayInputTests
    {
        private const string PreferencesKey = "bp.settings.bindings.v1";
        private bool existed;
        private string saved;

        [SetUp]
        public void Prepare()
        {
            existed = PlayerPrefs.HasKey(PreferencesKey);
            saved = PlayerPrefs.GetString(PreferencesKey);
            GameplayInput.ResetBindings();
        }

        [TearDown]
        public void Restore()
        {
            GameplayInput.ResetBindings();
            if (existed) PlayerPrefs.SetString(PreferencesKey, saved); else PlayerPrefs.DeleteKey(PreferencesKey);
            PlayerPrefs.Save();
        }

        [TestCase("<Keyboard>/tab")]
        [TestCase("<Keyboard>/escape")]
        [TestCase("<Keyboard>/f1")]
        [TestCase("<Keyboard>/f8")]
        [TestCase("<Keyboard>/f9")]
        [TestCase("<Keyboard>/f10")]
        [TestCase("<Mouse>/leftButton")]
        [TestCase("<Keyboard>/unknownKey")]
        public void InvalidAndRecoveryKeysLeaveBindingUnchanged(string path)
        {
            string original = GameplayInput.Label(GameplayControl.Interact);
            Assert.That(GameplayInput.TryRebind(GameplayControl.Interact, path), Is.False);
            Assert.That(GameplayInput.Label(GameplayControl.Interact), Is.EqualTo(original));
        }

        [Test]
        public void DuplicateCannotStealMovementKey()
        {
            Assert.That(GameplayInput.TryRebind(GameplayControl.Interact, "<Keyboard>/w"), Is.False);
            Assert.That(GameplayInput.LastBindingMessage, Does.Contain("Forward"));
        }

        [Test]
        public void FreeKeyPersistsAndResetRestoresDefault()
        {
            string original = GameplayInput.Label(GameplayControl.Interact);
            Assert.That(GameplayInput.TryRebind(GameplayControl.Interact, "<Keyboard>/r"), Is.True);
            Assert.That(PlayerPrefs.GetString(PreferencesKey), Does.Contain("<Keyboard>/r"));
            Assert.That(GameplayInput.Label(GameplayControl.Interact), Is.Not.EqualTo(original));
            GameplayInput.ResetRuntime();
            Assert.That(GameplayInput.Label(GameplayControl.Interact), Is.Not.EqualTo(original), "Override must survive action-map reconstruction.");
            GameplayInput.ResetBindings();
            Assert.That(GameplayInput.Label(GameplayControl.Interact), Is.EqualTo(original));
        }

        [Test]
        public void ReassignedKeysReloadAsOneValidatedSet()
        {
            Assert.That(GameplayInput.TryRebind(GameplayControl.Forward, "<Keyboard>/r"), Is.True);
            Assert.That(GameplayInput.TryRebind(GameplayControl.Backward, "<Keyboard>/w"), Is.True);
            Assert.That(GameplayInput.TryRebind(GameplayControl.Forward, "<Keyboard>/s"), Is.True);
            string forward = GameplayInput.Label(GameplayControl.Forward);
            string backward = GameplayInput.Label(GameplayControl.Backward);
            GameplayInput.ResetRuntime();
            Assert.That(GameplayInput.Label(GameplayControl.Forward), Is.EqualTo(forward));
            Assert.That(GameplayInput.Label(GameplayControl.Backward), Is.EqualTo(backward));
        }
    }
}
