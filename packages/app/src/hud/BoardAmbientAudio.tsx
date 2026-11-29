import React from "react";
import {
  audioSnapshot,
  type AudioAmbientId,
  type AudioSnapshot,
  type AudioWeatherLayerId,
  type GameState,
} from "@second-crown/sim";
import { setMusicBoardFocus } from "../music";

/** Master ceiling for the whole board audio graph (0.08 -> 0.025 -> 0.01: barely-there room tone). */
export const AMBIENT_MASTER_CEILING = 0.01;
/** Level of the tonal bed inside the master (was 0.45, then 0.18). Kept low so it never reads as a hum. */
export const AMBIENT_BED_GAIN = 0.12;
export const WEATHER_CROSSFADE_SEC = 0.8;
/** Fade-in when the board opens so the bed never slams on. */
export const AMBIENT_FADE_IN_SEC = 2.0;
/** Fade-out before the graph is torn down. */
export const AMBIENT_FADE_OUT_SEC = 0.6;

export type WeatherAudioBranch = Exclude<AudioWeatherLayerId, "clear">;

export const AMBIENT_LOOP_PROFILES: Readonly<
  Record<AudioAmbientId, { primaryHz: number; harmonicHz: number; filterHz: number }>
> = {
  hold_dawn: { primaryHz: 146.83, harmonicHz: 220, filterHz: 420 },
  hold_day: { primaryHz: 130.81, harmonicHz: 196, filterHz: 480 },
  hold_dusk: { primaryHz: 110, harmonicHz: 164.81, filterHz: 360 },
  hold_night: { primaryHz: 98, harmonicHz: 146.83, filterHz: 260 },
};

export const WEATHER_LAYER_PROFILES: Readonly<
  Record<WeatherAudioBranch, { filterType: BiquadFilterType; frequency: number; q: number; gain: number }>
> = {
  rain: { filterType: "bandpass", frequency: 1400, q: 0.9, gain: 0.55 },
  wind: { filterType: "bandpass", frequency: 420, q: 2.2, gain: 0.5 },
  mist: { filterType: "lowpass", frequency: 620, q: 0.7, gain: 0.32 },
};

const WEATHER_BRANCHES: readonly WeatherAudioBranch[] = ["rain", "wind", "mist"];

/**
 * Pure wrapper around `audioSnapshot(state)` with safe guards.
 * Returns `null` when the snapshot is null (`living_audio` off) or state is missing.
 */
export function resolveBoardAudio(state: GameState | null | undefined): AudioSnapshot | null {
  if (!state?.flags) return null;
  return audioSnapshot(state);
}

function defaultCreateContext(): AudioContext | null {
  try {
    const g = globalThis as unknown as {
      AudioContext?: new () => AudioContext;
      webkitAudioContext?: new () => AudioContext;
    };
    const Ctor = g.AudioContext ?? g.webkitAudioContext;
    if (!Ctor) return null;
    return new Ctor();
  } catch {
    return null;
  }
}

function rampParam(param: AudioParam | undefined, target: number, now: number, durationSec: number): void {
  if (!param) return;
  try {
    if (
      typeof param.cancelScheduledValues === "function" &&
      typeof param.setValueAtTime === "function" &&
      typeof param.linearRampToValueAtTime === "function"
    ) {
      param.cancelScheduledValues(now);
      param.setValueAtTime(param.value, now);
      param.linearRampToValueAtTime(target, now + durationSec);
      return;
    }
  } catch {
    /* fallback to direct value assignment */
  }
  param.value = target;
}

function fillDeterministicNoise(data: Float32Array): void {
  // Deterministic LCG PRNG so no Math.random() is needed.
  let seed = 0x517cc1b7;
  for (let i = 0; i < data.length; i++) {
    seed = (Math.imul(seed, 1664525) + 1013904223) | 0;
    data[i] = ((seed >>> 16) / 32768) - 1;
  }
}

export interface BoardAmbientAudioState {
  running: boolean;
  snapshot: AudioSnapshot | null;
  masterGain: number;
  layerGains: Record<WeatherAudioBranch, number>;
}

/**
 * Lightweight Web Audio procedural ambient loop + weather layer crossfader.
 * Uses local synthesis only (no external audio URLs, keys, or heavy deps).
 */
