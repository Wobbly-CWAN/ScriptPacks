using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using WobblyScript.Core;
using WobblyScript.GateTests;
using WobblyScriptUtilities;

namespace ScriptPacks.Tests
{
    /// <summary>
    /// A session with some players and one pack of <c>packs/</c>, its permissions allowed, with the real utilities module.
    /// A <c>map</c> of null means Map Overlay isn't installed, an empty one that it is and nothing is placed.
    /// </summary>
    internal sealed class Scene
    {
        public readonly Rig Rig = new Rig();
        public TestHost Host => Rig.Host;
        /// <summary>Null when the pack didn't start; <c>Rig.Last.Reason</c> says why.</summary>
        public readonly PackRuntime Pack;
        private readonly MapStandIn map;
        private readonly string mode;
        private readonly HashSet<uint> joined = new HashSet<uint>();

        public Scene(string pack, int players, List<MapThing> map)
        {
            foreach (var color in new[] { "blue", "red", "green", "yellow" })
                Add("number_board_" + color, SpawnRow.BoardKind);
            foreach (var prop in new[] { "foam_half_oblong", "football_large", "science_box", "burger" })
                Add(prop, SpawnRow.PropKind);
            foreach (var vehicle in new[] { "sports_car", "police_super_car", "speed_boat" })
                Add(vehicle, SpawnRow.VehicleKind);

            UtilitiesModule.Declare(Rig.Module(UtilitiesModule.Name, UtilitiesModule.Major));
            if (map != null) this.map = new MapStandIn(Rig, map);
            Expect.That(Rig.Reports.Count == 0, string.Join(" | ", Rig.Reports.Select(r => r.Error.Message)));

            Host.TeleportsNow = Host.TeleportsMove = true;
            for (uint id = 1; id <= players; id++) Join(id);

            var dir = Packs.Dir(pack);
            var info = Rig.Info(dir);
            var manifest = info.Manifest;
            Expect.That(manifest != null, pack + ": " + info.Reason);
            foreach (var permission in manifest.Permissions) Rig.Approved.Add(pack + "/" + permission);
            mode = pack + ":" + manifest.Modes[0].Id;
            Pack = Rig.Start(dir);
            Rig.Idle();
        }

        private void Add(string id, string kind) => Rig.Things.Add(Rig.Thing(id, kind, kind, id, id));

        /// <summary>Brings a player into the session, far from every place: a teleport that moves them shows.</summary>
        public void Join(uint id)
        {
            if (Host.PlayerById(id) == null) Host.AddPlayer(id, "P" + id, false);
            joined.Add(id);
            Put(id, 100 + 10 * id, 1, 100);
            Host.NewBody(id);
            Host.Looks[id] = new HoldLook(false, false, false);
            Host.BodyIds[id] = (int)id;
            Host.Sit(id, false);
        }

        public void Leave(uint id)
        {
            Host.RemovePlayer(id);
            Rig.S.PlayerGone(id);
        }

        public void Put(uint id, float x, float y, float z) => Host.Place(id, x, y, z);

        /// <summary>Starts the pack's game mode, as the host does.</summary>
        public void Start()
        {
            Expect.That(Pack != null, "the pack didn't start: " + Rig.Last.Reason);
            Rig.S.RequestMode(mode);
        }

        /// <summary>The host ends the mode.</summary>
        public void End()
        {
            Rig.S.RequestMode("none");
            Seconds(1);
        }

        public bool Running => Rig.S.ActiveMode != null;

        /// <summary>Lets time pass, a tenth of a second at a step.</summary>
        public void Seconds(double seconds)
        {
            double end = Host.Time + seconds - 0.01;
            while (Host.Time < end)
            {
                Host.Time += 0.1 - Rig.FrameSeconds;
                Rig.Frame();
                map?.Look();
            }
        }

        public void Until(Func<bool> done, double most, string what)
        {
            for (double t = 0; t < most && !done(); t += 0.5) Seconds(0.5);
            Expect.That(done(), "never: " + what + Said());
        }

        /// <summary>A banner with this text was shown.</summary>
        public void Heard(string text) => Expect.That(Host.Banners.Any(b => b.Text.Contains(text)), "no \"" + text + "\"" + Said());

        /// <summary>The last banners and errors, for a failure's text.</summary>
        public string Said() => " | " + string.Join(" / ", Host.Banners.Skip(Math.Max(0, Host.Banners.Count - 6)).Select(b => b.Text)) +
            " | " + Rig.LastErrors();

        public List<TestHost.TestObject> Alive(string kind) => Host.Objects.Values.Where(o => o.Alive && o.Row.Id == kind).ToList();

        /// <summary>The pack runs, and nothing was logged as an error or a warning.</summary>
        public void NoErrors()
        {
            Expect.Equal(PackState.Running, Pack.Info.State, "state" + Said());
            // A permission whose mod isn't installed is a warning, and the pack runs.
            var bad = Host.Logs.Where(l => (l.StartsWith("Error") || l.StartsWith("Warning"))
                && !(map == null && l.EndsWith("no installed module names the grant mapoverlay.things; ignored"))).ToList();
            Expect.That(bad.Count == 0, string.Join(" | ", bad));
        }

        /// <summary>No spawned thing or area, nobody held, everybody's own camera and colour, and no status line.</summary>
        public void NothingLeft()
        {
            Seconds(6);     // unused camera signs and status lines go a moment later
            Expect.Equal("", string.Join(" ", Host.Objects.Values.Where(o => o.Alive).Select(o => o.Row.Id)), "things left");
            Expect.Equal(0, Rig.S.Areas.Count, "areas left");
            foreach (var id in joined.Where(id => Host.PlayerById(id) != null))
            {
                Expect.That(!Rig.S.Anchors.Holds(id), "player " + id + " is still held");
                var view = Host.ViewCalls.LastOrDefault(c => c.StartsWith("view " + id + " "));
                Expect.That(view == null || view == "view " + id + " own", "camera: " + view);
                Expect.Equal(Host.Bodies[id].Default, Host.Bodies[id].Now, "colour of " + id);
                Expect.Equal(null, Host.Statuses.LastOrDefault(s => s.Id == id).Text, "status of " + id);
            }
            Expect.Equal(0, Host.Signs.Count, "camera signs left");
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
