using NUnit.Framework;

namespace WayOut.Tests.EditMode
{
    /// <summary>
    /// Boundary tests for <see cref="EndScene.CalculateScore"/>: score = floor(200000 / max(seconds, 1) * combo), never below 0.
    /// </summary>
    /// <remarks>Story type: Logic. Location: Assets/Tests/EditMode/Editor/. Gate: BLOCKING.</remarks>
    [TestFixture]
    public class EndSceneTests
    {
        private const int ScoreBase = 200000;

        [Test]
        public void TypicalRun_ReturnsBaseDividedBySecondsTimesCombo()
        {
            int score = EndScene.CalculateScore(100f, 3);

            Assert.AreEqual(6000, score);
        }

        [Test]
        public void ComboOne_ReturnsBaseDividedBySeconds()
        {
            int score = EndScene.CalculateScore(100f, 1);

            Assert.AreEqual(2000, score);
        }

        [TestCase(0f)]
        [TestCase(-5f)]
        [TestCase(0.5f)]
        [TestCase(1f)]
        public void SecondsAtOrBelowOne_ClampsToOneSecond(float seconds)
        {
            int score = EndScene.CalculateScore(seconds, 1);

            Assert.AreEqual(ScoreBase, score);
        }

        [Test]
        public void NonIntegerResult_IsFloored()
        {
            int score = EndScene.CalculateScore(3f, 1);

            Assert.AreEqual(66666, score);
        }

        [Test]
        public void SecondsEqualToBase_ReturnsOne()
        {
            int score = EndScene.CalculateScore(ScoreBase, 1);

            Assert.AreEqual(1, score);
        }

        [Test]
        public void SecondsAboveDoubleBase_ReturnsZero()
        {
            int score = EndScene.CalculateScore(ScoreBase * 2f + 1f, 1);

            Assert.AreEqual(0, score);
        }

        [Test]
        public void InfiniteSeconds_ReturnsZero()
        {
            int score = EndScene.CalculateScore(float.PositiveInfinity, 1);

            Assert.AreEqual(0, score);
        }

        [Test]
        public void ZeroCombo_ReturnsZero()
        {
            int score = EndScene.CalculateScore(100f, 0);

            Assert.AreEqual(0, score);
        }

        [TestCase(-1)]
        [TestCase(-100)]
        public void NegativeCombo_ClampsToZero(int combo)
        {
            int score = EndScene.CalculateScore(100f, combo);

            Assert.AreEqual(0, score);
        }

        [Test]
        public void MaxReachableComboAtMinimumTime_DoesNotOverflow()
        {
            int score = EndScene.CalculateScore(1f, 100);

            Assert.AreEqual(ScoreBase * 100, score);
        }
    }
}
