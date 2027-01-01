-- Game Manager: keeps a game night going. When a game is over, the players choose the next one, and new players are
-- told what is going on. It runs whatever game mode is on.
--
-- How to use it: tick this pack and the packs with the games in the Custom Multiplayer Game window, allow what they
-- ask for, and pick "Next game" as the starting game mode. For the vote, stand on flat, open ground: the boards need
-- 28 by 20 m in front of you. Pick another game mode, or "None", at any time: the manager doesn't undo your choice.
--
-- The top of this file runs as long as the pack is ticked. The mode "Next game" at the bottom is the break between two
-- games: a pause, the vote, and the start of the winner. As a mode, it ends when the host picks something else, and its
-- boards go with it.
local utilities = use("utilities")

local OWN = "game-manager"
local NO_GAME = "No game can start. The host needs to check the game packs"
local last            -- the id of the game that was on last
local note            -- why the last one couldn't be played, still to be told
local refused = false -- the last one didn't start, so the next follows without a break
local broken = {}     -- games that couldn't be played since the last one that could, by id
local stuck = false   -- no game could start: the next player who joins may change that
local over_at         -- when the time of the game this pack has started is up

local function can_play(mode)
  return mode.pack ~= OWN and not broken[mode.id]
end

local function playable()
  local games = {}
  for _, mode in ipairs(modes.all()) do
    if can_play(mode) then table.insert(games, mode) end
  end
  return games
end

local function tell_note()
  if note then players.banner(note) end
  note = nil
end

local function running()
  for _, mode in ipairs(modes.all()) do
    if mode.is_running then return mode end
  end
end

-- What is on right now, for somebody who joins.
local function now()
  local mode = running()
  if not mode then return "No game is running right now" end
  return mode.pack == OWN and "The next game is being chosen" or "Now playing: " .. mode.name
end

-- This also runs for everyone who is there when the pack loads.
players.joined:connect(function(player)
  if not settings.welcome then return end
  task.wait(8)                                          -- the game's own messages first
  if player.is_valid then player:banner("Welcome, " .. player.name .. "!\n" .. now()) end
end)

-- Some games need more players than were there.
players.joined:connect(function()
  if stuck and not running() then modes.start(OWN .. ":next") end
end)

-- Some games have no end of their own, such as Roleplaying. A game the host has picked goes on as long as the host likes.
task.every(5, function()
  if over_at and time.now() > over_at and modes.start(OWN .. ":next") then
    broken = {}                                         -- it has been played, so all are tried again
    players.banner("Time is up for this game")
  end
end)

-- "Next game" itself has ended. When it stopped by itself, the players are told why.
local function break_ended(how, why)
  if how == "switched" or how == "stopped" then return end      -- the host, or another script, chose something
  tell_note()
  players.banner(how == "failed" and "Next game stopped because of an error" or why)
end

-- how: "finished", "refused" (it didn't start), "failed" (an error), "switched" or "stopped" (somebody chose).
modes.ended:connect(function(mode, how, why)
  if mode.pack == OWN then return break_ended(how, why) end
  last, stuck, over_at, refused = mode.id, false, nil, how == "refused"
  if how == "switched" or how == "stopped" then return end      -- somebody has chosen already
  if how == "finished" then
    broken, note = {}, nil
  else
    broken[mode.id] = true
    if how == "failed" then why = "it has an error"
    elseif #why > 44 then why = "the host can read why" end      -- a banner has four short lines; the host's feed has it all
    note = mode.name .. " can't be played now: " .. why
  end
  local ok, problem = modes.start(OWN .. ":next")
  if not ok and problem == "not allowed" then
    players.banner("The host has to allow Game Manager to start game modes")
  end
end)

-- The hour and the weather for the time between games. "keep" leaves them on when this mode ends, so they stay for
-- the next game, unless that game sets its own.
local function change_world()
  if settings.hour ~= "leave" then world.set_hour(tonumber(settings.hour), { keep = true }) end
  if settings.weather == "chance" then
    local all = world.weathers()
    if #all > 0 then world.set_weather(all[math.random(#all)], { keep = true }) end
  end
end

-- The first game after the last one in the list of all modes, which is sorted by name.
local function in_turn()
  local all = modes.all()
  local at = 0
  for i, mode in ipairs(all) do
    if mode.id == last then at = i end
  end
  for step = 0, #all - 1 do
    local mode = all[(at + step) % #all + 1]
    if can_play(mode) then return mode end
  end
end

-- One of the games, by the host's setting. games has at least one.
local function choose(games)
  if settings.choose == "turns" then return in_turn() end
  -- Four at most, in a new order each time. The last game only comes back when there are few.
  local picked = {}
  while #games > 0 and #picked < 4 do
    local game = table.remove(games, math.random(#games))
    if game.id ~= last or #games + #picked < 3 then table.insert(picked, game) end
  end
  if settings.choose == "chance" or #picked == 1 then return picked[1] end
  local names = {}
  for i, game in ipairs(picked) do names[i] = game.name end
  local winner, why = utilities.vote("Which game next?", names, { seconds = settings.vote_seconds })
  if winner then return picked[winner] end
  if why ~= "nobody voted" then players.banner("The boards can't be placed here. The next game is chosen by chance") end
  return picked[math.random(#picked)]
end

local function enough_players()
  return #players.all() >= settings.min_players
end

local function wait_for_players()
  while not enough_players() do
    players.status("Waiting for players: " .. #players.all() .. " of " .. settings.min_players)
    task.wait(2)
  end
  players.status(nil)
end

-- The vote and most games begin where the host stands, and somebody who died has no place for a moment.
local function wait_for_host()
  while not players.all()[1].position do task.wait(1) end
end

local function pause()
  if settings.pause == 0 then return end
  local what = (settings.choose == "vote" and #playable() > 1) and "Vote for the next game" or "The next game starts"
  players.banner(what .. " in " .. settings.pause .. " seconds")
  task.wait(settings.pause)
end

local function no_game_left()
  broken, stuck = {}, true                              -- the next time, all are tried again
  return NO_GAME
end

modes.register{ id = "next", on_start = function()
  local at_once = refused                               -- nothing was played, so there's no second break
  stuck, refused = false, false
  if #playable() == 0 then return false, no_game_left() end
  tell_note()
  if not at_once then
    change_world()
    pause()
  end
  while true do
    wait_for_players()
    wait_for_host()
    local games = playable()                            -- a pack may have stopped in the meantime
    if #games == 0 then return modes.stop(no_game_left()) end
    local game = choose(games)
    players.banner("Next: " .. game.name)
    task.wait(8)                                        -- a banner may still be ahead of it in the queue
    wait_for_host()
    if enough_players() then                            -- if somebody has left since the vote, wait again
      local ok, why = modes.start(game.id)
      if ok then
        if settings.longest > 0 then over_at = time.now() + settings.longest * 60 end
        return                                          -- this mode ends when the game starts
      end
      if why == "not allowed" then return modes.stop("The host has to allow Game Manager to start game modes") end
      task.wait(2)                                      -- another script is starting a mode, or the game's pack has stopped
    end
  end
end }
