-- Race: drive through the checkpoints in order. The first three end up on a podium.
--
-- How to play: build the course with Map Overlay, give the markers these tags in their Change window, then switch the mode on
-- under pause > Mods.
--   start        where the racers begin, numbered from 1, facing the first checkpoint. Number 1 has the values of the race:
--                vehicle (such as sports_car), circuit (true: from the last checkpoint on to the first) and laps
--   checkpoint   numbered 1, 2, 3 and so on, across the road. Vehicles have to count for it; a ring counts them by itself.
--                It only counts for a racer in a vehicle, never for somebody on foot
--   back         where a racer comes back to after the checkpoint of the same number, facing the way to go on
--   change       the same, and from here on they drive what its value vehicle says
--   podium       optional, flat ground with about 12 m free in front and behind, facing the camera
--   flag         your own flags beside the checkpoints. Without any, the script puts two at each checkpoint
--
-- Players without mods see the vehicles, the flags and all messages. They don't see the markers.

local utilities = use("utilities")
local things = use("mapoverlay.things")

local FINISH_SECONDS, RACE_SECONDS = 60, 900           -- after the first one is there; for the whole race
local START_SECONDS = 20                               -- how long the start waits for everybody's vehicle

local function is_vehicle(name)
  for _, kind in ipairs(world.kinds()) do
    if kind.is_vehicle and kind.kind == name then return true end
  end
  return false
end
local function no_vehicle(tag, number, name)
  return "The marker with the tag " .. tag .. " and number " .. number .. ' has the vehicle "' .. tostring(name) ..
    '". There is no such vehicle. Names look like sports_car'
end

-- The course, or nil and why. Checkpoints are in order; vehicles and places go by the checkpoint's number.
local function read_course()
  local starts, checkpoints = things.tagged("start"), things.tagged("checkpoint", "area")
  if #starts == 0 then return nil, "The race needs a marker with the tag start" end
  if #checkpoints < 2 then return nil, "The race needs two markers or more with the tag checkpoint" end
  local values = starts[1].values
  local course = { starts = starts, checkpoints = checkpoints, podium = things.tagged("podium")[1],
    laps = values.circuit and values.laps or 1, vehicle = values.vehicle or "sports_car", vehicles = {}, places = {} }
  if not is_vehicle(course.vehicle) then return nil, no_vehicle("start", starts[1].number or 1, course.vehicle) end
  if type(course.laps) ~= "number" or course.laps < 1 or course.laps % 1 ~= 0 then
    return nil, "The value laps of the first start marker has to be a whole number, 1 or more"
  end
  course.passes = values.circuit and course.laps * #checkpoints + 1 or #checkpoints
  for i, checkpoint in ipairs(checkpoints) do
    if checkpoint.number ~= i then return nil, "Number the checkpoints 1, 2, 3 and so on: " .. i .. " is missing or there twice" end
    course.places[i] = checkpoint.position
  end
  for _, place in ipairs(things.tagged("back")) do
    if not place.number then return nil, "Each marker with the tag back needs a number" end
    course.places[place.number] = place.position
  end
  for _, place in ipairs(things.tagged("change")) do
    if not (place.number and place.values.vehicle) then return nil, "Each marker with the tag change needs a number and the value vehicle" end
    if not is_vehicle(place.values.vehicle) then return nil, no_vehicle("change", place.number, place.values.vehicle) end
    course.places[place.number], course.vehicles[place.number] = place.position, place.values.vehicle
  end
  return course
end

-- Two flags at each checkpoint, a few at a time: a script may only spawn so many things a second.
local function put_flags(checkpoints)
  for _, checkpoint in ipairs(checkpoints) do
    for _, side in ipairs({ -6, 6 }) do
      world.spawn("flag", checkpoint.position:right(side), { anchored = true, respawn = true })
    end
    task.wait(0.25)
  end
end

