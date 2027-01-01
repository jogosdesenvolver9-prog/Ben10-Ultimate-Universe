import * as THREE from "three";
import { RoundedBoxGeometry } from "three/addons/geometries/RoundedBoxGeometry.js";
import { getAlien, getDevice } from "./catalog.js";

const material = (color, metalness = 0.25, roughness = 0.35, emissive = 0x000000) =>
  new THREE.MeshStandardMaterial({ color, metalness, roughness, emissive, emissiveIntensity: 0.7 });

function addBox(parent, size, position, mat, radius = 0.06) {
  const mesh = new THREE.Mesh(new RoundedBoxGeometry(size[0], size[1], size[2], 3, radius), mat);
  mesh.position.set(...position);
  parent.add(mesh);
  return mesh;
}

function createWatch(deviceId) {
  const device = getDevice(deviceId);
  const root = new THREE.Group();
  const shell = material(0x1c2722, 0.82, 0.2);
  const dark = material(0x080e0b, 0.45, 0.25);
  const metal = material(0x738477, 0.9, 0.19);
  const accent = material(device.accent, 0.48, 0.18, device.glow);
  const glass = new THREE.MeshPhysicalMaterial({
    color: device.accent, metalness: 0.22, roughness: 0.12, transmission: 0.2,
    transparent: true, opacity: 0.88, emissive: device.glow, emissiveIntensity: 0.65
  });

  const strap = new THREE.Group();
  root.add(strap);
  addBox(strap, [0.52, 0.29, 0.12], [-0.66, 0, -0.02], dark, 0.11);
  addBox(strap, [0.52, 0.29, 0.12], [0.66, 0, -0.02], dark, 0.11);
  addBox(strap, [0.16, 0.33, 0.14], [-0.39, 0, -0.015], metal, 0.045);
  addBox(strap, [0.16, 0.33, 0.14], [0.39, 0, -0.015], metal, 0.045);

  const body = new THREE.Mesh(new THREE.CylinderGeometry(0.58, 0.62, 0.22, device.shape === "angular" ? 8 : 48), shell);
  body.rotation.x = Math.PI / 2;
  body.position.z = 0.04;
  root.add(body);

  const outerRing = new THREE.Mesh(new THREE.TorusGeometry(0.56, 0.065, 12, device.shape === "angular" ? 8 : 56), metal);
  outerRing.position.z = 0.17;
  root.add(outerRing);
  const bezel = new THREE.Mesh(new THREE.TorusGeometry(0.47, 0.035, 10, 48), accent);
  bezel.position.z = 0.205;
  root.add(bezel);
  const face = new THREE.Mesh(new THREE.CircleGeometry(0.455, 48), glass);
  face.position.z = 0.19;
  root.add(face);

  const core = new THREE.Group();
  root.add(core);
  const center = new THREE.Mesh(new THREE.CylinderGeometry(0.18, 0.21, 0.095, 32), dark);
  center.rotation.x = Math.PI / 2;
  center.position.z = 0.245;
  core.add(center);
  const inner = new THREE.Mesh(new THREE.CircleGeometry(0.145, 32), accent);
  inner.position.z = 0.305;
  core.add(inner);
  const glyph = new THREE.Mesh(new THREE.OctahedronGeometry(0.105, 1), material(0xe2ffd8, 0.24, 0.12, device.glow));
  glyph.position.z = 0.34;
  glyph.scale.set(1, 1, 0.36);
  core.add(glyph);

  for (let i = 0; i < 8; i++) {
    const a = (i / 8) * Math.PI * 2;
    const bolt = new THREE.Mesh(new THREE.SphereGeometry(0.032, 10, 8), metal);
    bolt.position.set(Math.cos(a) * 0.52, Math.sin(a) * 0.52, 0.22);
    root.add(bolt);
  }

  const selector = new THREE.Group();
  root.add(selector);
  const selectorRing = new THREE.Mesh(new THREE.TorusGeometry(0.39, 0.018, 8, 40), accent);
  selectorRing.position.z = 0.31;
  selector.add(selectorRing);
  const sideButton = addBox(root, [0.16, 0.25, 0.15], [0.62, 0, 0.02], metal, 0.055);
  sideButton.rotation.z = 0.06;

  if (device.shape === "angular" || device.shape === "hex") {
    for (let i = 0; i < 6; i++) {
      const angle = i * Math.PI / 3;
      const shard = new THREE.Mesh(new THREE.ConeGeometry(0.075, 0.16, 4), accent);
      shard.position.set(Math.cos(angle) * 0.55, Math.sin(angle) * 0.55, 0.19);
      shard.rotation.z = angle;
      root.add(shard);
    }
  } else if (device.shape === "segmented") {
    for (let i = 0; i < 4; i++) {
      const angle = i * Math.PI / 2;
      const segment = addBox(root, [0.13, 0.07, 0.07], [Math.cos(angle) * 0.55, Math.sin(angle) * 0.55, 0.24], accent, 0.025);
      segment.rotation.z = angle;
    }
  }

  root.userData.selector = selector;
  root.userData.core = core;
  return root;
}

