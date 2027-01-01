using System;
using System.Collections.Generic;
using System.Linq;
using WobblyScript.Core;

namespace ScriptPacks.Tests
{
    // Hide and seek. Around the host, who stands at (110, 0, 100) and looks along x: a circle of 40 m.
    internal static partial class Program
    {
        private static Scene Hide(int players, List<MapThing> map = null)
        {
            var s = new Scene("hide-and-seek", players, map);
            s.Start();
            s.Seconds(2);
            Expect.That(s.Running, "hide and seek didn't start" + s.Said());
            return s;
        }

        // The one seeker, who is held while the others hide.
        private static uint Seeker(Scene s) => s.Host.PlayerList.ToList().Select(p => p.Id).Single(id => s.Rig.S.Anchors.Holds(id));

        // Starts the search with every hider at a spot of their own, and returns the seeker.
        private static uint Search(Scene s)
        {
            uint seeker = Seeker(s);
            foreach (var id in s.Host.PlayerList.ToList().Select(p => p.Id).Where(id => id != seeker)) s.Put(id, Spot(id), 1, 120);
            s.Seconds(31);
            s.Heard("The search is on!");
            return seeker;
        }

        private static float Spot(uint id) => 90 + 5 * id;

        // The seeker walks up to a hider, and away again.
        private static void Find(Scene s, uint seeker, uint hider)
        {
            var at = s.Host.PlayerById(hider).Value;
            s.Put(seeker, at.X + 1, at.Y, at.Z);
            s.Seconds(1);
            s.Put(seeker, 110, 1, 80);
        }

        private static void Podium(Scene s) => s.Until(() => s.Alive("foam_half_oblong").Count > 0, 340, "a podium");

        private static int Points(Scene s, uint id)
        {
            var text = s.Host.Banners.Last(b => b.Target == id && b.Text.Contains("came in place")).Text;
            return int.Parse(text.Split(new[] { " with ", " points" }, StringSplitOptions.None)[1]);
        }

        [Case]
        private static void HS1()
        {
            var s = new Scene("hide-and-seek", 3, null);
            s.Put(2, 600, 1, 100);
            s.Put(3, 110, 1, 600);
            s.Start();
            s.Seconds(38);
            s.Heard("The search is on!");
            Expect.Equal(0, Count(s, "You were found"), "found");
            foreach (var p in s.Host.PlayerList) Expect.That(p.X < 150 && p.Z < 150, "player " + p.Id + " isn't in the field");
            s.NoErrors();

            // Players who can't be brought there: the game starts all the same, after 15 s.
            s = new Scene("hide-and-seek", 3, null);
            s.Host.TeleportsMove = false;
            s.Put(2, 600, 1, 100);
            s.Put(3, 110, 1, 600);
            s.Start();
            s.Seconds(14);
            Expect.Equal(0, Count(s, "Hide inside the flags!"), "started before 15 s");
            s.Seconds(3);
            Expect.That(Count(s, "Hide inside the flags!") > 0, "not started" + s.Said());
        }

        [Case]
        private static void HS2()
        {
            var s = Hide(7);
            uint seeker = Search(s);
            var h = s.Host.PlayerList.ToList().Select(p => p.Id).Where(id => id != seeker).ToList();
            uint survivor = h[0], late = h[1], last = h[2];
            s.Seconds(80);
            Find(s, seeker, h[3]);
            s.Seconds(80);
            Find(s, seeker, h[4]);
            s.Seconds(80);
            Find(s, seeker, h[5]);
            s.Seconds(35);
            Find(s, seeker, late);                     // after some 278 s
            Find(s, late, last);
            Podium(s);
            s.Heard("The hiders win!");
            s.Until(() => s.Host.Banners.Any(b => b.Text.Contains("came in place 1")), 30, "places");
            Expect.Equal(80, Points(s, survivor), "survivor");
            Expect.That(Points(s, late) > 30 && Points(s, late) < 80, "late: " + Points(s, late));
            Expect.That(s.Host.Banners.Any(b => b.Target == survivor && b.Text.Contains("came in place 1")), "not first" + s.Said());
            s.Until(() => !s.Running, 40, "the end");
            s.NothingLeft();
            s.NoErrors();
        }

        [Case]
        private static void HS3()
        {
            var s = Hide(3);
            uint seeker = Search(s);
            var h = s.Host.PlayerList.ToList().Select(p => p.Id).Where(id => id != seeker).ToList();
            s.Put(h[0], 200, 1, 100);
            s.Seconds(4);
            s.Put(h[0], Spot(h[0]), 1, 120);
            s.Seconds(3);
            Expect.Equal(1, Count(s, "Go back inside the flags!"), "warnings");
            Expect.Equal(0, Count(s, "You were found"), "found");
            s.Seconds(8);
            s.Put(h[0], 200, 1, 100);
            s.Seconds(6);
            Expect.That(Told(s, h[0], "You were found"), "not found" + s.Said());
            Expect.Equal(Colour("red"), s.Host.Bodies[h[0]].Now, "colour");
            Podium(s);
            s.Until(() => s.Host.Banners.Any(b => b.Text.Contains("came in place")), 30, "places");
            Expect.Equal(0, Points(s, seeker), "the seeker's points");
            s.NoErrors();
        }

