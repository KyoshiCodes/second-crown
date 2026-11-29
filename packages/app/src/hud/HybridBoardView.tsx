import React from "react";
import * as THREE from "three";
import type { HybridBoardSnapshot } from "@second-crown/sim";
import {
  computeHybridBoardBounds,
  computeHybridIsometricCamera,
  computeHybridTileBox,
} from "./hybridBoardModel";
import {
  HYBRID_BASE_LIGHT_RIG,
  computeHybridBuildingPlacements,
  computeHybridFogRange,
  computeHybridLightRig,
  computeHybridWeatherFx,
  hybridSceneKey,
  lerpHex,
  type HybridBuildingInput,
  type HybridBuildingPlacement,
  type HybridLightRig,
  type HybridLightingInput,
  type HybridWeatherFx,
  type HybridWeatherInput,
} from "./hybridBoardLook";
import {
  applyCultureToBuildingColors,
  computeBuildingWindowEmissive,
  computeHybridContactShadow,
  computeHybridTileTint,
  computeHybridVolumetricFog,
  hybridLightRigClose,
  interpolateHybridLightRig,
  resolveHybridCulturePalette,
  type HybridCulturePalette,
  type HybridVolumetricFogSpec,
} from "./hybridBoardPolish";
import "./hybrid-board.css";

const SELECTED_EMISSIVE = 0x5c4314;
const SCAFFOLD_COLOR = 0xc8b48a;
const RAIN_TOP = 4.2;
const RAIN_STREAK = 0.26;

type Disposable = { dispose: () => void };

/** Small seeded PRNG so particle and fog layouts are deterministic every load. */
function seededRandom(seed: number): () => number {
  let s = seed >>> 0 || 1;
  return () => {
    s = (s * 1664525 + 1013904223) >>> 0;
    return s / 0x100000000;
  };
}

function prefersReducedMotion(): boolean {
  try {
    return typeof window !== "undefined" && Boolean(window.matchMedia?.("(prefers-reduced-motion: reduce)").matches);
  } catch {
    return false;
  }
}

/** Triangular prism roof. `lean` makes a one-sided slope. Ridge runs along X. */
function prismRoofGeometry(width: number, depth: number, height: number, lean: boolean): THREE.BufferGeometry {
  const shape = new THREE.Shape();
  shape.moveTo(-depth / 2, 0);
  shape.lineTo(depth / 2, 0);
  shape.lineTo(lean ? -depth / 2 : 0, height);
  shape.closePath();
  const geo = new THREE.ExtrudeGeometry(shape, { depth: width, bevelEnabled: false });
  geo.translate(0, 0, -width / 2);
  geo.rotateY(Math.PI / 2);
  return geo;
}

/** Soft round sprite for mist puffs, built without a DOM canvas. */
function softDotTexture(): THREE.DataTexture {
  const size = 32;
  const data = new Uint8Array(size * size * 4);
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const dx = (x + 0.5) / size - 0.5;
      const dy = (y + 0.5) / size - 0.5;
      const d = Math.min(1, Math.sqrt(dx * dx + dy * dy) * 2);
      const a = Math.round(255 * Math.pow(1 - d, 2));
      const i = (y * size + x) * 4;
      data[i] = 255;
      data[i + 1] = 255;
      data[i + 2] = 255;
      data[i + 3] = a;
    }
  }
  const tex = new THREE.DataTexture(data, size, size, THREE.RGBAFormat);
  tex.needsUpdate = true;
  return tex;
}

/** Soft elliptical ground contact shadow falloff texture, zero DOM canvas. */
function softShadowTexture(): THREE.DataTexture {
  const size = 32;
  const data = new Uint8Array(size * size * 4);
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const dx = ((x + 0.5) / size - 0.5) * 2;
      const dy = ((y + 0.5) / size - 0.5) * 2;
      const d = Math.min(1, Math.sqrt(dx * dx + dy * dy));
      const a = Math.round(255 * Math.pow(1 - d, 1.8));
      const i = (y * size + x) * 4;
      data[i] = 12;
      data[i + 1] = 10;
      data[i + 2] = 8;
      data[i + 3] = a;
    }
  }
  const tex = new THREE.DataTexture(data, size, size, THREE.RGBAFormat);
  tex.needsUpdate = true;
  return tex;
}

