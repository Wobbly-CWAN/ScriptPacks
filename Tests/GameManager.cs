using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using WobblyScript.Core;
using WobblyScript.GateTests;

namespace ScriptPacks.Tests
{
    // The game manager, beside three small stand-ins for game packs. The host is player 1.
    internal static partial class Program
    {
        private const string NoGame = "No game can start. The host needs to check the game packs";
        private const string NotAllowed = "The host has to allow Game Manager to start game modes";

        /// <summary>The manager alone. <paramref name="settings"/> are "id=value"; without others the pause is 0.</summary>
        private static Scene Manager(int players, params string[] settings)
        {
            var s = new Scene("game-manager", players, null);
            foreach (var setting in new[] { "pause=0" }.Concat(settings))
                s.Host.Settings["game-manager/" + setting.Split('=')[0]] = setting.Split('=')[1];
            return s;
        }

        // A pack with one game, which runs until the test or the host ends it.
        private static PackRuntime Game(Scene s, string id, string name, string onStart = "", string extra = "")
        {
            var pack = s.Rig.Start(Rig.Dir(id, "modes.register{ id = 'play', on_start = function() " + onStart + " end }",
                ", \"modes\": [{ \"id\": \"play\", \"name\": \"" + name + "\" }]" + extra));
            Expect.That(pack != null, id + " didn't start: " + s.Rig.Last.Reason);
            s.Rig.Idle();
            return pack;
        }

        private static PackRuntime[] Games(Scene s, params string[] names) =>
            names.Select(n => Game(s, n.ToLowerInvariant(), n)).ToArray();

        private static string Mode(Scene s) => s.Rig.S.ActiveMode?.Key ?? "none";

        private static void Pick(Scene s, string key, double seconds = 1)
        {
            s.Rig.S.RequestMode(key);
            s.Seconds(seconds);
        }

        private static void Plays(Scene s, string key) => s.Until(() => Mode(s) == key, 90, key);

        // The running game ends as a finished one.
        private static void Finish(Scene s, PackRuntime game)
        {
            s.Rig.Eval(game, "modes.stop('over')");
            s.Seconds(1);
        }

        private static int Told(Scene s, string text) => s.Host.Banners.Count(b => b.Text.Contains(text));

        private static int Boards(Scene s) =>
            s.Host.Objects.Values.Count(o => o.Alive && o.Row.Id.StartsWith("number_board_", StringComparison.Ordinal));

        // Everybody walks to the board of this colour. The circle is 5.5 m in front of it.
        private static void WalkTo(Scene s, string color)
        {
            var board = s.Alive("number_board_" + color).Single();
            double yaw = (board.Yaw + 180) * Math.PI / 180;
            foreach (var id in s.Host.PlayerList.ToList().Select(p => p.Id))
                s.Put(id, board.X - (float)(5.5 * Math.Sin(yaw)), board.Y, board.Z - (float)(5.5 * Math.Cos(yaw)));
        }

        // The game behind a colour in the vote's banner.
        private static string Choice(Scene s, string color) =>
            Regex.Match(Regex.Replace(s.Host.Banners.Last(b => b.Text.Contains("Blue")).Text, "<[^>]*>", ""), color + ": (\\w+)").Groups[1].Value;

        private static void UntilBoards(Scene s, int count) => s.Until(() => Boards(s) == count && Told(s, "Blue") > 0, 60, "boards");

        // Game, vote, game: the voted one starts, and the page's setting follows.
        [Case]
        private static void GMA()
        {
            var s = Manager(2);
            var games = Games(s, "Apples", "Bears", "Cars");
            s.Start();
            for (int round = 0; round < 2; round++)
            {
                UntilBoards(s, 3);
                s.Seconds(6);
                var voted = Choice(s, "Red").ToLowerInvariant();
                WalkTo(s, "red");
                Plays(s, voted + ":play");
                s.Heard("Next: " + Choice(s, "Red"));
                Expect.Equal(voted + ":play", s.Host.ModeKeys.Last(), "the setting");
                s.Seconds(6);
                Expect.Equal(0, Boards(s), "boards left");
                Finish(s, games.Single(g => g.Info.Id == voted));
                s.Host.Banners.Clear();
            }
            s.NoErrors();
        }

