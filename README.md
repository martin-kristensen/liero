# Mayhem Below

A real-time worm shooter with destructible terrain. Played in 2D, drawn in 3D.

The game used to be called Liero 2.5D. The code still uses that name, and so does the folder with saved settings and
maps (`custom_user_dir_name` in `game/project.godot`), so nobody loses theirs.

## Run it

Open `game/project.godot` in Godot 4.8 (.NET) and press F5.

These are the standard controls:

| Action | Left keys | Right keys | Gamepad |
| --- | --- | --- | --- |
| Run | A / D | Left / Right | Left stick or D-pad |
| Aim | W / S | Up / Down | Left stick or D-pad |
| Jump, then rope in the air | Space | Enter | A |
| Fire | F | . (period) | X |
| Dig | E | - (right of period) | Right shoulder |
| Reload | H | M | B |
| Climb rope or dive (hold, with aim up / down) | Shift | N | Left shoulder |
| Switch weapon | G | , (comma) | Y |

Two to four players can play, and all of them see the whole fight on one screen. Two can share
the keyboard, and the others need a gamepad each. Under Assign controllers, on the main screen or in the pause menu, you
choose which player each of them plays: A (or your jump key) joins, left and right move to another player, and B (or your
reload key) leaves. The game pauses and opens that page when a gamepad in use is unplugged.

In the menus, A chooses and B goes back.

A player without a controller is an easy, normal or hard bot, also when you change it in the middle of a match. A bot
only presses buttons (`src/Liero.Core/Bot.cs`), so it plays by the same rules. The levels are in
`src/Liero.Core/BotLevel.cs`. Better bots also aim faster. With only bots you can watch them fight.

Press jump in the air to throw the rope, and again to let go. The hook flies in an arc and takes your own speed with
it. It holds you, but does not pull you in. If it hits nothing, it falls back down and holds on to
what it lands on. While it falls, you can throw again at once.
Push left and right in time with a swing to build up speed, and let go on the way up to fling yourself higher. Hold up
while letting go to add a jump. Hold the climb button and press up or down to climb.

A round starts when the countdown is over. A kill gives one point, killing yourself costs one. Dead worms come back after two seconds.
The first to 10 kills wins. The last 10 seconds are shown again until someone presses fire or jump (a setting turns
this off). Then you see what everyone did, can save the replay, and can start a new round on a new map (also
with R or Start). Esc (or Back) pauses the game.

In a gun game, killing yourself brings back the weapon you finished last, unless the same shot kills another player
too.

With three or four players there can be teams, in any game mode and also uneven ones. Teammates have the same color, so
each needs a character of their own. Their points are added together, and killing yourself or a teammate costs the team
a point. In a gun game they share their weapons: a kill with one takes it away from both. Shots fly past teammates,
unless friendly fire is on.

Capture the flag (CTF) is for two players or two teams. Each side has a flag on a platform, and starts and comes back there. Take the other flag and
bring it to your own platform while your own flag is there to score. A killed worm drops the flag: its own side sends it home
by touching it, and otherwise it goes home after 30 seconds. The first to 3 rounds wins (also a setting).

The main screen has six pages with settings:

- Game settings: a normal game, capture the flag or a gun game (start with all weapons, lose each one after a kill with it, and win when
  none is left; the shovel and the dirt gun do not count), how many kills or rounds it takes to win, what the
  players start with (weapons, and maybe all power-ups at the highest level), whether there are teams, and which crates drop.
- Rules: whether you lose all weapons from crates when you die, one at random or none, whether crates can be
  destroyed, whether you can see which weapon
  is in a crate, whether hits push worms (knock-back), whether teammates can hurt each other, and whether hard landings hurt. The faster you hit the ground the more it hurts, but the rope can
  save you.
- Map settings: play on random maps (with a size, and how much dirt, rock, sand, water and lava they have) or on one of your own, and
  whether to show the mini-map.
- Player settings: how many players, and their names, characters, colors, teams, voices, aim speeds, whether to switch to a weapon
  when taking it from a crate, and how much damage each player takes (50 to 150 %), for a fair fight between good and new players.
- Weapon settings: which weapons are in the game. One always has to stay, so "Deselect all" leaves the first one.
- Assign controllers: who plays with what, and how good the bots are.
- Control settings: the keys, and the buttons for all gamepads.

The choices are saved in `settings.cfg` in the game's user folder (Project > Open User Data Folder).

In the map editor you build your own maps: start with a map full of dirt or a random one, and paint with dirt, rock,
sand, water or lava, or remove ground. The maps are saved in the folder `maps` in the user folder, as pictures with one pixel for
each cell. "Try it" starts a game on the map, and then comes back to the editor.

Small pieces of dirt disappear when a blast cuts them off from the rest of the ground.

