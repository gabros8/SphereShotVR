using NUnit.Framework;

namespace SphereShotVR.Editor
{
    public sealed class BilliardsSoloMatchTests
    {
        [Test]
        public void ColorsCountOnceAndRemainPocketedAfterScratch()
        {
            var match = AfterBreak();
            Assert.That(match.RemainingColoredBalls, Is.EqualTo(14));
            Assert.That(match.BeginShot(), Is.True);
            Assert.That(match.BeginShot(), Is.False);
            Assert.That(match.Pocket(15), Is.True);
            Assert.That(match.Pocket(15), Is.False);
            Assert.That(match.Pocket(0), Is.True);
            Assert.That(match.Pocket(0), Is.False);
            Assert.That(match.EndShot(), Is.EqualTo(BilliardsShotResult.Continue));
            Assert.That(match.RemainingColoredBalls, Is.EqualTo(13));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LastColorAndBlackOnTheSameShotLoseInEitherOrder(bool blackFirst)
        {
            var match = AfterBreak();
            ClearColors(match, 15);
            Assert.That(match.BeginShot(), Is.True);
            match.Pocket(blackFirst ? 8 : 15);
            match.Pocket(blackFirst ? 15 : 8);
            Assert.That(match.EndShot(), Is.EqualTo(BilliardsShotResult.EarlyBlack));
            Assert.That(match.Phase, Is.EqualTo(BilliardsPhase.Defeat));
            Assert.That(match.EndShot(), Is.EqualTo(BilliardsShotResult.EarlyBlack));
        }

        [Test]
        public void EarlyBlackLosesWithColorsRemaining()
        {
            var match = AfterBreak();
            match.BeginShot();
            match.Pocket(8);
            Assert.That(match.EndShot(), Is.EqualTo(BilliardsShotResult.EarlyBlack));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BlackAfterClearingColorsWinsOnlyWithoutScratch(bool scratch)
        {
            var match = AfterBreak();
            ClearColors(match);
            Assert.That(match.Phase, Is.EqualTo(BilliardsPhase.BlackEligible));
            match.BeginShot();
            if (scratch)
                match.Pocket(0);
            match.Pocket(8);
            Assert.That(match.EndShot(), Is.EqualTo(scratch ? BilliardsShotResult.BlackWithScratch : BilliardsShotResult.Victory));
            Assert.That(match.BeginShot(), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BreakWithBlackOffersDecisionAndRestoresTheCorrectRackState(bool scratch)
        {
            var match = NewRack();
            match.BeginShot();
            Assert.That(match.IsBreakShot, Is.True);
            match.Pocket(6);
            match.Pocket(8);
            if (scratch)
                match.Pocket(0);
            Assert.That(match.EndShot(), Is.EqualTo(BilliardsShotResult.SpotBlackOrRerack));
            Assert.That(match.AwaitingChoice, Is.True);
            Assert.That(match.BeginShot(), Is.False);
            Assert.That(match.Scratch, Is.EqualTo(scratch));
            match.ContinueAfterBreak();
            Assert.That(match.RemainingColoredBalls, Is.EqualTo(13));
            match.BeginShot();
            Assert.That(match.IsBreakShot, Is.False);
            match.Rack();
            Assert.That(match.RemainingColoredBalls, Is.EqualTo(14));
            match.BeginShot();
            Assert.That(match.IsBreakShot, Is.True);
        }

        [Test]
        public void RerackingDirectlyFromTheDecisionRestoresAllColors()
        {
            var match = NewRack();
            match.BeginShot();
            match.Pocket(3);
            match.Pocket(8);
            match.EndShot();
            match.Rack();
            Assert.That(match.AwaitingChoice, Is.False);
            Assert.That(match.RemainingColoredBalls, Is.EqualTo(14));
            Assert.That(match.Phase, Is.EqualTo(BilliardsPhase.Break));
        }

        [Test]
        public void IllegalBreakCountsDistinctObjectBallsOnly()
        {
            var match = NewRack();
            match.BeginShot();
            foreach (int ball in new[] { 0, 1, 1, 8, 9 })
                match.TouchRail(ball);
            Assert.That(match.EndShot(), Is.EqualTo(BilliardsShotResult.AcceptOrRerack));
            match.ContinueAfterBreak();
            Assert.That(match.Phase, Is.EqualTo(BilliardsPhase.Playing));
        }

        [Test]
        public void BlackOffTableLosesOnlyOutsideOfBreak()
        {
            var match = NewRack();
            match.BeginShot();
            match.BlackLeavesTable();
            Assert.That(match.EndShot(), Is.EqualTo(BilliardsShotResult.AcceptOrRerack));
            match.ContinueAfterBreak();
            match.BeginShot();
            match.BlackLeavesTable();
            Assert.That(match.EndShot(), Is.EqualTo(BilliardsShotResult.BlackOffTable));
            Assert.That(match.RemainingColoredBalls, Is.EqualTo(14));
        }

        private static BilliardsSoloMatch NewRack()
        {
            var match = new BilliardsSoloMatch();
            match.Rack();
            return match;
        }

        private static BilliardsSoloMatch AfterBreak()
        {
            var match = NewRack();
            match.BeginShot();
            for (int i = 1; i <= 4; i++)
                match.TouchRail(i);
            Assert.That(match.EndShot(), Is.EqualTo(BilliardsShotResult.Continue));
            return match;
        }

        private static void ClearColors(BilliardsSoloMatch match, int except = -1)
        {
            match.BeginShot();
            for (int i = 1; i <= 15; i++)
                if (i != 8 && i != except)
                    match.Pocket(i);
            match.EndShot();
        }
    }
}
