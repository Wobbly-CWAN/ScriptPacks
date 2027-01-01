-- Hide and seek: one player seeks, and whoever is found seeks too. Who is never found gets the most points, and the game
-- ends on a podium.
--
-- How to play: stand in the middle of a place with things to hide behind and switch the mode on under pause > Mods. The field
-- is a circle of 40 m around you, marked by flags.
--
-- For a field of your own, place these markers with Map Overlay:
--   "Field"         a box or round marker, up to 100 m wide and higher than the tallest roof
--   "Seeker waits"  inside the field: everybody starts there
--   "Field corner"  optional, on the edge of the field: gets a flag
--   "Podium"        optional, flat ground with about 12 m free in front and behind, facing the camera
--
-- Players without mods see the flags, who is red, and all messages. They don't see the markers.

local utilities = use("utilities")
local things = use("mapoverlay.things")                -- nil without Map Overlay

local HIDE_SECONDS, SEEK_SECONDS = 30, 300
local OUTSIDE_SECONDS = 5                              -- how long a hider may leave the field
local HELP_SECONDS = 90                                -- nobody found for so long: another seeker
local FIND_POINTS, WIN_POINTS = 5, 50                  -- per find, for never being found; 10 seconds hidden are 1 point

-- The field, where everybody starts, the podium and the flags; or nil and why.
local function read_field()
  local field = things and things.named("Field", "area")[1]
  local start = things and things.named("Seeker waits")[1]
  if field and start then
    if not field.area:contains(start.position) then return nil, "Seeker waits has to be inside the Field" end
    local flags = {}
    for i, corner in ipairs(things.named("Field corner")) do flags[i] = corner.position end
    return { area = field.area, start = start.position, podium = (things.named("Podium")[1] or start).position, flags = flags }
  end
  if field then return nil, "Hide and seek needs this marker too: Seeker waits" end
  if start then return nil, "Hide and seek needs this marker too: Field, a box or round one" end
  local here = players.all()[1].position               -- the host
  if not here then return nil, "wait until you're back on your feet" end
  local flags = {}
  for i = 1, 8 do flags[i] = here:facing(here.yaw + i * 45):forward(40) end
  return { area = areas.circle(here, 40), start = here, podium = here, flags = flags }
end

local function take_out(list, player)
  for i = #list, 1, -1 do
    if list[i] == player then table.remove(list, i) end
  end
end

modes.register{ on_start = function()
  local everyone, hiding, seekers, points, outside_since = players.all(), players.all(), {}, {}, {}
  if #everyone < 2 then return false, "Hide and seek needs two players" end
  local field, why = read_field()
  if not field then return false, why end
  for _, place in ipairs(field.flags) do world.spawn("flag", place, { anchored = true, respawn = true }) end
  for _, player in ipairs(everyone) do points[player.id] = 0 end
  local seeking, over = false, false

  local function add_seeker(player, text)
    take_out(hiding, player)
    table.insert(seekers, player)
    player:tint(color.red)
    if text then player:banner(player.name .. ": " .. text) end -- two players in split screen read each other's
    if not seeking then player:anchor(field.start:right(2 * #seekers - 2)) end -- brings them there, side by side
  end
  local function draw_seeker(text)
    local player = hiding[math.random(#hiding)]
    add_seeker(player, text)
    return player
  end

  players.joined:connect(function(player)              -- also runs for everyone already here: they have points
    if over or points[player.id] then return end
    points[player.id] = 0
    table.insert(everyone, player)
    add_seeker(player)
    if seeking then players.teleport({ field.start }, { player }) end
    task.wait(5)                                       -- a joiner still sees the loading picture
    if over then return end
    player:banner(player.name .. ": Hide and seek is on, and you seek! Touch the players who aren't red")
  end)
  players.left:connect(function(player)
    for _, list in ipairs({ hiding, seekers, everyone }) do take_out(list, player) end
  end)

  local first = draw_seeker("You seek! The others hide for " .. HIDE_SECONDS .. " seconds, then touch them")
  players.teleport({ field.start:forward(3) }, hiding)
  local function all_there()
    for _, hider in ipairs(hiding) do
      if not field.area:contains(hider) then return false end
    end
    return true
  end
  local arrive_by = time.now() + 15                    -- a place far away has to load first
  repeat task.wait(0.5) until all_there() or time.now() > arrive_by
  for _, hider in ipairs(hiding) do
    hider:banner("Hide inside the flags! " .. first.name .. " comes in " .. HIDE_SECONDS .. " seconds")
  end
  task.wait(HIDE_SECONDS)
  seeking = true
  for _, seeker in ipairs(seekers) do seeker:release() end
  players.banner("The search is on!")

  local start = time.now()
  local last_find, told_end = start, false
  local function hidden_points() return math.floor((time.now() - start) / 10) end

  local function seeker_near(hider)
    for _, seeker in ipairs(seekers) do
      if seeker:distance_to(hider) < 2 then return seeker end
    end
  end
  local function stayed_outside(player, warning)
    if field.area:contains(player) then
      outside_since[player.id] = nil
      return false
    end
    if not outside_since[player.id] then
      outside_since[player.id] = time.now()
      if warning then player:banner(player.name .. ": " .. warning) end
    end
    return time.now() > outside_since[player.id] + OUTSIDE_SECONDS
  end

  while #hiding > 0 and #everyone > 1 and time.now() < start + SEEK_SECONDS do
    if #seekers == 0 or #hiding > 1 and time.now() > last_find + HELP_SECONDS then
      last_find = time.now()
      local helper = draw_seeker("Now you seek! Touch the players who aren't red")
      points[helper.id] = hidden_points()
      players.banner(helper.name .. " seeks now")
    end
    for i = #hiding, 1, -1 do
      local hider = hiding[i]
      if hider.position then                           -- nil: no body right now
        local by = seeker_near(hider)
        if by or stayed_outside(hider, "Go back inside the flags! You have " .. OUTSIDE_SECONDS .. " seconds") then
          points[hider.id] = hidden_points()
          if by then points[by.id] = points[by.id] + FIND_POINTS end
          last_find = time.now()
          add_seeker(hider, "You were found. Now you seek too! Touch the players who aren't red")
        end
      end
    end
    for _, seeker in ipairs(seekers) do                -- who died comes back at a bus stop, maybe far away
      if stayed_outside(seeker) then
        outside_since[seeker.id] = nil
        players.teleport({ field.start }, { seeker })
      end
    end
    local left = start + SEEK_SECONDS - time.now()
    local minutes = math.ceil(left / 60)
    players.status(#hiding .. " still hidden, " .. (minutes > 1 and minutes .. " minutes" or "less than a minute") .. " left")
    if left < 10 and not told_end then
      told_end = true
      players.banner("10 seconds left!")
    end
    task.wait(0.2)
  end
  if #everyone < 2 then return modes.stop("Only one player is left") end

  over = true
  for _, hider in ipairs(hiding) do points[hider.id] = hidden_points() + WIN_POINTS end
  players.status(nil)
  players.banner(#hiding > 0 and "The hiders win!" or "Everyone is found!")
  table.sort(everyone, function(a, b) return points[a.id] > points[b.id] end)
  utilities.podium(everyone, field.podium, { points = points })
  modes.stop("The round is over")
end }
