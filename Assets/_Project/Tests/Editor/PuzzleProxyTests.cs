using NUnit.Framework;

namespace BlindProtocol.Tests
{
    public sealed class PuzzleProxyTests
    {
        [Test]
        public void ProsePuzzleResolves()
        {
            PuzzlePuzzle puzzle = new PuzzlePuzzle();
            PuzzleSanity.RunProse(puzzle);
            Assert.That(puzzle.Resolve());
        }
    }
}