        // A game that refuses and one that fails are each left out, and are back after a finished game.
        [Case]
        private static void GMB()
        {
            var s = Manager(2, "choose=turns");
            var apples = Game(s, "apples", "Apples");
            Game(s, "bears", "Bears", "return false, 'nobody here'");
            Game(s, "cars", "Cars", "error('boom')");
            s.Start();
            Plays(s, "apples:play");
            Finish(s, apples);
            s.Seconds(40);
            Expect.Equal("apples:play", Mode(s), "after the two that can't start");
            s.Heard("Bears can't be played now: nobody here");
            s.Heard("Cars can't be played now: it has an error");
            Expect.Equal(1, Told(s, "Next: Bears"), "bears tried");
            Expect.Equal(1, Told(s, "Next: Cars"), "cars tried");
            Finish(s, apples);
            s.Seconds(20);
            Expect.Equal(2, Told(s, "Next: Bears"), "bears is back" + s.Said());
        }

        // No game can start: one try each, the reason, and no circle. "Next game" tries them all again.
        [Case]
        private static void GMC()
        {
            var s = Manager(2, "choose=turns");
            Game(s, "apples", "Apples", "return false, 'no'");
            Game(s, "bears", "Bears", "return false, 'no'");
            s.Start();
            s.Seconds(120);
            Expect.Equal("none", Mode(s), "mode");
            Expect.Equal(2, Told(s, "Next: "), "tries");
            s.Heard("Bears can't be played now: no");
            s.Heard(NoGame);
            Expect.That(s.Host.Feeds.Any(f => f.Contains(NoGame)), "the host reads why");
            Pick(s, "game-manager:next", 60);
            Expect.Equal(4, Told(s, "Next: "), "tries after the host asked again");
        }

        // The host has the last word: during a game, during the vote, and with "None".
        [Case]
        private static void GMD()
        {
            var s = Manager(2);
            var games = Games(s, "Apples", "Bears", "Cars");
            Pick(s, "apples:play");
            Pick(s, "bears:play", 60);
            Expect.Equal("bears:play", Mode(s), "the host's pick stays");
            Expect.Equal(0, Told(s, "Next: "), "the manager started something");

            Finish(s, games[1]);
            UntilBoards(s, 3);
            Pick(s, "cars:play", 8);
            Expect.Equal("cars:play", Mode(s), "picked during the vote");
            Expect.Equal(0, Boards(s), "boards left");

            Pick(s, "none", 60);
            Expect.Equal("none", Mode(s), "None during a game");
            Pick(s, "game-manager:next");
            UntilBoards(s, 3);
            Pick(s, "none", 60);
            Expect.Equal("none", Mode(s), "None during the vote");
            Expect.Equal(0, Boards(s), "boards left");

            // A game the host starts by hand is followed by the vote again.
            Pick(s, "apples:play");
            Finish(s, games[0]);
            UntilBoards(s, 3);
            s.NoErrors();
        }

        // Too few players: the manager waits and says so, and goes on when there are enough.
        [Case]
        private static void GME()
        {
            var s = Manager(1, "choose=turns");
            Games(s, "Apples");
            s.Host.NoToolkit.Add(1);
            s.Start();
            s.Seconds(30);
            Expect.Equal("game-manager:next", Mode(s), "waiting");
            s.Heard("Waiting for players: 1 of 2");
            s.Host.NoToolkit.Clear();
            s.Rig.Eval(s.Pack, "players.status('x')");
            s.Join(2);
            s.Seconds(5);                               // between "enough players" and the game's start
            Expect.Equal("game-manager:next", Mode(s), "before the game");
            Expect.Equal(null, s.Host.Statuses.LastOrDefault(l => l.Id == 2).Text, "the status line stays");
            Plays(s, "apples:play");
            s.NoErrors();
        }

        // "In turn": by name, round and round, also after "skip" and when the last game's pack is gone.
        [Case]
        private static void GMF()
        {
            var s = Manager(2, "choose=turns");
            var games = Games(s, "Cars", "Apples", "Bears");
            s.Start();
            Plays(s, "apples:play");
            Finish(s, games[1]);
            Plays(s, "bears:play");
            Pick(s, "game-manager:next");              // skips the bears
            Plays(s, "cars:play");
            Finish(s, games[0]);
            Plays(s, "apples:play");
            games[1].Stop("test", true);
            Pick(s, "game-manager:next");
            Plays(s, "bears:play");
        }

        // The permission is missing, or taken back during a game: one text, and no circle.
        [Case]
        private static void GMG()
        {
            var s = Manager(2, "choose=turns");
            var games = Games(s, "Apples", "Bears");
            Pick(s, "apples:play");
            s.Rig.Approved.Remove("game-manager/modes.start");
            Finish(s, games[0]);
            s.Seconds(60);
            Expect.Equal("none", Mode(s), "after the game");
            Expect.Equal(1, Told(s, NotAllowed), "told after the game");

            Pick(s, "game-manager:next", 60);
            Expect.Equal("none", Mode(s), "after Next game");
            Expect.Equal(2, Told(s, NotAllowed), "told after Next game");
            Expect.Equal(1, Told(s, "Next: "), "tries");
        }

