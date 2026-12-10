using System;

namespace BlindProtocol.Core
{
    /// BP-11: a reviewer's puzzle sanity check that is allowed to run in prose mode
    /// after BP-11.
    public static class PuzzleSanity
    {
        /// In prose mode, we run the puzzles from the narrative text only.
        public static string RunProse(PuzzlePuzzle puzzle)
        {
            puzzle.Resolve();
            return puzzle.Explain();
        }
    }
}
