# Roadmap

Short vault summary of the living plan. Full version: [`docs/ROADMAP.md`](../ROADMAP.md).

## 1. Already shipped

- **Core web game:** kingdom hold, staff, trade, decrees, events, quests, ten cultures, army/war, diplomacy, and isometric diamond board.
- **Multiplayer & presence:** research API, guild roster, store donations, board/hold presence.
- **Godot shell:** early-access Windows build, Discord sign-in persistence, **Day** / **Snowy night** themes, time-zone clock (EST server time on hover), HTTPS **Live (Oracle)** with hidden IP, and 30-day token expiry with server-side **Sign out**.

## 2. What the Godot shell can do today

- Welcome server picker (**Live**, local, custom), guest / Discord / token sign-in, and remembered sessions.
- **Home** (stores + **Your hold** card from the last web save), **Character**, **Inventory**, **Skills**, **Combat**, **Bank**, **Guild**, **Research**, **Quests**, **Events**, **Map**, and **Settings**.
- Board/hold presence counts, multiplayer readiness checklist, and the new-client banner (see [[08 Godot prototype]]).

## 3. Currently building

- **Weather in the shell:** game-driven (no player toggle).
- **Player controls:** volume, language, and window mode in Settings.
- **Shell polish:** readability, contrast, and friendly error passes.

## 4. Near-term (1–2 months)

- Shell audio (tied to volume), richer board view (keeps, marches, fog), expanded Settings, playtest/balance from `USER-NOTES.md`, and spec-first sim work (research expansion, infirmary auto-heal).

## 5. Longer-term

- Full Godot client replacing the web client (see [[09 Old client sunset]]), richer overworld (`OVERWORLD.md`), more cultures, and player trading / PvP (`SPEC-AUCTION-PVP.md`).

## 6. How we work

- Small slices (Claude: UI structure; Gemini: art, flavor, polish/reviews), verified with `npm test` and app build before Oracle deploy.
- Game rules live only in `packages/sim`; solo play never runs the sim on the server.
