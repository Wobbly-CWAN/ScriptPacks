using System;
using System.Collections.Generic;
using System.Linq;

namespace ScriptPacks.Tests
{
    internal static partial class Program
    {
        // A straight course along z: two start places at 0, a checkpoint every 50 m.
        private static List<MapThing> Course(int checkpoints = 3, bool circuit = false, int? laps = null)
        {
            var map = new List<MapThing>();
            for (int i = 1; i <= 2; i++)
                map.Add(new MapThing { Kind = "marker_start", Number = i, X = i * 8 - 12, Tags = new[] { "start" } });
            if (circuit) map[0].Values["circuit"] = true;
            if (laps.HasValue) map[0].Values["laps"] = (double)laps.Value;
            for (int i = 1; i <= checkpoints; i++)
                map.Add(new MapThing { Kind = "marker_box", Number = i, Z = 50 * i, W = 30, H = 15, D = 3,
                    Who = new[] { "foot", "vehicles" }, Tags = new[] { "checkpoint" } });
            return map;
        }

        private static MapThing Place(string tag, int number, double z, string vehicle = null)
        {
            var thing = new MapThing { Kind = "marker_start", Number = number, X = 5, Z = z, Tags = new[] { tag } };
            if (vehicle != null) thing.Values["vehicle"] = vehicle;
            return thing;
        }

        private static Scene Race(List<MapThing> map, int players = 2, Action<Scene> before = null)
        {
            var s = new Scene("race", players, map);
            before?.Invoke(s);
            s.Start();
            s.Seconds(1);
            return s;
        }

        // Past "Go!".
        private static Scene Go(List<MapThing> map, int players = 2)
        {
            var s = Race(map, players);
            s.Until(() => s.Host.Banners.Any(b => b.Text == "Go!"), 40, "Go!");
            return s;
        }

        private static List<MapThing> Checkpoints(List<MapThing> map) =>
            map.Where(t => t.Tags.Contains("checkpoint")).OrderBy(t => t.Number).ToList();

        // Through a checkpoint and on, above it, out of the way.
        private static void Pass(Scene s, uint id, MapThing checkpoint)
        {
            s.Put(id, (float)checkpoint.X, (float)checkpoint.Y + 1, (float)checkpoint.Z);
            s.Seconds(0.5);
            s.Put(id, (float)checkpoint.X, (float)checkpoint.Y + 100, (float)checkpoint.Z);
            s.Seconds(0.5);
        }

        private static string Car(Scene s, uint id) =>
            s.Host.Driving.TryGetValue(id, out var key) ? s.Host.Objects[key].Row.Id : null;

        private static int Cars(Scene s) => s.Host.Objects.Values.Count(o => o.Row.Id.EndsWith("_car"));

        private static bool Said(Scene s, string text) => s.Host.Banners.Any(b => b.Text.Contains(text));

        private static bool At(Scene s, uint id, MapThing place)
        {
            var car = s.Host.Objects[s.Host.Driving[id]];
            return Math.Abs(car.X - place.X) < 12 && Math.Abs(car.Z - place.Z) < 12;
        }

        private static void GetOut(Scene s, uint id)
        {
            s.Host.Sit(id, false);
            s.Seconds(8);
        }

        // One stays behind: the others have 60 seconds, then the podium.
        [Case]
        private static void RC1()
        {
            var map = Course();
            map.Add(Place("podium", 1, -60));
            var s = Go(map);
            foreach (var checkpoint in Checkpoints(map)) Pass(s, 2, checkpoint);
            double first = s.Host.Time;
            s.Until(() => Said(s, "60 seconds left!"), 10, "the warning");
            s.Until(() => s.Alive("foam_half_oblong").Count > 0, 90, "the podium");
            Expect.That(s.Host.Time - first > 59 && s.Host.Time - first < 75, "podium after " + (s.Host.Time - first));
            s.Until(() => !s.Running, 40, "the end");
            s.Heard("P2 came in place 1. P2 won!");
            s.Heard("Alice came in place 2. P2 won!");
            s.NoErrors();
        }

