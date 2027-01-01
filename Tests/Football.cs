using System.Collections.Generic;
using System.Linq;
using WobblyScript.Core;
using WobblyScript.GateTests;

namespace ScriptPacks.Tests
{
    // Football. Around the host, who stands at (110, 0, 100) and looks along x: Red's goal is at x = 92, Blue's at x = 128.
    internal static partial class Program
    {
        private static Scene Kickoff(int players, List<MapThing> map = null)
        {
            var s = new Scene("football", players, map);
            s.Start();
            s.Seconds(2);
            Expect.That(s.Running, "football didn't start" + s.Said());
            return s;
        }

        private static TestHost.TestObject Ball(Scene s) => s.Alive("football_large").Single();

        private static void Kick(Scene s, float x, float y, float z)
        {
            var ball = Ball(s);
            (ball.X, ball.Y, ball.Z) = (x, y, z);
        }

        // The ball goes into a goal around the host, and the game gets to the next kick-off.
        private static void Score(Scene s, string team)
        {
            Kick(s, team == "Red" ? 128 : 92, 0.5f, 100);
            s.Seconds(5);
        }

        /// <summary>The body colour of color.red or color.blue.</summary>
        private static Rgb Colour(string name)
        {
            int rgb = name == "red" ? 0xe53935 : 0x1e88e5;
            return new Rgb((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);
        }

        /// <summary>The host read why the mode didn't start.</summary>
        private static void Refused(Scene s, string why) =>
            Expect.That(s.Host.Feeds.Any(f => f.Contains(why)), "no \"" + why + "\": " + string.Join(" / ", s.Host.Feeds));

        private static string Status(Scene s, uint id) => s.Host.Statuses.LastOrDefault(x => x.Id == id).Text;

        private static int Count(Scene s, string text) => s.Host.Banners.Count(b => b.Text.Contains(text));

        private static bool Told(Scene s, uint id, string text) => s.Host.Banners.Any(b => b.Target == id && b.Text.Contains(text));

        private static int Board(Scene s, string color)
        {
            var key = s.Alive("number_board_" + color).Single().Key;
            return s.Host.Numbers.Last(n => n.Key == key).Number;
        }

        private static bool AtDrop(TestHost.TestObject ball) => ball.X == 110 && ball.Y == 5 && ball.Z == 100;

        private static MapThing Marker(string kind, string name, double x, double z, double yaw = 0, double w = 0, double h = 0,
            double d = 0) => new MapThing { Kind = kind, Name = name, X = x, Z = z, Yaw = yaw, W = w, H = h, D = d };

        // A pitch built with markers, along z.
        private static List<MapThing> Pitch(MapThing ball = null) => new List<MapThing>
        {
            ball ?? Marker("marker_start", "Match ball", 0, 0),
            Marker("marker_box", "Red goal", 0, -18, 0, 7, 20, 3),
            Marker("marker_box", "Blue goal", 0, 18, 180, 7, 20, 3),
            Marker("marker_box", "Field", 0, 0, 0, 26, 15, 44),
            Marker("marker_start", "Red start", 0, -9),
            Marker("marker_start", "Blue start", 0, 9, 180),
        };

        [Case]
        private static void FB1()
        {
            var s = Kickoff(3);
            Kick(s, 128, 0.5f, 100);
            s.Seconds(1);
            s.Host.BlockMoves = true;
            s.Seconds(30);
            Expect.That(s.Running, "the game ended" + s.Said());
            int told = Count(s, "Clear the middle");
            Expect.That(told >= 2 && told <= 4, "told " + told + " times in 27 s");
            s.Host.BlockMoves = false;
            s.Seconds(1);
            Expect.That(AtDrop(Ball(s)), "the ball isn't back");
            s.NoErrors();

            s.Host.BlockMoves = true;
            Score(s, "Blue");
            s.Leave(3);
            s.Seconds(1);
            Expect.That(s.Running, "ended with two players");
            s.Leave(2);
            s.Seconds(1);
            Expect.That(!s.Running, "still running with one player");
            s.NothingLeft();
        }

        [Case]
        private static void FB2()
        {
            var s = Kickoff(5);                       // Red 1, 3, 5, Blue 2, 4
            s.Leave(2);
            s.Leave(4);
            s.Seconds(1);
            s.Host.Banners.Clear();
            Score(s, "Red");
            var moved = new uint[] { 1, 3, 5 }.Where(id => Told(s, id, "You are Blue!")).ToList();
            Expect.Equal(1, moved.Count, "moved to Blue" + s.Said());
            Expect.Equal(Colour("blue"), s.Host.Bodies[moved[0]].Now, "colour");

            s.Host.Teleports.Clear();
            s.Join(6, loading: true);
            s.Seconds(10);
            Expect.That(!Told(s, 6, "You are") && s.Host.Teleports.All(t => t.Id != 6), "counted while loading");
            Expect.Equal(new Rgb(1, 1, 1), s.Host.Bodies[6].Now, "in a team while loading");
            s.Appear(6);
            s.Seconds(1);
            Expect.That(Told(s, 6, "You are Blue!"), "the joiner isn't in the smaller team" + s.Said());
            var to = s.Host.Teleports.Single(t => t.Id == 6);
            Expect.That(to.X > 110, "the joiner isn't at Blue's start: " + to.X);
            s.Join(7, loading: true);              // leaves while loading
            s.Seconds(1);
            s.Leave(7);
            s.Seconds(6);
            Expect.That(!Told(s, 7, "You are"), "told somebody who never appeared");
            s.NoErrors();
        }

        [Case]
        private static void FB2b()
        {
            // Pushed away before the first kick-off, as by the line-up: back to the middle.
            var s = new Scene("football", 2, null);
            s.Start();
            s.Seconds(0.5);
            Kick(s, 113, 0.5f, 100);
            s.Seconds(1.5);
            Expect.That(AtDrop(Ball(s)), "the first ball isn't above the middle");
            s.NoErrors();
        }

        [Case]
        private static void FB3()
        {
            var s = Kickoff(4);
            for (int i = 0; i < 5; i++) Score(s, "Red");
            s.Seconds(8);
            s.Heard("Red won!");
            Expect.Equal(2, s.Alive("foam_half_oblong").Count, "blocks");
            Expect.That(s.Rig.S.Anchors.Holds(2) && s.Rig.S.Anchors.Holds(4), "the losers don't stand beside");
            Expect.Equal(5, Board(s, "red"), "red board");
            s.Until(() => !s.Running, 40, "the end");
            s.NothingLeft();
            s.NoErrors();

            // A car is in the way of the blocks: the winner is still named, and the game ends.
            s = Kickoff(2);
            for (int i = 0; i < 4; i++) Score(s, "Red");
            for (int i = 0; i < 10; i++) s.Host.SpawnAnswers.Enqueue("blocked");
            s.Host.Banners.Clear();
            Score(s, "Red");
            s.Until(() => !s.Running, 40, "the end");
            s.Heard("Red won!");
            s.NothingLeft();
        }

        [Case]
        private static void FB4()
        {
            var s = Kickoff(2, Pitch());
            var ball = Ball(s);
            s.Host.ObjectMoves.Clear();
            Kick(s, 20, 0.5f, 0);                      // outside
            s.Seconds(0.5);
            Kick(s, 0, 0.5f, 0);
            s.Seconds(2);
            Expect.Equal(0, s.Host.ObjectMoves.Count, "put back after half a second outside");
            Kick(s, 20, 0.5f, 0);
            s.Seconds(1.5);
            Expect.That(ball.X == 0 && ball.Y == 5 && ball.Z == 0, "not put back");

            Kick(s, 0, 17, 18);                        // in Blue's goal, above the field
            s.Seconds(1);
            s.Heard("Goal for Red!");
            s.NoErrors();
        }

        [Case]
        private static void FB5()
        {
            var s = new Scene("football", 2, new List<MapThing> { Marker("marker_box", "Red goal", 0, -18, 0, 7, 6, 3) });
            for (int i = 0; i < 7; i++)
            {
                s.Host.Time += 10;
                s.Start();
                s.Seconds(1);
                Expect.That(!s.Running, "started");
            }
            Refused(s, "Football needs these markers too: Blue goal, Blue start, Field, Match ball, Red start");
            Expect.Equal(0, s.Host.Objects.Count, "spawned");
            Expect.Equal(PackState.Running, s.Pack.Info.State, "pack");

            s = new Scene("football", 1, null);
            s.Start();
            s.Seconds(1);
            Refused(s, "Football needs two players");
            Expect.That(!s.Running && s.Host.Objects.Count == 0, "started alone");

            s = new Scene("football", 2, null);
            s.Host.Place(1, 0, 0, 0, false);
            s.Start();
            s.Seconds(1);
            Refused(s, "wait until you're back on your feet");
        }

        [Case]
        private static void FB6()
        {
            foreach (var map in new[] { null, new List<MapThing>() })
            {
                var s = Kickoff(2, map);
                Expect.Equal(8, s.Alive("flag").Count, "flags");
                Score(s, "Red");
                Expect.Equal("1 0", Board(s, "red") + " " + Board(s, "blue"), "score");
                Score(s, "Blue");
                Expect.Equal("1 1", Board(s, "red") + " " + Board(s, "blue"), "score");
                for (int i = 0; i < 4; i++) Score(s, "Blue");
                s.Seconds(8);
                s.Heard("Blue won!");
                var block = s.Alive("foam_half_oblong").Single();
                Expect.That(System.Math.Abs(block.X - 110) < 5 && System.Math.Abs(block.Z - 100) < 5, "podium: " + block.X + " " + block.Z);
            }
        }

        [Case]
        private static void FB7()
        {
            var s = Kickoff(2);
            Expect.That(Told(s, 1, "Alice: You are Red! Kick the ball into the goal with the blue board"), "1" + s.Said());
            Expect.That(Told(s, 2, "You are Blue! Kick the ball into the goal with the red board"), "2" + s.Said());
            Expect.Equal("Red 0 : 0 Blue. 5 goals win", Status(s, 2), "status");
            Score(s, "Red");
            Expect.Equal("Red 1 : 0 Blue. 5 goals win", Status(s, 1), "status");
            s.End();
            s.NothingLeft();
        }

        [Case]
        private static void FB8()
        {
            var own = new MapThing { Kind = "football", Name = "Match ball", Loose = true };
            var s = Kickoff(2, Pitch(own));
            Expect.Equal(1, own.MovedBack, "moved back at the start");
            own.X = 20;
            s.Seconds(2);
            Expect.Equal(2, own.MovedBack, "moved back when out");
            (own.Y, own.Z) = (0.5, 18);
            s.Seconds(6);
            s.Heard("Goal for Red!");
            Expect.Equal(3, own.MovedBack, "moved back after the goal");
            Expect.Equal(0, s.Alive("football_large").Count + s.Host.Removes.Count, "balls spawned or things removed");
            s.NoErrors();
        }

        [Case]
        private static void FB9()
        {
            var s = Kickoff(2);
            var old = Ball(s);
            s.Host.ObjectMoves.Clear();
            s.Host.HoldSpawns = true;
            s.Host.Lose(old.Key);
            s.Seconds(8);
            Expect.Equal(0, s.Host.ObjectMoves.Count, "moved while gone");
            Expect.Equal(0, Count(s, "Clear the middle") + Count(s, "Goal for"), "banners while gone");
            s.Host.HoldSpawns = false;
            s.Host.AnswerSpawns();
            s.Until(() => s.Alive("football_large").Count == 1 && !Ball(s).Pending, 60, "a new ball");
            s.Seconds(2);
            Score(s, "Red");
            s.Heard("Goal for Red!");
            s.NoErrors();
        }

        // The host ends the game during the wait after a goal, and during the podium, where a player leaves first.
        [Case]
        private static void FB10()
        {
            var s = Kickoff(2);
            Kick(s, 128, 0.5f, 100);
            s.Seconds(1);
            s.End();
            s.NothingLeft();
            s.NoErrors();

            s = Kickoff(2);
            for (int i = 0; i < 5; i++) Score(s, "Red");
            s.Seconds(5);
            Expect.That(s.Alive("foam_half_oblong").Count == 1, "no podium yet" + s.Said());
            s.Leave(2);
            s.Seconds(1);
            s.End();
            s.NothingLeft();
            s.NoErrors();
        }

        // A placed ball that still lies in a goal, from the game before: no goal.
        [Case]
        private static void FB11()
        {
            var own = new MapThing { Kind = "football", Name = "Match ball", Loose = true };
            var map = Pitch(own);
            var s = new Scene("football", 2, map);
            (own.Y, own.Z) = (2, 18);
            s.Start();
            s.Seconds(3);
            Expect.Equal(0, Count(s, "Goal for"), "goals" + s.Said());
            Expect.Equal(0.0, own.Z, "the ball isn't in the middle");
            s.NoErrors();
        }

        // Nobody scores, or somebody keeps the ball: after two minutes it goes back to the middle.
        [Case]
        private static void FB12()
        {
            var s = Kickoff(2);
            Kick(s, 120, 2, 112);
            s.Seconds(110);
            Expect.That(!AtDrop(Ball(s)), "back too soon");
            s.Seconds(15);
            Expect.That(AtDrop(Ball(s)), "not back" + s.Said());
            Expect.Equal(1, Count(s, "No goal for 2 minutes"), "told");
            Kick(s, 120, 2, 112);
            s.Seconds(20);
            Expect.That(!AtDrop(Ball(s)), "the 2 minutes didn't start again");
            s.NoErrors();
        }

        // Somebody who died comes back at a bus stop: to their team's start, but not away from the podium.
        [Case]
        private static void FB13()
        {
            var s = Kickoff(2);
            s.Put(2, 500, 1, 500);
            s.Host.BodyIds[2] = 52;
            s.Seconds(1);
            Expect.That(s.Host.PlayerById(2).Value.X < 130, "not brought back");
            for (int i = 0; i < 5; i++) Score(s, "Red");
            s.Seconds(8);
            s.Host.Teleports.Clear();
            s.Host.BodyIds[2] = 53;
            s.Seconds(3);
            Expect.That(s.Host.Teleports.Where(t => t.Id == 2).All(t => t.X > 105 && t.X < 115), "taken off the podium");
        }

        // The middle of the real ball is 1.96 m above the ground: lying, bouncing and at the back of each goal it counts.
        [Case]
        private static void FB14()
        {
            foreach (var at in new[] { (0f, 1.96f), (0f, 4.9f), (4.5f, 1.96f) })
            {
                var s = Kickoff(2, MapStandIn.Load("football.wobblymap"));
                Kick(s, 623, 13.5872f + at.Item2, -1188 - at.Item1);
                s.Seconds(6);
                Expect.Equal(1, Count(s, "Goal for Blue!"), "Red goal at " + at + s.Said());
                Kick(s, 623, 13.5872f + at.Item2, -1156 + at.Item1);
                s.Seconds(6);
                Expect.Equal(1, Count(s, "Goal for Red!"), "Blue goal at " + at + s.Said());
            }
            foreach (float y in new[] { 1.96f, 7.5f })
            {
                var s = Kickoff(2);
                Kick(s, 128, y, 100);
                s.Seconds(5);
                Expect.Equal(1, Count(s, "Goal for Red!"), "around the host, at " + y);
                s.Seconds(2);
                Kick(s, 92, y, 100);
                s.Seconds(5);
                Expect.Equal(1, Count(s, "Goal for Blue!"), "around the host, the other goal at " + y);
            }
        }

        // The same banner again within 10 seconds is refused without a key.
        [Case]
        private static void FB15()
        {
            var s = Kickoff(2);
            Score(s, "Red");
            Score(s, "Red");
            Expect.Equal(2, Count(s, "Goal for Red!"), "two goals within 10 seconds" + s.Said());
            Expect.Equal(2, Board(s, "red"), "Red's goals");
            Score(s, "Blue");
            Score(s, "Red");
            Expect.Equal(1, Count(s, "Goal for Blue!"), "the other team's goal" + s.Said());
            Expect.Equal(3, Count(s, "Goal for Red!"), "and Red's after it" + s.Said());
            s.NoErrors();
        }
    }
}
