-- Football: Red against Blue with a big ball. Five goals win, and the game ends on a podium.
--
-- How to play: stand in the middle of a flat, open place, about 30 x 50 m, and look towards one of the goals to be. Then
-- switch the mode on under pause > Mods. Flags mark the goals and the corners.
--
-- For a pitch of your own, place these markers with Map Overlay:
--   "Match ball"              where the ball drops in. A loose ball of yours with this name is used instead of ours
--   "Red goal", "Blue goal"   box markers, one in each goal, facing the middle: 3 m deep or more and 6 m high. The middle of
--                              the ball has to get inside, and that is 2 m above the ground
--   "Field"                   a box marker around the whole pitch, at least 15 m high: outside it the ball is out
--   "Red start", "Blue start" where the teams kick off; several of each are fine
--   "Field corner"            optional, one in each corner: gets a flag
--   "Podium"                  optional, flat ground with about 12 m free in front and behind, facing the camera
--
-- Players without mods see all of it but the markers: the ball, the flags, and each team's goals on a board beside its goal.

local utilities = use("utilities")
local things = use("mapoverlay.things")                -- nil without Map Overlay

local GOALS = 5
local STALE_SECONDS = 120                              -- no goal for so long: the ball goes back to the middle
local DROP = 5                                         -- the ball drops in from so high: nobody can stand in its place
local NEEDED = { "Blue goal", "Blue start", "Field", "Match ball", "Red goal", "Red start" }
local AREAS = { ["Blue goal"] = "area", ["Red goal"] = "area", ["Field"] = "area" }

local function positions(list)
  local result = {}
  for i, thing in ipairs(list) do result[i] = thing.position end
  return result
end

-- The pitch the host built. nil without any of its markers; nil and why when only some are there.
local function built_pitch()
  if not things then return end
  local found, missing = {}, {}
  for _, name in ipairs(NEEDED) do
    found[name] = things.named(name, AREAS[name])
    if #found[name] == 0 then table.insert(missing, name) end
  end
  if #missing == #NEEDED then return end
  if #missing > 0 then return nil, "Football needs these markers too: " .. table.concat(missing, ", ") end
  local red, blue, ball = found["Red goal"][1], found["Blue goal"][1], found["Match ball"][1]
  return {
    middle = ball.position, ball = not ball.kind:find("^marker_") and ball or nil,
    field = found["Field"][1].area, podium = (things.named("Podium")[1] or ball).position,
    goals = { Red = red.area, Blue = blue.area },
    boards = { Red = red.position:right(5), Blue = blue.position:right(5) },
    starts = { Red = found["Red start"], Blue = found["Blue start"] },
    flags = positions(things.named("Field corner")),
  }
end

-- A pitch of 24 x 40 m around a place. Red's goal is behind it, Blue's ahead.
local function pitch_around(middle)
  local red, blue = middle:forward(-18), middle:forward(18):facing(middle.yaw + 180)
  local flags = {}
  for _, goal in ipairs({ red, blue }) do
    for _, side in ipairs({ -12, -3.7, 3.7, 12 }) do table.insert(flags, goal:right(side)) end
  end
  return {
    middle = middle, podium = middle, field = areas.box(middle:offset(0, -3, 0), 26, 40, 44),
    goals = { Red = areas.box(red:offset(0, -1, 0), 7, 9, 3), Blue = areas.box(blue:offset(0, -1, 0), 7, 9, 3) },
    boards = { Red = red:right(5.5), Blue = blue:right(5.5) },
    starts = { Red = { middle:forward(-9) }, Blue = { blue:forward(9) } },
    flags = flags,
  }
end

