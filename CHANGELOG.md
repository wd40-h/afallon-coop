# Changelog

All notable changes to the mod, newest first. Everyone needs the same version to play together.

Versions follow the game's: `<game version>.<mod patch>`. So `0.16.7.1` is the first mod release for Afallon
0.16.7, `0.16.7.2` the second, and so on. Entries below the first game-based version keep the old numbering.

- **0.16.7.11:**
  - Adds a cast bar before a summon or "travel to" moves you: it fills over `TeleportCastSeconds` (default 3; 0 moves
    at once). Moving, being hurt or dying stops it, and a new summon or travel request replaces the cast.
  - Fixes the Friends window's invite button being limited to players nearby: it now uses the same distance-free
    check as "invite to group" from the group menu.
  - Fixes quest kill credit for a group member again needing them near the kill (the same 100 m as XP and loot), as
    before 0.16.7.9; a player outside the group still has to have damaged the mob.
- **0.16.7.10:**
  - Fixes world messages over 4000 bytes being dropped without a trace: they are logged once per kind, and Housing
    sends a large house in parts so a full house reaches everyone (and a co-owner's edit is no longer lost).
  - Fixes the auction owners block sharing one message with the listings and growing with every player who ever sold:
    it now carries only the owners a listing names, and the count matches what is written.
  - Fixes a world quest starting again for a player who just completed it while the area's state was still in flight.
  - Fixes a player arriving during a corruption run's altar countdown asking only once: they now ask again for 90 s and
    join the run when it starts.
  - Fixes a partly failed mail attachment: nothing is sent if nothing left the bags; otherwise the letter goes with
    what was removed, the rest stay attached, and the sender is told.
  - Fixes a second duel challenge taking over an open one, and a popup answering the wrong challenger.
  - Fixes a quest offer left unanswered still counting after 2 minutes.
  - Fixes a summon accepted after 30 s travelling to the old spot instead of where the summoner is now.
- **0.16.7.9:**
  - Fixes a dead mob standing alive at 1 HP when it was first seen dead (its death message came before the mob was known),
    and a leaving player's mobs or kill credit lingering for the next player who gets their number.
  - Fixes kill credit, quest offers, summons and duels being lost while a loading screen is up: they are held until the
    world is ready (an offer nobody is waiting on any more still expires).
  - Quest kill credit for a group member no longer depends on distance; XP and loot still need them within 100 m.
  - A spawner nobody else is near now fills at once instead of waiting for the host's answer, and an owned spawner that
    stayed empty is filled again a few times (one that already had its mobs is not filled again on a lease change).
  - Group loot: valuable items leave the bag only after the host answers; if the host cannot count the report or does not
    answer, they stay in the bag instead of disappearing. An empty bag is still removed.
  - Internal cleanups: spawner fill, loot reports and reward ranges are in their own classes, and the pure parts
    (held-message age, loot retries, fill watchdog, mob ids) are covered by tests.
- **0.16.7.8:**
  - Fixes the Dungeon Finder showing only your own companions while you search with other players: the party size and
    the "members found" list now count the whole co-op group (each player and their companions).
- **0.16.7.7:**
  - Fixes another player's health bar showing the wrong share (usually full) after the game recomputed their shell's
    max health, and healing companions repeatedly healing a player who was already full. A shell's max now follows
    its owner's on every state sample.
  - Fixes an empty loot bag left on the ground after all its items went to a group roll.
- **0.16.7.6:**
  - Fixes a player added as a friend not appearing in the game's Friends window when both game copies share one
    install (or one Steam account): each copy now gets its own lasting key, so a friend is no longer mistaken for
    yourself. Their name, level and class update again too.
  - Mail to such a friend works the same way, and the game's own adventurer (bot) friends are untouched: in single
    player the window is exactly the game's.
- **0.16.7.5:**
  - Internal cleanups only: nothing about how the game plays or what is saved changes. World message routing and the
    module lifecycle are now centralized, faults that used to be swallowed are logged instead, and the code was
    tidied up (read-only player list, Steam started only where it is used, smaller methods, shared conventions and
    analyzers).
- **0.16.7.4:**
  - Summon and Travel to now refuse when the destination player is inside a dungeon, battleground or challenge/event
    instance. This closes the remaining death shortcut: a player who died and came back could otherwise teleport to a
    living member and still help finish a timed event. Open-world travel is unchanged.
- **0.16.7.3:**
  - Other players now appear on the big map too, with the player marker, using the game's own map icons. (The
    minimap, radar and compass keep the player marker from 0.16.7.2.)