function addSphere(parent, radius, position, scale, mat, detail = 16) {
  const mesh = new THREE.Mesh(new THREE.SphereGeometry(radius, detail, Math.max(8, detail / 2)), mat);
  mesh.position.set(...position);
  mesh.scale.set(...scale);
  parent.add(mesh);
  return mesh;
}

function addLimb(parent, start, end, radius, mat, segments = 10) {
  const a = new THREE.Vector3(...start);
  const b = new THREE.Vector3(...end);
  const delta = new THREE.Vector3().subVectors(b, a);
  const mesh = new THREE.Mesh(new THREE.CylinderGeometry(radius * 0.78, radius, delta.length(), segments), mat);
  mesh.position.copy(a).add(b).multiplyScalar(0.5);
  mesh.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), delta.normalize());
  parent.add(mesh);
  addSphere(parent, radius * 1.02, start, [1, 1, 1], mat, segments);
  addSphere(parent, radius * 0.94, end, [1, 1, 1], mat, segments);
  return mesh;
}

export function createAlienModel(alienId) {
  const alien = getAlien(alienId);
  const root = new THREE.Group();
  const skin = material(alien.color, alien.archetype === "tech" ? 0.82 : 0.25, alien.archetype === "spectral" ? 0.2 : 0.42, alien.accent);
  const detail = material(alien.accent, 0.5, 0.24, alien.accent);
  const dark = material(0x111915, 0.55, 0.28);
  const translucent = new THREE.MeshPhysicalMaterial({ color: alien.accent, transparent: true, opacity: 0.54, roughness: 0.15, metalness: 0.16, side: THREE.DoubleSide });

  const body = new THREE.Group();
  body.scale.setScalar(alien.size);
  root.add(body);
  const compact = alien.archetype === "small";
  addSphere(body, compact ? 0.34 : 0.43, [0, 0.2, 0], [0.88, 1.23, 0.62], skin);
  addSphere(body, compact ? 0.25 : 0.3, [0, 0.98, 0], [1, 0.92, 0.9], skin);
  addSphere(body, 0.09, [-0.105, 1.0, 0.26], [1, 1, 0.45], detail, 12);
  addSphere(body, 0.09, [0.105, 1.0, 0.26], [1, 1, 0.45], detail, 12);
  addSphere(body, 0.035, [-0.105, 1.0, 0.29], [1, 1, 0.5], dark, 10);
  addSphere(body, 0.035, [0.105, 1.0, 0.29], [1, 1, 0.5], dark, 10);

  const armRadius = alien.archetype === "strong" ? 0.16 : 0.105;
  addLimb(body, [-0.38, 0.52, 0], [-0.64, -0.05, 0], armRadius, skin);
  addLimb(body, [0.38, 0.52, 0], [0.64, -0.05, 0], armRadius, skin);
  addLimb(body, [-0.2, -0.28, 0], [-0.24, -0.96, 0.04], alien.archetype === "strong" ? 0.15 : 0.12, skin);
  addLimb(body, [0.2, -0.28, 0], [0.24, -0.96, 0.04], alien.archetype === "strong" ? 0.15 : 0.12, skin);

  if (alien.archetype === "strong") {
    addLimb(body, [-0.34, 0.34, 0.02], [-0.55, -0.2, 0.02], 0.12, detail);
    addLimb(body, [0.34, 0.34, 0.02], [0.55, -0.2, 0.02], 0.12, detail);
  }
  if (alien.archetype === "ember") {
    for (let i = 0; i < 7; i++) {
      const spike = new THREE.Mesh(new THREE.ConeGeometry(0.11, 0.38 + (i % 3) * 0.08, 5), detail);
      spike.position.set((i - 3) * 0.12, 1.28 + Math.cos(i) * 0.08, 0);
      spike.rotation.z = (i - 3) * -0.16;
      body.add(spike);
    }
    addSphere(body, 0.37, [0, 0.25, 0], [1.1, 1.1, 0.75], new THREE.MeshStandardMaterial({ color: 0xff5d1d, emissive: 0x8e1b03, emissiveIntensity: 1.4 }));
  }
  if (alien.archetype === "crystal") {
    for (const [x,y,z] of [[-0.42,0.35,0.08],[0.42,0.35,0.08],[-0.28,1.28,0],[0.22,1.3,0],[0,-0.15,0.32]]) {
      const crystal = new THREE.Mesh(new THREE.OctahedronGeometry(0.2, 0), detail);
      crystal.position.set(x,y,z);
      crystal.scale.set(0.72,1.55,0.72);
      body.add(crystal);
    }
  }
  if (alien.archetype === "speed") {
    addSphere(body, 0.11, [0, -0.1, 0.36], [0.8, 2.2, 0.6], detail);
    for (const side of [-1, 1]) addLimb(body, [side * 0.18, -0.62, 0], [side * 0.2, -1.08, -0.08], 0.07, detail);
  }
  if (alien.archetype === "winged") {
    for (const side of [-1, 1]) {
      const wing = new THREE.Mesh(new THREE.ConeGeometry(0.34, 0.95, 3), translucent);
      wing.position.set(side * 0.72, 0.52, -0.02);
      wing.rotation.z = side * -0.85;
      wing.rotation.x = Math.PI / 2.2;
      body.add(wing);
    }
  }
  if (alien.archetype === "aquatic") {
    const fin = new THREE.Mesh(new THREE.ConeGeometry(0.18, 0.65, 4), detail);
    fin.position.set(0, 1.32, -0.05);
    body.add(fin);
    const tail = new THREE.Mesh(new THREE.ConeGeometry(0.22, 0.75, 4), skin);
    tail.position.set(0, -0.8, -0.4);
    tail.rotation.x = Math.PI / 2;
    body.add(tail);
  }
  if (alien.archetype === "tech") {
    addSphere(body, 0.2, [-0.3,0.45,0.2], [0.28,0.28,0.1], detail);
    addSphere(body, 0.2, [0.3,-0.12,0.2], [0.28,0.28,0.1], detail);
    addBox(body, [0.12,1.3,0.08], [0,0.25,0.32], detail, 0.04);
  }
  if (alien.archetype === "spectral") {
    const cloak = new THREE.Mesh(new THREE.ConeGeometry(0.47, 1.05, 8, 1, true), translucent);
    cloak.position.set(0, -0.18, -0.08);
    body.add(cloak);
    for (const side of [-1,1]) {
      const tendril = new THREE.Mesh(new THREE.TorusGeometry(0.23,0.035,8,24,Math.PI), translucent);
      tendril.position.set(side * 0.5,-0.35,0.05);
      tendril.rotation.z = side * 1.2;
      body.add(tendril);
    }
  }
  if (alien.archetype === "beast") {
    body.scale.set(1.05,0.84,1.25);
    addSphere(body, 0.18, [0,0.8,0.25], [1.4,0.65,0.85], detail);
    addLimb(body,[-0.28,-0.12,0.2],[-0.48,-0.82,0.42],0.13,skin);
    addLimb(body,[0.28,-0.12,0.2],[0.48,-0.82,0.42],0.13,skin);
  }

  const aura = new THREE.PointLight(alien.accent, 1.25, 3.2);
  aura.position.set(0, 0.6, 1.1);
  root.add(aura);
  root.userData.body = body;
  root.userData.alien = alien;
  return root;
}