export class BoardAmbientAudioEngine {
  private readonly createContext: () => AudioContext | null;
  private ctx: AudioContext | null = null;
  private masterGainNode: GainNode | null = null;
  private ambientGainNode: GainNode | null = null;
  private ambientFilter: BiquadFilterNode | null = null;
  private primaryOsc: OscillatorNode | null = null;
  private harmonicOsc: OscillatorNode | null = null;
  private noiseSource: AudioBufferSourceNode | null = null;
  private noiseStarted = false;
  private fadingIn = false;
  private layerNodes: Record<WeatherAudioBranch, { filter: BiquadFilterNode; gain: GainNode }> | null = null;

  private running = false;
  private currentSnapshot: AudioSnapshot | null = null;
  private targetMasterGain = 0;
  private targetLayerGains: Record<WeatherAudioBranch, number> = {
    rain: 0,
    wind: 0,
    mist: 0,
  };
  private resumeCleanup: (() => void) | null = null;

  public constructor(opts?: { createContext?: () => AudioContext | null }) {
    this.createContext = opts?.createContext ?? defaultCreateContext;
  }

  public isRunning(): boolean {
    return this.running;
  }

  public getState(): BoardAmbientAudioState {
    return {
      running: this.running,
      snapshot: this.currentSnapshot ? { ...this.currentSnapshot } : null,
      masterGain: this.targetMasterGain,
      layerGains: { ...this.targetLayerGains },
    };
  }

  public sync(snapshot: AudioSnapshot | null): void {
    if (!snapshot) {
      this.stop();
      return;
    }

    const volume = Number.isFinite(snapshot.volume)
      ? Math.min(1, Math.max(0, snapshot.volume))
      : 0;
    // Zero volume means silence: no oscillators running at all.
    if (volume <= 0) {
      this.stop();
      return;
    }
    const normalized: AudioSnapshot = {
      ambient: snapshot.ambient,
      weatherLayer: snapshot.weatherLayer,
      volume,
    };

    if (!this.running && !this.startGraph(normalized)) {
      return;
    }

    const ctx = this.ctx;
    if (!ctx) return;

    this.currentSnapshot = normalized;
    const now = typeof ctx.currentTime === "number" ? ctx.currentTime : 0;

    // Update ambient bed frequencies and warmth filter for the day phase.
    const bed = AMBIENT_LOOP_PROFILES[normalized.ambient] ?? AMBIENT_LOOP_PROFILES.hold_day;
    rampParam(this.primaryOsc?.frequency, bed.primaryHz, now, 0.6);
    rampParam(this.harmonicOsc?.frequency, bed.harmonicHz, now, 0.6);
    rampParam(this.ambientFilter?.frequency, bed.filterHz, now, 0.6);

    // Weather noise only runs when the snapshot carries real weather.
    if (normalized.weatherLayer !== "clear" && !this.noiseStarted && this.noiseSource) {
      try {
        this.noiseSource.start(now);
        this.noiseStarted = true;
      } catch {
        /* ignore */
      }
    }

    // Crossfade weather layer branches (all 0 when "clear").
    for (const branch of WEATHER_BRANCHES) {
      const target =
        normalized.weatherLayer === branch ? WEATHER_LAYER_PROFILES[branch].gain : 0;
      this.targetLayerGains[branch] = target;
      rampParam(this.layerNodes?.[branch].gain.gain, target, now, WEATHER_CROSSFADE_SEC);
    }

    // Respect snapshot volume under a calm master ceiling.
    const nextMaster = volume * AMBIENT_MASTER_CEILING;
    this.targetMasterGain = nextMaster;
    rampParam(this.masterGainNode?.gain, nextMaster, now, this.fadingIn ? AMBIENT_FADE_IN_SEC : 0.35);
    this.fadingIn = false;

    this.ensureResumed(ctx);
  }

  public stop(): void {
    this.clearResumeListeners();
    if (!this.running && !this.ctx) {
      this.resetState();
      return;
    }

    const ctx = this.ctx;
    const master = this.masterGainNode;
    const primaryOsc = this.primaryOsc;
    const harmonicOsc = this.harmonicOsc;
    const noiseSource = this.noiseStarted ? this.noiseSource : null;
    const ambientFilter = this.ambientFilter;
    const ambientGain = this.ambientGainNode;
    const layerNodes = this.layerNodes;
    this.resetState();

    // Short fade-out, then tear the old graph down. A fresh graph may start meanwhile.
    const now = ctx && typeof ctx.currentTime === "number" ? ctx.currentTime : 0;
    rampParam(master?.gain, 0, now, AMBIENT_FADE_OUT_SEC);
    const teardown = () =>
      BoardAmbientAudioEngine.teardownGraph(ctx, master, primaryOsc, harmonicOsc, noiseSource, ambientFilter, ambientGain, layerNodes);
    if (typeof setTimeout === "function") {
      setTimeout(teardown, AMBIENT_FADE_OUT_SEC * 1000 + 50);
    } else {
      teardown();
    }
  }

