using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using WobblyScript;
using WobblyScript.Core;
using WobblyScript.GateTests;

namespace ScriptPacks.Tests
{
    /// <summary>One placed thing of a map.</summary>
    internal sealed class MapThing
    {
        /// <summary>Such as <c>marker_box</c>, <c>marker_start</c> or <c>orange_gravity_door</c>.</summary>
        public string Kind;
        public string Name;
        public int? Number;
        public string[] Tags = new string[0];
        public Dictionary<string, object> Values = new Dictionary<string, object>();
        /// <summary>The middle of its floor, and where it faces in degrees.</summary>
        public double X, Y, Z, Yaw;
        /// <summary>Width, height and length of a marker.</summary>
        public double W, H, D;
        /// <summary>Who raises <c>entered</c>; null: a box or round marker counts people on foot, a ring everybody.</summary>
        public string[] Who;
        /// <summary>A loose thing, which <c>move_back</c> puts back.</summary>
        public bool Loose;
        public int MovedBack;
        public bool Open;
    }

    /// <summary>
    /// <c>mapoverlay.things</c> as far as the packs use it, after Map Overlay 0.4.0's docs/script-calls.md.
    /// <see cref="Look"/> raises <c>entered</c> and <c>left</c>.
    /// </summary>
    internal sealed class MapStandIn
    {
        private static readonly string[] Doors =
        {
            "automatic_doors", "hospital_doors", "orange_gravity_door", "red_gravity_door", "yellow_gravity_door", "posh_gate",
            "posh_gate_2", "iron_doors", "sewer_trapdoor", "garage_door_2", "garage_door_3", "garage_door_4", "garage_door_6",
            "double_garage_door", "fire_station_door", "force_field_door",
        };

        private readonly TestHost host;
        private readonly List<MapThing> map;
        private readonly Dictionary<MapThing, (double X, double Y, double Z)> homes;
        private readonly ScriptThing<MapThing> thing;
        private readonly HashSet<(MapThing, uint)> inside = new HashSet<(MapThing, uint)>();
        private readonly Dictionary<(MapThing, uint), (double X, double Y, double Z)> last =
            new Dictionary<(MapThing, uint), (double X, double Y, double Z)>();

        /// <summary>The things of a map file in <c>maps/</c>.</summary>
        public static List<MapThing> Load(string file)
        {
            var root = (Dictionary<string, object>)MiniJson.Parse(Encoding.UTF8.GetString(Packs.Bytes("maps/" + file)));
            return ((List<object>)root["items"]).Cast<Dictionary<string, object>>().Select(Read).ToList();
        }

        private static MapThing Read(Dictionary<string, object> item)
        {
            T Get<T>(Dictionary<string, object> from, string key) where T : class =>
                from != null && from.TryGetValue(key, out var value) ? value as T : null;
            double[] Numbers(string key) => Get<List<object>>(item, key)?.Cast<double>().ToArray();

            bool shape = (string)item["kind"] == "shape";
            var at = Numbers("pos");
            var turn = Numbers("rot");
            var size = Numbers("size");
            var marker = Get<Dictionary<string, object>>(item, "marker");
            return new MapThing
            {
                Kind = shape ? ((string)item["key"]).Replace('.', '_') : ((string)item["name"]).ToLowerInvariant().Replace(' ', '_'),
                Name = Get<string>(item, "label"),
                Number = marker != null && marker.TryGetValue("number", out var n) ? (int?)(double)n : null,
                Tags = Get<List<object>>(item, "tags")?.Cast<string>().ToArray() ?? new string[0],
                Values = Get<Dictionary<string, object>>(item, "values") ?? new Dictionary<string, object>(),
                X = at[0], Y = at[1], Z = at[2],
                Yaw = Math.Atan2(2 * (turn[0] * turn[2] + turn[3] * turn[1]), 1 - 2 * (turn[0] * turn[0] + turn[1] * turn[1])) * 180 / Math.PI,
                W = size?[0] ?? 0, H = size?[1] ?? 0, D = size?[2] ?? 0,
                Who = Get<List<object>>(marker, "who")?.Cast<string>().ToArray(),
                Loose = !shape && item.TryGetValue("physics", out var loose) && (bool)loose,
            };
        }

