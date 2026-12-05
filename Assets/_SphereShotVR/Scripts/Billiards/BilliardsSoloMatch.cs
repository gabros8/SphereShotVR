using System.Collections.Generic;

namespace SphereShotVR
{
    public enum BilliardsPhase { Setup, Break, Playing, BlackEligible, Victory, Defeat }
    public enum BilliardsShotResult { Continue, SpotBlackOrRerack, AcceptOrRerack, Victory, EarlyBlack, BlackWithScratch, BlackOffTable }

    public sealed class BilliardsSoloMatch
    {
        private readonly HashSet<int> colors = new();
        private readonly HashSet<int> rails = new();
        private bool shotOpen;
        private bool blackPocketed;
        private bool blackOffTable;
        private int colorsAtStart;

        public int RemainingColoredBalls => 14 - colors.Count;
        public BilliardsPhase Phase { get; private set; }
        public BilliardsShotResult Result { get; private set; }
        public bool IsBreakShot { get; private set; }
        public bool Scratch { get; private set; }
        public bool AwaitingChoice => Result is BilliardsShotResult.SpotBlackOrRerack or BilliardsShotResult.AcceptOrRerack;

        public void Rack()
        {
            colors.Clear();
            shotOpen = IsBreakShot = Scratch = false;
            Result = BilliardsShotResult.Continue;
            Phase = BilliardsPhase.Break;
        }

        public bool BeginShot()
        {
            if (shotOpen || AwaitingChoice || Phase is BilliardsPhase.Setup or BilliardsPhase.Victory or BilliardsPhase.Defeat)
                return false;

            IsBreakShot = Phase == BilliardsPhase.Break;
            colorsAtStart = RemainingColoredBalls;
            rails.Clear();
            blackPocketed = blackOffTable = Scratch = false;
            shotOpen = true;
            return true;
        }

        public bool Pocket(int number)
        {
            if (!shotOpen || number < 0 || number > 15)
                return false;
            if (number == 0)
            {
                if (Scratch)
                    return false;
                Scratch = true;
                return true;
            }
            if (number != 8)
                return colors.Add(number);
            if (blackPocketed || blackOffTable)
                return false;
            blackPocketed = true;
            return true;
        }

        public void TouchRail(int number)
        {
            if (shotOpen && IsBreakShot && number >= 1 && number <= 15)
                rails.Add(number);
        }

        public void BlackLeavesTable()
        {
            if (shotOpen && !blackPocketed)
                blackOffTable = true;
        }

        public BilliardsShotResult EndShot()
        {
            if (!shotOpen)
                return Result;

            shotOpen = false;
            if (IsBreakShot)
            {
                Result = blackPocketed ? BilliardsShotResult.SpotBlackOrRerack
                    : colorsAtStart == RemainingColoredBalls && rails.Count < 4 ? BilliardsShotResult.AcceptOrRerack
                    : BilliardsShotResult.Continue;
            }
            else if (blackOffTable)
                Result = BilliardsShotResult.BlackOffTable;
            else if (blackPocketed)
                Result = Scratch ? BilliardsShotResult.BlackWithScratch
                    : colorsAtStart > 0 ? BilliardsShotResult.EarlyBlack : BilliardsShotResult.Victory;

            Phase = Result switch
            {
                BilliardsShotResult.Victory => BilliardsPhase.Victory,
                BilliardsShotResult.EarlyBlack or BilliardsShotResult.BlackWithScratch or BilliardsShotResult.BlackOffTable => BilliardsPhase.Defeat,
                _ => AwaitingChoice ? BilliardsPhase.Break
                    : RemainingColoredBalls == 0 ? BilliardsPhase.BlackEligible : BilliardsPhase.Playing
            };
            return Result;
        }

        public void ContinueAfterBreak()
        {
            if (!AwaitingChoice)
                return;
            Result = BilliardsShotResult.Continue;
            Phase = RemainingColoredBalls == 0 ? BilliardsPhase.BlackEligible : BilliardsPhase.Playing;
        }
    }
}
