using NUnit.Framework;
using Vessels.Networking;

namespace Vessels.Tests.EditMode
{
    public class CrewRosterTests
    {
        [Test]
        public void FillsTheFirstShipBeforeTheNext()
        {
            var roster = new CrewRoster(new[] { 2, 2 });

            roster.TryAssign(10, out var first);
            roster.TryAssign(11, out var second);
            roster.TryAssign(12, out var third);

            Assert.AreEqual(new CrewBerth(0, 0), first);
            Assert.AreEqual(new CrewBerth(0, 1), second);
            Assert.AreEqual(new CrewBerth(1, 0), third);
            Assert.AreEqual(1, roster.FreeCount);
        }

        [Test]
        public void RefusesPlayersWhenEveryBerthIsTaken()
        {
            var roster = new CrewRoster(new[] { 1 });

            Assert.IsTrue(roster.TryAssign(1, out _));
            Assert.IsFalse(roster.TryAssign(2, out _));
            Assert.AreEqual(0, roster.FreeCount);
        }

        [Test]
        public void GivesAPlayerTheBerthItAlreadyHolds()
        {
            var roster = new CrewRoster(new[] { 2 });

            roster.TryAssign(5, out var first);
            roster.TryAssign(5, out var again);

            Assert.AreEqual(first, again);
            Assert.AreEqual(1, roster.FreeCount);
        }

        [Test]
        public void ReleasedBerthGoesToTheNextPlayer()
        {
            var roster = new CrewRoster(new[] { 2 });
            roster.TryAssign(1, out var leaving);
            roster.TryAssign(2, out _);

            roster.Release(1);
            roster.TryAssign(3, out var joining);

            Assert.AreEqual(leaving, joining);
        }
    }
}
