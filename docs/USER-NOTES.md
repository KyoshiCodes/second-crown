# User notes / patch notes

Newest first. Plain language for playtesters.

## 2026-12-13 — Build farm works in the desktop shell

- In the desktop shell, **Home → Your hold**: press **Refresh hold** first, then **Build farm**. The server raises one farm (6 wood) on the next open plot and the card updates straight away.
- The shell picks the plot for you for now: it tries the next plot in reading order (left to right, top to bottom). If the server says no (the plot is taken, or you are short of wood or free work plots), nothing changes and the next press tries the next plot. A hold with no cottages has room for only two work buildings, so build a cottage in the web game first if it keeps saying no.
- If the web game saved your hold since you last refreshed, the shell says so, builds nothing and refreshes the card for you; just press **Build farm** again.
- While it is asking the server, the button reads **Building farm…** and can't be pressed twice. If the server can't be reached, nothing changes; try again shortly.
- If the web game is open at the same time, its next cloud save will say the cloud has a newer hold. Reload the web game to pick up the new farm.

## 2026-12-13 — Project rules updated (nothing changes in the game)

- The project's written rules now match what the server already does: it may place a farm in your saved hold when asked, using the game's own rules, and nothing else. **Build farm** in the desktop shell is still greyed out.

## 2026-12-12 — The server can build a farm for you (not in the shell yet)

- Behind the scenes, the server can now place a farm in your saved hold when asked: it uses the game's own rules (cost, free tile, work plots) and saves the result the same way the web game does.
- Nothing you can press uses it yet. **Build farm** in the desktop shell is still greyed out. Keep building in the web game.
- If the web game is open while something builds through the server, the web game's next cloud save will say the cloud has a newer hold, as it does today with two tabs.
- The server also recognises a correctly shaped "trade" request now, but trading through it does nothing yet.

## 2026-12-12 — A calmer Research card and a vision line (desktop shell)

- **Home → Research** used to show just a dash before your first refresh. It now says **No research read yet** with a short hint: press **Refresh stores**, or open Research to see the whole tree. Nothing new is sent.
- **Home → Your hold** has one more quiet line, under Walls: **Vision: not part of the hold summary yet. What your hold can see around it will be listed here later.** It is read-only and sends nothing.
- The server's placeholder for future actions now also recognises a correctly shaped "train militia" request, but it still does nothing and the shell does not use it.
- **Build farm** is still greyed out. Keep building and training in the web game.

## 2026-12-12 — A walls line on Your hold (desktop shell)

- **Home → Your hold** has one more quiet line, under Culture: **Walls: not part of the hold summary yet. Your hold's walls and towers will be listed here later.** It is read-only and sends nothing.
- The server's placeholder for future building now checks that a build request is shaped correctly, but it still does nothing and the shell does not use it.
- **Build farm** is still greyed out. Keep building in the web game.

## 2026-12-12 — A calmer Guild Planned card (desktop shell)

- In the desktop shell, **Guild → Planned** now starts with a small, calm box: a faded officer icon, the title **No guild halls yet** and a line saying the treasury and halls will appear once the server shares them. Nothing in it is clickable. The **Treasury** and **Halls** rows below it are the same as before.
- Behind the scenes the server has a placeholder for future building from the desktop shell. It does nothing yet and the shell does not use it.
- **Build farm** is still greyed out. Keep building in the web game.

## 2026-12-11 — A calmer Hero stats card and a culture line on Your hold (desktop shell)

- In the desktop shell, **Character → Hero stats** now shows a small, calm box: a faded hero icon, the title **No hero stats yet** and a line saying Level, Might, Guard and Renown will appear once the server shares them. Nothing in it is clickable.
- **Home → Your hold** has one more quiet line: **Culture: not part of the hold summary yet. Your hold's customs and traditions will be listed here later.** It is read-only and sends nothing.
- **Build farm** is still greyed out. Keep building in the web game.

## 2026-12-11 — A calmer empty Guild roster (desktop shell)

- In the desktop shell, **Guild → Guild roster** now shows a small, calm box when there is nobody to list: a faded recruit icon, a short title (for example **No guild yet**) and a line saying what to expect. Nothing in it is clickable, and **Load roster** works the same as before.
- **Build farm** is still greyed out. The plan for it now has a fixed shape: you will pick the tile yourself in a later update, and the shell will only show what the server confirms. Keep building in the web game for now.

## 2026-12-11 — A calmer empty Bank and a research line on Your hold (desktop shell)

- In the desktop shell, **Bank → Recent listings** now shows a small, calm box when there is nothing to list: a faded ledger icon, a short title (for example **No listings read yet**) and a line saying what to do. Nothing in it is clickable.
- **Home → Your hold** has one more quiet line: **Research: not part of the hold summary yet. The Research panel shows your research.** Open **Research** on the left to see your research. The line is read-only and sends nothing.
- **Build farm** is still greyed out. Keep building in the web game.

## 2026-12-10 — A recent-activity line on Your hold (desktop shell)

- In the desktop shell, **Home → Your hold** has a quiet new line under **Army**. It will show the latest thing that happened in your hold. The server does not send that yet, so for now it reads **Recent activity: not part of the hold summary yet.**
- It is read-only: nothing to click, and it sends nothing.
- **Build farm** is still greyed out. Keep building in the web game.

## 2026-12-10 — A tidier Your hold card in the desktop shell

- In the desktop shell, **Home → Your hold** now lays out your stores as four small tiles (Food, Wood, Stone, Gold) with their amounts lined up on the right, and your buildings as little tags like **2× Farm** under a heading that says how many you have and how many are still being built.
- If your hold has no buildings yet, the card says so plainly and tells you to raise your first farm in the web game, then press **Refresh hold**.
- A quiet line says **Army: not loaded yet** — hovering it explains it is read-only for now, and the desktop shell does not show armies yet.
- **Build farm** is still greyed out. Building from the desktop shell needs a server change that is only planned for now. Keep building in the web game. The browser client gets no new features while this work goes on.

## 2026-12-08 — A Build farm button in the desktop shell (not active yet)

- In the desktop shell, **Home → Your hold** now has a **Build farm** button next to **Refresh hold**. It is greyed out for now: hover it and it says building comes to the desktop client later. Build in the web game, then press **Refresh hold** to see your new farm and stores in the shell (and if loading fails, the shell keeps your last confirmed hold and shows a calm note).
- This is the first step towards playing your hold from the desktop client. The browser client gets no new features while this work goes on.

## 2026-12-08 — An easier-to-read board

- On the **Board**, armies marching through fog now show their little number tags a bit fainter, so the tags on land you know stand out. Enemy armies always keep their bright, full tag.
- When you zoom the Board out, your own armies' tags get shorter (just the count, no seconds), so they stop piling on top of each other. Zoom back in to see the seconds again.
- Rain, snow and falling leaves no longer land on fogged tiles or on the province you selected, so the fog and your gold selection outline stay clear.
- On the Kingdom Atlas, the selected province's glow stays brighter, weather is a touch softer, and the march timer numbers are easier to read on pale tiles. Reduced motion keeps all of it steady, and none of the labels or weather effects block clicks.

## 2026-12-08 — A glowing theme button and a clearer style switcher

- In the browser, the **Chrome** buttons in the top bar (Dusk, Night, Parchment) now give the one you picked a soft, slowly breathing glow, so you can see your current theme at a glance. It never blocks clicks and stays still with reduced motion.
- In the desktop shell, **Settings → Style** now tells you the current style in a short line under the buttons (for example **Current style: Snowy night — night-slate panels with falling snow.**). The line fades in gently when you switch (and if the note cannot be shown, switching styles still works normally). Hovering the **Style:** button on the top bar, sign-in or welcome screen tells you which style is on and which one a click will switch to.

## 2026-12-08 — A swaying dispatch scroll and a clearer Refresh hold

- In the browser, when a World Dispatch arrives, the **World** chip in the top bar shows it with a little scroll that now sways gently. It never blocks clicks and stays still with reduced motion.
- In the desktop shell, the **Refresh hold** button on **Home → Your hold** is clearer: hovering it says it only reads your hold and changes nothing, and while it works it says **Refreshing hold…**, fades softly, and tells you it is asking the server (and that it can take a few seconds if it is slow; if the note cannot be shown, **Refresh hold** still works normally).

## 2026-12-08 — The Board leader shines and a clearer hold list

- In the browser, open **Board** in the bottom dock. The ruler in first place has a small gem beside their rank that softly glints. It never blocks clicks and stays still with reduced motion.
- In the desktop shell, the **Your hold** card on **Home** now tells you what is going on with your list: press **Refresh hold** once to see it, it says it is gathering your stores and buildings while it loads, and if there is no saved hold yet it says the list fills in after the web game saves (and if the hint cannot be shown, the hold list still works normally).

## 2026-12-07 — Open auction listings and an easier Discord sign-in

- In the browser, open **World → Auction**. Listings you can still buy or cancel have a small softly breathing dot beside them. It never blocks clicks and stays still with reduced motion.
- In the desktop shell, a short line under **Sign in with Discord** tells you where you are: step 1 opens Discord in your browser, step 2 is typing the code it shows, then the shell says it is checking. If a code doesn't work, the line tells you to check it or ask Discord for a fresh one (and if the hint cannot be shown, sign-in still works normally).

## 2026-12-05 — Pick a building and find your hold

- In the browser, pick a building in **Kingdom → Raise / Improve**. The dot beside its name pulses gently while you choose a plot, never blocks clicks, and stays still with reduced motion.
- The first time you open the desktop shell, a short note points you to **Sign in with Discord** and **Home → Your hold → Refresh hold** to see your saved hold. The shell remembers that it showed the note (and still shows it only once if device settings cannot be saved).

## 2026-12-05 — Army card focus and the desktop crown

- In the browser Army tab, press **Tab** to move between controls. The focused unit card gets a soft glow that never blocks clicks, stays readable in both themes, and stays steady when reduced motion is on.
- Look for the gold crown on **SecondCrownShell.exe** in Windows. The new build shows **0.4.0.0** under **Properties → Details**. [Windows build instructions](../godot/shell/README.md#early-access-windows-build).

## 2026-12-05 — Barracks queue and Windows build

- In the browser, open **Army → Barracks, posts & levies**. A small hourglass turns beside the Barracks queue count while there are orders in the queue. It never blocks clicks, stays still if your system uses reduced motion, and hides cleanly on browsers that cannot draw it.
- The Windows early-access build shows **Second Crown Shell 0.3.0.0** (**Second Crown early-access desktop client**) by **KyoshiCodes** in File Explorer under **Properties → Details**. The ZIP contains the files needed to run it together. [Windows build instructions](../godot/shell/README.md#early-access-windows-build).

## 2026-12-05 — Water on Map and the move to desktop

- Open **Map** to hear quiet water under the wind. **Settings → Volume** controls both layers and the button click, and **0%** is silent. If any sound fails to load, **Settings** shows a short muted note while the client keeps working normally.
- The shell has short sounds ready for training, construction and war. You'll hear them when those actions come to the desktop client. This is the audio foundation for more layers and effects.
- The browser client is being retired. The Godot shell is the supported client going forward, your account and save carry over, and the 45-day grace period starts once a public desktop build can play a full hold. The notice explains how to download it and sign in with Discord. [Browser client sunset notice](SUNSET.md).

## 2026-12-05 — The desktop client has sound (desktop client)

- **Ambient sound outdoors.** On outdoor screens (welcome, sign-in, Home, Inventory, Events, Map, Skills, Combat) you'll hear a soft, looping wind with a quiet low hum underneath. When you step indoors (Research, Quests, Bank, Guild, Character, Settings) it fades out, and it fades back in when you go outside again.
- **Button clicks.** Pressing a button makes a quiet click.
- **Settings → Volume now works.** It controls both sounds: **100%** is full, lower is quieter, and **0%** is completely silent. Your volume is saved and the client opens at that volume next time. If audio cannot start on a device, Settings shows a short muted note and the client keeps working normally.
- This is the first step for sound (one background loop and button clicks). More music and effects can come later.

## 2026-12-05 — Volume, language and window mode; easier-to-see weather (desktop client)

- **New in Settings → Player controls:**
  - **Volume** slider from 0 to 100%. Your choice is saved, but **the desktop client has no sound yet**, so it won't change anything you hear until audio arrives.
  - **Language**: English, with **Spanish (soon)** and **French (soon)** listed. You can pick one and it's remembered, but **the client stays in English** until translations are ready.
  - **Window mode**: **Windowed**, **Fullscreen**, or **Borderless** (fills the screen without a title bar). It switches right away.
  - All three are saved on your PC and come back the next time you start (if a saved language or window mode isn't recognized, it falls back to English / Windowed with a short note).
- **Weather is easier to notice** on outdoor screens: darker clouds, heavier and faster rain, thicker snow, and a soft glow in the sky when it's clear. Panels stay just as readable.
- Weather is still **system-controlled**: there is no setting to change it or turn it off.

## 2026-12-05 — Weather over the hold (desktop client)

- The desktop client now has weather behind the panels: **clear skies**, **clouds** (the scene darkens slightly with soft overcast cloud bands), **light rain**, or **light snow**. It works in both **Day** and **Snowy night**.
- Weather is **system-controlled**: the game picks it on its own and changes it every few minutes with a soft fade. Everyone sees the same weather at the same time, and there is no button or setting to change it or turn it off.
- Rain and snow fall on outdoor scenes (Home, Events, Combat, Skills, Map, sign-in). Indoors (Research, Bank, Guild, Settings…) you only see the sky darken a little.
- It's only for looks: it doesn't change your resources or anything else in the game.

## 2026-12-05 — Updated project roadmap

- Added a clearer, up-to-date project roadmap in `docs/ROADMAP.md` (plus a short summary in `docs/obsidian/11 Roadmap.md`) covering what is live today, what the desktop client can do, and what is coming next.

## 2026-12-05 — Safer sign-ins: they expire, Sign out really signs out, and the desktop client uses HTTPS

- **Sign out now ends your sign-in on the server.** Before, it only forgot it on your PC; a copied token kept working. Now the old token stops working everywhere. If the server can't be reached, the desktop client still signs you out on your PC and tells you the old sign-in may keep working until it expires.
- **Sign-ins expire after 30 days without use.** Play at least once a month and you stay signed in. If it expires, you'll see **Please sign in again** with a short reason. Guest accounts can't be recovered once their sign-in expires, so link Discord if you want to keep a guest's progress safe.
- **One sign-in at a time per account.** Each time you sign in (Discord, or pasting a game token into the desktop client) you get a fresh token and the previous one stops working. So signing in on the desktop client signs the web game out, and signing in on the web game signs the desktop client out. Your account and the progress saved on the server stay: just sign in again where you want to play.
- **Encrypted connection.** **Live** in the desktop client now connects over HTTPS, so your sign-in can't be read on the way. If you were signed in before, you stay signed in.

## 2026-12-05 — Pick your clock's time zone; server address tucked away (desktop client)

- **Your time zone.** Open **Settings → Clock** and pick a time zone (EST, UTC, your PC's zone, US Eastern / Central / Mountain / Pacific, Brazil, UK, Central Europe, India, Japan, or Australia East). The top-bar clock switches right away and remembers your choice. If you never pick one (or if a saved zone isn't recognized), it falls back to EST.
- **Server time on hover.** Hover the clock to see **server time** (always EST, UTC−5). Daily resets and server events happen on server time.
- **Server address tucked away.** The desktop client now just says **Live (Oracle)** for the shared server everywhere: top bar, welcome screen, sign-in, Home, and messages. Pressing **Live** on sign-in fills in `live`. The address only appears in **Settings**, marked *developer info*.
- **Weather** is system-controlled (no player toggle). Player controls are limited to volume, language, and window mode.

## 2026-12-05 — Stay signed in with Discord, a clock, clearer server name (desktop client)

- **Sign in with Discord once.** After you sign in with Discord, the desktop client remembers you. Next time you open it, it checks your sign-in with the server and goes straight to your hold. If your saved sign-in has expired or is no longer valid, it shows **Please sign in again** and returns you to the sign-in screen. **Sign out** forgets it again.
- **Clock.** The top bar now shows the current time in EST (for example **14:05:09 EST**). It ticks every second and is easy to read in both Day and Snowy night.
- **Server name.** The welcome screen and the top bar say **Live (Oracle)** for the shared playtest server instead of a string of numbers. Hover to see the full address, or open **Settings**.

## 2026-12-04 — See your hold in the desktop client

- **Home** now has a **Your hold** card under your stores. It shows your hold's name and prestige, your resources, and your buildings (including how many are still being built), as the web game last saved them.
- Press **Refresh hold** to read it again. It only reads: nothing in your hold changes.
- If you have never played the web game on this account, it says **No saved hold yet**. If you are not signed in, it says **Sign in to see your hold**.
- If a check fails, it shows a short, friendly message (*Could not read your hold right now…*) and keeps your last confirmed summary.
- Your hold still runs in the web game for now; the card shows it as it was last saved there.

## 2026-12-04 — Desktop client download is being prepared

- The desktop client can now be packaged as a Windows download. There is no public download yet; when there is, the page will say where to get it, how to sign in with Discord, and what is still missing. A draft of that page is `docs/early-access.md`.
- When it arrives: unzip all the files into one folder (keep them together), run **SecondCrownShell.exe**, keep **Live** selected on the welcome screen, and sign in with Discord. Windows may warn the first time because the build is not signed yet (**More info → Run anyway**).
- It is still a shell, not the full game: keep playing your hold in the web game for now. Your account is shared, and the web game stays open.

## 2026-12-04 — Welcome screen, easier server switching, clearer errors (Godot client)

- **First start:** the desktop client now opens with a short welcome. Pick **Live** (the shared playtest, recommended), **Local** (a test server on your PC), or **Custom** (type an address), then press **Continue to sign in**. It remembers your choice.
- **Settings** now has a gear button in the top bar. It shows whether you signed in with Discord, and a **Server** card where you can pick **Local**, **Live**, or **Custom** and press **Switch and sign in**. If a custom address isn't valid, a clear error box and hint tell you to fix it before switching. Switching signs you out of the old server; your account and progress stay there.
- **Log out** is now called **Sign out**.
- Errors are shorter and say what to do: **Can't reach the server**, **Server is slow to answer**, **Token not accepted**, **Discord isn't available here**, **Code didn't work** and **Check the server address**.

## 2026-12-04 — The desktop client is the way forward

- The new desktop (Godot) client is the direction of travel for Second Crown. The web game at http://129.153.17.72:8787/ still works and is not closing yet; you will get a date and a download link well in advance, and your account and saves carry over.

## 2026-12-04 — Clearer Hold presence wording (Godot client)

- On **Map** and in **Home**'s **Multiplayer** tooltip, the shared hold line now reads **Hold presence: You are alone** or **Hold presence: 3 other players here** to match **Board presence** and **Guild presence**.
- If a check fails, it shows a short, friendly message (*Could not check who is in the hold right now…*) and keeps your last confirmed line.

## 2026-12-04 — See who else is in the hold (Godot client)

- On **Map**, under **Board count**, there is a new line such as **Hold · you are alone** or **Hold · 3 other players here**. Press **Who's here** to check.
- It counts other signed-in players who checked in the last minute. You are never counted yourself.
- Hover the **Multiplayer** chip on **Home** to see the same line as **Shared hold: …**.
- If you are not signed in, it says **Sign in to see who else is here**. If the server is too old to know, it says **Hold · not available from the server yet**.
- It is easy to read in both **Day** and **Snowy night**.

## 2026-12-04 — Sign in with Discord cancellation & readability polish (Godot client)

- If you cancel on Discord instead of approving, the browser page now clearly tells you to press **Sign in with Discord** in the desktop client to try again.
- The **Sign in with Discord** button and code-entry box are verified readable in both **Day** and **Snowy night**.

## 2026-12-04 — Sign in with Discord works in any browser window (Godot client)

- **Sign in with Discord** no longer stops with *Login refused: this browser did not start it.* You can approve on Discord in whatever browser window opens, and the page shows your code.
- The code still works once and expires after 5 minutes. If you reuse an old sign-in page, it says the link is too old or already used: press **Sign in with Discord** again.
- Discord login in the web game works exactly as before.

## 2026-12-04 — Sign in with Discord clarity polish (Godot client)

- Clicking **Sign in with Discord** now names which server (**Local**, **Live (Oracle)**, or **Custom**) your browser is signing into, and switching between **Local** and **Live** clears any leftover code field.
- If a server does not have Discord sign-in set up yet, the error message now points you to **Live**, a pasted web token, or **Play as guest**.

## 2026-12-04 — Sign in with Discord (Godot client)

- The Godot client's sign-in screen has a **Sign in with Discord** button. It opens Discord in your browser.
- After you approve, the page shows a short code such as `K7QF-2M9X`. Type it into the client and press **Use code**. The code works once and expires after 5 minutes.
- It is the same account as your Discord login in the web game, with the same progress.
- In **Settings**, **Multiplayer readiness** now shows **Discord sign-in** as **Ready** (**All 8 ready**).
- Discord login in the web game works exactly as before.

## 2026-12-04 — Guild roster readability polish (Godot client)

- When you are not in a guild yet, **Guild roster** now gives a friendlier prompt to join or found a guild and press **Load roster**.
- Member names wrap cleanly and **Online** / **Away** labels align neatly in both **Day** and **Snowy night**.

## 2026-12-04 — Guild roster (Godot client)

- On **Guild**, press **Load roster** in the new **Guild roster** card to see your guild's members: name, rank, and whether each one was active in the last 5 minutes (**Online** / **Away**). You are marked **(you)**.
- If you are not in a guild, it says so. On an older server it says the roster is not available yet.
- The list only changes after the server answers. Loading it changes nothing on the server.
- In **Settings**, **Multiplayer readiness** now shows **Guild roster** as **Ready** (**7 of 8 ready**).
- Nothing changes in the web client.

## 2026-12-04 — Guild presence Ready tooltip polish (Godot client)

- The **Guild presence** box on **Guild** now includes the last confirmed check time in its hover tooltip, matching **Map**'s Board presence box, and the **Multiplayer readiness** hover note explains what it reads from `GET /me`.

## 2026-12-04 — Guild presence marked Ready (Godot client)

- In **Settings**, the **Multiplayer readiness** card now shows **Guild presence indicator** as **Ready** (green). It reads **6 of 8 ready**.
- On **Guild**, press **Check sign-in**: the **Guild presence** line shows your guild, or **Not in a guild**. Nothing else changed.

## 2026-12-04 — Guild presence fallback polish (Server / Godot client)

- If the server's presence file cannot be loaded, `GET /me` now leaves out the online count instead of showing `0 online`, so the Godot client still shows your guild name and member count cleanly.
- The old web client continues to load and sign in unchanged.

## 2026-12-04 — Guild presence now shows real data (Godot client)

- The server now tells the new client which guild you are in. On **Guild**, press **Check sign-in**: the **Guild presence** line shows **Not in a guild**, or your guild's name, how many members it has and how many were active in the last 5 minutes.
- The **Multiplayer readiness** card in Settings still lists Guild presence as waiting on the server; that label will be updated in a later client build.
- Nothing changes in the web client.

## 2026-12-04 — Clearer Multiplayer readiness wording (Godot client)

- The **Multiplayer readiness** card in **Settings** now has clearer hover descriptions for every row and wraps long titles cleanly.
- As before, it is a fixed list for this build and never sends requests or changes your game.

## 2026-12-04 — Multiplayer readiness checklist (Godot client)

- **Settings** now has a **Multiplayer readiness** card at the bottom (scroll down). It lists the multiplayer pieces in the new client and marks each **Ready** or **Needs server change**.
- Ready today: switching between Local and Live servers, signing in with your login token, the Multiplayer status line on Home, Board presence and Board count on Map, and the New client banner.
- Still waiting on the server: Guild presence, the guild member list, and Discord sign-in.
- The list is fixed for this version of the client. It does not send anything to the server and does not change your game.

## 2026-12-04 — Clearer Board count fallback (Godot client)

- On **Map**, **Board count** now reads **No realms on the board yet** when the server's standings board is genuinely empty, and **Not available from the server yet** when the server does not share board data.
- Both **Board presence** and **Board count** update together from the same **Check board** check and keep your last confirmed count during an outage.

## 2026-12-04 — Board count on the Map page (Godot client)

- Under **Board presence** on **Map** there is now a **Board count** line, for example **Board count: 7 realms on the board**. It also appears when you hover the **Multiplayer** chip on **Home**.
- It fills in when you press **Check board**; it does not send anything extra.
- If the board has no realms yet, it reads **No realms listed yet**. During an outage it keeps the last confirmed count.

## 2026-12-04 — Welcoming "New client" banner polish (Godot client)

- The banner on the sign-in screen and **Home** now greets playtesters with **Welcome to the new Second Crown client** and explains clearly that your account and progress stay shared while the desktop client grows to replace the web game.
- The web game stays open at **http://129.153.17.72:8787/** whenever you need it, and **Open old client** opens it in your browser without sending anything from the Godot app.

## 2026-12-04 — "New client" banner (Godot client)

- The sign-in screen and the **Home** page now show a **New Second Crown client** banner. The Godot client is getting ready to replace the old web client.
- The old web client is still available for now: open **http://129.153.17.72:8787/** in a web browser, or press **Open old client** on the banner. Your account and token work in both.
- The banner is information only. It does not change your stores or send anything to the server.

## 2026-12-04 — Clearer Board presence wording (Godot client)

- When the server does not share board data yet, the **Board presence** line on **Map** now reads **Board presence: Not available from the server yet**.
- If the standings board is empty, it reads **Not on the board yet · no realms listed yet**.
- As before, it only updates after the server confirms a reply, and keeps the last confirmed line during an outage.

## 2026-12-04 — Board presence on the Map page (Godot client)

- The **Map** page's **Survey log** now has a **Board presence** line with a **Check board** button. Press it to see where your realm stands on the server's standings board, for example **Rank 2 of 3 on the board · 7 prestige**, or **Not on the board yet** if your realm is not listed.
- If the server does not share board data, it says **Board presence not available yet** and the rest of the page stays the same.
- It only changes after the server replies. If the server cannot be reached, the last confirmed line stays. Hover the Multiplayer line on **Home** to see it too.

## 2026-12-04 — Clearer Guild presence line (Godot client)

- The **Guild presence** line on the **Guild** page now sits in a dark box with a small status dot so it stays easy to read in both **Day** and **Snowy night**.
- When the server has not shared guild details yet, it reads **Guild presence: Not available from the server yet**. Hover it for a short note explaining that it checks with `GET /me` when you press **Check sign-in**.
- As before, it only updates after the server confirms a reply.

## 2026-12-04 — Guild presence line (Godot client)

- **Guild** now shows a **Guild presence** line under your sign-in check. Press **Check sign-in** and it tells you whether you are in a guild, and how many members are in it and online, once the server shares that.
- The server does not send guild details to the new client yet, so for now the line reads **Guild data not available yet**. Everything else on the Guild page works as before.
- Hover the **Multiplayer** bar on **Home** to see the same line.
- Like every other panel, it only changes after the server confirms a reply; a failed check keeps what you saw last.

## 2026-12-03 — Clearer Multiplayer status line (Godot client)

- The **Multiplayer** bar at the top of **Home** now has a small status dot beside it: neutral while waiting for the first reply, green on the **Live (Oracle)** server, and gold on a **Local** server.
- Hovering the **Multiplayer** bar or the top-bar server badge shows the same clear explanation of whether other players can see your server, along with the last confirmed route.
- As before, the line only updates after the server confirms a reply; pending, refused, or failed checks leave the last confirmed time in place.

## 2026-12-03 — Multiplayer status line (Godot client)

- **Home** now starts with a **Multiplayer** line. It tells you which server you are on: **Live server (Oracle)** is the shared playtest server that the web game and other players use; **Local server (this PC)** is a test server only you can see.
- It also shows when the server last confirmed a reply. Before the first one it says **waiting for the first confirmed reply**. If the server cannot be reached, the line keeps the last confirmed time instead of guessing.
- Hover the line (or the **Local** / **Live (Oracle)** badge in the top bar) for more detail.

## 2026-12-03 — Clearer Local vs Live server status (Godot client)

- On the sign-in screen, **Local** or **Live** highlights to show which server is selected. Typing `live` shows the live Oracle address in the hint below without contacting the server yet.
- After signing in, a small badge in the top bar (**Local** or **Live (Oracle)**) shows which server you are on. Hover it to see the full address. **Home**, **Settings ▸ Connection**, **Log out**, and the bottom status line also name whether you are talking to the local or live server.
- If a server cannot be reached, times out, or sends back a web page or unexpected reply, you get a clearer **Server unavailable** message (such as checking that your local server is running or switching to **Live**), and your last confirmed balances and progress stay untouched on screen.

## 2026-12-03 — Pick your server (Godot client)

- The sign-in screen has **Local** and **Live** buttons next to **Server address**. **Live** fills in the playtest server (`http://129.153.17.72:8787`); **Local** fills in a server on your own PC. Then sign in with your game token or play as a guest.
- A line under the address says which server it is and where the address came from.
- A brand-new install starts on **Local**. If you already signed in before, the shell remembers your server.
- If the address is wrong and answers with a web page, you see **Server unavailable** with a hint to check the address.

## 2026-12-03 — Easier-to-read Map locations

- Look for **Location features** on each of the six atlas cards. The icons move more gently, and Greyspire's ridge and Mirefen's lily pads are easier to see.
- **Refresh map** checks your sign-in. If the check fails, the Survey log keeps the last confirmed account name and time. The atlas shows location previews. Travel and scouting are unavailable.

## 2026-12-03 — Map location cards and living map icons (Godot client)

- **Map** now starts with a **Survey log**: when the server last confirmed your account and who is signed in.
- Press **Refresh map** (in the log or the footer) to check with the server. The panel only changes after the server answers. If it can't be reached, you see why and the last confirmed time stays on screen.
- Six location cards: **The Hold**, **Greenwood**, **Barrow Hills**, **Greyspire**, **Saltmere Coast** and **Mirefen**. Each shows its type (like **Peak** or **Shore**), a short line about it and what is found there in a dark box.
- New living map icons: a snowy mountain with drifting mist, a boat bobbing off a sandy coast and a marsh pool with lily pads and swaying reeds. They stay easy to see in Day and Snowy night.
- These are previews. Travel and scouting are not on the server yet.

## 2026-12-03 — Clearer Events previews

- The six cards mark their times as examples. The omens are larger and move more gently, with clearer details on the banner, wheat sheaf and moon.
- **Refresh events** checks your account with the server. A failed check keeps the last confirmed name and time on screen. Live events are unavailable.

## 2026-12-03 — Event cards and living omens (Godot client)

- **Events** now starts with an **Event log**: when the server last confirmed your account and who is signed in.
- Press **Refresh events** (in the log or the footer) to check with the server. The panel only changes after the server answers. If it can't be reached, you see why and the last confirmed time stays on screen.
- Six event cards: **Gathering Storm**, **Harvest Festival**, **Border Raid**, **Red Comet**, **Golden Harvest** and **Blood Moon**. Each shows its type (like **Weather** or **Omen**), a short line about it and when it happens in a dark box.
- New living omens: a comet with a glowing tail, a wheat sheaf swaying in the wind and a moon slowly turning red. They stay easy to see in Day and Snowy night.
- These are previews. Live events are not on the server yet.

## 2026-12-03 — Easier-to-read Quests

- Quest descriptions and goals have more room in Day and Snowy night. The six icons move more gently, and the map keeps its route and destination visible.
- **Refresh quests** confirms the account name and time in the Quest log. A failed check leaves the last confirmation visible. The cards are previews, and quest progress is unavailable.

## 2026-12-03 — Clearer Quest cards (Godot client)

- **Quests** now starts with a **Quest log**: when the server last confirmed your account and who is signed in.
- Press **Refresh quests** (in the log or the footer) to check with the server. The panel only changes after the server answers. If it can't be reached, you see why and the last confirmed time stays on screen.
- Six quest cards: **First Steps**, **Daily Muster**, **Supply Cache**, **Wolf Bounty**, **The Old Roads** and **The Second Crown**. Each shows its type (like **Bounty** or **Story**), a short line about it and its goal in a dark box.
- Each card has a small moving icon: a scroll, a waving banner, a chest that peeks open, a gleaming sword, a map whose route draws itself, or a crown.
- These quests are a preview. The server does not track quest progress yet, and the cards say so.

## 2026-12-03 — Easier-to-read Research progress

- Costs and durations are brighter in Day and Snowy night. The cards keep paid costs easy to spot, and the icons move more gently.
- **Refresh research** checks with the server. The desk shows a short message beneath the confirmation time while it waits. A failed check explains why and leaves your last confirmed progress and balances visible.

## 2026-12-03 — Clearer Research cards (Godot client)

- **Research** now starts with a **Research desk**: when the server last confirmed your research, how many techs you have finished, and what is in progress.
- Press **Refresh research** (on the desk or in the footer) to check with the server. The cards only change after the server answers. If it can't be reached, you see why and the last confirmed research stays on screen.
- Each card shows the tech's type (like **Drill** or **Scholar**), a short line about what it is, its bonus, what it needs, its cost and time in a dark box, and a status badge next to **Start** or **Claim**.
- Watch Rota has a new moving icon: a brass lens sweeping over a watch map. The others (banner, flask, gear, quill on a scroll, star over a book) stay the same.

## 2026-12-03 — Clearer Bank balances and listings

- Ledger amounts are easier to spot in dark insets. The icons move more gently, and the withdrawal note keeps its cross visible.
- **Refresh ledger** sits next to the last confirmed time. Pending and failed refreshes leave the previous balances and listings visible. The practice ledger accepts game tokens from Discord-linked accounts.

## 2026-12-03 — Clearer Bank ledger cards (Godot client)

- Each **Bank** ledger card now says what kind of entry it is: **Listing**, **Sale**, **Purchase**, **Market sale** (two other players traded) or **Withdrawal**, with the item, like **Sale · Iron**.
- Under the title, a short line gives the amount, like **2 Iron for 15 gold** or **4 Iron · was 12 gold**.
- A small moving icon shows the type: a swinging price tag, a coin landing on a stack, a sack with a coin leaving, tipping scales, or a note being crossed out.
- Press **Refresh ledger** to update. The cards change only after the server confirms.

## 2026-12-03 — Clearer Guild role previews

- **Roster preview** shows Leader, Officer, Member and Recruit. Each role has a dark description inset and a calmer icon. Member lists are unavailable in the shell.
- Use **Check sign-in** on the page or in the footer. A successful check updates the name and time in **Account check**. Pending or failed checks keep the previous confirmation visible and the role cards stay in place.

## 2026-12-03 — Guild roster cards (Godot client)

- **Guild** now shows a card for each guild role: **Leader**, **Officer**, **Member** and **Recruit**. Each has a small moving icon — a crown, a shield with a star, a waving banner and a quill signing its name — plus a short line about what the role does.
- A dark line at the bottom of each card says when the roster was last checked. No names show yet, because the server does not share guild members yet.
- Press **Refresh roster** on the page or in the footer. The cards change only after the server confirms. If the server can't be reached, the last confirmed time stays and the reason is shown.

## 2026-12-03 — Clearer Skills progress previews

- Each skill card groups **Level —**, **— XP** and an empty track in a dark inset. Progress is unavailable in the shell. The Fishing leap is gentler, and sparks, glints and flakes are softer.
- Use **Check sign-in** in the panel or footer. A successful reply updates the time in **Account check**. Pending or failed checks keep the previous time visible, and the skill previews stay in place.

## 2026-12-03 — Clearer Skills page with a new Fishing skill (Godot client)

- **Skills** now starts with an **Account check** card that shows when the server last confirmed your sign-in, with a **Refresh** button beside it.
- Each skill has its own card with a small moving icon, a title and a short description. **Fishing** is new: a little fish jumps back and forth over the water.
- Every card shows **Level —** and **— XP** for now, because skill XP is not saved on the server yet. A dark line at the bottom of each card says when it was last checked.
- Press **Refresh** on the page or **Refresh skills** in the footer. The cards change only after the server confirms. If the server can't be reached, the last confirmed time stays and the reason is shown.

## 2026-12-03 — Clearer Combat previews

- **Preview** switches between Forest and Mountain pass scenery. The mountain trail is clearer, and the campfire, sword, shield and banner move more gently.
- Use **Check sign-in** on the page or in the footer. The last confirmed sign-in stays visible while the check runs or if it fails. Training duel, Hold defence and Banner raid stay marked **Soon**.

## 2026-12-03 — Clearer Combat page with fight cards (Godot client)

- The **Combat** page now starts with an **Account check** card that says when the server last confirmed your sign-in, with **Refresh status** beside it.
- **Zones** still has **Forest** and **Mountain pass**. **Preview** only changes the scenery behind the page.
- A new **Fights** row shows **Training duel**, **Hold defence** and **Banner raid**, each with a small moving icon: a sword, a shield and a banner. They are marked **Soon** — you cannot start a fight yet.
- Press **Refresh status** on the page or in the footer. The cards' status lines change only after the server confirms.

## 2026-12-03 — Character profile and icon polish

- Find the last confirmed profile check on the hero card. The Account, Motto and Crest cards put their values and change status in dark insets.
- The scroll keeps two lines visible as it writes a third. The helm, shield and snow move more gently, and the shield star is clearer.
- Use **Refresh character** on the page or in the footer. Your existing portrait, profile details and check time stay visible while the server responds or if the request fails.

## 2026-12-03 — Clearer Character cards (Godot client)

- The **Character** page opens with a hero card: your portrait, your name, a title such as **Guest of the Moon crest**, and a line that says when the server last confirmed your profile.
- Under it, **Account**, **Motto** and **Crest** each get their own card with a small moving icon: a helmed figure, a scroll that writes itself, and a shield in your crest's colour.
- When a confirmed refresh changes your motto or crest (you set these in the web game), that card's icon briefly glows green and the card says **Changed at the last check**.
- Press **Refresh character** on the page or in the footer. The cards change only after the server confirms the read.

## 2026-12-03 — Clearer Inventory balances and refresh feedback

- Look below the **Store** or **Vault** badge for the balance and latest change in a dark inset. The banner ripples more gently and the relic's glow is softer.
- Use **Refresh inventory** in the panel or footer. Inventory waits for both reads before updating. If one read fails, its last confirmed balance stays visible. The footer explains what happened to each read.

## 2026-12-02 — Clearer Inventory item cards (Godot client)

- Each **Inventory** card now says in a few words what the item is for, under its name and **Store** or **Vault** badge.
- The item icons are a little larger. When a confirmed refresh changes an item, its icon rim briefly lights green for a gain or amber for spending, just like Home.
- Press **Refresh inventory** on the page or in the footer. The cards change only after the server confirms the read.

## 2026-12-02 — Clearer Home resource cards (Godot client)

- The **Home** resource cards show what each resource is for and put the confirmed balance in a dark **In store** inset.
- The larger icons move more gently. A confirmed gain briefly lights the rim green, and spending lights it amber. Leaving Home clears the highlight while keeping the confirmed change on the card.
- Use **Refresh stores** in Home or the footer. While the server responds or if the check fails, Home keeps the last confirmed balances, changes and time visible.

## 2026-12-02 — Clearer style controls in Settings (Godot client)

- In **Settings ▸ Style**, the active **Day** or **Snowy night** button has a gold outline and says **active**. Style changes are saved on this device, even during an account check.
- **Account confirmed at** shows the last time the server confirmed your account. Use **Check sign-in** from either card or the footer. A successful check updates the time. While it runs or if it fails, the last confirmed time stays visible.

## 2026-12-02 — Map page with living region icons in the Godot client

- Open **Map** under **Realm** to preview **Hold**, **Forest** and **Hills**. Travel and scouting are unavailable in the shell.
- In **Day** and **Snowy night**, the keep has a framed gold window, the forest leaf drifts more gently, and the hillside has a clearer trail.
- Use **Check sign-in** on the page or in the footer. A successful check updates **Account check**. During an outage, the last confirmed name and time stay visible and the cards stay in place.

## 2026-12-02 — Events page with living omens in the Godot client

- Open **Events** under **Realm** to preview **Storm**, **Festival** and **Raid** notices. Live events are unavailable in the shell.
- In **Day** and **Snowy night**, the storm bolt stays steady, the festival fire sways gently, and the raid banner has a clearer stripe.
- Use **Check sign-in** on the page or in the footer. A successful check updates **Account check**. If the server is down, the last confirmed name and time stay visible and the notice previews stay in place.
- The sidebar entries are a little shorter so everything, including the footer, fits on screen.

## 2026-12-02 — Quests page with living scrolls in the Godot client

- Open **Quests** under **Realm** to preview **Tutorial**, **Daily** and **Story**. Quest progress is unavailable in the shell.
- The scrolls are larger and move more gently. Two dark lines stay visible as a third appears and fades in **Day** and **Snowy night**.
- Use **Check sign-in** on the page or in the footer. A successful check updates **Account check**. An outage keeps the last confirmed name and time, and the preview cards stay in place.

## 2026-12-02 — Guild roster cards with living banners in the Godot client

- Open **Guild** under **Realm**. **Roster preview** shows Members, Invitations and Member ranks while roster data is unavailable in the shell.
- The three banners are larger and brighter. Their folds move more gently in **Day** and **Snowy night**.
- Use **Check sign-in** on the page or in the footer. A confirmed reply updates the name and time in **Account check**. Pending and failed checks keep the previous confirmation, and the roster preview stays in place.

## 2026-12-02 — Ledger cards with ink pips on the Bank page in the Godot client

- Open **Bank** and press **Refresh ledger**. Recent listings now show as small cards in two columns, newest first.
- Each card labels when the shell first saw the current status and uses a badge for **Open**, **Sold** or **Withdrawn**.
- The quill writes more slowly. Its steady blot is gold for open, green for sold and grey for withdrawn in both styles.
- The cards only change after the server confirms a refresh. Unchanged listings keep their quill animation during the update. Use a game token from a Discord-linked account to see the ledger.

## 2026-12-02 — XP bars on the Skills page in the Godot client

- Open **Skills** under **Training**. Each card shows **Progress unavailable**, an outlined XP bar and **— XP** in both **Day** and **Snowy night**. The empty bars are a preview of training progress.
- Use **Check sign-in** on the page or in the footer to verify your account. A successful check updates the time in **Account check**. While a check runs or if it fails, the previous time stays visible.

## 2026-12-02 — Combat zone cards in the Godot client

- Open **Combat** to see the **Forest** and **Mountain pass** cards. The campfire moves gently, and a faint cloud drifts behind the mountain in both **Day** and **Snowy night**.
- Press **Preview** to switch the local scenery. The active card has a gold border and says **Previewing**. Switching sends zero server requests.
- **Refresh status** on the page or in the footer checks your sign-in. Both cards show the confirmed check time, and the previous time stays visible while a request runs or if it fails.

## 2026-12-02 — Character page in the Godot client

- Open **Character** under **Training**. The portrait keeps its face steady as the armour breathes and the banner moves gently in **Day** and **Snowy night**.
- Press **Refresh character** on the page or in the footer. Your name, account type, motto and crest update after the server confirms them. The banner takes the confirmed crest's colour, and **Last profile check** shows when the server replied.
- If the check fails, the page keeps the previous details and banner and says why. Level, Might, Guard and Renown appear in the hero stats preview while their values are unavailable.
- Set your name, motto and crest in the web game.

## 2026-12-02 — Inventory in the Godot client

- Open **Inventory** under **Hold**. The **Store** badges mark Food, Wood, Stone and Gold, and the **Vault** badges mark Banners and Relics. The pennant and gem animate more gently in **Day** and **Snowy night**.
- The line under each amount shows what changed since the previous confirmed update. Gains are green and decreases are amber.
- Press **Refresh inventory** on the page or in the footer. After both requests finish, the confirmed amounts update together with Home and Bank. If a request fails, that card keeps its prior amount and the footer says why.
- Guest vault cards say **Requires Discord**. Sign in with a game token from a Discord-linked account to check a practice vault.

## 2026-12-02 — Home resource cards in the Godot client

- **Home** shows larger Food, Wood, Stone and Gold balances with quieter animated icons. The coin stays face-on enough to see its crown in **Day** and **Snowy night**.
- The line below each balance shows what changed since the previous confirmed update. Gains appear in green with a plus sign and spending in amber with a minus sign. Confirmed research costs appear here too.
- Use **Refresh stores** below the cards or in the footer. The previous balances and changes stay visible while you wait. If the request fails, the footer explains why.

## 2026-12-02 — Easier-to-read Research cards

- Compare each tech's requirements, cost and duration on separate lines. The icons move more gently in **Day** and **Snowy night**.
- If a card says **No server stores** or **Stores short**, **Start** stays disabled. Use **Refresh** after the stores change on the server.
- **Start** shows **Paid** after the server confirms the debit. When the timer ends, **Claimable** means you can ask for the bonus. The card shows **Complete** once the server confirms the claim, and a failed request leaves the card available to retry.

## 2026-12-01 — Research tech cards in the Godot client

- **Research** now shows each tech as a card with its own small animated icon: a banner for Field Drills, a bubbling flask for Herb Lore, a turning gear for Tempered Steel, a writing quill for Scribes' Ledger, an hourglass for Watch Rota and a shining star for Royal Library.
- Each card lists what it needs, what it costs and how long it takes, and shows whether it is **Locked**, **Ready**, **Waiting**, **In progress**, **Claimable** or **Complete**.
- Press **Start** or **Claim** right on the card. The card only changes once the server agrees. If the server refuses or cannot be reached, the card stays as it was and the footer says why.
- Click a card to see full details on the right. The icons stay clear in both **Day** and **Snowy night**.

## 2026-12-01 — Settings account summary in the Godot client

- **Settings** shows your name, account type and ID, and the server you signed in to. The time says whether it came from sign-in or a later account check.
- Press **Check sign-in** in Settings or in the footer to refresh the summary. If the check fails, the previous details stay visible alongside the reason.
- **Log out** in Settings or the top bar asks first. **Stay signed in** is selected by default. Confirming forgets the saved sign-in and keeps your server address and display style. Keep your game token handy if you want to return to the same account.
- The Settings study has a dimmer candle, fewer drifting motes and slower window snow in **Snowy night**.

## 2026-12-01 — Guild page in the Godot client

- **Guild** under **Realm** shows planned Ranks, Treasury and Halls. **Members** shows **Roster unavailable in the shell** until the roster can be fetched safely.
- Press **Check sign-in** in Guild or in the footer to refresh the account name and confirmation time. If the server cannot be reached, the previous name and time stay visible with the reason.
- The great hall has gentler banners, a steadier hearth and a few softly fading embers in Day and Snowy night.

## 2026-12-01 — Skills page in the Godot client

- **Skills** under **Training** previews Farming, Woodcutting, Mining, Combat and Research. The icons keep their shape as they sway, turn pages or catch the light. In **Snowy night**, faint flakes drift at the edges.
- Press **Check sign-in** in Skills or in the footer to refresh the account confirmation time. If the server cannot be reached, the previous time stays visible with the reason.
- The cards describe planned training. Skill levels and XP will appear when they are available from the server.

## 2026-12-01 — Combat page in the Godot client

- Use **Forest** or **Mountain pass** to preview that zone. The gold highlight marks your choice, and the background uses softer mist and campfire light in Day and Snowy night. Your choice lasts for the current session.
- **Check sign-in** in Combat or the footer shows the time your account was last confirmed. If the server cannot be reached, the previous time stays visible with the reason.
- Hero, Expeditions and Raids are listed as planned features.

## 2026-12-01 — Bank in the Godot client

- A new **Bank** entry sits under **Hold**. It shows your practice vault (Gold, Iron, Banners, Relics) and the latest practice-exchange entries, newest first. Each card shows a time and what happened, such as "You listed 1 Banner for 40 gold."
- Press **Refresh ledger** in Bank or in the footer. The last confirmed balances and listings stay visible while the refresh runs or if it fails. Check the message under the balances for details.
- Sign in with a game token from a Discord-linked account to see the practice ledger. The Bank panel explains the requirement when a guest tries to refresh.
- The vault door has a steady glow, and the slower coin glints and lanterns sit behind the cards. **Style** switches between Day and Snowy night.

## 2026-12-01 — Living backgrounds in the Godot client

- The sign-in screen now opens on a valley at dusk with a distant keep and glowing lanterns. Leaves drift by day, and snow falls under the stars at night.
- Each menu section has its own moving scene behind the panels. **Home** shows the hold courtyard with banners and torches. **Research** shows a library with floating pages and stars in the window. **Guild** shows a hall with a crackling hearth. **Combat** shows a misty forest or mountain pass. **Settings** shows a quiet study.
- Under **Combat**, **Forest** and **Mountain pass** preview the two zone backgrounds. The choice is only a look for now.
- Quieter lanterns, thinner snowfall and softer mist keep the focus on the menu. You can still see the scenery through the main panels, while the sign-in form and smaller cards have solid backgrounds.
- Switch between **Day** and **Snowy night** with **Style**. Both looks show the same confirmed stores and research.

## 2026-12-01 — Clearer Godot sign-in and Research

- **Home** and **Research** are together under **Hold**. The top bar shows Food, Wood, Stone and Gold. Use **Style** to switch between warm Day and Snowy night.
- If sign-in fails, read the message below the form. **Wrong token** means the server refused the token. **Server unavailable** gives the address or reply problem.
- **Home** shows the latest balances confirmed for your account. Select **Refresh stores** to ask the server again.
- Open **Research**, then select a tech with the mouse or **Tab** to see its cost and requirements. **Start** charges the cost once the server confirms. When the timer ends, **Claim** unlocks the bonus after confirmation. Refusals and connection problems leave the confirmed view in place.

## 2026-12-01 — A new look for the game client (Godot, early test)

- The new client has its own sign-in screen. Paste your game token and press **Sign in**, or type a name and press **Play as guest**.
- If sign-in fails, the screen tells you why. **Wrong token** means the server did not accept your token. **Server unavailable** means the server could not be reached.
- After sign-in you see a menu: your name and stores along the top, categories on the left, and actions along the bottom.
- **Home** shows your stores as the server last confirmed them. Press **Refresh** to ask again.
- **Research** lists all six techs. Click one to see what it needs and costs. Press **Start** to begin it, then **Claim** when the timer runs out. The server does the timing.
- Skills, Guild and Combat are marked *soon*.
- **Style** switches between **Day** (warm brown) and **Snowy night** (slate blue with falling snow).
- This is an early test build that you open in Godot. The web game has not changed.

## 2026-12-01 — New Cloud tab; your web stores reach the server

- **Guild (server)** and **Research (server)** now have their own tab: **☁ Cloud**, at the end of the tab bar. The Kingdom tab is back to how it was before.
- Raid notices about your hold appear on the Cloud tab. The count can update while you play on another tab.
- The web game now sends your Food, Wood, Stone and Gold to the server every few seconds. Donations and research are paid from that count, and you no longer need the Godot client to set it.
- **Server stores** shows the last confirmed balance and tells you when a report is capped or delayed. A confirmed store action updates your strip and keeps anything you earned or spent while waiting. A declined action leaves the strip alone.
- If loot has been claimed and the new balance is still pending, use **Refresh from server** before your next store action. Sign-in is under **Show tools → Cloud**.
- If you use the Godot client and the web game on the same account, both send stores to the server. The one that reported most recently is used.

## 2026-12-01 — Guild and Research in the web game

- The **Kingdom** tab has two new sections below everything else: **Guild (server)** and **Research (server)**. They show the same guild and research as the Godot test client.
- Sign in on **Show tools → Cloud** first (guest or Discord). Signed in, you see your own server stores, guild and research. Without signing in, this browser gets its own id.
- **Guild:** see the treasury and your stores on the server, and donate. Raise halls and the guild tier. Build timers count down in real time.
- **Research:** start a technology and watch the real-time countdown. Press **Claim** when it says ready. The server decides; nothing changes until it says yes.
- If your hold was raided, an outcome card with the raid time appears above the server sections, below the board. It stays there as you switch tabs. Click **×** to dismiss it.
- **Action declined** gives the server's reason and keeps your confirmed balances. **Sign-in needed** pauses server actions until you sign in again through **Show tools → Cloud**. **Server unavailable** keeps the last confirmed view. Use **Refresh from server** to reconnect.
- For now, your web stores are not sent to the server. The server's count of your stores comes from the Godot client on the same account.

## 2026-12-01 — Research

- A new **Research** tab sits next to Guild. It has six technologies. Each costs stores, takes real time (30 seconds to 5 minutes) and gives your hero a bonus: Attack, max HP, Strength, skill XP, Defence with a longer offline limit, or the Library (opens the mastery 95% checkpoint without an Academy).
- Pick a technology to see its cost, reward and duration on separate lines. Some technologies require earlier ones, and only one can run at a time.
- The countdown shows real time remaining. Hover it for the service's exact finish time.
- Press **Start**. The server takes the cost from its count of your stores, and your strip goes down once it says yes. If the server counts too little, nothing is taken and the tab says how much it counts.
- The timer runs on the server's clock, even while you are offline. When it ends you get a **Research ready** message. Press **Claim** to get the bonus. Nothing is added before the server confirms the claim.
- **Hero ▸ Kingdom** shows your research bonus in violet. The Research tab shows the total from claims the service has saved.
- The Staff tools tab button is now called **Staff** so the tabs fit.

## 2026-12-01 — Raid notices go to the right player

- A visit card you share now records your account. If someone raids that hold, the notice goes to your account, even when another player uses the same display name.
- If you were signed in to the server when you pressed **Share mine**, the card uses your server account. If you were offline, it uses this device's profile. Notices for that card still reach you after you sign in on the same device.
- Older visit cards still work. The Visit tab says when raid notices use the holder's display name. If two people share that name, either can receive a notice from an old card. Use **Share mine** while signed in to share an account-addressed card.
- Use **Plan raid** in the Visit tab to open the raid options. If the Raid tab asks for a freshly shared card, you can still look around the current snapshot. Ask its owner to share a new copy before declaring a raid.
- In local play, hover the preview card to see which account the notice is for.

## 2026-12-01 — Raid notices and last-seen status

- The guild roster keeps each member's last-seen time and activity after a server restart.
- When someone raids your shared hold snapshot, your next guild sync can show a top-left card with the result, loot taken and building damage. (Since the account-id update, notices follow your account, not your display name.)
- Hover over a card to read the full details and pause its timer. Click to close it, or let it advance after twelve seconds. The footer shows how many notices are waiting.
- Unread notices survive a server restart. The server marks each notice read when it includes it in a reply.
- In local play, the card previews what the owner of a visited hold would receive after your raid is saved. Raids on rival provinces have no defender notice.

## 2026-12-01 — The server checks how fast your stores grow

- **What changed.** The server caps each store's reported increase at **60 per second** since the last report that changed its balance, with up to 12 hours counted. A first report can hold up to **20,000** per store. Spending is accepted, and the server credits confirmed raid loot.
- **Stores · Growth limit.** The strip uses the accepted balance and keeps any spending or income that happened while the report was pending. The toast names a single balance or gives a count for several. Hover the **Stores** note to see each accepted amount.
- **Testing buttons.** **Gather all +25** and the **+25** buttons still work offline, but on a real server they count toward the cap.
- **Playing locally** (no server) is unchanged: the built-in guild does not cap your stores.

## 2026-12-01 — Guild donations are paid on the server

- **What changed.** When you press **+25 Wood**, the strip keeps showing your total while the request is pending. Other actions use the amount left after setting aside the 25. The strip deducts it when the service confirms. Save and load wait for that reply.
- **Need 25 Wood · server counts 10.** The copy on the server is short, so your balance and the treasury stay as they were. The game reports your stores when they change. Check the server count before trying again.
- **Playing locally** (no server) works the same way: the built-in guild keeps its own count and makes the same check.
- **Same rules.** Timers still run on the server's clock, nothing changes until the server confirms it, and your login token still decides who you are.

## 2026-12-01 — Sign in to the game server from the Godot test bench

- **Sign in.** In the **You** tab, the line under Discord shows the game server. Press **Guest** to get a guest account on the server. Or press **Token**, paste the token from the web game (browser **F12** ▸ **Application** ▸ **Local storage** ▸ `sc-cloud-token`) and press **Use**.
- **Check it.** The chip and You tab show **Online**, **Signed out**, or **Local**. **Checking** means sign-in is pending. **Offline** means the server connection is down. Hover You for details.
- **Refused?** Your guild and raid views stay on screen and new requests pause. Open **You ▸ Token** to check a new token or select **Forget** to sign out. That makes **Guest** available again.
- **Forget** removes the token from this PC. On HTTP, guild and raid requests then use your local profile ID. The local stub keeps using your local profile and local saves.
- **Same rules.** Build and raid timers still run on the server's clock, and nothing changes until the server confirms it.

## 2026-11-30 — Connecting to the Node guild and raid server (Godot test bench)

- **Connect locally.** Run `node server/index.mjs` from the repo root. In **Staff tools ▸ Server ▸ Guild service**, paste the base URL printed by Node (usually `http://localhost:8787`) and press **Use HTTP**. Visit `http://localhost:8787/api` to check the route list. The **Oracle** preset fills the hosted address for a deployed server.
- **Everyone on that server shares one guild.** The first player to found it is the Guild Master. Others can see it; joining is not built yet.
- **The server keeps the time.** Hall builds take 20 s per tier and raids march 30 s on the server's clock, whatever your PC clock says. Nothing counts until the server confirms it.
- **If the first connection fails,** **Fallback on connect** switches the session to local saves and shows why. After a successful connection the dock keeps the last confirmed view and retries on the same server. A refusal such as an oversized request shows its reason.

## 2026-11-30 — The guild can talk to a real server (Godot test bench)

- **Nothing changes by default.** The guild and raids still run on this PC unless you switch.
- **Switch to a server.** Open **Staff tools ▸ Server ▸ Guild service**, type the server address and press **Use HTTP** or Enter. **Use local stub** switches back. Hover the status for the saved address and details. Guild and raids share this setting.
- **Try it on one PC.** Run `dotnet run --project godot/core/Game.Core.Server`, then press **Use HTTP** with `http://localhost:8790`.
- **If the first connection fails,** **Fallback on connect** opens the local guild and raid saves and explains why. Turn it off to stay on HTTP and retry. If the connection drops after you have connected, the dock says **retrying** and keeps the last confirmed guild and raids.
- Use the localhost test server for this prototype. The **Oracle** button fills the live server address. A server without the guild endpoints shows **API missing (404)**.

## 2026-11-30 — Raid other holds (Godot test bench)

- **Guild ▸ Raid.** Pick a target with **◂ / ▸**: Greywater Ford (easy), Thornfield March or High Cairn (hard). Press **Declare raid**. Your raiders march for 30 seconds while your hero keeps fighting at home.
- **Read the confirmed result.** When the service replies, **Victory** or **Repelled** stays visible above the loot, any building wear, and the arrival time. Hover the outcome for the full local times. Open **Replay** and scroll through the recorded events. `+00:30.0` means 30 seconds after declaration. **Result** returns to the summary.
- **Loot lands once.** Won stores are collected automatically when the service confirms the saved claim. **Loot pending** means collection is still waiting.
- **Plan a raid while visiting.** **Plan raid** in **Guild ▸ Visit** picks that hold and opens the Raid view. Press **Declare raid** there to send the request. The visit stays read-only and the card labels the **Service raid** result separately from the saved stores.
- **Scout** opens a province (look-only) so you can see the building your raid damaged.
- One raid at a time, and 5 minutes before you can hit the same target again.

## 2026-11-30 — The guild now asks a "server" before anything changes (Godot test bench)

- **Check the guild reply.** Treasury and Halls show **Waiting**, **Confirmed**, or **Declined** with the reason. Hover the status for details and recent activity. A donation holds stock while waiting and updates both balances when confirmed. **Save pending** means the local service accepted the action and will retry writing its file.
- **See the last guild activity.** **Last seen** in the guild hold names the most recently active other member and what they were doing. Hover the role button in **Guild ▸ Treasury** to see everyone's last activity. Hall countdowns follow wall-clock time, and a hall grants its bonus after the service confirms completion.
- **Visits stay read-only.** The visit card shows when the snapshot was saved, what the hero was doing then, and an estimated expedition return when available. Click tiles to inspect them. Press **Esc** to return home before changing the board or managing the guild.
- Your existing `guild.json` loads unchanged.

## 2026-11-30 — Timers now run on real-world time (Godot test bench)

- **Expeditions, guild hall builds and skill cooldowns count down in real time.** Each one remembers the real moment it ends, so closing the game does not pause it: a hall that was due at 14:33 is finished when you come back at 15:00.
- **See when it ends.** Expeditions and hall builds show the time left beside their local finish time, for example `42s left · 14:32:47`. Gold skill labels count down until ready. Building actions show tenths of a second, and hovering a timer gives its dated local deadline.
- **While you were away** shows how long you were gone and when you came back. If you hit the offline limit, the card gives the time counted for combat or rest on its own line. The limit is one hour plus your kingdom bonus. Expeditions due after the limit still come home with their rewards.
- **Staff.** Use **Staff tools ▸ Server ▸ Skip +1 min** or **Skip +10 min** to move the timer clock forward. The board's day/night clock follows the sky cycle.
- Older hero and guild saves still load and keep the time they had left.

## 2026-11-30 — A guild of your own, and visiting other kingdoms (Godot test bench)

- **Nothing changes in the web game.** This is the separate Godot test bench.
- **Found a guild.** Open **Guild ▸ Treasury** and press **Found guild**. You are the **Guild Master**. Click the button showing your current rank and name to switch between yourself and the two local stand-ins, Bryn (Officer) and Odo (Member). Hover it for each rank's permissions and the roster's contribution totals.
- **Fill the treasury.** The four **+25** buttons give 25 of a store from your own board to the guild. Every rank can donate. Hover a button to see how much you have at home. The guild balances stay visible above the activity log.
- **Raise guild halls (Guild ▸ Halls).** Pick a hall with **◂ ▸** and press **Build** or **Upgrade**. Officers and the Guild Master can build; members cannot. One hall builds at a time, and it keeps building while the game is closed. The War Hall, Sanctum, Hospice and Bastion are open from the start; the Caravanserai and Storehouse need guild tier 2.
- **Unlock tiers.** Only the Guild Master can raise the guild to tier 2 and 3. A hall can't go above the guild's tier.
- **Your hero gets the bonus.** Finished halls add to your kingdom's bonus. **Treasury** shows it above the activity log and **Hero ▸ Kingdom** labels it separately from your personal hold's bonuses. **View hold** shows the guild board with gold tier pips. Click a hall to see its condition and tier.
- **Visit someone (Guild ▸ Visit).** Pick a hold with **◂ / ▸** and choose **Open snapshot**. The **Read-only** card shows the owner, activity, bonuses, hero and saved stores. Click a tile to inspect it. The outline marks the tile you picked. Use the arrows, mouse wheel and **Q / E** to look around, then **Esc** or **Leave visit** to return home.
- **Share your kingdom.** From home, **Share mine** creates a new file with your board and hero in `%APPDATA%\Godot\app_userdata\Second Crown Buildings\visits\`. A friend can put the file in the same folder on their machine. Try the built-in Ashford Hold snapshot to see how it works.
- **Small fix:** after saving or loading, the message at the bottom of the dock now replaces the scout line for 10 seconds instead of making the dock taller.

## 2026-11-30 — Gear sets, sidegrades and a mastery pool (Godot test bench)

- **Nothing changes in the web game.** This is the separate Godot test bench.
- **Expeditions find special gear.** Each returning expedition has a good chance to bring back a set piece or a "sidegrade". It goes into your stash (a toast tells you). Nothing you find is ever thrown away, so your old gear is still there.
- **Choose your gear.** Open **Hero ▸ Skills & gear** and hover a slot to see what clicking will equip. The tooltip lists everything you own for that slot, with its stats and any special effects. Click again to keep cycling, including back to an older item with stats you prefer.
- **Gear sets** change *how* your hero fights once you wear both pieces:
  - **Warden's Watch** (hat + shield): your hero raises **Guard** by itself when below half health — even while you're away.
  - **Outrider's Kit** (sabre + leathers): **Quick Strike** is ready twice as often.
  - **Pilgrim's Vestments** (cowl + habit): **Second Wind** heals half your health and comes back sooner.
  The **Sets** line shows all three counts and marks each completed set with a gold ✓. Active effects appear on the next line. Taking off a piece ends the bonus. The best plain gear still offers higher stats.
- **Sidegrades** show up in blue when worn and are named in the slot tooltip. The **Ash Quarterstaff** splits XP between your trained skill and Defence (Attack if you are training Defence). The **Herbalist's Cloak** makes your hero step back and rest when badly hurt. The **Parrying Dagger** lets Guard keep your swing.
- **Mastery pool (Hero ▸ Mastery).** Fighting fills it and a knock-down costs 2.5%. At **10%** you get back up faster. At **25%** building actions recharge faster. At **50%** skills recharge faster with a working **Barracks**. At **95%** your hero uses Quick Strike on their own with a clean **Academy**. Each row says whether its bonus is active, below threshold or needs a building. **Rally (0)** spends 10% to refresh every skill when one is on cooldown. If you fall below a checkpoint, its bonus switches off until the pool refills.

## 2026-11-30 — Clearer skill slots and offline choices

- Open **Hero ▸ Combat** to see the three numbered slots. Click a skill or press **7**, **8**, or **9**. The gold highlight shows what is queued. The log tells you when a new skill replaces it, when you cancel it and when it fires.
- **Offline combat On** continues your current fight while away and can get your hero knocked down. **Off** spends that time resting, and expeditions still return. If you are already resting, the hero stays at rest while away.

## 2026-11-30 — Step into your hero's fights, and choose whether they fight while you're away (Godot test bench)

- **Nothing changes in the web game.** This is the separate Godot test bench.
- Open **Hero ▸ Combat**. A small bar appears at the bottom of the screen with three skills. Your hero still fights by themselves; the skills let you step in:
  - **Quick Strike (7)** — swing right now instead of waiting.
  - **Guard (8)** — block every hit for 3 seconds.
  - **Second Wind (9)** — heal about a third of your HP.
- Press a skill and it takes the place of your hero's next swing (within about half a second). The log says what happened. A skill that's cooling down shows the seconds left. Press a gold (queued) skill again to cancel it.
- Skills make fights **faster and safer**, not stronger forever. If you never touch them your hero still levels up, just with more knock-downs.
- **Offline combat** (right side of the bar): **On** means your hero keeps fighting while the game is closed — without skills, so tough foes knock them down more. **Off** means your hero rests while you're away (no kills, but expeditions still come back).

## 2026-11-30 — Clearer Kingdom bonuses and expeditions

- Open **Hero ▸ Kingdom** for the current bonuses and your offline time limit. Scroll the building list to see where the bonuses come from and which buildings are worn, damaged or unfinished.
- **Send expedition** shows the trip time before launch and a countdown after launch. When the party comes back, the view shows the Gold earned. You can also select the Barracks or Gate and press **5**.
- The default board counts up to **1h 45m** offline. A worn Cottage contributes **7m 30s** to the limit.

## 2026-11-30 — Your kingdom helps your hero (Godot test bench, not in the game yet)

- **Nothing changes in the web game.** This is the separate Godot test bench.
- Buildings on the board now give your hero bonuses. Open **Hero ▸ Kingdom** to see them: the total at the top, then one line per building.
  - **Academy** +10% and **Chapel** +5% skill XP.
  - **Archery Range** Attack +4, **Barracks** Strength +4, **Watchtower** Defence +3, **Gate** Defence +2.
  - **Infirmary** +6 max HP.
  - **Granary** +30 min and **Cottage** +15 min to how long the hero keeps fighting while you are away (1 hour without them).
  - **Stables** make expeditions 18 s faster.
- A **worn** building gives half its bonus. A **damaged** building or one still being built gives nothing. Repair it and the bonus comes back.
- **Expeditions:** select the **Barracks** or the **Gate** and press **Expedition** (or **5**), or use **Send expedition** in **Hero ▸ Kingdom**. The party is out for 60 s (42 s with Stables). It comes back with XP for your training style, some Vitality, gold, and sometimes gear. One at a time. It also returns while you are away; **While you were away** counts it.

## 2026-11-30 — A clearer Hero tab

- Open **Hero ▸ Combat** for your foe, training style, health and the recent combat log. Scroll over the log for older entries. **Skills & gear** shows what you have trained and equipped.
- **While you were away** groups combat totals, skill gains and gear. It shows how much time counted when you were away for more than an hour. Press **Continue** or **Esc** to close it.
- If the test bench cannot read your hero file, it keeps the file and pauses hero saving for that session.

## 2026-11-30 — A hero who fights while you are away (Godot test bench, not in the game yet)

- **Nothing changes in the web game.** This is the separate Godot test bench (`godot/buildings/`).
- A new **Hero** tab sits next to **You**. Your hero fights on their own. Watch the combat log, the hit-point bars and the four skills (Attack, Strength, Defence, Vitality) level up.
- Pick what to train with **Attack**, **Strength** or **Defence**. Use **◂ / ▸** on the foe button to choose a tougher foe. **Rest** stops the fight so the hero heals faster.
- Foes drop gold (it goes into your **Gold** on the top bar) and sometimes gear. Better gear is put on straight away.
- Close the game and come back later: a **While you were away** card shows what your hero did. Up to **one hour** counts for now.

## 2026-11-30 — Upgrade notice on the website

- A short **System upgrade in progress** strip now shows at the top of the game page. You can keep playing; some things may change or briefly misbehave while the upgrade runs.
- Click **✕** to hide it. It stays hidden on that browser until a new notice goes up.

## 2026-11-30 — Clearer sign-in in the Godot test bench

- Enter a display name and press **Enter** or click **Enter the hold**. The card explains the Discord status and shows any errors beside the form.
- **Discord pending** means a placeholder was saved on this device. Find the same status under your name in the top bar or open **You** to unlink it.
- Testers can open the gold **Staff tools** button after sign-in. **◂** goes back to Build, Stores and You. Signing out locks the tools. See the prototype README for the launch and profile flags.

## 2026-11-30 — Sign in and staff tools in the Godot test bench (not in the game yet)

- **Nothing changes in the game.** This is the separate Godot test bench (`godot/buildings/`).
- The first time you open the board, a **Sign in** card asks for your name. Type it and press **Enter**. Next time you go straight in.
- **Link Discord** (on that card or in **You**) only saves a placeholder for now. The top bar says **Discord ?** until a server can check it.
- **Sign out** is in **You**. It brings the Sign in card back.
- Testing tools (time, weather, wear, fire, skirmish, free resources, saves, exports) are now **staff only**. A normal player sees **Build**, **Stores** and **You**, and time moves on its own.
- Testers who need the tools: start the game with `-- --as-staff`, or set `"staff": true` in your `player.json` (steps in `godot/buildings/README.md`). A gold **STAFF** tag then shows by your name, and a **Staff** tab opens the tools.

## 2026-11-29 — Easier to read clock and Players card

- The Godot test bench shows a larger clock, with the weather beside it at the default window size. If you make the window narrower, hover the clock to see the weather and time of day.
- Find your banner and marker target in the **You** row above the command dock. Hover a name to read the full row. Press **F2** or use **Hide** / **Show** to fold the list. **H** hides the card and dock together.
- Loading a board restores its saved hour and keeps your current day number.

## 2026-11-29 — A clock and a players list in the Godot test bench (not in the game yet)

- **Nothing changes in the game.** This is the separate Godot test bench (`godot/buildings/`).
- The top bar now shows a clock like **Day 1 · 12:00**. It follows the day and night: dawn is 6:00, noon 12:00, dusk 18:00 and night midnight. A new day starts at midnight.
- The small **LOCAL** tag means the time comes from your computer. Later a server could set it so everyone sees the same time, and the tag would say **SERVER**. Hover the clock to read this and see the weather.
- A small **Players** card sits on top of the command box (bottom left). It shows your colour, your name and what you are pointing at. Other players will show up there one day; for now a grey line marks the spot.
- Press **F2**, or the card's **Hide** / **Show** button, to fold it. **H** hides it along with the command box. All the other keys work as before.

## 2026-11-29 — Clearer player identity in the Godot test bench

- Click your name in the top bar or open **You**. Press **Enter** or **Apply** to keep a name, or **Esc** to cancel. A checkmark and label show which banner colour you picked.
- The pennant turns toward the camera and keeps its name legible in daylight and snow. It switches sides when the dock or a card is in the way.
- Your name and colour stay on this computer, separately from the board save. Board shortcuts resume as soon as you leave the name box.

## 2026-11-29 — Your name and colour in the Godot test bench (not in the game yet)

- **Nothing changes in the game.** This is the separate Godot test bench (`godot/buildings/`), and it is groundwork for playing with others later.
- You now have a name and a colour. They show in the top bar, left of **Keys**. The first time, you get a name like "Player 427" and a random colour.
- To change them, click your name in the top bar (or open the **You** tab in the command dock). Type a new name and press **Enter**. Pick a colour from the eight swatches. **Esc** cancels a name change.
- When you pick a building or a unit, a small flag in your colour with your name appears beside it. Click an empty tile (grove, meadow or field) and the flag moves there. Later, other players will see this flag to know what you are looking at. For now only you see it.
- All the keyboard shortcuts still work. While you are typing your name, letters go into the name box; press Enter or click somewhere else and the shortcuts are back.
- Your name and colour are saved on your computer, separate from the board save. On Windows: `%APPDATA%\Godot\app_userdata\Second Crown Buildings\player.json`. Delete that file to get a new name and colour.

## 2026-11-29 — Clearer save and load in the Godot test bench

- Open **Tools** for **Save board · F5** and **Load board · F6**. A short notice in the upper-left corner tells you what happened in daylight or at night. Hover a button to see the exact file path.
- Loading brings back placed buildings, recruits and their facing, stores, time and weather. Construction and training pick up from the saved step. The test bench starts on the default board each time, and **F6** opens the saved one.
- If a save cannot be replaced, the previous file is kept. If a file is missing, damaged or from a newer version, the current board stays open.

## 2026-11-29 — Save and load in the Godot test bench (not in the game yet)

- **Nothing changes in the game.** This is the separate Godot test bench (`godot/buildings/`).
- Press **F5** (or **Tools → Save board**) to save the board. Press **F6** (or **Tools → Load board**) to get it back.
- It remembers the buildings you placed, the units you trained, your Food, Wood, Stone and Gold, the time of day, the weather, and how worn things are. A building still going up, or a unit still training, carries on where it left off.
- A short message under the top bar tells you if it worked (green) or not (red). If you have never saved, F6 just says so and nothing changes.
- The save lives on your computer, not in the repo. On Windows: `%APPDATA%\Godot\app_userdata\Second Crown Buildings\board_save.json`. Delete that file to start fresh.
- The board still starts as the normal starting board every time. It only loads when you press F6.

## 2026-11-29 — Clearer stores and building actions in the Godot test bench

- Food, Wood, Stone and Gold totals stay steady while changes appear beside them. Look for a green **+**, an amber **−**, or a red **Short** if a store cannot cover a spend.
- Pick a finished building such as the Farm or Market. **Selected** shows what you receive and what the action costs. Click an action or use **5** or **6**. The building gives a small lift and shows the amounts over its tile. The card shows when you can act again.
- **F7** saves one model and its size information. For a selected Farm, the files are `godot/buildings/exports/bridge/Farm.glb` and `godot/buildings/exports/bridge/Farm.json`.

## 2026-11-29 — Stores and building actions in the Godot test bench (not in the game yet)

- **Nothing changes in the game.** This is the separate Godot test bench (`godot/buildings/`).
- The top bar now shows **Food, Wood, Stone and Gold**. They are pretend numbers that creep up slowly.
- The new **Stores** tab adds or spends 25 of any store. **=** gathers 25 of everything. **-** spends 25 of everything, but only if you have enough of all four.
- Click a finished **Farm**, **Lumber Camp**, **Quarry**, **Gold Mine**, **Market**, **Keep** and a few others. The **Selected** card shows a button such as **Gather** or **Chop**, which you can also press with **5** or **6**. The building springs, bits fly out and "+40 Food" floats up. Then it rests for a couple of seconds. Damaged buildings and ones still being built can't do this.
- **F7** saves one building (the one you picked, or the Keep) as a 3D file for a future test in the web board.

## 2026-11-29 — Clearer unit placement in the Godot test bench

- Press **I** for **Build → Train units**. Use **,** and **.** or the arrows to pick a unit. The preview turns slightly sideways so you can see the unit and its equipment. The green or red footprint shows exactly where it will stand.
- Left-click a free tile. Watch the drill stakes light up, or read the step and percentage in **Selected**. When the unit is ready, the card shows **Trained** and its normal details. Units trained in snow arrive with snow on their gear.
- **Esc**, **right-click** or **I** exits placement. **Backspace** dismisses your last unit while Train mode is active, and **Dismiss last** also works with placement off. **A** switches to buildings.

## 2026-11-29 — Train units in the Godot test bench (not in the game yet)

- **Nothing changes in the game.** In the separate Godot test bench (`godot/buildings/`), the **Build** tab now has a **Train units** switch.
- Press **I** (or **Train units ▸ Start training**). A see-through copy of a unit follows your mouse: green means the tile is empty, red means something is already there. Click to place the unit.
- Use **,** and **.** (or the arrow buttons) to pick any of the 20 unit types.
- The unit appears in a column of gold light, drills for a moment with posts lighting up around it, then a gold ring pops and it is ready. The **Selected** card shows how far training has got, then "Trained just now".
- **Backspace** (while training) or **Dismiss last** removes your newest unit. **Esc**, right-click or **I** stops training. **A** still switches to placing buildings.

## 2026-11-29 — Clearer building placement in the Godot test bench

- Press **A** to open **Build** and start placing. The ghost snaps to the ground, and the green or red outline stays clear in daylight and snowy night. The dock names the tile and tells you what is in the way.
- Use **[** and **]** or the arrow buttons to choose a building. Left-click a free tile to place it. **Esc**, **right-click** or **A** stops placing. **Backspace** or **Undo last** takes back your latest building and restores the scenery, even after you leave placement mode.
- The timber scaffold is easier to see as the building rises. The **Selected** card shows progress as soon as you place it and updates when the building is ready.

## 2026-11-29 — Building test bench: place your own buildings and watch them go up (not in the game yet)

- **Nothing changes in the game.** In the separate Godot test bench (`godot/buildings/`), there is a new **Build** tab. Press **A** (or **Start placing**) and a see-through copy of a building follows your mouse over the board: green means you can build there, red means something is already on that tile. Click to place it.
- **Watch it go up:** scaffolding rises around the tile, the building grows inside it with puffs of dust, then the scaffolding comes down and the finished building is left. The Selected box shows how far along it is, then that it is newly built.
- **Controls:** **[** and **]** choose which building to place, **Backspace** takes back the last one, **Esc** or a right-click stops building. All the old keys work as before. Placed buildings are not saved and cost nothing; this is only for trying out layouts.

## 2026-11-29 — Building test bench: smoother living hold, snow/damage reactions & cleaner Life tab (not in the game yet)

- **Nothing changes in the game.** In the separate Godot test bench (`godot/buildings/`), the townsfolk walkers now ease smoothly into and out of their stops, turn gently around corners, slow down further in heavy snow, and pause if a building on their route is damaged (the gate guard stands at the ready on alert, and the porter rests at the Cottage while the Market is closed).
- **Working buildings:** worn and snowy-weather machinery now turns a bit slower, damaged markets close their stalls, and Chapel bell peals send soft warm-gold rings fading from the belfry.
- **Clearer selection & controls:** the floating selection marker now stands out cleanly over bright snow, the **Life** tab fits neatly alongside the other four dock tabs without crowding the 6×6 board, **Focused** / **Following** status stays synced as you move the camera, and the **Keys** window (**F1**) lays out all five shortcut groups cleanly in two balanced columns.

## 2026-11-29 — Building test bench: a living hold, clearer selection and a focus camera (not in the game yet)

- **Nothing changes in the game.** In the separate Godot test bench (`godot/buildings/`), townsfolk now walk the lanes: a villager carries water from the well to the farm and the market stall, a guard walks the walls inside the gate, a porter goes between the cottage and the market, and a woodcutter brings logs from the lumber camp to the sawmill (the saw speeds up when a log arrives). **X** hides or shows them.
- **Buildings feel busier:** the chapel bell rings every so often with soft rings spreading from the tower (**B** rings it now), the sawmill saw moves more and throws sawdust, and the market puts covers over its stalls in the evening and opens again at dawn.
- **Selecting is clearer:** the picked tile glows and pulses, a small gold marker floats above whatever you picked, and the Selected box tells you more — where it is on the board, whether it is working, when the bell rings next, whether the market is open, who is standing there, and for a walker where it is going.
- **Focus:** press **Z** (or a Focus button) to swing the camera to what you picked; for a unit it keeps following. Move the camera or press **Home** to stop.
- **New Life tab** in the bottom-left box: walkers on/off, ring the bell, sawmill rush, make the picked building (**J**) or every building (**Shift+J**) bustle for a few seconds, market hours, focus.

## 2026-11-29 — Building test bench: polished menu, gallery & cleaner board cards (not in the game yet)

- **Nothing changes in the game.** In the separate Godot test bench (`godot/buildings/`), the title screen now features the heraldic crest, a subtle gold divider, a highlighted **Play** button, and a shortcut hint in the bottom-right corner, with smooth dark-walnut fades when entering or leaving the board.
- **Gallery:** mounted units and the catapult now sit on a wider, gold-rimmed turntable plinth; switching between clean, worn, and damaged (**1 / 2 / 3**) keeps your camera angle; **W / S** or arrow keys scroll the list automatically; and **R** or right-click resets the view.
- **On the board:** the **Command**, **Selected**, and **Encounter** cards now share the same gold-headed card frame and subtle borders across day and snowy night, the top strip adds a time-of-day dot and cleaner dividers around resources, the 8-fighter skirmish table fits more compactly clear of the Watchtower, and opening **Keys** (**F1**) dims the entire board and corner cards cleanly behind the shortcut panel.

## 2026-11-29 — Building test bench: a title screen, a model gallery and a cleaner board interface (not in the game yet)

- **Nothing changes in the game.** The separate Godot test bench (`godot/buildings/`) now opens on a title screen with a small living hold turning in the background. Pick **Play** to open the 6×6 board, **Gallery** to look at every building and unit up close, or **Quit**.
- **Gallery:** click any of the 21 buildings or 20 units to see it turn on a stand. Switch it between clean, worn and damaged, and make units idle, walk, take their battle stance or attack. Drag to spin it, scroll to zoom.
- **On the board:** a bar across the top shows the hold's name, sample resources (gold, food, wood, stone, folk — just for show for now), the time of day and weather, plus **Keys** (a list of every shortcut, also on F1) and **Menu** (back to the title screen).
- The old crowded button list is now a small **Command** box in the bottom-left corner with four tabs: World (time and weather), Board (buildings), Units (skirmish and units) and Tools (camera and exports). Hover a button to see its key. **H** still hides it. All the old keys work as before.
- The Selected and Encounter boxes now match the rest: same dark cards, gold edges and lettering, readable by day and at night, and nothing sits on top of the board.

## 2026-11-29 — Building test bench: polished 6x6 hold, buildings, units & 4v4 skirmish (not in the game yet)

- **Nothing changes in the game.** In the separate Godot test bench (`godot/buildings/`), the starting camera frames the full 6×6 hold cleanly between the side panels, arrow-key panning matches middle-drag speed vertically, and the left control panel fits inside 720p without clipping.
- Evening lanterns now light up the Barracks, Stables, Academy, Mint, and Siege Workshop alongside Watchtower, Chapel, and Gold Mine, while the sawmill saw, mason crane load, treadwheel, coin press, grindstone, chapel bell, and observatory dome move more noticeably.
- The 13 added unit types read more sharply in rain and from a distance (gold hems, belt/tabard trim, dual-side tassels, deeper overhead swings, and horse head motion on mounted shots), mounted selection and team rings fit horse footprints, and 4v4 skirmishes on the east field resolve cleanly without projectiles clipping against old 3×3 borders.
- Updated `godot/buildings/README.md` with the latest animation, camera, and skirmish notes.

## 2026-11-29 — Building test bench: a full 6x6 hold with every building and unit (not in the game yet)

- **Nothing changes in the game.** The separate Godot test bench (`godot/buildings/`) now shows a 6x6 hold instead of 3x3.
- **Every building from the game is there:** Farm, Cottage, Lumber Camp, Quarry, Keep, plus Gold Mine, Granary, Sawmill, Mason Yard, Market, Mint, Barracks, Stables, Archery Range, Academy, Siege Workshop, Watchtower, Chapel, Infirmary, and Walls and a Gate around the north and west edge. Each one can look new, worn or damaged, and reacts to rain and snow.
- **Every unit from the game is there:** the old seven plus Banner, Warden, Ranger, Champion, Halberdier, Cedar Stalker, Reef Raider, Ironclad, Cavalry, Outrider, Lancer, Dune Lancer and Horse Archer. Each can stand, walk, take a fighting stance and attack. Several stand by their buildings (sparring at the Barracks, riders in the Stables paddock, a ranger at the archery line).
- **The skirmish (K)** is now four against four on the open field: halberdier, spearman, ranger and cavalry against a reef raider, militia, cedar stalker and outrider.
- **Moving around:** arrow keys or middle-mouse drag move the view, Home brings it back, H hides the button panel so you can see the west side of the board.

## 2026-11-29 — Building test bench: clearer skirmishes & day/night corner panels (not in the game yet)

- **Nothing changes in the game.** In the separate Godot test bench (`godot/buildings/`), skirmish fighters spread out slightly better onto the clearing, arrows and javelins aim straight at their target (missing wide on a miss), landed blows throw crisp impact sparks, and team rings flash briefly on every swing and hit.
- Hit-point pips and floating `-1` / `miss` text stand out cleanly in snow, rain, and at night, and marching step puffs no longer glow bright white after dark.
- The **Selected** and **Encounter** panels on the right stay compact and clear of the board, show live team counts and a `▸` mark on the inspected fighter, and adjust their borders and contrast cleanly between sunny noon and dark night.
- Updated `godot/buildings/README.md` with the latest encounter, panel, and batch preview notes.

## 2026-11-29 — Building test bench: a small skirmish and info panels (not in the game yet)

- **Nothing changes in the game.** In the separate Godot test bench (`godot/buildings/`) you can press **K** to start a short skirmish: two spearmen and an archer (blue rings) against two militia and a javelin skirmisher (red rings). They march in, fight with their usual attacks and sparks, show hit-point dots, fall over when beaten, and one side wins after about 10–20 seconds. Press **K** again to stop or clear it.
- It works in any weather and time of day: snow and rain slow everyone down and make arrows and javelins miss more often.
- Two small panels on the right: **Selected** shows the building or unit you picked (name, wear, a couple of stats), **Encounter** lists everyone in the fight and how it is going. Pick a unit with **V** or by clicking it; **Tab** still picks buildings.

## 2026-11-29 — Building test bench: polished props, fireflies, particles & dawn transition (not in the game yet)

- **Nothing changes in the game.** In the separate Godot test bench (`godot/buildings/`), the well, market stall, campfire, and boundary banners are slightly larger and easier to spot, with livelier bucket, awning, sign, and banner motion plus a warm evening lantern on the market stall.
- The campfire now glows with an ember core and turns its smoke into pale rain steam like building fires, while rain, snow, combat bursts, fireflies, and falling leaves fade in and out cleanly together.
- Stepping or playing from night into dawn now rotates the sun smoothly without jumping, and omens, torches, lanterns, and windows all respond evenly across dawn, day, dusk, and night.
- Updated `godot/buildings/README.md` so all controls and weather notes match the test bench.

## 2026-11-29 — Building test bench: well, market stall, campfire, banners and a day cycle (not in the game yet)

- **Nothing changes in the game.** In the separate Godot test bench (`godot/buildings/`) there are four new small props: a village well with rippling water and a swinging bucket, a market stall with a striped awning, a campfire with smoke and embers, and two boundary banners on the meadow corners.
- Time now passes: **T** steps through dawn, day, dusk and night, **Y** plays a full day in about 40 seconds, and **N** still flips straight between day and night. Windows light up at dusk, the Keep's torches and the campfire glow at night, and an omen shines brightest after dark.
- Fire, omens, clashes, rain and snow look more alike now (same fiery colours, same "pop" when something appears), and rain and snow no longer glow white at night.
- Press **L** for fireflies at night and falling leaves by day.
- **What the test bench has in total:** five buildings (farm, cottage, lumber camp, quarry, keep) in clean / worn / damaged states; four props; seven units (militia, spearman, archer, scout, skirmisher, knight, catapult) that idle, walk, take a battle stance and strike; fires and omens; clear / rain / snow weather; dawn / day / dusk / night. Full key list in `godot/buildings/README.md`.

## 2026-11-28 — Building test bench: polished skirmisher, knight, catapult, clashes & events (not in the game yet)

- **Nothing changes in the game.** In the separate Godot test bench (`godot/buildings/`), the skirmisher wears scout teal with a cap feather, the armoured knight rides slightly larger with shoulder plates and a gold helm band, and the catapult is larger with iron wheel tires and a working winch crank.
- Idle, walk, ready, and attack poses are livelier across all units (horses rear slightly on a charge, catapults creak and recoil), and clashes throw clearer spark streaks, expanding shock rings, and rain steam or bright amber sparks against snow.
- Fires burn hotter with a glowing ember core before rain damps them to billowing steam, and omens shine with dual spinning halos and a soft light beam that dims to a quiet frost glow in snow.

## 2026-11-28 — Building test bench: new units, battle poses, fires and omens (not in the game yet)

- **Nothing changes in the game.** In the separate Godot test bench (`godot/buildings/`) there are three new units: a javelin skirmisher, an armoured knight on a barded horse, and a catapult on wheels.
- Every unit can take a battle stance (**R**) and strike (**C**): spears thrust, arrows and javelins fly, the knight charges with lance couched, the catapult hurls a stone. Hits throw sparks and dust.
- Set a building on fire (**F**) or call an omen over a tile or a unit (**O** / **Shift+O**). Rain damps the fire to smoking embers; snow dims the omen's glow.
- Units now show wear too (**U**): muddy, then bandaged and scorched.

## 2026-11-28 — Building test bench: richer weathering, livelier motion, clearer weather (not in the game yet)

- **Nothing changes in the game.** In the separate Godot test bench (`godot/buildings/`), worn and damaged buildings now show mottled grime and scorch patina alongside visible moss, cracks, faded paint, and dirt splashes.
- Soldiers and the mounted scout move more clearly when standing guard or marching, kicking up water splashes in rain and snow puffs in snow while keeping their colors easy to read.
- Flags ripple in wind gusts, torches lean in the breeze, smoke rises thicker from chimneys and breaches, the quarry winch drum turns, and rain now splashes across the tiles and puddles.

## 2026-11-28 — Building test bench: wear, units, marching (not in the game yet)

- **Nothing changes in the game.** In the separate Godot test bench (`godot/buildings/`), buildings are more detailed and can be shown clean, worn or damaged (**Tab** picks a building, **G** changes it, **Shift+G** changes all).
- Small soldiers stand on the board for scale (militia, spearmen, archers, a mounted scout). They breathe and look around when idle and walk with swinging arms and legs.
- The scout rides from tile to tile along a glowing dotted path, slows as it arrives and plants a green flag when posted. **M** sends it on right away.
- Snow piles up on roofs and on soldiers' shoulders, and everyone walks slower in snow. Rain leaves puddles. Flags flutter, the water wheel turns, the chimney smokes.

## 2026-11-28 — Building test bench polish (not in the game yet)

- **Nothing changes in the game.** In the separate Godot building test bench (`godot/buildings/`), each building now has its own distinct color palette (earth-tone farm, warm-wood cottage, green-brown lumber camp, gray quarry, stone-and-gold keep), day and night contrast is clearer with warm sun vs cool moonlight, rain and snow tints are easier to spot without hiding the buildings, and the 3x3 board sits centered in the isometric view.

## 2026-11-28 — Building art test bench (not in the game yet)

- **Nothing changes in the game.** We added a small separate Godot project (`godot/buildings/`) for trying out low-poly 3D buildings: farm, cottage, lumber camp, quarry and keep on a 3x3 board.
- In it, **N** switches day and night and **W** switches clear, rain and snow. Shapes made there may later become game art.

## 2026-11-28 — Map badge layout & collapsible sections across tabs

- **Clean corner spacing on the map.** Active march alerts sit top-left, the `3D Isometric` badge sits top-right, the selected-tile note sits bottom-left clear of the bottom-right controls bar, and moved board notes sit neatly inside the **Board info** fold and tile inspect card.
- **Even spacing & collapsible sections across every tab.** Long sections on World (Crown Chronicle & World Dispatches), Army (Barracks/posts/levies and Marshal & Host), and Crown (Marshal, Spoils & crafts, Shield & guild kit) now fold cleanly just like the Kingdom and War panels.
- **Unchanged:** resource bar, primer banner, theme dock, Hold/Board controls, `2.5D / 3D` switch, game rules, flags, and saves.

## 2026-11-28 — Cleaner main screen

- **The map has far fewer labels.** It now shows only what you picked (with a fog warning if it's hidden) and a small tag when columns are on the road. Weather, light, wind, season, terrain, board size and last-battle notes are in **Board info** under the map (click to open).
- **Garrison, what your troops are doing, and the next arrival** for the picked tile are now in the tile card under the map.
- **Less scrolling under the map.** The Study tree, stores, research, court, keep charter and realm notes sit in folding sections on the Kingdom tab. Click a heading to open or close it; the game remembers your choice.
- **Decrees moved to the War tab.**
- **Unchanged:** game rules, saves, Hold/Board buttons and zoom, pips, flags, cards.

## 2026-11-28 — Cleaner board view & button-only Hold/Board switching

- **No floating see-through layers or flat ghost grids.** Removed the remaining translucent tint rectangles, flat diamond overlays, and perimeter mist blobs sitting over the 2D/2.5D board so real terrain, buildings, keeps, marches, fog, and selection stand out clearly.
- **Only the Hold / Board buttons switch views.** Zooming, dragging, and even clicking your home hold tile on the map no longer jump you out of Board view.
- **Unchanged:** audio, `2.5D / 3D` toggle, 3D buildings, lighting tint, terrain depth, rain/mist effects, economy, flags, and saves.

## 2026-11-28 — Map fixes: no hum, no ghost board, zoom stays put

- **No more hum on the map.** The map's background sound is now barely there and stops completely when map sound is off. Built-in battle drums no longer drone under the map while you're looking at it.
- **No ghost board.** The faint see-through copy of the board that drifted over the map after zooming is gone; those details now stay glued to the real board.
- **Zoom stays on the view you picked.** Zooming or dragging the map no longer jumps you back to your Hold. Only the Hold and Board buttons switch views.

## 2026-11-28 — 3D map polish: richer buildings, culture colors & soft mist layers

- **More alive 3D buildings.** Each 3D building now rests in a soft ground contact shadow on a stone or timber plinth, with overhanging roofs, ridge beams, chimneys on cottages, open timber posts on lumber camps, timber hoist cranes at quarries, flared 8-merlon keeps with castle gates, subtle tile shading variation, your culture's stone, wood, and banner colors, and softly glowing cottage/keep windows at dusk and night.
- **Smoother lighting and drifting fog in 3D.** Time-of-day and weather lighting now glide smoothly instead of jumping all at once, mist and twilight bring soft layered cloud veils drifting across the 3D board, and rain slants gently with the wind.
- **Unchanged:** the classic 2.5D map, the `2.5D | 3D` toggle, sound, economy, flags, and saves.

## 2026-11-28 — 3D map: real buildings, day/night and rain

- **First step toward a deeper 3D look.** When you switch the map to `3D`, your buildings now appear on their tiles with their own shapes: farms are long red barns with straw roofs and little fields, cottages are small cream houses with steep roofs, lumber camps are wooden sheds with log piles, quarries are grey stepped stone, and your keep is a tall stone tower with a red banner. Buildings still under construction look like half-built shells with scaffolding. Clicking a building selects its tile.
- **Day, night and weather in 3D.** The 3D map's light now changes with the time of day (golden mornings and evenings, cool blue nights) and greys out in bad weather. Rain shows as light falling streaks and mist as soft drifting haze.
- **Unchanged:** the classic 2.5D map, the `2.5D | 3D` switch, sound, economy, and saves.

## 2026-11-28 — Quieter map sound, cleaner empty plots & unused tiles

- **Quieter map sound.** The background hum on the map is much softer and fades in gently instead of starting all at once. Rain, wind or mist sounds only play when that weather is actually happening.
- **Cleaner empty plots and unused tiles on Hold and map.** Unused interior Hold plots no longer show idle candle stakes/glow rings (only a build hint plot shows a stake), empty Hold perimeter rim tiles no longer sprout a ring of wooden pegs, and floating spark/glint circles and faint flat-tile rings on unused board tiles are tucked away.
- **Unchanged:** real buildings, keeps, marches, fog, selection rims, raised terrain cliff faces, the `2.5D / 3D` map toggle, lighting tint, rain/mist effects, economy, saves, and sound controls.

## 2026-11-28 — Optional 3D isometric map toggle

- **2.5D / 3D map toggle:** A small `2.5D | 3D` switch now sits in the map controls bar (bottom-right of the map) so you can toggle between the classic Pixi map and a locked-isometric 3D tile view where mountains and hills rise by height and clicking tiles still selects provinces.
- **Unchanged:** build costs, workers, economy, fog rules, movement, battles, saves, and existing sound, particle, lighting, and terrain-depth layers on the 2.5D map.

## 2026-11-28 — Groundwork for a 3D map view

- **3D map data (under the hood).** The game can now hand a future 3D map view a list of every province with its position, terrain and how tall it should stand. The camera stays in the current angled view. Nothing new is drawn yet; a later step adds the toggle on screen.
- **Unchanged:** economy, movement, fog rules, battles, saves, sound, rain effects, lighting tint and terrain depth.

## 2026-11-28 — Richer terrain depth, soft ground shadows, and deeper fog veil

- **Richer terrain depth on the map:** Mountains, hills, and ridges now show crisper shaded cliff faces with soft ground shadows underneath, and unexplored provinces carry a thicker, calmer cloud veil that clears as you scout—without changing zoom, pan, or map clicks.
- **Unchanged:** build costs, workers, economy, fog rules, movement, battles, saves, and existing sound, particle, and lighting layers.

## 2026-11-28 — Groundwork for map depth

- **Terrain depth (under the hood).** The game can now say how hilly the map should look (low, mid or high), how strong soft ground shadows should be (softer under rain, storm or snow), and how thick the fog over unexplored land should feel (thinner as you scout). Nothing is drawn yet; the next step puts it on the map.
- **Unchanged:** economy, movement, fog rules, battles, weather, saves, sound, rain effects and the lighting tint.

## 2026-11-28 — Calm map lighting tint for time of day and weather

- **Subtle lighting over the map:** The map now carries a soft, calm tint that shifts gently between dawn, day, dusk, and night, with a light cool or misty shift during rain, storms, and snow—never obscuring the map or blocking clicks.
- **Unchanged:** build costs, workers, economy, fog, movement, battles, saves, and the existing map sound and rain/mist particle effects.

## 2026-11-28 — Groundwork for map lighting

- **Lighting (under the hood).** The game can now say what light the map should have: dawn, day, dusk or night, a tint for clear, rain, storm or snow, and how strong that tint should be. Nothing is drawn yet; the next step puts it on the map.
- **Unchanged:** economy, movement, fog, battles, weather, saves, sound and rain effects.

## 2026-11-28 — Quiet map ambient sound and rain / mist weather overlay

- **Ambient sound on the map:** The map now plays a soft background soundscape that shifts gently from dawn through night and crossfades rain, wind, or mist layers with the weather, adjusting volume at night.
- **Rain and mist over the map:** Light rain streaks fall across the board during rain and storms (denser in storms), and soft mist wisps drift across during snow, disappearing completely in clear weather without ever blocking map clicks.
- **Unchanged:** build costs, workers, economy, fog, movement, battles, and saves.

## 2026-11-28 — Groundwork for sound and rain effects

- **Sound and weather effects (under the hood).** The game can now say which background sound fits the moment (dawn, day, dusk or night, plus a rain, wind or mist layer) and how loud, and whether rain or mist should fall on the map and how heavily. Nothing plays or shows yet; this is the first step toward the 3D look.
- **Unchanged:** economy, movement, fog, battles, weather effects, saves.

## 2026-11-28 — Wind tag on the map and care heart marks on work buildings

- **Sixth wind tag on the map:** A calm wind pill (`Still air`, `Soft breeze`, `Steady wind`, or `Gusting`) now sits directly below the daylight tag in the top-right corner of the map.
- **Care heart marks on work buildings:** Finished, staffed work buildings in Kingdom show a thin heart `Care +0.5%` seal (`Well kept: +0.5%.`) whenever they are not resting overnight, switching to plain notes while resting or unstaffed.

## 2026-11-28 — Wind marks and well-kept work buildings

- **Well-kept work buildings.** A finished work building with a worker is kept with care whenever it is not resting at night, and works 0.5% harder. It stacks with the rhythm and high-light bonuses. Buildings with no worker, still being built, or being upgraded do not count.
- **Wind marks (under the hood).** The game can now name the wind: "Still air", "Soft breeze", "Steady wind" or "Gusting", from the weather and time of day. Not on screen yet.
- **Unchanged:** build costs, the building list, workers, weather effects, fog, movement and battles.

## 2026-11-28 — Daylight tag on the map and high-light focus rings on work buildings

- **Fifth daylight tag on the map:** A calm daylight pill (`Soft dawn`, `High light`, `Long shadow`, or `Deep quiet`) now sits directly below the weather tag in the top-right corner of the map.
- **Focus rings on work buildings:** Finished, staffed work buildings in Kingdom show a thin diamond-ring `Focus +1%` seal (`Focused in high light: +1%.`) during high light, switching back to plain guidance outside daytime hours or while resting.

## 2026-11-28 — Light marks and work buildings that focus in high light

- **Work buildings focus in high light.** A finished work building with a worker focuses through the bright part of the day (from the end of dawn until dusk) and works 1% harder. It stacks with the midday rhythm bonus. Buildings with no worker, still being built, being upgraded, or resting at night do not count.
- **Light marks (under the hood).** The game can now name the light of the day: "Soft dawn", "High light", "Long shadow" or "Deep quiet". Not on screen yet.
- **Unchanged:** build costs, the building list, workers, weather effects, fog, movement and battles.

## 2026-11-28 — Weather tag on the map and midday rhythm dots on work buildings

- **Fourth sky tag on the map:** A calm weather-mark pill (`Clear air`, `Light rain`, `Strong wind`, or `Still mist`) now sits directly below the season tag in the top-right corner of the map.
- **Steady rhythm dots on work buildings:** Finished, staffed work buildings in Kingdom show a gentle three-dot `Rhythm +1%` seal (`In rhythm: +1%.`) during their steady midday stretch, switching back to plain guidance outside those hours.

## 2026-11-28 — Weather marks and work buildings in rhythm

- **Work buildings find a rhythm.** A finished work building with a worker settles into a rhythm through the middle of the day (from late morning until dusk) and works 1% harder. Buildings with no worker, still being built, or being upgraded do not count. It is a small boost, and it never overlaps the dawn rest bonus.
- **Weather marks (under the hood).** The game can now give the current weather a short tag: "Clear air", "Light rain", "Strong wind" or "Still mist". Not on screen yet.
- **Unchanged:** build costs, the building list, workers, weather effects, fog, movement and battles.

## 2026-11-28 — Seasonal realm tag and night-rest crescents on work buildings

- **Season tag on the map:** A calm third seasonal badge (`Early growth`, `High sun`, `Turning leaves`, or `Quiet frost`) now rests directly below the weather mood pill in the map corner.
- **Night rest & dawn freshness on work buildings:** Finished work buildings in Kingdom show a dim crescent `Resting` mark overnight (`Resting for the night.`), switching to `Fresh +2%` at dawn (`Fresh from rest: +2%.`).

## 2026-11-28 — Season notes and rested work buildings

- **Work buildings rest at night.** Farms, camps, quarries and other work buildings rest overnight, then work 2% harder at dawn. Dawn is a short part of each day, so it adds up to a small boost. Buildings still under construction do not count.
- **Season notes (under the hood).** The game can now give each season a short tag: "Early growth", "High sun", "Turning leaves" or "Quiet frost". Not on screen yet.
- **Unchanged:** build costs, the building list, workers, weather effects, fog, movement and battles.

## 2026-11-28 — Realm mood pill and linked twin work-station marks

- **Calm weather mood tag on the map:** A second subtle mood pill now sits directly below the map's land-and-season note (`Restless sky`, `Soft weather`, `Still season`, or `Open and quiet`), fading away if disabled.
- **Twin pairing marks on work buildings:** Finished same-type work buildings in Kingdom now show two linked diamonds when paired, highlighting which structure holds the `+2%` lead bonus (`Paired +2% · Pair bonus on this one.`) versus its twin (`Paired · Paired; bonus on its twin.`).

## 2026-11-28 — Weather moods and paired work buildings

- **Paired buildings help a little.** Build two of the same work building (two farms, two quarries, and so on) and the first one you finished makes 2% more. Only one bonus per building type, however many you build. Buildings still under construction do not count.
- **Weather moods (under the hood).** The game can now sum up the day in a word or two: "Open and quiet", "Soft weather", "Still season" or "Restless sky". Not on screen yet.
- **Unchanged:** build costs, the building list, workers, weather effects, fog, movement and battles.

## 2026-11-27 — Environment moods, seasoned Tier II+ station marks, and companion structures

- **Land, weather, and season around the map:** The map border now shows gentle terrain silhouettes, weather atmosphere (`Calm air`, `Soft rain`, `Rolling thunder`, `Quiet snowfall`), and a quiet seasonal mood tag in the top-right stack.
- **Second mark on seasoned work spots:** Staffed work spots at Tier II or higher now display a clear second `+3% at Tier II` seal (`Seasoned station in effect.`) right below the `+5%` station seal.
- **Companion building structures:** Farms (`Windmill`), lumber camps (`Log pile`), quarries (`Hoist crane`), granaries (`Silo`), markets (`Awning stalls`), chapels (`Bell tower`), watchtowers (`Signal fire`), and keeps (`Courtyard well`) now show their companion piece in Kingdom (`Small` -> `Full size` at Tier III+, `Being extended` while upgrading). Purely visual.

## 2026-11-27 — Land and weather moods, seasoned work spots, and little extra structures

- **Seasoned work spots help a bit more.** A staffed work spot on a building at Tier II or higher now adds another 3% on top of the 5% from before. Same rules: it pauses while building or upgrading, and extra workers do not stack it.
- **Land and weather moods (under the hood).** The game can now describe your map ("Old woods", "Rolling hills"), today's weather ("Soft rain") and the season ("Frost on the fields."). Not on screen yet.
- **Extra structures (under the hood).** Some buildings get a small companion piece: a windmill by the farm, a bell tower by the chapel, a well in the keep's courtyard, and a few more. They are just for looks. Not on screen yet.
- **Unchanged:** build costs, the building list, upgrades, units, weather effects and battles.

## 2026-11-27 — Centered 16×10 map framing, building styles, and active station bonus marks

- **Settled 16×10 map view:** The enlarged 16×10 realm now centers smoothly inside the tabletop frame with wide frontier mist and matching overlay framing across all 160 tiles.
- **Building variety & deeper tier details:** Building cards show each structure's style (`Farmstead`, `Timber camp`, `Stone cut`, `Seat of rule`, etc.) and architectural details (`Second storey`, `Stone footing`, `Slate roof`, `Tower wing`).
- **Active station bonus seal:** Station buildings clearly mark when the `+5% output` passive bonus is active (`Station bonus in effect.`) or paused during building/upgrading.

## 2026-11-27 — Bigger map, building styles, and a small bonus for staffed work spots

- **The map is bigger.** It grows from 12×8 to 16×10 tiles: four new columns on the far side and two new rows at the bottom. Your old save keeps everything it had; the new land appears around it.
- **Building styles (under the hood).** Each building now has a style name (a farm is a "Farmstead", the keep is the "Seat of rule") and a detail for its tier ("Stone footing", "Slate roof"…). Not on screen yet.
- **Staffed work spots now help a little.** When a worker is at a finished building's work spot, that building makes 5% more. The bonus pauses while the building is upgrading. Extra workers on the same spot do not stack it.
- **Unchanged:** build costs, upgrades, units and battles.

## 2026-11-27 — Living building ornaments, worker staging spots, and expansion horizon

- **Tier ornaments & quiet life on buildings:** Higher-tier buildings on Kingdom gently display banners, glowing lamps, stone trim, and crests alongside calm construction, upgrade, or work activity lines.
- **Worker staging marks:** Buildings with work stations now show clear open vs occupied staging pads (`Tilling`, `Chopping`, `Digging`, `Trading`, `Standing guard`, `Reading`).
- **Map expansion horizon:** The map edges softly frame the current board band and next planned tier (`Mid-sized board → Wide board`) while keeping actual board size unchanged.

## 2026-11-27 — The game can now describe how buildings look alive, what workers are doing, and future map growth

- **Under the hood only.** For each building the game can say which decorations its tier earns (a banner at Tier II, up to a crest at Tier V), what is moving (scaffolding, hammers, or work), and a short line such as "Busy with work." or "Quiet for now."
- **Work spots:** for buildings that take a worker, it can say what the worker is doing there ("Tilling" on a Field, "Digging" in a Pit…) or that the spot stands empty.
- **Map growth prep:** it can name today's map size band ("Mid-sized board") and the next one planned ("Wide board"). The map does not actually grow.
- **Nothing else changes.** Building, staffing, upgrades, units and the map work exactly as before.
- **Coming to the screen:** livelier buildings and workers on the board.

## 2026-11-27 — Enriched building cards and board scale indicator

- **Richer building cards on Kingdom:** Buildings now show gentle visual depth by tier (`Tier I`–`Tier V`), an optional work-station chip (`Field`, `Woodlot`, `Pit`, `Stall`, `Post`, `Study`), and a calm construction, upgrade, or staffing status line.
- **Realm scale indicator on the map:** The top-right corner of the map gently displays your realm grid dimensions (`12×8 · A mid-sized realm.`) with subtle perimeter brackets while keeping the map size unchanged.

## 2026-11-27 — The game can now describe each building and the map size

- **Under the hood only.** For any building the game can give its name, a tier ("Tier I" to "Tier V"), whether a worker is on it, what kind of work spot it is ("Field", "Pit", "Stall"…), and a short line such as "Staffed and working." or "Waiting for a worker."
- **Map size:** it can also report the board's width and height with a short line ("A mid-sized realm." for today's map).
- **Nothing else changes.** Building, staffing, upgrades and the map work exactly as before.
- **Coming to the screen:** richer building cards.

## 2026-11-27 — Quiet battle feedback marker and polished keep / march / fog map badges

- **Battle feedback on the map:** Right after a clash, a quiet top-left note (`You won here.`, `You lost here.`, or `Others fought here.`) appears above the board alongside a gentle marker on seen battleground tiles, hiding automatically when no battle happened recently.
- **Keep, march, and fog polish:** Clear keeps and active marches show compact map badges (`Your keep`, `Rival keep`, `Empty hold`, `Foe inbound`, `Ally inbound`, `Marching out`), while veiled tiles keep calm drifting mist with zero hidden information leaked.

## 2026-11-27 — The game can now point at your last battle and label map tiles

- **Under the hood only.** After a recent battle the game can say where it was fought and give a short line: "You won here.", "You lost here." or "Others fought here." Battles from the War tab Fight button have no single tile, so they carry no place.
- **Tile labels:** for any tile it can give short labels such as "Foe inbound", "Marching out", "Your keep", "Rival keep", and whether the tile is under fog.
- **Nothing else changes.** Battles, movement and fog work exactly as before.
- **Coming to the screen:** a battle marker on the board and tile badges.

## 2026-11-27 — Polished board surface detail and calmer selection feedback

- **Clearer terrain, fog, keeps, and marches on the map:** Seen tiles on the main board now show calm elevation contours (peaks, hills, shores, level ground), distinct keep bases, and subtle march outlines, while fogged tiles stay quietly veiled without leaking hidden details.
- **Calmer selection mark & status note:** Clicking a province highlights it with a tone-matched focus mark and shows a quiet bottom-left note ("Your home hold.", "Under fog. Scout to see more.", "Held by you.", "Held by another realm.", or "Open ground."), hiding automatically when nothing is selected.

## 2026-11-27 — The game can now describe a map tile's surface and your selection

- **Under the hood only.** For any tile the game can say its ground (high peak, rising ground, low shore, level ground), whether it is under fog, whether a keep stands there, and whether a column is coming or leaving.
- **Selection:** for the tile you have selected it can give one short line, such as "Your home hold.", "Under fog. Scout to see more." or "Open ground."
- **Nothing else changes.** Terrain, fog, movement and selecting work exactly as before.
- **Coming to the screen:** board polish using these lines.

## 2026-11-27 — Clash result panel and posted / marching unit states

- **Last clash detail on War:** After a recent clash, the War tab shows each side, muster strength, losses suffered, the Victory / Defeat / Others fought verdict, and whether losses were clean or heavy—hiding quietly when no clash happened recently.
- **Posted & waiting unit states:** Garrisons posted on flags and companies waiting or marching on the road now show clear calm markers on seen board tiles, in War `Columns` and Army `Posts` lists, and as small `Posted` / `Marching` badges on Army unit cards.

## 2026-11-27 — The game can now describe the last clash and where your units are waiting

- **Under the hood only.** For a few minutes after a battle the game can list each side, how strong it was and how many it lost, with "Victory", "Defeat" or "Others fought" and a short note.
- **Units waiting:** it can list up to five unit types posted in garrisons and up to five still on the road, with where they are going and how soon they arrive.
- **Nothing else changes.** Battles, garrisons and marches work exactly as before.
- **Coming to the screen:** a clash result screen and unit waiting list.

## 2026-11-27 — War columns list, province march ETAs, and last-battle notes

- **Columns on road expander in War:** At the top of War, a collapsed **Columns on road** toggle shows active marches, enemy threat warnings, destinations, ETAs, and column power without adding clutter.
- **Incoming & outgoing march ETAs on Inspect cards:** Inspecting a seen tile quietly shows incoming and outgoing march kinds and countdowns, remaining hidden under fog.
- **Recent battle note in War:** For a few minutes after a battle, a quiet status line notes whether your host held the field or withdrew, alongside a short recovery tip.

## 2026-11-27 — The game can now describe columns, marches and the last battle

- **Under the hood only.** The game can list up to six columns on the road: whose they are, where they are going, how soon they arrive and how strong they are, with a warning like "Enemy columns march on your lands."
- **Marches:** for any tile it can list up to three marches heading there and three setting out from there, soonest first.
- **Last battle:** for a few minutes after a battle it can say whether your host held the field, was driven off, or was not there, with a short tip.
- **Nothing else changes.** Marching, travel times and battles work exactly as before.
- **Coming to the screen:** column, march and battle detail.

## 2026-11-27 — Army training progress, unit unlocks, and neighbour gift suggestions

- **Training progress strip on Army:** When a Barracks stands finished, a slim progress strip shows the drilling company's bar, time left, queued count, or quiet/full note.
- **Unit unlocks expander on Army:** A collapsed **Unit unlocks** toggle lets you check which roster troops are ready to train and which studies unlock locked troops.
- **Last-gift & suggestion notes on Known Realms:** Each realm row on the World tab quietly notes recent gifts and when a diplomatic gift could warm them.

## 2026-11-27 — The game can now describe training, unlocks and neighbours

- **Under the hood only.** Once you have a Barracks, the game can say which company is training, how long it has left, and what is queued behind it.
- **Units:** it can list up to four units you can train now and up to four still locked, with the study each one needs (for example "Needs Horse lore.").
- **Neighbours:** for any realm it can give their opinion of you, whether you are at war, at peace or neutral, whether you sent a gift recently, and a short tip like "A gift would warm them."
- **Nothing else changes.** Training times, unlocks, gifts and opinion work exactly as before.
- **Coming to the screen:** training, unit and relationship detail.

## 2026-11-27 — People job summary and staffing pressure note

- **Job summary in People:** At the top of the People panel, a calm collapsed strip shows your idle count and per-job worker counts at a glance, expanding cleanly to list up to three matching workplaces per trade.
- **Staffing pressure on Kingdom:** When workplaces stand empty or villagers remain idle, a quiet Kingdom note highlights the counts and next staffing hint, disappearing automatically when everyone and every work is matched.

## 2026-11-27 — The game can now count who does what

- **Under the hood only.** The game can now say how many villagers have no trade, how many work each job (farmer, miner and so on), and which of your buildings each job works at.
- **Staffing:** it can also count buildings with no worker and idle villagers, with a short line like "Idle villagers could staff your empty works."
- **Nothing else changes.** Hiring, jobs and building bonuses work exactly as before.
- **Coming to the screen:** a people and jobs summary.

## 2026-11-27 — Housekeeping

- **Nothing changes in the game.** Notes and handoff docs were tidied, and the inspect card now gets tile names from the same list as the rest of the game. The names you see are the same.

## 2026-11-27 — Decree effect summaries on Kingdom and richer province inspect detail

- **Active decree effects & suggestions on Kingdom:** Under the court countdown line, a quiet summary strip now spells out what active decrees do (`Training costs 10% less`, `+3 production`, `Gifts earn +6 opinion`) and notes which open decree is ready to swear next.
- **Stock, outposts, and march detail on Inspect cards:** Inspecting a seen province now shows a compact **Detail** section with gather-node stock and fill bar, nearby outposts within two steps, incoming marches, and concise status notes while staying hidden on fogged tiles.

## 2026-11-27 — Study progress bar, unlock previews, and Academy status on Kingdom

- **Study progress bar:** When a study is underway, a slim progress strip under the Kingdom research line shows its completion percentage and remaining seconds cleanly, disappearing automatically when the lectern is idle.
- **Study-effect previews:** Expanding **Next unlocks** (or hovering an entry) calmly previews what each study grants, such as yield boosts, extra march capacity, or newly unlocked troops.
- **Academy feedback line:** When you have an Academy built or under construction, a quiet status note shows whether it is still rising, idle with the 20% bonus ready, or running on an older study.

## 2026-11-27 — The game can now explain your decrees and say more about a tile

- **Under the hood only.** Decrees: the game can now list each running decree with what it does ("Training costs 10% less", "+3 production", "Gifts earn +6 opinion"), how many slots are free, and a short hint about which decree you can afford next.
- **Tiles:** for any tile it can now give its name, terrain, how much is left to gather, nearby outposts, columns heading there (with time to arrival), and up to three short notes like "A foreign column is heading here." or "Picked clean. It regrows slowly."
- **Nothing else changes.** Decrees, marching and the inspect card work exactly as before.
- **Coming to the screen:** decree effect lines on the Kingdom tab and a richer inspect card.

## 2026-11-27 — The game can now show study progress, what a study does, and how your Academy is doing

- **Under the hood only.** Research: the game can show how far along the current study is (as a percent and time left).
- **Previews:** for any study it can list up to three plain outcomes, like "+12% food from buildings" or "Unlocks Ranger". Only real effects are listed.
- **Academy:** it can say whether your Academy is finished, whether its 20% faster-study bonus is on, and a short note (still being built, lectern free, or "this study began before the Academy").
- **Nothing else changes.** Research speed, costs and the Academy bonus work exactly as before.
- **Coming to the screen:** a progress bar, study previews and an Academy line in the Kingdom tab.

## 2026-11-27 — Next research unlocks, decree timers, and nearby allies on the board

- **Next research unlocks on Kingdom:** Directly beneath the research progress line, a collapsed **Next unlocks** toggle expands calmly to list up to three nearby studies, noting whether each is ready to start or still needs a Keep level, earlier study, or building.
- **Court decree countdowns and guidance:** Under the court status line, active decrees now display their remaining time alongside calm guidance when your court is idle or every decree is running.
- **Nearby friendly realms on province selection:** Selecting a tile on the map quietly notes friendly realms (allies or realms at peace) holding provinces within two steps.

## 2026-11-27 — The game can now explain research, court and map selections in more detail

- **Under the hood only.** Research: the game can list what you have studied and up to three studies you are close to, with what each still needs (a Keep level, an earlier study, or a building).
- **Court:** it can list each decree in force with time left, how many more you could swear, and a short hint when the court is idle or full.
- **Map:** for the province you select, it can name friendly realms (at peace or fighting beside you) holding land within two steps.
- **Nothing else changes.** Research speed, decree costs and effects, and marching work exactly as before.
- **Coming to the screen:** quiet detail lines in the Kingdom tab and on the board.

## 2026-11-27 — Income breakdown drawer and storage fill detail on Kingdom

- **Collapsed income breakdown on Kingdom:** Below the net per-second strip, a calm collapsed **Breakdown** toggle opens cleanly to show your top income sources (farms, markets, trade routes, outpost tithes, and more) for food, wood, stone, and gold, and hides automatically when nothing is producing.
- **Storage fill and status detail:** When any store is running low or nearing full capacity, a quiet sub-line beneath the store pressure indicator shows the percentage full alongside its status note, staying hidden with zero clutter whenever all stores are steady.

## 2026-11-27 — The game can now say where your income comes from

- **Under the hood only.** For each of food, wood, stone and gold, the game can list up to four biggest sources (farms, markets, trade routes, outposts, workers, and so on) and how much each makes per second.
- **Store detail.** For each store it can also give how full it is (as a percent), your net per second, and whether it is running low, steady, or nearly full.
- **Nothing else changes.** Income, upkeep and storage work exactly as before.
- **Coming to the screen:** a quiet breakdown beside the yield numbers.

## 2026-11-27 — Last-inspected highlights, realm history drawer, and net yield rates

- **Last-inspected map ring:** Clicking from one province to another now keeps a softer dashed outline on the last province you inspected alongside your active selection.
- **Recent history on Known Realms:** Each realm row on the World tab now has a collapsed **Recent** toggle that expands cleanly to show up to 4 recent whispers, replies, trades, or war events with that realm.
- **Net per-second rates on Kingdom:** Directly below the store pressure line, a quiet net yield strip displays your non-zero food, wood, stone, and gold per second (plus food upkeep), hiding automatically when idle at zero.

## 2026-11-27 — The game now remembers your recent dealings with each realm and your exact income

- **Under the hood only.** For each realm, the game can now list your last four dealings with it (whispers, replies, trade, wars, peace, pacts), newest first. It can also give your exact food, wood, stone and gold per second, and how much food your army eats.
- **The map is ready to remember** the last province you looked at, as well as the one you have selected.
- **Nothing else changes.** Income, upkeep, diplomacy and war work exactly as before.
- **Coming to the screen:** a short history under each realm and numbers beside the store status.

## 2026-11-27 — Quiet status lines for stores, research, court, and board clicks

- **Economy, research, and court lines on Kingdom:** Compact, calm status lines under the Kingdom strip now highlight low/full stores (hiding automatically when everything is steady), show your active study progress or next available study, and summarize active and open court decrees.
- **Map selection & march feedback:** Selecting or inspecting a province and launching a march now show a non-blocking diamond highlight, a short label, and a dotted march trail with its arrival countdown.

## 2026-11-27 — The game now keeps a short status on your stores, studies, court and map clicks

- **Under the hood only.** The game can now tell, at a glance, which stores are running low or filling up, what you're studying and what you could study next, which decrees are running, and what you've selected on the map and where your column is heading.
- **Nothing else changes.** Income, research times, decrees and movement work exactly as before.
- **Coming to the screen:** compact status lines that use this.

## 2026-11-27 — Friendly routes drawn on the map

- **Quiet arcs between friendly holds:** When visible friendly neighbors trade, share a war pact beside you, or keep peace with each other, calm culture-tinted arcs now link their holds on the map without blocking clicks or covering banners (stronger paths show a gentle waymarker or soft gold-trimmed glow).

## 2026-11-27 — The game now knows the quiet roads between your friends

- **Friendly routes.** When two realms you're friendly with also get along with each other (they trade, one rides beside you in your war, or they're at peace), the game now notes a quiet road between them, rated 1 to 3. Trade or a war pact makes it stronger; both make it strongest.
- **Nothing else changes.** Trade, peace, war and movement work exactly as before.
- **Coming to the screen:** route lines on the map. The game tracks them now; the map shows them next.

## 2026-11-27 — Known realms card on the World tab

- **Compact relationship list:** Right below the Realm Whispers & Caravans fold on the World tab, a quiet Known Realms section now lists each realm you have seen or interacted with — showing its name, culture, stance (`War`, `Pact`, `Peace`, or `Neutral`), last interaction, and what can happen next (and hides cleanly when none are known).

## 2026-11-27 — The game now keeps a relationship list

- **Who's who.** For up to 8 realms you know, the game now tracks where you stand (war, peace, pact or neutral), the last thing that happened between you (a whisper, a reply, a caravan, a war started or ended, peace made, a pact) and what you could do next (fight, reply, declare war, or wait out a peace).
- **Nothing else changes.** War, peace, trade and whispers work exactly as before.
- **Coming to the screen:** a compact list on the World tab. The game tracks it now; the screen shows it next.

## 2026-11-27 — Friendly neighbors & stronger banners on the map

- **Calm friendly marks on the map:** Realms at peace, riding with you under a war pact, or trading with you now show quiet culture-colored marks near their visible holds (plus soft dotted routes for active pact or trade partners), without clutter or blocking clicks.
- **Stronger column banners:** Your joined war's opposing column standards now grow taller from march (`1`) to skirmish (`2`) to the clash (`3`) with a finial and soft clash halo, returning to resting height when fighting ends.

## 2026-11-27 — The game now knows who your friends are

- **Friendly realms tracked.** Realms at peace with you, riding beside you in a war you joined, or trading with you (caravans, foraging crews) are now tracked for calm marks on the map. Up to 6 at a time.
- **Banner strength.** Your war column's standard now has a strength of 1, 2 or 3 that rises from march to skirmish to clash and drops back when the fighting ends.
- **Nothing else changes.** Peace, trade and battles work exactly as before.
- **Coming to the screen:** the map marks themselves. The game tracks them now; the screen shows them next.

## 2026-11-26 — Last whisper line under the World tab countdown

- **Last whisper summary line:** Directly under the next-whisper countdown in the World tab's Realm Whispers section, a quiet `Last whisper from <realm> (<culture>)` line shows who sent the latest whisper that reached you (and stays hidden when none has arrived yet).

## 2026-11-26 — Every culture's replies now have their own voice

- **Mist, Glen, Salt, Fen and Peak replies rewritten.** Your four reply buttons now sound like your people: Mist speaks softly of fog and good omens, Glen swears on cairn and stone, Salt talks like an honest trader, Fen is homely and a little wry, Peak reports like a lookout on the walls.
- **Same rules.** Still four choices, still one reply per whisper, still only whispers sent to you.
- **Coming to the screen:** a "last whisper you got" summary (who, their culture, what they said). The game tracks it now; the screen shows it next.

## 2026-11-26 — Whisper hint names the realm & map rank note shows the phase

- **Next whisper names realm and culture:** When whispers are enabled and a sender can speak, the World tab countdown line now reads `Next whisper in ~Ns · from <realm> (<culture>)` (falling back cleanly if either name is missing, and hiding altogether if whispers are off).
- **Richer rank marks and phase note on the map:** Joined-war rank bars now carry quiet highlight bevels and vanguard trim pips, and the rank note below the columns adds the phase word (`one rank · column`, `two ranks · skirmish`, `three ranks · clash`, or `one rank · falling-back`) without blocking clicks.

## 2026-11-26 — Your replies speak in your culture's voice

- **Your reply buttons sound like your people.** If you play a western, woodland, desert, steppe or tide culture, your four fixed replies to a whisper now use the same voice as that culture's whispers: formal, kin-speak, a host's courtesy, short and blunt, or sailor's talk. Other cultures keep their lines.
- **Same rules.** Still four choices, still one reply per whisper, still only whispers sent to you.
- **Coming to the screen:** the column marks get a one-word phase note (column, skirmish, clash, falling-back). The game reports it now; the board shows it next.

## 2026-11-26 — Whisper hint culture tag & clearer column ranks on the map

- **Next whisper names its culture:** When whispers are enabled and a sender has a listener, the World tab timing line now reads `Next whisper in ~Ns · from <culture>` (dropping the `from` tag if no one can receive it right now, and hiding altogether if whispers are off).
- **Clearer unit ranks on the map:** Joined-war column standards now frame their 1 / 2 / 3 rank bars on a quiet backing plate and display a small rank-count note (`one rank`, `two ranks`, or `three ranks`) below the existing formation and column labels without blocking clicks.

## 2026-11-26 — Each culture has its own voice

- **Kingdoms sound like themselves.** Whispers and replies now read differently by culture: western realms speak formally, woodland realms slowly and as kin, desert realms with a host's courtesy, steppe realms in short blunt bursts, tide realms like sailors.
- **Same rhythm.** Same kingdoms, same timing, same number of whispers and replies.
- **Coming to the screen:** the next-whisper hint will name who is likely to speak, and the column marks get a short "one rank / two ranks / three ranks" note. The game reports both now; the screens come next.

## 2026-11-26 — Column ranks on the map & next-whisper countdown

- **Column unit ranks on the map:** Joined-war column standards now show 1, 2, or 3 quiet rank bars alongside them (1 while marching or falling back, 2 in skirmish lines, 3 at the clash), without blocking clicks or covering the existing formation or column labels.
- **Next-whisper hint:** In the World tab's Realm Whispers section, a quiet `Next whisper in ~Ns` note shows roughly when the next whisper pulse arrives (and hides if whispers are turned off).

## 2026-11-26 — Joined-war column marks on the map

- **Opposing column marks on the map:** For the joined war you are fighting, opposing column banners with marching rank dots and a calm phase label (`Column`, `Skirmish line`, `Clash line`, or `Falling back`) now appear between the two holds alongside the existing formation marks, without blocking clicks.

## 2026-11-26 — Kingdoms vary what they say

- **Fewer repeated lines.** Each kingdom now works through all of its culture's whisper lines before it starts over, and never says the same line twice in a row. In some worlds a kingdom used to say one line forever.
- **Not more whispers.** Same kingdoms, same timing, same number of whispers.
- **Coming to the screen:** a "next whisper in ~N s" hint, and joined-war column marks drawn as 1, 2 or 3 ranks (marching column 1, skirmish line 2, clash line 3, falling back 1). The game now reports both; the screens that show them come next.

## 2026-11-26 — Every kingdom writes to you now

- **Whispers reach you in every world.** Before, in some worlds no kingdom ever whispered to you. Now each kingdom takes turns writing to everyone, you included, so you will hear from all of them over time.
- **Not more whispers overall.** The same number go out as before; they are just shared fairly.
- **Still quiet in war.** A kingdom you are at war with, or just made peace with, does not whisper to you.
- **Joined wars** now report column marks (column, skirmish line, clash line, falling back). Not on screen yet; that comes next.

## 2026-11-26 — Reply buttons on whispers & joined-war formation marks on the map

- **Answer whispers in one click:** When another kingdom sends you a whisper you can answer, 4 calm preset replies in your culture's voice appear underneath (no chat box). Once you send one, your answer tucks neatly under the whisper just like another kingdom's reply.
- **Joined-war formations on the map:** While fighting alongside an ally in a joined war (or briefly as the dust settles), opposing standards and a quiet formation tag (`Muster`, `Skirmish`, `Clash`, or `Fall-back`) appear between the holds without blocking clicks.

## 2026-11-26 — You can answer whispers

- **Answer a whisper.** When another kingdom whispers to you, you can send one answer back. You pick from a few fixed lines in your culture's voice. No typing.
- **One answer per whisper.** You cannot answer a kingdom you are at war with, or one you just made peace with.
- **Nothing is sent for you.** Your kingdom only answers when you choose to.
- **Joined wars** now report their formation (mustering, skirmishing, clashing, falling back). The buttons and the formation display are not on screen yet; that comes next.

## 2026-11-26 — Paired kingdom letters & joined-war results on screen

- **Whisper + reply pairs:** In the World tab's culture news, replies are now tucked neatly under the whisper they answer as a short two-part thread (with each kingdom's crest and zero chat box), newest first.
- **Joined-war outcome lines:** When a war you joined finishes, the War tab shows a calm result badge and line (whether your side or the foe held the field, or white peace, and that you took no NPC war losses), alongside a brief non-blocking ribbon near your hold on the map.

## 2026-11-26 — Kingdoms answer each other's whispers

- **Whispers get replies.** When one kingdom whispers to another, the one that heard it answers about 30 seconds later, in its own voice. Both lines show in the World tab's culture news, newest first. The answer is tagged **Reply**.
- **One answer per whisper,** and no words at all between kingdoms that are at war or have just made peace.
- **Whispers sent to you** still arrive as before. Your kingdom does not answer on its own.
- **After a war you joined,** the game now records who held the field, whether it ended in white peace, and that your side lost no troops to the other kingdoms' war losses. It is not on screen yet; that comes next.

## 2026-11-26 — Join other kingdoms' wars & see opposing war banners on the map

- **Join controls on War tab:** When you are at peace and other kingdoms are fighting, the War tab now shows a calm **Other kingdoms at war** card with one **Join** button per side (dimmed if you have a peace lock with the side you would fight).
- **War banners on the map:** Active wars and recent aftermaths now show opposing kingdom banners near the two holds with a short phase line and banner caption between them, all non-blocking on clicks.

## 2026-11-26 — Join another kingdom's war (rules only, no button yet)

- **Pick a side.** When two other kingdoms are at war and you are at peace, you can join either side. You then fight the other side, and your war follows the same steps as theirs: columns, skirmish, then the main clash, when Fight opens. White Peace works at any time.
- **You never take their losses.** The soldiers lost when two kingdoms settle their war come only from those two kingdoms.
- **Not if you are already at war,** not once their war is over, and not against a kingdom you just made peace with.
- **War banners.** The game now knows a short banner line for every war (who is mustering, skirmishing, clashing or falling back), ready for the map.
- The button and the banners on the map come in the next update.

## 2026-11-26 — War aftermath standards & home-raid signs on the map

- **Fallen standards after kingdom wars:** When two other kingdoms settle a war and lose soldiers, the losing hold briefly wears a quiet lowered banner in its colors during the aftermath before clearing.
- **Inbound raid approach & resting period:** When a raid is marching on your hold, a calm amber approach ring and chevron point the way in; once it lands, your hold shows a quiet sage dashed resting ring until the cooldown window ends. Both stay non-blocking on clicks.

## 2026-11-26 — Kingdom wars cost soldiers; raids on your hold get a breather

- **Wars between other kingdoms now cost them troops.** The side that loses (or both sides, on a white peace) loses about an eighth of its army, never more than 20 soldiers in one war. The world log says how many fell.
- **One raid on your hold at a time.** Only one enemy column can be marching on your hold at once.
- **75 seconds of quiet after a raid.** Once a raid reaches your hold and is fought, no new raid can set out for at least 75 seconds. Raids hit exactly as hard as before.

## 2026-11-26 — Contested flags glow on the map

- **Contested flags:** When another kingdom has a column marching on one of your flags, that flag now shows a calm pulsing ring and tiny rival culture seal on the map in the challenger's colors.
- **Resting flags:** Right after a contest arrives, while the flag is in its 50-second rest window, it wears a quiet dashed ring so you can see it is recovering. Both effects stay non-blocking on clicks.

## 2026-11-26 — Your flags get breathing room

- **One attacker per flag.** Only one kingdom sends a column at a given flag of yours at a time. Before, every kingdom could pile onto the same flag on the same beat.
- **A short rest after each attack.** Once that column arrives, the flag is left alone for 50 seconds before anyone can try again. A fight at the flag plays out exactly as before.
- **Fight waits for the Main clash, everywhere.** The lock on **Fight** is now part of the game rules, not only the button. **White Peace** still works in every phase.

## 2026-11-26 — NPC claims, camp columns & crews on the map; calm Fight lock

- **Other kingdoms on the map:** Revealed NPC tile claims show a small culture-colored boundary banner, NPC camp marches show a dashed trail and column chevron, and NPC foraging crews appear beside resource nodes (and along their path in transit).
- **Calm clash lock on War tab:** Before a war reaches **Main clash**, the disabled **Fight** button wears a soft muted lock frame alongside a calm `Waiting for clash` pill; **White Peace** stays active and unchanged.

## 2026-11-26 — Kingdoms move on the board; Fight waits for the clash

- **Other kingdoms plant markers.** Now and then a kingdom claims an empty tile near its own hold. Each kingdom keeps at most 3 markers. They never claim camps or resource tiles.
- **Other kingdoms raid camps.** Kingdoms send columns at free camps. A camp they break comes back later, like yours.
- **Other kingdoms gather.** Kingdoms send small crews to fields, quarries and woodcuts.
- **Your doorstep is safe at first.** For the first 5 minutes, no kingdom touches anything within 2 tiles of your hold. After that they still pick tiles farther away first. They never take a tile you hold.
- **Fight waits for the Main clash.** In a war, **Fight** stays locked until the Main clash, and the War tab says "The lines have not closed." **White Peace** works in every phase.
- **Fixed:** another kingdom's gathering crew could take one of your march slots. Only your own crews count now.

## 2026-11-25 — Living workers, war phase arcs, whispers card & caravan trails

- **Workers & troops on the map:** Posted villagers and resource-node gatherers now appear as small figures tinted by culture kit (Western, Cedar, Sand, Steppe, Islands, Iron March) — idle villagers sit quietly while working farmers, quarrymen, woodcutters, and march/garrison/scout crews move with gentle task motions.
- **War phases on the board & War tab:** Active and aftermath war phases (`Columns forming`, `Skirmish`, `Main clash`, `Aftermath`) now draw calm phase arcs between holds on the board alongside matching phase stripes on the War tab.
- **Realm Whispers & Caravans card + caravan trails:** A read-only **Realm Whispers & Caravans** panel on the World tab shows incoming whispers and caravans with each culture's crest seal (no chat input), and recent trade caravans leave soft green-gold trails between holds on the map.

## 2026-11-25 — The realm comes alive (first slice)

- **Other kingdoms trade.** Caravans now run between kingdoms. If you have a **Market**, kingdoms you are at peace with sometimes send you one (+1 gold).
- **Realm whispers.** Kingdoms at peace send short notes to each other (and to you). You will see them in the **Ledger of Crowns**.
- **Kingdoms fight each other.** Two kingdoms may go to war. Each war ends on its own after about 30 seconds: one side holds the field, or they make white peace. These wars never touch your army.
- **Wars have phases.** When you are at war, the War tab shows **Columns forming, Skirmish, Main clash, Aftermath**. You can still press **Fight** at any time; the Main clash is when the lines are ready.
- **The board says what your troops are doing.** Select a tile and the status stack shows **Doing: Marching / Returning / Garrisoned / Scouting / Gathering**.

## 2026-11-25 — "Shared" seal in top bar & map controls

- **Shared hold indicator:** When you join a shared hold from the Cloud panel, a small teal **Shared hold · \<name\>** pill gently pulses in the sticky top bar so you can tell at a glance that a shared hold is active alongside your solo crown. Solo play without a joined hold keeps the bar clean.
- **Map bar readiness:** A matching compact **Shared** seal sits beside the Hold/Board toggle for shared-realm saves once shared saves turn on (solo crowns still run locally today).

## 2026-11-25 — Behind-the-scenes realm fixes

- **Importing a save** now follows the same rules as reloading the page. Nothing changes for normal (solo) games: time away is still caught up.
- **The War tab only shows your wars.** Fight, White peace, the "At war" tag on realms, the War tab star and the war music now only react to a war you are in. A war between two other realms (rare today) can no longer block you from declaring, end when you press White peace, or be fought by your Fight button.
- **You can only upgrade, cancel, demolish or dismiss your own buildings and training orders.** You could not reach anyone else's from the screen anyway; this just makes sure stores can never move by accident.
- No balance, combat or pacing changes.

## 2026-11-25 — Hungry Food cell & at-risk troop badges

- **Food strip warning:** When trained troops are heading toward hunger (`hunger soon`, calm warm amber) or actively starving (`starving`, calm crimson), the top Food store cell shows a matching soft edge glow and tag alongside its countdown tooltip.
- **Army & Upkeep cues:** On the Army tab, a matching status strip appears above the unit cards, trained unit cards stationed at home show a quiet `At risk` (amber) or `Shedding` (crimson) badge (while militia and champions stay untouched), and the Upkeep card highlights the active hunger countdown.

## 2026-11-25 — Hungry troops desert

- **Trained troops now go hungry too.** If your larder is empty and you cannot feed the army, spearmen, archers, cavalry, knights, siege and the rest hold on for **1 minute**. After that, each kind of troop loses **2%** of its men (at least 1) every minute until food comes back. Champions never desert. Militia work as before: one walks off every tick you cannot feed them.
- **Food back, losses stop.** As soon as one tick is fed, the count resets. If food runs out again, you get the full minute again.
- **You get a warning.** On the Kingdom tab, under the Deficit line: *Hunger soon: Larder empty in 2m; trained troops start deserting 1m after.* Once starving: *Hunger: Starving: trained troops desert 2% in 45s.*
- An army that starves shrinks until your farms can feed what is left, then stops.

## 2026-11-25 — Raid pressure / recovery cues & elite role badges

- **Home front raid cue:** On the War tab, the Home front card softly glows **warm amber** when a raid is inbound or the raid window is open (pointing out when walls would raise your defense), and **calm sage green** with a **Recovery** badge whenever post-breach respite is active.
- **Elite role badges:** Cavalry (**Shock**), Knights (**Heavy**), and Siege Engines (**Wall-breaker**) wear small colored role crests beside their payoff lines so each unit's job reads at a glance.

## 2026-11-25 — Fairer raids, and what elite troops are for

- **Raids grow with you, gently.** Before your first wall is finished, raiders come smaller (up to 4 of each troop). With a wall it is the same as before (up to 6). At Keep II they bring up to 7 of each but come less often (about every 4 minutes). At Keep III, up to 8 of each, about every 6 minutes.
- **A lost raid gives you breathing room.** If raiders break into your hold, the next raid waits longer and comes smaller: about 5 extra minutes after one loss, 15 after two in a row, and a full hour after three or more. Hold one raid and things go back to normal. If you leave the game alone for hours, you will not be raided over and over.
- **What it takes to hold:** at Keep II, about 24 militia and two rim walls, or 20 militia plus 6 spearmen. At Keep III, about 28 militia and two rim walls, or 20 militia plus 4 knights.
- **Elite troops say what they are for.** Cavalry, knights, Siege Engines and other Tier III+ troops on the Army tab now have a short line saying what they beat and what beats them:
  - Cavalry: *Strong vs archers ×1.4, skirmishers ×1.25 · weak vs line ×0.6. Rides down archer screens; a spear line stops it.*
  - Knight: *Strong vs archers ×1.4, skirmishers ×1.25 · weak vs line ×0.6. Six take the bandit stockade; four steady a home guard.*
  - Siege Engine: *Strong vs line ×1.25 · weak vs horse ×0.7, archers ×0.8. Ignores camp palisades: one turns a stockade loss into a win.*

## 2026-11-25 — Mixed squad chips on returning & marching forces

- **See mixed squads at a glance:** On the War tab, columns, gatherers, and garrisons carrying more than one unit type (like militia + spears or spears + siege) now show small role-colored chips (`↩` tinted when heading home), while plain single-unit militia groups stay uncluttered.

## 2026-11-25 — Bandit camp raids bring the right soldiers home

- **Spearmen stay spearmen.** When you win a raid on an ordinary Bandit camp, the soldiers who survive come home as the units they left as. Before, everyone came back as militia.
- **No phantom survivors on a loss.** A lost raid on an ordinary camp now brings home only the survivors who actually made it (about 40%). Before, some came home twice.
- Lean-tos and stockades work the same as before.

## 2026-11-25 — Easy-to-spot safe vs hard camps on the board and inspect

- **Distinct board markers:** Scouted **Safe** starter lean-tos now wear a calm sage-green tile glow and leaf crest on the board, **Fair** bandit camps show a warm ochre camp marker, and optional **Hard** stockades pulse softly in ember-amber with a small fortified ring.
- **Matching inspect & atlas badges:** Clicking or hovering any scouted camp shows a matching `Safe`, `Fair`, or `Hard` icon and colored accent strip on the Inspect and Atlas cards.

## 2026-11-25 — Safe starter camp and a hard stockade

- **Bandit lean-to (Safe).** The camp closest to your hold is now marked Safe. Send 3 or more militia and they always win, and nobody dies. Too few and they just come back. It pays +6 wood and +3 food. Flag it and the next closest camp becomes the new lean-to.
- **Bandit stockade (Hard, optional).** The camp farthest from your hold is a walled stockade with spearmen and archers. A pile of militia will not take it. Bring spearmen and archers, and a Siege Engine breaks the wall outright. It pays +10 gold, +8 stone, +6 wood, and +6 more gold if a Siege Engine came along. A good thing to send out while a long Keep upgrade is building.
- **Other camps** work exactly as before (Fair, 5 militia, +6 wood).
- **Click any camp** to see its name, difficulty, and what it pays.

## 2026-11-25 — Calm dispatch look for "While you were away"

- **Short royal dispatch style:** The return briefing card now wears a calm folio dispatch look with a `Dispatch` tag, distinct from both the fold primer and floating chat, and follows your Dusk, Night, or Parchment theme.
- **Return hourglass seal:** Beside the title, a quiet pulsing wax-and-hourglass seal marks how long your realm ran while you were gone (shifting tone cleanly for multi-day returns).

## 2026-11-25 — "While you were away"

- **A real welcome back.** After a minute or more away, a small green card at the top tells you how long the realm ran, which buildings and studies finished, any raids, battles or troop losses, how your stores changed (and which are full), and the one thing to do next.
- **Close it with ×.** It only appears once per return.

## 2026-11-25 — Calm deficit glow & blocker icons on studies and builds

- **Food deficit glow on Stores:** When your army eats more food than you produce, the **Food** store card gets a gentle rose-rust tint along with a small pulsing dot beside the **Net** readout so you can spot negative food flow cleanly without mistaking it for an empty storehouse or amber limiter.
- **At-a-glance study & build blockers:** Studies and building upgrades blocked by **warehouse too small** (copper cap badge), a **missing prerequisite** (violet diamond seal), or a **busy lectern** (blue hourglass badge) now wear calm colored icons that look clearly different from the warm gold **Saving** badge used when you are just waiting for resources.

## 2026-11-25 — Clearer "when can I afford it" and "why can't I start it"

- **Two times, not one:** Expensive studies and the Kingdom **Limiter** line now say both when you can pay ("Ready to pay in ~40m") and how long the work takes once started ("finishes in ~6h after you start").
- **Why it's blocked:** Study cards show a **Blocked** tag with the reason: missing prerequisite, needs a higher Keep, needs a hall, lectern busy, warehouse too small, or stores short.
- **Food deficit shown:** If your army eats more than you grow, you'll see **Food −2/s after upkeep** on the Kingdom tab, and a **Net** line in the food box at the top.
- **No hover needed:** The top store boxes show a small **limiter** tag when that store is holding you back, so it works on phones and with a keyboard.

## 2026-11-25 — Study text & quieter chat on new games

- **Logistics text updated:** The Kingdom Realm notes line for known studies now correctly lists **+15% gold** (matching the actual income bonus) instead of +8%.
- **Sample chat starts tucked away:** On a fresh hold with only placeholder messages, the bottom-right Global Chat bar now starts folded so the corner stays clear until you open it or real messages arrive.

## 2026-11-25 — Fixes: offline income and study refunds

- **Offline income now matches playing live.** If a study finished or a decree ran out while you were away, the catch-up used to pay the wrong rate for the rest of that stretch (too little after Crop Rotation, too much after Harvest Rite). It now switches at the exact moment, like live play.
- **Cancelling a study refunds what you actually paid.** Studies started before the pacing change used to refund at the new, higher price. Now you get back the unused share of what you paid. Studies already running keep their finish time.

## 2026-11-25 — Quiet mid & late income cues on stores

- **Scaled income glow & pip:** When a store's income scales into the **Mid** (`3×+` base, `30/s+`) or **Late** (`15×+` base, `150/s+`) production brackets, a soft glow appears along the bottom of its store card alongside a small living pip next to its `+rate/s` readout (sage-teal for Mid, warm gold for Late).
- **Hover tooltip:** Hovering the store cell or rate shows `"Mid income (3×+ base)"` or `"Late income (15×+ base)"`.

## 2026-11-25 — Your income grows with your Keep

- **Upgraded buildings pay much more.** A level 3 farm now makes 3.5× a level 1 farm, level 4 makes 5×, level 5 makes 8× (levels 1–2 unchanged).
- **A bigger Keep lifts every building.** Keep II +25%, Keep III +50%, Keep IV ×2.5, Keep V ×3.5. Keep I is unchanged.
- **Example (one farm, food per second):** Keep I level 1: 10. Keep III level 4: 75. Keep IV level 5: 200.
- **Stronger tier II yield studies:** Crop Rotation, Timber Framing and Fortification now give +25% (was +10%). Logistics gives +15% gold (was +8%).
- Combat, troop strength, build times, study times and costs did not change.

## 2026-11-25 — Calm store bottleneck & "Saving" cues

- **Bottleneck store pulse:** When a store (`Food`, `Wood`, `Stone`, or `Gold`) is holding back your next study or Keep upgrade, its store card wears a quiet amber glow and small pulsing dot (hover to see what it is holding back).
- **"Saving" indicator on expensive builds & studies:** Studies, build picker choices, and standing building upgrades whose unpaid cost takes more than ~10 minutes of your current net income now show a small soft **Saving** pip so you can spot slow-saving items at a glance.

## 2026-11-25 — See how long a study will take to afford

- **Study cards:** expensive studies now say how much production they cost at your current income, e.g. "about 2h of stone production. Ready in about 1h 40m; stone is the limiter." If a store has no income, or the cost is bigger than your warehouse can hold, the card says so.
- **Kingdom tab:** under the Pace line, a small **Limiter** note names the store holding back your next study and your next Keep level, and roughly how long until you can pay. It disappears when your stores already cover both.
- Food income here is after your army eats. Nothing about costs or production changed; this is information only.

## 2026-11-25 — Subtle elite troop glow & clearer multi-day pulse

- **Tier IV and Tier V unit cards:** Unlocked Tier IV (gold) and Tier V (imperial crimson-gold) troop cards now wear a quiet border glow and soft corner sheen so top-tier units feel distinct without cluttering the card.
- **Multi-day projects:** The `"Long project"` pill on day-scale works and studies now breathes a bit more clearly so multi-day timers stand out from hour-scale ones.

## 2026-11-25 — Fewer cost warnings, tougher neighbours

- **Army tab:** the "costly batch" warning now starts at 500 total resources and "steep cost" at 2,000, so ordinary batches are no longer flagged.
- **Rivals and camps hit a little harder:** other kingdoms start with about 25% more troops. Lord Varric starts with 15 militia and 5 spearmen. Bandit camps always field three defenders. A 5-strong levy still breaks a camp.

## 2026-11-25 — "Long project" tags for 4+ hour waits

- **Long project pill:** Studies and building works that take 4 hours or longer now show a softly breathing **Long project** pill (warm gold for multi-hour jobs, deeper ember for multi-day jobs).
- **Clearer hover tooltips:** Hovering any hour- or day-scale timer or badge now explains that it is an extended or multi-day commitment that keeps progressing while you are away, alongside the exact second count.

## 2026-11-25 — The long game is longer

- **Studies take real time now.** Starter studies (Husbandry, Drill, and so on) take about 5 minutes. Keep II studies take 40 minutes to 3 hours. Keep III studies take 8 hours to a day and a half.
- **Upgrades get slower and pricier with every level.** A Keep goes I→II in about 19 minutes, II→III in under 2 hours, III→IV in about 10 hours, and IV→V in a bit over 2 days. The last Keep step costs 20,000 stone, 10,000 wood and 7,500 gold.
- **Bigger warehouses at higher Keeps.** Storage is ×4 at Keep II, ×20 at Keep III, ×100 at Keep IV and ×400 at Keep V, so you can save up for those costs.
- **Higher-tier troops are much stronger and much dearer.** A Knight now costs 180 food, 120 gold and 60 wood, takes 2 minutes to drill, and is worth 25 power (was 10). Militia stay cheap.
- Placing a new building costs and takes the same as before.

## 2026-11-25 — Living accents for long progression

- **Long-wait glow:** Building works and lectern studies that take hours glow warmly in gold, and multi-day waits pulse in deeper amber so long commitments stand out at a glance.
- **Unit tier crests:** Every unit card's tier tag now carries a tiny colored crest matching its rank — slate circle (Tier I), emerald chevron (Tier II), azure diamond (Tier III), royal-gold star (Tier IV), and crimson-gold crown (Tier V).
- **Mid & late pace breathing:** Once your realm reaches **mid** or **late** pace, the Kingdom Pace summary breathes gently with softly pulsing rank pips.

## 2026-11-25 — Long waits are easier to read

- **Times in hours and days:** Study, building and drill times no longer pile up as huge second counts. Under a minute still reads `45s`; longer waits read `1m 30s`, `3h 20m`, or `2d 4h`. Hover a time to see the exact seconds.
- **Long-wait pill:** A study or building work that takes an hour or more shows a small `HOURS` (amber) or `DAYS` (orange) tag.
- **Unit tiers:** Each unit card on the Army tab shows its tier (`Tier I` to `Tier V`). If the batch you picked (x1/x5/x10) is pricey or slow, it says so, e.g. `Higher bracket · costly batch`.
- **Pace line:** The Kingdom tab now says `Current pace: early`, `mid` or `late`, from your Keep level and how many studies you know.

## 2026-11-25 — Living Admin panel accents (staff testing only)

- **Living status pips:** Each message author and tracked player row in the Admin panel now shows a small status pip — a softly breathing green dot with a ring for `online`, amber for `muted`, ember ring for `kicked`, and crimson for `banned`.
- **Warning pulses on action buttons:** Hovering **Mute**, **Kick**, or **Ban** (or arming `"Confirm ban"`) gives the button a gentle warning pulse; flagged chat lines also pulse softly so they stand out for review.
- **Action confirmation flash:** Pressing a moderation button sends a brief soft highlight and `✓ Muted` / `✓ Kicked` / `✓ Banned` pill across both the message row and matching player row as visual confirmation (still local stubs only).

## 2026-11-25 — Staff Admin panel (staff testing only)

- **Most players will not see anything new.** This panel is hidden unless staff tools are turned on in your browser.
- **For staff testing:** open the game with `?staff=1` at the end of the address (for example `http://129.153.17.72:8787/?staff=1`). An "Admin" panel appears in the bottom-left corner. Use `?staff=0` or the "Turn off staff tools" link to hide it again.
- **What it does today:** lists recent chat messages with Mute, Kick and Ban buttons, plus placeholder Players and Server status sections. The buttons only show a small notice on your own screen. Nothing is sent to the server and nobody is actually muted, kicked or banned yet.

## 2026-11-25 — Global Chat sender crests & sent highlight

- **Sender crests:** Each chat sender now wears a small crest next to their name — a glowing gold crown for you, an amber seal for the Herald, and a calm shield for other players.
- **Just-sent glow & ready Send button:** Messages you just sent show a brief `"sent"` glow that softly settles after a moment, and the **Send** button breathes lightly once you start typing.

## 2026-11-25 — Global Chat polish

- **How long ago:** each chat message now shows how long ago it was posted ("now", "4m", "2h", "Yesterday"). Hover the time to see the exact date and time.
- **Your messages stand out:** your own lines sit slightly to the right, with a gold edge on the right side, a soft gold tint and a small "only you" tag (because nobody else can see them yet).
- **Clear button:** a small "Clear" link at the bottom of the chat empties it, for testing. When the chat is empty you can bring back the sample messages.
- **Clearer note:** a "LOCAL" badge reminds you that chat is only on your screen and clears when you reload.

## 2026-11-25 — Living Global Chat accents

- **Online presence pip:** A small softly pulsing green pip now sits next to the "Global Chat" header.
- **New-message glow & row entrance:** New messages slide in gently with a subtle edge glow, and the chat title bar glows briefly when a new message arrives.

## 2026-11-25 — Global Chat (preview)

- **Global Chat box:** a small "Global Chat" panel now sits in the bottom-right corner on every tab. Click its title bar to open or close it.
- **Preview only:** you can type and press Send (or Enter), but for now your message only shows on your own screen and is gone after a reload. Other players can't see it yet; that comes when the server side is hooked up.

## 2026-11-24 — News card polish & "New" badge

- **Living news cards:** Game News cards on the 👑 Crown tab now have a softly glowing pip beside each title, a miniature stamped date seal, and a gentle hover lift.
- **"What's new" indicator:** When there are updates you haven't opened yet, a small pulsing **New** badge appears on the Crown tab and clears as soon as you visit it.

## 2026-11-24 — Game News

- **Game News on the Crown tab:** a new "Game News" panel at the top of the 👑 Crown tab lists recent updates, newest first. Each one has a date, a short title, a Major or Minor tag, and a few lines on what changed.
- Click the title bar to fold it away; when folded it still shows how many updates there are and the newest one.

## 2026-11-24 — Subtle HUD micro-feedback

- **Resource bar flashes & store glows:** Resource cards give a quick emerald-gold shimmer when their income rate increases, and glow warmly when a store fills up (or softly crimson if Food runs bare).
- **Fold header motion:** Expanding or collapsing a Fold panel sends a soft highlight sweep across its title bar with a small caret nudge.
- **Light active tab glow:** The selected tab sits slightly brighter with a soft top shimmer, while inactive tabs sit quietly until hovered.

## 2026-11-24 — Hold view gets the same care

- **More hold, less header:** in Hold view the title, stores strip and tabs are slimmer, so your hold sits about 80px higher on screen. Each store now shows its name on one line and its stock and income on the next.
- **Clearer Hold / Board switch:** the button in the map corner now shows both "🏰 Hold" and "🗺️ Board". The one you're in is lit: green for Hold, gold for Board.
- **Hold tag:** a small green "HOLD" tag sits in the corner of the view, like the gold "BOARD FOCUS" tag in Board view.

## 2026-11-24 — Quiet board life & crisp tile selection

- **Quiet ambient board life:** Seen keeps show a gentle hearth glow with tiny sparks (warmer at dusk and night), and a handful of woods, shores, ridges, and meadows show soft fireflies or water glints that subtly respond to time of day and active music.
- **Tactile province selection:** Clicking a province on the board gives a quick outward tile ripple, a lifted top-edge highlight, and four crisp corner ticks (plus a subtle hover lift on atlas province cards). Everything stays light, readable, and non-blocking.

## 2026-11-24 — The board takes the stage

- **Bigger board:** in Board view the map now grows to fill your screen. On a typical 1080p monitor it's about half again as tall as before. On small screens it stays the same size as before.
- **Board focus frame:** in Board view, the map gets a soft gold edge with little corner brackets and a small "Board focus" tag in the top-left corner, so it's clear the board is the main thing on screen. Clicks go straight through it.
- **No more jumping:** opening or closing a province card, or switching tabs, no longer scrolls the board out from under you.
- Compact mode works the same as before.

## 2026-11-24 — Smoother folds & Compact board focus

- **Softer opening and closing:** Collapsible panels now glide open and softly fold shut instead of snapping open or closed (respecting reduced-motion preferences).
- **Clearer folded summaries:** When a panel is folded, its summary line stands out cleanly with a subtle gold edge accent so you can scan key info at a glance.
- **Board focus in Compact mode:** Turning on **Compact** gently dims the outer screen edges and adds a soft halo around the map so the board takes center stage.

## 2026-11-24 — Tidier Kingdom tab

- The building list and everything you're raising or improving now live in one **Raise / Improve** panel. Click its title bar to fold it; the title still shows what you picked and how many works are underway.
- Building buttons are smaller, so more fit on a row. Green dot and green edge = you can afford it. The one you picked still says "Picked — tap a plot".
- Works underway are one short line each with a **Cancel** button.
- The season line is a single row now. Hover it to read the full line. The **Claim** button is still on the right.

## 2026-11-24 — The Ledger folds too

- On the **Crown** tab, click the **Ledger of Crowns** title bar (▾ / ▸) to fold or unfold it. Your choice is remembered.
- It starts folded after your first visit. Folded, the title bar still shows how many entries there are and the newest one.
- The **Compact** button folds it along with everything else.

## 2026-11-24 — More room for the board

- The map now sits right under your stores, the primer and the tabs. The study tree and the province card moved **below** the map.
- Big panels can fold: click a panel's title bar (▾ / ▸) to open or close it. Your choice is remembered.
- Foldable: Primer, Study tree; on Kingdom: Realm notes, Standing works, Flags, People, Market; on World: Holds on the Board, Market & auction; on Crown: Events, Achievements.
- The busiest panels start folded after your first visit. A short line next to the title still tells you what's inside (for example "Studying Husbandry · 3/16 known").
- New **Compact** button in the top bar: folds everything and tightens spacing. Click again to unfold all.
- When the camera is on **Board**, the stores strip shrinks to one line.

## 2026-11-24 — Source-based board music lighting & weather lift

- **Board ambient lighting by music source:**
  - Playing **Travis Brown** bathes the map/board in a warmer gold glow.
  - Playing **Lofi** shifts the map/board to a cooler dusk-blue glow.
  - Playing the **Realm** score matches the current season palette (**Spring** green, **Summer** gold, **Autumn** amber, **Winter** frost).
- **Gentle pulse & weather lift:** While music plays, the board ambient light softly breathes (`pointer-events: none`, never blocking clicks or UI panels), active rain/snow thickens slightly, and clear skies catch a few gentle drifting light motes (disabled under reduced-motion settings).

## 2026-11-24 — Pick your music

- The top bar now has a gold **music button**. Press **▶** to play, **❚❚** to pause.
- Click the song name next to it to open the full list: two songs by **Travis Brown** (*All We Know*, *Holding On*), the **Realm** score (changes with the season and holidays), and 31 **lofi** tracks. Click any song to play it.
- Inside the list: skip back / forward, and a volume slider.
- The game remembers your last song and your volume. It stays silent until you press play.
- Only one song plays at a time.

## 2026-11-24 — Living culture banner on culture line and home keep (bakeoff/gemini-culture-line)

- **Fluttering culture banner with realm patterns:**
  - **Culture line:** A small fluttering swallowtail banner now sits beside your Culture line on the Kingdom tab, shifting both its cloth colors and heraldic pattern (`chevron`, `pine`, `diamond`, `stripe`, `wave`, `band`, `check`, `saltire`, `reed`, `peak`) whenever you switch between any of the 10 cultures.
  - **Home keep banner:** Your home keep on the isometric board flies a matching miniature culture banner above its spire that updates immediately with your active culture.
- **Zero gameplay impact:** The culture banner is purely decorative (`pointer-events: none !important;`), respects reduced-motion settings, and never blocks clicks.

## 2026-11-22 — Living age seal on age line and home keep (bakeoff/gemini-age-line)

- **Epoch-shifting living age seal:**
  - **Age status line:** A small octagonal age seal sits beside the Age / Dawn line on the Kingdom tab, shifting palette, adding tier glints, glowing brighter, and pulsing faster as each new Dawn is reached (and shining strongest when Second Dawn is ready).
  - **Home keep seal:** Your home keep on the isometric board also wears a matching age seal that advances through bronze, gold, amethyst, and sapphire-gold epochs as your Dawn rises.
- **Zero gameplay impact:** The age seal is purely decorative (`pointer-events: none !important;`), respects reduced-motion settings, and never blocks clicks.

## 2026-11-21 — Living lectern pip on research line and home keep (bakeoff/gemini-research-line)

- **Glowing & page-turning lectern pip:**
  - **Research line & lectern:** A small open-codex lectern pip sits beside the Studies line and Lectern header (and lights up `.sc-research-status-line` icons), softly glowing and turning pages whenever a study is underway.
  - **Home keep lectern:** Your home keep on the isometric board also shows a matching miniature lectern pip that glows and turns pages while scribes are researching.
- **Zero gameplay impact:** The lectern pip is purely decorative (`pointer-events: none !important;`), respects reduced-motion settings, and never blocks clicks.

## 2026-11-19 — Living scroll pip on quests line and home keep (bakeoff/gemini-quests-line)

- **Unrolling & glowing quest scroll pip:**
  - **Quests line & panel:** A small parchment scroll pip sits beside the Quests header (and softly unrolls and glows on the active Quests status line and `ScrollPip` badges), brightening further when a completed quest is ready to claim.
  - **Home keep scroll:** Your home keep on the isometric board also displays a matching parchment scroll pip above the keep spire that gently unrolls and glows while any quest is active.
- **Zero gameplay impact:** The quest scroll pip is purely decorative (`pointer-events: none !important;`), respects reduced-motion settings, and never blocks clicks.

## 2026-11-19 — Living omen pip on events line and home keep (bakeoff/gemini-events-line)

- **Shifting & glowing event omen pip:**
  - **Events line & panel:** A small omen medallion sits beside the Next event / Latest event headers (and shifts/glows on the active Events status line), changing colors by event omen (`harvest`, `timber`, `spoil`, `levy`, `tribute`) while an event from the current period is in force.
  - **Home keep omen:** Your home keep on the isometric board also shows a matching omen pip above the keep spire that lights up and shifts gently whenever a world event is active.
- **Zero gameplay impact:** The omen pip is purely decorative (`pointer-events: none !important;`), respects reduced-motion settings, and never blocks clicks.

## 2026-11-17 — Living decree seal pip on decrees line and home keep (bakeoff/gemini-decrees-line)

- **Glowing & flickering decree wax seal pip:**
  - **Decrees line & panel:** A small royal wax-seal pip sits beside the decrees hint and Royal decrees header (with glowing molten flicker on active `WaxSealPip` badges), lighting up with a soft gold glow and gentle flicker whenever a royal decree is active.
  - **Home keep seal:** Your home keep on the isometric board also displays a matching decree wax seal that lights up and flickers while any decree is in force.
- **Zero gameplay impact:** The decree seal pip is purely decorative (`pointer-events: none !important;`), respects reduced-motion settings, and never blocks clicks.

## 2026-11-15 — Living stamp pip on stamps line and home keep (bakeoff/gemini-stamps)

- **Glowing wax-seal stamp pip:**
  - **Stamps line:** A small wax-seal pip sits beside the Stamps status row and Stamps heading on a joined hold, glowing and pulsing gently whenever stamps are active.
  - **Home keep seal:** Your home keep on the isometric board also shows a matching wax-seal pip that lights up when a stamp is active.
- **Zero gameplay impact:** The stamp pip is purely decorative (`pointer-events: none !important;`), respects reduced-motion settings, and never blocks clicks.

## 2026-11-15 — Living culture crest pip on culture line and home keep (bakeoff/gemini-culture)

- **Pulsing culture crest on the culture line and home keep:**
  - **Culture-colored heraldry:** Your active culture's shield crest gently pulses and shifts its aura and tabard colors whenever you switch cultures.
  - **Shown in two places:** Appears right next to the Culture status line on the Kingdom tab and as a miniature shield crest on your home keep on the isometric board.
- **Zero gameplay impact:** The crest pip is purely decorative (`pointer-events: none !important;`), respects reduced-motion settings, and never blocks clicks.

## 2026-11-15 — Living prestige crown seal on prestige line and home keep (bakeoff/gemini-prestige)

- **Glowing prestige crown pip:**
  - **Prestige status line:** A small living crown seal now sits beside your Age / Dawn status line on the Kingdom tab.
  - **Home keep seal:** Your home keep on the isometric board also wears a matching floating crown seal above its spire.
  - **Stronger glow as prestige rises:** Each Dawn level enriches the crown's gold, adds crown gems, brightens its aura, and quickens its gentle pulse.
- **Zero gameplay impact:** The crown pip is purely decorative (`pointer-events: none !important;`), respects reduced-motion settings, and never blocks clicks.

## 2026-11-14 — The lectern now has a study tree (wave/research-tree, not merged yet)

- **New "Study tree" box at the top of the lectern.** It shows all sixteen studies at once, before the long list of cards.
- **Branches.** Each row shows a first study on the left and the deeper study that builds on it on the right, joined by a line. The line is grey and dashed until you know the first study. Then it turns gold.
- **Marks.** ✓ Known. ◔ Studying. ● Ready to study now. ○ Waiting (the lectern is busy, or your stores are short). ✗ Sealed (something is still needed).
- **One short line per study.** It says the percent and seconds left, or what the study still needs (for example "Needs Husbandry, Keep II"), or what you are short of (for example "Short 15 food").
- **Progress bars.** Each study has a small bar. The header shows how many studies you know out of sixteen.
- **Click a study to jump to its card.** The card is where the Study and Cancel buttons are. The card gets a gold outline for a moment so you can find it.
- **Four studies stand alone.** Fieldcraft, Screening, Horse lore and Siege craft have no deeper study yet. They sit in their own group under the branches.
- **Nothing else changed.** Costs, times, requirements and buttons are exactly as before.

## 2026-11-13 — Weather now tells you what it does (wave/weather)

- **New "Weather" line.** The Kingdom tab and the card you get when you click a tile you can see now show the current sky: **Clear**, **Rain**, **Storm** or **Snow**, with a small icon. The sky holds for a whole season.
- **Rain.** Marches are **20% slower** and gather columns bring home **10% less**.
- **Storm.** Marches are **40% slower**, gather columns bring home **25% less**, and your keep sees less far. The line gives the numbers, for example "keep sees 3 tiles out, down from 5".
- **Snow.** Your keep sees less far. Marches and gather hauls are normal.
- **Clear.** Everything is normal.
- **Tiles you already scouted stay seen.** Bad weather only shortens how far the keep sees on its own.
- **Heads up.** The rain or snow drawn on the board can differ from this line. The line shows the weather the game rules really use.
- **Nothing else changed.** This is a read-only line. The weather rules are exactly as before.

## 2026-11-13 — Subtle living day-night wash and night building lantern glows (bakeoff/gemini-day-night)

- **Day-night atmosphere & night lanterns on the board:**
  - **Warm daylight to cool night:** The isometric board now gently shifts from warm golden daylight and amber dusk into cool moonlit night as time passes.
  - **Building lanterns at night:** Completed buildings on revealed holds emit soft, flickering warm lantern glows once night falls.
- **Zero gameplay impact:** All wash and lantern glow layers are purely visual (`pointer-events: none !important;`), respect reduced-motion preferences, and never block clicking tiles or issuing commands.

## 2026-11-13 — Subtle living season wash over the isometric board (bakeoff/gemini-season-wash)

- **Seasonal tint and softened fog on the board:**
  - **Four-season atmosphere:** The isometric board now carries a gentle living seasonal wash that shifts with the calendar — fresh **spring** green, warm **summer** gold, harvest **autumn** amber, and crisp **winter** cool frost.
  - **Softened fog edges:** Unexplored fog clusters softly pick up the season's tint so the mist blends naturally into the surrounding realm.
- **Zero gameplay impact:** The wash layer is purely visual (`pointer-events: none !important;`), respects reduced-motion preferences, and never blocks clicking tiles or issuing commands.

## 2026-11-13 — Living fluttering keep banners and outpost flags with realm colors (bakeoff/gemini-keep-banners)

- **Fluttering keep banners and outpost flags on the board and atlas:**
  - **Realm-colored heraldry:** Every revealed keep, player outpost, and rival camp now flies a living heraldic banner or pennant colored to its realm (royal cobalt and gold for your crown, crimson for the rival, teal for Silk & Crescent, burnt orange for Ash & Flame, violet for Veil, and distinct crests for custom realms).
  - **Animated cloth & trailing streamers:** Banners wave gently from their flagpoles with a two-part cloth and trailing streamer ribbon. Player outposts with a posted garrison fly an extra golden honor ribbon.
  - **Weather-reactive wind:** Banners flutter briskly in rain or snow and whip fiercely during storms.
- **Zero gameplay impact:** All banners, masts, and streamers are purely decorative (`pointer-events: none !important;`), respect your reduced-motion settings, and never block clicking tiles or issuing commands.

## 2026-11-12 — CSS & SVG hygiene audit pass 2 (bakeoff/gemini-css-hygiene-2)

- **Click-blocking immunity & UI responsiveness:**
  - Audited all living icons, pips, glyphs, status bars, and decorative veils across every tab (Kingdom, War, Crown, Army, World).
  - Ensured that all decorative dots, status pips, and progress bar tracks can never intercept mouse clicks or touch events, guaranteeing that action buttons (such as Ascend on the age line, Study on lectern cards, and Claim on seasonal rewards) always receive direct input reliably.
- **Codebase cleanup & performance:**
  - Purged obsolete legacy styles and unreferenced marker classes across the interface styles.
  - Zero gameplay, simulation, or visual changes; purely under-the-hood polish for click safety and render efficiency.

## 2026-11-12 — Living research glyphs showing locked, available, and completed states (bakeoff/gemini-research-advanced)

- **Living research emblems on study cards:** Research cards in the Academy Lectern on the Kingdom tab now feature animated living illustrations that visually reflect their exact state:
  - **Locked:** Sealed with a sturdy iron padlock shackle and casing that gently breathes with cold iron vigilance, signaling prerequisites, hall requirements, or Keep gates that still need to be built.
  - **Available:** A radiant 4-point golden discovery spark and pulsing circular beacon invite study, showing that all prerequisites and costs are ready to be pursued. When an Academy stands, an azure speed shimmer is added.
  - **Studying:** An active circular ink progress ring traces your scholars' progress, crowned with a flickering lantern flame illuminating the lectern.
  - **Completed:** Mastered knowledge is crowned with a celestial scholar star and an arching golden laurel wreath, celebrating codified wisdom.
- **Zero gameplay impact:** All icons and animations are strictly decorative overlay layers (`pointer-events: none !important;`). They respect your operating system's reduced-motion settings and never block clicking Study or Cancel buttons or reading cost requirements.

## 2026-11-12 — Living omen pips that react to event types and progress (bakeoff/gemini-events-advanced)

- **Living omen emblems on event cards:** The omen icons on event cards in the Crown tab now feature animated living illustrations that visually react to the specific portent:
  - **Celestial Comet:** A blazing comet with streaming fire tails and glowing embers. Tribute events display a merchant coin emblem glinting in the flame.
  - **Prophetic Raven:** Perched raven with obsidian wings that gently breathe and feathers that ruffle in the wind, complete with a blinking golden eye. Blighted spoilage events emit rising red miasma spores, while militia levies display a martial spear and pennant.
  - **Golden Harvest:** A tied sheaf of wheat with swaying stalks and sparkling harvest glints. Timber windfall events include a fluttering oak leaf and acorn.
- **Visual resolution progress ring:** When an event is awaiting your decision, an amber progress ring traces around the omen pip and pulses gently until resolved. Completed events seal the ring in clean emerald green (or crimson for losses).
- **Zero gameplay impact:** All animations and glows are strictly decorative overlay layers (`pointer-events: none !important;`). They respect your operating system's reduced-motion settings and never block clicking event choices or reading descriptions.

## 2026-11-11 — Living roads, mountain trails, and connected route highlights on the board (bakeoff/gemini-board-roads)

- **Visible road networks across the board:** The isometric map now displays a living network of roads and trails that visually connect your provinces:
  - **Paved highways:** Settled corridors between revealed provinces show warm packed-earth roadbeds with dark ink borders and pale crown centerlines.
  - **Mountain trails:** Rugged passes threading through mountain peaks transition into narrow dashed trails winding over the terrain.
  - **Edge of the shroud:** Paths that lead toward unexplored territory terminate cleanly at the fog border with subtle breathing mist wisps.
- **Illuminated connected routes on selection:** When you select any province on the board, all directly connected routes leading in and out of it instantly illuminate:
  - Glowing amber pulse aura along the connecting paths.
  - Animated flow dashes indicating travel directions to neighboring lands.
  - Waymarker beacons marking the route endpoints.
- **Animated travelers, dust motes, and milestones:**
  - Tiny caravan traveler dots wander along active roads with drifting dust motes trailing behind them.
  - Busy intersections where multiple roads meet feature small carved stone milestone markers.
  - Active army marches traveling along routes create an additional golden route pulse wave.
- **Zero gameplay impact:** All roads, trails, beacons, and travelers are decorative overlay layers (`pointer-events: none !important;`). They follow your display motion settings (respecting reduced motion) and never block selecting provinces, inspecting tiles, or issuing march commands.

## 2026-11-11 — Living prestige crest and age seal on the prestige status line (bakeoff/gemini-prestige-line)

- **Living age seal that evolves with your realm:** The prestige / age status line on the Kingdom tab now features a living heraldic crest that visually transforms as your kingdom advances through its Dawns:
  - **Dawn 0 (Mortal Dawn):** An ancient stone arch foundation beneath a quiet morning crescent and pale dawn horizon.
  - **Dawn 1 (First Second Dawn):** A gilded solar disc crowned with an arching laurel wreath and single radiant apex star.
  - **Dawn 2 (Age of Crowns):** A twin-peaked heraldic coronet flanked by twin radiant stars.
  - **Dawn 3 (Imperial Epoch):** A grand imperial diadem crown with triple constellation stars and a vibrant mantle.
  - **Dawn 4+ (Celestial Era):** A mythic celestial crown with diamond heart, quad constellation stars, and a luminous solar corona.
  - **Shared Realm:** An enduring stone monolith with an azure celestial disc.
- **Living ascension alert:** When your kingdom gathers enough resources to claim its next Second Dawn, a pulsing light ripple expands outward from the seal and solar rays shimmer, indicating that your realm is ready to ascend from the Crown tab.
- **Zero gameplay impact:** The crest is purely visual (`pointer-events: none !important;`), honors reduced-motion settings, and never interferes with buttons or reading. Ascension rules and resource requirements are unchanged.

## 2026-11-11 — Study cards show the cost again

- **Cost row is back.** Open the Keep, then the Lectern. Each study card shows a **Cost** row with one small chip per resource, such as "20 food" and "12 wood". A chip is red when you do not have enough.
- **It tells you what is stopping you.** Under the chips: "Short 13 food, 4 wood.", "Stores cover it. Ready to study.", or "Lectern is busy with Husbandry." Studies you have started or finished say "Paid."
- **Short Study button.** The button says, for example, "Study husbandry (14s)". The number is how long the study takes.
- The new inkwell badges and progress rings are still there. Nothing about research itself changed.

## 2026-11-11 — Living research glyphs and ink pips that change with study progress (bakeoff/gemini-research-tree)

- **Living inkwells and progressive ink pips on study cards:** Each research card in the Keep Lectern now features an animated medieval inkwell and quill badge in its top corner:
  - **Rising ink level:** As your scholars study, the fluid ink level inside the inkpot visibly rises from empty to full.
  - **Transcription quill motion:** When research is actively underway, the goose quill feather dips into the inkwell and bobs with writing motion, with delicate ink vapours rising from fresh parchment.
  - **Progress droplet track:** A track of four small ink droplets beside the inkpot fills one by one as study progress passes 25%, 50%, 75%, and 100%.
  - **Illuminated gold master seal:** When a study is fully completed and known, the inkwell illuminates with radiant royal gold ink and a twinkling 4-point scholar star.
  - **Sealed stone inkpot:** Locked studies that still lack buildings or Keep upgrades show a dry stone inkpot with a sealed cap.
- **Dynamic progress ring on research glyphs:** The research discipline emblem at the bottom of the card now traces a living progress ring that fills as scribes transcribe, and the text notes your exact percent completion.
- **Strictly visual:** All ink pips, quills, droplets, and progress rings are strictly visual (`pointer-events: none !important;`), honor reduced-motion preferences, and never block button clicks, cancellations, or reading. No game rules, research costs, or timers were changed.

## 2026-11-11 — Living seasonal crest and weather on season status lines (bakeoff/gemini-season-claim)

- **Living seasonal crests across the realm:** The season status lines now feature living, animated heraldic crests and weather pips that transform dynamically with the realm's current season:
  - **Spring:** Vernal fresh sprout and blossom with drifting flower pollen and sparkling dewdrop glints.
  - **Summer:** Radiant high-noon sun with cardinal sunbeams, solar flare sparkles, and rising heat shimmer.
  - **Autumn:** Harvest oak leaf with acorns, harvest star twinkle, and windblown autumn leaves caught in swirling gales.
  - **Winter:** Six-pointed crystalline snowflake with a faceted ice diamond core and gentle drifting snow flurries.
- **Season court claim ready indicator:** On the Crown Tab's Season Court card, an expanding ripple ring pulses around the season pip when the seasonal turn or tribute is ripe for collection, resting peacefully once acknowledged.
- **Where to see them:**
  - On the Crown Tab inside the Season Court card header and status line.
  - In the Province Inspect panel beside the season description and in the terrain climate breakdown.
  - In the Kingdom Tab hold summary strip beside the realm season indicator.
- **Non-intrusive & accessible:** All seasonal pips, weather motes, and ready rings are strictly decorative (`pointer-events: none !important;`), respect reduced-motion settings, and will never interfere with clicking, tab navigation, or reading. No game rules or sim calculations were changed.

## 2026-11-11 — Tribute line is back on diplomacy cards

- **Tribute status line restored:** realm cards on the War tab and crown cards on the World tab again show a one-line tribute status above the buttons (cost, opinion gain, and "ready", how much gold you are short, or that standing is already as high as it goes).
- **Gift button is gated again:** the Gift button greys out when you cannot send a gift, and its label shows the real opinion gain (for example +17 with the Court doctrine).
- The glowing tribute coffer pip from the last update is unchanged.

## 2026-11-11 — Living gift and tribute pips on diplomacy realm cards (bakeoff/gemini-diplomacy-gifts)

- **Living tribute coffers on realm cards:** Diplomacy cards in both the War Room (War tab) and Known Crowns (World tab) now feature animated living tribute pips:
  - **Ready to send tribute:** When your treasury holds at least 15 gold to send a diplomatic tribute or gift, a glowing golden tribute coffer appears in the top corner of the realm card and beside the gift button, pulsing with a warm amber breathing aura and shimmering coin sparkles.
  - **Tribute dispatched celebration:** When you send tribute to a realm, the coffer bursts with a luminous celebratory gold glow, an expanding celebration ripple ring, and rising golden dust motes to confirm your diplomatic envoy was received with thanks.
- **Clear treasury reading:** If you lack the 15 gold required to dispatch tribute, the badge rests quietly and the button pip dims to a calm bronze silhouette.
- **Non-intrusive:** All gift pips, glow effects, and celebration rings are strictly visual (`pointer-events: none`) and will never block button clicks, war declarations, or text reading. No game mechanics or sim math were changed.

## 2026-11-11 — Living unit chips for unique culture units (bakeoff/gemini-culture-units)

- **Living heraldic chips for unique culture troops:** The five cultures that muster unique martial units now feature distinct, animated 28px living chips:
  - **Mist Reach Rangers:** Hooded bowman with a drawn hunting bow, veiled in a breathing mist-blue aura and drifting morning fog wisps.
  - **Glen Holds Banners:** Highland battle standard bearer with a fluttering emerald pennant and wind-blown glen pollen.
  - **Salt Reaches Outriders:** Coastal desert cavalryman with a curved sabre, silver charge aura, and trailing salt-dust motes.
  - **Fen Steads Wardens:** Marshland sentinel with a reed-wrapped spear, mossy vitality glow, and swaying wetland rushes.
  - **Peak Holds Lancers:** Heavy plate knight with a couched frost lance, glacial blue aura, and drifting mountain frost crystals.
- **Where to see them:** In the Culture Picker when reviewing your realm's heritage, beside the unique unit name in each culture card, and in the Balance Notes culture breakdown table.
- **Subtle & non-blocking:** All chips and animations are strictly decorative (`pointer-events: none`), honoring reduced-motion preferences and never obstructing clicks, culture selection, or text readability.

## 2026-11-11 — Living heal glow and bandages on wounded units (bakeoff/gemini-infirmary)

- **Field bandages on wounded troops:** When you have wounded soldiers in your host, a small crossed-linen bandage pip appears in the corner of your militia unit chip and beside the Wounded card on the Army tab.
- **Living restorative heal glow:** When your Infirmary is actively tending to wounded troops (either through the automatic worker heal or a manual treat order), the bandages glow with a gentle emerald pulse, spinning herbal aura ring, and rising restorative motes.
- **Infirmary cots lit with care:** In the Keep Yard room, infirmary cots now display an emerald medical cross and green soothing halo when healing is underway.
- **Non-intrusive:** All bandage pips and glow layers are purely visual (`pointer-events: none`) and will never block training, clicks, or text reading. No sim rules or balance numbers were changed.

## 2026-11-11 — The Infirmary heals by itself (wave/infirmary-heal, not merged yet)

- **Auto-heal.** If you have a finished Infirmary with at least one worker in it, your wounded now get better without you clicking. Every 10 seconds, one wounded in ten (rounded up, so always at least one) comes back as militia. It costs no food.
- **It needs a worker.** An Infirmary with nobody working in it does not heal. Neither does one that is still being built or was knocked down in a siege. Post a worker on it from the Kingdom tab.
- **Where to see it.** Army tab, Wounded card. A green line reads **Healing · N wounded · next M in Xs**. If you have an Infirmary but no worker in it, an amber line reads **Not healing · no worker at the Infirmary**.
- **Treat still works.** The Treat button is the same as before: 4 food, one wounded back as militia in 5 seconds (4 with a Barracks). Use it when you want troops back faster than the Infirmary manages alone.
- The pace is a first guess. Tell us if it feels too slow or too generous.

## 2026-11-11 — Living glyphs and visual flair on deeper research studies (bakeoff/gemini-research-tree)

- **Bespoke emblems for deeper studies:** Under the Name, Progress, and Bonus lines on each tier II study card in the Keep Lectern, subtle living emblems and corner watermarks now depict the study's unique scholarly craft instead of reusing first-tier artwork:
  - **Crop rotation:** Four-field crop cycle with seasonal clover, golden barley, fallow furrows, and turning plowshare.
  - **Timber framing:** Heavy pegged timber truss with carpenter's plumb line and framing dowels.
  - **Fortification:** Crenellated curtain-wall fortress with defensive machicolations and crosslet arrow slits.
  - **Supply trains:** Covered draught wagon with spoked wheels, harness hitch, and swinging road lantern.
  - **Cartography:** Unfolded realm atlas chart with island coasts, rhumb lines, and mariner's compass rose.
  - **Quartermastery:** Balanced beam scale weighing provisions and talers, stamped with the quartermaster's chevron.
- **Prerequisite link flair:** When a required first-tier study is mastered, the "Builds on" connecting branch glows with a warm, steady golden pulse.
- **Clean reading & play:** All glyphs and watermarks are non-interactive (`pointer-events: none`) with gentle opacities that never obscure text, timers, or the Study / Cancel buttons. No game numbers changed.

## 2026-11-10 — Six deeper studies on the lectern (wave/research-tree, not merged yet)

The lectern in the Keep now has a second row of studies. Each one builds on a study you already know, so the lectern is split into **I First studies** (the ten you had) and **II Deeper studies** (six new ones).

- **Crop rotation** (after Husbandry, Keep II): another +10% food. Costs 60 food, 30 wood, 20 gold.
- **Timber framing** (after Forestry, Keep II): another +10% wood. Costs 60 wood, 30 food, 20 gold.
- **Fortification** (after Masonry, Keep III): another +10% stone, and walls hold another +24 HP. Costs 70 stone, 40 wood, 30 gold.
- **Supply trains** (after Logistics, Keep III): +100 warehouse space and one more column on the board, up to what your Keep allows. Costs 60 gold, 50 wood, 40 food.
- **Cartography** (after Surveying, Keep III): you see one tile farther and scouting costs 4 gold less. Costs 50 gold, 30 wood.
- **Quartermastery** (after Drill, Keep II): training troops costs 8% less. Costs 50 food, 45 gold, 30 wood.

How it works:

- A deeper study card says "Builds on Husbandry" (or whichever study it needs). Until you know that study the card is sealed and its Study button is greyed out.
- The Study and Cancel buttons work exactly as before. Still one study at a time, and cancelling still refunds the unused part.
- An Academy still counts as the hall for every study and still makes new studies 20% shorter.
- Your existing studies and saves are untouched.

These numbers are a first pass and have not been playtested. If a study feels too cheap, too dear or pointless, write it down here.

## 2026-11-10 — Richer lighting and atmosphere on the board (bakeoff/gemini-board-light)

- **Living atmosphere & time-of-day:** The isometric diamond board now breathes with a richer, softer lighting pass that tracks the passing hours:
  - **Sky horizon & beams:** Soft horizon glow and subtle sun/moonbeams in the backdrop that shift gently across warm dawn, clear daylight, amber dusk, and starry night.
  - **Terrain relief & shading:** Seen tiles now carry delicate sunward rim gleams and leeward bevel shadows, giving hills, meadows, and woods tangible isometric depth.
  - **Keep lanterns & ground shadows:** Keeps and resource nodes cast soft foundation contact shadows onto the earth. At dusk and nightfall, warm lantern sparks gleam in keep windows and campfire embers glow softly under field camps.
- **Clean reading & play:** All lighting effects are pure decorative underlays with strict non-interactive layers (`pointer-events: none`) and gentle opacities, ensuring unit tokens, march paths, roads, and territory clicks stay 100% crisp and responsive. No game numbers changed.

## 2026-11-10 — Living scroll glyphs on quest cards (bakeoff/gemini-quest-living)

- **Living scroll emblems:** Under the Name, Progress, and Reward rows on each quest card in the Quests panel, a subtle living emblem now portrays the quest's royal mandate and seal status:
  - **Open mandate:** Unfurled parchment mandate with a poised quill and subtle seal charge while the quest is underway.
  - **Ready to claim:** Illuminated parchment halo and lit royal wax seal with a crowning star when complete and ready for collection.
  - **Claimed chronicle:** Ribbon-bound archival chronicle scroll calmly resting in the archives once collected.
  - **Motif charges:** Unique charges for holy sanctums (cross), scout patrols (compass), martial valor (crossed blades), trade caravans (wheel), and royal edicts (sovereign disc).
- **Clean reading & rewards:** Soft corner watermarks stay tucked away in the bottom-right pocket of each quest card, keeping hints, progress meters, and the Claim reward button completely clear and responsive. No game numbers changed.

## 2026-11-10 — Quest cards are easier to read (wave/quest-living)

- Each quest card now shows its scroll in a small round coloured badge next to short lines: the **name** (with what to do, and whether the seal is unsealed, lit or sealed), **Progress** (0/1 or 1/1 and a bar) and **Reward** (the gold, or what you already took).
- The Claim button works exactly as before. No game numbers changed.

## 2026-11-10 — Living omen glyphs on event cards (bakeoff/gemini-event-living)

- **Living omen emblems:** Under the Name, Omen, and Duration rows on each event card in the events chronicle, a subtle living emblem now portrays the event's portent and resolution state:
  - **Comet:** Streaking cosmic tail and drifting stardust motes with a pulsing star nucleus for signs in the sky and merchant tributes.
  - **Raven:** Prophetic midnight halo and perched watcher with a pulsing seer eye for levy summons and store spoilage portents.
  - **Harvest:** Radiant golden sun-halo and swaying wheat sheaf with pulsing tie-knot motes for bountiful harvests and timber windfalls.
- **Clean reading & choices:** Soft corner watermarks stay tucked away in the bottom-right pocket of each event card, keeping event text, tick timestamps, duration meters, and Accept/Refuse choice buttons completely clear and responsive. No game numbers changed.

## 2026-11-10 — Event cards are easier to read (wave/event-living)

- Each event card now shows its omen (comet, raven or harvest) in a small round coloured badge next to short lines: the **name** (with its omen and whether it is the latest, waiting on you, a loss, or settled), **Omen** (what the event did, like "+10 gold") and **Duration** (waiting for your choice, or resolved, and when it fired).
- Event choice buttons work exactly as before. No game numbers changed.

## 2026-11-09 — Living crest glyphs on realm cards (bakeoff/gemini-diplo-living)

- **Living realm emblems:** Under the Name, Stance, Pact, and Power rows on each realm card on the War tab and World tab, a subtle living emblem now portrays the realm's heraldic crest and diplomatic stance:
  - **Player Crown:** Radiant imperial solar crown with warm golden beacon rays.
  - **Rival Hold:** Crossed iron arming swords and fortified stone keep in alert crimson.
  - **Frostpeak:** Twin bearded northern waraxes with frost runic horns.
  - **Silk Coast:** Gilded merchant caravel with billowing mainsail and scales of trade.
  - **Veiled Realm:** Eye of providence and eightfold star in mystical lavender.
  - **Tidehold:** Abyssal trident and surging ocean breaker waves.
  - **Embercrag:** Fire-phoenix and rising arcane flame plumes.
- **Clean reading & controls:** Soft corner watermarks stay tucked away in the bottom-right pocket of each realm card, keeping opinion stats, truce countdowns, pact affiliations, power comparisons, and Declare War / Gift buttons crisp and unobstructed. No game numbers changed.

## 2026-11-09 — Realm cards in Diplomacy are easier to read (wave/diplo-living)

- On the **War** tab Diplomacy grid and the **World** tab Known Crowns, each realm card now shows its crest in a small round coloured badge next to short lines: the **name** (with its stance, like friendly or at war), **Stance** (truce time and opinion), **Pact** (which pact that realm belongs to, whether it leads it, and whether you are in it too) and **Power** as before.
- All buttons (Declare war, Gift, Scout, Tribute, Trade) work exactly as before. No game numbers changed.

## 2026-11-09 — Living decree glyphs on decree cards (bakeoff/gemini-decree-living)

- **Living decree emblems:** Under the Name, Duration, and Effect rows on each royal decree card on the Crown tab, a subtle living emblem now portrays the decree's royal office and proclamation state:
  - **Muster the Host:** Crossed arming swords with war coronet and spiked battlements drifting in martial amber when ready, with active fiery gleam while the host is assembled.
  - **Harvest Rite:** Golden wheat ear with crescent sickle and radiant solar grain pip pulsing warmly while harvest abundance is in force.
  - **Send Envoys:** Courier messenger wings with royal parchment scroll and envoy star glowing in diplomatic azure while emissaries ride.
- **Clean reading & controls:** Soft corner watermarks stay tucked away in the bottom-right pocket of each decree card, keeping countdown meters, resource costs, and Issue buttons crisp and unobstructed. No game numbers changed.

## 2026-11-09 — Decree cards are easier to read (wave/decree-living)

- In **Royal decrees**, each card now shows its wax seal in a small round coloured badge next to three short lines: the **name** (with its seal, like muster or envoys, and whether it is ready, short, or in force), **Duration** (how long it lasts, or how long is left with a bar) and **Effect** (what the decree does).
- The cost line and the Issue button work exactly as before. No game numbers changed.

## 2026-11-09 — Living research glyphs on research cards (bakeoff/gemini-research-living)

- **Living research emblems:** Under the Name, Progress, and Bonus rows on each research card on the Academy / lectern, a subtle living emblem now portrays the discipline's scholarly field and study status:
  - **Agronomy (Husbandry, Forestry):** Folio leaf and furrow sheaf drifting in amber ink while study is underway.
  - **Masonry (Masonry):** Ashlar plumb-line and dressed stone keystone reflecting quarry and architectural treatises.
  - **Cartography (Logistics, Surveying):** Astrolabe compass and star dial glowing softly under academy guidance.
  - **Tactics (Fieldcraft, Drill, Screening):** Commander standard and marching banner drifting in martial steel.
  - **Horsemanship (Horse):** Steed crest charger profile symbolizing mounted reconnaissance and cavalry arts.
  - **Siegecraft (Siege):** Trebuchet engine arm and stone shot framed in poliorcetics blueprints.
- **Clean reading & controls:** Soft corner watermarks stay tucked away in the bottom-right pocket of each card, keeping progress meters, hall requirements, Study buttons, and Cancel actions crisp and unobstructed. No game numbers changed.

## 2026-11-09 — Research cards are easier to read (wave/research-living)

- On the Academy / lectern, each study card now shows its scroll mark in a small coloured badge next to three short lines: the **name** (with its field, like agronomy or siegecraft, and whether it is open, studying, known or sealed), **Progress** (with a bar while studying) and **Bonus** (what the study gives you, marked "active" once learned).
- The Study and Cancel buttons work exactly as before. No game numbers changed.

## 2026-11-09 — Living building glyphs on building cards (bakeoff/gemini-building-living)

- **Living building emblems:** Under the Name, Level, Staffed, and Bonuses rows on each building card in Kingdom Standing works, a subtle living emblem now portrays the structure's domain and operational activity:
  - **Hearth (Farms, Granaries, Cottages):** Gable rafters with amber hearth flame lit when staffed, warm when resting, and uncrewed pulse when hands are lacking.
  - **Craft (Lumber Camps, Sawmills, Quarries, Masons):** Keystone arch and spinning mill wheel drifting in emerald while yards are busy.
  - **Mint (Gold Mines, Markets, Mints):** Guildhall pediment and balance beam in gleaming gold while commerce flows briskly.
  - **Martial (Barracks, Stables, Ranges, Siege, Towers, Walls, Gate, Keep):** Stone battlements with watchtower beacon shining in steel azure.
  - **Sanctum (Academies, Chapels, Infirmaries):** Vaulted lancet arch and scholar star glowing in lavender calmness.
- **Clean reading & controls:** Soft corner watermarks stay tucked away in the bottom-right pocket above the footer buttons, keeping level meters, staffing lifts, Demolish, and Repair actions crisp and unobstructed. No game numbers changed.

## 2026-11-09 — Building cards are easier to read (wave/building-living)

- On the Kingdom tab, each standing building card now lists three short lines next to its picture: the **name** (with its kind: hearth, craft, mint, martial or sanctum), **Level** (current and max level, with a small bar) and **Staffed** (how much the workers lift it, with a small bar; it gently pulses when crewed and blinks amber when nobody is working there).
- The Bonuses line underneath and the Demolish / Repair buttons work exactly as before. No game numbers changed.

## 2026-11-09 — Living unit glyphs on unit cards (bakeoff/gemini-unit-living)

- **Living unit emblems:** Under the Name, Power, Cost, and Ready rows on each unit card in the Army tab, a subtle living emblem now portrays the regiment's operational readiness and branch of service:
  - **Infantry:** Crossed broadswords with green drift when levy is ready, amber pulse when stores are short, blue pulse during training drill, and calm silver when lore is sealed.
  - **Ranged:** Recurve longbow with notched flight arrow reflecting archer company readiness.
  - **Cavalry:** Armored destrier charger helm with chamfron and flowing crest for knightly and mounted units.
  - **Command:** Winged imperial coronet with command scepter keystone for elite leadership cadres.
- **Clean reading & controls:** Soft corner watermarks stay tucked away in the bottom-right pocket of each unit card, keeping power bars, per-unit costs, drill timers, batch counters, and train buttons crisp and unobstructed. No game numbers changed.

## 2026-11-09 — Unit cards are easier to read (wave/unit-living)

- On the Army tab, each unit card now lists three short lines next to its picture: the **name** (with its kind: infantry, ranged, cavalry or command), **Power** (with a small bar comparing it to your strongest unit, and how many you have home or away) and **Cost** (price per unit, batch size and drill time).
- The ready line underneath, the train click and the x1/x5/x10 buttons work exactly as before. No game numbers changed.

## 2026-11-08 — Living resource glyphs on resource cards (bakeoff/gemini-resource-living)

- **Living resource emblems:** Under the Name, Stock, and Income rows on each resource card at the top (Food, Wood, Stone, Gold), a subtle living emblem now portrays the store's operational flow:
  - **Harvest Sheaf (Food):** Bound golden wheat with green drift when harvest intake flows, amber alert pulse when granaries are full, and red pulse when the larder is bare.
  - **Timber Cord (Wood):** Stacked cordwood logs with woodland drift when timber hauling is active, amber pulse when yards are capped, and red pulse when dry.
  - **Ashlar Cairn (Stone):** Dressed granite cairn with slate drift when quarry hewing is active, amber pulse when crypts are full, and red pulse when unworked.
  - **Crown Mint (Gold):** Stamped imperial coronet coin with warm gold drift when tribute is minted, amber pulse when coffers overflow, and red pulse on empty coffers.
- **Clean reading & controls:** Soft corner watermarks stay tucked away in the bottom-right pocket of each resource cell, keeping numbers, caps, progress meters, and income rates crisp and unobstructed. No game numbers changed.

## 2026-11-08 — Resource cards are easier to read (wave/resource-living)

- The four resource cards at the top (Food, Wood, Stone, Gold) now show three short lines: the name, **Stock** (how much you have, out of your storage limit, with a small bar) and **Income** (how much you gain per second, or *idle* if nothing is coming in).
- Full and bare stores still glow the same way. No game numbers changed.

## 2026-11-08 — Living flag and camp glyphs on flag cards (bakeoff/gemini-flag-living)

- **Living flags & camps:** Under the Name, Camp, Flag, and Stock rows on each Flags card in the Kingdom tab, a subtle living emblem now portrays the territory's operational status:
  - **Guarded Flags:** Tall hoisted realm banner fluttering in emerald green over a garrisoned command post with soldier count and remaining resource reserve.
  - **Threatened Redoubts:** Alert pulsing beacon in crimson warning whenever a rival march approaches the held outpost, displaying inbound realm and ETA seconds.
  - **Frontier Claims:** Lone outpost flag in warning amber marking unpatrolled territorial claims and untouched resource seams.
- **Clean reading & controls:** Soft corner watermarks stay tucked away in the bottom-right pocket of each card, keeping row text, stock meters, and Abandon buttons crisp. No game numbers changed.

## 2026-11-08 — Flag cards show what's left on the tile (wave/flag-living)

- On the **Kingdom** tab, under **Flags**, each flag card now has a fourth row, **Stock**: how much food, wood or stone is left on that tile, with a small bar. Amber when it runs low, red when *Dry*, *No pile* if the tile has nothing to gather.
- The rows are a little easier to scan (striped, with the tile name on top).
- The **Abandon** button works exactly as before. No game numbers changed.

## 2026-11-08 — Living camp and flag glyphs on garrison cards (bakeoff/gemini-camp-living)

- **Living garrison camps:** Under the Name, Flag, and Stock rows on each garrison camp card in the War Room (Garrisons section), a subtle living emblem now portrays the camp's readiness:
  - **Flying Camp Banner:** Fortified command pavilion and realm banner fluttering in emerald green with resource stockpile status.
  - **Threatened Camp Redoubt:** Alert pulsing beacon in crimson warning whenever a rival column marches on the held outpost, displaying ETA and the attacking realm.
  - **Struck Flag:** Leaning banner in caution amber indicating a contested outpost where the flag was struck.
- **Clean reading & controls:** Soft corner watermarks stay tucked away in the bottom-right pocket of each camp section, keeping node names, stock counts, power bars, and Recall buttons crisp. No game numbers changed.

## 2026-11-08 — Garrison camps show Name, Flag and Stock (wave/camp-living)

- In the **War Room**, under **Garrisons**, each camp card now shows three rows:
  - **Name** — what the tile is (Forage field, Timber stand…) and where it is.
  - **Flag** — *Flying* when quiet, *Under threat* in red with who is coming and how many seconds away.
  - **Stock** — how much wood, food or stone is left on the tile. Amber when it runs low or is dry.
- The **Recall** button and the power bar work exactly as before. No game numbers changed.

## 2026-11-08 — Living camp and flag glyphs on outpost cards (bakeoff/gemini-outpost-living)

- **Living outposts & camps:** Under the Name, Camp, and Flag rows on each outpost card in the Kingdom tab (Flags section), a subtle living emblem now portrays the camp's readiness:
  - **Guarded Camp:** Fortified command pavilion and banner fluttering in calm emerald green when soldiers are garrisoned.
  - **Frontier Flag:** Lone outpost banner flying in amber caution over an unattended territorial claim.
  - **Threatened Redoubt:** Alert pulsing beacon in crimson warning whenever a rival host marches toward the outpost, displaying ETA and the marching realm.
- **Clean reading & controls:** Soft corner watermarks stay tucked away in the bottom-right pocket of each card, keeping garrison power, threat warnings, and Abandon buttons crisp. No game numbers changed.

## 2026-11-08 — Flags show Name, Camp and Flag (wave/outpost-living)

- Open the Kingdom tab and scroll to **Flags**. Each of your outposts is now a small card with three rows.
- **Name** is what the tile is (for example "Forage field") and where it is on the map.
- **Camp** shows your garrison's power and how many soldiers are posted. It says "Unguarded" in amber when nobody is there.
- **Flag** says "Flying" when all is quiet. It turns red with "Under threat" and who is coming and how many seconds away when a rival column is marching on it.
- The Abandon button works the same. No game numbers changed.

## 2026-11-08 — Living node pile glyphs on gather node cards (bakeoff/gemini-node-living)

- **Living resource piles:** Under the Name, Stock, and Pile rows on each gather node card in ProvinceInspect (Tile group), a subtle living pile emblem now displays the nature of the resource reserve:
  - **Timber Stand (Wood):** Stacked cordwood logs with bark ends and wood ring details.
  - **Stone Outcrop (Stone):** Hewn ashlar stone cairn with dressed limestone blocks and keystone facets.
  - **Forage Field (Food):** Burlap grain bushels and forage sacks tied with twine.
- **Harvest-aware motion:** Full or untouched piles glow in calm emerald green with a gentle drift; draining piles pulse in warning amber with remaining counts; depleted dry piles pulse in alert crimson while waiting on regrowth.
- **Clean reading & controls:** Soft corner watermarks stay tucked away in the bottom-right pocket of each card, keeping stock and pile numbers crisp. No game numbers changed.

## 2026-11-08 — Resource nodes show Name, Stock and Pile (wave/node-living)

- Click a scouted Timber stand, Stone outcrop or Forage field on the board. In the side card, the stock line is now a small card with three rows.
- **Name** is the node and what it gives (for example "Timber stand · Wood").
- **Stock** shows how much is left out of the max. It says "full" when full, shows how fast it refills when it is being used, and turns red with "dry" when empty.
- **Pile** says "Untouched" if nobody has gathered there yet, otherwise how much is left. It also shows the same count as the board badge.
- A thin bar under the rows empties as the node is drained.
- The Gather here button works the same. No game numbers changed.

## 2026-11-08 — Living quill glyphs on Ledger of Crowns cards (bakeoff/gemini-ledger-living)

- **Living chronicler quills:** Under the Time and Entry rows on each Chronicle card in the Ledger of Crowns on the Crown tab, a subtle living quill and scribe rubrication label now marks the nature of the entry:
  - **Martial Records:** Crossed quill & blade with a pulsing crimson rubric for battle, war, and defeat.
  - **Triumphs & Peace:** Illuminated swan quill with a radiant gold drift for victories and truces.
  - **Royal Decrees:** Regal court quill with imperial sapphire ink for oaths, marshals, and mandates.
  - **Chronicle & Archives:** Traditional iron-gall goose quill dipping into a faceted stone inkpot.
- **Living quill pip accents:** The quill and inkpot pip at the head of each card now features a gently swaying feather and living wet ink droplet.
- **Clean reading & controls:** Soft corner watermarks stay tucked away in the bottom-right pocket of each card, keeping time stamps and chronicle text crisp. No game numbers changed.

## 2026-11-08 — Ledger of Crowns lines show Time and Entry (wave/ledger-living)

- On the Crown tab, each line in the **Ledger of Crowns** is now a small card with two rows.
- **Time** shows when it happened (the tick, like `t100`) and a small coloured tag saying what kind of entry it is (for example "crown", "war", or "save written").
- **Entry** shows what happened, same words as before.
- Nothing else changed: newest lines are still on top, and no game numbers changed.

## 2026-11-08 — Living vault seal glyphs on Kingdom vault cards (bakeoff/gemini-vault-living)

- **Living security seals:** Under the Name, Stock, and Safety rows on each vault card on the Kingdom tab, a subtle living seal now displays the protection status and vault craft of the store:
  - **Granary Cellar (Food):** Arched cellar door with iron padlock, seed rivets, and harvest fronds.
  - **Timber Storehouse (Wood):** Heavy mortised timber crossbrace with bronze deadbolt.
  - **Masonry Crypt (Stone):** Ashlar keystone arch with dual interlocking deadbolts.
  - **Royal Treasury (Gold):** Octagonal coin vault strongbox with radial dial rivets and solar star tumbler.
- **Safety-aware motion:** When all stores are below the vault floor, the seal glows a peaceful emerald green with a gentle drift; when stores sit exposed above the floor, a warning amber pulse marks the exposed amount; and when storage caps are reached, a rapid alert pulse signals the brim.
- **Clean reading & controls:** Soft corner watermarks stay tucked away in the bottom-right pocket of each card, keeping numbers and safety floors crisp. No game numbers changed.

## 2026-11-08 — Vault cards show Name, Stock, Safety (wave/vault-living)

- On the Kingdom tab, under the "Vault keeps" line, there are now four small cards, one each for Food, Wood, Stone and Gold.
- Each card shows the **Name** of the vault, your **Stock** (how much you have out of how much you can store; it turns red and says "full" when the store is full), and **Safety**: "All hidden" in green means a raid can take none of it, while "N exposed" in amber means that much sits above the vault floor and could be stolen.
- The old vault line is still there. No game numbers changed.

## 2026-11-08 — Living terrain glyphs on atlas province cards (bakeoff/gemini-atlas-living)

- **Living biome emblems:** Under the Name, Terrain, and Owner rows on each province card under the Kingdom Atlas, a subtle living terrain badge now reflects the biome and landmarks of the tile:
  - **Plains & Woods:** Swaying pasture blades, wildflower sparks, and woodland pine canopies with gentle drift motion.
  - **Hills & Wastes:** Highland knolls, granite quarry outcrops, and smoldering volcanic crags with steady pulse rhythms.
  - **Shores & Peaks:** Undulating tidal waves and glacial alpine summits with icy glimmers.
  - **Uncharted Fog:** Swirling mist clouds obscure unrevealed territories.
- **Clean reading & controls:** Soft corner watermarks stay tucked away in the bottom-right pocket of each card, keeping coordinates and province names crisp. No game numbers changed.

## 2026-11-08 — Atlas province cards show Name, Terrain, Owner (wave/atlas-living)

- Under the Kingdom Atlas on the World tab there is now a small card for the province you clicked: its **Name** (like "Timber stand" or "Your hold", with its map coordinates), its **Terrain**, and its **Owner**.
- Hover over another tile and a second dashed card shows that tile too. With nothing clicked, the card shows your home hold.
- Tiles still in fog say "Uncharted" and "Unknown". Dragging, clicking, and Recenter work as before. No game numbers changed.

## 2026-11-08 — Softer background glyphs keep card text crisp (bakeoff/gemini-readability-polish)

- **Softer corner watermarks:** The background commodity, tool, force, crest, seal, and study icons tucked into the bottom-right corners of cards are much softer and fainter now, ensuring numbers, labels, costs, and progress bars always stand out clearly in the foreground.
- **Calmer glow effects:** Bright glowing halos and pulses around living icons have been softened into gentle ambient accents that won't distract or wash out nearby text.
- **Atmospheric board polish:** Selection rings, keep lanterns, and drifting fog on the map are dialed back to soft whispers so province names, marching troops, and roads remain easy to track.
- **Controls & rules:** Buttons look and work identically to before. No game numbers changed.

## 2026-11-08 — Easier-to-read status cards (wave/readability-polish)

- The stacked status rows on decree, realm, pact, event, quest, study, and army cards have a bit more space between them. Each row also has a soft colored backing, so it's easier to tell where one row ends and the next begins.
- Small labels, sub-lines, and the captions next to the little living icons are brighter and slightly larger.
- Progress bars are a little thicker.
- Buttons look and work the same. No game numbers changed.

## 2026-11-08 — Living crest glyphs on realm and pact cards (bakeoff/gemini-diplo-living)

- **Living realm crest emblems:** Under the Realm, Stance, and Power rows on each realm card, a subtle living crest badge reflects the realm's heraldic posture:
  - **Hostile & War:** Iron keep and greatsword banners pulse with a martial alert glow (*Hostile banner · war match-up N vs N*).
  - **Truce:** Banners breathe with a quiet blue aura showing the remaining peace countdown (*Truce in force · Ns of peace remain*).
  - **Allies & Wary:** Verdant glows on warm allies (*Warm ally · opinion +N*) and steady sentry watch on guarded borders.
- **Living pact seals:** Faction cards display illuminated signets for holy orders, salt compacts, and artisan guilds, showing whether your crown leads or belongs to the pact (*Crown sovereign · leading N sworn members*).
- **Clean reading & controls:** Soft corner watermarks stay tucked away in the bottom-right pocket of each card, and all action buttons (Declare war, Gift, Scout, Join, Leave) work identically to before. No game numbers changed.

## 2026-11-08 — Diplomacy cards show Realm/Pact, Stance, Power (wave/diplo-living)

- Every realm card in the War tab Diplomacy grid and the World tab Known Crowns list now opens with three rows: **Realm** (crest and name), **Stance** (war, truce, friendly, wary, or hostile, plus their opinion of you), and **Power** (on the War tab, your power against theirs with a bar showing your share; on the World tab, their power once scouted).
- Faction cards show **Pact** (seal, name, kind), **Stance** (whether you are a member, can join, or are too cold to join), and **Power** (how many realms are sworn).
- All buttons (Declare war, Gift, Scout, Tribute, Trade, Join, Leave) work exactly as before. No game numbers changed.

## 2026-11-08 — Living decree seal glyphs on royal decree cards (bakeoff/gemini-decrees-living)

- **Living decree seal emblems:** Under the Decree, Time left, and Effect rows on each royal decree card, a subtle living seal emblem now mirrors the crown's mandate:
  - **Muster the Host:** Crossed arming blades and war coronet with a fiery martial gleam (*Host mustered · 10% cheaper training · Ns left*).
  - **Harvest Rite:** Crowned wheat ears and crescent sickle with a golden sunburst spark (*Rite in force · +3 production yield · Ns left*).
  - **Send Envoys:** Messenger courier wings and parchment treaty with a diplomatic star (*Envoys riding · +6 gift opinion · Ns left*).
- **Clean reading & controls:** Soft corner watermarks stay tucked away in the bottom-right pocket of each card, and the cost row plus **Issue** button work identically to before. No game numbers changed.

## 2026-11-08 — Royal decrees show Decree, Time left, Effect (wave/decrees-living)

- Each royal decree card on the Crown tab now opens with three rows: **Decree** (name, and whether it is in force, ready, or short of stores), **Time left** (a bar drains while the decree is sworn), and **Effect** (what it does).
- Cost and the **Issue** button work exactly as before. No game numbers changed.

## 2026-11-07 — Living research glyphs on Academy and Study cards (bakeoff/gemini-academy-living)

- **Living lectern & topic emblems:** The Academy lectern header and every study card now carry subtle living scholarly badges beneath their rows:
  - **Academy lectern:** Glows with a lit scholar's lamp while a study is underway, highlights the `-20%` Academy pace bonus once an Academy stands, and shines with a completion star once all 10 topics are codified.
  - **All 10 research topics:** Each study card displays its own craft or martial treatise emblem — grain & sickle (*Husbandry*), oak bough (*Forestry*), ashlar & dividers (*Masonry*), route wheel (*Logistics*), astrolabe (*Surveying*), recurve bow (*Fieldcraft*), marshal banner (*Drill*), ward shield (*Screening*), horseshoe (*Horse lore*), and torsion engine (*Siege craft*).
- **Clean reading & controls:** Soft corner watermarks stay tucked away from card text, and the **Study** and **Cancel** buttons work identically to before. No game numbers changed.

## 2026-11-07 — Academy studies show Name, Progress, Bonus (wave/academy-living)

- Each study in the Academy / lectern is now its own card with three rows: **Name**, **Progress**, **Bonus**.
- Locked studies say what is missing (hall or Keep level) in red under the name.
- A study underway shows seconds left and a filling bar, with **Cancel** right beside it.
- Known studies show their bonus as active.
- The **Study** buttons are the same buttons as before. No game numbers changed.

## 2026-11-07 — Living omen and scroll glyphs on Event and Quest cards (bakeoff/gemini-events-living)

- **Living event omens:** Under the Name, Progress, and Reward rows on each world event card, a subtle living omen emblem now echoes the portent:
  - **Comet omens:** A streaking star and drifting embers glow softly on tributes and celestial signs (*Comet omen · blazing sky*).
  - **Raven omens:** A perched raven's eye pulses on levies and turns crimson on food spoilage (*Raven portent · stores blighted*).
  - **Harvest omens:** A tied wheat sheaf sways gently on harvest and timber windfalls (*Harvest omen · golden sheaf*, *Timber omen · windfall*).
- **Living quest scrolls:** Quest cards now show an unfurled mandate scroll and feather quill while in progress (*Mandate scroll · unsealed*), pulse with a lit royal wax seal when ready to claim (*Royal scroll · seal lit*), and roll shut once claimed (*Archived scroll · sealed*).
- **Clean reading & controls:** Soft corner watermarks stay tucked away from card text, and event choice buttons plus the **Claim** button work identically to before. No game numbers changed.

## 2026-11-07 — Living warbands, cloaks, carts, and tents on War Room force cards (bakeoff/gemini-war-living)

- **Living force glyphs:** Under the ledger and Power/Risk rows on each War Room force card, a subtle living emblem now matches the party in the field:
  - **Incoming warbands:** A horned iron helm and morningstar pulse faster when danger is high (*Warband march · high risk*) and drift as the column advances.
  - **Scouts:** A hooded stealth cloak and spyglass drift softly while an outrider ranges (*Cloak outrider · ranging*).
  - **Gather parties:** A supply cart shows stacked grain sacks and crates on laden return hauls (*Cart laden · hauling*) or an open bed on empty outbound runs (*Cart empty · outbound*).
  - **Garrisons:** A ridgepole pavilion tent and camp lantern glow steadily on watch (*Pavilion tent · standing watch*) and pulse if threatened (*Tent under threat*).
- **Clean reading & controls:** Corner watermarks stay tucked softly in the bottom-right corner away from card numbers, and the **Recall** and **Sally** buttons work identically to before. No game numbers changed.

## 2026-11-07 — Events and Quests cards show Name, Progress, Reward (wave/events-living)

- Each event card and quest card now lists three rows top to bottom: **Name**, **Progress**, **Reward**.
- Events show "Resolved" and the tick they fired; the Reward row shows what you got (red when food spoiled).
- Quests show 0/1 or 1/1 and their gold. The **Claim** button is the same button, now in the Reward row.
- No game numbers changed.

## 2026-11-07 — War Room force cards read like a ledger (wave/war-living)

- Each force card in the War Room (Scouts, Gathers, Garrisons, Incoming) now lists four rows top to bottom: **Name**, **Destination**, **ETA**, **Action**.
- The **Recall** and **Sally** buttons are the same buttons, now in the Action row. If a card has nothing to do, it says "None".
- Power and Risk rows are still underneath. The ETA bar fills as a party travels; the ETA edge pulses while a force is on the road.
- No game numbers changed.

## 2026-11-07 — Living walker and resting glyphs on People cards (bakeoff/gemini-people-living)

- **Living walkers & idle poses:** Under the Job, Post, and Idle rows on each People card in the Kingdom tab, a subtle living glyph now reflects how those hands spend their day:
  - **Posted workers:** Striding walkers carry their trade tool with a soft footpath glow — Farmers (*Furrows · striding*), Woodcutters (*Timber · striding*), Miners (*Delving · striding*), Merchants (*Stalls · striding*), Guards (*Walls · patrolling*), and Scholars (*Sanctum · studying*).
  - **Idle hands:** A resting villager sits on a timber bench beside a warm ember, pulsing gently in amber when open posts are waiting (*Resting · posts open*) or breathing calmly before a staffed hall is built (*Resting · no hall yet*).
- **Clean reading & controls:** Corner watermarks stay soft and out of the way of text, and the **Post at…** picker and **Idle** button work identically to before. No game numbers changed.

## 2026-11-07 — People cards show a status stack (wave/people-living)

- Open the Kingdom tab and look at People. Each card now has three short rows: Job, Post and Idle.
- Job shows the trade and how many hands work it. The Idle card says they have no trade yet.
- Post shows where those hands walk to work. On the Idle card it says how many posts you can send them to.
- Idle turns orange when someone is waiting for work, so you can spot spare hands from any card. It turns green when every hand is posted.
- The "Post at…" picker and the Idle button work the same as before. No numbers in the game have changed.

## 2026-11-07 — Living hold glyphs on the joined hold panel (bakeoff/gemini-hold-living)

- **Living hold emblems:** When you join a shared hold on the Cloud tab, subtle living badges now sit beneath the status rows alongside quiet corner watermarks on the hold cards:
  - **Works:** Pulses while militia are drilling (*Drilling +N*) and glows gently while buildings or militia stand (*Yards active*).
  - **Stores:** Glows softly as food, wood, stone, and gold vaults fill (*N/4 stocked*).
  - **Stamps:** Warms with a wax signet glow once friends stamp the hold (*N stamped*).
  - **Key:** Pulses in amber when a new one-time key needs copying (*Copy key*), settles to gold once copied (*Key copied*), and never repeats the secret key.
- **Clean reading & controls:** Watermarks stay tucked into a soft bottom-right corner away from text and buttons, and **Train**, **Build**, **Stamp**, **Copy key**, and **Leave** work identically to before. No game numbers changed.

## 2026-11-07 — Hold panel shows a status stack (wave/hold-living)

- Join a shared hold on the Cloud tab. Under the Realm and Tick card you now see five short rows: Works, Stores, Stamps, Key and Leave.
- Works lists your militia, farms, cottages and lumber camps, and says how many militia are training.
- Stores lists food, wood, stone and gold in whole numbers.
- Stamps shows how many stamps there are and who stamped last.
- Key reminds you to copy a new key (it is shown only once) and turns gold once you copy it. It never shows the key a second time.
- Leave says your solo crown is untouched, and turns orange while the leave confirmation is open.
- All the buttons work the same as before. No numbers in the game have changed.

## 2026-11-07 — Living terrain and camp/resource glyphs on the board (bakeoff/gemini-board-living)

- **Living terrain:** Scouted tiles on the isometric board now show gentle, readable ambient motion:
  - **Peaks:** Subtle snowcap ridge shimmer and drifting high-altitude mist.
  - **Woods:** Softly swaying canopy boughs and drifting forest motes.
  - **Shores:** Gentle coastal surf ripples and water glints.
- **Living camps & resource piles:** Camps and outposts show a quiet watchfire pulse and rising smoke wisp, while stocked woodcut, field, and quarry piles softly gleam until harvested dry.
- **Clean map & controls:** Unexplored fog hides distant tiles as before, and clicking, hovering, zooming, and panning the map work identically. No game rules or numbers changed.

## 2026-11-07 — Province card shows a status stack (wave/board-living)

- Click a province on the map. The card now starts with five short rows: Terrain, Owner, Stock, Outpost and Garrison.
- Stock shows how much is left on a gather tile with a small bar, and says "dry" when it is empty.
- Outpost tells you if the tile is your hold, your flag, a rival's flag or hold, or a hostile camp.
- Garrison shows how many men are posted and their power.
- Tiles you have not scouted say Unknown or Unseen.
- The map, clicking and buttons work the same as before. No numbers in the game have changed.

## 2026-11-07 — Living hall glyphs on Standing works cards (bakeoff/gemini-works-living)

- **Living hall emblems:** Each Standing works card on the Kingdom tab now carries a subtle, living architectural glyph matching its kind of hall:
  - **Farms, Granaries & Cottages:** Timbered hall gables and warm hearth flames (*Hearth lit* / *Hearth warm*).
  - **Lumber Camps, Sawmills, Quarries & Masons:** Keystone arches and mill wheels (*Yards busy*).
  - **Gold Mines, Markets & Mints:** Guildhall pediments and balance scales (*Coffers brisk*).
  - **Barracks, Towers, Walls, Gates & Keeps:** Crenellated stone parapets and watch beacons (*Beacon lit* / *Ward standing*).
  - **Academies, Chapels & Infirmaries:** Vaulted lancet arches and scholar stars (*Sanctum lit* / *Sanctum calm*).
- **At-a-glance state:** Crewed and bonus-lifted halls glow and pulse gently; empty workyards rest in soft amber (*Hall uncrewed*); siege-damaged buildings pulse in red (*Siege scarred*) until repaired.
- **Clean reading & controls:** Watermarks stay tucked into a quiet corner pocket away from numbers and tags, and **Demolish** / **Repair** work identically to before.

## 2026-11-07 — Standing works show level, staffed and bonuses (wave/works-living)

- In Standing works on the Kingdom tab, each building card now has three short rows: Level, Staffed and Bonuses.
- Level shows the building's level and how high it can go right now (for example "lv 1 / 2"), with a small bar.
- Staffed shows how much your workers lift it ("+20%"), or "Empty" if nobody works there. Buildings that never need workers say "No crew".
- Bonuses shows small tags for cluster, pair and keep lifts, or "none".
- Scarred buildings say so in red until you repair them.
- The Demolish and Repair buttons work the same as before. No numbers in the game have changed.

## 2026-11-07 — Living goods glyphs on Market stall cards (bakeoff/gemini-market-living)

- **Living stall signs:** Each Market stall card on the Kingdom tab now carries a subtle, living commodity emblem matching the goods it pays out:
  - **Grain stalls (food):** Tied wheat sheaves with a warm harvest glint (*Grain lot*).
  - **Timber stalls (wood):** Stacked seasoned cordwood logs with an oak gleam (*Timber lot*).
  - **Stone stalls (stone):** Dressed quarry ashlar blocks with a mason spark (*Ashlar lot*).
  - **Gold stalls (gold):** Stamped crown coinage with a bullion star glint (*Bullion lot*).
- **At-a-glance status:** Open stalls gently glow and drift; stalls down to a single batch pulse warmly (*Last lot*); short stalls rest in soft amber (*Stores short*); shuttered stalls stay still until you build a Market.
- **Clean reading & controls:** Watermarks stay tucked softly in the bottom-right corner away from numbers and prices, and the **Trade** button works identically to before.

## 2026-11-07 — Market stalls show give, get and stock (wave/market-living)

- In the Market on the Kingdom tab, each stall card now has three short rows: Give, Get and Stock.
- Give shows the price and how much of it you hold, with a small bar. It turns red when you are short.
- Get shows what you receive and how much of it you already have.
- Stock tells you how many times you can make this trade right now (for example "x7 in hand"), or "Short of stores", or "Build a Market".
- The Trade button works the same as before. Trade rates have not changed.

## 2026-11-07 — Softer unit card glyphs for clear reading (bakeoff/gemini-army-glyph-contrast)

- **Clearer Army unit cards:** The living martial watermark on each Army unit card is now much softer and tucked neatly into the bottom-right corner, so unit names, power numbers, training costs, and readiness notes stay crisp and effortless to read.
- **Unchanged controls:** Clicking any unit card to train levies works exactly the same as before.

## 2026-11-07 — Living unit glyphs under Army unit cards (bakeoff/gemini-army-living)

- **Living unit heraldry:** Army unit cards now feature subtle, living martial glyphs resting under each unit card:
  - **Infantry**: Crossed spears and shield bosses that breathe quietly on the front line.
  - **Archers & Rangers**: Recurve bows and fletched arrows with gentle target focus.
  - **Cavalry & Outriders**: Warhorse horseshoes and charging stars that surge with training momentum.
  - **Banners & Champions**: Billowing rallying pennants and solar crowns.
- **State awareness:** Units actively drilling in the barracks pulse with warm gold training sparks, ready levies breathe with confident emerald auras, and locked units rest quietly in slate silhouettes.
- **Readability & clicks:** All numbers, costs, and readiness notes stay crisp and easy to read. Clicking any card to train levies remains instantaneous and unobstructed.

## 2026-11-07 — Unit cards show power, cost and readiness (wave/army-living)

- On the Army tab, each unit card now has three short rows: Power, Cost and Ready.
- Power has a small bar so you can compare units at a glance, plus how many you have at home and away.
- Cost shows the price per unit (before discounts), your batch size and how long the drill takes.
- Ready tells you why you can or cannot train: Ready to drill, Short of stores (red), Queue full, Drilling N (with a moving progress bar), or what research unlocks it.
- Click a card to train, same as before. Costs and timings have not changed.

## 2026-11-07 — Living war glyphs under War Room status cards (bakeoff/gemini-war-living)

- **Living martial heraldry:** War Room force cards now come alive with subtle, animated war glyphs resting under each status card:
  - **Hostile cards**: Dual crossed blades with a glowing clash spark and warning pulse that beats faster when danger looms.
  - **Scout cards**: Outrider compass rose with horizon beacon rays gently drifting as the vanguard rides ahead.
  - **Gather cards**: Golden harvest sheaf and supply wheel that shimmers with prosperity when laden with resources.
  - **Garrison cards**: Fortified castle bulwark shield and stone battlements that watch steadfastly over your holdings.
- **Readability & control:** The glyphs are delicate, subtle watermarks and badges designed to keep power numbers, countdowns, and risk notes completely legible. All buttons (Recall, Sally) remain instant and easy to click.

## 2026-11-07 — Force cards show power, ETA and risk (wave/war-living)

- On the War tab, each scout, gather party, garrison and incoming host card now has three short rows: Power, ETA and Risk.
- Power has a small bar so you can compare forces at a glance. Gather parties also show how far along their trip is.
- Risk tells you what to watch: a host that outmatches your defence reads High in red, a garrison with a column coming reads Column inbound, a scout you can no longer recall reads Committed.
- Without a watchtower warning, enemy power shows "?" and risk shows Unknown.
- Recall and Sally buttons work the same as before. The fight itself still rolls.

## 2026-11-06 — Living board animations under the status overlay (bakeoff/gemini-board-living)

- **Living isometric board:** The tabletop board now features ambient living animations that breathe life into the terrain, holds, and fog beneath the status chips.
- **Dynamic visual life:**
  - Selecting any province summons a pulsing biome-tinted terrain contour and expanding resonance ring that illuminates the land.
  - Player and rival keeps radiate warm hearth light and beacon beams into the surrounding territory.
  - Soft, ethereal mist clouds gently drift across unexplored fog regions of the board.
  - A subtle luminous tether anchors the selected tile to the status chips resting at the canvas rim.
- **Accessibility:** Reduced-motion preferences calm all terrain pulses, beacon shimmers, and drifting mist into dignified static accents.

## 2026-11-06 — Status chips on the board (wave/board-status)

- Pick a province while zoomed out to the board. A short stack of chips appears at the edge of the map, level with that tile.
- The chips show who owns it, how much stock is left (wood, food or stone tiles), who is garrisoned there, and the next column due to arrive with a countdown.
- Unscouted tiles show "Unknown" and "Unseen" instead of guessing.
- The chips do not block clicks. Zoom back in to the hold and they hide.

## 2026-11-06 — Living research pace glyph next to research pace line (bakeoff/gemini-research-pace)

- **Living scholar astrolabe:** When viewing the research pace line on the Kingdom tab, an expressive celestial astrolabe rests beside the speed and study status.
- **Dynamic visual state:**
  - When the Academy accelerates research, an illuminated golden armillary sphere with an inclined cyan knowledge ring and warm breathing aura marks the line.
  - When researching at standard speed, a calm brass and pewter astrolabe keeps steady watch.
  - While a study is underway on the lectern, a radiant star beacon illuminates the central study hub.
  - Once every unit study is completed, a golden laurel triumph compass crowns the pace line.
- **Accessibility:** Reduced-motion system preferences automatically quiet all celestial orbits and pulses into dignified static emblems.

## 2026-11-06 — Living market pace glyph next to market pace line (bakeoff/gemini-market-pace)

- **Living trade canopy:** When viewing the market pace line on the Kingdom tab, an expressive market glyph rests beside the text.
- **Dynamic visual state:**
  - When gold can afford your next market level or expansion, a bright striped awning opens with glowing trade scales and an ambient amber pulse.
  - When commerce is active but funds are accumulating, balanced merchant scales remain poised and steady.
  - When the market is closed or unbuilt, a locked wooden shutter marks the stall.
- **Accessibility:** Reduced-motion system preferences automatically calm all gentle floats and breathing effects into steady, dignified emblems.

## 2026-11-06 — Market pace on the Kingdom tab (wave/market-pace)

- **Market line.** The Kingdom tab now shows one line under the next-trade hint, for example "Market pace · 3 of 9 trades open · next change in 8s: another Market finishes".
- **Rate.** Trade prices are fixed. The line counts how many trades you can afford right now. Without a Market it says "market closed".
- **Next change.** Names the next Market being built. The first one opens trading. With nothing queued it says "no change queued".
- **Read only.** Market rules are the same.

## 2026-11-06 — Living wall pace glyph next to the wall pace line (bakeoff/gemini-wall-pace)

- **Living wall glyph.** A miniature living fortification glyph now sits right beside the Kingdom tab's wall pace line:
  - **Rising wall:** a fortified golden stone rampart with crenellations (or an arched gatehouse with iron portcullis when a gate is building), a twinkling apex diamond star, and a breathing amber aura whenever a defensive upgrade is underway.
  - **Steady wall:** a quiet slate stone curtain wall with steady merlons when no wall construction is queued.
- **Subtle and aligned.** The glyph aligns cleanly with the text row without shifting surrounding lines or cluttering the layout.
- **Never blocks clicks.** The glyph is strictly decorative (`pointer-events: none`) and respects reduced-motion preferences.
- **Play is unchanged.** Visual enhancement only; wall hit points, construction durations, gate defense mechanics, and building rules are untouched.

## 2026-11-06 — Wall pace on the Kingdom tab (wave/wall-pace)

- **Wall line.** The Kingdom tab now shows one line under the vision line, for example "Wall pace · wall HP 48 · next change in 9s: a wall section finishes".
- **Next change.** Names the next wall section or gate being built that will change your wall HP. With nothing queued it says "no change queued".
- **Read only.** Wall rules are the same.

## 2026-11-06 — Living vision pace glyph next to the vision pace line (bakeoff/gemini-vision-pace)

- **Living vision glyph.** A miniature living scout aperture glyph now sits right beside the Kingdom tab's vision pace line:
  - **Rising vision:** a radiant sky-blue horizon eye with a glowing pupil iris, charge detail for the incoming expansion (watchtower battlement crown, surveying meridian cross, or keep coronet), a twinkling apex beacon star, and a breathing cyan aura whenever a vision upgrade is underway.
  - **Steady vision:** a quiet slate horizon eye with a steady iris and alignment pips when no vision expansion is queued.
- **Subtle and aligned.** The glyph aligns cleanly with the text row without shifting surrounding lines or cluttering the layout.
- **Never blocks clicks.** The glyph is strictly decorative (`pointer-events: none`) and respects reduced-motion preferences.
- **Play is unchanged.** Visual enhancement only; vision ranges, fog-clearing distances, building queues, and study durations are untouched.

## 2026-11-06 — Vision pace on the Kingdom tab (wave/vision-pace)

- **Vision line.** The Kingdom tab now shows one line under the academy line, for example "Vision pace · range 3 · next change in 12s: a watchtower finishes".
- **Next change.** Names the next thing that will widen how far your hold sees: a watchtower being built, the Surveying study, or (for Peak culture) your first keep. With nothing queued it says "no change queued".
- **Read only.** Vision rules are the same.

## 2026-11-05 — Living upkeep pace glyph next to the upkeep pace line (bakeoff/gemini-upkeep-pace)

- **Living upkeep glyph.** A miniature living sustenance grain glyph now sits right beside the Army tab's upkeep pace line:
  - **Rising upkeep:** a radiant golden harvest sheaf with gilded ears, tied ribbon (martial amber for barracks levies, soothing emerald for infirmary wounded), a twinkling apex harvest diamond star, and a breathing amber-gold aura whenever new mouths are queued.
  - **Steady upkeep:** a quiet slate granary sickle and steady grain ear with a cool bronze handle when no change is queued.
- **Subtle and aligned.** The glyph aligns cleanly with the text row without shifting surrounding lines or cluttering the layout.
- **Never blocks clicks.** The glyph is strictly decorative (`pointer-events: none`) and respects reduced-motion preferences.
- **Play is unchanged.** Visual enhancement only; food consumption rates, army mouth counts, training queues, and healing schedules are untouched.

## 2026-11-05 — Upkeep pace on the Army tab (wave/upkeep-pace)

- **Upkeep line.** The Army tab now shows one line under the training line, for example "Upkeep · 0.40 food/tick (4.0/s, 20 mouths) · next change in 12s: +10 militia from the barracks".
- **Next change.** Names the next troops that will join and add to what the army eats: a finished levy from the barracks, or a healed soldier from the infirmary. With nothing queued it says "no change queued".
- **Read only.** Food costs and rules are the same.

## 2026-11-05 — Living training pace glyph next to the training pace line (bakeoff/gemini-training-pace)

- **Living training glyph.** A miniature living martial blade glyph now sits right beside the Army tab's training pace line:
  - **Fast training:** crossed steel drill blades with golden crossguards, speed ticks, an apex clash star, and a breathing emerald-gold martial aura.
  - **Base rate:** quiet slate drill ring with crossed practice foils and bronze pommels.
  - **All units unlocked:** master martial laurel wreath with gilded victory blades and a triumphant emerald star.
- **Subtle and aligned.** The glyph aligns cleanly with the text row without shifting surrounding lines or cluttering the layout.
- **Never blocks clicks.** The glyph is strictly decorative (`pointer-events: none`) and respects reduced-motion preferences.
- **Play is unchanged.** Visual enhancement only; drill durations, barracks speed bonuses, and recruitment rules are untouched.

## 2026-11-05 — Training pace on the Army tab (wave/training-pace)

- **Training line.** The Army tab now shows one line above the unit cards, for example "Training · 10 militia in 15s (base rate) · next unit Banner · Study Drill on Crown (Barracks or Academy)".
- **Training rate.** With Barracks (or a bigger keep) the time drops and the base time is shown next to it.
- **Next unit.** Names the next unit you cannot train yet and the study that opens it. When every unit is open, it says so.
- **Read only.** Train from the unit cards as before. Times and rules are the same.

## 2026-11-04 — Living academy pace glyph next to the academy pace line (bakeoff/gemini-academy-pace)

- **Living academy glyph.** A miniature living academy colonnade now sits right beside the Kingdom tab's academy pace line:
  - **Academy active:** a radiant amethyst colonnade and classical pediment with an illuminated sanctuary arch, wisdom spire, twinkling apex beacon star, and breathing lavender-violet aura.
  - **No Academy built:** a quiet slate foundation and unbuilt framework waiting for an Academy to be raised.
  - **All academy studies known:** a master scholastic laurel wreath with a triumphant amethyst star.
- **Subtle and aligned.** The glyph aligns cleanly with the text row without shifting surrounding lines or cluttering the layout.
- **Never blocks clicks.** The glyph is strictly decorative (`pointer-events: none`) and respects reduced-motion preferences.
- **Play is unchanged.** Visual enhancement only; study times, academy bonuses, and research requirements are untouched.

## 2026-11-04 — Academy pace on the Kingdom tab (wave/academy-pace)

- **Academy line.** The Kingdom tab now shows one line about your Academy, for example "Academy · no Academy, base rate · next academy study Husbandry (18s)".
- **Academy rate.** With a finished Academy the line says "new studies 20% shorter" and the time shown is the shorter Academy time.
- **Next academy study.** Names the next study an Academy can open that you do not know yet. If it needs a bigger keep, the line says so (for example "needs Keep II"). When you know them all, it says so.
- **Read only.** Start studies from the lectern as before. Times and rules are the same.

## 2026-11-04 — Living research pace glyph next to the research pace line (bakeoff/gemini-research-pace)

- **Living scholar glyph.** A miniature living astrolabe now sits right beside the Kingdom tab's research pace line:
  - **Academy pace:** a radiant celestial armillary sphere with cyan knowledge rings, gold speed ticks, a breathing amber aura, and a twinkling center scholar star.
  - **Base pace:** a calm, dignified brass-and-pewter astrolabe reflecting steady study without an Academy.
  - **Active study:** a bright beacon star glowing at the heart of the astrolabe whenever your lectern is actively researching.
  - **All units unlocked:** a laurel wreath and triumphant 8-point compass star when every unit study is complete.
- **Subtle and aligned.** The glyph aligns cleanly with the text row without shifting surrounding lines or cluttering the layout.
- **Never blocks clicks.** The glyph is strictly decorative (`pointer-events: none`) and respects reduced-motion preferences.
- **Play is unchanged.** Visual enhancement only; study times, academy bonuses, and research requirements are untouched.

## 2026-11-04 — Research pace on the Kingdom tab (wave/research-pace)

- **Research pace.** The Kingdom tab now shows one line with your research speed, for example "Research pace · base pace · lectern idle · next unlock Fieldcraft → Ranger (18s)".
- **Academy pace.** With a finished Academy the line says "Academy pace" and the times shown are the shorter Academy times.
- **Next unlock.** Names the next study that opens new units and which units. When every unit is open, it says so.
- **Read only.** Start studies from the lectern as before. Times and rules are the same.

## 2026-11-04 — Living market glyph on the market hint line (bakeoff/gemini-market-hint)

- **Living trade glyph.** A miniature living merchant glyph now sits right beside the Kingdom tab's market hint line:
  - **Ready to Trade:** a lively merchant stall with a vibrant striped canopy, swaying golden balance scales with commodity trade pans, a gentle breathing prosperity aura, and a twinkling coin glint.
  - **Awaiting stores:** a quiet terracotta stall with steady brass scales patiently waiting for grain or ore to arrive.
  - **Market needed:** a shuttered timber stall with a small padlock indicating a Market must be built first.
- **Subtle and aligned.** The glyph aligns cleanly with the text row without shifting surrounding lines or cluttering the layout.
- **Never blocks clicks.** The glyph is strictly decorative (`pointer-events: none`) and respects reduced-motion preferences.
- **Play is unchanged.** Visual enhancement only; trade ratios, market offers, and resource exchange rules are untouched.

## 2026-11-04 — Market hint on the Kingdom tab (wave/market-hint)

- **Next trade.** The Kingdom tab now shows one line with the next Market trade you can make and what it costs, for example "Next trade · 8 gold → 25 food · costs 8 gold".
- **Short on stores.** If you cannot pay for any trade yet, the line says "not enough in stores". With no Market built, it tells you to build one.
- **Read only.** Trade with the Market cards further down the tab as before. Prices and rules are the same.

## 2026-11-04 — Living decree seal on the decree hint line (bakeoff/gemini-decree-hint)

- **Living royal seal.** A miniature living heraldic wax seal now rests beside the Kingdom tab's decree hint line:
  - **Ready to Swear:** a glowing molten wax seal with warm golden ribbon tails, shining breathing aura, tailored decree signet (swords for Muster, wheat for Harvest Rite, treaty scroll for Envoys), and a twinkling wax glint.
  - **Saving stores:** a deep carmine stamped wax seal quietly waiting until your granary or treasury has enough resources.
  - **All decrees sworn:** an imperial crown seal celebrating full realm enactment.
- **Subtle and aligned.** The seal fits neatly into the text row without shifting surrounding lines or cluttering the interface.
- **Never blocks clicks.** The seal is strictly decorative (`pointer-events: none`) and respects reduced-motion preferences.
- **Play is unchanged.** Visual enhancement only; decree costs, durations, and effects are untouched.

## 2026-11-04 — Decree hint on the Kingdom tab (wave/decree-hint)

- **Next decree.** The Kingdom tab now shows one line with the next decree you can swear and what it costs, for example "Next decree · Muster the Host · 40 gold".
- **Short on stores.** If you cannot pay for any open decree yet, the line says "not enough in stores".
- **Read only.** Swear decrees on the Crown tab as before. Costs and rules are the same.

## 2026-11-04 — Living age glyph on the age line (bakeoff/gemini-age)

- **Living age glyph.** A miniature living heraldic sunburst glyph now marks your realm's epoch right beside the Kingdom tab's age line:
  - **Ready to Ascend:** a blazing golden sunrise rising over the mountain horizon, illuminated with a breathing golden aura, dynamic radiant sunbeams, and a twinkling apex dawn star.
  - **Gathering resources:** a calm morning dawn with warm amber rising sun disc, reflecting steady progress toward the next Dawn.
  - **Shared hold:** an enduring stone monolith with celestial sapphire disc and silver epoch star, reflecting the collective era without ascension.
- **Subtle and aligned.** The glyph sits comfortably in line with the text without vertical jumping or clutter.
- **Never blocks clicks.** The glyph is strictly decorative (`pointer-events: none`) and respects reduced-motion preferences.
- **Play is unchanged.** Visual enhancement only; ascension thresholds, prestige bonuses, and Second Dawn mechanics are untouched.

## 2026-11-04 — Age line on the Kingdom tab (wave/age-line)

- **Your age at a glance.** The Kingdom tab now shows one line with your current age and what the next one needs, for example "Age · Dawn 0 · next age at 30K total resources."
- **Ready hint.** When you have enough, the line says so. You still ascend from the Second Dawn card on the Crown tab.
- **Nothing changed in the rules.** The line only shows numbers the game already had.

## 2026-11-04 — Culture line on the Kingdom tab (wave/culture-picker)

- **Your culture at a glance.** The Kingdom tab now shows one line with your current culture, for example "Culture · Crown Marches · next Cedar Kin".
- **One-click switch.** The button on that line switches you to the next culture in the list. Click again to keep stepping through.
- **Same as before.** It is the same switch as the full picker on the Crown tab. New Game still keeps your pick on this browser. Culture rules are unchanged.

## 2026-11-04 — Living research glyph (bakeoff/gemini-research-hint)

- **Living research codex.** A miniature living heraldic codex glyph now rests beside the Kingdom tab's research hint line, illustrating your realm's next academic endeavor:
  - **Ready to study:** an illuminated open vellum manuscript on a carved scholar's lectern, shining with a gentle golden breathing aura and twinkling apex star.
  - **Prerequisites needed:** an antique study codex waiting in quiet study until your Keep or guild halls are ready.
  - **All studies mastered:** a golden laurel wreath arc crowned with a master codex celebrating total realm knowledge.
- **Subtle and readable.** The glyph aligns cleanly with the text line without causing vertical jumps, keeping costs and requirements completely clear.
- **Never blocks clicks.** The glyph is strictly decorative (`pointer-events: none`) and respects reduced-motion preferences.
- **Play is unchanged.** Visual enhancement only; study costs, durations, and research mechanics are untouched.

## 2026-11-04 — Research hint on the Kingdom tab (wave/research-hint)

- **What to study next.** The Kingdom tab now shows one line with your next study and what it costs, for example "Next study · Husbandry · 20 food, 12 wood".
- **What is missing.** If you cannot start it yet, the line says what you still need, like a farm or Keep 2.
- **Read only.** Start studies from the lectern as before. Costs and rules are the same.

## 2026-11-04 — Living action sound glyph and acoustic pulse (bakeoff/gemini-sound)

- **See the sound.** When you place a building, train troops, or trade, a living acoustic sound glyph now appears right beside the confirmation text, pulsing with radiating sound waves:
  - **Built:** a glowing forge chime emitter sending warm golden resonance waves into the air.
  - **Trained:** a heraldic clarion war-horn sounding with sharp ruby and steel acoustic wavefronts.
  - **Traded:** a coin chime bell ringing with sapphire and gold harmonic waves.
- **Acoustic ripple.** A soft colored sound pulse ring ripples outward as the chime plays, visually echoing the audio stinger.
- **Never blocks clicks.** The sound glyph and acoustic pulse are strictly visual overlays and never block clicks.
- **Play is unchanged.** Visual audio feedback only; costs and rules remain the same.

## 2026-11-04 — Action confirmation sound (wave/action-sound)

- **Hear when it worked.** Placing a building, queuing troops, or making a trade now plays a short chime along with the **Built / Trained / Traded** badge.
- **Only on success.** A refused action stays silent.
- **Play is unchanged.** Sound only. Costs and rules are the same.

## 2026-11-04 — Living action confirmation flash and spark treatment (bakeoff/gemini-flash)

- **Living action spark.** When you build, train, or trade, your confirmation badge now sparkles with an authentic living starburst tailored to the action:
  - **Built:** a glowing golden forge diamond with radiating ember sparks.
  - **Trained:** a sharp martial blade glint with crossed steel clash rays.
  - **Traded:** a radiant 8-point gold coin spark with sapphire shimmer.
- **Atmospheric glow.** A subtle colored halo pulses softly behind the badge and a delicate light sweep glides across the pill, giving clear and satisfying visual feedback without distracting from the game.
- **Never blocks clicks.** The badge and all its sparks are purely decorative overlays and will never block or intercept your clicks.
- **Play is unchanged.** Visual feedback only; building placement, recruitment, and trading mechanics are untouched.

## 2026-11-04 — Action confirmation flash (wave/action-flash)

- **See when it worked.** When you place a building, queue troops, or make a trade, a small badge pops up near the top of the screen: **Built**, **Trained**, or **Traded**. It fades away in under a second.
- **Only on success.** If you cannot afford it or the plot is taken, no badge appears — read the status line as before.
- **Never in the way.** The badge does not block clicks.
- **Play is unchanged.** Look only. Costs and rules are the same.

## 2026-11-04 — Living culture emblems on balance notes (bakeoff/gemini-balance)

- **Living culture emblems at a glance.** The Kingdom tab's **Balance notes** panel now displays each culture's miniature living heraldic emblem alongside its name.
- **Your active culture stands out.** Your current realm culture is subtly highlighted with an illuminated crest featuring a warm golden aura and gleaming apex star.
- **Clean and readable.** The miniature crests fit neatly inside the table rows without shifting the text, crowding numbers, or catching mouse clicks.
- **Play is unchanged.** Visual enhancement only; unit costs, stats, and culture mechanics remain identical.

## 2026-11-04 — Balance notes on the Kingdom tab (wave/balance-notes)

- **Compare cultures at a glance.** The Kingdom tab has a new **Balance notes** box (tap to open). It lists every culture, its one difference, its own unit, and what that unit costs.
- **Costs are base costs.** Barracks, research, doctrine, decrees, stables and archery ranges can make training cheaper than the number shown.
- **Play is unchanged.** It only shows numbers the game already uses.

## 2026-11-03 — Living hover treatment on the diamond board (bakeoff/gemini-hover)

- **Subtle living hover breath.** Moving your pointer over any province on the diamond board now illuminates the tile with a soft, silver-pearl living breathing perimeter and faint translucent ground wash, giving immediate tactile focus under your cursor.
- **No more fighting the selected province.** Previously, hovering any tile drew a duplicate gold selection ring that competed with your selected province. Now, unselected tiles show the distinct silver-pearl hover breath, while hovering your currently selected province gently highlights its gold rim with a warm glint.
- **Ethereal fog hover.** Unscouted provinces shrouded in fog respond with an ethereal mist outline that respects the frontier's mystery without giving away hidden features.
- **Clear view of what matters.** The living hover rim sits right on the terrain, drawing beneath keeps, armies, node stock piles, outpost flags, and the top hover card so your realm remains crisp and readable.
- **Play is unchanged.** Visual treatment only; all game rules and mechanics are untouched.

## 2026-11-03 — Clearer province hover tooltip on the diamond board (wave/board-hover)

- **Hover a tile to read it.** On the board, pointing at a province now shows a small card above it with three lines: **Stock** (how much wood, stone or grain is left), **Owner** (you, nobody, or the rival's name) and **Status** (for example Clash, Incoming, Marching, Home, Garrison, Gathering, Rival held, Dry or Open).
- **The edge colour is the status.** Red for a clash, orange for incoming, green for open, and so on.
- **Nothing covers it.** Rain, snow, fog, roads, marching columns, keeps, unit labels, effects and the selected-tile ring all draw under the card. Tiles at the top edge show the card below instead.
- **Fog stays fog.** Tiles you have not scouted show only "Unscouted".
- **Play is unchanged.** Only the look changed. The game rules are the same.

## 2026-11-03 — Living culture crests on the culture picker (bakeoff/gemini-culture)

- **Living heraldic crests.** Every culture in the Crown tab picker now features its own miniature heraldic crest:
  - Crown Marches: royal coronet and cruciform steel sword.
  - Cedar Kin: sacred evergreen pine and antler glint.
  - Sand Banner: blazing desert sun and crescent.
  - Wind Host: recurve steppe bow and crimson horsehair plume.
  - Tide Clans: cresting sea breaker and triton fork.
  - Mist Reach: shroud of swirling mist and ranger arrow.
  - Glen Holds: stone highland crag hold and chivalric standard.
  - Salt Reaches: faceted salt diamond and outrider couched lance.
  - Fen Steads: water-reed marsh sheaf and warden spearhead.
  - Peak Holds: snow pinnacle and mountain watchtower beacon.
- **Radiant living crown aura.** When you select a culture, its crest glows with a breathing aura washed in the culture's tabard colors and gleams with a sparkling apex star, celebrating your chosen style.
- **Crisp and unhindered.** Crests sit neatly alongside the culture title without crowding the cards, and clicks remain perfectly responsive.
- **Play is unchanged.** Visual treatment only; all game mechanics and culture bonuses are untouched.

## 2026-11-03 — Clearer culture picker (wave/culture-picker)

- **See what each culture gives you.** On the Crown tab, each crown style card now shows its unit (for example, Mist Reach → Ranger) and its one difference (for example, Farm +1 food).
- **The first five styles change looks only.** Crown Marches, Cedar Kin, Sand Banner, Wind Host, and Tide Clans say "base roster" and "looks only".
- **Picking works the same.** Click a card to pick it. New Game still keeps your pick on this browser.

## 2026-11-03 — Living weather treatment on the diamond board (bakeoff/gemini-weather)

- **Living rain, snow, and autumn wind.** Rain now falls with delicate streaks that splash into ripples on the ground tiles; winter brings fluttering crystalline snowflakes that softly settle on the land; and autumn brings tumbling golden-amber leaves dancing across the kingdom on the breeze.
- **Storms with lightning.** Summer and autumn storms bring heavy driving rain, impact splash rings, and localized lightning bolts flashing across the horizon.
- **Clear view of what matters.** All rain, snow, and falling leaves draw underneath your keeps, marching armies, outposts, supply piles, and the golden selected province ring, so your units and kingdom borders are never hidden.
- **Play is unchanged.** Purely visual; weather movement modifiers and game rules are unaffected.

## 2026-11-03 — Clearer weather and season markers on the diamond board (wave/board-weather)

- **Weather and season at a glance.** The top-left corner of the board now has a small dark plaque. The top half shows the weather: rain, storm, or snow, or a sun by day and a moon at night when the sky is clear. The bottom half shows the season.
- **The ring tells the season too.** The plaque's edge is green in spring, gold in summer, orange in autumn, and pale blue in winter.
- **Nothing covers it.** Fog, rain, snow, roads, marching columns, keeps, camps, effects and the selected-tile ring all draw underneath it.
- **Play is unchanged.** Only the look changed. The game rules are the same.

## 2026-11-03 — Living effect and status treatment on the diamond board (bakeoff/gemini-effects)

- **Living battle clashes and threat beacons.** Provinces with active clashes now spark with fiery martial embers, while incoming hostile columns trigger an unmistakable pulsing threat beacon on the target tile.
- **Weather-tied frontier effects.** Frontier fog-edge markers react to realm weather, glistening with diamond frost crystals during winter snow and shimmering with electric mist droplets during storms and rain.
- **Pulse and path highlights.** Scouts, garrisons, gatherers, and player column trails feature subtle, living breathing halos that reinforce their status across the realm.
- **Unobscured clarity.** All living sparks and status effects stay readable beneath keeps, node piles, camps, weather storms, and selection outlines, while unit count and ETA tags remain clearly visible above them.
- **Play is unchanged.** Purely visual; combat resolution, arrival times, and game rules are unaffected.

## 2026-11-03 — Clearer effect and status markers on the diamond board (wave/board-effects)

- **Status marks are easier to read.** The small marks on board tiles now sit on a dark disc with a coloured ring. That covers fights (red burst), enemy columns on the way (orange), your trails, the season, garrisons, scouts, gatherers, rival owners, your holds, finished buildings, staffed buildings, and the fog edge.
- **Nothing hides them now.** Rain, snow, storms, night, fog, roads, marching columns, keeps, camps, piles and the gold ring around the selected tile all draw underneath the marks. Only the troop count and arrival time tags float above them.
- **Same marks, same places.** Each mark keeps its old picture and spot on the tile. The dark disc does not pulse.
- **Play is unchanged.** Only the look changed. The game rules are the same.

## 2026-11-03 — Living units and marches on the diamond board (bakeoff/gemini-units)

- **Living marching columns.** As armies, scouts, foragers, and garrisons advance across the diamond board, each column meeple is grounded by a breathing status aura matching its role colour: golden amber for your armies, menacing crimson for enemy warbands, stealth cyan for scouts, pastoral green for gatherers, and royal sapphire for garrisons.
- **Trailing wake motes.** Moving columns leave a subtle trail of luminous wake sparks along their path, conveying lively forward momentum as they march across the realm.
- **Defensive sentry aura.** Stationed garrisons guarding outposts feature a rhythmic sentry ward pulse beneath their encampment, signaling vigilant readiness.
- **Unobscured clarity under weather and fog.** The glowing status rings and wake motes remain readable beneath keeps, node piles, camps, weather storms, fog banks, and selected province rims.
- **Play is unchanged.** Visual treatment only; march arrival times, combat math, and movement mechanics are untouched.

## 2026-11-03 — Clearer unit and march labels on the diamond board (wave/board-units)

- **Every marching column has a clear label.** A small dark tag floats above each marching piece. It shows how many troops are in the column and how many seconds until it arrives (hourglass).
- **Colour tells you who it is.** The tag's edge matches the march: amber for your armies, red with a skull for enemies, cyan for scouts, green for gatherers, blue for garrisons.
- **Garrisons show their strength.** A posted garrison on a province you can see has a blue tag with a shield and its power.
- **Always on top.** Tags draw above rain, snow, storms, night, fog, roads, keeps, march lines and the selected outline, so they stay readable. They hold still instead of bobbing with the walk.
- **No pile-ups.** When two columns stand on the same spot, one tag moves up and a thin line points back to its piece.
- **Play is unchanged.** The tags only show what was already true.

## 2026-11-03 — Living roads and paths on the diamond board (bakeoff/gemini-roads)

- **Living roads between provinces.** Neighbouring provinces you have explored are linked by packed-earth roads with dark ink edges, traversed by travelling merchant carts and soft puffs of road dust.
- **Mountain paths.** Across rugged peaks, roads transition into dashed trails walked by solitary travelers.
- **Trails into the fog.** Along the frontier, trails lead up to unexplored lands with subtle drifting frontier dust, stopping cleanly at the fog edge.
- **Unobscured clarity.** Roads and travelers pass beneath your keeps, marching columns, meeples, resource piles, camps, weather storms, and selection rims, keeping the board legible.
- **Play is unchanged.** Roads are purely visual and do not change march speeds or province adjacencies.

## 2026-11-03 — Living selected province on the diamond board (bakeoff/gemini-select)

- **Selected provinces are unmistakable and alive.** The gold rim stays crisp and steady, backed by dark ink and a soft pale halo so it remains readable under heavy snow, fog, night, and storms.
- **Living corner brackets.** Four gold brackets frame the diamond tile corners with a gentle shimmer, distinguishing the selected province from your golden player keeps.
- **Unobscured clarity.** Rain, snow, fog veil, march routes, army meeples, miniature keeps, resource piles, and outpost camps all sit beneath the selection rim, keeping your focus clear.
- **Play is unchanged.**

## 2026-11-02 — Living keeps on the diamond board (bakeoff/gemini-keeps)

- **Keeps are alive and easy to spot.** Every hold on the board stands on a dark ink base rimmed in its owner's colour: gold for yours, red for the Iron March, and each other realm's border colour.
- **Living heraldic banners and hearth light.** Each keep features a fluttering heraldic pennant, warm doorway hearth light, and a watchfire beacon pulsing atop your home keep spire.
- **Rain, snow, storms and the fog line no longer cover keeps.** Keeps draw over march route lines, so columns march directly to the gates, and marching pieces, resource piles, outpost flags, and camps remain in front.
- **Strictly decorative and accessible.** All overlays ignore mouse clicks and respect prefers-reduced-motion preferences.
- **Play is unchanged.** Holds, sieges and marches work exactly as before.

## 2026-11-02 — Living marches on the diamond board (bakeoff/gemini-marches)

- **Marching columns are alive and easy to follow.** Each march now has an ink-backed route with direction arrows, an animated marching trail, trailing dust puffs, and a fluttering standard-bearer war banner.
- **Colour tells you who is marching.** Amber for your armies, red for enemies, green for gatherers, blue for garrisons, and cyan for scouts.
- **Meeples stand out.** Each marching column meeple stands on an ink ring in its march role colour with active step cadence, making it easy to spot against snow, rain, or night tiles.
- **Rain, snow and the fog line no longer cover marches.** Resource piles, outpost flags, rival camps, and your selected-province outline still draw on top.
- **Strictly decorative and accessible.** All overlays ignore mouse clicks and respect prefers-reduced-motion preferences.
- **Play is unchanged.** March speed and arrival times work exactly as before.

## 2026-11-02 — Living fog treatment on the diamond board (bakeoff/gemini-fog)

- **You can now see exactly where your map knowledge ends.** Where a province you have seen meets one still under cloud, the board draws a clear mist line with dark ink underlay and a soft slate band on the fog side.
- **Living cloud drift on the atlas.** Unseen territory on the Kingdom Atlas features living drifting cloud lobes, gentle volumetric pulsing, wispy vapor tendrils, and a misty perimeter contour.
- **It never covers what matters.** Weather, resource piles, outpost flags, rival camps, and the gold outline on your selected province all draw on top of it.
- **Strictly decorative and accessible.** All overlays ignore mouse/pointer clicks and respect prefers-reduced-motion preferences.
- **Play is unchanged.** Scouting, fog of war, and vision rules work exactly as before.

## 2026-11-02 — Clearer weather on the diamond board (bakeoff/gemini-weather)

- **Rain, snow, storms and lightning are clearer across every tile.** Each falling drop, snowflake and lightning bolt has a faint dark ink underlay so precipitation is easy to see on white snow, gray fog and dark night tiles alike, while sitting neatly underneath node piles, outpost flags, and the golden selection rim.
- **Corner weather plaque.** A small plaque in the top-left corner of the board displays an animated weather glyph (cloud, rain, storm with lightning, or snow) so you can tell current weather conditions at a glance.
- **Kingdom Atlas weather.** The overworld atlas now features an animated weather corner glyph and subtle falling rain/snow particles on seen provinces.
- **Play is unchanged.** March weather slows and storm effects work exactly as before.

## 2026-11-02 — Clearer outpost flags and rival camp marks on the diamond board (bakeoff/gemini-camps)

- **Outpost flags and rival camp marks are easier to spot in all weather.** Each mark sits on a small dark ink base with an emerald rim (for player outposts) or rose rim (for rival camps). The marks draw on top of rain, snow, storm clouds, fog, and day/night lighting so weather never washes them out.
- **Kingdom Atlas outposts and camps feature living motion.** On the overworld atlas, outpost and camp markers now feature contrast bases, animated fluttering flags, and flickering hearth lantern glows.
- **Play is unchanged.** Outposts, camps, territory, and marches work exactly as before.

## 2026-11-02 — Clearer resource piles on the diamond board (bakeoff/gemini-node-piles)

- **The log, stone and grain piles on woodcut, quarry and field tiles are easier to see in all weather.** Each stocked pile sits on a small dark ink base with a faint warm edge, and the piles and their stock numbers are drawn on top of rain, snow, storms, fog and the sun or moon glow so weather never dims them.
- **Kingdom Atlas resource piles have been polished.** On the overworld atlas, resource piles now feature steady dark bases and gentle ambient idle breathing.
- **Play is unchanged.** Stock, gathering and everything else work exactly as before. Empty nodes still show no pile.

## 2026-11-02 — Living selected-province rim treatment on the diamond board (bakeoff/gemini-select-rim)

- **The gold outline on your selected province now features a living, layered rim that stays sharp and readable in all weather.** Snow, rain, clouds, day, and night no longer dim or wash out the selection ring. A steady dark ink outline beneath the gold keeps the province edge crisp against pale snow and fog, accompanied by a gentle radiant amber-gold glow and corner reticle gems.
- All new decorative overlay styling is pointer-events: none so panning, zooming, selecting provinces, and clicking buttons work exactly as before.
- **Play is unchanged.** Selection, marches, scouting, battles, and kingdom management work exactly as before.

## 2026-11-02 — Living log pips inside hold log cards (bakeoff/gemini-hold-log-pips)

- **The hold log cards now feature living 16px log pips. Play is unchanged.** When you view a joined shared hold in the Cloud panel with recorded actions, each log card displays an authentic living chronicle parchment pip (an illuminated folio with calligraphic ink lines and heraldic emblems reflecting the logged action, such as crossed swords for training, a reaping sickle for farms, an axe for lumber camps, a cottage for cottages, or a stamped royal wax seal for stamps).
- All new art is pointer-events: none on every pip and all children so clicking buttons and interacting with the hold works exactly as before.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-11-02 — Living work pips inside hold work cards (bakeoff/gemini-hold-work-pips)

- **The hold work cards now feature living 16px work pips. Play is unchanged.** When you view a joined shared hold in the Cloud panel, each of the four work cards (Militia, Farms, Cottages, and Lumber camps) displays an authentic living work pip (a conical helm with nasal guard and brow band for militia, a reaping sickle with golden wheat ear for farms, a thatched cottage with glowing hearth and smoke plume for cottages, and a felling axe in a timber stump for lumber camps).
- All new art is pointer-events: none on every pip and all children so clicking buttons and interacting with the hold works exactly as before.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-11-02 — Living key pip inside the hold key card (bakeoff/gemini-hold-key-pip)

- **The hold key card now features a living 16px key pip. Play is unchanged.** When you make a new shared hold in the Cloud panel, the new key card displays an authentic living key pip (depicting an antique golden royal skeleton key with trefoil bow and bit teeth).
- All new art is pointer-events: none on every pip and all children so clicking Copy key and every button works exactly as before.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-11-02 — Living leave pip inside the hold leave card (bakeoff/gemini-hold-leave-pip)

- **The hold leave card now features a living 16px leave pip. Play is unchanged.** When you press Leave in a joined shared hold in the Cloud panel, the leave card displays an authentic living leave pip (depicting an arched postern doorway looking out onto a sunlit morning path).
- All new art is pointer-events: none on every pip and all children so clicking Confirm leave, Cancel, and every button works exactly as before.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-11-02 — Leave card in a joined hold (wave/hud-hold-leave)

- **Leaving a hold now asks with a small card.** In a joined shared hold (Cloud panel), pressing **Leave** opens a card that names the hold and warns you: the hold keeps running, and to join again you need the realm id and its key. Press **Confirm leave** to go, or **Cancel** to stay.
- **Play is unchanged.** Leaving still returns you to your solo crown, which is not touched.

## 2026-11-02 — Living stamp pip inside each hold stamp card (bakeoff/gemini-hold-stamp-pip)

- **Each hold stamp card now features a living 16px stamp pip. Play is unchanged.** When you view a joined shared hold in the Cloud panel, each stamp card displays an authentic living crimson wax-seal stamp pip with a stamped royal signet emblem.
- All new art is pointer-events: none on every pip and all children so clicking buttons and interacting with the hold works exactly as before.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-11-02 — Living status pip inside hold status card (bakeoff/gemini-hold-status-pip)

- **The hold status card now features a living 16px status pip. Play is unchanged.** When you view a joined shared hold in the Cloud panel, the status card displays an authentic living crown status pip (with an emerald heartbeat jewel that warms to amber whenever intents are in flight).
- All new art is pointer-events: none on the pip and all children so clicking buttons and interacting with the hold works exactly as before.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-11-02 — Living action pips inside hold action cards (bakeoff/gemini-hold-action-pips)

- **The four hold-action cards now feature living 16px action pips. Play is unchanged.** When you view a joined shared hold in the Cloud panel, the Train, Build, Stamp, and Leave cards each display an authentic living action pip (steel broadsword & spear for Train, craftsman mallet & trowel for Build, royal brass signet stamp for Stamp, and sunlit postern archway for Leave).
- All new art is pointer-events: none on every pip and all children so clicking buttons and interacting with the hold works exactly as before.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-30 — Living resource pips inside hold store cards (bakeoff/gemini-hold-pips)

- **The four hold-store cards now feature living 16px resource pips. Play is unchanged.** When you view a joined shared hold in the Cloud panel, the Food, Wood, Stone, and Gold cards each display an authentic living resource pip (golden wheat sheaf, timber logs, dressed ashlar stone, and stamped gold coin).
- All new art is pointer-events: none on every pip and all children so clicking buttons and interacting with the hold works exactly as before.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-30 — Small wax seal marks the Leave confirmation (bakeoff/gemini-leave-seal)

- **A small wax seal now marks the Leave button while the leave confirmation is open. Play is unchanged.** When you click Leave on a shared hold in the Cloud panel, a 16px crimson wax-seal pip appears next to the Leave button and pulses once while the confirmation is open, then hides when you stay or leave.
- All new art is pointer-events: none on the seal and all its children so clicking Leave and Stay works the same as before.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-30 — Small flash confirms a copied key (bakeoff/gemini-copy-flash)

- **A small flash now confirms a copied key. Play is unchanged.** When you copy a new shared hold's key in the Cloud panel, a 16px golden check flash appears briefly to the left of the Copy button and then hides; when no hold is joined, no flash is shown.
- All new art is pointer-events: none so clicking Copy key and every other button works the same as before.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-30 — Hold card explains Leave (wave/hold-leave-hint)

- **The hold card now reminds you that leaving returns to your solo crown.** When you are in a shared hold, a short line under the Leave button says: "Leaving returns you to your solo crown. The hold keeps running."
- The small wax seal promised last update now really shows next to a brand-new hold key.
- **Play is otherwise unchanged.** Joining, leaving, stamping, and the hold itself work exactly as before.

## 2026-10-30 — Small seal marks the hold key (bakeoff/gemini-key-seal)

- **A small seal now marks the hold key. Play is unchanged.** When you create a new shared hold in the Cloud panel and its one-time hold key is shown, a 16px wax-seal pip appears to the left of the key and pulses once when first shown; when no hold key is visible, no seal is shown.
- All new art is pointer-events: none so copying the key and clicking buttons work the same as before.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-29 — Small pip marks the intent log (bakeoff/gemini-intent-pip)

- **A small pip now marks the intent log. Play is unchanged.** On the shared hold card in the Cloud panel, a 16px wax-seal pip sits to the left of the intent log lines and pulses once when a new intent is added; when there are no intent log lines, no pip is shown.
- All new art is pointer-events: none so buttons and inputs work the same as before.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-29 — Saves and loads noted in the ledger (bakeoff/gemini-save-audit)

- **Saves and loads are now noted in the ledger. Play is unchanged.** When a save is written or a save is loaded, a short `"Save written · tick N"` or `"Save loaded · tick N"` line appears in the Ledger of Crowns on the Crown tab.
- **Save files are unchanged.** The audit lines live only in the browser session and never alter your save file format or cloud save.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-29 — Static board art cached so the board redraws less (bakeoff/gemini-board-cache)

- **The board redraws less and play is unchanged.** Static board tile art (terrain, cliff height faces, and unseen fog veils) is now cached on its own layer and only repainted when you switch to the board view or uncover new provinces, while moving marks, piles, ruins, camps, keeps, marches, weather, and the sun and moon continue updating smoothly every frame.
- **Unseen tiles stay fog.** Existing marks, piles, ruins, camps, and keeps stay as they are.
- All board layers and overlays remain pointer-events: none so clicking, panning, and zooming tiles work the same as before.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-29 — Board shows moving sun and moon and weather on tiles (bakeoff/gemini-sun-moon)

- **The board now shows a moving sun and moon and weather that lands on the tiles. Play is unchanged.** Full-canvas color washes are gone: a small sun arcs across the top of the board by day with a soft warm glow beneath it, and at night a moon crosses the top of the board with soft moonlight right around the moon and a small cool glow below. Rain streaks and snow dots fall from above the board onto the tiles sparsely enough to keep every tile readable, and keeps, cottages, farms, halls, and marching columns light small night lanterns when night falls.
- **Unseen tiles stay fog.** Existing marks, piles, ruins, camps, and keeps stay as they are.
- All new art is pointer-events: none so a click still hits the tile.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-29 — Board shows day/night cycle and weather atmosphere (bakeoff/gemini-day-night)

- **The board now shows a day/night cycle and weather atmosphere, and play is unchanged.** Warm gold rises at dawn, day stays clear and warm, dusk settles in amber, and night brings cool nocturnal blue with lower brightness alongside rain streaks, storm flashes, and drifting snow dots. Soft ground shadows under keeps and walls darken in night and storm, trees and banners sway gently in the wind, and fog edge marks thicken visually in storm and snow.
- **Unseen tiles stay fog.** Existing marks, piles, ruins, camps, and keeps stay as they are.
- All new art is pointer-events: none so a click still hits the tile.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-29 — Board shows weather atmosphere (bakeoff/gemini-atmosphere)

- **The board now shows weather atmosphere and play is unchanged.** A soft day/night ambient tint and living weather overlay (warm gold sunlight for Clear, cool blue tint and drifting rain streaks for Rain, darker blue wash with heavier driving streaks and occasional lightning flashes for Storm, and pale grey tint with drifting snow dots for Snow) drift across the isometric board. Keeps and walls cast deeper ground shadows during storms, and evergreen boughs sway gently in the wind.
- **Unseen tiles stay fog.** Existing marks, piles, ruins, camps, and keeps stay as they are.
- All new art is pointer-events: none so a click still hits the tile.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-29 — Tile at edge of vision shows a fog edge mark on the diamond (bakeoff/gemini-fog-edge-mark)

- **A tile at the edge of your vision now shows a fog edge mark on the diamond and play is unchanged.** A seen tile on the isometric diamond that has at least one unseen adjacent province gets a small slate mist pip mark. Fully surrounded seen tiles get no mark.
- **Unseen tiles stay fog.** Terrain, stock badges, clash marks, incoming marks, trail marks, outpost marks, season marks, garrison marks, scout marks, gather marks, owner marks, hold marks, building marks, staffed marks, piles, ruins, camps, and keeps stay as they are.
- All new art is pointer-events: none so a click still hits the tile.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-29 — Tile with a staffed building shows a staffed mark on the diamond (bakeoff/gemini-staffed-mark)

- **A tile with a staffed building now shows a staffed mark on the diamond and play is unchanged.** A seen tile on the isometric diamond that has a finished player building with at least one worker posted to it gets a small green worker pip mark. Empty buildings get no mark.
- **Unseen tiles stay fog.** Terrain, stock badges, clash marks, incoming marks, trail marks, outpost marks, season marks, garrison marks, scout marks, gather marks, owner marks, hold marks, building marks, piles, ruins, camps, and keeps stay as they are.
- All new art is pointer-events: none so a click still hits the tile.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-25 — Tile with a finished building shows a building mark on the diamond (bakeoff/gemini-building-mark)

- **A tile with a finished building now shows a building mark on the diamond and play is unchanged.** A seen tile on the isometric diamond that has a finished player building on it gets a small cream building pip mark. Under-construction buildings get no mark.
- **Unseen tiles stay fog.** Terrain, stock badges, clash marks, incoming marks, trail marks, outpost marks, season marks, garrison marks, scout marks, gather marks, owner marks, hold marks, piles, ruins, camps, and keeps stay as they are.
- All new art is pointer-events: none so a click still hits the tile.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-24 — Tile that is part of your hold shows a hold mark on the diamond (bakeoff/gemini-hold-mark)

- **A tile that is part of your hold now shows a hold mark on the diamond and play is unchanged.** A seen tile on the isometric diamond that is the player's home or has a player building on it gets a small gold crown pip mark.
- **Unseen tiles stay fog.** Terrain, stock badges, clash marks, incoming marks, trail marks, outpost marks, season marks, garrison marks, scout marks, gather marks, owner marks, piles, ruins, camps, and keeps stay as they are.
- All new art is pointer-events: none so a click still hits the tile.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-24 — Tile held by rival shows owner mark on the diamond (bakeoff/gemini-owner-mark)

- **A tile held by a rival now shows an owner mark on the diamond and play is unchanged.** A seen tile on the isometric diamond owned by a rival realm gets a small realm crest or banner pip mark. Player-owned tiles get no mark.
- **Unseen tiles stay fog.** Terrain, stock badges, clash marks, incoming marks, trail marks, outpost marks, season marks, garrison marks, scout marks, gather marks, piles, ruins, camps, and keeps stay as they are.
- All new art is pointer-events: none so a click still hits the tile.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-24 — Tile with a gather shows a gather mark on the diamond (bakeoff/gemini-gather-mark)

- **A tile with a gather now shows a gather mark on the diamond and play is unchanged.** A seen tile on the isometric diamond that has a player gather on or heading to it gets a small amber cart and sack pip mark.
- **Unseen tiles stay fog.** Terrain, stock badges, clash marks, incoming marks, trail marks, outpost marks, season marks, garrison marks, scout marks, piles, ruins, camps, and keeps stay as they are.
- All new art is pointer-events: none so a click still hits the tile.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-24 — Tile with a scout shows a scout mark on the diamond (bakeoff/gemini-scout-mark)

- **A tile with a scout now shows a scout mark on the diamond and play is unchanged.** A seen tile on the isometric diamond that has a player scout on or heading to it gets a small sky cloak and spyglass pip mark.
- **Unseen tiles stay fog.** Terrain, stock badges, clash marks, incoming marks, trail marks, outpost marks, season marks, garrison marks, piles, ruins, camps, and keeps stay as they are.
- All new art is pointer-events: none so a click still hits the tile.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-24 — Tile with a posted garrison shows a garrison mark on the diamond (bakeoff/gemini-garrison-mark)

- **A tile with a posted garrison now shows a garrison mark on the diamond and play is unchanged.** A seen tile on the isometric diamond that has a posted player garrison gets a small emerald shield and tent pip mark.
- **Unseen tiles stay fog.** Terrain, stock badges, clash marks, incoming marks, trail marks, outpost marks, season marks, piles, ruins, camps, and keeps stay as they are.
- All new art is pointer-events: none so a click still hits the tile.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-23 — Diamond shows a season mark (bakeoff/gemini-season)

- **The diamond now shows a season mark and play is unchanged.** The home tile on the isometric diamond gets a small season pip that changes with the current season: a soft green leaf for spring, a gold sun for summer, an amber leaf for autumn, and a pale blue flake for winter.
- **Unseen tiles stay fog.** Terrain, stock badges, clash marks, incoming marks, trail marks, outpost marks, piles, ruins, camps, and keeps stay as they are.
- All new art is pointer-events: none so a click still hits the tile.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-23 — Player outpost shows a flag mark and rival camp shows a camp mark on the diamond (bakeoff/gemini-outpost-mark)

- **A player outpost now shows a flag mark and a rival camp shows a camp mark on the diamond and play is unchanged.** A seen player outpost on the isometric diamond gets a small emerald flag pip, and a seen rival camp gets a small deep-red camp pip.
- **Unseen tiles stay fog.** Terrain, stock badges, clash marks, incoming marks, trail marks, piles, ruins, and keeps stay as they are.
- All new art is pointer-events: none so a click still hits the tile.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-19 — Tile with your column on or heading to it shows a trail mark on the diamond (bakeoff/gemini-trail)

- **A tile with your column on or heading to it now shows a trail mark on the diamond and play is unchanged.** A seen tile on the isometric diamond that has a player march on or heading to it gets a small soft-gold footprint and trail pip mark.
- **Unseen tiles stay fog.** Terrain, stock badges, clash marks, incoming marks, piles, ruins, camps, outposts, and keeps stay as they are.
- All new art is pointer-events: none so a click still hits the tile.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-19 — Tile with a hostile column inbound shows an incoming mark on the diamond (bakeoff/gemini-incoming-mark)

- **A tile with a hostile column inbound now shows an incoming mark on the diamond and play is unchanged.** A seen tile on the isometric diamond that has a non-player march heading to it gets a small amber arrow and threat pip incoming mark.
- **Unseen tiles stay fog.** Terrain, stock badges, clash marks, piles, ruins, camps, outposts, and keeps stay as they are.
- All new art is pointer-events: none so a click still hits the tile.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-19 — Fighting tile shows a clash mark on the diamond (bakeoff/gemini-clash)

- **A fighting tile now shows a clash mark on the diamond and play is unchanged.** A seen tile with an active fight (a column clash where columns of two or more realms meet, or an active engagement on a held tile or outpost) gets a small crossed-swords and impact burst clash mark on the isometric diamond.
- **Unseen tiles stay fog.** Terrain, stock badges, piles, ruins, camps, outposts, and keeps stay as they are.
- All new art is pointer-events: none so a click still hits the tile.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-19 — Seen gather tile shows a stock number on the diamond (bakeoff/gemini-stock-badge)

- **A seen gather tile now shows a stock number on the diamond and play is unchanged.** A seen gather tile (woodcut, quarry, field) on the isometric diamond gets a small stock number badge next to the existing pile: a small dark pill with the ratio (e.g. `12/40`) in light text, tucked beside the pile. A dry tile shows `0/N` in muted grey. No badge is shown when `stockMax` is `0`.
- **Unseen tiles stay fog.** Peaks, hills, wastes, woods, plains, shores, ruins, camps, outposts, and keeps stay as they are.
- All new art is pointer-events: none so a click still hits the tile.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-19 — Plain tile shows a meadow (bakeoff/gemini-plain)

- **A seen plain tile now shows a meadow and play is unchanged.** A seen plain tile on the isometric diamond gets a low pastoral meadow: a low green meadow in soft grass, a few low tufts, a gentle shadow, no keep, no flag, and no tent.
- **Unseen tiles stay fog.** Peaks, hills, wastes, woods, shores, ruins, camps, outposts, resource piles, and keeps stay as they are.
- All new art is pointer-events: none so a click still hits the tile.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-19 — Waste tile shows a scorched crag (bakeoff/gemini-waste)

- **A seen waste tile now shows a scorched crag and play is unchanged.** A seen waste tile on the isometric diamond gets a scorched basalt crag: a low scorched rise in dark basalt, cracked ash, a faint heat glow, no keep, no flag, and no tent.
- **Unseen tiles stay fog.** Peaks, hills, woods, shores, ruins, camps, outposts, resource piles, and keeps stay as they are.
- All new art is pointer-events: none so a click still hits the tile.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-19 — Hill tile shows a stepped rise (bakeoff/gemini-hill)

- **A seen hill tile now shows a stepped rise and play is unchanged.** A seen hill tile on the isometric diamond gets a small stepped rise: a low stepped plateau in warm ochre and stone, three tiers, a soft shadow, no keep, no flag, and no tent.
- **Unseen tiles stay fog.** Peaks, woods, shores, ruins, camps, outposts, resource piles, and keeps stay as they are.
- All new art is pointer-events: none so a click still hits the tile.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-14 — Music plays on the live site again (wave/audio-mime)

- **Lofi and realm tracks play on the live site again.** The server now tells the browser the music files are audio, the same way the local build always did.
- **Play is unchanged.** Your game, saves, scouting, marches, and every other rule work exactly as before.

## 2026-10-14 — Peak says so (wave/hud-peak)

- **A peak tile now says it is peak with a mountain.** Click a peak tile you have seen, and the tile card shows "Peak · mountain".
- A peak tile you have not scouted still sits under fog and shows nothing new.
- **Play is unchanged.** Scouting, gathering, garrisons, marches, abandoning a flag, and every other tile line work exactly as before.

## 2026-10-14 — Wood says so (wave/hud-wood)

- **A wood tile now says it is wood with trees.** Click a wood tile you have seen, and the tile card shows "Wood · trees".
- A wood tile you have not scouted still sits under fog and shows nothing new.
- **Play is unchanged.** Scouting, gathering, garrisons, marches, abandoning a flag, and every other tile line work exactly as before.

## 2026-10-14 — Shore says so (wave/hud-shore)

- **A shore tile now says it is shore with water.** Click a shore tile you have seen, and the tile card shows "Shore · water".
- A shore tile you have not scouted still sits under fog and shows nothing new.
- **Play is unchanged.** Scouting, gathering, garrisons, marches, abandoning a flag, and every other tile line work exactly as before.

## 2026-10-14 — Ruins tile shows a broken keep (bakeoff/gemini-ruins)

- **A ruins tile now shows a broken keep, and play is unchanged.** A seen province whose node is ruins gets a small ruined keep on the diamond: broken wall, fallen stone, no flag, and no tent.
- **Unseen tiles stay fog.** Camps, outposts, resource piles, and keeps stay as they are.
- Clicking or interacting with the tile works exactly as before.
- **Play is unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-14 — The server only serves the game (wave/static-gate)

- **The server only serves the built app.** A web address can only open the game's own built files. An address that tries to climb out of that folder (to source code, docs, server files, or anything else) is refused, and nothing outside the folder is read.
- Opening the game works as before: the main page, its files, and any page link inside the game still load the app.
- **Solo play is otherwise unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before. A solo save never joins a hold.

## 2026-10-14 — The server keeps the crown (wave/save-gate)

- **A full client state cannot replace the crown on the server.** A shared hold only takes a single order (stamp, train, build farm, build cottage, build lumber camp). If a browser sends a whole game state instead, the server refuses it and the hold stays exactly as it was. Joining a hold works the same way: it only takes the realm id.
- **Solo play is otherwise unchanged.** Your game, Push save, Pull save, offline catch-up, Second Dawn, Repair, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before. A solo save never joins a hold.

## 2026-10-14 — Same play, same times (wave/sim-clock)

- **The same play now records the same times.** The game rules no longer look at your computer's clock on their own. The game hands them the time, so the same moves on the same tick give the same result, and the same recorded times, on any machine.
- **Solo play is otherwise unchanged.** Your game, offline catch-up, the daily court, Second Dawn, Repair, Pull save, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before. A solo save never joins a hold.

## 2026-10-09 — Shared hold can load again (wave/sim-load)

- **A shared hold can load again.** The server loads the game rules for a shared hold in a way that also works on older setups, so a shared hold can still train and build. No realm is shared on the live server yet, so you will not see a difference today.
- **Solo play is unchanged.** Your game, offline catch-up, Second Dawn, Repair, Pull save, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before. A solo save never joins a hold.

## 2026-10-09 — Server checks in the usual test (wave/server-check)

- **The usual test now includes the server checks.** `npm test` also runs the server's own tests (sign-in, guest ids, hold keys, hold saves, server limits, and the rest) and lists them by name. If any of them fails, `npm test` fails, so a broken server is not deployed.
- **Play is unchanged.** Your game, offline catch-up, Second Dawn, Repair, Pull save, hold keys, sign-in, guest ids, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-09 — Guest ids never repeat (wave/guest-id)

- **A new guest cannot land on someone else's cloud save.** Each new guest gets a long random id, and the server refuses any id it has already handed out. Before, two guests could rarely get the same short id, and the newer one would open the older one's cloud save.
- If you already play as a guest, nothing changes: your token still opens your own save, and only yours.
- Discord login is unchanged.
- **The solo crown is unchanged.** Your game, offline catch-up, Second Dawn, Repair, Pull save, hold keys, sign-in, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-09 — Pull save waits for reload (wave/pull-hold)

- **Pull save no longer replaces the crown until you reload.** Pressing Pull save downloads your cloud copy and keeps it aside. The game on screen keeps going, untouched. When you reload the page (or choose Load cloud), the cloud copy becomes your crown.
- After a pull you still see "Pulled cloud save. Reload the page to play it."
- If the pull fails (no cloud save, or the server is down), nothing on this browser changes.
- **The solo crown is otherwise unchanged.** Your game, offline catch-up, Second Dawn, Repair, hold keys, sign-in, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-09 — Second Dawn clears unfinished jobs (wave/dawn-clear)

- **Second Dawn clears unfinished jobs.** When you ascend, troops still in training, wounded still being treated, building upgrades still going, and armies, gatherers and garrisons still out in the field all end with the old crown. Nothing you queued before the dawn turns up after it. They are not refunded.
- You keep what the dawn always kept: culture, guild, achievements, your dawn count and its production bonus. The first-dawn gift (1 militia, +20 food, +10 wood) still comes once per crown and does not stack.
- A shared hold has no Second Dawn button.
- **The solo crown is otherwise unchanged.** Your game, offline catch-up, Repair, hold keys, sign-in, hold saves, reloads, and the server limits work exactly as before.

## 2026-10-09 — A reload keeps what you dismissed (wave/reload-empty)

- **A reload no longer adds troops or workers you dismissed.** If your army or your worker list is empty when you save, it is still empty when you load. Rival and neighbour armies you wiped out stay wiped out too.
- **A new shared hold no longer gains a farm worker on a server restart.** Workers come when buildings finish, as they should.
- A very old save from before armies and workers were saved still loads and gets its starting troops and workers, as before.
- **The solo crown is otherwise unchanged.** Your game, offline catch-up, Repair, hold keys, sign-in, hold saves, and the server limits work exactly as before.

## 2026-10-09 — A failed hold save does not spend (wave/hold-write)

- **A failed save does not spend.** On a shared hold, if the server cannot save your action (say its disk is full), you see "The hold could not be saved. Nothing was spent; try again." Your militia, farms, cottages, lumber camps, and stores stay exactly as they were, so pressing the button again spends only once.
- When a save works, your friends see the new stores the next time they join with the key, and the hold comes back the same after a server restart.
- A refusal (not enough stores, no free plot) still spends nothing, as before.
- **The solo crown is unchanged.** Your game, its saves, offline catch-up, Repair, hold keys, sign-in, and the server limits work exactly as before.

## 2026-10-09 — Repair only fixes a damaged building (wave/repair-scar)

- **Repair only fixes a damaged building.** A building a siege knocked down shows as **Scarred** with a **Repair (8 stone)** button, the same as before.
- **A building still going up is unchanged.** It is no longer shown as scarred, and there is no Repair button on it, so you cannot pay 8 stone to skip its build time. That includes the lumber camp you start with: it finishes when its own timer runs out.
- A repaired building keeps its level and its worker. Nothing else about it changes.
- If a building was damaged before this update, it now shows as under construction and fixes itself when its timer runs out.
- The shared hold has no Repair button. **The solo crown is otherwise unchanged.** Saves, offline catch-up, hold keys, sign-in, and the server limits work as before.

## 2026-10-08 — A long catch-up now matches playing it (wave/settle-match)

- **A long catch-up now matches playing those ticks.** When you come back after time away, your realm ends up the same as if you had left the game open the whole time.
- Before, two things came out wrong after a long break. If your army was starving, only one militia left for the whole break instead of one per hungry moment. And if a store was full, the catch-up could spend food (or wood, stone, gold) that a full store would really have kept topped up, so you could come back short, or even starving, with a full granary's worth of farms.
- A shared hold catches up the same way.
- **The solo crown is otherwise unchanged.** Your saves, the 30-day limit on offline time, hold keys, sign-in, and the server limits work exactly as before. A very long catch-up may take a few seconds longer to load.

## 2026-10-08 — A bad address no longer stops the server (wave/realtime-guard)

- **A bad address no longer stops the server.** Before, opening a broken link (for example a profile link with a stray `%` in it) could shut the whole game server down for everyone until it was restarted. Now that link just gets "That address is not readable." and everyone else keeps playing.
- If something else goes wrong while the server answers you, you get "The server hit a snag. Try again." instead of the server going down.
- **The solo crown is unchanged.** Your game, its saves, and offline catch-up work exactly as before. Hold keys, sign-in, and the daily limits work as before.

## 2026-10-08 — A full server pauses new holds (wave/realtime-cap)

- **A full server pauses new holds. It does not wipe one you already have.** If the server has too many holds open, making a brand-new hold says "The server is full. New holds are paused; a hold you already have still opens." Your hold is kept: type its id and key and it opens as before, with time caught up.
- A hold nobody has used for a while may be set aside to make room. Nothing in it is lost. The next time you join it with its key, it comes back where it was, and it kept counting time while it was set aside.
- One network address can make only a few new guest accounts and a few new holds per day. If you hit that, the **Cloud** panel says so. Use the guest token or hold key you already have, or try tomorrow. Joining a hold you already have the key for is never limited this way.
- **The solo crown is unchanged.** Your game, its saves, and offline catch-up work exactly as before. Hold keys and sign-in work as before.

## 2026-10-05 — Sign-in links from someone else are ignored (wave/realtime-nonce)

- **A sign-in link from someone else is ignored.** If someone sends you a game link with a sign-in in it, opening it does not sign you in as them, does not sign you out, and does not upload your save to their account. The **Cloud** panel says "Ignored a sign-in link this browser did not start."
- **Log in with Discord** and **Guest session** work as before when you click them yourself. A Discord login only finishes in the same browser tab that started it. If one is refused, just click **Log in with Discord** again.
- A sign-in only works once. Reopening an old sign-in link does nothing.
- **Restore code** is unchanged: pasting your own recovery code still signs you back in.
- **The solo crown is unchanged.** Your game, its saves, and offline catch-up work exactly as before. Hold keys work as before.

## 2026-10-04 — A shared hold now has a key (wave/realtime-key)

- **A friend needs the key, not just the id.** The first time anyone joins a new id, the **Cloud** panel shows a **hold key** once, with a **Copy key** button. Copy it and send it to your friends along with the id. Without the key, typing the id is not enough to get in.
- To join a friend's hold, type the id **and** paste the key into the **Hold key** box next to it, then **Join hold**. Leave the key box blank only when you are making a brand-new hold.
- Keep the key somewhere safe. It is only shown that one time, and the hold needs it after a server restart too. A different id has a different key.
- A wrong key gets "Wrong or missing hold key" and does nothing: nothing is spent and no second hold is made. After a few wrong tries in a row you are refused for a while.
- A hold made before this change gets a key the next time someone joins it, and that person sees the key.
- **The solo crown is unchanged.** It needs no key, is not part of any hold, and **Leave** still takes you back to it exactly as it was. The hold and its key are never written into your solo save.

## 2026-10-04 — Build a lumber camp in a shared hold (wave/realtime-lumber)

- After you **Join hold** in the **Cloud** panel there is a **Build lumber camp** button next to **Build farm**, and a **Lumber camps** count beside the other numbers. A new hold already shows 1 (the starter camp). A camp either friend builds shows up for both of you on the same id. A different id does not see it.
- A lumber camp costs the same as in your solo crown (wood and food) and follows the same rules. Like a farm it needs a free work plot, so build a cottage first and wait for it to finish. If the hold cannot pay or has no room, the button says why and nothing is spent.
- **A lumber camp survives a server restart.** Join the same id again and it is still there, with everything else in the hold.
- **The joined hold is still not your old crown.** It is a separate kingdom. Nothing from your solo crown comes with you, and nothing you do in the hold goes back to it.
- **Leave** takes you back to your solo crown exactly as it was.

## 2026-10-04 — A joined hold survives a server restart (wave/realtime-keep)

- **A joined hold now survives a server restart.** When you and a friend join the same id again after the server comes back, you see the same farms, cottages, and militia you left.
- Time keeps passing while the server is down: the hold catches up when someone joins again, up to 30 days, the same limit as your solo crown's offline catch-up.
- **The solo crown does not.** It is not kept with the hold and the server does not run it. Your solo crown still saves in your browser (and to the cloud if you use cloud saves) exactly as before.
- A different id is still a different hold and starts from a new kingdom.
- No new button. **Leave** still takes you back to your solo crown, and nothing from the hold is written into it.

## 2026-10-04 — Build a cottage in a shared hold (wave/realtime-cottage)

- After you **Join hold** in the **Cloud** panel there is a **Build cottage** button next to **Build farm**, and a **Cottages** count beside the other numbers. A cottage either friend builds shows up for both of you on the same id. A different id does not see it.
- A cottage costs the same as in your solo crown (wood and food) and follows the same rules. If the hold cannot pay, the button says why and nothing is spent.
- Once the cottage is **finished** (a few seconds), the hold has room for more work buildings, so **Build farm** can work. While the cottage is still being built, Build farm still says there is no free tile.
- **The joined hold is still a fresh kingdom, not your old crown.** Nothing from your solo crown comes with you, and nothing you do in the hold goes back to it.
- **A server restart clears the hold.** It starts over from a new kingdom, with no cottages.
- **Leave** takes you back to your solo crown exactly as it was.

## 2026-10-04 — Build a farm in a shared hold (wave/realtime-build)

- After you **Join hold** in the **Cloud** panel there is a **Build farm** button next to **Train militia**, and a **Farms** count beside Food, Wood, Stone, Gold, and Militia. A farm either friend builds shows up for both of you on the same id. A different id does not see it.
- A farm costs the same as in your solo crown and follows the same rules. If the hold cannot pay, or has no free spot for a farm, the button says why and nothing is spent.
- Heads-up: a brand-new hold already uses both of its work plots (the starter farm and lumber camp), just like a new solo game. Until the hold can build a cottage, **Build farm** will say there is no free tile. That is expected for now.
- **The joined hold is still a fresh kingdom, not your old crown.** Nothing from your solo crown comes with you, and nothing you do in the hold goes back to it.
- **A server restart clears the hold.** It starts over from a new kingdom.
- **Leave** takes you back to your solo crown exactly as it was.

## 2026-10-04 — Play in a shared hold (wave/realtime-play)

- After you **Join hold** in the **Cloud** panel you now see the hold's **Food, Wood, Stone, Gold, and Militia**, and a **Train militia** button. A friend on the same id sees the same numbers, and a militia either of you trains shows up for both.
- **The joined hold is a fresh kingdom, not your old crown.** It starts like a new game. Nothing from your solo crown comes with you, and nothing you do in the hold goes back to it.
- If the hold cannot pay for a militia yet, the button says so and nothing is spent. Wait for the farm and lumber camp to fill the stores, then try again.
- **A server restart clears the hold.** Holds live only in the server's memory, so after a restart the same id starts over from a new kingdom.
- **Leave** takes you back to your solo crown exactly as it was.

## 2026-10-04 — Join a shared hold (wave/realtime-join)

- New, **opt-in**, and only a test: open the **Cloud** panel, sign in (a guest session is fine), type a short realm id like `oak-hill`, and press **Join hold**.
- A friend who types the same id joins the same hold. You both see the same tick count, and when one of you presses **Stamp**, the other sees it a moment later. A different id is a different hold.
- **Your old crown is unchanged until you join, and joining does not change it either.** It still saves in your browser and catches up offline time as before. Press **Leave** to go back to it.
- A blank id does nothing. Holds live only in the server's memory, so a server restart clears them.

## 2026-10-04 — Shared hold groundwork (wave/realtime-hold)

- The live game is unchanged because no realm is shared yet. Nothing new to try.
- Behind the scenes, the server can now run one shared hold that two players look at together: both see the same game second, and when one of them stamps the hold, the other sees the stamp a moment later. Your realm is solo, so it never joins a hold, still saves in your browser, and offline catch-up works as before.

## 2026-10-04 — Server saves for shared realms (wave/realtime-save)

- The live game is unchanged because no realm is shared yet. Nothing new to try.
- Behind the scenes, a shared realm will keep its true save on the server. Reloading will load the server copy, and editing your browser's save or a downloaded save file cannot change it. Your realm is solo, so it still saves in your browser and offline catch-up works as before.

## 2026-10-04 — Real-time clock hooked up (wave/realtime-wire)

- The live game is unchanged because no realm is shared yet. Nothing new to try.
- Behind the scenes, the server can now keep a running clock for a shared realm, and the game knows how to ask for it. Your realm is solo, so it still keeps its own time and offline catch-up works as before.

## 2026-10-04 — Real-time clock groundwork (wave/realtime-clock)

- The live game is unchanged. Nothing new to try.
- Behind the scenes, the server now has a clock that can count game seconds. Nothing uses it yet; your game still keeps its own time and offline catch-up works as before.

## 2026-10-04 — Real-time plan (wave/realtime-spec)

- This is a written plan only. We wrote down how a shared, always-running realm might work later (a server clock, saves kept on the server, two people on one hold).
- The live game is unchanged. Nothing new to try yet.

## 2026-10-04 — Notes cleanup (wave/docs-current)

- Older notes said Rangers, Banners, Outriders, Wardens, and Lancers used a plain placeholder icon. That is out of date: all five have their own Army-tab chip and march figure. Those lines are corrected below.

## 2026-10-04 — Culture Unit March Silhouettes (bakeoff/gemini-culture-marches)

- On the isometric board, your marching armies now display distinct meeple silhouettes when mostly composed of the culture units:
  - **Ranger**: A hooded runner carrying a compact hunting recurve short bow, back quiver, and nocked bodkin arrow, with a keen scout cyan glint.
  - **Banner**: An armored marcher with granite kettle helm, glen-green cloak, and a tall spear waving a swallowtail pennant.
  - **Outrider**: A swift galloping scout horse bearing a rider with a billowing salt-grey cloak and couched short lance.
  - **Warden**: A stalwart guard with a fen-reed cloak, kettle helm, sturdy marsh spear, and prominent round wicker-reed boss shield.
  - **Lancer**: A heavy armored mountain warhorse with steel forehead chanfron armor bearing a knight in visored greathelm, billowing peak-white cloak, and an exceptionally long couched shock lance with circular vamplate guard.
- Marches mostly composed of militia, spearmen, archers, cavalry, or siege engines continue to use their familiar standard meeples.
- Cultural keep silhouettes (Mist, Glen, Salt, Fen, Peak) and older culture styles remain untouched.

## 2026-10-03 — Player Culture Keeps (bakeoff/gemini-culture-keeps)

- On the isometric board and world view, your home keep now reflects the culture you chose:
  - **Mist Reach**: A low reed thatch roof and an ethereal pale mist veil drifting around the low wet-stone walls.
  - **Glen Holds**: A heavy stone quarry keep flanked by a lush green turf slope and a timber quarry crane.
  - **Salt Reaches**: A timber yard keep of squared notched logs, stacked lumber flanking the door, and a steep grey salt-crusted shingle roof.
  - **Fen Steads**: A stilt cottage keep rising on sturdy wooden pilings over dark water with animated ripples, wetland reeds, and an amber lantern glowing over the water.
  - **Peak Holds**: A soaring white limestone keep crowned with a sculptured alpine snow cap and hanging crystalline icicles.
- The Crown Marches (Western) and older cultures (Cedar, Sand, Steppe, Islands) remain unchanged.

## 2026-10-03 — First-dawn stores (wave/dawn-stores)

- Your **first** Second Dawn now starts the new crown with a small gift: **1 militia, +20 food and +10 wood** (45 food / 45 wood instead of 25 / 35).
- It only happens once. Ascending again later starts you with the normal stores and no militia.

## 2026-10-03 — 28px Lancer Chip on Lancer Card (bakeoff/gemini-lancer)

- On the Army tab, the **Lancer** card now displays a dedicated 28px heavy shock cavalry chip:
  - **Horse & Long Lance**: A powerful mountain warhorse bearing an armored knight with a heavy couched long lance and vamplate guard.
  - **Peak-White Cloak**: A flowing snow-white mantle with alpine frost highlights, pinned with a silver mountain peak brooch.
  - **States**: Glows with a radiant peak-frost silver aura when unlocked; rests in muted dusk tones while Horse lore remains to be studied.
  - Strictly non-interactive overlay (`pointer-events: none`); clicking to train or viewing tooltips remains completely smooth.

## 2026-10-03 — 28px Warden Chip on Warden Card (bakeoff/gemini-warden)

- On the Army tab, the **Warden** card now displays a dedicated 28px hold guard chip:
  - **Short Spear & Round Shield**: A sturdy marsh-wood short spear and wicker-reed round boss shield ready for hold defense.
  - **Fen-Reed Cloak**: A layered marsh-reed mantle with rush frills and golden dried reed tips, pinned with a carved bone toggle.
  - **States**: Glows with a radiant fen-reed green aura when unlocked; rests in muted cold marsh dusk tones while Screening remains to be studied.
  - Strictly non-interactive overlay (`pointer-events: none`); clicking to train or viewing tooltips remains completely smooth.

## 2026-10-03 — Peak Holds culture and lancers (wave/culture-unit-5)

- A new culture, **Peak Holds**, can be picked for a new game. It builds like the Crown Marches, but once your keep is finished your hold sees one tile farther. Existing saves keep their culture.
- A new unit, the **Lancer**, costs the same as a knight, has power 6, and drills in 6 seconds. It unlocks with **Horse lore** on the Crown tab, the same study as knights. Knights are still there.
- Lancers now have their own chip on the Army tab and their own march figure on the board (see the 2026-10-03 and 2026-10-04 notes above).

## 2026-10-02 — Fen Steads culture and wardens (wave/culture-unit-4)

- A new culture, **Fen Steads**, can be picked for a new game. It builds like the Crown Marches, but every cottage houses one more citizen. Existing saves keep their culture.
- A new unit, the **Warden**, costs the same as a skirmisher, has power 3, and drills in 3 seconds. It unlocks with a new **Screening** study on the Crown tab. Skirmishers are still there and need no study.
- Wardens now have their own chip on the Army tab and their own march figure on the board (see the notes above).

## 2026-10-02 — 28px Outrider Chip on Outrider Card (bakeoff/gemini-outrider)

- On the Army tab, the **Outrider** card now displays a dedicated 28px scout cavalry chip:
  - **Horse & Short Lance**: An agile scout steed in charging gallop with salt-frosted mane and flowing tail, bearing a rider with couched short lance.
  - **Salt-Grey Cloak**: A billowing salt-grey mantle with sea-mist highlights pinned by a salt-silver brooch clasp.
  - **States**: Glows with a radiant salt-silver aura when unlocked; rests in muted dusk tones while Horse lore remains to be studied.
  - Strictly non-interactive overlay (`pointer-events: none`); clicking to train or viewing tooltips remains completely smooth.

## 2026-10-02 — Salt Reaches culture and outriders (wave/culture-unit-3)

- A new culture, **Salt Reaches**, can be picked for a new game. It builds like the Crown Marches, but every lumber camp fells +1 more wood. Existing saves keep their culture.
- A new unit, the **Outrider**, costs the same as cavalry, hits a little softer (power 5), and drills in 5 seconds. It unlocks with **Horse lore** on the Crown tab, at the same time as cavalry. Cavalry is still there.
- Outriders now have their own chip on the Army tab and their own march figure on the board (see the notes above).

## 2026-10-02 — 28px Banner Chip on Banner Card (bakeoff/gemini-banner)

- On the Army tab, the **Banner** card now displays a dedicated 28px heraldic banner chip:
  - **Spear & Pennant**: A tall ash wood spear tipped with a leaf-shaped steel point and a fluttering swallowtail pennant with scarlet stripe.
  - **Glen-Green Cloak**: A rich highland glen-green mantle pinned with an ancient stone/bronze ring clasp.
  - **States**: Glows with a vibrant glen-green aura when unlocked; rests in muted stony-glen dusk tones while Drill remains to be studied.
  - Strictly non-interactive overlay (`pointer-events: none`); clicking to train or viewing tooltips remains completely smooth.

## 2026-10-02 — Glen Holds culture and banners (wave/culture-unit-2)

- A new culture, **Glen Holds**, can be picked for a new game. It builds like the Crown Marches, but every quarry cuts +1 more stone. Existing saves keep their culture.
- A new unit, the **Banner**, costs the same as a spearman, hits as hard, and drills in 3 seconds. To unlock it, study **Drill** on the Crown tab (you need a Barracks or an Academy). Spearmen are still open from the start.
- Banners now have their own chip on the Army tab and their own march figure on the board (see the notes above).

## 2026-10-02 — 28px Ranger Chip on Ranger Card (bakeoff/gemini-ranger)

- On the Army tab, the **Ranger** card now displays a dedicated 28px heraldic ranger chip:
  - **Hood & Bow**: A deep ranger cowl hood with keen gleaming eyes and a strung recurve woodland longbow with nocked bodkin arrow.
  - **Mist-Blue Cloak**: A flowing, billowing mist-blue mantle pinned by a golden leaf brooch clasp with wisps of morning fog.
  - **States**: Glows with a vibrant mist-blue aura when unlocked; rests in shrouded cold fog tones while Fieldcraft remains to be studied.
  - Strictly non-interactive overlay (`pointer-events: none`); clicking to train or viewing tooltips remains completely smooth.

## 2026-10-02 — Rangers on the Army tab (wave/culture-unit-ui)

- **Mist Reach** sits beside the other crown styles on the Crown tab. Pick it, then start a New Game.
- The **Ranger** card on the Army tab stays greyed out with "Study Fieldcraft on Crown" until that study is done. After that, it trains like the Archer.
- Rangers carry a bow now instead of the militia placeholder.

## 2026-10-02 — Mist Reach culture and rangers (wave/culture-unit)

- A new culture, **Mist Reach**, can be picked for a new game. It builds like the Crown Marches, but every farm feeds +1 more food. Existing saves keep their culture.
- A new unit, the **Ranger**, costs the same as an archer and hits as hard, and drills in 4 seconds. To unlock it, study **Fieldcraft** on the Crown tab (you need an Archery Range or an Academy). Archers are still open from the start.
- Rangers now have their own chip on the Army tab and their own march figure on the board (see the notes above).

## 2026-10-02 — 28px Dawn Seal Pip on Second Dawn Card (bakeoff/gemini-dawn-seal)

- On the Crown tab, the **Second Dawn** card now bears an ornate 28px royal solar wax seal:
  - **Dormant State**: Before ascension, the seal rests in deep antique slate/bronze, displaying the sleeping horizon and morning sun awaiting dawn.
  - **Risen State**: Once you ascend and the Second Dawn rises, the seal ignites into luminous molten gold with bright morning sunburst rays, the Second Crown crest, silk ceremonial ribbons, and a radiant solar halo.
  - Strictly non-interactive overlay (`pointer-events: none`); reading facts and using surrounding Crown controls remains completely unobstructed.

## 2026-10-02 — Small living pips on Keep Hall, Wall, and Yard cards (bakeoff/gemini-keep-rooms)

- Inside the Keep, each room and its fact cards now display small living heraldic pips:
  - **Hall (Bed)**: A small medieval timber cot with carved oak posts and bolster pillow. A warm bedside candle illuminates when your hold's housing is full, and a red medical cross marks infirmary cots when wounded troops are resting.
  - **Wall (Wall)**: A crenellated stone bastion with battlements and central portcullis gate. An emerald gemstone glows when your outer wall ring is closed, and warm amber warns if there is an open breach.
  - **Yard (Anvil)**: A forged steel blacksmith anvil resting on an iron-banded oak stump. Glowing red-hot iron and flying hammer sparks ignite when works or forge improvements are active.
  - Strictly non-interactive overlays (`pointer-events: none`); tapping plots, room tabs, and building cards remains completely uninterrupted.

## 2026-10-01 — Keep room cards (wave/keep-rooms)

- Inside the keep, each room now shows cards. Hall: your Keep level, people, and free plots. Wall: wall HP, whether the ring is closed, and whether the gate is up. Yard: wounded vs. beds, how long a treat takes, and who is healing now.
- Walls, gate, and keep-edge works show as cards too. Green is good, gold needs a look, red is a problem.

## 2026-10-01 — 24px Faction Seal Pips and Spoils Craft Wax Seals (bakeoff/gemini-faction-seals)

- The three faction cards and Crown Spoils crafts now display ornate heraldic wax seals:
  - **Amber Compact (Order)**: A warm amber signet seal stamped with the chivalric sunburst and knightly cross-sword.
  - **Salt Road Pact (Pact)**: A crimson blood-wax seal stamped with crossed treaty stilettos and the faceted salt diamond covenant.
  - **Artisan Guild (Guild)**: A verdigris emerald wax seal stamped with the master builder's hammer, drafting calipers, and bullion gold coin.
  - **Sworn Member Ring**: When you swear allegiance to a faction, your seal gains a glowing green laurel ring and emerald crest jewel.
  - **Spoils Craft Seals**: Each special craft card in the Crown Tab's Spoils section now features a small wax seal that burns bright once crafted.
  - Strictly non-interactive overlays (`pointer-events: none`); joining factions, leaving factions, and crafting spoils items remains completely uninterrupted.

## 2026-10-01 — 16px pips on build, study, and holiday buttons (bakeoff/gemini-button-pips)

- Buttons that perform actions with existing icons now display a crisp 16px visual pip:
  - **Building Picker & Scaffolding**: Buttons in the Kingdom tab building list, the Cottage hint button, and active construction rows for Raising and Improving now feature a 16px isometric architectural chip representing the building being raised.
  - **Scriptorium Study Buttons**: Study research buttons at the lectern now show a 16px parchment scroll with script lines and wax seal, illuminating while research is underway.
  - **Holiday Selector**: The Holiday controls in the top tools bar and playtester bar now show the 16px emblem of the active or selected holiday (🎃 All Hallows, 🎄 Midwinter, 🪺 Dawn Feast, 🌕 Harvest Moon, ☀️ Midsummer, ⚔️ Common Days).
  - Strictly non-interactive overlays (`pointer-events: none`); clicking and tapping buttons remains completely uninterrupted.

## 2026-10-01 — Small heraldic pips on the Kingdom map strip (bakeoff/gemini-map-pips)

- The strip under the kingdom board now gathers your hold status, walls, and vision into a clean work-card row with small heraldic indicator pips:
  - **Your Crown Crest**: Your personal 20px heraldic shield sits proudly beside your hold's name.
  - **Wall & Gate Pip**: A 20px crenellated stone bastion pip marks your defensive walls. An emerald green gemstone glows when your wall ring is fully closed; warm amber indicates an open breach or missing segments.
  - **Vision & Watchtower Pip**: A 20px watchtower beacon pip marks your scouting reach, glowing with radiant vision rays and beacon fire as your vision range expands with watchtowers and surveying.
  - **Shared Hint Drawer**: Important kingdom alerts (walls ready, idle workers, cottage bed warnings) are tucked neatly beneath the strip.
  - Strictly non-interactive overlays (`pointer-events: none`); clicking plots, buildings, and hint buttons remains completely uninterrupted.

## 2026-10-01 — 28px Realm Crest Pips across the World tab (bakeoff/gemini-world-crests)

- Heraldic crests are now displayed consistently across the entire World view:
  - **Player Banner**: Your crown displays your personal heraldic crest shield at 28px.
  - **Known Crowns**: Every rival and foreign kingdom card displays its official 28px crest pip with its current diplomatic stance (glowing cyan frost aura when hostile or at war; warm gold when friendly or peaceful).
  - **Factions**: Faction leaders and member realms now display their 28px heraldic shields alongside their faction titles.
  - **Watchtower Warnings**: When an incoming enemy host is spotted marching on your gates, their 28px war crest appears directly beside the warning countdown.
  - **Foreign Wars**: When two foreign crowns clash in a world war, both kingdoms display their 28px crest pips in the battle header and directly inside the levy dispatch buttons (`Send levy to ...`).
  - **Holds on the Board**: Every captured or occupied hold across the board displays the governing realm's 28px heraldic crest pip, making board ownership instantly recognizable.
  - Strictly non-interactive overlays (`pointer-events: none`); buttons, cards, and tabs remain fully responsive.

## 2026-10-01 — Distinct chips for Granary, Mint, Sawmill, and Mason Yard (bakeoff/gemini-stores)

- The four resource store buildings (the cap buildings) now have distinct, detailed architectural chips instead of generic boxes:
  - **Granary (Food Cap)**: An elevated staddle-stone timber granary raised on mushroom-capped stone stilts to keep grain dry and safe from mice, featuring horizontal timber louvers, a steep thatched gable roof with a dormer and golden wheat ear finial, an overhanging attic hoist with a suspended flour sack swinging in the breeze, and grain barrels and flour bags stacked on the loading dock. While under construction, you see staddle stone piers, exposed floor joists, partial floor decking, scaffold poles, and an A-frame hoist.
  - **Mint (Gold Cap)**: A fortified stone treasury with rusticated granite walls, heavy iron-banded vault doors with a brass padlock, a gilded royal crown medallion set into the stone pediment, a sloped slate roof, a turning flywheel coin-stamping screw press with a glowing smelting crucible, and stacks of gold bullion ingots and open coin chests. Under construction, it reveals excavated foundation trenches, low stone plinth courses, wooden vault centering formers, scaffolding ladders, and a mortar mixing trough.
  - **Sawmill (Wood Cap)**: A river timber mill with mossy wood shakes, a running water flume channel driving a turning waterwheel with splashing foam, a timber carriage carrying a raw fir log into a spinning circular steel saw blade, fresh golden sawdust piles, and neatly stacked lumber cords. Under construction, you see the excavated millrace channel, wheel bearing posts with a bare axle, open King-post roof trusses open to the sky, and carpenter sawhorses with a crosscut saw.
  - **Mason Yard (Stone Cap)**: A stonecutter's atelier with a slate shed roof, a heavy stone banker workbench with partially dressed ashlar blocks, chisels, and mallets, a tall wooden tripod derrick crane lifting a dressed stone block on a hoist line, ashlar block pallets, a classical carved marble column on display, and a chiseled urn. Under construction, you see a chalked ground layout grid with red boundary pegs, shear-legs derrick crane with rough boulder tackle, and raw stone boulders with steel splitting wedges.
- Supported across all cultural styles (Western kingdoms, Cedar Kin, Sand Banner, Wind Host, and Tide Clans).
- Existing kits for Farm, Cottage, Quarry, and Watchtower were left untouched.
- Purely cosmetic visual update; strictly `pointer-events: none` and never interferes with clicking buildings, map panning, or game interactions.

## 2026-10-01 — Hall rooms give a small bonus (wave/hall-bonus)

- Each finished room in your keep's Hall now gives one small bonus. The Hall shows it at the top of the room.
  - **Yard** (needs a finished Barracks): a treated wounded soldier is back as militia in 4s instead of 5s.
  - **Lectern** (needs a finished Academy): new studies take 20% less time. This was already true; the Hall now says so.
  - **Gate** (needs a finished Gate on the rim): the gate adds its HP to your walls when a raid hits. This was already true; the Hall now says so.
- No room, no bonus. Raids and training costs are unchanged.
- Note: the Army tab's Treat button still says "5s". The Hall shows the real time.

## 2026-10-01 — Cottages show bunks and packed bedrolls (bakeoff/gemini-cottage-bunk)

- Cottages now visually show your settlement's housing capacity and occupancy directly on the hold map:
  - **Free Bed (Open Capacity)**: When your hold has room for more settlers (`pop < beds`), cottages display **one neat, empty bunk** with clean white linen, a plump pillow, and a gentle green bed pip, showing room for new citizens.
  - **Full Hold (Packed Bedrolls)**: When your hold reaches full capacity (`pop === beds` or `pop >= beds`), cottages appear bustling and **packed with extra bedrolls**: an occupied crimson quilt on the bed, stacked rolled wool bedrolls (emerald, rust terracotta, and navy) tied with leather straps and cords, a canvas travel sack, and a red bed pip showing every bed is taken.
  - Supported across all cultural styles (Western wood-and-thatch cottages, Cedar Kin cedar-shake cabins, Sand Banner adobe flat-roof dwellings, Wind Host nomad yurts, and Tide Clans pile stilt cottages).
  - Unfinished cottages undergoing construction show clean scaffolding without bunks until completed.
- Purely visual update; strictly non-blocking (`pointer-events: none`) and never interferes with building clicks or kingdom actions.

## 2026-09-30 — War shows column slots as stall/post pips (bakeoff/gemini-slot-pips)

- Your active military and gathering columns are now clearly tracked with **Column Slot Pips**:
  - **Stall & Post Pips**: Each available column slot is represented as a medieval muster post / stable stall.
  - **Empty Slot**: When a column is at home, the stall post stands quiet and dormant with a cold iron ring and empty rail, showing that you have an open slot to march, scout, or gather.
  - **Filled Slot (Column Out)**: When a column is dispatched on the road, its slot pip flies a bright crimson-and-gold swallowtail war standard with a gleaming spearhead finial, warm beacon torch spark, and active tether.
  - **Visible from Anywhere**: The **War** tab button in the top navigation bar displays your `N/max` column slots and pips directly, so you always know at a glance whether you have troops out marching even while building in Kingdom or recruiting in Army.
  - **In the War Room**: The `Columns` card header also shows your current slots and pips alongside your active forces.
- Purely informational visual update; strictly `pointer-events: none` and never interferes with clicking tabs or taking actions.

## 2026-09-30 — The Hall in your keep (wave/keep-hall)

- Click your own hold on the board. Under the hold facts there is now a **Hall** with three rooms:
  - **Yard**: train troops and treat wounded, same as the Army tab. Needs a Barracks.
  - **Lectern**: start or cancel studies, same as the study bar. Needs an Academy.
  - **Gate**: your wall line and the Sally button, same as the War tab. Needs a Gate.
- A room you have not built yet says "Not built". The tabs still work as before.

## 2026-09-30 — Rival raids ease off (wave/raid-mercy)

- Rivals no longer march on your hold in the first ~5 minutes. After that, at most one raid on your hold every ~2.5 minutes (it was every ~50 seconds).
- A raid now fights only the soldiers who actually marched, not the rival's entire army. A small raid can be beaten by a stocked hold.
- Finished walls absorb part of the attack before it reaches your troops. One wall on the rim can be the difference between holding and being breached.

## 2026-09-30 — Player keep shows proud banner and warm hearth when standing, cracked stone and dark windows when breached (bakeoff/gemini-keep-breach)

- The condition of your **Keep** now immediately reflects whether your hold stands or has been breached:
  - **When the Hold Stands**: Your keep rises proud and defiant: dressed ashlar stone walls, warm golden candlelight flickering in the royal arched window, a roaring courtyard brazier fire, warm hearth smoke billowing from the chimney flue, and your proud royal standard waving high in the wind on a tall flagpole with a golden finial ball.
  - **When the Hold is Breached**: If hostile sieges breach your hold, the keep visibly bears the scars of defeat: deep structural fracture fissures tearing across the stone tower, cracked bartizan turrets, broken crenels, dark shattered windows with no candlelight, a cold dead hearth flue, extinguished brazier coals with no flame, a charred heraldic shield, and a snapped, splintered flagpole stump with no proud banner flying.
  - Supported across all cultural styles (Western stone keep, Cedar Kin monumental timber longhouse, Sand Banner courtyard mirador keep, Wind Host nomad felt ger, and Tide Clans pile-house keep).
  - Also visible on the regional map: miniature keeps show full pennants and golden coronet crests when standing, and fracture cracks, dark windows, and broken mast stumps when breached.
- Purely cosmetic visual update; strictly `pointer-events: none` and never interferes with map clicks, camera movement, or building interactions.

## 2026-09-30 — Missing rim wall segments marked with timber stakes and trench lines (bakeoff/gemini-wall-gap)

- Open gaps in your perimeter **Wall Ring** are now visually obvious at a glance:
  - **Missing Rim Segments**: Every unbuilt perimeter tile along the outer rim of your settlement now shows a faint wooden boundary stake driven into the turf and a scored chalk/trench line tracing where the wall footing will run.
  - **Finished Walls & Gates**: Finished wall curtains and gates stay exactly as they are—no gap marks or stakes appear on completed segments.
  - **Closed Wall Ring**: Once every rim segment is complete and your wall ring is fully closed, all gap marks disappear completely.
  - Distinct from courtyard work plots: rim gap stakes are subtle, weathered timber pegs with no red ribbons and no gold hint rings, giving an immediate, intuitive read of where your defenses still need stone.
  - In winter, each stake top receives a gentle dusting of snow and frost.
- Purely cosmetic visual update; strictly `pointer-events: none` and never interferes with map clicks, camera movement, or building interactions.

## 2026-09-30 — Watchtower beacon lit when staffed, unlit and cold when empty (bakeoff/gemini-tower-unlit)

- Your **Watchtowers** now clearly signal whether a worker is stationed on lookout:
  - **Staffed Watchtower**: When a citizen or guard is assigned to the watchtower, its beacon fire burns bright with leaping orange flames, a radiant golden ambient halo, rising ember sparks, and a sparkling gold glint star atop the masthead.
  - **No Worker (Unstaffed)**: When no worker is stationed at the tower, the beacon fire is cold and unlit, showing only a quiet bed of dark charcoal and spent ash in the iron brazier basket with no flames, no glow, and no glint.
  - Supported across all cultural styles (Western stone lookout, Cedar Kin trestle cage, Sand Banner minaret cupola, Wind Host nomad pylon, and Tide Clans bamboo lighthouse).
- Purely cosmetic visual update; strictly `pointer-events: none` and never interferes with map clicks, zooming, or interactions.

## 2026-09-30 — Soft gold ground ring hint glow on empty work plots (bakeoff/gemini-hint-glow)

- Recommended building plots in your settlement now receive a **soft gold ground ring**:
  - **Hinted Empty Plot**: When the application suggests a building plot, that specific open plot is highlighted with a glowing 2:1 isometric golden ground circle with a breathing ambient light pool and shimmering cardinal pips.
  - **Other Empty Stakes Stay Plain**: Other open plots keep their plain wooden surveyor's stake with no gold ring.
  - **Low Opacity Courtyard Glow (Fallback)**: When no specific plot is targeted by the application, all open courtyard plots receive a subtle, low-opacity warm ground glow—softly signaling available building ground across the hold without visual clutter.
  - **Built Plots**: Built buildings and structures remain completely untouched with zero stakes and zero empty rings.
- Purely cosmetic visual update; strictly `pointer-events: none` and never interferes with map clicks, zooming, or building placement.

## 2026-09-30 — Wooden surveyor stakes on empty work plots (bakeoff/gemini-plot-stake)

- Open building plots in your settlement now receive a small **wooden surveyor's stake**:
  - **Empty Work Plots**: Every open, unbuilt plot in your courtyard turf has a small hand-carved oak peg driven into the ground, tied with hemp twine and a bright vermilion red surveyor's marker ribbon fluttering in the wind.
  - **Built Plots**: Once a building (or scaffolding) is placed on a plot, the stake is replaced by your construction, leaving existing buildings untouched.
  - **Rim & Cobblestone Streets**: The perimeter wall/gate rim and cobblestone roads remain completely clear and unblocked.
  - In winter, a delicate dusting of frost and snow rests on the head of each stake.
- Purely cosmetic visual update; strictly `pointer-events: none` and never interferes with map clicks, zooming, or building placement.

- Your **Keep** now visually reflects whether people reside in your hold:
  - **Hold Has People**: When citizens or garrisoned troops are in your settlement, the keep's hearth chimney burns bright with a warm golden hearth glow and lively, billowing smoke plumes rising and drifting across the roofline.
  - **Empty Hold**: When your hold has no people, the chimney fires die down to a quiet, faint lazy wisp—signaling an empty hold at a glance.
  - Supported across all cultural styles (Western ashlar chimney, Cedar Kin roof louvers, Sand Banner mudbrick chimney pot, Wind Host toono ring, and Tide Clans driftwood smoke cowl).
- Purely cosmetic visual update; never interferes with map clicks or interactions.

## 2026-09-30 — Closed gate lamp and warm slot (bakeoff/gemini-gate-lamp)

- Your hold's **Gate** now clearly signals whether your walls are secure:
  - **Closed Gate** (when your wall ring is complete): The gatehouse displays a lit wall lantern with a warm golden flame and ambient glow by the portal, along with a warm horizontal viewing slot in the closed double doors casting a cozy hearthlight spill onto the cobblestones.
  - **Open Gate** (when your wall ring is open or broken): The gateway is deep in shadow with the heavy portcullis raised high into the stone ceiling archway and no warm light, showing a clear entryway.
- Purely cosmetic visual update; never interferes with map clicks or interactions.

## 2026-09-30 — Finished quarry cut stone, crane and piles (bakeoff/gemini-quarry-yard)

- Finished **Quarries** now clearly showcase an active masonry workyard:
  - Deep granite quarry pit with stepped stone ledges and chiseled rock shelves.
  - Pallets of cut stone ashlar blocks neatly stacked with mortar seams.
  - A heavy wooden A-frame crane with a brass pulley and steel cable hoisting a cut granite block into the air.
  - Freshly quarried rubble piles on that tile, a wooden wheelbarrow full of stone, and a steel mason pickaxe.
  - Unfinished quarries under construction strictly show wooden timber scaffolding with staging decks and corner posts until finished.
- Purely visual update; never interferes with map clicks, camera, or tile interactions.

## 2026-09-30 — Watchtower beacon fire & gold glint (bakeoff/gemini-tower-beacon)

- Finished **Watchtowers** now clearly signal their presence and gold production across your hold:
  - An active, radiant **beacon fire** burns atop the tower brazier with leaping flames, a warm ambient glow, and rising embers.
  - A crisp **gold glint** star flashes on the beacon spire finial, catching the light and reinforcing its gold-yielding role.
  - Unfinished towers under construction strictly stay authentic wooden scaffolding with corner posts and hoists, with no fire or gold until completed.
- Purely visual update; never interferes with map clicks or interactions.

## 2026-09-30 — Where do I get stone and gold?

- Kingdom tab: if you can't afford Walls because of stone, a line tells you to build a Quarry and what it costs.
- Clicking an unscouted tile: if you're short on gold for a scout, a line tells you a Watchtower produces gold.

## 2026-09-30 — A robot played the opening (dev only)

- Nothing changed in the game. We added a bot that plays the first 20 minutes and writes what happened to `docs/PLAYTEST.md`.
- What it found: the rival raids your hold every ~50 seconds from the start. You start with no gold to scout and no stone for walls.

## 2026-09-30 — Seasonal board washes (bakeoff/gemini-season-wash)

- The overworld board now shifts with the cycle of seasons:
  - **Winter**: All provinces across the map are dusted with light frost and snow flecks, with delicate white frost rime along the ridges.
  - **Harvest**: Grain farms and open plains take on a rich, warm golden glow and golden wheat glints under the autumn sun, while rugged peaks and forests maintain their natural hues.
  - **Spring & Summer**: Preserves the clean, natural landscape look.
- Visuals are purely cosmetic and never block clicks or interactions on the map.

## 2026-09-30 — Lofi player stays put

- Pick a lofi track and it plays that track, and keeps playing it on repeat. It no longer jumps down the list.
- If a track can't be found, the music stops and says **Track not found. Pick another.**
- If your browser blocks sound until you click, it says **Autoplay blocked. Click to play.** Click anywhere and it starts.

## 2026-09-30 — Illustrated backdrops for keep rooms (bakeoff/gemini-rooms)

- The rooms inside your keep now each feature an illustrated 2D scene backdrop:
  - **Hall**: The grand **Throne Dais**, with elevated stone platform steps, a carved monarch throne with gold finials and crimson velvet cushion, warm torch sconces, and hanging royal tapestries.
  - **Wall**: The windy **Wall Walk**, showing stone rampart battlements with arrow slits, weathered timber sentry duckboards, burning iron braziers with rising embers, a sentry shield, and crossed spears overlooking a twilight horizon.
  - **Yard**: The bustling **Muddy Yard**, showing churned muddy earth with deep wagon wheel ruts, standing rainwater puddles with sky reflections, wooden bailey palisades, stacked barrels & crates, and a soldier training dummy.
- All backdrops sit cleanly behind your plots and buttons, without interfering with clicks or taps.

## 2026-09-30 — Rooms inside your keep

- Inside the keep there are now three tabs: **Hall**, **Wall** and **Yard**.
- **Hall** is the plot grid you already know: build, improve and cancel from here.
- **Wall** shows how tough your defences are: wall HP, how many walls sit on the edge, whether the ring is closed, and whether your gate is up.
- **Yard** lists the buildings touching your keep, the ones getting the keep-yard bonus.
- Switching tabs is just looking. It never changes your game.

## 2026-09-30 — Captains on the War tab

- Scouts, gather parties and enemy hosts coming at you now have a captain named on their card, like **Capt. Sigrun**.
- The same force keeps the same captain the whole time it's on the road, even after a reload. Just flavor: captains don't change any fight.

## 2026-09-30 — Cloud won't overwrite your newer game

- If you play on two browsers or tabs, an older one can no longer quietly wipe out newer progress in the cloud.
- When that happens, the Cloud panel says **Cloud has a newer hold.** Press **Load cloud** to switch to the newer game (the page reloads).
- Started a new game on purpose and want it in the cloud instead? Press **Keep this game**. It asks first, because the old cloud game will be gone.

## 2026-09-30 — Step inside your keep

- Click your home hold on the map, then **Enter the keep** on the card that opens. You get a close-up of your yard with every building on its plot.
- Tapping in there works just like tapping the map: an empty plot builds what you've picked, a building gets improved, and scaffolding gets cancelled. Pick what to build from the buttons at the bottom.
- Gold edges mean the building gets the keep-yard bonus. Grey plots on the edge are the rim, for walls and the gate.
- Leave with **Leave the keep**, Escape, or a click outside. The map is still there as before.

## 2026-09-29 — Safer cloud saves

- The cloud server now checks every save you push before keeping it. Normal play is not affected.
- If a push is refused, **Push save** tells you why. The most common one: "Cloud save is newer. Pull it before pushing." That means another device pushed more progress. Pull first so you don't overwrite it.
- If you push while the game is paused, the push can be refused. Unpause for a moment and push again.
- Your local save is never touched by a refused push.

## 2026-09-29 — Chill music option

- The top bar has a new **Music** picker: **Off**, **Lofi**, or **Realm** (the seasonal and holiday music).
- It starts on Off. Your pick is remembered on this browser.
- Lofi plays a playlist of 33 chill tracks (HoliznaCC0, CC0) one after another and starts over at the end. If a track can't load it jumps to the next one.
- With Lofi on, the top bar shows the song that's playing, ‹ and › buttons to skip back or forward, and a list of every song. Pick one to play it.

## 2026-09-29 — Primer rewritten

- The primer banner now points at the screens you actually see: the resource strip, work cards, People job cards, unit cards, the tile inspect card, War's force cards and Last battle, and the World log.
- Same nine steps, same order. Your saved primer progress carries over.

## 2026-09-30 — Clearer supply cart and haul silhouettes (bakeoff/gemini-supply)

- **Clearer Supply Cart**: Gather columns on the kingdom map now pull a distinct supply cart featuring a visible wooden draft yoke with brass hitch ring and reinforced timber draft shafts.
- **Supply Crates & Cargo**:
  - **Loaded Haul**: When returning with gathered resources or transporting goods, the cart appears fully loaded with sturdy timber crates, iron corner brackets, bulging burlap sacks, barrels, and strapped node materials (logs, quarry stone, gold, or wheat).
  - **Empty Return**: When heading back without cargo or recalled empty, the cart appears light and unburdened with bare floorboards, open timber side stakes, and an empty slate indicator.
- Warbands, scout cloaks, and garrison tents remain completely unchanged.

## 2026-09-30 — Seasonal weather particles (rain in autumn, snow in winter, clear otherwise)

- The world diorama and kingdom map now reflect dynamic seasonal precipitation based on your realm's current season and holiday:
  - **Autumn Rain**: During autumn and harvest/halloween seasons, gentle diagonal rain showers fall across the realm with subtle splash ripples on the ground.
  - **Winter Snow**: During winter and midwinter festivals, soft, crystalline snowflakes drift gently through the air with a soft cyan winter glow.
  - **Clear Skies**: In spring, summer, and clear seasons, the skies remain bright and clear with zero precipitation clutter.
  - **Non-Interfering & Click-Through**: All weather particles are purely visual and completely non-interactive (`pointer-events: none`), ensuring every tile, building, army, and button remains instantly clickable and responsive.

## 2026-09-29 — Tiles that are already a march destination get a faint ring

- Any map tile that is currently the destination of an active marching force now receives a faint, animated ring around the tile perimeter:
  - **Player Gold**: Tiles targeted by your own forces (scouting expeditions, supply gathers, garrison deployments, and attack marches) are encircled by a soft, luminous gold ring.
  - **Hostile Red**: Tiles targeted by enemy raiders or rival warbands are marked with a menacing, faint crimson hazard ring, giving you instant battlefield awareness of where enemy columns are headed.
  - **Fog of War Support**: If you send scouts into unexplored fog territory, the destination tile faintly gleams in gold beneath the cloud bank so you can easily track where your scouts were dispatched.
  - **Non-Interfering & Clickable**: The destination ring is soft and translucent, leaving the full terrain, buildings, camps, and units underneath crystal clear. Clicks on the tile pass cleanly through.
  - **Overworld Atlas Map**: The kingdom atlas map also reflects faint gold and crimson destination rings on provinces targeted by active marches.

## 2026-09-29 — Rival home keeps show small realm crest above keep

- Rival and foreign NPC home holds now display their distinctive realm crest floating proudly above their home keep:
  - **Heraldic Escutcheon Crests**: Each foreign realm capital displays a finely detailed miniature shield plaque floating over its keep, adorned with its faction colors and authentic heraldic charges:
    - **Iron March**: Crossed silver warblades on a crimson field with a gleaming brass boss.
    - **Silk Coast**: Golden nautical anchor and sea trident on coastal azure.
    - **Ash Nomads**: Steppe nomad broadhead arrowhead on warm terra cotta.
    - **Veil Theocracy**: Radiant eight-pointed dawn star on mystic purple.
    - **Glass Cities**: Faceted cyan prism diamond on turquoise.
    - **Frost Holds**: Six-pointed crystalline snowflake on glacial ice blue.
    - **Tide Princes**: Twin rolling ocean waves on seafoam teal.
    - **Ember Concord**: Rising fire comet on fiery orange.
    - **Bronze League**: Classical bronze arch and anvil on deep gold.
  - **Finial Crown & Breathing Glint**: Each crest features a miniature finial crown topper and a subtle breathing light glint, signaling sovereign capital status across the continent.
  - **Player Home Stays Unchanged**: Your own royal keep retains its iconic golden coronet crest and gilded royal frame, untouched and instantly recognizable as your home.
  - **World Atlas Map**: The overworld kingdom atlas also displays matching miniature realm crests above foreign capitals with non-blocking click behavior.

## 2026-09-29 — Light seasonal and holiday tint on world board tiles

- World map tiles now dynamically pick up a subtle seasonal tint that reflects the current season and active holidays:
  - **Spring Green**: A gentle, fresh pastel green wash brings the awakening of spring across all explored tiles.
  - **Summer Warmth**: A delicate warm sunbeam tone bathes summer territories.
  - **Autumn Gold**: A luminous amber and golden glow tints the harvest landscape.
  - **Winter Cool**: A crisp, cool cyan frost tint settles over winter provinces.
  - **Holiday Packs**: When holiday events or packs are active (All Hallows Eve, Midwinter Tide, Dawn Feast, Harvest Moon, Midsummer), tiles take on the distinctive holiday atmospheric glaze (e.g. mystical Halloween purple, Midwinter icy cyan).
  - **Terrain Detail Stays Clear**: The tints are light, translucent washes designed to enhance atmosphere without hiding any terrain features—plains, hills, forests, peaks, rivers, trees, and camps remain crisp, distinct, and fully visible.
  - **World Atlas**: The kingdom atlas map also reflects the seasonal glaze across seen lands while keeping clicks and interactions completely seamless.

## 2026-09-29 — Seconds countdown badge on marching board meeples

- March meeples in motion across the tabletop board now show a tiny seconds countdown badge above their heads:
  - **Live Seconds Remaining**: Whenever a column (scouts, gathers, garrisons, player warbands, or incoming hostile warbands) has an arrival time, a tiny badge counts down the remaining seconds until arrival (e.g. `4s`, `18s`, `0s`).
  - **Color-Coded Status & Mission Types**:
    - Player war columns feature a warm golden border and hourglass pip.
    - Scouts feature a bright cyan recon border.
    - Foraging gathers feature an emerald green harvest border.
    - Garrison detachments feature a royal blue shield border.
    - Hostile incoming warbands feature a crimson hazard border and tiny skull icon.
  - **Non-Blocking Clicks (`pointer-events: none`)**: The badges are strictly non-interactive and transparent to clicks, ensuring clicking on a province, march, or token underneath works smoothly without hindrance.
  - **Atlas Mini-Map**: The kingdom atlas map also reflects the march seconds countdown badge above meeples in transit.

## 2026-09-29 — Unseen tiles cloud veil & clear seen tiles

- Unseen, unscouted provinces are now shrouded in a rich, billowy cloud veil that is unmistakable from normal terrain:
  - **Easier to Tell Apart from Terrain**: The cloud veil floats high above the map table with soft aerial shadows, cool celestial sky-mist undertones, multi-tiered billowing cumulus cloud mounds, sunlit white crests, and curving wind wisps, making it impossible to confuse with rocky peaks, snowy mountains, or plain terrain.
  - **Uncharted Compass Rose**: An antique brass cartographer compass rose with a warm golden star glints subtly at the center of each cloud bank, marking uncharted lands.
  - **Seen Tiles Stay Clear**: Provinces you have scouted or settled stay completely clear with their full terrain textures, cliff faces, resource piles, camps, and keeps.
  - **Kingdom Atlas**: The world atlas map now also blankets unexplored provinces in the same handsome cloud veil while letting you click to inspect and scout them.

## 2026-09-28 — Keep-yard annexes and construction scaffolding on home tile

- Your home tile keep now displays your finished hold buildings as small architectural annexes nestled around the keep, rather than a flat vertical stack:
  - **Finished Annexes**: Buildings sharing an edge with your keep (granaries, sawmills, barracks, chapels) appear as miniature architectural wings around the keep with sunlit masonry facets, gabled roofs, warm candlelit doorways, and distinctive courtyard details (grain sacks, firewood cords, cut stone blocks).
  - **Unfinished Scaffolding**: Buildings currently under construction appear as timber scaffolding with corner posts, cross-beams, diagonal X-bracing, staging planks, and a builder's hoist suspending a stone block.
  - **Natural 3D Depth**: Rear buildings appear naturally behind the keep while front buildings appear in front of it, framing your royal seat with an evolving courtyard cluster as your kingdom grows.
  - **Atlas Map**: The kingdom atlas map also reflects finished annexes and construction scaffolding around your home keep.

## 2026-09-28 — Hold gatehouse open vs shut doors

- Your hold's gatehouse now dynamically shows whether your perimeter defenses are open or securely shut:
  - **Shut Doors When Ring is Closed**: Once your kingdom encloses the hold with a complete wall ring (8 or more rim walls plus a rim gate), the gatehouse double doors shut tight with heavy iron straps, rivets, a center drop bar, and a lowered protective portcullis.
  - **Open Doors When Ring is Open**: Before the ring is closed (or if walls are unbuilt), the gatehouse doors are swung wide open inward against the stone jambs, revealing an open cobblestone threshold and warm lantern glow pouring from the courtyard within, with the portcullis hoisted high overhead.
  - **All 5 Cultures Styled**: Customized door carpentry and ironwork across Western ashlar stone, Cedar split-timber, Sand desert brass, Steppe barred wood, and Islands driftwood styles.

## 2026-09-28 — Rim wall battle scars & missing merlons on low wall HP

- When your kingdom's rim walls suffer damage during sieges or when wall HP is low, the rim wall art now visually reflects that battle damage:
  - **Fissures & Cracked Stone**: Jagged structural impact cracks and stress fractures run down the curtain walls, with fallen stone chips scattered along the base.
  - **Missing & Chipped Merlons**: Battlements are dynamically scarred during attacks—sections of merlons are shattered away leaving crumbled mortar stumps and jagged gaps, while other merlons show chips and cracks.
  - **Corner Bastions & Gate Wings**: Corner watchtowers and connecting gatehouse wings also display knocked-out battlements and stress fractures when defenses are compromised.
  - **Full HP Walls Stay Intact**: Walls that are at full HP or in peaceful times stay completely pristine with smooth ashlar masonry, clean coping stones, and 100% full-height merlons.

## 2026-09-28 — Clearer tent and flag for player camps and outposts

- Player camps and territory outposts across the tabletop board now display an unmistakable, handsome pitched canvas tent and waving heraldic flag:
  - **Canvas Pavilion Tent**: A sturdy military pavilion tent with sunlit canvas roof panels, timber ridgepole, faction-colored valance trim, open arched entryway, and a warm amber lantern glowing invitingly inside.
  - **Nomadic Yurts for Steppe Clans**: When playing or occupying as the Steppe culture, outposts feature authentic circular nomadic felt yurts with conical roof domes and wooden crowns.
  - **Hardwood Flagpole & Fluttering Standard**: A tall hardwood flagpole crowned with a polished golden finial and an animated swallowtail banner waving in the wind, emblazoned with your realm's heraldic colors.
  - **Guy Ropes and Timber Pegs**: Angled tension ropes pegged into the turf firmly anchor each encampment to the terrain.
  - **Wild Camps**: Neutral camps on the board now look like authentic weathered field camps with red pennants instead of flat red polygons.
  - **Atlas Overworld Map**: The mini Overworld Atlas also features the new mini tent and flag on claimed outposts and camp nodes, with complete click transparency so clicking provinces remains effortless.

## 2026-09-28 — Resource node stock piles on the map diamond

- Resource provinces that have stores of lumber, grain, or stone now display an authentic small stock pile directly on the isometric diamond tile:
  - **Timber Stands (`woodcut`)**: Stacks of hewn pine logs resting on timber skid rails.
  - **Forage Fields (`field`)**: Burlap harvest grain sacks gathered on threshing mats with golden grain stalks.
  - **Quarry Outcrops (`quarry`)**: Piles of cut ashlar stone blocks with sunlit facets.
- **Empty Nodes Stay As They Are**: When a resource node is depleted or holds zero stock, no pile is drawn on the diamond tile, keeping depleted provinces clean and visually distinct without flashing warning indicators.
- Both the main 3D tabletop diorama and the Overworld Atlas display these matching stock piles.

## 2026-09-28 — Ledger cards with quill / ink pip

- Each line in the Ledger of Crowns now features a handsome 16–20px scribe's quill and inkpot pip:
  - **Scribe's Quill & Inkpot**: A detailed feather quill poised beside an inkpot with fresh liquid ink and a hanging droplet.
  - **Rubricated Ink Tints**: The ink color dynamically matches the event: red ink for battles and defeats, radiant gold ink for victories and truces, imperial sapphire ink for marshal appointments, and classic blue-black chronicler ink for kingdom records.
  - The pip art is completely click-transparent, so selecting cards or clicking ledger rows is never blocked.

## 2026-09-28 — Ledger cards

- The Ledger of Crowns on the Crown tab now shows each entry as its own small card: the tick on the left, what happened on the right. Newest is still on top.

## 2026-09-27 — Selected board province gold rim & ground ring

- The currently selected province on the board and overworld atlas now features a much clearer, vibrant golden visual highlight:
  - **Tabletop Ground Ring**: An illuminated golden ring with corner bracket studs encircles the base of the selected province directly on the tabletop, clearly identifying which tile is active even when inspecting elevated hills and mountains.
  - **Radiant Gold Top Rim**: A brilliant gold rim with sunlit facet glints crowns the elevated plateau of the tile.
  - **Vertical Cliff Struts**: For raised hills, forests, mountains, and holds, vertical golden struts hug the cliff corners, connecting the top plateau down to the ground ring.
- Selection remains illuminated even when you move your mouse to command marches or inspect reports.

## 2026-09-27 — Event cards & 24px omen pip

- World events on the Crown tab now appear as chronicle cards with authentic 24px omen pips:
  - **Comet Pip (24px)**: A blazing celestial star portent cutting across the night sky with streaking fiery tails and astral sparks (seen on tributes and cosmic wonders).
  - **Raven Pip (24px)**: An ominous perched raven with a keen, glinting eye and obsidian plumage, heralding levies of war and dark portents of spoilage.
  - **Harvest Pip (24px)**: An auspicious golden wheat sheaf tied with a crimson ribbon and radiating solar glints, heralding bountiful harvests and timber windfalls.
- The newest event is highlighted at the top, followed by Advisor Mira's counsel, with past events neatly organized in a card grid below.
- All omen pip art is completely click-transparent, ensuring instant, unobstructed button clicks.

## 2026-09-27 — Quest cards & 24px scroll pip

- Quests now appear as royal mandate cards:
  - **Scroll Pip (24px)**: An authentic medieval parchment scroll with roller rods, sepia script, and a signet wax seal. When your quest is fulfilled and ready to claim, the scroll **ignites with warm golden illumination** and shining star sparkles!
  - **Progress Tracking**: A clean progress bar shows completion status (0/1).
  - **Claim Button**: Collect your gold reward with a single, clear button click when the mandate is fulfilled.
- All scroll pip art is completely click-transparent, ensuring instant, unobstructed claiming.

## 2026-09-27 — Diplomacy realm cards & 28px realm crest pip

- The War tab's Odds and Varric diplomacy sections are now unified into dedicated diplomacy realm cards:
  - **Realm Crest Pip (28px)**: Displays each kingdom's authentic heraldic shield. When a realm is hostile or at war, its crest turns **colder** with an icy frost contour and chilly blue-steel sheen, contrasting with the warm emerald or amber glow of peaceful realms.
  - **Stance & Truce Timer**: Clear labels (Friendly, Truce, Wary, Hostile, At war) with a live countdown for active peace treaties.
  - **Diplomatic Opinions**: Displays both their opinion of you and your opinion of them.
  - **Power Balance Odds**: Direct side-by-side power comparison with percentage share, color-coded in green when favored and red when unfavored.
  - **Direct Actions**: Declare war or send gold gifts directly from each kingdom's card.
- All realm crest art is completely click-transparent, ensuring instant, unobstructed button clicks.

## 2026-09-27 — Royal decree cards & 24px wax-seal pip

- Each royal decree on the Crown tab is now presented as a royal proclamation card:
  - **Decree name & blurb**: Clear description of the temporary age-long bonus provided.
  - **Cost breakdown**: Displayed with 16px resource pips. Insufficient funds highlight in red.
  - **Issue command**: Swear the decree with a single click. The card tracks remaining time with a live countdown (`X seconds left`).
  - **24px Wax-Seal Pip**:
    - Stamped with the royal signet matrix and hanging silk ribbon tails.
    - When active, the seal is **lit** with molten amber-gold radiance, a four-pointed star glint on the crown peak, and living candle flicker!
    - When dormant, it displays as deep crimson pressed wax.
- All wax-seal art is completely click-transparent, so swearing decrees is instant and unobstructed.

## 2026-09-27 — Last battle card & 28px clash pip

- The War tab's Last battle section is now a dedicated battle card showing who fought, who triumphed, and an authentic 28px clash pip:
  - **Crossed Blades**: Two crossed forged steel arming swords with gold pommels and a bright clash spark, glowing with green victory light when you win.
  - **Broken Shield**: A shattered, iron-rimmed heater shield cleaved down the center with red embers when you suffer a defeat.
- Read the combat report line, Butcher's bill phase, and expand "Blow by blow" to inspect round-by-round combat events.
- All clash pip art is click-transparent so card inspection and expanding combat details is instantaneous.

## 2026-09-27 — Market offer cards

- Each Market trade on the Kingdom tab is now its own card: what you give, what you get, and a Trade button.
- The button greys out when you cannot pay (or have no Market). The amount you are short on turns red.
- Prices are the same as before.

## 2026-09-24 — War force cards & 24px war chips

- Military operations on the War tab now appear as dedicated tactical force cards:
  - **Incoming hostiles**: Red warband pip with horned barbarian crest and spiked flail, glowing with a menacing red shadow. Sally out your defenders directly from the card.
  - **Scouts in the field**: Twilight cloak pip with spyglass telescope, bordered in blue. Recalling scouts returns them to the hold.
  - **Gathering convoys**: Timber wagon cart pip with tied sacks and spoke wheels, bordered in golden amber. Recalling gathers packs up and hauls goods home.
  - **Garrisons**: Field pavilion tent pip with leaning spear, shield, and lantern, bordered in emerald green.
- Every force card displays destination province coordinates, countdown time to arrival ("posted" or `${seconds}s`), and clear Sally or Recall commands.
- All 24px military chips are completely click-transparent, ensuring instant, unobstructed button clicks and targeting.

## 2026-09-24 — People cards & walker role pips

- People on the Kingdom tab now sit in trade cards with walker role pips:
  - Farmers carry a field hoe and golden wheat sheaf.
  - Woodcutters carry a bearded broadaxe and pine log.
  - Miners carry a quarry pickaxe and stone/ore.
  - Merchants carry a minted royal gold coin with star glints.
- Idle villagers sit peacefully on hay bales, pine logs, or stone blocks, resting until assigned.
- Assigned workers walk with a 2-frame stride, swaying their tools as they walk to their posts.
- All walker pips pass clicks straight through, so posting workers and idling hands is fast and smooth.

## 2026-09-24 — Army cards & 28px culture-kit chips

- Levies and companies on the Army tab now sit in dedicated unit cards:
  - Each card shows the unit's culture-kit icon (militia, spearman, archer, skirmisher, cavalry, knight, champion, siege).
  - Cards show unit power, levy costs, and training duration at a glance.
- Locked units (like cavalry and knights needing Horse lore, or siege needing Siege craft) are greyed out with clear study requirements.
- The unit art is completely click-transparent, so tapping cards to drill companies is instant and reliable.

## 2026-09-24 — Kingdom works & isometric hall chips

- Finished kingdom buildings now sit in tidy work cards, showing their level, location, staffing status, and Demolish/Repair actions.
- Each work card features a 24px isometric hall chip illustrating the building (cottages, farms, lumber camps, quarries, barracks, chapels, etc.):
  - Staffed buildings glow brightly with warm lit windows and active hearth smoke.
  - Unstaffed buildings appear dim and quiet.
  - Scarred buildings show jagged stone crack fractures across the hall.
- All chips are click-transparent, so tapping Demolish or Repair always responds instantly.

## 2026-09-24 — Animated resource ledger & stacked stores

- Food, wood, stone, and gold sit in a carved timber ledger with lively animated icons:
  - Food shows a tied burlap grain sack.
  - Wood shows a felled timber log with tree rings.
  - Stone shows a dressed cubic ashlar block.
  - Gold shows a minted royal coin.
- When the food larder is empty or nearly bare, the grain sack slumps flat to the ground (matching your tired soldiers).
- When any store is completely full, its icon stacks high into towering piles—sacks piled high with wheat, cords of logs, fortress stone piers, and towering coin stacks.
- All icons pass mouse clicks straight through, so hovering cells for vault safety information works seamlessly.

## 2026-09-24 — Inhabited shell & stamped tabs

- The Crown lectern and realm cards glow with faint candle flicker and drifting dust motes, framed in gold.
- Kingdom tabs look like stamped metal plates, with an amber lantern marking whichever tab is active.
- The tutorial primer sits on parchment with a crimson wax seal; "Done with this step" and "Skip primer" remain bold and clear.
- All buttons and controls respond instantly—the atmosphere never gets in the way of clicks.

## 2026-09-24 — Host hunger

- Army tab shows how much food the host eats.
- If the larder is empty, soldiers on the hold look tired. Fill food and they stand up again.

## 2026-09-23 — Eyes on the rim

- Kingdom shows Vision, Watchtowers, and Scout cost.
- Finished rim towers are taller and carry a beacon. Towers still building are scaffolding.

## 2026-09-22 — Walls, scars, incoming

- Kingdom and your home tile show wall ring N/8, open/closed, wall HP, gate HP.
- Rim walls join into a ring. Gate sits in the ring.
- Scarred halls list on Kingdom with Repair (8 stone). Damaged halls look cracked, no chimney smoke.
- War lists incoming columns. Enemies on the board use a red warband, not your own march.
- Posted garrisons list with Recall. Flags with a garrison show a tent.
- Scouts and gathers list with time left. Board meeples differ: cloak, cart, war.
- Resource tiles show stock left (e.g. 12/40). Piles look smaller when empty.
- Treat wounded on Army: 4 food, back as militia in 5 seconds.
- Academy shortens *new* studies by 20%. Lectern buttons show real seconds.
- Market: gold↔stone, food→stone, wood→food, plus older stalls.

## How to play the loop

1. Kingdom — raise cottages, staff farms/camps, pair works, fill stores.
2. Crown — study when a hall and Keep allow it.
3. Army — queue companies, treat wounded, watch upkeep.
4. Board — march, gather, scout, garrison. Columns fight columns, not the whole home army.
5. War — incoming, last fight, decrees.

Live: http://129.153.17.72:8787/ — hard refresh after a deploy.