Sand can be walked on, dug and blown up like dirt, but it falls when there is nothing under it, and forms slopes. A
tunnel through it slowly fills up again. Falling sand does not hurt: it lifts worms and crates if there is room above
them, and otherwise you have to dig yourself out. A rope lets go when the sand it holds on to moves. Random maps have
a little sand, which you can change in the map settings.

Water runs down and fills holes until its surface is level. Dig through the bottom of a pool, and it runs out. Sand
sinks in it. Worms and crates float, and worms swim more slowly than they run. To dive, hold the climb button
and press down, as when you climb down a rope. Jump at the surface to get out. Nobody drowns, and deep water makes a soft landing. Bullets, grenades and rockets are slower in
water, fire goes out, gas stays above it, and a rope goes straight through. Random maps have a few pools, which you can
change in the map settings.

Lava flows like water, but slowly, and lights up the cave. It takes about 20 health per second, and you burn for a moment
after you get out. You sink slowly and wade at half speed, but you can jump and use the rope. If you die in it, the kill
goes to the one who hit you in the last five seconds. Water that touches lava hisses and is gone, gas explodes, and
crates burn up after five seconds. Single drops do not hurt, and small pools turn into dirt
when they have been still for five seconds. A flag that falls in goes home, and lava never stays at the home of a flag. Random
maps have a little lava, but never where you start. Change it in the map settings.

Dig where you aim, through dirt and sand but not rock. Without a weapon, the fire button digs too.
The shovel also hurts worms right in front of you: 5 health for each stab, about four times a second.

Weapons are defined in `src/Liero.Core/Weapon.cs`. The menu decides which ones are in the game, and whether worms
start with nothing, with the light machine gun or with all of them. Crates with weapons drop in open spots around
the map. Touch one to take the weapon. You lose it when you die, unless the rules say otherwise.
When the weapon in your hands changes, let go of the fire button and press it again to fire the new one.

The flamethrower only reaches a short way, but a worm it hits burns for four more seconds. The homing rocket turns
towards the other worm until it hits something, and it does not see walls.

The ricochet rifle, the Zapper and the spike balls bounce. After a bounce their shots hurt the worm that fired them
too, once they have left its body. Spike balls on the ground hurt every worm that steps on them.

Game settings decide how many crates there are. All three kinds have the same two settings: the most
that can be on the map at once, and how long it takes before a new one drops. The clock stands still while the map has
as many as it can have. Weapons and health start out with two crates and 20 seconds,
power-ups with one crate and 60 seconds. None at once turns them off.

If worms start with nothing, all the weapon crates are there from the beginning, and there is always at least one. If
they start with all weapons, there are no weapon crates.

If crates can be destroyed, each has 200 health, twice as much as a worm. All weapons hurt them, and what is inside is
lost when they break. Bullets and rockets stop at them, so they give cover. Otherwise shots fly past them.

Arrows at the edge of the screen point to crates outside the picture: yellow for weapons, white with a red cross for
health, and purple for power-ups.

A white crate with a red cross gives back health: 50 of 100, unless you change it in the menu. Worms with full health
leave it alone.

A purple crate with a yellow arrow has a power-up. It lifts you one level in one of seven things, never one you already
have at the highest level. Everyone starts at level 1, and level 3 is the highest. You lose them all when
you die.

| Power-up | Level 1 | Level 2 | Level 3 |
| --- | --- | --- | --- |
| More health (also heals you completely) | 100 | 125 | 150 |
| Shield, in health points | None | 15 | 30 |
| More damage, also to yourself | Normal | 15 % more | 30 % more |
| Faster reload | Normal | 15 % shorter | 30 % shorter |
| Higher jumps, in cells | 22 | 29 | 38 |
| Faster running | Normal | 25 % faster | 50 % faster |
| Longer rope, in cells | 180 | 240 | 300 |

A shield is a blue glow around the worm. It takes all damage before your health does. When you have not been hurt for
four seconds it fills up again, five points per second.

