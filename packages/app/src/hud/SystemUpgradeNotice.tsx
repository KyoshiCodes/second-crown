import React from "react";
import "./system-upgrade-notice.css";

/** Bump the id when a new announcement should reappear for players who hid the last one. */
export const SYSTEM_UPGRADE_NOTICE_ID = "upgrade-2026-11-30";
const STORAGE_KEY = "sc-notice-hidden";

function readHidden(): boolean {
  try {
    return globalThis.localStorage?.getItem(STORAGE_KEY) === SYSTEM_UPGRADE_NOTICE_ID;
  } catch {
    return false;
  }
}

/** Non-blocking announcement strip at the top of the main page. Presentation only. */
export function SystemUpgradeNotice(props: { initiallyHidden?: boolean }) {
  const [hidden, setHidden] = React.useState(() => props.initiallyHidden ?? readHidden());
  if (hidden) return null;
  const hide = () => {
    try {
      globalThis.localStorage?.setItem(STORAGE_KEY, SYSTEM_UPGRADE_NOTICE_ID);
    } catch {
      /* private mode: hide for this visit only */
    }
    setHidden(true);
  };
  return (
    <div className="sc-upgrade-notice" role="status" aria-live="polite">
      <span className="sc-upgrade-notice-icon" aria-hidden="true">⚒</span>
      <span className="sc-upgrade-notice-text">
        <strong>System upgrade in progress.</strong> You can keep playing; some things may change or briefly misbehave.
      </span>
      <button type="button" className="sc-upgrade-notice-close" onClick={hide} aria-label="Hide upgrade notice" title="Hide">
        ✕
      </button>
    </div>
  );
}
