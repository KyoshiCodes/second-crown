// How the server is reached: plain HTTP, local HTTPS, or HTTPS through a reverse proxy. Settings only, from env:
//
//   HOST           address to listen on. Default 0.0.0.0 (every interface). Once every client uses the HTTPS address,
//                  set 127.0.0.1 so port 8787 is no longer reachable from the internet in plain HTTP.
//   TRUST_PROXY    on by default: a request that arrives from this machine (127.0.0.1 / ::1, i.e. the reverse proxy)
//                  takes its caller address from the last X-Forwarded-For entry, which the proxy wrote. A request from
//                  anywhere else always uses its socket address, so a player cannot fake the header through port 8787.
//                  TRUST_PROXY=0 turns it off. The address feeds the guest cap and the wrong-code limit; without this,
//                  every player behind the proxy would share one cap.
//   TLS_CERT_FILE / TLS_KEY_FILE   PEM files: the server itself speaks HTTPS (local development, e.g. with mkcert).
//   SECURE_COOKIES=1  mark the Discord login cookie Secure. On by default with TLS or an https PUBLIC_APP_URL.
//
// It never reads or writes a save and never runs the sim.

/** { host, trustProxy } from the environment. */
export function listenOptions(env = process.env) {
  const host = typeof env.HOST === "string" && env.HOST.trim() ? env.HOST.trim() : "0.0.0.0";
  return { host, trustProxy: !(env.TRUST_PROXY === "0" || env.TRUST_PROXY === "false") };
}

/** { cert, key } file paths when both are set, else null. */
export function tlsFiles(env = process.env) {
  const cert = (env.TLS_CERT_FILE || "").trim();
  const key = (env.TLS_KEY_FILE || "").trim();
  return cert && key ? { cert, key } : null;
}

/** True when the browser reaches the server over HTTPS, so cookies may be marked Secure. */
export function secureCookies(env = process.env, tls = tlsFiles(env)) {
  if (env.SECURE_COOKIES === "0") return false;
  if (env.SECURE_COOKIES === "1") return true;
  return Boolean(tls) || /^https:\/\//i.test(env.PUBLIC_APP_URL || "");
}

/** True for a socket address on this machine (where a reverse proxy runs). */
export function isLoopback(address) {
  const a = String(address || "");
  return a === "::1" || a === "127.0.0.1" || a.startsWith("127.") || a.startsWith("::ffff:127.");
}

/** The caller's address. From a loopback peer with trustProxy: the last X-Forwarded-For entry (your proxy's). */
export function clientAddressOf(req, trustProxy) {
  const peer = req.socket?.remoteAddress || "";
  if (trustProxy && isLoopback(peer)) {
    const forwarded = req.headers?.["x-forwarded-for"];
    const last = String(Array.isArray(forwarded) ? forwarded.join(",") : forwarded || "").split(",").map((s) => s.trim()).filter(Boolean).pop();
    if (last) return last;
  }
  return peer;
}