The light machine gun has 30 shots, enough for four seconds, and then cools down for one.
The heavy machine gun sprays for three seconds and then cools down for three. The AK-47 hits almost twice as hard as the light one. The first three shots go where you
aim, and then it sprays more and more until you let go for half a second. The bazooka fires one rocket
and then cools down for one second. The mini rockets fly out one after
another while you hold fire, eight in less than a second. About seven direct hits kill. The shotgun is strong up close and weak far away.
The heavy shotgun kills a healthy worm with one well-aimed shot, but takes two seconds to reload. Grenades bounce, fly past
worms and explode after two seconds. A mine sticks where it lands, arms itself after a second (it beeps and starts
to blink) and explodes when any worm comes near, also the one who placed it. Shoot it to set it off from a distance.
Napalm bursts where it lands and covers the ground with fire for five seconds. The fire flows down slopes and burns
everyone, also you. You keep burning for a while after you leave it. Dirt puts it out.
The grasshopper explodes where it lands and hops on in the same direction, five times in all. A wall turns it around.
Explosives fall straight down and beep faster and faster for three seconds,
and then make the biggest blast of all. They hurt you too, so drop them and run.
A floating mine works the same way as a mine, but slows down and stays in the air, and does a little less damage.
The cluster grenade launcher fires a shell that explodes on impact and throws seven small grenades in all directions. It
takes five seconds to reload.
The rail gun fires a beam that hits at once, straight across the map. It drills a thin tunnel through up to 80 cells of
dirt and hits worms behind it, but rock stops it. A hit leaves a healthy worm with 5 health. It takes three seconds to
reload.
The Gauss gun fires a heavy slug through all dirt and every worm in its way, until it hits rock. Two hits kill. It has four
shots, and kicks so hard that a shot straight down works like a jump.
The uzi empties its 20 shots in one second, but each hurts less than one from the light machine gun. The sniper rifle
has a long line to aim with instead of a dot, and hits exactly there: three hits kill a healthy worm. So do three hits
from the .44 Magnum, which fires faster but takes four seconds to reload its eight shots. The Desert Eagle also needs three hits. It fires
slower, but throws the other worm away, and gives you a small kick backwards. The Winchester needs four, but it
fires faster than all of them, exactly where you aim, and has 12 shots. The dirt gun does no damage.
It fills the air with dirt where it hits, for walls, bridges and closing tunnels.
Poison darts do little damage when they hit, but the poison takes three health per second for eight seconds. Another hit
starts the time over, it does not hurt more. A poisoned worm glows green, and a health crate cures it. The poison
grenade hardly explodes, but leaves a cloud for six seconds. It takes 16 health per second from every worm in it,
also the one who threw it. Walls stop the cloud.
The gas explodes when it touches fire: napalm, the flamethrower or a worm that burns. That takes 50 health from every
worm in it, and the one whose fire it was gets the kills. Clouds that touch light each other.
Most weapons push the worm they hit. Guns that hit hard push hard, machine guns only a little, and explosions push away
from their middle, also you. Poison, flames, spike balls and the dirt gun do not push. If you land too hard within three
seconds of a push, the kill goes to the one who pushed you.
Weapons only cool down while the worm holds them, so switching to another one does not hide the wait. Pressing
fire during the wait only gives a click, and holding it keeps clicking.
Reload early to be ready for the next fight. It takes the whole cooldown, even if only one shot is used.
Each player can have three mines of each kind on the map; placing a fourth sets off the oldest. The bar above the worm shows
the shots left (yellow), or how far it has cooled down (grey).

Each player has a panel in a corner with kills, health, weapon and power-ups. The marks under a power-up show its
level: it lights up purple when you gain one and red when a death costs you them. A thin blue bar above your health shows the shield. The mini-map between
the top ones shows the whole map, with the worms, the crates and a frame around the part on the screen. You can see the game
through it. The panels and the mini-map fade when a worm is behind them. The pause menu has a page with all the
controls.

Change the keys and gamepad buttons under Control settings on the main screen. The standard ones are set in
Project > Project Settings > Input Map.

Run the tests with `dotnet test tests/Liero.Core.Tests`.

`godot --path game --script ../tools/check_menus.gd` presses the arrows of a controller on every button in the menus, and
tells about moves that make no sense. Run it after changing a menu page. The rules for moving around are in
`game/MenuMoves.cs`.

## Network game

Several computers on the same network can play one match. One of them chooses "Network game" and "Host", and the others
find it in the list or type its address. The host chooses the rules and the map. There are up to four players in all,
and more than one can share a computer. Everyone needs the same version of the game.

- Only button presses are sent. Each computer plays the whole match by itself, and once per second they check that they
  still agree. `src/Liero.Core/Network` puts the presses together, and `game/Network*.cs` has the connection and the lobby.
- A pause is for everyone, and anyone can go on. When a gamepad is unplugged, the match pauses by itself.
- The game uses UDP port 47810, and 47811 to find games. Windows asks about the firewall the first time someone hosts.
- To try it on one computer, start the game twice. Join with the list or with the address 127.0.0.1.

## Share it

`pwsh tools/package.ps1` makes a zip in `build/` with the version in its name, such as `MayhemBelow-0.1.0-windows.zip`. It runs on any 64-bit Windows computer, without Godot or
.NET: unpack it and start `MayhemBelow.exe`. The first time, Windows may warn that it does not know the game; choose More
info > Run anyway. To make the zip you need Godot's export templates (Editor > Manage Export Templates in Godot).