modes.register{ on_start = function()
  if #players.all() < 2 then return false, "Football needs two players" end
  local pitch, why = built_pitch()
  if why then return false, why end
  if not pitch then
    local here = players.all()[1].position             -- the host
    if not here then return false, "wait until you're back on your feet" end
    pitch = pitch_around(here)
  end

  local function new_team(name, paint, board_kind)
    return { name = name, color = paint, players = {}, goals = 0, goal = pitch.goals[name], starts = pitch.starts[name],
      board = world.spawn(board_kind, pitch.boards[name], { respawn = true }) }
  end
  local red = new_team("Red", color.red, "number_board_red")
  local blue = new_team("Blue", color.blue, "number_board_blue")
  local drop = pitch.middle:offset(0, DROP, 0)
  local ball = pitch.ball or world.spawn("football_large", drop, { respawn = true })
  if not (red.board and blue.board and ball) then return false, "the boards or the ball can't be placed; the log says why" end
  for _, place in ipairs(pitch.flags) do world.spawn("flag", place, { anchored = true, respawn = true }) end

  local function show_score()
    red.board.number, blue.board.number = red.goals, blue.goals
    players.status("Red " .. red.goals .. " : " .. blue.goals .. " Blue. " .. GOALS .. " goals win")
  end

  local function put_in(team, player)
    table.insert(team.players, player)
    player:tint(team.color)
  end
  local function team_of(player)
    for _, team in ipairs({ red, blue }) do
      for i, member in ipairs(team.players) do
        if member == player then return team, i end
      end
    end
  end
  local function tell(player)
    local team = team_of(player)
    if not team then return end                        -- left in the meantime
    -- With the name: two players in split screen read each other's banners.
    player:banner(player.name .. ": You are " .. team.name .. "! Kick the ball into the goal with the " ..
      (team == red and "blue" or "red") .. " board")
  end

  local playing = false
  players.joined:connect(function(player)              -- also runs for everyone already here
    local team = #red.players <= #blue.players and red or blue
    put_in(team, player)
    if playing then
      players.teleport(team.starts, { player })
      task.wait(5)                                     -- a joiner still sees the loading picture
    end
    tell(player)
  end)
  players.respawned:connect(function(player)           -- the game puts them at a bus stop, maybe far away
    local team = team_of(player)
    if playing and team then players.teleport(team.starts, { player }) end
  end)
  players.left:connect(function(player)
    local team, i = team_of(player)
    if team then table.remove(team.players, i) end
  end)

  local function line_up()
    local big, small = red, blue
    if #blue.players > #red.players then big, small = blue, red end
    while #big.players > #small.players + 1 do
      local player = table.remove(big.players)
      put_in(small, player)
      tell(player)
    end
    players.teleport(red.starts, red.players)
    players.teleport(blue.starts, blue.players)
  end

  local ball_due = pitch.ball ~= nil                   -- the ball has to go back to the middle; a placed one may lie in a goal
  local function put_back()
    if pitch.ball then return ball:move_back() end
    return ball:teleport(drop)
  end

  local function goal_for(team)
    team.goals = team.goals + 1
    show_score()
    players.banner("Goal for " .. team.name .. "!")
    task.wait(4)
    if team.goals == GOALS then return end
    line_up()
    ball_due = true
  end

  task.wait(1)                                         -- players.joined has now run for everyone here
  playing = true
  show_score()
  line_up()
  local last_inside, last_kick_off = time.now(), time.now()
  while red.goals < GOALS and blue.goals < GOALS do
    if #players.all() < 2 then return modes.stop("Only one player is left") end
    if not ball.position then                          -- the game took it: it comes back by itself
      last_inside = time.now()
    elseif ball_due then
      ball_due = not put_back()
      last_inside, last_kick_off = time.now(), time.now()
      if ball_due then
        players.banner("Clear the middle, the ball is coming")   -- shown once in 10 seconds, however often it's asked
        task.wait(0.4)
      end
    elseif red.goal:contains(ball) then goal_for(blue)
    elseif blue.goal:contains(ball) then goal_for(red)
    elseif time.now() > last_kick_off + STALE_SECONDS then
      players.banner("No goal for " .. STALE_SECONDS / 60 .. " minutes: the ball goes back to the middle")
      ball_due = true
    elseif pitch.field:contains(ball) then last_inside = time.now()
    elseif time.now() > last_inside + 1 then ball_due = true end
    task.wait(0.1)
  end

  playing = false                                      -- the podium holds everybody now
  local winner, loser = red, blue
  if blue.goals > red.goals then winner, loser = blue, red end
  if not pitch.ball then ball:remove() end
  local points = {}
  for _, player in ipairs(winner.players) do points[player.id] = winner.goals end
  local shown = utilities.podium(winner.players, pitch.podium, { points = points, winner = winner.name, others = loser.players })
  if not shown then players.banner(winner.name .. " won!") end
  modes.stop(winner.name .. " won")
end }