/** Soft multi-lobe volumetric mist veil texture for calm drifting cloud strata. */
function softCloudVeilTexture(): THREE.DataTexture {
  const size = 64;
  const data = new Uint8Array(size * size * 4);
  const lobes = [
    { cx: 0.34, cy: 0.42, rx: 0.28, ry: 0.22, w: 0.9 },
    { cx: 0.62, cy: 0.36, rx: 0.26, ry: 0.2, w: 0.8 },
    { cx: 0.48, cy: 0.6, rx: 0.32, ry: 0.24, w: 0.95 },
    { cx: 0.72, cy: 0.62, rx: 0.22, ry: 0.18, w: 0.7 },
    { cx: 0.24, cy: 0.64, rx: 0.2, ry: 0.17, w: 0.65 },
  ];
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const u = (x + 0.5) / size;
      const v = (y + 0.5) / size;
      let acc = 0;
      for (const l of lobes) {
        const dx = (u - l.cx) / l.rx;
        const dy = (v - l.cy) / l.ry;
        const d2 = dx * dx + dy * dy;
        if (d2 < 1) acc = Math.max(acc, (1 - d2) * (1 - d2) * l.w);
      }
      const edgeFade = Math.min(1, u * 4, (1 - u) * 4, v * 4, (1 - v) * 4);
      const a = Math.round(255 * Math.min(1, acc) * edgeFade);
      const i = (y * size + x) * 4;
      data[i] = 255;
      data[i + 1] = 255;
      data[i + 2] = 255;
      data[i + 3] = a;
    }
  }
  const tex = new THREE.DataTexture(data, size, size, THREE.RGBAFormat);
  tex.needsUpdate = true;
  return tex;
}

/**
 * Builds one polished low-poly building group whose origin sits cleanly on its tile top:
 * grounded contact shadow, culture-kit color cues, stone/timber foundation plinth, and
 * readable low-poly roof & architectural silhouettes.
 */