export class WristRenderer {
  constructor(canvas) {
    this.canvas = canvas;
    this.renderer = new THREE.WebGLRenderer({ canvas, alpha: true, antialias: true, powerPreference: "high-performance" });
    this.renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 1.5));
    this.renderer.outputColorSpace = THREE.SRGBColorSpace;
    this.renderer.toneMapping = THREE.ACESFilmicToneMapping;
    this.renderer.toneMappingExposure = 1.18;
    this.scene = new THREE.Scene();
    this.camera = new THREE.OrthographicCamera(0, 1, 0, 1, 0.1, 2500);
    this.camera.position.set(0, 0, 1000);
    this.camera.lookAt(0, 0, 0);
    this.scene.add(new THREE.AmbientLight(0xffffff, 1.3));
    const key = new THREE.DirectionalLight(0xeaffd9, 2.1);
    key.position.set(-1, 2, 4);
    this.scene.add(key);
    const fill = new THREE.PointLight(0x70ff83, 1.2, 800);
    fill.position.set(0, 0, 70);
    this.scene.add(fill);
    this.watch = createWatch("classic");
    this.scene.add(this.watch);
    this.watch.visible = false;
    this.pose = null;
    this.manual = false;
    this.manualPosition = null;
    this.lastSeen = 0;
    this.pulseTime = 0;
    this.baseScale = 70;
    this.width = 1;
    this.height = 1;
    this.resize();
    this.resizeObserver = new ResizeObserver(() => this.resize());
    this.resizeObserver.observe(canvas.parentElement);
  }

  resize() {
    const rect = this.canvas.parentElement.getBoundingClientRect();
    this.width = Math.max(1, rect.width);
    this.height = Math.max(1, rect.height);
    this.renderer.setSize(this.width, this.height, false);
    this.camera.left = 0;
    this.camera.right = this.width;
    this.camera.top = 0;
    this.camera.bottom = this.height;
    this.camera.updateProjectionMatrix();
  }

  setDevice(id) {
    this.scene.remove(this.watch);
    this.watch = createWatch(id);
    this.scene.add(this.watch);
    this.watch.visible = Boolean(this.pose || this.manualPosition);
    if (this.pose && !this.manual) this.setPose(this.pose);
    else if (this.manualPosition) this.setManualPosition(this.manualPosition.x, this.manualPosition.y);
  }

  setPose(pose) {
    this.pose = pose;
    if (!pose) return;
    this.lastSeen = performance.now();
    if (this.manual) return;
    this.watch.visible = true;
    this.baseScale = pose.scale;
    this.watch.position.set(pose.x, this.height - pose.y, clampDepth(pose.depth));
    this.watch.rotation.set(pose.tilt, 0, -pose.roll);
  }

  setManual(enabled) {
    this.manual = enabled;
    if (enabled) {
      this.manualPosition ??= { x: this.width * 0.5, y: this.height * 0.52 };
      this.setManualPosition(this.manualPosition.x, this.manualPosition.y);
    } else if (this.pose) {
      this.setPose(this.pose);
    } else {
      this.watch.visible = false;
    }
  }

  setManualPosition(x, y) {
    this.manualPosition = { x, y };
    if (!this.manual) return;
    this.watch.visible = true;
    this.baseScale = Math.max(46, Math.min(110, this.width * 0.19));
    this.watch.position.set(x, this.height - y, 0);
    this.watch.rotation.set(0, 0, 0);
  }

  calibrate() {
    this.manualPosition = { x: this.width * 0.5, y: this.height * 0.51 };
    if (this.manual) this.setManualPosition(this.manualPosition.x, this.manualPosition.y);
    else if (this.pose) this.setPose(this.pose);
  }

  triggerPulse() {
    this.pulseTime = 1.4;
  }

  update(dt) {
    if (this.manual) this.watch.visible = true;
    else if (this.watch.visible && performance.now() - this.lastSeen > 550) this.watch.visible = false;
    this.pulseTime = Math.max(0, this.pulseTime - dt);
    const pulse = this.pulseTime > 0 ? 1 + Math.sin((1.4 - this.pulseTime) * 22) * 0.09 : 1;
    this.watch.scale.setScalar(this.baseScale * pulse);
    this.watch.userData.selector.rotation.z += dt * (this.pulseTime > 0 ? 5 : 0.32);
    this.watch.userData.core.rotation.z += dt * (this.pulseTime > 0 ? -2.4 : 0.25);
    this.renderer.render(this.scene, this.camera);
  }

  dispose() {
    this.resizeObserver?.disconnect();
    this.renderer.dispose();
  }
}

