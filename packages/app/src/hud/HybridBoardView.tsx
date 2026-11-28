import React from "react";
import * as THREE from "three";
import type { HybridBoardSnapshot } from "@second-crown/sim";
import {
  computeHybridBoardBounds,
  computeHybridIsometricCamera,
  computeHybridTileBox,
} from "./hybridBoardModel";
import "./hybrid-board.css";

/**
 * Flagged client-only Three.js locked isometric view of `hybridBoardSnapshot`.
 * Maps clicks on province meshes back to province IDs via Three.js Raycaster.
 */
export const HybridBoardView: React.FC<{
  snapshot: HybridBoardSnapshot;
  selectedId?: string | null;
  onSelectProvince?: (id: string) => void;
}> = ({ snapshot, selectedId = null, onSelectProvince }) => {
  const hostRef = React.useRef<HTMLDivElement | null>(null);
  const [webglUnavailable, setWebglUnavailable] = React.useState(false);

  const onSelectRef = React.useRef(onSelectProvince);
  onSelectRef.current = onSelectProvince;

  const selectedRef = React.useRef(selectedId);
  selectedRef.current = selectedId;

  const meshByIdRef = React.useRef<Map<string, THREE.Mesh>>(new Map());
  const renderSceneRef = React.useRef<(() => void) | null>(null);

  React.useEffect(() => {
    const host = hostRef.current;
    if (!host) return;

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
    const bounds = computeHybridBoardBounds(snapshot.provinces);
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

    const ambientLight = new THREE.AmbientLight(0xffffff, 0.72);
    scene.add(ambientLight);

    const hemiLight = new THREE.HemisphereLight(0xfef3c7, 0x1e293b, 0.55);
    scene.add(hemiLight);

    const dirLight = new THREE.DirectionalLight(0xfffbeb, 0.9);
    dirLight.position.set(10, 18, 6);
    scene.add(dirLight);

    const disposables: Array<{ dispose: () => void }> = [];

    // Ground plinth under the province tiles
    const plinthGeo = new THREE.BoxGeometry(bounds.width + 0.6, 0.25, bounds.height + 0.6);
    const plinthMat = new THREE.MeshLambertMaterial({ color: 0x18130e });
    const plinth = new THREE.Mesh(plinthGeo, plinthMat);
    plinth.position.set(0, -0.14, 0);
    scene.add(plinth);
    disposables.push(plinthGeo, plinthMat);

    const tileMeshes: THREE.Mesh[] = [];
    const meshById = new Map<string, THREE.Mesh>();

    for (const p of snapshot.provinces) {
      const box = computeHybridTileBox(p, bounds);
      const geo = new THREE.BoxGeometry(box.width, box.tileHeight, box.depth);
      const mat = new THREE.MeshLambertMaterial({
        color: box.color,
        emissive: p.id === selectedRef.current ? 0x5c4314 : 0x000000,
      });
      const mesh = new THREE.Mesh(geo, mat);
      mesh.position.set(box.x, box.y, box.z);
      mesh.userData = { provinceId: p.id };
      scene.add(mesh);
      tileMeshes.push(mesh);
      meshById.set(p.id, mesh);
      disposables.push(geo, mat);
    }

    meshByIdRef.current = meshById;
    const renderNow = () => {
      renderer.render(scene, camera);
    };
    renderSceneRef.current = renderNow;
    renderNow();

    const raycaster = new THREE.Raycaster();
    const pointer = new THREE.Vector2();

    const onClick = (ev: MouseEvent) => {
      const rect = renderer.domElement.getBoundingClientRect();
      if (rect.width <= 0 || rect.height <= 0) return;
      pointer.x = ((ev.clientX - rect.left) / rect.width) * 2 - 1;
      pointer.y = -((ev.clientY - rect.top) / rect.height) * 2 + 1;
      raycaster.setFromCamera(pointer, camera);
      const hits = raycaster.intersectObjects(tileMeshes, false);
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
  }, [snapshot]);

  React.useEffect(() => {
    const meshes = meshByIdRef.current;
    if (meshes.size === 0) return;
    for (const [id, mesh] of meshes.entries()) {
      const mat = mesh.material as THREE.MeshLambertMaterial;
      mat.emissive.setHex(id === selectedId ? 0x5c4314 : 0x000000);
    }
    renderSceneRef.current?.();
  }, [selectedId]);

  return (
    <div
      className="sc-hybrid-board-layer"
      data-hybrid-locked={String(snapshot.cameraLocked)}
      data-hybrid-count={snapshot.provinces.length}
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