function buildBuildingGroup(
  p: HybridBuildingPlacement,
  culture: HybridCulturePalette,
  shadowTex: THREE.DataTexture,
  disposables: Disposable[],
  pickables: THREE.Mesh[],
  windowMats: THREE.MeshLambertMaterial[],
): THREE.Group {
  const s = p.shape;
  const pal = applyCultureToBuildingColors(s, culture);
  const group = new THREE.Group();

  const add = (
    geo: THREE.BufferGeometry,
    color: number,
    x: number,
    y: number,
    z: number,
    pickable = true,
  ) => {
    const mat = new THREE.MeshLambertMaterial({ color, flatShading: true });
    const mesh = new THREE.Mesh(geo, mat);
    mesh.position.set(x, y, z);
    mesh.userData = { provinceId: p.provinceId, buildingId: p.id };
    group.add(mesh);
    if (pickable) pickables.push(mesh);
    disposables.push(geo, mat);
    return { mesh, mat };
  };

  // Soft ground contact shadow directly beneath building footprint (non-pickable)
  const shadow = computeHybridContactShadow(s, p.underConstruction);
  const shadowGeo = new THREE.PlaneGeometry(shadow.width, shadow.depth);
  shadowGeo.rotateX(-Math.PI / 2);
  const shadowMat = new THREE.MeshBasicMaterial({
    map: shadowTex,
    transparent: true,
    opacity: shadow.opacity,
    depthWrite: false,
  });
  const shadowMesh = new THREE.Mesh(shadowGeo, shadowMat);
  shadowMesh.position.set(0, 0.004, s.kind === "farm" ? 0.06 : 0);
  shadowMesh.renderOrder = 2;
  group.add(shadowMesh);
  disposables.push(shadowGeo, shadowMat);

  const plinthH = p.underConstruction ? 0.016 : 0.028;
  const bodyH = p.underConstruction ? s.bodyH * 0.5 : s.bodyH;
  const bodyColor = p.underConstruction ? lerpHex(pal.bodyColor, SCAFFOLD_COLOR, 0.55) : pal.bodyColor;

  // Grounded stone/timber plinth
  add(
    new THREE.BoxGeometry(s.bodyW + 0.036, plinthH, s.bodyD + 0.036),
    pal.plinthColor,
    0,
    plinthH / 2,
    0,
  );

  // Main body massing
  add(new THREE.BoxGeometry(s.bodyW, bodyH, s.bodyD), bodyColor, 0, plinthH + bodyH / 2, 0);

  if (p.underConstruction) {
    // Corner scaffold posts + horizontal tie beam until construction finishes
    const postH = s.bodyH * 0.92;
    for (const [sx, sz] of [[-1, -1], [1, -1], [-1, 1], [1, 1]] as const) {
      add(
        new THREE.BoxGeometry(0.022, postH, 0.022),
        SCAFFOLD_COLOR,
        (sx * s.bodyW) / 2,
        plinthH + postH / 2,
        (sz * s.bodyD) / 2,
      );
    }
    add(
      new THREE.BoxGeometry(s.bodyW + 0.02, 0.016, 0.016),
      SCAFFOLD_COLOR,
      0,
      plinthH + postH * 0.72,
      s.bodyD / 2,
    );
    add(
      new THREE.BoxGeometry(0.016, 0.016, s.bodyD + 0.02),
      SCAFFOLD_COLOR,
      s.bodyW / 2,
      plinthH + postH * 0.72,
      0,
    );
  } else {
    const roofBaseY = plinthH + bodyH;

    // Refined overhanging roof forms with ridge beams & eave collars
    if (s.roof === "gable") {
      const roofW = s.bodyW * 1.12;
      const roofD = s.bodyD * 1.18;
      add(prismRoofGeometry(roofW, roofD, s.roofH, false), pal.roofColor, 0, roofBaseY, 0);
      add(
        new THREE.BoxGeometry(roofW + 0.02, 0.022, 0.03),
        pal.trimColor,
        0,
        roofBaseY + s.roofH - 0.005,
        0,
      );
      add(
        new THREE.BoxGeometry(s.bodyW * 1.06, 0.018, s.bodyD * 1.06),
        pal.trimColor,
        0,
        roofBaseY - 0.004,
        0,
      );
    } else if (s.roof === "lean") {
      const roofW = s.bodyW * 1.1;
      const roofD = s.bodyD * 1.18;
      add(prismRoofGeometry(roofW, roofD, s.roofH, true), pal.roofColor, 0, roofBaseY, 0);
      add(
        new THREE.BoxGeometry(roofW + 0.015, 0.02, 0.026),
        pal.trimColor,
        0,
        roofBaseY + s.roofH - 0.006,
        -roofD / 2 + 0.015,
      );
      // Four timber corner posts framing open lumber shed
      for (const [sx, sz] of [[-1, -1], [1, -1], [-1, 1], [1, 1]] as const) {
        add(
          new THREE.BoxGeometry(0.026, bodyH + 0.01, 0.026),
          pal.trimColor,
          sx * (s.bodyW * 0.48),
          plinthH + bodyH / 2,
          sz * (s.bodyD * 0.48),
        );
      }
    } else if (s.roof === "pyramid") {
      const collarW = s.bodyW * 1.08;
      const collarD = s.bodyD * 1.08;
      add(new THREE.BoxGeometry(collarW, 0.022, collarD), pal.trimColor, 0, roofBaseY + 0.005, 0);
      const cone = new THREE.ConeGeometry(Math.max(s.bodyW, s.bodyD) * 0.78, s.roofH, 4);
      cone.rotateY(Math.PI / 4);
      add(cone, pal.roofColor, 0, roofBaseY + 0.014 + s.roofH / 2, 0);
      add(new THREE.BoxGeometry(0.032, 0.04, 0.032), pal.bannerColor, 0, roofBaseY + s.roofH + 0.02, 0);
    }

    // Building-specific architectural details
    if (s.kind === "cottage") {
      // Low-poly stone chimney & small warm hearth window pane
      add(
        new THREE.BoxGeometry(0.048, s.roofH * 0.85, 0.048),
        pal.extraColor,
        s.bodyW * 0.24,
        roofBaseY + s.roofH * 0.56,
        -s.bodyD * 0.14,
      );
      const win = add(
        new THREE.BoxGeometry(0.055, 0.048, 0.012),
        0x3a2e22,
        0,
        plinthH + bodyH * 0.56,
        s.bodyD / 2 + 0.004,
      );
      win.mat.emissive.setHex(pal.windowGlowColor);
      win.mat.emissiveIntensity = 0;
      windowMats.push(win.mat);
    } else if (s.kind === "generic") {
      // Recessed timber door on generic outpost/hall
      add(
        new THREE.BoxGeometry(0.06, bodyH * 0.54, 0.012),
        pal.trimColor,
        0,
        plinthH + bodyH * 0.27,
        s.bodyD / 2 + 0.004,
      );
    } else if (s.extra === "field") {
      // Furrow strips beside the barn + small hay bale
      for (let i = 0; i < 3; i++) {
        const c = i % 2 === 0 ? pal.extraColor : lerpHex(pal.extraColor, 0x4f6b2a, 0.48);
        add(new THREE.BoxGeometry(s.bodyW * 0.9, 0.022, 0.05), c, 0, 0.011, s.bodyD / 2 + 0.065 + i * 0.056);
      }
      add(new THREE.BoxGeometry(0.06, 0.048, 0.05), pal.roofColor, -s.bodyW * 0.34, 0.024, -s.bodyD / 2 - 0.045);
    } else if (s.extra === "logs") {
      for (let i = 0; i < 3; i++) {
        const log = new THREE.CylinderGeometry(0.028, 0.028, 0.2, 6);
        log.rotateX(Math.PI / 2);
        const row = i < 2 ? 0 : 1;
        const x = s.bodyW / 2 + 0.062 + (row === 0 ? (i - 0.5) * 0.058 : 0);
        add(log, pal.extraColor, x, 0.028 + row * 0.05, 0);
      }
      // Chopping stump beside log pile
      const stump = new THREE.CylinderGeometry(0.03, 0.036, 0.042, 6);
      add(stump, pal.trimColor, -s.bodyW / 2 - 0.055, 0.021, 0.04);
    } else if (s.extra === "steps") {
      // Cut-stone benches + dark quarry pit floor + small A-frame timber hoist
      add(new THREE.BoxGeometry(s.bodyW * 0.72, 0.014, s.bodyD * 0.52), 0x262930, 0.06, plinthH + bodyH + 0.002, 0.06);
      add(new THREE.BoxGeometry(s.bodyW * 0.66, s.bodyH, s.bodyD * 0.66), pal.extraColor, -s.bodyW * 0.1, plinthH + s.bodyH * 1.5, -s.bodyD * 0.1);
      add(new THREE.BoxGeometry(s.bodyW * 0.32, s.bodyH * 0.82, s.bodyD * 0.32), pal.trimColor, -s.bodyW * 0.18, plinthH + s.bodyH * 2.4, -s.bodyD * 0.18);
      // Low-poly timber hoist post & crossarm using culture timber cue
      add(new THREE.BoxGeometry(0.022, 0.18, 0.022), pal.trimColor, s.bodyW * 0.22, plinthH + bodyH + 0.09, -s.bodyD * 0.08);
      add(new THREE.BoxGeometry(0.11, 0.02, 0.02), pal.trimColor, s.bodyW * 0.18, plinthH + bodyH + 0.175, -s.bodyD * 0.08);
    } else if (s.extra === "merlons") {
      // Flared base skirt, corbelled parapet collar, 8 merlons, arched gate, glowing keep slit & culture banner
      add(new THREE.BoxGeometry(s.bodyW + 0.05, 0.08, s.bodyD + 0.05), pal.plinthColor, 0, plinthH + 0.04, 0);
      add(new THREE.BoxGeometry(s.bodyW + 0.044, 0.038, s.bodyD + 0.044), pal.trimColor, 0, roofBaseY - 0.015, 0);
      const m = 0.072;
      const edge = s.bodyW / 2 - m / 2 + 0.01;
      for (const [mx, mz] of [
        [-edge, -edge], [edge, -edge], [-edge, edge], [edge, edge],
        [0, -edge], [0, edge], [-edge, 0], [edge, 0],
      ] as const) {
        add(new THREE.BoxGeometry(m, m * 0.95, m), pal.extraColor, mx, roofBaseY + m * 0.48, mz);
      }
      // Gate portal + warm arrow slit
      add(new THREE.BoxGeometry(0.082, 0.13, 0.018), pal.plinthColor, 0, plinthH + 0.065, s.bodyD / 2 + 0.012);
      const slit = add(new THREE.BoxGeometry(0.032, 0.068, 0.012), 0x2a241d, 0, plinthH + bodyH * 0.62, s.bodyD / 2 + 0.005);
      slit.mat.emissive.setHex(pal.windowGlowColor);
      slit.mat.emissiveIntensity = 0;
      windowMats.push(slit.mat);
      // Flagpole + culture-kit tabard pennant
      add(new THREE.BoxGeometry(0.016, 0.24, 0.016), 0x3b3127, 0, roofBaseY + 0.12, 0);
      add(new THREE.BoxGeometry(0.125, 0.068, 0.012), pal.bannerColor, 0.062, roofBaseY + 0.198, 0);
    }
  }

  group.position.set(p.x, p.y, p.z);
  group.scale.setScalar(p.scale);
  return group;
}