        [Case]
        private static void GMH()
        {
            var s = Manager(2, "choose=turns", "pause=60");
            Games(s, "Apples");
            s.Seconds(10);
            s.Heard("Welcome, Alice!\nNo game is running right now");
            Pick(s, "apples:play");
            s.Join(3);
            s.Seconds(10);
            s.Heard("Welcome, P3!\nNow playing: Apples");
            s.Join(4);
            s.Seconds(3);
            s.Leave(4);
            s.Seconds(10);
            Expect.Equal(0, Told(s, "Welcome, P4"), "somebody who left");
            Pick(s, "game-manager:next");
            s.Join(5);
            s.Seconds(12);
            s.Heard("Welcome, P5!\nThe next game is being chosen");
            s.NoErrors();

            s = Manager(2, "welcome=false");
            s.Join(3);
            s.Seconds(20);
            Expect.Equal(0, Told(s, "Welcome, P3"), "switched off");
        }

        // The hour and weather of the break stay for the next game, unless that sets its own.
        [Case]
        private static void GMI()
        {
            var s = Manager(2, "choose=turns", "hour=19", "weather=chance");
            var apples = Game(s, "apples", "Apples");
            s.Rig.Approved.Add("bears/world.weather");
            var bears = Game(s, "bears", "Bears", "world.set_hour(8)", ", \"permissions\": [\"world.weather\"]");
            s.Start();
            Plays(s, "apples:play");
            s.Seconds(5);
            Expect.Equal(19.0, Math.Floor(s.Host.HourNow.Value), "the hour stays");
            Expect.Equal(1, s.Host.WeatherSets.Count, "weather changes");
            Finish(s, apples);
            Plays(s, "bears:play");
            s.Seconds(5);
            Expect.Equal(8.0, Math.Floor(s.Host.HourNow.Value), "the game's own hour");
            Finish(s, bears);
            Plays(s, "apples:play");
            Expect.Equal(19.0, Math.Floor(s.Host.HourNow.Value), "the break's hour again");
            s.NoErrors();
        }

        // The real football with one player says why it can't start, and is left out.
        [Case]
        private static void GMJ()
        {
            var s = Manager(1, "choose=turns", "min_players=1");
            Games(s, "Apples");
            var dir = Packs.Dir("football");
            foreach (var permission in Rig.Info(dir).Manifest.Permissions) s.Rig.Approved.Add("football/" + permission);
            s.Rig.Start(dir);
            s.Rig.Idle();
            Pick(s, "football:football");
            Plays(s, "apples:play");
            s.Heard("Football can't be played now: Football needs two players");
            Expect.Equal(0, Told(s, "Next: Football"), "tried again");
        }

        // No game installed or ticked.
        [Case]
        private static void GMK()
        {
            var s = Manager(2);
            s.Start();
            s.Seconds(30);
            Expect.Equal("none", Mode(s), "mode");
            Expect.Equal(1, Told(s, NoGame), "told");
            s.NoErrors();
        }

        // One game only: no vote, and it's played again.
        [Case]
        private static void GML()
        {
            var s = Manager(2, "pause=15");
            var apples = Game(s, "apples", "Apples");
            s.Start();
            s.Seconds(12);
            Expect.Equal("game-manager:next", Mode(s), "the pause");
            s.Heard("The next game starts in 15 seconds");
            Plays(s, "apples:play");
            Finish(s, apples);
            Plays(s, "apples:play");
            Expect.Equal(0, Told(s, "Which game next?"), "a vote");
            s.NoErrors();
        }

        // The last player but the host leaves during the vote: nothing starts, and no game is blamed.
        [Case]
        private static void GMM()
        {
            var s = Manager(2, "pause=15");
            Games(s, "Apples", "Bears");
            s.Start();
            s.Seconds(1);
            s.Heard("Vote for the next game in 15 seconds");
            UntilBoards(s, 2);
            s.Leave(2);
            s.Until(() => s.Host.Statuses.Any(l => l.Text == "Waiting for players: 1 of 2"), 60, "waiting");
            Expect.Equal("game-manager:next", Mode(s), "mode");
            Expect.Equal(0, Boards(s), "boards left");
            s.Join(3);
            s.Host.Banners.Clear();
            UntilBoards(s, 2);
            s.Until(() => Mode(s).EndsWith(":play", StringComparison.Ordinal), 60, "a game");
            Expect.Equal(0, Told(s, "can't be played"), "blamed");
            s.NoErrors();
        }