  private resetState(): void {
    this.ctx = null;
    this.masterGainNode = null;
    this.ambientGainNode = null;
    this.ambientFilter = null;
    this.primaryOsc = null;
    this.harmonicOsc = null;
    this.noiseSource = null;
    this.noiseStarted = false;
    this.fadingIn = false;
    this.layerNodes = null;
    this.running = false;
    this.currentSnapshot = null;
    this.targetMasterGain = 0;
    this.targetLayerGains = { rain: 0, wind: 0, mist: 0 };
  }

  private static teardownGraph(
    ctx: AudioContext | null,
    masterGainNode: GainNode | null,
    primaryOsc: OscillatorNode | null,
    harmonicOsc: OscillatorNode | null,
    noiseSource: AudioBufferSourceNode | null,
    ambientFilter: BiquadFilterNode | null,
    ambientGainNode: GainNode | null,
    layerNodes: Record<WeatherAudioBranch, { filter: BiquadFilterNode; gain: GainNode }> | null
  ): void {
    const stopNode = (node: { stop?: () => void; disconnect?: () => void } | null) => {
      if (!node) return;
      try {
        node.stop?.();
      } catch {
        /* ignore */
      }
      try {
        node.disconnect?.();
      } catch {
        /* ignore */
      }
    };

    stopNode(primaryOsc);
    stopNode(harmonicOsc);
    stopNode(noiseSource);

    try {
      ambientFilter?.disconnect?.();
      ambientGainNode?.disconnect?.();
      if (layerNodes) {
        for (const branch of WEATHER_BRANCHES) {
          layerNodes[branch].filter.disconnect?.();
          layerNodes[branch].gain.disconnect?.();
        }
      }
      masterGainNode?.disconnect?.();
    } catch {
      /* ignore */
    }

    if (ctx) {
      try {
        void ctx.close?.();
      } catch {
        /* ignore */
      }
    }
  }

  private startGraph(initial: AudioSnapshot): boolean {
    const ctx = this.createContext();
    if (!ctx) return false;

    try {
      const masterGain = ctx.createGain();
      masterGain.gain.value = 0;
      masterGain.connect(ctx.destination);

      // Quiet ambient loop: dual harmonic oscillators through a gentle lowpass filter.
      const bed = AMBIENT_LOOP_PROFILES[initial.ambient] ?? AMBIENT_LOOP_PROFILES.hold_day;
      const ambientFilter = ctx.createBiquadFilter();
      ambientFilter.type = "lowpass";
      ambientFilter.frequency.value = bed.filterHz;

      const ambientGain = ctx.createGain();
      ambientGain.gain.value = AMBIENT_BED_GAIN;
      ambientFilter.connect(ambientGain);
      ambientGain.connect(masterGain);

      const primaryOsc = ctx.createOscillator();
      primaryOsc.type = "sine";
      primaryOsc.frequency.value = bed.primaryHz;
      primaryOsc.connect(ambientFilter);
      primaryOsc.start();

      const harmonicOsc = ctx.createOscillator();
      harmonicOsc.type = "triangle";
      harmonicOsc.frequency.value = bed.harmonicHz;
      harmonicOsc.connect(ambientFilter);
      harmonicOsc.start();

      // Looping deterministic noise buffer feeding rain/wind/mist crossfade branches.
      const sampleRate = typeof ctx.sampleRate === "number" && ctx.sampleRate > 0 ? ctx.sampleRate : 44100;
      const buffer = ctx.createBuffer(1, Math.max(1024, Math.floor(sampleRate * 2)), sampleRate);
      if (typeof buffer.getChannelData === "function") {
        fillDeterministicNoise(buffer.getChannelData(0));
      }

      const noiseSource = ctx.createBufferSource();
      noiseSource.buffer = buffer;
      noiseSource.loop = true;

      const rainFilter = ctx.createBiquadFilter();
      const windFilter = ctx.createBiquadFilter();
      const mistFilter = ctx.createBiquadFilter();
      const rainGain = ctx.createGain();
      const windGain = ctx.createGain();
      const mistGain = ctx.createGain();

      const layerNodes: Record<WeatherAudioBranch, { filter: BiquadFilterNode; gain: GainNode }> = {
        rain: { filter: rainFilter, gain: rainGain },
        wind: { filter: windFilter, gain: windGain },
        mist: { filter: mistFilter, gain: mistGain },
      };

      for (const branch of WEATHER_BRANCHES) {
        const prof = WEATHER_LAYER_PROFILES[branch];
        const node = layerNodes[branch];
        node.filter.type = prof.filterType;
        node.filter.frequency.value = prof.frequency;
        if (node.filter.Q) node.filter.Q.value = prof.q;
        node.gain.gain.value = 0;
        noiseSource.connect(node.filter);
        node.filter.connect(node.gain);
        node.gain.connect(masterGain);
      }

      // Noise starts lazily in sync() only when weather is not "clear".

      this.ctx = ctx;
      this.masterGainNode = masterGain;
      this.ambientFilter = ambientFilter;
      this.ambientGainNode = ambientGain;
      this.primaryOsc = primaryOsc;
      this.harmonicOsc = harmonicOsc;
      this.noiseSource = noiseSource;
      this.layerNodes = layerNodes;
      this.noiseStarted = false;
      this.fadingIn = true;
      this.running = true;
      return true;
    } catch {
      try {
        void ctx.close?.();
      } catch {
        /* ignore */
      }
      this.resetState();
      return false;
    }
  }

