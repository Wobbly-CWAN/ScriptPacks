using System.Collections.Generic;
using System.Linq;
using WobblyScript.GateTests;
using WobblyScript.Core;

namespace ScriptPacks.Tests
{
    internal static partial class Program
    {
        // A town of markers, so that the tests know where the places are.
        private static readonly Dictionary<string, MapThing> Places = new Dictionary<string, MapThing>
        {
            ["yellow"] = new MapThing { Kind = "marker_start", Name = "Parcel start", X = 0 },
            ["red"] = new MapThing { Kind = "marker_start", Name = "Burger counter", X = 20 },
            ["blue"] = new MapThing { Kind = "marker_start", Name = "Police desk", X = 40 },
            ["green"] = new MapThing { Kind = "marker_start", Name = "Parcel spot", X = 60 },
        };

        private static Scene Town(int players = 2, List<MapThing> map = null)
        {
            var s = new Scene("roleplaying", players, map ?? Places.Values.ToList());
            s.Start();
            s.Seconds(2);
            Expect.That(s.Running, "the town isn't running" + s.Said());
            return s;
        }

        // Where a place is on Places, or on the test map, which has markers of the same names.
        private static (float X, float Y, float Z) Spot(string color, List<MapThing> map = null)
        {
            var place = map?.Single(t => t.Name == Places[color].Name) ?? Places[color];
            return ((float)place.X, (float)place.Y, (float)place.Z);
        }

        private static void Walk(Scene s, uint id, (float X, float Y, float Z) to)
        {
            s.Put(id, to.X, to.Y + 1, to.Z);
            s.Seconds(6);       // a script's banners come a few seconds apart
        }

        private static void Away(Scene s, uint id) => Walk(s, id, (300 + 10 * id, 0, 300));

        private static void Move(TestHost.TestObject o, float x, float y, float z) => (o.X, o.Y, o.Z) = (x, y, z);

        // A box at the spot: carried there and let go, or just lying there.
        private static void Deliver(Scene s, uint? carrier)
        {
            var box = s.Alive("science_box")[0];
            var spot = Spot("green");
            box.HeldBy = carrier;
            s.Seconds(1);
            Move(box, spot.X, spot.Y + 0.5f, spot.Z);
            s.Seconds(1);
            box.HeldBy = null;
            s.Seconds(6);
            Expect.That(!box.Alive, "the box wasn't taken" + s.Said());
        }

        private static int Coins(Scene s, uint id) => (int)s.Rig.Eval(s.Pack,
            "return players.find('" + (id == 1 ? "Alice" : "P" + id) + "').data:get('coins', 0)").Number;

        private static bool Police(Scene s, uint id) => !s.Host.Bodies[id].Now.Equals(s.Host.Bodies[id].Default);

        [Case]
        private static void RP1()
        {
            var s = Town();
            Deliver(s, null);
            Expect.Equal(3, s.Alive("science_box").Count, "a new box for the one nobody carried");
            Expect.Equal(0, Coins(s, 1), "no coins");
            Expect.Equal(0, Coins(s, 2), "no coins");
            Deliver(s, 2);
            Expect.Equal(10, Coins(s, 2), "the carrier's coins");
            Expect.Equal(0, Coins(s, 1), "nobody else's");
            s.Heard("Box delivered!");
            s.NoErrors();
        }

        [Case]
        private static void RP2()
        {
            var s = Town();
            var boxes = s.Alive("science_box");
            var lost = boxes[0];
            var resting = boxes[1];
            Move(lost, lost.X + 400, lost.Y, lost.Z);
            s.Seconds(110);
            Expect.That(lost.Alive, "taken back too soon");
            s.Seconds(20);
            Expect.That(!lost.Alive, "the lost box isn't back");
            Expect.Equal(3, s.Alive("science_box").Count, "boxes");
            s.Seconds(1800);
            Expect.That(resting.Alive, "a box at the start was replaced");
            s.NoErrors();
        }

        [Case]
        private static void RP3()
        {
            var s = Town();
            s.Seconds(8);           // past the instructions
            var counter = Spot("red");
            Walk(s, 2, counter);
            s.Heard("A burger costs 5 coins. Carry a box to earn some");
            Expect.Equal(0, s.Alive("burger").Count, "a burger for nothing");
            Deliver(s, 2);

            Away(s, 2);
            s.Seconds(10);
            s.Host.SpawnAnswers.Enqueue("blocked");
            Walk(s, 2, counter);
            Expect.Equal(10, Coins(s, 2), "coins back once after a blocked burger");
            s.Heard("There's no room for the burger. You have your coins back");
            Expect.That(!s.Host.Banners.Any(b => b.Text == "Enjoy your burger!"), "enjoy what?");

            Away(s, 2);
            s.Seconds(10);
            s.Host.Available = false;
            Walk(s, 2, counter);
            Expect.Equal(10, Coins(s, 2), "coins back once after a refused burger");
            s.Host.Available = true;

            Away(s, 2);
            Walk(s, 2, counter);
            Expect.Equal(5, Coins(s, 2), "paid");
            Expect.Equal(1, s.Alive("burger").Count, "burgers");
            s.Heard("Enjoy your burger!");
        }