        // A mode that fails at its start, twice.
        [Case]
        private static void GMN()
        {
            var s = Manager(2, "choose=turns");
            Game(s, "apples", "Apples", "error('boom')");
            var bears = Game(s, "bears", "Bears");
            s.Start();
            Plays(s, "bears:play");
            Finish(s, bears);
            s.Seconds(40);
            Expect.Equal("bears:play", Mode(s), "mode");
            Expect.Equal(2, Told(s, "Next: Apples"), "tries" + s.Said());
            Expect.Equal(2, Told(s, "Apples can't be played now: it has an error"), "told");
        }

        // The scripts are loaded anew during a game and during the vote.
        [Case]
        private static void GMO()
        {
            var s = Manager(2);
            var apples = Games(s, "Apples", "Bears")[0];
            Pick(s, "apples:play");
            s.Pack.Stop("reload", true);
            var manager = s.Rig.Start(Packs.Dir("game-manager"));
            s.Rig.Idle();
            Finish(s, apples);
            UntilBoards(s, 2);

            s.Rig.S.UnloadAll("reload");
            s.Seconds(6);
            Expect.Equal(0, Boards(s), "boards left");
            Expect.Equal("none", Mode(s), "mode");
            s.Rig.Start(Packs.Dir("game-manager"));
            apples = Games(s, "Apples", "Bears")[0];
            Pick(s, "apples:play");
            s.Host.Banners.Clear();
            Finish(s, apples);
            UntilBoards(s, 2);
        }

        // At most four games in a vote, and the last one isn't among them; "By chance" has no vote.
        [Case]
        private static void GMP()
        {
            var s = Manager(2);
            var games = Games(s, "Apples", "Bears", "Cars", "Dogs", "Eels", "Frogs");
            Pick(s, "apples:play");
            Finish(s, games[0]);
            for (int vote = 0; vote < 8; vote++)
            {
                UntilBoards(s, 4);
                var offered = new[] { "Blue", "Red", "Green", "Yellow" }.Select(c => Choice(s, c)).ToList();
                Expect.That(!offered.Contains("Apples") && offered.Distinct().Count() == 4, string.Join(" ", offered));
                Pick(s, "apples:play");
                s.Seconds(12);
                s.Host.Banners.Clear();
                Finish(s, games[0]);
            }

            s = Manager(2, "choose=chance");
            games = Games(s, "Apples", "Bears", "Cars", "Dogs");
            s.Start();
            string last = null;
            for (int round = 0; round < 12; round++)
            {
                s.Until(() => Mode(s).EndsWith(":play", StringComparison.Ordinal), 60, "a game");
                Expect.That(Mode(s) != last, "twice in a row: " + last);
                last = Mode(s);
                Finish(s, games.Single(g => g.Info.Id + ":play" == last));
            }
            Expect.Equal(0, s.Host.Objects.Count, "things made");
            s.NoErrors();
        }

        // The four real modes on the football map, in turn. Two find no markers of their own, and Roleplaying has no end.
        [Case]
        private static void GMQ()
        {
            var s = new Scene("game-manager", 2, MapStandIn.Load("football.wobblymap"));
            s.Host.Settings["game-manager/choose"] = "turns";
            foreach (var id in new[] { "football", "hide-and-seek", "race", "roleplaying" })
            {
                var dir = Packs.Dir(id);
                foreach (var permission in Rig.Info(dir).Manifest.Permissions) s.Rig.Approved.Add(id + "/" + permission);
                s.Rig.Start(dir);
            }
            s.Rig.Idle();
            Pick(s, "football:football");
            Finish(s, s.Rig.S.ActiveMode.Pack);
            Plays(s, "roleplaying:town");
            s.Heard("Hide and seek can't be played now: the host can read why");
            s.Heard("Race can't be played now: The race needs a marker with the tag start");
            Expect.That(s.Host.Feeds.Any(f => f.Contains("needs this marker too: Seeker waits")), "the host reads the whole reason");
            Expect.Equal(1, Told(s, "The next game starts in"), "breaks: none after a game that didn't start");
            s.Seconds(19 * 60);
            Expect.Equal("roleplaying:town", Mode(s), "before its time is up");
            s.Seconds(90);
            s.Heard("Time is up for this game");
            Plays(s, "football:football");
        }