  private ensureResumed(ctx: AudioContext): void {
    if (ctx.state !== "suspended") {
      this.clearResumeListeners();
      return;
    }

    try {
      const p = ctx.resume?.();
      if (p && typeof p.then === "function") {
        void p.then(() => {
          if (this.ctx === ctx && ctx.state === "running") {
            this.clearResumeListeners();
          }
        }).catch(() => {
          /* autoplay may block until user gesture */
        });
      }
    } catch {
      /* ignore */
    }

    if (this.resumeCleanup || typeof document === "undefined" || typeof document.addEventListener !== "function") {
      return;
    }

    const onGesture = () => {
      if (!this.running || this.ctx !== ctx) {
        this.clearResumeListeners();
        return;
      }
      try {
        void ctx.resume?.().then(() => {
          if (ctx.state === "running") this.clearResumeListeners();
        }).catch(() => {});
      } catch {
        /* ignore */
      }
    };

    document.addEventListener("pointerdown", onGesture, { passive: true });
    document.addEventListener("keydown", onGesture, { passive: true });
    this.resumeCleanup = () => {
      document.removeEventListener("pointerdown", onGesture);
      document.removeEventListener("keydown", onGesture);
    };
  }

  private clearResumeListeners(): void {
    if (this.resumeCleanup) {
      this.resumeCleanup();
      this.resumeCleanup = null;
    }
  }
}

export const boardAmbientAudio = new BoardAmbientAudioEngine();

/**
 * Non-visual board audio bridge reading `audioSnapshot(state)`.
 * Starts/crossfades when non-null and stops cleanly when null, flagged off, or hidden.
 */
export const BoardAudioBridge: React.FC<{
  state: GameState | null | undefined;
  active?: boolean;
  engine?: BoardAmbientAudioEngine;
}> = ({ state, active = true, engine = boardAmbientAudio }) => {
  const snap = active ? resolveBoardAudio(state) : null;
  const ambient = snap?.ambient ?? null;
  const weatherLayer = snap?.weatherLayer ?? null;
  const volume = snap?.volume ?? null;

  React.useEffect(() => {
    if (ambient === null || weatherLayer === null || volume === null) {
      engine.stop();
      return;
    }
    engine.sync({ ambient, weatherLayer, volume });
  }, [ambient, weatherLayer, volume, engine]);

  React.useEffect(() => {
    return () => {
      engine.stop();
    };
  }, [engine]);

  // While the board is focused, the synth music bed drops its low battle drone.
  React.useEffect(() => {
    setMusicBoardFocus(active);
    return () => setMusicBoardFocus(false);
  }, [active]);

  if (!snap) return null;

  return (
    <span
      className="sc-baudio-bridge"
      data-baudio-ambient={snap.ambient}
      data-baudio-weather={snap.weatherLayer}
      data-baudio-volume={snap.volume.toFixed(3)}
      aria-hidden="true"
      style={{ display: "none", pointerEvents: "none" }}
    />
  );
};
