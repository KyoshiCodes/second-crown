# Roadmap

Updated 2026-12-05. A living plan: change it whenever priorities move. Details of each shipped slice live in [`HANDOFF.md`](HANDOFF.md) and [`CHANGELOG.md`](CHANGELOG.md).

## 1. Already shipped

On `main` and live today:

- **Kingdom:** build the hold, staff works, trade, study, decrees, events, quests, and ten cultures (five with their own unit and edge).
- **Army and War:** train, march, plant flags, garrison, scout, treat wounded, sally, rival realms, and asynchronous raids.
- **Diplomacy:** dealing with rival realms from the web client.
- **Board:** isometric diamond board with terrain, roads, fog, keeps, marches, day/night, and weather.
- **Research trees, guilds, and shared presence:** server research and guild API, guild roster, store donations, and "who's here" on a shared hold.
- **Godot shell:** a new desktop client with an early-access Windows build and download page.
- **Discord sign-in:** on the web and in the desktop shell (one-time code, no browser cookie needed), saved between launches.
- **Clock:** top-bar clock in the player's chosen time zone (default EST), with server time on hover.
- **HTTPS live server:** Caddy in front of the Oracle server; the shell's **Live** choice uses HTTPS and hides the raw IP.
- **Token expiry:** sign-ins expire 30 days after last use, **Sign out** revokes the token on the server, and an expired sign-in returns you to the sign-in screen.

## 2. What the Godot shell can do today

The shell opens on a welcome screen, lets you pick a server (**Live**, local, or a custom address), and signs you in as a guest, with Discord, or with a pasted token. It remembers your session next time, offers **Day** and **Snowy night** themes with living backgrounds, and shows a top-bar clock in your chosen time zone.

Home shows your stores and a **Your hold** card (name, prestige, resources, and buildings) taken from your last web save. Panels cover Character, Inventory, Skills, Combat, Bank, Guild (with roster and who is online), Research, Quests, Events, Map, and Settings. It also shows how many players are on your board and in your hold, a multiplayer readiness checklist, and a banner for players coming from the old web client.

## 3. Currently building

- **Weather in the shell:** weather driven by the game, not a player toggle.
- **Player controls:** volume, language, and window mode (windowed / fullscreen) in Settings.
- **Shell polish:** readability, contrast, and friendly error passes on any panel that still needs one.

## 4. Near-term (next 1–2 months)

- **Audio:** music and sound cues in the shell, tied to the new volume control.
- **Board in the shell:** show more of the board (keeps, marches, fog) instead of summary cards.
- **Player settings:** keep growing Settings (key hints, accessibility, and saved preferences).
- **Playtest and balance:** friends play the early-access build; notes go in [`USER-NOTES.md`](USER-NOTES.md) and feed a balance pass.
- **Spec-first sim work:** research expansion and infirmary auto-heal, each with a written spec and owner approval first.

## 5. Longer-term

- **Full Godot client** that replaces the web client for everyday play.
- **Richer overworld** with more regions to explore and fight over ([`OVERWORLD.md`](OVERWORLD.md)).
- **More cultures** with their own units and edges.
- **Player trading and PvP:** auction / bazaar and guild rallies ([`SPEC-AUCTION-PVP.md`](SPEC-AUCTION-PVP.md)).

## 6. How we work

Work comes in small slices: Claude takes multi-file UI structure, Gemini takes art, flavor, and long reviews, and each slice gets a follow-up polish pass. The owner checks each one with `npm test` and the app build before it goes to the Oracle server. `packages/sim` and `server/` stay pure and untouched unless a slice explicitly needs them; game rules live only in `packages/sim`, and solo play never runs the sim on the server.

Obsidian summary: [11 Roadmap](obsidian/11%20Roadmap.md).