        [Case]
        private static void RC2()
        {
            var map = Course();
            map.Add(Place("podium", 1, -60));
            var s = Go(map);
            s.Seconds(890);
            Expect.That(s.Running, "over too soon");
            s.Seconds(25);
            Expect.That(!s.Running, "still running");
            s.Heard("Nobody finished in time");
            Expect.Equal(0, s.Alive("foam_half_oblong").Count, "a podium for nobody");
            s.NoErrors();
        }

        // A car that doesn't come is tried again, one at a time.
        [Case]
        private static void RC3()
        {
            var s = Race(Course(), 1, before: x => { for (int i = 0; i < 2; i++) x.Host.SpawnAnswers.Enqueue(null); });
            s.Until(() => Car(s, 1) != null, 10, "the first car");

            // The game destroys the car, and they're thrown out.
            s.Seconds(8);
            long wreck = s.Host.Driving[1];
            s.Host.Lose(wreck);
            GetOut(s, 1);
            Expect.That(Car(s, 1) == "sports_car" && s.Host.Driving[1] != wreck, "no new car for a destroyed one");

            // Fails once. Flags are out by now.
            s.Host.SpawnAnswers.Enqueue("failed");
            int before = Cars(s);
            GetOut(s, 1);
            Expect.Equal("sports_car", Car(s, 1), "no car after one failure");
            Expect.Equal(before + 2, Cars(s), "cars");

            // Ten in a row.
            for (int i = 0; i < 10; i++) s.Host.SpawnAnswers.Enqueue("failed");
            before = Cars(s);
            s.Host.Sit(1, false);
            s.Seconds(50);
            Expect.Equal("sports_car", Car(s, 1), "gave up");
            Expect.Equal(before + 11, Cars(s), "one try at a time");

            // drive itself says no.
            s.Host.Available = false;
            s.Host.Sit(1, false);
            s.Seconds(10);
            Expect.That(Car(s, 1) == null, "a car out of nothing");
            s.Host.Available = true;
            s.Seconds(8);
            Expect.Equal("sports_car", Car(s, 1), "no retry after false");
        }

        [Case]
        private static void RC4()
        {
            var map = Course();
            var s = Race(map, 3, before: x => x.Host.TeleportsNow = false);
            s.Seconds(10);
            foreach (uint id in new uint[] { 1, 2, 3 })
                Expect.That(Car(s, id) != null && At(s, id, map[(int)(id - 1) % 2]), "car of " + id);
            s.NoErrors();
        }

        // Dead at the start: the race goes off without them, and their car isn't held.
        [Case]
        private static void RC5()
        {
            var s = Race(Course(), 2, before: x => x.Host.States[(2, WobblyScript.Core.PlayerState.Dead)] = true);
            double began = s.Host.Time;
            s.Until(() => Said(s, "Go!"), 40, "Go!");
            Expect.That(s.Host.Time - began < 28, "Go! after " + (s.Host.Time - began));
            Expect.That(Car(s, 2) == null, "the dead drive");
            s.Host.States[(2, WobblyScript.Core.PlayerState.Dead)] = false;
            s.Host.NewBody(2);
            s.Until(() => Car(s, 2) != null, 15, "the late car");
            s.Seconds(2);
            Expect.That(!s.Rig.S.Anchors.Holds(2) && !s.Host.VehiclesHeld.Contains(2), "held after Go!");
            s.NoErrors();
        }

        [Case]
        private static void RC6()
        {
            var s = Race(Course(), 1, before: x => x.Host.SpawnAnswers.Enqueue(null));
            s.Join(2);
            s.Seconds(5);
            Expect.That(Car(s, 2) != null && s.Rig.S.Anchors.Holds(2), "a racer before Go!");
            s.Until(() => Said(s, "Go!"), 40, "Go!");
            s.Seconds(1);
            Expect.That(!s.Rig.S.Anchors.Holds(1) && !s.Rig.S.Anchors.Holds(2), "held after Go!");
            s.Join(3);
            s.Seconds(8);
            Expect.Equal("A race is on. You drive in the next one", Status(s, 3), "a latecomer's line");
            Expect.That(Car(s, 3) == null, "a car for a latecomer");
            s.NoErrors();
        }

