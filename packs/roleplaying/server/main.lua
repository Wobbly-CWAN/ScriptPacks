-- Roleplaying: a small town. Carry boxes for coins, buy burgers with them, or join the police and guard the cell.
-- The coins are this script's own and are saved with the world.
--
-- How to play: stand on flat ground with about 30 m free ahead and switch the mode on under pause > Mods. The places
-- appear in front of you, each with a board: yellow has the boxes, green pays for them, red sells burgers, blue is the
-- police.
--
-- For a town of your own, place these with Map Overlay. A place that is missing appears in front of you:
--   "Parcel start", "Parcel spot", "Burger counter", "Police desk"   markers; the board stands 2.5 m to their right
--   "Cell lock" (a box or round marker) and "Cell door" (a door)      optional, both or none: the door is open while an
--                                                                     officer stands on the lock, and while nobody is police
--
-- Players without mods see the boxes, the boards, the game's own doors and fences, and all messages. They don't see markers
-- or Map Overlay's own walls.

local things = use("mapoverlay.things")                -- nil without Map Overlay
local PRICE, PAY, POLICE_PAY = 5, 10, 1                -- a burger, a box, a minute as police
local BOXES = 3
local STRAY_SECONDS = 120                              -- a box that lies still this long away from its start comes back

local function coins(player) return player.data:get("coins", 0) end
local function show_coins(player) player:status("Coins: " .. coins(player)) end
local function add(player, amount)                     -- the only place coins change
  player.data:set("coins", coins(player) + amount)
  show_coins(player)
end

local function is_police(player) return player.data:get("role") == "police" end
local function dress(player) player:tint(is_police(player) and color.blue or nil) end

modes.register{ on_start = function()
  local here = players.all()[1].position               -- the host
  if not here then return false, "wait until you're back on your feet" end
  local lock = things and things.named("Cell lock", "area")[1]
  local door = things and things.named("Cell door", "door")[1]
  if (lock == nil) ~= (door == nil) then return false, "a cell needs both: Cell lock, a box or round marker, and Cell door" end

  -- A place with its board: the host's marker, or else the spot given.
  local function place(name, otherwise, board_kind, number)
    local marker = things and things.named(name)[1]
    local at = marker and marker.position or otherwise
    local board = world.spawn(board_kind, at:right(2.5), { respawn = true })
    if board then board.number = number end
    return at
  end
  local start = place("Parcel start", here:forward(6):right(-8), "number_board_yellow", BOXES)
  local counter = place("Burger counter", here:forward(6), "number_board_red", PRICE)
  local desk = place("Police desk", here:forward(6):right(8), "number_board_blue", POLICE_PAY)
  local spot = place("Parcel spot", here:forward(26), "number_board_green", PAY)

  players.joined:connect(function(player)              -- also runs for everyone already here
    dress(player)                                      -- somebody who was police last time still is
    show_coins(player)
    player:banner("Carry a box from the yellow board to the green one and put it down: " .. PAY .. " coins")
    player:banner("Red board: a burger for " .. PRICE .. " coins. Blue board: join the police")
  end)

  -- The boxes
  local boxes = {}                                     -- each: the thing, its home, and where and when it last moved
  local function new_box(number)
    if boxes[number] and boxes[number].thing then boxes[number].thing:remove() end
    local home = start:right((number - 1) * -1.5):offset(0, 1, 0)
    boxes[number] = { thing = world.spawn("science_box", home, { respawn = true }), home = home, at = home, since = time.now() }
  end
  for number = 1, BOXES do new_box(number) end
  areas.circle(spot, 2).object_entered:connect(function(thing, by)
    for number, box in ipairs(boxes) do
      if box.thing == thing then
        new_box(number)
        if by then                                     -- nil: nobody carried it here
          add(by, PAY)
          by:banner("Box delivered!", { replace = "box" })       -- said for each box, however close together
        end
        return
      end
    end
  end)
  task.every(5, function()
    for number, box in ipairs(boxes) do
      local at = box.thing and box.thing.position      -- nil while the game has taken it: it comes back at home
      if not box.thing then new_box(number)
      elseif not at or at:distance_to(box.at) > 1 or at:distance_to(box.home) < 3 then
        box.at, box.since = at or box.home, time.now()
      elseif time.now() > box.since + STRAY_SECONDS then new_box(number) end
    end
  end)

  areas.circle(counter, 2).entered:connect(function(player)
    if coins(player) < PRICE then return player:banner("A burger costs " .. PRICE .. " coins. Carry a box to earn some") end
    add(player, -PRICE)
    local function refund()
      add(player, PRICE)
      player:banner("There's no room for the burger. You have your coins back", { replace = "burger" })
    end
    local burger = world.spawn("burger", counter:forward(2.5):offset(0, 1, 0), { done = function(_, ok)
      if not player.is_valid then return end
      if ok then player:banner("Enjoy your burger!", { replace = "burger" }) else refund() end
    end })
    if not burger then refund() end
  end)

  local function any_police(list)
    for _, player in ipairs(list) do
      if player.is_valid and is_police(player) then return true end
    end
    return false
  end
  local function look_at_cell()                        -- without any police the door stays open: nobody is shut in for good
    if lock then door.door.is_open = any_police(lock.area:players()) or not any_police(players.all()) end
  end

  areas.circle(desk, 2).entered:connect(function(player)
    if is_police(player) then
      player.data:remove("role")
      player:banner("You left the police", { replace = "police" })       -- in and out quickly: the last one is still true
    else
      player.data:set("role", "police")
      player:banner("You joined the police: " .. POLICE_PAY .. " coin a minute. Come back here to leave", { replace = "police" })
    end
    dress(player)
    look_at_cell()
  end)
  task.every(60, function()
    for _, player in ipairs(players.all()) do
      if is_police(player) then add(player, POLICE_PAY) end
    end
  end)

  if not lock then return end
  lock.area.entered:connect(look_at_cell)
  lock.area.left:connect(look_at_cell)
  players.joined:connect(look_at_cell)                 -- also runs at the start: from then on the door's own sensor is off
  players.left:connect(look_at_cell)                   -- whoever leaves the game doesn't raise "left" above
end }
