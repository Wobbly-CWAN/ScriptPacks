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
local last            -- the id of the game that was on last
local note            -- why the last one couldn't be played, still to be told
local broken = {}     -- games that couldn't be played since the last one that could, by id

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

-- What is on right now, for somebody who joins.
local function now()
  for _, mode in ipairs(modes.all()) do
    if mode.is_running then
      return mode.pack == OWN and "The next game is being chosen" or "Now playing: " .. mode.name
    end
  end
  return "No game is running right now"
end

-- This also runs for everyone who is there when the pack loads.
players.joined:connect(function(player)
  if not settings.welcome then return end
  task.wait(8)                                          -- the game's own messages first
  if player.is_valid then player:banner("Welcome, " .. player.name .. "!\n" .. now()) end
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
  last = mode.id
  if how == "switched" or how == "stopped" then return end      -- somebody has chosen already
  if how == "finished" then
    broken, note = {}, nil
  else
    broken[mode.id] = true
    note = mode.name .. " can't be played now: " .. (how == "refused" and why or "it has an error")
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
  local winner = utilities.vote("Which game next?", names, { seconds = settings.vote_seconds })
  return picked[winner or math.random(#picked)]         -- nobody voted: by chance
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

local function announce_pause()
  if settings.pause == 0 then return end
  local what = (settings.choose == "vote" and #playable() > 1) and "Vote for the next game" or "The next game starts"
  players.banner(what .. " in " .. settings.pause .. " seconds")
end

modes.register{ id = "next", on_start = function()
  if #playable() == 0 then
    broken = {}                                         -- the next time the host picks "Next game", all are tried again
    return false, "No game can start. The host needs to check the game packs"
  end
  tell_note()
  change_world()
  announce_pause()
  task.wait(settings.pause)
  while true do
    wait_for_players()
    local games = playable()                            -- a pack may have stopped in the meantime
    if #games == 0 then return modes.stop("No game can start. The host needs to check the game packs") end
    local game = choose(games)
    players.banner("Next: " .. game.name)
    task.wait(8)                                        -- a banner may still be ahead of it in the queue
    if enough_players() then                            -- if somebody has left since the vote, wait again
      local ok, why = modes.start(game.id)
      if ok then return end                             -- this mode ends when the game starts
      if why == "not allowed" then
        return modes.stop("The host has to allow Game Manager to start game modes")
      elseif why == "still busy, try again in a moment" then
        task.wait(2)                                    -- another script is starting a mode
      else
        broken[game.id] = true
      end
    end
  end
end }