        // Leaving while a car is on its way, during the race and on the podium.
        [Case]
        private static void RC7()
        {
            var map = Course();
            map.Add(Place("podium", 1, -60));
            var s = Go(map, 3);
            s.Host.HoldSeats = true;
            GetOut(s, 3);
            s.Leave(3);
            s.Host.AnswerSeats();
            s.Host.HoldSeats = false;
            s.Seconds(5);
            foreach (var checkpoint in Checkpoints(map)) { Pass(s, 1, checkpoint); Pass(s, 2, checkpoint); }
            s.Until(() => s.Alive("foam_half_oblong").Count > 0, 30, "the podium");
            s.Leave(2);
            s.Until(() => !s.Running, 60, "the end");
            s.NoErrors();
        }

        [Case]
        private static void RC8()
        {
            void Refused(string why, Action<List<MapThing>> change)
            {
                var map = Course();
                change(map);
                var s = Race(map);
                Expect.That(!s.Running && s.Host.Logs.Any(l => l.Contains(why)), "not \"" + why + "\"" + s.Said() + string.Join(" ", s.Host.Logs));
                Expect.Equal(0, s.Host.Objects.Count, "spawned: " + why);
            }

            Refused("The race needs a marker with the tag start", m => m.RemoveAll(t => t.Tags.Contains("start")));
            Refused("The race needs two markers or more with the tag checkpoint", m => m.RemoveRange(3, 2));
            Refused("Number the checkpoints 1, 2, 3 and so on: 2 is missing or there twice", m => m.RemoveAt(3));
            Refused("Number the checkpoints 1, 2, 3 and so on: 3 is missing or there twice", m => m[4].Number = null);
            Refused("Number the checkpoints 1, 2, 3 and so on: 3 is missing or there twice", m => m[4].Number = 2);
            Refused("Each marker with the tag back needs a number", m => { var back = Place("back", 1, 60); back.Number = null; m.Add(back); });
            Refused("Each marker with the tag change needs a number and the value vehicle", m => m.Add(Place("change", 1, 60)));
        }

        // A change of vehicle that is reached while a car is still coming, on each lap.
        [Case]
        private static void RC9()
        {
            var map = Course(3, circuit: true, laps: 2);
            map.Add(Place("change", 1, 60, "police_super_car"));
            map.Add(Place("change", 2, 110, "sports_car"));
            var checkpoints = Checkpoints(map);
            var s = Go(map, 1);
            foreach (int lap in new[] { 1, 2 })
            {
                s.Host.HoldSeats = true;
                Pass(s, 1, checkpoints[0]);
                s.Seconds(3);
                Pass(s, 1, checkpoints[1]);     // back to the sports car, while the police car is on its way
                s.Host.AnswerSeats();
                s.Host.HoldSeats = false;
                s.Seconds(8);
                Expect.Equal("sports_car", Car(s, 1), "lap " + lap);
                Pass(s, 1, checkpoints[2]);
            }
            Expect.Equal(5, Cars(s), "the first car and two changes a lap");

            // A change that fails once: the next try gets there.
            s = Go(map, 1);
            s.Seconds(8);
            s.Host.SeatAnswers.Enqueue("failed");
            int before = Cars(s);
            Pass(s, 1, checkpoints[0]);
            s.Seconds(12);
            Expect.Equal("police_super_car", Car(s, 1), "after a failed change");
            Expect.Equal(before + 2, Cars(s), "cars for one change with one failure");
        }

        // The test map: a circuit of two laps, 1.26 km across. P2 drives it, the host stays at the start.
        [Case]
        private static void RC10()
        {
            var map = MapStandIn.Load("race.wobblymap");
            var checkpoints = Checkpoints(map);
            var s = Go(map);
            Expect.Equal(0, s.Alive("flag").Count, "flags beside the map's own");
            Pass(s, 2, checkpoints[1]);     // not the next one
            for (int i = 0; i < 46; i++)
            {
                Pass(s, 2, checkpoints[i % 23]);
                if (i % 23 == 5) Pass(s, 2, checkpoints[5]);     // the same one twice
            }
            Expect.That(!Said(s, "P2 finishes"), "finished too soon");
            Pass(s, 2, checkpoints[0]);
            s.Seconds(6);
            s.Heard("P2 finishes in place 1");
            s.Until(() => !s.Running, 120, "the end");
            s.Heard("P2 won!");
            s.NoErrors();
        }

