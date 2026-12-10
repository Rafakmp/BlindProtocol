using BlindProtocol.Core;
using NUnit.Framework;

namespace BlindProtocol.Tests
{
    public sealed class HackingPuzzleStateTests
    {
        [Test]
        public void SolvingTheShownCodeInOrderSucceeds()
        {
            HackingPuzzleState puzzle = Started("pc-a");
            Assert.That(puzzle.Code.Count, Is.EqualTo(HackingPuzzleState.Length));
            PuzzleSymbol[] code = Copy(puzzle);

            Assert.That(puzzle.Submit(code[0]), Is.EqualTo(PuzzleResult.Progressed));
            Assert.That(puzzle.Submit(code[1]), Is.EqualTo(PuzzleResult.Progressed));
            Assert.That(puzzle.Submit(code[2]), Is.EqualTo(PuzzleResult.Solved));
            Assert.That(puzzle.Active, Is.False);
            Assert.That(puzzle.Submit(code[0]), Is.EqualTo(PuzzleResult.Rejected), "A solved lock cannot be solved twice.");
        }

        [Test]
        public void WrongSymbolResetsEntryAndTheThirdMistakeFails()
        {
            HackingPuzzleState puzzle = Started("pc-a");
            PuzzleSymbol[] code = Copy(puzzle);
            puzzle.Submit(code[0]);

            Assert.That(puzzle.Submit(Other(code[1])), Is.EqualTo(PuzzleResult.Wrong));
            Assert.That(puzzle.Step, Is.Zero);
            Assert.That(puzzle.Submit(Other(code[0])), Is.EqualTo(PuzzleResult.Wrong));
            Assert.That(puzzle.Submit(Other(code[0])), Is.EqualTo(PuzzleResult.Failed));
            Assert.That(puzzle.Active, Is.False);
        }

        [Test]
        public void TimeoutReportsExactlyOnceAndStaysWithinTheEightToTenSecondBudget()
        {
            Assert.That(HackingPuzzleState.DurationSeconds, Is.InRange(8f, 10f));
            HackingPuzzleState puzzle = Started("pc-a");

            Assert.That(puzzle.Tick(HackingPuzzleState.DurationSeconds - .1f), Is.False);
            Assert.That(puzzle.Tick(-100f), Is.False);
            Assert.That(puzzle.Tick(float.NaN), Is.False);
            Assert.That(puzzle.Tick(.2f), Is.True);
            Assert.That(puzzle.Tick(.2f), Is.False);
            Assert.That(puzzle.Active, Is.False);
        }

        [Test]
        public void OnlyOneLockIsOpenAndCancelFreesIt()
        {
            HackingPuzzleState puzzle = Started("pc-a");
            Assert.That(puzzle.Begin("pc-b", 2), Is.False);
            Assert.That(puzzle.TargetId, Is.EqualTo("pc-a"));

            puzzle.Cancel();
            Assert.That(puzzle.Active, Is.False);
            Assert.That(puzzle.Begin("pc-b", 2), Is.True);
        }

        [Test]
        public void FailureCountsAreTrackedPerTerminalAndCleared()
        {
            HackingPuzzleState puzzle = new();
            Assert.That(puzzle.RegisterFailure("pc-a"), Is.EqualTo(1));
            Assert.That(puzzle.RegisterFailure("pc-a"), Is.EqualTo(2));
            Assert.That(puzzle.RegisterFailure("pc-b"), Is.EqualTo(1));
            puzzle.ClearFailures("pc-a");
            Assert.That(puzzle.RegisterFailure("pc-a"), Is.EqualTo(1));
            puzzle.Reset();
            Assert.That(puzzle.RegisterFailure("pc-b"), Is.EqualTo(1));
        }

        [Test]
        public void AFailedRequestMovesBehindTheOtherPendingRequests()
        {
            HackingQueueState queue = new(new[] { "pc-a", "pc-b" });
            queue.Request("pc-a", "agent-1");
            queue.Request("pc-b", "agent-2");

            Assert.That(queue.MoveToBack("pc-a"), Is.True);
            Assert.That(queue.Pending[0].ComputerId, Is.EqualTo("pc-b"));
            Assert.That(queue.Pending[1].ComputerId, Is.EqualTo("pc-a"));
            Assert.That(queue.Pending[1].AgentId, Is.EqualTo("agent-1"));
            Assert.That(queue.MoveToBack("unknown"), Is.False);
        }

        private static HackingPuzzleState Started(string target)
        {
            HackingPuzzleState puzzle = new();
            Assert.That(puzzle.Begin(target, 1234), Is.True);
            return puzzle;
        }

        private static PuzzleSymbol[] Copy(HackingPuzzleState puzzle) => new[] { puzzle.Code[0], puzzle.Code[1], puzzle.Code[2] };

        private static PuzzleSymbol Other(PuzzleSymbol symbol) => (PuzzleSymbol)(((int)symbol + 1) % HackingPuzzleState.SymbolCount);
    }
}