interface Atmosphere {
  apply: (
    rig: HybridLightRig,
    fx: HybridWeatherFx,
    volFog: HybridVolumetricFogSpec,
    windowEmissive: number,
  ) => void;
}

/**
 * Flagged client-only Three.js locked isometric view of `hybridBoardSnapshot`.
 * Draws terrain tiles, polished culture-tinted low-poly buildings with contact
 * shadows, and smooth day-phase lighting, volumetric fog, and rain/mist particles.
 * Presentation only. Maps clicks back to province IDs via Three.js Raycaster.
 */
export const HybridBoardView: React.FC<{
  snapshot: HybridBoardSnapshot;
  /** Board buildings (usually `state.buildings`). Only the player's are drawn. */
  buildings?: readonly HybridBuildingInput[] | null;
  /** `lightingSnapshot(state)`; null with living_lighting off. */
  lighting?: HybridLightingInput | null;
  /** `weatherParticleSnapshot(state)`; null with living_weather_particles off. */
  weather?: HybridWeatherInput | null;
  /** Active player culture ID (`playerCultureId(state)`) for color cues. */
  cultureId?: string | null;
  selectedId?: string | null;
  onSelectProvince?: (id: string) => void;
}> = ({
  snapshot,
  buildings = null,
  lighting = null,
  weather = null,
  cultureId = null,
  selectedId = null,
  onSelectProvince,
}) => {
  const hostRef = React.useRef<HTMLDivElement | null>(null);
  const [webglUnavailable, setWebglUnavailable] = React.useState(false);

  const onSelectRef = React.useRef(onSelectProvince);
  onSelectRef.current = onSelectProvince;

  const selectedRef = React.useRef(selectedId);
  selectedRef.current = selectedId;

  const snapshotRef = React.useRef(snapshot);
  snapshotRef.current = snapshot;
  const buildingsRef = React.useRef(buildings);
  buildingsRef.current = buildings;

  const culturePalette = resolveHybridCulturePalette(cultureId);
  const cultureRef = React.useRef(culturePalette);
  cultureRef.current = culturePalette;

  const rig = computeHybridLightRig(lighting);
  const fx = computeHybridWeatherFx(weather);
  const volFog = computeHybridVolumetricFog(lighting, weather);
  const windowEmissive = computeBuildingWindowEmissive(lighting);

  const rigRef = React.useRef(rig);
  rigRef.current = rig;
  const fxRef = React.useRef(fx);
  fxRef.current = fx;
  const volFogRef = React.useRef(volFog);
  volFogRef.current = volFog;
  const windowEmissiveRef = React.useRef(windowEmissive);
  windowEmissiveRef.current = windowEmissive;

  // Rebuild static scene only when tiles, buildings, or culture change.
  const sceneKey = `${hybridSceneKey(snapshot.provinces, buildings)}#${culturePalette.id}`;
  const rigKey = JSON.stringify(rig);
  const fxKey = JSON.stringify(fx);
  const volKey = JSON.stringify(volFog);

  const meshByIdRef = React.useRef<Map<string, THREE.Mesh>>(new Map());
  const renderSceneRef = React.useRef<(() => void) | null>(null);
  const atmosphereRef = React.useRef<Atmosphere | null>(null);

  React.useEffect(() => {
    const host = hostRef.current;
    if (!host) return;
    const snap = snapshotRef.current;

    let renderer: THREE.WebGLRenderer;
    try {
      renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true });
    } catch {
      setWebglUnavailable(true);
      return;
    }

    setWebglUnavailable(false);
    const width = Math.max(1, host.clientWidth || 560);
    const height = Math.max(1, host.clientHeight || 360);
    renderer.setPixelRatio(Math.min(2, window.devicePixelRatio || 1));
    renderer.setSize(width, height, false);
    host.appendChild(renderer.domElement);

    const scene = new THREE.Scene();
    const bounds = computeHybridBoardBounds(snap.provinces);
    const camSpec = computeHybridIsometricCamera(bounds, width / height);
    const camera = new THREE.OrthographicCamera(
      camSpec.left,
      camSpec.right,
      camSpec.top,
      camSpec.bottom,
      camSpec.near,
      camSpec.far,
    );
    camera.position.set(camSpec.position[0], camSpec.position[1], camSpec.position[2]);
    camera.lookAt(camSpec.target[0], camSpec.target[1], camSpec.target[2]);
    const cameraDistance = Math.hypot(camSpec.position[0], camSpec.position[1], camSpec.position[2]);
    const boardRadius = Math.hypot(bounds.width, bounds.height) / 2 + 1;

    const base = HYBRID_BASE_LIGHT_RIG;
    const ambientLight = new THREE.AmbientLight(base.ambientColor, base.ambientIntensity);
    scene.add(ambientLight);
    const hemiLight = new THREE.HemisphereLight(base.hemiSky, base.hemiGround, base.hemiIntensity);
    scene.add(hemiLight);
    const dirLight = new THREE.DirectionalLight(base.dirColor, base.dirIntensity);
    dirLight.position.set(base.dirPosition[0], base.dirPosition[1], base.dirPosition[2]);
    scene.add(dirLight);

    const disposables: Disposable[] = [];

    // Ground plinth under the province tiles
    const plinthGeo = new THREE.BoxGeometry(bounds.width + 0.6, 0.25, bounds.height + 0.6);
    const plinthMat = new THREE.MeshLambertMaterial({ color: 0x18130e });
    const plinth = new THREE.Mesh(plinthGeo, plinthMat);
    plinth.position.set(0, -0.14, 0);
    scene.add(plinth);
    disposables.push(plinthGeo, plinthMat);

    const pickables: THREE.Mesh[] = [];
    const meshById = new Map<string, THREE.Mesh>();
    const windowMats: THREE.MeshLambertMaterial[] = [];

    for (const p of snap.provinces) {
      const box = computeHybridTileBox(p, bounds);
      const shadedColor = computeHybridTileTint(box.color, p.x, p.y);
      const geo = new THREE.BoxGeometry(box.width, box.tileHeight, box.depth);
      const mat = new THREE.MeshLambertMaterial({
        color: shadedColor,
        emissive: p.id === selectedRef.current ? SELECTED_EMISSIVE : 0x000000,
      });
      const mesh = new THREE.Mesh(geo, mat);
      mesh.position.set(box.x, box.y, box.z);
      mesh.userData = { provinceId: p.id };
      scene.add(mesh);
      pickables.push(mesh);
      meshById.set(p.id, mesh);
      disposables.push(geo, mat);
    }

    const shadowTex = softShadowTexture();
    const mistTexture = softDotTexture();
    const cloudTexture = softCloudVeilTexture();
    disposables.push(shadowTex, mistTexture, cloudTexture);

    // Low-poly buildings on top of their tiles with ground contact shadows & culture cues.
    for (const placement of computeHybridBuildingPlacements(snap.provinces, buildingsRef.current, bounds)) {
      scene.add(buildBuildingGroup(placement, cultureRef.current, shadowTex, disposables, pickables, windowMats));
    }

    meshByIdRef.current = meshById;
    const renderNow = () => {
      renderer.render(scene, camera);
    };
    renderSceneRef.current = renderNow;

    // --- Smooth atmosphere, volumetric fog strata, and weather particles ---
    const reducedMotion = prefersReducedMotion();
    let particles: THREE.LineSegments | THREE.Points | null = null;
    let particleDisposables: Disposable[] = [];
    let particleFx: HybridWeatherFx | null = null;

    interface VolFogLayer {
      mesh: THREE.Mesh;
      mat: THREE.MeshBasicMaterial;
      speedFactor: number;
      zShiftFactor: number;
    }
    let volLayers: VolFogLayer[] = [];
    let volDisposables: Disposable[] = [];
    let volSpec: HybridVolumetricFogSpec | null = null;

    let currentRig: HybridLightRig = rigRef.current;
    let targetRig: HybridLightRig = rigRef.current;
    let currentFogColor = fxRef.current.fogColor;
    let targetFogColor = fxRef.current.fogColor;
    let currentFogAmount = fxRef.current.fogAmount;
    let targetFogAmount = fxRef.current.fogAmount;
    let currentWindowEmissive = windowEmissiveRef.current;
    let targetWindowEmissive = windowEmissiveRef.current;
    let hasAppliedOnce = false;

    let raf = 0;
    let lastT = 0;

    const spanX = bounds.width + 1.5;
    const spanZ = bounds.height + 1.5;

    const applyRigImmediate = (r: HybridLightRig, fColor: number, fAmount: number, winGlow: number) => {
      ambientLight.color.setHex(r.ambientColor);
      ambientLight.intensity = r.ambientIntensity;
      hemiLight.color.setHex(r.hemiSky);
      hemiLight.groundColor.setHex(r.hemiGround);
      hemiLight.intensity = r.hemiIntensity;
      dirLight.color.setHex(r.dirColor);
      dirLight.intensity = r.dirIntensity;
      dirLight.position.set(r.dirPosition[0], r.dirPosition[1], r.dirPosition[2]);

      const range = computeHybridFogRange(cameraDistance, boardRadius, fAmount);
      scene.fog = range ? new THREE.Fog(fColor, range.near, range.far) : null;

      for (const m of windowMats) {
        m.emissiveIntensity = winGlow;
      }
    };

    const clearParticles = () => {
      if (particles) scene.remove(particles);
      for (const d of particleDisposables) d.dispose();
      particles = null;
      particleDisposables = [];
      particleFx = null;
    };

    const clearVolumetricFog = () => {
      for (const layer of volLayers) scene.remove(layer.mesh);
      for (const d of volDisposables) d.dispose();
      volLayers = [];
      volDisposables = [];
      volSpec = null;
    };

    const buildParticles = (f: HybridWeatherFx) => {
      clearParticles();
      if (f.kind === "none" || f.particleCount <= 0) return;
      const rand = seededRandom(f.kind === "rain" ? 7 : 11);
      if (f.kind === "rain") {
        const pos = new Float32Array(f.particleCount * 6);
        for (let i = 0; i < f.particleCount; i++) {
          const x = (rand() - 0.5) * spanX;
          const z = (rand() - 0.5) * spanZ;
          const y = rand() * RAIN_TOP + RAIN_STREAK;
          const streak = RAIN_STREAK * (0.85 + rand() * 0.45);
          pos.set([x, y, z, x + 0.045, y - streak, z + 0.03], i * 6);
        }
        const geo = new THREE.BufferGeometry();
        geo.setAttribute("position", new THREE.BufferAttribute(pos, 3));
        const mat = new THREE.LineBasicMaterial({
          color: f.particleColor,
          transparent: true,
          opacity: f.particleOpacity,
          depthWrite: false,
          fog: false,
        });
        particles = new THREE.LineSegments(geo, mat);
        particleDisposables = [geo, mat];
      } else {
        const pos = new Float32Array(f.particleCount * 3);
        for (let i = 0; i < f.particleCount; i++) {
          pos.set([(rand() - 0.5) * spanX, 0.35 + rand() * 1.3, (rand() - 0.5) * spanZ], i * 3);
        }
        const geo = new THREE.BufferGeometry();
        geo.setAttribute("position", new THREE.BufferAttribute(pos, 3));
        const mat = new THREE.PointsMaterial({
          color: f.particleColor,
          size: 56,
          sizeAttenuation: false,
          map: mistTexture,
          transparent: true,
          opacity: f.particleOpacity,
          depthWrite: false,
          fog: false,
        });
        particles = new THREE.Points(geo, mat);
        particleDisposables = [geo, mat];
      }
      particles.renderOrder = 10;
      scene.add(particles);
      particleFx = f;
    };

    const buildVolumetricFog = (spec: HybridVolumetricFogSpec) => {
      clearVolumetricFog();
      if (!spec.enabled || spec.layerCount <= 0 || spec.opacity <= 0) return;
      const count = spec.layerCount;
      for (let i = 0; i < count; i++) {
        const geo = new THREE.PlaneGeometry(spanX * 1.05, spanZ * 1.05);
        geo.rotateX(-Math.PI / 2);
        const layerOpacity = Number((spec.opacity * (1 - i * 0.16)).toFixed(3));
        const mat = new THREE.MeshBasicMaterial({
          color: spec.color,
          map: cloudTexture,
          transparent: true,
          opacity: layerOpacity,
          depthWrite: false,
          fog: false,
        });
        const mesh = new THREE.Mesh(geo, mat);
        mesh.position.set(
          (i - (count - 1) / 2) * 0.45,
          spec.baseY + i * 0.28,
          (i % 2 === 0 ? -0.35 : 0.35),
        );
        mesh.renderOrder = 6 + i;
        scene.add(mesh);
        volLayers.push({
          mesh,
          mat,
          speedFactor: 0.75 + i * 0.32,
          zShiftFactor: i % 2 === 0 ? 0.18 : -0.18,
        });
        volDisposables.push(geo, mat);
      }
      volSpec = spec;
    };

    const stepParticles = (dt: number) => {
      if (!particles || !particleFx) return;
      const attr = particles.geometry.getAttribute("position") as THREE.BufferAttribute;
      const a = attr.array as Float32Array;
      if (particleFx.kind === "rain") {
        const dy = particleFx.speed * dt;
        const dx = dy * 0.12;
        for (let i = 0; i < a.length; i += 6) {
          a[i] += dx;
          a[i + 1] -= dy;
          a[i + 3] += dx;
          a[i + 4] -= dy;
          if (a[i + 4] < 0) {
            a[i + 1] += RAIN_TOP;
            a[i + 4] += RAIN_TOP;
            if (a[i] > spanX / 2) {
              a[i] -= spanX;
              a[i + 3] -= spanX;
            }
          }
        }
      } else {
        const dx = particleFx.speed * dt;
        for (let i = 0; i < a.length; i += 3) {
          a[i] += dx;
          if (a[i] > spanX / 2) a[i] -= spanX;
        }
      }
      attr.needsUpdate = true;
    };

    const stepVolumetricFog = (dt: number) => {
      if (!volSpec || volLayers.length === 0 || volSpec.driftSpeed <= 0) return;
      for (const layer of volLayers) {
        layer.mesh.position.x += volSpec.driftSpeed * layer.speedFactor * dt;
        layer.mesh.position.z += volSpec.driftSpeed * layer.zShiftFactor * dt;
        if (layer.mesh.position.x > 1.8) layer.mesh.position.x -= 3.6;
        if (layer.mesh.position.z > 1.2) layer.mesh.position.z -= 2.4;
        else if (layer.mesh.position.z < -1.2) layer.mesh.position.z += 2.4;
      }
    };

    const needsAnimation = (): boolean => {
      if (reducedMotion) return false;
      if (particles !== null || volLayers.length > 0) return true;
      if (!hybridLightRigClose(currentRig, targetRig)) return true;
      if (Math.abs(currentFogAmount - targetFogAmount) > 0.004) return true;
      if (Math.abs(currentWindowEmissive - targetWindowEmissive) > 0.008) return true;
      return false;
    };

    const ensureLoop = () => {
      if (!raf && needsAnimation()) {
        lastT = 0;
        raf = requestAnimationFrame(loop);
      }
    };

    const loop = (t: number) => {
      const dt = lastT ? Math.min(0.05, (t - lastT) / 1000) : 0.016;
      lastT = t;

      // Smooth day-phase and weather lighting interpolation
      const blend = Math.min(1, 1 - Math.exp(-dt * 4.2));
      if (!hybridLightRigClose(currentRig, targetRig)) {
        currentRig = interpolateHybridLightRig(currentRig, targetRig, blend);
      } else {
        currentRig = targetRig;
      }
      currentFogAmount += (targetFogAmount - currentFogAmount) * blend;
      currentFogColor = lerpHex(currentFogColor, targetFogColor, blend);
      currentWindowEmissive += (targetWindowEmissive - currentWindowEmissive) * blend;
      applyRigImmediate(currentRig, currentFogColor, currentFogAmount, currentWindowEmissive);

      stepParticles(dt);
      stepVolumetricFog(dt);
      renderNow();

      if (needsAnimation()) {
        raf = requestAnimationFrame(loop);
      } else {
        raf = 0;
      }
    };

    let appliedFxKey = "";
    let appliedVolKey = "";
    atmosphereRef.current = {
      apply: (r, f, vf, winGlow) => {
        targetRig = r;
        targetFogColor = f.fogColor;
        targetFogAmount = f.fogAmount;
        targetWindowEmissive = winGlow;

        if (!hasAppliedOnce || reducedMotion) {
          hasAppliedOnce = true;
          currentRig = r;
          currentFogColor = f.fogColor;
          currentFogAmount = f.fogAmount;
          currentWindowEmissive = winGlow;
          applyRigImmediate(currentRig, currentFogColor, currentFogAmount, currentWindowEmissive);
        }

        const nextFxKey = JSON.stringify(f);
        if (nextFxKey !== appliedFxKey) {
          appliedFxKey = nextFxKey;
          buildParticles(f);
        }

        const nextVolKey = JSON.stringify(vf);
        if (nextVolKey !== appliedVolKey) {
          appliedVolKey = nextVolKey;
          buildVolumetricFog(vf);
        }

        if (needsAnimation()) {
          ensureLoop();
        } else {
          if (raf) cancelAnimationFrame(raf);
          raf = 0;
          renderNow();
        }
      },
    };
    atmosphereRef.current.apply(
      rigRef.current,
      fxRef.current,
      volFogRef.current,
      windowEmissiveRef.current,
    );

    const raycaster = new THREE.Raycaster();
    const pointer = new THREE.Vector2();

    const onClick = (ev: MouseEvent) => {
      const rect = renderer.domElement.getBoundingClientRect();
      if (rect.width <= 0 || rect.height <= 0) return;
      pointer.x = ((ev.clientX - rect.left) / rect.width) * 2 - 1;
      pointer.y = -((ev.clientY - rect.top) / rect.height) * 2 + 1;
      raycaster.setFromCamera(pointer, camera);
      const hits = raycaster.intersectObjects(pickables, false);
      const hitId = hits[0]?.object?.userData?.provinceId;
      if (typeof hitId === "string") {
        onSelectRef.current?.(hitId);
      }
    };
    renderer.domElement.addEventListener("click", onClick);

    const onResize = () => {
      const w = Math.max(1, host.clientWidth || 560);
      const h = Math.max(1, host.clientHeight || 360);
      const nextCam = computeHybridIsometricCamera(bounds, w / h);
      camera.left = nextCam.left;
      camera.right = nextCam.right;
      camera.top = nextCam.top;
      camera.bottom = nextCam.bottom;
      camera.updateProjectionMatrix();
      renderer.setSize(w, h, false);
      renderNow();
    };

    let ro: ResizeObserver | null = null;
    if (typeof ResizeObserver === "function") {
      ro = new ResizeObserver(onResize);
      ro.observe(host);
    } else {
      window.addEventListener("resize", onResize);
    }

    return () => {
      if (raf) cancelAnimationFrame(raf);
      raf = 0;
      clearParticles();
      clearVolumetricFog();
      atmosphereRef.current = null;
      renderSceneRef.current = null;
      meshByIdRef.current = new Map();
      renderer.domElement.removeEventListener("click", onClick);
      if (ro) ro.disconnect();
      else window.removeEventListener("resize", onResize);
      for (const item of disposables) item.dispose();
      renderer.dispose();
      if (renderer.domElement.parentNode === host) {
        host.removeChild(renderer.domElement);
      }
    };
  }, [sceneKey]);

  // Day/night, weather, volumetric fog, and hearth glow retint smoothly without rebuilding geometry.
  React.useEffect(() => {
    atmosphereRef.current?.apply(
      rigRef.current,
      fxRef.current,
      volFogRef.current,
      windowEmissiveRef.current,
    );
  }, [rigKey, fxKey, volKey, windowEmissive]);

  React.useEffect(() => {
    const meshes = meshByIdRef.current;
    if (meshes.size === 0) return;
    for (const [id, mesh] of meshes.entries()) {
      const mat = mesh.material as THREE.MeshLambertMaterial;
      mat.emissive.setHex(id === selectedId ? SELECTED_EMISSIVE : 0x000000);
    }
    renderSceneRef.current?.();
  }, [selectedId, sceneKey]);

  return (
    <div
      className="sc-hybrid-board-layer"
      data-hybrid-locked={String(snapshot.cameraLocked)}
      data-hybrid-count={snapshot.provinces.length}
      data-hybrid-phase={lighting?.timeOfDay ?? "off"}
      data-hybrid-weather={fx.kind}
      data-hybrid-culture={culturePalette.id}
      data-hybrid-fog-layers={volFog.layerCount}
      aria-label="3D isometric board view"
    >
      <div className="sc-hybrid-host" ref={hostRef} />
      <div className="sc-hybrid-badge" aria-hidden="true">
        3D Isometric
      </div>
      {webglUnavailable && (
        <div className="sc-hybrid-fallback" role="status">
          3D isometric view unavailable in this browser; switch to 2.5D.
        </div>
      )}
    </div>
  );
};