        // A game the host has picked has no time limit, also when the manager had started the same one before.
        [Case]
        private static void GMR()
        {
            var s = Manager(2, "choose=turns", "longest=5");
            Games(s, "Apples", "Bears");
            s.Start();
            Plays(s, "apples:play");
            Pick(s, "bears:play");
            Pick(s, "apples:play", 900);
            Expect.Equal("apples:play", Mode(s), "the host's pick");
            Expect.Equal(1, Told(s, "Next: "), "started by the manager");

            s = Manager(2, "choose=turns", "longest=0");
            Games(s, "Apples", "Bears");
            s.Start();
            Plays(s, "apples:play");
            s.Seconds(3600);
            Expect.Equal("apples:play", Mode(s), "no limit");
            Expect.Equal(1, Told(s, "Next: "), "started by the manager without a limit");
        }

        // No game can start with one player: tried again when a second one joins, but not after the host picked "None".
        [Case]
        private static void GMS()
        {
            foreach (bool none in new[] { false, true })
            {
                var s = Manager(1, "choose=turns", "min_players=1");
                Game(s, "apples", "Apples", "if #players.all() < 2 then return false, 'Apples needs two players' end");
                s.Start();
                s.Seconds(60);
                Expect.Equal("none", Mode(s), "alone");
                s.Heard(NoGame);
                if (none)
                {
                    Pick(s, "game-manager:next");
                    Pick(s, "none");
                }
                s.Join(2);
                s.Seconds(60);
                Expect.Equal(none ? "none" : "apples:play", Mode(s), "with a second player");
            }

            // The host has picked a game that can start, and then "None": nobody who joins changes that.
            var t = Manager(1, "choose=turns", "min_players=1");
            Game(t, "apples", "Apples", "return false, 'no'");
            t.Start();
            t.Seconds(60);
            Game(t, "bears", "Bears");
            Pick(t, "bears:play");
            t.Join(2);
            t.Seconds(60);
            Expect.Equal("bears:play", Mode(t), "the host's game");
            Expect.Equal(0, Told(t, "Next: Bears"), "the manager interrupted it");
            Pick(t, "none");
            t.Join(3);
            t.Seconds(60);
            Expect.Equal("none", Mode(t), "the host's None");
        }

        // No room for the boards: the players read why there's no vote.
        [Case]
        private static void GMT()
        {
            var s = Manager(2);
            Games(s, "Apples", "Bears");
            for (int i = 0; i < 20; i++) s.Host.SpawnAnswers.Enqueue("blocked");
            s.Start();
            s.Until(() => Mode(s).EndsWith(":play", StringComparison.Ordinal), 60, "a game");
            s.Heard("The boards can't be placed here. The next game is chosen by chance");
            s.Heard("Next: ");
        }

        // The host is dead when the game should start: it waits, and the game isn't left out.
        [Case]
        private static void GMU()
        {
            var s = Manager(2);
            Game(s, "apples", "Apples", "if not players.all()[1].position then return false, 'no host' end");
            s.Start();
            s.Seconds(4);
            s.Host.Place(1, 0, 0, 0, false);
            s.Seconds(15);
            Expect.Equal("game-manager:next", Mode(s), "waiting for the host");
            s.Put(1, 0, 0, 0);
            Plays(s, "apples:play");
            Expect.Equal(0, Told(s, "can't be played"), "blamed");

            s = Manager(2);
            Games(s, "Apples", "Bears");
            s.Host.Place(1, 0, 0, 0, false);
            s.Start();
            s.Seconds(15);
            s.Put(1, 0, 0, 0);
            UntilBoards(s, 2);
        }

        // A game that fails after it has been played is followed by the break like any other.
        [Case]
        private static void GMV()
        {
            var s = Manager(2, "choose=turns", "pause=15");
            Game(s, "apples", "Apples", "task.wait(60) error('boom')");
            Games(s, "Bears");
            s.Start();
            Plays(s, "apples:play");
            s.Seconds(90);
            Expect.Equal(2, Told(s, "The next game starts in"), "a break after the failed game");
        }

        // After "No game can start", the host's "Next game" begins with its break again.
        [Case]
        private static void GMX()
        {
            var s = Manager(2, "choose=turns", "pause=15");
            Game(s, "apples", "Apples", "return false, 'no'");
            s.Start();
            s.Seconds(60);
            s.Heard(NoGame);
            Pick(s, "game-manager:next");
            Expect.Equal(2, Told(s, "The next game starts in"), "breaks");
        }

        // A game that is over because its time is up has been played: one that was refused before is tried again.
        [Case]
        private static void GMW()
        {
            var s = Manager(2, "choose=turns", "longest=5");
            Game(s, "apples", "Apples", "if not asked then asked = true return false, 'not yet' end");
            Games(s, "Bears");
            s.Start();
            Plays(s, "bears:play");
            s.Seconds(5 * 60);
            Plays(s, "apples:play");
            s.Heard("Time is up for this game");
        }
    }
}