        public MapStandIn(Rig rig, List<MapThing> map)
        {
            host = rig.Host;
            this.map = map;
            homes = map.ToDictionary(t => t, t => (t.X, t.Y, t.Z));

            var module = rig.Module("mapoverlay.things", grant: "mapoverlay.things", label: "Switch doors and lights you built");
            thing = module.Thing<MapThing>("thing", t => true);
            thing.Position(t => new ScriptPosition((float)t.X, (float)t.Y, (float)t.Z, t.Yaw));
            thing.Property("name", t => ScriptValue.Of(t.Name)).WhenGone();
            thing.Property("kind", t => ScriptValue.Of(t.Kind));
            thing.Property("number", t => t.Number is int n ? ScriptValue.Of(n) : ScriptValue.Nil);
            thing.Property("tags", t => ScriptValue.Of(List(t.Tags.Select(ScriptValue.Of))));
            thing.Property("values", t =>
            {
                var table = new ScriptTable();
                foreach (var pair in t.Values)
                    table[pair.Key] = pair.Value is bool b ? ScriptValue.Of(b) : pair.Value is double d ? ScriptValue.Of(d)
                        : ScriptValue.Of((string)pair.Value);
                return ScriptValue.Of(table);
            });
            thing.Method("move_back", (t, call) =>
            {
                if (!t.Loose)
                {
                    call.Return(ScriptValue.Of(false), ScriptValue.Of("it isn't loose"));
                    return;
                }
                (t.X, t.Y, t.Z) = homes[t];
                t.MovedBack++;
                call.Return(ScriptValue.Of(true));
            });

            var area = module.Part<MapThing>("area");
            area.Event("entered");
            area.Event("left");
            area.Method("players", (t, call) => call.Return(ScriptValue.Of(
                List(inside.Where(i => i.Item1 == t && host.PlayerById(i.Item2) != null).Select(i => ScriptValue.PlayerWithId(i.Item2))))));
            area.Method("contains", (t, call) =>
            {
                var what = call.Args[0];
                if (what.AsPosition is ScriptPosition at) call.Return(ScriptValue.Of(Contains(t, at.X, at.Y, at.Z)));
                else if (what.PlayerId is uint id && host.PlayerById(id) is PlayerInfo p)
                    call.Return(ScriptValue.Of(p.HasPosition && Contains(t, p.X, p.Y, p.Z)));
                else if (what.Type == ScriptValueType.Object && host.ObjectPosition(what.ObjectKey) is Vec3 o)
                    call.Return(ScriptValue.Of(Contains(t, o.X, o.Y, o.Z)));
                else if (what.AsHandleOf(thing) is MapThing other)
                    call.Return(ScriptValue.Of(Contains(t, other.X, other.Y, other.Z)));
                else call.Error("area:contains wants a position, a player, a thing on the map or a spawned object");
            });

            var door = module.Part<MapThing>("door");
            door.Property("is_open", t => ScriptValue.Of(t.Open),
                (t, set) => { if (set.Flag(out var open)) t.Open = open; }, t => t.Open = false);

            thing.Add(area, t => t.Kind == "marker_box" || t.Kind == "marker_round" || t.Kind == "marker_ring" ? t : null);
            thing.Add(door, t => Doors.Contains(t.Kind) ? t : null);

            module.Function("named", call =>
            {
                var name = call.Args.Text(0);
                Give(call, t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
            });
            module.Function("tagged", call =>
            {
                var tag = call.Args.Text(0);
                Give(call, t => t.Tags.Contains(tag, StringComparer.OrdinalIgnoreCase));
            });
        }

        // The things found, those with the part asked for, numbered ones first and in number order.
        private void Give(ScriptCall call, Func<MapThing, bool> wanted)
        {
            var part = call.Args.OptPart(1, thing);
            call.Return(ScriptValue.Of(List(map.Where(t => wanted(t) && (part == null || thing.Has(t, part)))
                .OrderBy(t => t.Number ?? int.MaxValue).Select(t => ScriptValue.Of(thing, t)))));
        }

        private static ScriptTable List(IEnumerable<ScriptValue> values)
        {
            var table = new ScriptTable();
            int i = 0;
            foreach (var value in values) table[++i] = value;
            return table;
        }

        // A place as the marker sees it: x to its right, y above its floor, z the way it faces.
        private static (double X, double Y, double Z) Local(MapThing t, double x, double y, double z)
        {
            double yaw = t.Yaw * Math.PI / 180, dx = x - t.X, dz = z - t.Z;
            return (dx * Math.Cos(yaw) - dz * Math.Sin(yaw), y - t.Y, dx * Math.Sin(yaw) + dz * Math.Cos(yaw));
        }

        private static bool Contains(MapThing t, double x, double y, double z)
        {
            var p = Local(t, x, y, z);
            if (p.Y < 0 || p.Y > t.H) return false;
            if (t.Kind == "marker_round") return p.X * p.X + p.Z * p.Z <= t.W * t.W / 4;
            return t.Kind == "marker_box" && Math.Abs(p.X) <= t.W / 2 && Math.Abs(p.Z) <= t.D / 2;
        }

        private bool Counts(MapThing t, uint id)
        {
            if (t.Who == null && t.Kind == "marker_ring") return true;
            var who = t.Who ?? new[] { "foot" };
            return host.State(id, PlayerState.Seated) == true
                ? who.Any(w => w == "vehicles" || w == "planes" || w == "boats")
                : who.Contains("foot");
        }

        /// <summary>One look at where everybody is.</summary>
        public void Look()
        {
            foreach (var t in map.Where(t => t.Kind == "marker_box" || t.Kind == "marker_round"))
            {
                var now = host.Players().Where(p => p.HasPosition && Counts(t, p.Id) && Contains(t, p.X, p.Y, p.Z))
                    .Select(p => p.Id).ToList();
                foreach (var id in now)
                    if (inside.Add((t, id))) thing.Raise(t, "area.entered", ScriptValue.PlayerWithId(id), ScriptValue.Of(true));
                foreach (var gone in inside.Where(i => i.Item1 == t && !now.Contains(i.Item2)).ToList())
                {
                    inside.Remove(gone);
                    // As Map Overlay: nothing is told about somebody who has left the game.
                    if (host.PlayerById(gone.Item2) != null) thing.Raise(t, "area.left", ScriptValue.PlayerWithId(gone.Item2));
                }
            }
            // A ring has no inside: it hears who passes through it, and which way.
            foreach (var t in map.Where(t => t.Kind == "marker_ring"))
                foreach (var p in host.Players().Where(p => p.HasPosition))
                {
                    var to = Local(t, p.X, p.Y, p.Z);
                    if (last.TryGetValue((t, p.Id), out var from) && from.Z < 0 != to.Z < 0 && Counts(t, p.Id))
                    {
                        double part = from.Z / (from.Z - to.Z), x = from.X + (to.X - from.X) * part,
                            y = from.Y + (to.Y - from.Y) * part - t.W / 2;
                        if (x * x + y * y <= t.W * t.W / 4)
                            thing.Raise(t, "area.entered", ScriptValue.PlayerWithId(p.Id), ScriptValue.Of(from.Z < 0));
                    }
                    last[(t, p.Id)] = to;
                }
        }
    }
}