        [Case]
        private static void RC11()
        {
            var s = Race(Course(23));
            s.Seconds(9);
            Expect.Equal(46, s.Alive("flag").Count, "flags");
            s.NoErrors();
        }

        [Case]
        private static void RC12()
        {
            var map = Course(4);
            var back = Place("back", 3, 170);
            var change = Place("change", 2, 120, "police_super_car");
            map.Add(back);
            map.Add(change);
            var checkpoints = Checkpoints(map);
            var s = Go(map, 1);
            Pass(s, 1, checkpoints[0]);
            GetOut(s, 1);
            Expect.That(At(s, 1, checkpoints[0]), "not at checkpoint 1");
            Pass(s, 1, checkpoints[1]);
            s.Seconds(8);
            GetOut(s, 1);
            Expect.That(At(s, 1, change) && Car(s, 1) == "police_super_car", "not at change 2");
            Pass(s, 1, checkpoints[2]);
            GetOut(s, 1);
            Expect.That(At(s, 1, back), "not at back 3");
        }

        // On foot nothing counts, and it's said once for each checkpoint.
        [Case]
        private static void RC13()
        {
            var map = Course();
            var checkpoints = Checkpoints(map);
            var s = Go(map, 1);
            int Warnings() => s.Host.Banners.Count(b => b.Text == "A checkpoint only counts when you're in a vehicle");

            // Out of the car, and no new one for a while.
            void OnFoot()
            {
                s.Host.Available = false;
                s.Host.Sit(1, false);
                s.Seconds(5);
            }

            void BackInCar()
            {
                s.Host.Available = true;
                s.Seconds(8);
            }

            OnFoot();
            Pass(s, 1, checkpoints[0]);
            s.Seconds(12);
            Pass(s, 1, checkpoints[0]);
            s.Seconds(5);
            Expect.Equal(1, Warnings(), "warnings");
            BackInCar();
            Pass(s, 1, checkpoints[0]);
            OnFoot();
            s.Seconds(8);
            Pass(s, 1, checkpoints[1]);
            s.Seconds(5);
            Expect.Equal(2, Warnings(), "a warning at the next checkpoint");
            BackInCar();
            Pass(s, 1, checkpoints[1]);
            Pass(s, 1, checkpoints[2]);
            s.Seconds(6);
            s.Heard("Alice finishes in place 1");
            s.NoErrors();
        }

        // Stopped by the host, before and after "Go!". (In the game, a vehicle somebody sits in goes when they get out.)
        [Case]
        private static void RC14()
        {
            foreach (bool go in new[] { false, true })
            {
                var s = go ? Go(Course()) : Race(Course());
                s.Seconds(3);
                s.End();
                s.Seconds(5);
                s.NothingLeft();
                s.NoErrors();
            }
        }

        [Case]
        private static void RC16()
        {
            // Stopped while the podium stands.
            var map = Course();
            map.Add(Place("podium", 1, -60));
            var s = Go(map, 1);
            foreach (var checkpoint in Checkpoints(map)) Pass(s, 1, checkpoint);
            s.Until(() => s.Alive("foam_half_oblong").Count > 0, 30, "the podium");
            s.End();
            s.Host.Sit(1, false);
            s.Seconds(5);
            s.NothingLeft();
            s.NoErrors();
        }