        [Case]
        private static void RP4()
        {
            var s = Town();
            var desk = Spot("blue");
            Walk(s, 2, desk);
            Expect.That(Police(s, 2), "not blue");
            s.Seconds(61);
            Expect.Equal(1, Coins(s, 2), "a minute's pay");
            Away(s, 2);
            Walk(s, 2, desk);
            s.Heard("You left the police");
            s.Seconds(6);
            Expect.That(!Police(s, 2), "still blue");
            s.Seconds(120);
            Expect.Equal(1, Coins(s, 2), "paid after leaving");
            s.NoErrors();
        }

        // Coins and the police role are saved; the colour and the instruction are there again for old and new players.
        [Case]
        private static void RP5()
        {
            var s = Town();
            Deliver(s, 2);
            Walk(s, 2, Spot("blue"));
            s.End();
            Expect.That(!Police(s, 2), "blue after the end");
            s.NothingLeft();
            Away(s, 2);
            s.Host.Banners.Clear();
            s.Start();
            s.Seconds(2);
            Expect.That(Police(s, 2), "not blue again");
            Expect.That(s.Host.Banners.Any(b => b.Target == 2 && b.Text.StartsWith("Carry a box")), "the instruction waits at the start");
            Expect.Equal(10, Coins(s, 2), "saved coins");
            s.Host.Banners.Clear();
            s.Join(3);
            s.Seconds(1);
            Expect.That(s.Host.Banners.Any(b => b.Target == 3 && b.Text.StartsWith("Carry a box")), "no instruction" + s.Said());
            s.Seconds(11);
            Expect.Equal(0, Coins(s, 3), "a late joiner's coins");
            Expect.That(s.Host.Banners.Any(b => b.Target == 3 && b.Text.StartsWith("Red board")), "no second banner" + s.Said());
            s.Leave(3);
            s.Seconds(61);
            s.NoErrors();
        }

        [Case]
        private static void RP6()
        {
            // Map Overlay with nothing placed: all four places, around the host.
            var s = Town(2, new List<MapThing>());       // nothing placed: around the host
            foreach (var color in new[] { "yellow", "red", "green", "blue" })
                Expect.Equal(1, s.Alive("number_board_" + color).Count, color);
            s.NoErrors();

            var map = new List<MapThing>
            {
                new MapThing { Kind = "marker_box", Name = "Cell lock", W = 2, H = 3, D = 2 },
            };
            s = new Scene("roleplaying", 2, map);
            s.Start();
            s.Seconds(2);
            Expect.That(!s.Running, "runs with half a cell");
            Expect.That(s.Host.Logs.Any(l => l.Contains("a cell needs both: Cell lock, a box or round marker, and Cell door")), "no reason");
            Expect.Equal(0, s.Host.Objects.Values.Count(o => o.Alive), "things spawned");
        }

        // The cell of the test map: open without police, then only while an officer stands on the lock.
        [Case]
        private static void RP7()
        {
            var map = MapStandIn.Load("roleplaying.wobblymap");
            var door = map.Single(t => t.Name == "Cell door");
            var lockAt = map.Single(t => t.Name == "Cell lock");
            var spot = ((float)lockAt.X, (float)lockAt.Y, (float)lockAt.Z);
            var s = Town(3, map);
            Expect.That(door.Open, "shut without police");
            foreach (var id in new uint[] { 1, 2 })
                Walk(s, id, Spot("blue", map));
            Expect.That(!door.Open, "open with police");
            Walk(s, 3, spot);
            Expect.That(!door.Open, "opens for a visitor");
            Away(s, 3);
            Away(s, 1);
            Walk(s, 2, spot);
            Expect.That(door.Open, "shut for an officer");
            Away(s, 2);
            Expect.That(!door.Open, "open after the officer left");
            Walk(s, 2, spot);
            s.Leave(2);
            s.Seconds(1);
            Expect.That(!door.Open, "open after one of two officers left the game");
            Walk(s, 1, Spot("blue", map));
            Expect.That(door.Open, "shut after the last one left the police");
            Away(s, 1);
            Walk(s, 1, Spot("blue", map));
            Expect.That(!door.Open, "open with an officer again");
            Away(s, 1);
            s.End();
            s.Start();
            s.Seconds(2);
            Expect.That(!door.Open, "open although an officer from before is there");
            s.NoErrors();
        }