- **0.16.7.2:**
  - Fixes: another player's health no longer sticks on an old value (vitals now ride every state sample and are
    ignored when an out-of-order packet is), and a loot bag no longer loses its valuable items to a later kill that
    dropped nothing.
  - Fixes: trade no longer reports "too far away" until a relog when the other player's model is still loading or
    being rebuilt; shells (the entity the game targets and measures distance to) now come from the networked state,
    not from the visible model.
  - Fixes: the dead can no longer be summoned or travelled to (or summon/travel themselves), which let a death in a
    dungeon instance be skipped by teleporting to the corpse or past it.
  - Other players now use the player marker on the map, minimap, radar and compass instead of the NPC template's icon
    (hidden when there is no player marker to copy).
- **0.16.7.1:**
  - Works with Afallon 0.16.7 again. The game now fills a world-bot zone one bot at a time (only the zone's owner
    picks and spawns them) instead of filling the whole zone at once, so the mod hooks that new step: only the zone's
    owner picks bots from its pool, and the other machines neither spawn duplicates nor drain their own pools.
- **0.16.3.1:**
  - A long session no longer keeps growing: a cast glow whose stop never arrived, entries for players, bots and group
    frames that left the scene, a finished session's loot and dungeon-finder state, and the bookkeeping of mobs this
    machine no longer runs are dropped when they are no longer needed.
  - Less work per frame: the HUD feed, the player's own reported look and the dungeon's place name are built only when
    they change, status marks on group frames no longer pile up when the game rebuilds those frames, and the
    status-effect check, the ride bookkeeping and the host's kept auction mail no longer allocate or re-read the mail
    file on every pass.
- **0.7.1:**
  - Internal cleanup, with no behaviour change: the host's join checks (protocol, game build, password, ban list, an
    already-connected peer and a full session) now live in their own class.
- **0.7.0:**
  - Renamed the mod to AfallonCoop, including the release archive name (`AfallonCoop-<version>.zip`) and the in-game
    title.
  - Fixes: the last reliable messages of a player who disconnects over Steam are no longer lost; group loot rolls are
    cleared when someone leaves and stale kills are pruned; a trade answer from someone not in the trade is ignored
    and the host refunds a trade nobody answers after 20 s; the damage meter handles an over-long remote encounter.
  - Less work per frame: inspect and the damage meter no longer scan the scene every frame, player visuals and packet
    handling allocate less, and the network core ticks without LINQ.
  - Internal cleanup, with no behaviour or protocol change: the network session is split into smaller parts (outbox,
    peers, pause, spawner leases, groups) and the transports and registries were tidied up.
- **0.6.0:**
  - Fixes: no more lost items or gold when the host is on a loading screen; trades that freeze when someone
    disconnects give the items back; a loot roll won by a player who left reaches them by mail; auction mail is no
    longer lost; a player who rejoins no longer keeps another player's form, mount or duel.
  - Fixes: effects and heal-over-time ticks no longer play twice; bots show the right rings and stats, and inspect
    shows their real items; a bot handed to another player keeps its item stats.
  - Less traffic: the auction house updates every 3 s only while someone has it open, mobs are sent only to players
    near them.
  - New: host password, ban list, Steam games open to the host's friends only, scrolling server lists, SHOW DEBUG
    switch (the status line in the corner, off by default).
  - Removed: joining by lobby code (it did not work); join Steam friends from the list instead.
- **0.5.0:** dungeon instances and Dungeon Finder for groups, corruption keys, challenge stones, group loot rolls,
  trade, duels, inspect, mail, friends, shared auction house, shared world quests and random events, boss mechanics on
  every machine, dragon flights, Follow/Summon/Travel to, riding druid forms, quest sharing, shared damage meter.
- **0.4.0:** groups with native frames, bot companions for the group, buffs and debuffs sync, mounts and forms.
- **0.3.0:** shared mobs, combat, loot and quest credit, pets and bots, world time and weather.
