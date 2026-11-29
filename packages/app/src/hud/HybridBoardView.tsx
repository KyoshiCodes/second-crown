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
import "./hybrid-board.css";

const SELECTED_EMISSIVE = 0x5c4314;
const SCAFFOLD_COLOR = 0xc8b48a;
const RAIN_TOP = 4.2;
const RAIN_STREAK = 0.26;

type Disposable = { dispose: () => void };

/** Small seeded PRNG so particle layouts are the same every load. */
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

/** Builds one low-poly building as a group whose origin sits on its tile top. */
function buildBuildingGroup(p: HybridBuildingPlacement, disposables: Disposable[], pickables: THREE.Mesh[]): THREE.Group {
  const s = p.shape;
  const group = new THREE.Group();
  const add = (geo: THREE.BufferGeometry, color: number, x: number, y: number, z: number) => {
    const mat = new THREE.MeshLambertMaterial({ color, flatShading: true });
    const mesh = new THREE.Mesh(geo, mat);
    mesh.position.set(x, y, z);
    mesh.userData = { provinceId: p.provinceId, buildingId: p.id };
    group.add(mesh);
    pickables.push(mesh);
    disposables.push(geo, mat);
    return mesh;
  };

  const bodyH = p.underConstruction ? s.bodyH * 0.5 : s.bodyH;
  const bodyColor = p.underConstruction ? lerpHex(s.bodyColor, SCAFFOLD_COLOR, 0.55) : s.bodyColor;
  add(new THREE.BoxGeometry(s.bodyW, bodyH, s.bodyD), bodyColor, 0, bodyH / 2, 0);

  if (p.underConstruction) {
    // Four corner posts read as scaffolding until the building completes.
    const postH = s.bodyH * 0.9;
    for (const [sx, sz] of [[-1, -1], [1, -1], [-1, 1], [1, 1]] as const) {
      add(new THREE.BoxGeometry(0.02, postH, 0.02), SCAFFOLD_COLOR, (sx * s.bodyW) / 2, postH / 2, (sz * s.bodyD) / 2);
    }
  } else {
    if (s.roof === "gable" || s.roof === "lean") {
      add(prismRoofGeometry(s.bodyW * 1.08, s.bodyD * 1.14, s.roofH, s.roof === "lean"), s.roofColor, 0, bodyH, 0);
    } else if (s.roof === "pyramid") {
      const cone = new THREE.ConeGeometry(Math.max(s.bodyW, s.bodyD) * 0.76, s.roofH, 4);
      cone.rotateY(Math.PI / 4);
      add(cone, s.roofColor, 0, bodyH + s.roofH / 2, 0);
    }

    if (s.extra === "field") {
      // Three furrow strips beside the barn.
      for (let i = 0; i < 3; i++) {
        const c = i % 2 === 0 ? s.extraColor : lerpHex(s.extraColor, 0x4f6b2a, 0.5);
        add(new THREE.BoxGeometry(s.bodyW * 0.9, 0.02, 0.05), c, 0, 0.01, s.bodyD / 2 + 0.06 + i * 0.055);
      }
    } else if (s.extra === "logs") {
      for (let i = 0; i < 3; i++) {
        const log = new THREE.CylinderGeometry(0.028, 0.028, 0.2, 6);
        log.rotateX(Math.PI / 2);
        const row = i < 2 ? 0 : 1;
        const x = s.bodyW / 2 + 0.06 + (row === 0 ? (i - 0.5) * 0.058 : 0);
        add(log, s.extraColor, x, 0.028 + row * 0.05, 0);
      }
    } else if (s.extra === "steps") {
      add(new THREE.BoxGeometry(s.bodyW * 0.66, s.bodyH, s.bodyD * 0.66), s.extraColor, -s.bodyW * 0.1, s.bodyH * 1.5, -s.bodyD * 0.1);
      add(new THREE.BoxGeometry(s.bodyW * 0.32, s.bodyH * 0.8, s.bodyD * 0.32), lerpHex(s.extraColor, 0xffffff, 0.2), -s.bodyW * 0.18, s.bodyH * 2.4, -s.bodyD * 0.18);
    } else if (s.extra === "merlons") {
      const m = 0.08;
      for (const [sx, sz] of [[-1, -1], [1, -1], [-1, 1], [1, 1]] as const) {
        add(new THREE.BoxGeometry(m, m, m), s.extraColor, sx * (s.bodyW / 2 - m / 2), bodyH + m / 2, sz * (s.bodyD / 2 - m / 2));
      }
      add(new THREE.BoxGeometry(0.014, 0.22, 0.014), 0x3b3127, 0, bodyH + 0.11, 0);
      add(new THREE.BoxGeometry(0.11, 0.065, 0.01), 0xa3262a, 0.055, bodyH + 0.185, 0);
    }
  }

  group.position.set(p.x, p.y, p.z);
  group.scale.setScalar(p.scale);
  return group;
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

interface Atmosphere {
  apply: (rig: HybridLightRig, fx: HybridWeatherFx) => void;
}

/**
 * Flagged client-only Three.js locked isometric view of `hybridBoardSnapshot`.
 * Draws terrain tiles, low-poly buildings for the player's buildings, and tints the
 * scene from the lighting and weather snapshots. Presentation only.
 * Maps clicks on tiles and buildings back to province IDs via Three.js Raycaster.
 */
export const HybridBoardView: React.FC<{
  snapshot: HybridBoardSnapshot;
  /** Board buildings (usually `state.buildings`). Only the player's are drawn. */
  buildings?: readonly HybridBuildingInput[] | null;
  /** `lightingSnapshot(state)`; null with living_lighting off. */
  lighting?: HybridLightingInput | null;
  /** `weatherParticleSnapshot(state)`; null with living_weather_particles off. */
  weather?: HybridWeatherInput | null;
  selectedId?: string | null;
  onSelectProvince?: (id: string) => void;
}> = ({ snapshot, buildings = null, lighting = null, weather = null, selectedId = null, onSelectProvince }) => {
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

  const rig = computeHybridLightRig(lighting);
  const fx = computeHybridWeatherFx(weather);
  const rigRef = React.useRef(rig);
  rigRef.current = rig;
  const fxRef = React.useRef(fx);
  fxRef.current = fx;

  // Rebuild the scene only when tiles or buildings change, not on every tick.
  const sceneKey = hybridSceneKey(snapshot.provinces, buildings);
  const rigKey = JSON.stringify(rig);
  const fxKey = JSON.stringify(fx);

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

    for (const p of snap.provinces) {
      const box = computeHybridTileBox(p, bounds);
      const geo = new THREE.BoxGeometry(box.width, box.tileHeight, box.depth);
      const mat = new THREE.MeshLambertMaterial({
        color: box.color,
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

    // Low-poly buildings on top of their tiles.
    for (const placement of computeHybridBuildingPlacements(snap.provinces, buildingsRef.current, bounds)) {
      scene.add(buildBuildingGroup(placement, disposables, pickables));
    }

    meshByIdRef.current = meshById;
    const renderNow = () => {
      renderer.render(scene, camera);
    };
    renderSceneRef.current = renderNow;

    // --- Weather particles and fog -------------------------------------------------
    const reducedMotion = prefersReducedMotion();
    const mistTexture = softDotTexture();
    disposables.push(mistTexture);
    let particles: THREE.LineSegments | THREE.Points | null = null;
    let particleDisposables: Disposable[] = [];
    let particleFx: HybridWeatherFx | null = null;
    let raf = 0;
    let lastT = 0;

    const clearParticles = () => {
      if (raf) cancelAnimationFrame(raf);
      raf = 0;
      if (particles) scene.remove(particles);
      for (const d of particleDisposables) d.dispose();
      particles = null;
      particleDisposables = [];
      particleFx = null;
    };

    const spanX = bounds.width + 1;
    const spanZ = bounds.height + 1;

    const stepParticles = (dt: number) => {
      if (!particles || !particleFx) return;
      const attr = particles.geometry.getAttribute("position") as THREE.BufferAttribute;
      const a = attr.array as Float32Array;
      if (particleFx.kind === "rain") {
        const dy = particleFx.speed * dt;
        for (let i = 0; i < a.length; i += 6) {
          a[i + 1] -= dy;
          a[i + 4] -= dy;
          if (a[i + 4] < 0) {
            a[i + 1] += RAIN_TOP;
            a[i + 4] += RAIN_TOP;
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

    const loop = (t: number) => {
      const dt = lastT ? Math.min(0.05, (t - lastT) / 1000) : 0;
      lastT = t;
      stepParticles(dt);
      renderNow();
      raf = requestAnimationFrame(loop);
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
          pos.set([x, y, z, x + 0.03, y - RAIN_STREAK, z + 0.03], i * 6);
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
          size: 54,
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
      if (!reducedMotion) {
        lastT = 0;
        raf = requestAnimationFrame(loop);
      }
    };

    let appliedFxKey = "";
    atmosphereRef.current = {
      apply: (r, f) => {
        ambientLight.color.setHex(r.ambientColor);
        ambientLight.intensity = r.ambientIntensity;
        hemiLight.color.setHex(r.hemiSky);
        hemiLight.groundColor.setHex(r.hemiGround);
        hemiLight.intensity = r.hemiIntensity;
        dirLight.color.setHex(r.dirColor);
        dirLight.intensity = r.dirIntensity;
        dirLight.position.set(r.dirPosition[0], r.dirPosition[1], r.dirPosition[2]);

        const range = computeHybridFogRange(cameraDistance, boardRadius, f.fogAmount);
        scene.fog = range ? new THREE.Fog(f.fogColor, range.near, range.far) : null;

        const nextFxKey = JSON.stringify(f);
        if (nextFxKey !== appliedFxKey) {
          appliedFxKey = nextFxKey;
          buildParticles(f);
        }
        if (!raf) renderNow();
      },
    };
    atmosphereRef.current.apply(rigRef.current, fxRef.current);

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
      clearParticles();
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

  // Day/night and weather retint the live scene without rebuilding it.
  React.useEffect(() => {
    atmosphereRef.current?.apply(rigRef.current, fxRef.current);
  }, [rigKey, fxKey]);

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