        [Case]
        private static void HS4()
        {
            var s = Hide(3);
            Search(s);
            s.Seconds(85);
            Expect.Equal(0, Count(s, "seeks now"), "a second seeker too early");
            s.Seconds(8);
            Expect.Equal(1, Count(s, "seeks now"), "no second seeker" + s.Said());
            s.Seconds(100);
            Expect.Equal(1, Count(s, "seeks now"), "a seeker drawn from one hider");
            s.NoErrors();

            s = Hide(2);
            Search(s);
            s.Seconds(100);
            Expect.Equal(0, Count(s, "seeks now"), "with one hider");
        }

        [Case]
        private static void HS5()
        {
            var s = Hide(2);
            s.Join(3);
            s.Seconds(1);
            Expect.That(s.Rig.S.Anchors.Holds(3), "a joiner isn't held while the others hide");
            var held = s.Host.PlayerList.Where(p => s.Rig.S.Anchors.Holds(p.Id)).ToList();
            Expect.That(held.Count == 2 && Math.Abs(held[0].X - held[1].X) + Math.Abs(held[0].Z - held[1].Z) > 1.5, "two held in one spot");
            s.Seconds(30);
            Expect.That(!s.Rig.S.Anchors.Holds(3), "not released");

            s.Host.Teleports.Clear();
            s.Join(4);
            s.Seconds(1);
            Expect.That(Told(s, 4, "P4: Hide and seek is on, and you seek!"), "a late joiner isn't told" + s.Said());
            Expect.Equal(110f, s.Host.Teleports.Single(t => t.Id == 4).X, "not brought to the start");
            Expect.Equal(Colour("red"), s.Host.Bodies[4].Now, "colour");

            s.Join(5, loading: true);
            s.Seconds(10);
            Expect.That(!Told(s, 5, "you seek!") && s.Host.Teleports.All(t => t.Id != 5), "counted while loading");
            Expect.Equal(new Rgb(1, 1, 1), s.Host.Bodies[5].Now, "red while loading");
            s.Appear(5);
            s.Seconds(1);
            Expect.That(Told(s, 5, "P5: Hide and seek is on, and you seek!"), "not told once there" + s.Said());
            Expect.Equal(110f, s.Host.Teleports.Single(t => t.Id == 5).X, "not brought to the start");

            s.NoErrors();
        }

        [Case]
        private static void HS6()
        {
            var s = Hide(2);
            var flags = s.Alive("flag");
            Expect.Equal(8, flags.Count, "flags");
            foreach (var flag in flags)
                Expect.That(Math.Abs(Math.Sqrt(Math.Pow(flag.X - 110, 2) + Math.Pow(flag.Z - 100, 2)) - 40) < 0.1, "flag off the edge");

            foreach (var (map, why) in new[]
            {
                (new[] { Marker("marker_round", "Field", 0, 0, 0, 40, 10) }, "Hide and seek needs this marker too: Seeker waits"),
                (new[] { Marker("marker_start", "Seeker waits", 0, 0) }, "Hide and seek needs this marker too: Field, a box or round one"),
                (new[] { Marker("marker_round", "Field", 0, 0, 0, 40, 10), Marker("marker_start", "Seeker waits", 50, 0) },
                    "Seeker waits has to be inside the Field"),
            })
            {
                s = new Scene("hide-and-seek", 2, map.ToList());
                s.Start();
                s.Seconds(1);
                Refused(s, why);
                Expect.That(!s.Running && s.Host.Objects.Count == 0, "started: " + why);
            }

            s = Hide(2, new List<MapThing>
            {
                Marker("marker_box", "Field", 0, 0, 0, 40, 10, 40), Marker("marker_start", "Seeker waits", 5, 0),
                Marker("marker_start", "Field corner", 20, 20),
            });
            Expect.Equal(1, s.Alive("flag").Count, "flags at the corners");
            s.Seconds(35);
            s.Heard("The search is on!");
            Expect.Equal(0, Count(s, "You were found"), "found");
            s.NoErrors();
        }

        [Case]
        private static void HS7()
        {
            var s = Hide(2);
            Search(s);
            Podium(s);
            var lines = s.Host.Statuses.Where(x => x.Id == 1 && x.Text != null).Select(x => x.Text).ToList();
            Expect.Equal("1 still hidden, 5 minutes left / 1 still hidden, 4 minutes left / 1 still hidden, 3 minutes left / " +
                "1 still hidden, 2 minutes left / 1 still hidden, less than a minute left", string.Join(" / ", lines), "status");
            Expect.Equal(1, Count(s, "10 seconds left!"), "warnings");
            s.Heard("The hiders win!");
            s.NoErrors();
        }

