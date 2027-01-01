using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using WobblyScript.Core;
using WobblyScript.GateTests;

namespace ScriptPacks.Tests
{
    // What every pack has to do, the four map files and the stand-in for Map Overlay.
    internal static partial class Program
    {
        [Case]
        private static void PK1()
        {
            var kinds = new HashSet<string>(Encoding.UTF8.GetString(Packs.Bytes("spawnables.tsv")).Split('\n')
                .Where(l => !l.StartsWith("#")).Select(l => l.Split('\t')[0]));
            foreach (var id in Packs.Ids)
            {
                var dir = Packs.Dir(id);
                var info = Rig.Info(dir);
                Expect.That(info.Manifest != null, id + ": " + info.Reason);
                foreach (var file in dir.Memory.Where(f => f.Key.EndsWith(".lua")))
                    foreach (Match spawn in Regex.Matches(Encoding.UTF8.GetString(file.Value), "world\\.spawn\\(\\s*\"([^\"]*)\""))
                        Expect.That(kinds.Contains(spawn.Groups[1].Value), id + " spawns an unknown kind: " + spawn.Groups[1].Value);
            }
        }

        private static bool NeedsMap(string id) => Rig.Info(Packs.Dir(id)).Manifest?.Uses.ContainsKey("mapoverlay.things") == true;

        [Case]
        private static void PK2()
        {
            foreach (var id in Packs.Ids)
                foreach (var map in new[] { null, new List<MapThing>() })
                {
                    var s = new Scene(id, 2, map);
                    if (map == null && NeedsMap(id))
                        Expect.Equal("needs mapoverlay.things 1, which isn't installed", s.Rig.Last.Reason, id);
                    else
                    {
                        Expect.That(s.Pack != null, id + " didn't start: " + s.Rig.Last.Reason);
                        s.NoErrors();
                    }
                }
        }

        // A pack that needs Map Overlay gets its own map, the others play around the host.
        [Case]
        private static void PK3()
        {
            // The game manager has no game of its own: GameManager.cs starts it beside others.
            foreach (var id in Packs.Ids.Where(id => id != "game-manager"))
            {
                var s = new Scene(id, 2, NeedsMap(id) ? MapStandIn.Load(id + ".wobblymap") : null);
                s.Start();
                s.Seconds(10);
                Expect.That(s.Running, id + " isn't running" + s.Said() + " | " + s.Host.Logs.LastOrDefault());
                s.End();
                s.NothingLeft();
                s.NoErrors();
            }
        }

        // A map belongs to the pack of the same name; without that pack it's only loaded.
        [Case]
        private static void MP1()
        {
            var files = Packs.Names("maps/").ToList();
            Expect.Equal("football hide-and-seek race roleplaying",
                string.Join(" ", files.Select(f => f.Replace(".wobblymap", ""))), "maps");
            foreach (var file in files)
            {
                var map = MapStandIn.Load(file);
                Expect.That(map.Any(t => t.Kind.StartsWith("marker_")), file + " has no markers");
                var id = file.Replace(".wobblymap", "");
                if (!Packs.Ids.Contains(id)) continue;
                var s = new Scene(id, 2, map);
                s.Start();
                s.Seconds(5);
                Expect.That(s.Running, id + " didn't start on its map" + s.Said() + " | " + s.Host.Logs.LastOrDefault());
                s.NoErrors();
            }
        }

