// Old-client sunset notice (docs/obsidian/09 Old client sunset.md).
// Served read-only by GET /client/notice so the Godot shell can later show "new client available".
// Edit these values by hand as the sunset moves forward; no game rule lives here and nothing is written.
export const CLIENT_NOTICE = Object.freeze({
  preferred: "desktop",     // the client new players should use
  web: "open",              // "open" | "grace" | "closed" — state of the old web client at /
  downloadUrl: null,        // early-access download page, once it exists
  sunsetDate: null,         // ISO date (YYYY-MM-DD) the web client closes, once announced
  message: "The desktop client is the future of Second Crown. The web game stays open for now.",
});
