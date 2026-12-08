using BlindProtocol.Multiplayer;
using NUnit.Framework;

namespace BlindProtocol.Tests
{
    public sealed class NetworkAuthorityGuardsTests
    {
        [Test]
        public void CorrectionRevisionsApplyOnlyOnceAndHandleWrap()
        {
            Assert.That(PoseCorrectionProtocol.NeedsApply(1, 0), Is.True);
            Assert.That(PoseCorrectionProtocol.NeedsApply(1, 1), Is.False);
            Assert.That(PoseCorrectionProtocol.NeedsApply(0, 1), Is.False);
            uint wrapped = PoseCorrectionProtocol.Next(uint.MaxValue);
            Assert.That(wrapped, Is.Zero);
            Assert.That(PoseCorrectionProtocol.NeedsApply(wrapped, uint.MaxValue), Is.True);
        }

        [Test]
        public void FloodIsBoundedAndTokensRecoverWithTime()
        {
            CommandRateLimiter limit = new();
            for (int index=0;index<40;index++) Assert.That(limit.TryConsume(10), Is.True);
            Assert.That(limit.TryConsume(10), Is.False);
            Assert.That(limit.TryConsume(9), Is.False, "Moving a clock backwards must not create tokens.");
            Assert.That(limit.TryConsume(10.1), Is.True);
            Assert.That(limit.TryConsume(double.NaN), Is.False);
            Assert.That(new CommandRateLimiter().TryConsume(10), Is.True, "Separate senders must have independent limits.");
        }
    }
}