function clampDepth(depth) {
  return Math.max(-1, Math.min(1, -depth * 60));
}

export class AlienPreview {
  constructor(canvas) {
    this.canvas = canvas;
    this.renderer = new THREE.WebGLRenderer({ canvas, alpha: true, antialias: true, powerPreference: "low-power" });
    this.renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 1.4));
    this.scene = new THREE.Scene();
    this.scene.add(new THREE.HemisphereLight(0xeaffdd, 0x182a21, 2.1));
    const light = new THREE.DirectionalLight(0xffffff, 2.3);
    light.position.set(-3,4,6);
    this.scene.add(light);
    const glow = new THREE.PointLight(0x67ff87, 1.8, 7);
    glow.position.set(0,0,2);
    this.scene.add(glow);
    this.camera = new THREE.PerspectiveCamera(34, 320 / 260, 0.1, 40);
    this.camera.position.set(0,0.2,5.3);
    this.model = null;
    this.dragging = false;
    this.lastX = 0;
    this.canvas.addEventListener("pointerdown", event => {
      this.dragging = true;
      this.lastX = event.clientX;
      this.canvas.setPointerCapture(event.pointerId);
    });
    this.canvas.addEventListener("pointermove", event => {
      if (!this.dragging || !this.model) return;
      this.model.rotation.y += (event.clientX - this.lastX) * 0.012;
      this.lastX = event.clientX;
    });
    this.canvas.addEventListener("pointerup", () => { this.dragging = false; });
    this.canvas.addEventListener("pointercancel", () => { this.dragging = false; });
    this.resizeObserver = new ResizeObserver(() => this.resize());
    this.resizeObserver.observe(canvas.parentElement);
    this.resize();
  }

  resize() {
    const rect = this.canvas.parentElement.getBoundingClientRect();
    const width = Math.max(1, rect.width);
    const height = Math.max(1, rect.height || 260);
    this.renderer.setSize(width, height, false);
    this.camera.aspect = width / height;
    this.camera.updateProjectionMatrix();
  }

  setAlien(id) {
    if (this.model) this.scene.remove(this.model);
    this.model = createAlienModel(id);
    this.model.position.y = -0.18;
    this.scene.add(this.model);
  }

  update(dt) {
    if (this.model && !this.dragging) {
      this.model.rotation.y += dt * 0.38;
      this.model.position.y = -0.18 + Math.sin(performance.now() * 0.0015) * 0.045;
      const body = this.model.userData.body;
      if (body) body.rotation.z = Math.sin(performance.now() * 0.0012) * 0.018;
    }
    this.renderer.render(this.scene, this.camera);
  }

  dispose() {
    this.resizeObserver?.disconnect();
    this.renderer.dispose();
  }
}
