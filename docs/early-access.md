# Second Crown — desktop client (early access)

> Draft download page. Plain language for players; it can become a web page later. Build steps for the owner are in
> [`godot/shell/README.md` → Early-access Windows build](../godot/shell/README.md#early-access-windows-build).

Last updated 2026-12-04.

## What it is

The **Second Crown desktop client** is the new home of the game. It signs in to the same server and the same account as
the web game at http://129.153.17.72:8787/, so nothing you have there is lost.

Right now it is an **early-access shell**: you can sign in, see your stores, run research, and look around the Bank,
Inventory, Character, Skills, Guild, Quests, Events, Map, and Settings pages. Two styles: **Day** and **Snowy night**.

## Download

**[Download Second Crown for Windows](DOWNLOAD_LINK_PLACEHOLDER)** — `SecondCrownShell-windows.zip`

*(No build is published yet. This link will be filled in when the first early-access build is uploaded.)*

1. Unzip the file into any folder (for example `Documents\Second Crown`). Keep `SecondCrownShell.exe`, `SecondCrownShell.pck`, and `data_SecondCrownShell_windows_x86_64` together in that folder — do not drag the `.exe` out on its own.
2. Double-click **SecondCrownShell.exe**.
3. Windows may say *Windows protected your PC* because the build is not signed yet. Press **More info → Run anyway**.

There is no installer. Your sign-in and settings are saved separately in Windows user data, so unzipping a newer build later keeps them. To uninstall, delete the unzipped folder.

## System requirements

- **Windows 10 or 11, 64-bit.**
- A graphics card with **Vulkan** or **Direct3D 12** support (most PCs from the last ten years). Godot runs the client; you do not need to
  install Godot or .NET.
- About **300 MB** of free disk space.
- An **internet connection** — your hold lives on the server, not on your PC.
- A screen of at least **1280 × 720**.

## First start and signing in with Discord

1. On first start you see **Welcome to Second Crown**. **Live** (`http://129.153.17.72:8787`) is already selected by default — that is the shared playtest server, so you do not need to type an address. Press **Continue to sign in**.
2. Press **Sign in with Discord**. Your web browser opens Discord.
3. Approve the sign-in. The browser shows a short code, such as `K7QF-2M9X`.
4. Back in the client, type the code into the box and press **Use code**. Codes work once and expire after 5 minutes; if you cancel on Discord or a code expires, press **Sign in with Discord** again for a new one.

If you already play the web game with Discord, you land in the **same account**. You can also paste a game token from
the web game, or press **Play as guest**.

To change server later, open **Settings** (gear in the top bar) → **Server**.

## Known limitations

This is **still a shell, not the full game yet.**

- **The hold game loop is not in the desktop client yet.** Building, upgrades, battles, and prestige still happen in the
  web game. Keep playing there; your account is shared.
- **Bank is read-only.** No enrol, list, buy, or cancel yet.
- **Map, Events, Quests, Guild roles, Character stats, and Skills** show previews until the server sends that data.
- **Windows only** for now.
- The build is **not code-signed**, so Windows warns on first run (see above).
- If the server restarts while you are signing in with Discord, start the Discord sign-in again.

Report problems in the playtest Discord.

## The web game is not closing yet

The web game keeps working. When the desktop client can play a full hold, there will be a grace period (about 45 days, counted from the first public build that can play a hold) with an announced end date before the web game closes. Accounts and saves carry over. The full plan is in [Old client sunset](obsidian/09%20Old%20client%20sunset.md).