        // Stopped in the middle: boxes, boards, burger, colour and status lines all go.
        [Case]
        private static void RP8()
        {
            var s = Town();
            Deliver(s, 2);
            Walk(s, 2, Spot("red"));
            Walk(s, 2, Spot("blue"));
            s.End();
            s.NothingLeft();
            s.NoErrors();
        }

        // A box or a board that can't appear where somebody stands comes a moment later.
        [Case]
        private static void RP9()
        {
            var s = new Scene("roleplaying", 2, null);
            for (int i = 0; i < 7; i++) s.Host.SpawnAnswers.Enqueue("blocked");
            s.Start();
            s.Seconds(30);
            Expect.Equal(3, s.Alive("science_box").Count, "boxes");
            foreach (var color in new[] { "yellow", "red", "green", "blue" })
                Expect.Equal(1, s.Alive("number_board_" + color).Count, color);
        }

        // The last officer leaves the game while a visitor is in the cell: the door opens.
        [Case]
        private static void RP10()
        {
            var map = MapStandIn.Load("roleplaying.wobblymap");
            var door = map.Single(t => t.Name == "Cell door");
            var s = Town(2, map);
            Walk(s, 2, Spot("blue", map));
            Expect.That(!door.Open, "open with police");
            s.Leave(2);
            s.Seconds(1);
            Expect.That(door.Open, "a visitor stays shut in");
            s.NoErrors();
        }

        // An officer who leaves and comes back is police again at once: the door shuts without anybody at the desk.
        [Case]
        private static void RP11()
        {
            var map = MapStandIn.Load("roleplaying.wobblymap");
            var door = map.Single(t => t.Name == "Cell door");
            var s = new Scene("roleplaying", 1, map);
            var account = new Account { Kind = "steam", Key = "the-officer" };
            s.Host.Accounts[2] = s.Host.Accounts[3] = account;   // 2, and the same person as 3 later
            s.Join(2);
            s.Start();
            s.Seconds(2);
            Walk(s, 2, Spot("blue", map));
            s.Leave(2);
            s.Seconds(1);
            Expect.That(door.Open, "shut without police");
            s.Join(3);
            s.Seconds(2);
            Expect.That(!door.Open, "open although an officer joined");
            s.NoErrors();
        }

        // Somebody steps onto a place and off it again, faster than the 10 seconds in which a banner isn't repeated.
        private static void StepOn(Scene s, uint id, string color)
        {
            var at = Spot(color);
            s.Put(id, at.X, at.Y + 1, at.Z);
            s.Seconds(1);
            s.Put(id, 300 + 10 * id, 1, 300);
            s.Seconds(3.5);
        }

        private static int ToldTimes(Scene s, uint id, string text) => s.Host.Banners.Count(b => b.Target == id && b.Text.StartsWith(text));

        // Two boxes one after the other: each is said.
        [Case]
        private static void RP12()
        {
            var s = Town();
            s.Seconds(8);           // past the instructions
            Deliver(s, 2);
            Deliver(s, 2);
            Expect.Equal(20, Coins(s, 2), "coins");
            Expect.Equal(2, ToldTimes(s, 2, "Box delivered!"), "boxes said" + s.Said());
            s.NoErrors();
        }

        // Two burgers, and two that there is no room for, one after the other.
        [Case]
        private static void RP13()
        {
            var s = Town();
            s.Seconds(8);
            Deliver(s, 2);
            s.Host.SpawnAnswers.Enqueue("blocked");
            s.Host.SpawnAnswers.Enqueue("blocked");
            StepOn(s, 2, "red");
            StepOn(s, 2, "red");
            Expect.Equal(10, Coins(s, 2), "coins back");
            Expect.Equal(2, ToldTimes(s, 2, "There's no room"), "refunds said" + s.Said());
            s.Seconds(10);
            StepOn(s, 2, "red");
            StepOn(s, 2, "red");
            Expect.Equal(0, Coins(s, 2), "paid twice");
            Expect.Equal(2, ToldTimes(s, 2, "Enjoy your burger!"), "burgers said" + s.Said());
        }

        // Joined, left and joined again at once: the last banner says police.
        [Case]
        private static void RP14()
        {
            var s = Town();
            s.Seconds(8);
            for (int i = 0; i < 3; i++) StepOn(s, 2, "blue");
            s.Seconds(5);
            Expect.That(Police(s, 2), "not police");
            var last = s.Host.Banners.Last(b => b.Target == 2).Text;
            Expect.That(last.StartsWith("You joined the police"), "the last banner: " + last);
            s.NoErrors();
        }
    }
}