        [Case]
        private static void SI1()
        {
            var rig = new Rig();
            var seen = new List<MapThing>
            {
                new MapThing { Kind = "marker_box", Name = "turned", Yaw = 90, W = 2, H = 3, D = 10 },
                new MapThing { Kind = "marker_round", Name = "round", X = 100, W = 4, H = 3, Who = new[] { "vehicles" } },
                new MapThing { Kind = "marker_ring", Name = "ring", X = 200, W = 6 },
                new MapThing { Kind = "marker_start", Name = "Spot", Number = 10, X = 1 },
                new MapThing { Kind = "marker_start", Name = "spot", X = 2 },
                new MapThing { Kind = "marker_start", Name = "Spot", Number = 2, X = 3 },
                new MapThing { Kind = "iron_doors", Name = "door" },
                new MapThing { Kind = "football", Name = "ball", Loose = true, X = 5 },
            };
            var standIn = new MapStandIn(rig, seen);
            rig.Approved.Add("case/mapoverlay.things");
            var pack = rig.Load("case", @"
                local things = use('mapoverlay.things')
                for _, name in ipairs({ 'turned', 'round', 'ring' }) do
                  local area = things.named(name)[1].area
                  area.entered:connect(function(player, forward) print('in', name, forward) end)
                  area.left:connect(function() print('out', name) end)
                end",
                ", \"uses\": { \"mapoverlay.things\": 1 }, \"permissions\": [\"mapoverlay.things\"]");

            void Is(string expected, string code) =>
                Expect.Equal(expected, rig.Eval(pack, "local things = use('mapoverlay.things') " + code)?.ToPrintString(), code);
            string Inside(string name, double x, double y, double z) => FormattableString.Invariant(
                $"return tostring(things.named('{name}')[1].area:contains(position.new({x}, {y}, {z}, 0)))");

            // Turned a quarter, the long side of the box lies along x.
            Is("true", Inside("turned", 4, 0, 0));
            Is("false", Inside("turned", 0, 0, 4));
            Is("true", Inside("turned", 0, 2.9, 0));
            Is("false", Inside("turned", 0, 3.1, 0));
            Is("false", Inside("turned", 0, -0.1, 0));
            Is("false", Inside("round", 101.9, 1, 1.9));
            Is("2 10 2 true", "local list = things.named('SPOT') " +
                "return list[1].number .. ' ' .. list[2].number .. ' ' .. list[3].position.x .. ' ' .. tostring(list[3].area == nil)");
            Is("false it isn't loose", "local ok, why = things.named('door')[1]:move_back() return tostring(ok) .. ' ' .. why");
            Is("0 true", "local door = things.named('door', 'door')[1] door.door.is_open = true " +
                "return #things.named('ball', 'door') .. ' ' .. tostring(door.door.is_open)");
            seen[7].X = 9;
            Is("true 5", "local ball = things.named('ball')[1] return tostring(ball:move_back()) .. ' ' .. ball.position.x");
            Expect.Equal(1, seen[7].MovedBack, "moved back");

            string Events(float x, float y, float z, bool seated)
            {
                rig.Host.Logs.Clear();
                rig.Host.Place(1, x, y, z);
                rig.Host.Sit(1, seated);
                standIn.Look();
                rig.Idle();
                return string.Join(", ", rig.Host.Logs.Where(l => l.Contains("[case]"))
                    .Select(l => l.Substring(l.IndexOf("[case]", StringComparison.Ordinal) + 7).Replace('\t', ' ')));
            }

            // A box counts people on foot, this round one only drivers, a ring everybody.
            Expect.Equal("", Events(0, 1, 0, true), "a driver in the box");
            Expect.Equal("in turned true", Events(0, 1, 0, false), "on foot in the box");
            Expect.Equal("out turned", Events(100, 1, 0, false), "on foot in the round one");
            Expect.Equal("in round true", Events(100, 1, 0, true), "a driver in the round one");
            Expect.Equal("out round", Events(200, 3, -2, true), "before the ring");
            Expect.Equal("in ring true", Events(200, 3, 2, true), "through the ring");
            Expect.Equal("in ring false", Events(200, 3, -2, false), "back through it");
        }
    }

    /// <summary>The folders of <c>packs/</c> and the other files built into the tests.</summary>
    internal static class Packs
    {
        private static readonly Assembly Own = Assembly.GetExecutingAssembly();

        public static IEnumerable<string> Ids => Names("packs/").Select(n => n.Substring(0, n.IndexOf('/'))).Distinct();

        public static PackDir Dir(string id)
        {
            string prefix = "packs/" + id + "/";
            var files = Names(prefix).ToDictionary(n => n, n => Bytes(prefix + n), StringComparer.Ordinal);
            return new PackDir { Id = id, Folder = id, Where = prefix, Memory = files };
        }

        /// <summary>The names under a prefix, without it, in order.</summary>
        public static IEnumerable<string> Names(string prefix) => Own.GetManifestResourceNames()
            .Where(n => n.StartsWith(prefix, StringComparison.Ordinal)).Select(n => n.Substring(prefix.Length))
            .OrderBy(n => n, StringComparer.Ordinal);

        public static byte[] Bytes(string name)
        {
            using (var stream = Own.GetManifestResourceStream(name))
            {
                var bytes = new MemoryStream();
                stream.CopyTo(bytes);
                return bytes.ToArray();
            }
        }
    }
}
