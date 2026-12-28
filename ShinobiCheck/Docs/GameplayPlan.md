# Shinobi Checkers: core gameplay and sprint plan

Draft, 24 December 2026. This fills in the empty Combat section of the HLD and adds rules for two characters, light and shadow, and detection. Every number here is a starting value to tune in playtests.

## The main idea

A fight is not a separate mode that freezes the map. The whole level runs on one shared round, and a fight is something that happens to one brother inside that round. The other brother keeps playing stealth.

Each round:

1. **Brothers' phase.** You control both brothers, in any order, and can switch between them at any time. Each has his own energy.
2. **Enemy phase.** Enemies in a fight attack. Everyone else patrols, searches or chases.

## Rules

### Controlling two brothers

- Tab, or clicking a portrait, switches brother. Switching is free.
- Moving one tile costs 1 energy. Each brother gets 2 energy back per round, up to his maximum. Until fights join the shared round in Sprint 4, a fighting brother gets 1 per combat turn. When his fight ends he gets a round's energy, so he can always move away.
- The phase ends when both brothers are finished or you press End Turn.
- Two brothers can't share a tile.

### When one brother is in a fight

- The fighting brother stays in place and takes one combat action per round: attack, deflect, dodge, escape or smoke bomb.
- The free brother moves on the map as usual, in the same phase.
- A fight gets louder every round: heard 4 tiles away in the first, then 3 more each round. Enemies who hear it run 2 tiles a round and join. The command window says who arrives next and when.
- You choose who goes first. For example, Kage can kill one attacker before Hikaru picks his action.
- All choices go through one window at the bottom left: command, technique, then target. The camera turns to the highlighted enemy, who glows while everything else behind the brother goes soft.

### Assassination

A brother can assassinate an enemy when all of these are true:

- He is next to the enemy.
- He is outside that enemy's vision cone.
- He did not just escape from a fight with that enemy.

It doesn't matter if the enemy caught him earlier. A guard who has caught you turns to face you on his own turn, so you have to get behind him and strike in the same turn.

An assassination costs 1 energy and uses the checkers jump you already have: he leaps over the enemy and lands on the tile behind. If that tile is blocked, there is no jump and no kill, but an enemy who has caught him can still be fought. Normal pawns die at once. Stronger enemies and bosses take 2 damage instead, and know exactly who did it.

An enemy who is looking at the brother can't be jumped. Clicking his tile costs 1 energy and starts a fight, with the brother going first. The same goes for an enemy a brother has just escaped from, until that enemy's next turn.

This works on enemies who are already fighting the other brother. They face their opponent, so their backs are open.

To stop "one brother is always the bait" from winning every level:

- Any enemy who sees the kill gains 50 detection on the killer.
- After the first ambush in a fight, the survivors become wary and their cones widen from 60 to 90 degrees.

### When both brothers are in a fight

- If the second brother is detected within 3 tiles of the first fight, he joins that fight.
- If he is further away, a second fight starts. Both fights run in the same round, so you take one action in each.
- Enemies join the nearest fight, and only if they are close enough to have been alerted.

### Fallen and revive

- At 0 HP a brother is down, not dead. His body stays on its tile.
- Control moves to the living brother at once, and switching is locked until the revive.
- The enemies who beat him search the area, then return to patrol.
- To revive, the living brother must be next to him and in the clear: not in a fight, not in any enemy's sight, and no enemy suspicious of him.
- Reviving uses all his remaining energy (at least 1). The fallen brother returns with 1 HP.
- If both are down, the level is lost.

### Light and shadow

Every tile is Lit, Normal or Dark. This is level data, not a reading of Unity's lights, so the rules always match what the level designer marked. The visible lights are placed to match.

| | On his own ground | On normal ground | On the opposite ground |
|---|---|---|---|
| **Hikaru (light)** | Lit: only enemies 1 tile away can see him, even while he moves | Normal detection | Dark: detection fills 1.5x faster |
| **Kage (shadow)** | Dark: only enemies within 2 tiles can see him, and only if he moved this round | Normal detection | Lit: detection fills 1.5x faster |

This makes them play differently. Hikaru can keep moving but needs distance. Kage can let a guard walk right past him if he stays still.

### Detection

Each enemy keeps a separate meter from 0 to 100 for each brother. It changes only when somebody takes a step, never in real time.

| Distance inside the cone | Added per step seen |
|---|---|
| 1 tile | 100 (caught) |
| 2 tiles | 50 |
| 3 tiles | 35 |
| 4 tiles | 20 |

- The light and shadow rules are applied on top. Walls block sight.
- A brother who did not move this round adds only half.
- The meter drops by 20 for each round the enemy does not see him.
- Every step a brother takes in the cone counts. Each enemy also looks once at the end of his own turn, from where he ended up.
- An enemy who comes to look keeps searching until his meter is empty, so the meter shows how long he will go on.
- Escaping a fight leaves the enemy at 80, and he sees nothing until his next turn.

