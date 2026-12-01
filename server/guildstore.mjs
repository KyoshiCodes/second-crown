// Where the guild service keeps its JSON files (DATA_DIR/guild/guild.json, raids.json and stores.json).
// Written whole through a temp file and a rename, so a crash mid-write leaves the last good copy.
// No game rule lives here.

import fs from "node:fs";
import path from "node:path";

/** A store for one text file: read() is the text or null when the file does not exist; write() replaces it. */
export function createTextFileStore(file) {
  return {
    file,
    read() {
      return fs.existsSync(file) ? fs.readFileSync(file, "utf8") : null;
    },
    write(text) {
      fs.mkdirSync(path.dirname(file), { recursive: true });
      const tmp = `${file}.${process.pid}.tmp`;
      try {
        fs.writeFileSync(tmp, text);
        fs.renameSync(tmp, file);
      } finally {
        if (fs.existsSync(tmp)) fs.rmSync(tmp, { force: true });
      }
    },
  };
}

/** A clock that never runs backwards inside one process (the OS clock may be set back). */
export function monotonicClock(read = Date.now) {
  let last = 0;
  return () => (last = Math.max(last, read()));
}