The version is only written in one place: Project > Project Settings > Application > Config in Godot. The main menu shows
it, and only computers with the same version can play together. Before a release, raise the last number for small fixes,
the middle one for new things to play with, and commit it. The first number becomes 1 when the game is finished.

The credits page in the main menu names those whose work is in the game. When you use something new, add it there too.
It also has the licences of Godot and .NET, which must come along with every copy. The files in `game/licenses` are from
the .NET version that Godot packs with the game.

## How it fits together

    buttons -> PlayerControls -> World.Step -> TerrainView, WormView -> screen
               (game)            (Liero.Core)  (game)

- `src/Liero.Core`: the rules. Plain C#, knows nothing about Godot.
- `game`: the Godot project. Reads buttons and draws the world, but never decides anything.
- `tests/Liero.Core.Tests`: tests for the rules.

Good files to read first: `game/Main.cs`, `src/Liero.Core/World.cs`, `src/Liero.Core/Worm.cs`.

## Sounds and effects

`src/Liero.Core/Recording.cs` remembers which buttons were pressed, and can play the whole round again from that, since
the same buttons always give the same round. `game/InstantReplay.cs` uses it to show the end again, and
`game/SavedReplay.cs` puts it in a file together with the map, the rules and the players. `game/ReplayScreen.cs` plays
such a file. It only works with the same rules, so replays from before a change to them cannot be watched any more.

Each worm counts what it does during the round in `src/Liero.Core/WormStats.cs`, and `game/WinSplash.cs` shows it
when the round is over.

The rules report what happened each tick in `World.Events`. `game/Sounds.cs` and `game/Effects.cs` turn that
into sound, flying dirt, flashes and shake. `game/Splatter.cs` colors the ground where a worm was hit, until that
ground is destroyed or the round is over. Change volumes in `sounds.tscn`, and the screen shake on the
Effects node in `world_view.tscn`. `game/Lighting.cs` makes the caves dark and lights them up; the strength and color of each
light are at the top of it. The music is in `game/music.tscn`: add a track under "Menu" or "Match" there, and it plays in turn
with the others. Where it comes from is in `game/music/CREDITS.md`. The sound files are made by `tools/make_sounds.py`,
except the recordings listed in `game/sounds/CREDITS.md`.

Headings and big buttons use the font `game/mayhem.ttf`, which has the letters of the
logo. It is made by `tools/make_font.py`; change a letter there and run it again. The dirt, grass and frames of the
buttons and panels are made the same way, by `tools/make_buttons.py`.

## The worm

`worm_model.tscn` holds the worm's body and `guns.tscn` its guns, built from simple shapes. The menu shows the same
models. The other characters, such as `snail_model.tscn`, are made the same way. To add one, copy a model, change its
shapes and add it to the list in `game/Character.cs`. Parts without a material get the player's color, and a darker one
if they are in the group "dark".

The models are smooth, but `game/CubeMaker.cs` rebuilds them from small cubes when the game loads them, so they fit the
blocky map. Small parts like eyes, teeth, spikes and lights must be in the group "detail". They stay smooth, because they
are smaller than the cubes. `game/CubeModels.cs` has the sizes of the cubes: weapons, and most things they fire or throw,
use smaller ones than the characters.

`game/WormModel.cs` makes the body wiggle, stretch and blink, and `game/GunView.cs` shows the right gun. The rules always see the worm as the same box, so
looks never change how the game plays.

`game/ProjectileView.cs` picks the model for everything that is fired.

## The camera

`game/GameCamera.cs` keeps all worms in the picture and zooms with the distance between them. Select Camera3D in
`world_view.tscn` to change how close it gets, how much space it leaves around the worms and how fast it moves. There is
no limit to how far it zooms out, so it works for maps of any size.

## The terrain

The map sizes are in `src/Liero.Core/MapSize.cs`, and the limits for dirt and rock in `MapSettings.cs`. Maps are made in
`MapGenerator.cs`.
`game/TerrainColors.cs` picks the color of every cell when a map starts: dirt, rock, or grass where the map was open
from the start. `game/TerrainView.cs` draws the cells, and `game/BackWall.cs` draws the cave wall behind them.
The menu uses both too: `game/MenuCave.cs` shows the cave behind it, and `game/MenuTerrain.cs` decides what it looks like.

## Rules that keep online play possible

The same seed and the same inputs must always give the same game, on every computer. In `Liero.Core`:

1. Use whole numbers only, no `float` or `double`. Positions are thousandths of a cell (`Units.cs`).
2. Use `SeededRandom`, never `System.Random`, and never the clock.
3. Players affect the world only through `PlayerInput`.
4. Add new state to the checksum, so the tests notice if two games drift apart.

## Next

- More voices to choose from, with their own recordings. Today every voice is the same one at another pitch
  (`game/Voice.cs`).