| Meter | Icon over the enemy | What the enemy does |
|---|---|---|
| 0 to 39 | White eye, filling | Keeps patrolling |
| 40 to 99 | Yellow "?", filling | Walks to where he last saw something and looks around |
| 100 | Red "!" | Chases. Warns enemies within 4 tiles, who become suspicious |

A fight starts when a chasing enemy gets into attack range, so being caught still leaves a chance to run and break line of sight.

**Example.** A guard has a brother in his cone at 3 tiles. The first step adds 35. The second makes 70, and the guard comes to look. A third step makes 105, and he is caught.

**Reading an enemy.** The Vision skill decides how much of an enemy's sight is drawn on the floor. Novice shows where he looks and his next step. Expert adds every tile he watches, marked "?" where a step makes him come to look and "!" where it gets you caught. Master adds his whole route. Both brothers start with Expert.

**Show the cost first.** Hovering over a tile shows how each enemy's meter would change if you step there, and in words what he would do. In a turn-based game the player should lose to a bad decision, not to a hidden number.

### What we borrow from other games

- **Shadow Tactics:** detection takes time to reach you, and the area close to the guard is instant.
- **Mark of the Ninja:** light is simple and readable, and enemy awareness has three clear levels.
- **Invisible, Inc.:** turn-based stealth where sight lines and patrol routes are visible to the player.
- **Assassin's Creed:** the filling icon above the enemy's head.

## Where the project is today

This comes from reading the code. Nothing here was tested by playing.

**On `main`:** the grid, pathfinding, patrols, three enemy states (Patrol, Suspicion, Combat), the combat menu, deflect sequence, turn-order bar, skill tree, and levels loaded from Google Sheets. It is built for one player.

**On the branch `claude/game-hld-review-0yw1hj`:** ten commits from 25 and 26 August that were never merged. They already contain much of the base this plan needs:

- One owner for the round (`TurnService`), so enemies no longer each end the turn themselves.
- Two brothers with free switching (`PartyService`), and enemies that can spot either one.
- Enemies with their own vision. On `main` they are blind unless the player owns the Master Vision skill.
- A level file (`LevelSO`) and a loader that places the grid, both brothers and the enemies.
- The game continues when one brother falls.

The branch merges into `main` without conflicts, and its scripts compile. It needs scene setup in Unity, which is not in the branch. Some commits fix problems reported from playing, but nothing shows whether the final version was played.

**Update after Sprint 0:** the branch is now merged into `sprint-0-foundation`, items 1 to 6 below are fixed, and an automated run of the Tutorial scene passes. The list is kept for reference.

**What was still missing or wrong on that branch:**

1. **Walls don't block sight.** The cone skips the wall tile but still includes the tiles behind it.
2. **One brother can end the other's turn.** When either brother runs out of energy, the whole phase ends.
3. **Energy comes back unevenly.** Pressing Q makes both brothers answer the key at once, and the Pass Turn button is wired to one brother only.
4. **You can pass the turn during a fight you started,** which sets the map enemies moving in the middle of it.
5. **Energy doesn't limit combat.** The attack menu compares the cost with the base energy stat, not current energy, and an attack you can't afford still goes through.
6. **One alert reaches every enemy on the map.** `AlertNearbyEnemies` has no distance check.
7. **Progress is written into the asset files.** XP, level and unlocked skills change `PlayerData.asset` while you play in the editor. Two brothers need separate live data.
8. **A fallen brother is removed for good.** There is no body to revive.
9. **A fight still freezes the map,** and only one can run at a time.
10. **Vision range was in world units, not tiles.** The 15 in the enemy files was about 3.75 tiles. It now counts tiles: range 3 and 60 degrees for the basic enemy, range 4 and 90 degrees for the one that moves in all directions. Player base energy went from 2 to 3.

## Sprints

Each sprint ends with something you can play. We start the next one only after you have played the current one and are happy with it.

### Sprint 0: bring in the finished work

- Merge the August branch into a new working branch and set up the scene for it.
- Fix items 1 to 6 above.
- Set vision range and energy to the HLD values.

**Done when:** you can walk both brothers around a level, switching freely; a guard can catch either one; a wall hides you; and ten rounds with five enemies never get stuck.

### Sprint 1: two real brothers

- Hikaru and Kage each get their own data, HP, energy and skills, kept separate from the asset files.
- Both start with 3 HP and 3 energy, as in the HLD. Hikaru starts with Wakizashi, Lightning Slash and Flash Bang. Kage starts with Wakizashi, Kunai Throw and the Jump Staff, so only he can vault a wall. This split is a first try.
- Portraits in the brothers' cards. Clicking a card switches to that brother.
- A tool that imports a level from your Google Sheet into a level file, so the game no longer contacts Google while running. See `LevelSheet.md`.

**Status:** built and committed.

**Done when:** you can change a level in the sheet, import it, and play it with two different brothers.

### Sprint 2: detection