        // No podium marker, or no room for the podium: the winner is named and the race ends.
        [Case]
        private static void RC15()
        {
            var map = Course();
            var s = Go(map, 1);
            foreach (var checkpoint in Checkpoints(map)) Pass(s, 1, checkpoint);
            s.Until(() => !s.Running, 20, "the end");
            s.Heard("Alice finishes in place 1");

            map.Add(Place("podium", 1, -60));
            s = Go(map, 1);
            foreach (var checkpoint in Checkpoints(map)) Pass(s, 1, checkpoint);
            for (int i = 0; i < 4; i++) s.Host.SpawnAnswers.Enqueue("blocked");
            s.Until(() => !s.Running, 60, "the end with no room");
            s.Seconds(10);
            s.Heard("Alice finishes in place 1");
            Expect.Equal(0, s.Alive("foam_half_oblong").Count, "blocks");
            Expect.That(!s.Rig.S.Anchors.Holds(1), "held after a blocked podium");
        }

        // Without the toolkit's line the status is a banner, and a screen shows one banner at a time, for 3.5 s: "Go!" is
        // still read when the vehicles are let go.
        [Case]
        private static void RC18()
        {
            var s = Race(Course(), 2, before: x => { x.Host.NoToolkit.Add(1); x.Host.NoToolkit.Add(2); });
            var released = new Dictionary<uint, double>();
            for (int i = 0; i < 400; i++)
            {
                s.Seconds(0.1);
                foreach (uint id in new uint[] { 1, 2 })
                    if (!released.ContainsKey(id) && !s.Rig.S.Anchors.Holds(id)) released[id] = s.Host.Time;
            }
            foreach (uint id in new uint[] { 1, 2 })
            {
                Expect.That(released.ContainsKey(id), "player " + id + " is never let go" + s.Said());
                double free = double.NegativeInfinity, go = double.NaN;
                foreach (var banner in s.Host.Banners.Where(b => b.Target == null || b.Target == id))
                {
                    double shown = Math.Max(banner.At, free);
                    free = shown + 3.5;
                    if (banner.Text == "Go!") { go = shown; break; }
                    Expect.That(!banner.Text.StartsWith("Checkpoint "), "player " + id + " reads the status before Go!" + s.Said());
                }
                Expect.That(Math.Abs(go - released[id]) <= 0.5, "player " + id + " reads Go! " + (go - released[id]) + " s after the release");
                Expect.That(s.Host.Banners.Any(b => b.Target == id && b.Text.StartsWith("Checkpoint 1 of 3")), "no status for " + id + s.Said());
            }
            s.NoErrors();
        }

        // Whoever didn't finish has no status line left when the podium stands.
        [Case]
        private static void RC19()
        {
            var map = Course();
            map.Add(Place("podium", 1, -60));
            var s = Go(map);
            foreach (var checkpoint in Checkpoints(map)) Pass(s, 2, checkpoint);
            Expect.That(s.Host.Statuses.LastOrDefault(x => x.Id == 1).Text == "Checkpoint 1 of 3", "no status for 1 in the race" + s.Said());
            s.Until(() => s.Alive("foam_half_oblong").Count > 0, 90, "the podium");
            s.Seconds(2);
            Expect.Equal(null, s.Host.Statuses.LastOrDefault(x => x.Id == 1).Text, "status of 1 on the podium");
            s.NoErrors();
        }

        // A name that is no vehicle: one message with the marker and the value, and nothing starts.
        [Case]
        private static void RC17()
        {
            void Refused(string why, Action<List<MapThing>> change)
            {
                var map = Course(3, circuit: true);
                change(map);
                var s = Race(map);
                Expect.That(!s.Running && s.Host.Feeds.Count(f => f.Contains(why)) == 1, "not once \"" + why + "\": " + string.Join(" / ", s.Host.Feeds));
                Expect.Equal(0, s.Host.Objects.Count, "spawned: " + why);
            }

            Refused("The marker with the tag start and number 1 has the vehicle \"sport_car\". There is no such vehicle", m => m[0].Values["vehicle"] = "sport_car");
            Refused("The marker with the tag change and number 2 has the vehicle \"burger\". There is no such vehicle", m => m.Add(Place("change", 2, 110, "burger")));
            foreach (object laps in new object[] { 0.0, 1.5, "two" })
                Refused("The value laps of the first start marker has to be a whole number, 1 or more", m => m[0].Values["laps"] = laps);
        }
    }
}