        [Case]
        private static void HS8()
        {
            // The only seeker leaves, while the others hide and during the search.
            foreach (var searching in new[] { false, true })
            {
                var s = Hide(3);
                uint seeker = searching ? Search(s) : Seeker(s);
                s.Leave(seeker);
                s.Seconds(searching ? 2 : 35);
                Expect.That(s.Running, "ended" + s.Said());
                Expect.Equal(1, Count(s, "seeks now"), "nobody else seeks" + s.Said());
                s.NoErrors();
            }

            // One player left: the game ends without a podium.
            foreach (var searching in new[] { false, true })
            {
                var s = Hide(2);
                uint seeker = searching ? Search(s) : Seeker(s);
                s.Leave(3 - seeker);
                s.Seconds(searching ? 2 : 35);
                Expect.That(!s.Running, "still running" + s.Said());
                Expect.Equal(0, s.Alive("foam_half_oblong").Count, "blocks");
                s.NothingLeft();
                s.NoErrors();
            }
        }

        // The host ends the game while the others hide and during the search.
        [Case]
        private static void HS9()
        {
            foreach (var wait in new[] { 5, 40 })
            {
                var s = Hide(3);
                s.Seconds(wait);
                s.End();
                s.NothingLeft();
                s.NoErrors();
            }
        }

        // Everyone is found: the podium, the host ending the game on it, and a podium that can't be built.
        [Case]
        private static void HS10()
        {
            var s = Hide(2);
            uint seeker = Search(s);
            Find(s, seeker, 3 - seeker);
            Podium(s);
            s.Heard("Everyone is found!");
            s.Seconds(3);
            s.End();
            s.NothingLeft();
            s.NoErrors();

            s = Hide(2);
            seeker = Search(s);
            for (int i = 0; i < 10; i++) s.Host.SpawnAnswers.Enqueue("blocked");
            Find(s, seeker, 3 - seeker);
            s.Until(() => !s.Running, 40, "the end");
            s.Heard("Everyone is found!");
            s.NothingLeft();
        }

        // A seeker far from the field, such as one who died, is brought back.
        [Case]
        private static void HS11()
        {
            var s = Hide(3);
            uint seeker = Search(s);
            Expect.That(Told(s, seeker, s.Host.PlayerById(seeker).Value.Name + ": You seek!"), "the banner has no name" + s.Said());
            s.Put(seeker, 500, 1, 500);
            s.Seconds(8);
            Expect.That(s.Host.PlayerById(seeker).Value.X < 150, "the seeker isn't brought back");
            Expect.Equal(0, Count(s, "Go back inside"), "warnings");
            s.NoErrors();
        }

        // A hider who becomes the second seeker keeps the points for the time hidden.
        [Case]
        private static void HS12()
        {
            var s = Hide(3);
            uint seeker = Search(s);
            s.Seconds(95);
            uint helper = s.Host.PlayerList.ToList().Select(p => p.Id)
                .Single(id => id != seeker && s.Host.Bodies[id].Now.Equals(Colour("red")));
            Podium(s);
            s.Until(() => s.Host.Banners.Any(b => b.Text.Contains("came in place")), 30, "places");
            Expect.Equal(9, Points(s, helper), "the helper's points");
            s.NoErrors();
        }

        // Who joins on the podium isn't made a seeker or told to seek.
        [Case]
        private static void HS13()
        {
            var s = Hide(2);
            uint seeker = Search(s);
            s.Join(3);
            s.Seconds(1);
            foreach (var id in new uint[] { 1, 2 }.Where(id => id != seeker))
                Find(s, seeker, id);
            Find(s, seeker, 3);
            Podium(s);
            s.Host.Teleports.Clear();
            s.Join(4);
            s.Seconds(6);
            Expect.That(!Told(s, 4, "you seek!"), "told after the round" + s.Said());
            Expect.That(!s.Host.Bodies[4].Now.Equals(Colour("red")), "a seeker on the podium");
            Expect.That(s.Host.Teleports.All(t => t.Id != 4), "moved on the podium");
            s.NoErrors();
        }

        // Out, back in and out again within 10 seconds: warned both times.
        [Case]
        private static void HS14()
        {
            var s = Hide(3);
            uint hider = Search(s) == 2 ? 3u : 2u;
            foreach (var x in new[] { 500f, Spot(hider), 500f })
            {
                s.Put(hider, x, 1, 120);
                s.Seconds(3);
            }
            int warned = s.Host.Banners.Count(b => b.Target == hider && b.Text.Contains("Go back inside the flags!"));
            Expect.Equal(2, warned, "warnings" + s.Said());
            s.NoErrors();
        }
    }
}