- A meter per enemy per brother, with the filling icon.
- Suspicious enemies investigate, search, then return to patrol.
- Hover preview of the detection cost.
- Assassination from outside the cone.

**Status:** built, played and committed. All the numbers are in `Assets/Dev/ScriptableObject/Enemy/Detection Rules`.

**Done when:** you can predict from the screen whether a step will get you caught, and you are right.

### Sprint 2b: the dojo and progression

- Finishing a mission pays XP to both brothers. Each level sets its own amount, and its bonus objectives add more: not getting detected, finishing within a number of turns or minutes, and keeping both brothers standing.
- Kills pay only the brother who made them, and only when the mission is finished. A lost or abandoned mission pays nothing.
- Every level gained gives 1 stat point and 1 skill point. They are spent in the dojo, between levels, never inside one.
- Each skill has its own price in skill points. Each stat holds up to 5 points.

| Stat | One point gives |
|---|---|
| Vigor | 1 health |
| Breath | 1 energy, and 1 more back each round for every 2 points |
| Blade | 20% damage |
| Guard | 0.5 seconds to block and deflect, and blocks stop 8% more |
| Veil | Noticed 8% slower, 5% better escape chance |
| Senses | Reads enemies 1 tile further, and a wider light |
| Swiftness | 12% faster, and 1 free step each round for every 2 points |
| Tempo | 15% chance to strike twice |

A ninth stat, Bond, waits for the revive in Sprint 5.

**The dojo** has three tabs: the skill tree, the stats and the world map.

**The world map** has four regions, and they open in order: Bishop, Knight, Rook, then the King's land. The levels of an open region can be played in any order. When all of them are finished the boss level opens, and his fall opens the next region. In the King's land the Queen guards the King, so she has to fall first.

| Region | New enemy | Boss |
|---|---|---|
| Bishop | Temple monk, steps diagonally | The Bishop, 5 health |
| Knight | Rider, leaps like a knight, over walls | The Knight, 6 health |
| Rook | Wall guard, sees far ahead, 2 health | The Rook, 8 health |
| The King's land | All of them | The Queen, 8 health, then the King, 10 health |

Bosses can be assassinated from behind for 2 damage. The 12 levels after the first are first drafts, all played in the same house. They are there to be replaced.

**Before a level** there is a short briefing. Each brother has 3 weapon slots, filled from one weapon inventory they share: a weapon that one of them learns belongs to both, and both can carry the same one. Techniques stay personal and always come along.

| Weapon | Damage | Energy | What makes it different |
|---|---|---|---|
| Wakizashi | 1 | 1 | |
| Kunai | 0.6 | 1 | Hits a second enemy too |
| Bow | 1.5 | 2 | The hardest hit |
| Blade Hook | 0.5 | 1 | The target loses his next turn |

For now the ranged weapons only work inside a fight. Using them on the map, from a distance, is still to be designed.

**To add a level:** make a level file, then add it to its region in `Level/Campaign`. A unit test checks that every level on the map can be played.

Where to change it: `Player/Stat Rules` for the stats, the level file for its briefing, XP and objectives, `Level/Campaign` for the regions and the branches of the skill tree, and each skill file for its price. All of them are in `Assets/Dev/ScriptableObject`.

**Status:** built, and automated runs pass. Waiting for you to play it. Progress lasts until the game is closed; it is not saved to disk yet.

**Done when:** you can finish a mission, spend the points, and feel the difference in the next one.

### Sprint 3: light and shadow

- Lit and Dark tiles, painted on a second tab of the level sheet.
- The two brothers' hiding rules.
- Clear visuals: tile look, plus a "hidden" look on the character.

**Done when:** one small level has a route that suits Hikaru and another that suits Kage.

### Sprint 4: fights while the other brother is free

This is the biggest change, because today a fight takes over the whole game.

- Fights become separate objects inside the round, so there can be one or two at a time.
- The free brother acts during a fight and can assassinate the attackers.
- Joining a nearby fight, or starting a second one.
- Camera and interface move between the map and each fight.

**Done when:** Hikaru is fighting three pawns, Kage sneaks in and kills one, and Hikaru finishes the other two.

### Sprint 5: fallen and revive

- The fallen brother stays on the map, control locks to the other, enemies search, and he can be revived.

**Done when:** you can lose a brother, sneak back with the other, revive him and still win.

### Sprint 6: one complete level

- One real objective, such as reaching a point or killing a leader. Today killing everyone clears the level, and the brothers can keep walking.
- Pawn types 1 to 3 from the HLD.
- Tuning all the numbers above.

**Done when:** someone who has never seen the game can finish the level without you explaining it.

**Later:** story, dojo lobby, crafting, bosses, the other chess pieces, and the five worlds.

## How we work together

- **Claude:** writes the code, and automated tests for the rules that are pure logic (detection, light, who joins which fight).
- **You:** set up scenes and prefabs in Unity, choose visuals, playtest, and decide what feels right.
- Each sprint gets its own branch.