modes.register{ on_start = function()
  local course, why = read_course()
  if not course then return false, why end
  if #things.tagged("flag") == 0 then task.spawn(function() put_flags(course.checkpoints) end) end
  local racers, finished, started = {}, {}, false      -- racers[player.id], until they finish

  -- Puts a racer into their vehicle, and tries again until it worked.
  local function drive(racer)
    if racer.driving or racers[racer.player.id] ~= racer then return end
    local vehicle = racer.vehicle
    local function over(ok)
      if not ok then                                   -- "driving" stays on until the next try
        return task.delay(3, function()
          racer.driving = false
          drive(racer)
        end)
      end
      racer.driving = false
      if racer.vehicle ~= vehicle then drive(racer) end      -- they reached a change in the meantime
    end
    racer.driving = true
    if not racer.player:drive(vehicle, racer.place, { done = function(_, ok) over(ok) end }) then over(false) end
  end

  local function show_next(racer)
    local count = #course.checkpoints
    local text = "Checkpoint " .. racer.passed % count + 1 .. " of " .. count
    if course.laps > 1 then text = text .. ", lap " .. math.min(math.floor(racer.passed / count) + 1, course.laps) .. " of " .. course.laps end
    racer.player:status(text)
  end

  local INTRO = "Drive through the flags in order. Stuck? Get out, and you're back at the last one"
  local quiet_until = nil   -- until then the instruction is on the screens; nil before it and from "Get ready!" on

  local function enter(player)
    local count = 0
    for _ in pairs(racers) do count = count + 1 end
    local racer = { player = player, passed = 0, vehicle = course.vehicle, place = course.starts[count % #course.starts + 1].position }
    racers[player.id] = racer
    if quiet_until then                                -- joined while the others wait
      player:banner(INTRO)
      quiet_until = time.now() + 4
    end
    drive(racer)
    player:anchor()                                    -- holds the vehicle too, until "Go!"
  end

  for number, checkpoint in ipairs(course.checkpoints) do
    checkpoint.area.entered:connect(function(player, forward)
      local racer = racers[player.id]
      if not started or not racer or number ~= racer.passed % #course.checkpoints + 1 then return end
      if not player.is_seated then                     -- the markers notice people on foot too
        if racer.warned ~= racer.passed then           -- said once for each checkpoint
          racer.warned = racer.passed
          player:banner("A checkpoint only counts when you're in a vehicle")
        end
        return
      end
      if not forward then return player:banner("Wrong way!") end      -- only a ring can tell
      racer.passed = racer.passed + 1
      if racer.passed == course.passes then
        table.insert(finished, player)
        racers[player.id] = nil
        player:status("You finished in place " .. #finished)
        players.banner(player.name .. " finishes in place " .. #finished)
        return
      end
      racer.place = course.places[number]
      show_next(racer)
      local vehicle = course.vehicles[number]
      if vehicle and vehicle ~= racer.vehicle then
        racer.vehicle = vehicle
        drive(racer)
      end
    end)
  end

  players.joined:connect(function(player)              -- also runs for everyone already here
    if started then player:status("A race is on. You drive in the next one") else enter(player) end
  end)
  players.unseated:connect(function(player)            -- got out or was thrown out
    if racers[player.id] then drive(racers[player.id]) end
  end)
  players.left:connect(function(player) racers[player.id] = nil end)

  local function all_seated()
    for _, racer in pairs(racers) do
      if not racer.player.is_seated then return false end
    end
    return true
  end
  task.wait(1)                                         -- players.joined has now run for everyone here
  players.banner(INTRO)                                -- once for everyone: split screen would show it twice
  quiet_until = time.now() + 4                         -- a screen shows one banner at a time, for 3.5 s
  local latest = time.now() + START_SECONDS
  while (not all_seated() or time.now() < quiet_until) and time.now() < latest do task.wait(0.5) end
  quiet_until = nil
  players.banner("Get ready!")
  task.wait(5)
  started = true
  players.banner("Go!")
  for _, racer in pairs(racers) do
    racer.player:release()
    show_next(racer)                                   -- after "Go!": without mods it's a banner too
  end

  local finish_by, told = time.now() + RACE_SECONDS, false
  while next(racers) and time.now() < finish_by do
    if #finished > 0 and not told then
      told, finish_by = true, math.min(finish_by, time.now() + FINISH_SECONDS)
      players.banner(FINISH_SECONDS .. " seconds left!")
    end
    task.wait(0.5)
  end

  -- Whoever didn't finish comes after the others, the furthest first.
  local late, ranking = {}, {}
  for _, racer in pairs(racers) do table.insert(late, racer) end
  table.sort(late, function(a, b) return a.passed > b.passed end)
  racers = {}                                          -- no new vehicles from here on
  for _, player in ipairs(finished) do
    if player.is_valid then table.insert(ranking, player) end
  end
  for _, racer in ipairs(late) do
    racer.player:status(nil)                           -- "Checkpoint 3 of 8" would stay over the podium
    table.insert(ranking, racer.player)
  end

  local shown = false
  if #finished == 0 then
    players.banner("Nobody finished in time")
  elseif course.podium then
    shown = utilities.podium(ranking, course.podium.position)
  end
  if not shown then task.wait(8) end                   -- a banner still waiting goes when the mode ends
  modes.stop("The race is over")
end }
