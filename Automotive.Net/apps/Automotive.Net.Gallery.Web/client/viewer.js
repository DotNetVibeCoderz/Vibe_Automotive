// Shows a SceneModel from Automotive.Net.Visualization with Three.js. Metres, Y up, +X forward.
import * as THREE from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';
import { RoomEnvironment } from 'three/addons/environments/RoomEnvironment.js';

const calm = matchMedia('(prefers-reduced-motion: reduce)');

function geometryOf(shape) {
  switch (shape.type) {
    case 'box': return new THREE.BoxGeometry(shape.x, shape.y, shape.z);
    case 'cylinder': return new THREE.CylinderGeometry(shape.radiusTop, shape.radiusBottom, shape.height, 48);
    case 'sphere': return new THREE.SphereGeometry(shape.radius, 32, 20);
    default: {
      const g = new THREE.BufferGeometry();
      g.setAttribute('position', new THREE.Float32BufferAttribute(shape.positions, 3));
      g.setIndex(shape.indices);
      g.computeVertexNormals();
      return g;
    }
  }
}

class Viewer {
  constructor(host, options) {
    this.host = host;
    this.options = options;
    this.canvas = host.querySelector('canvas');
    this.renderer = new THREE.WebGLRenderer({ canvas: this.canvas, antialias: true });
    this.renderer.setPixelRatio(Math.min(devicePixelRatio, 2));
    this.renderer.shadowMap.enabled = true;
    this.renderer.toneMapping = THREE.ACESFilmicToneMapping;
    this.scene = new THREE.Scene();
    const pmrem = new THREE.PMREMGenerator(this.renderer);
    this.scene.environment = pmrem.fromScene(new RoomEnvironment(), 0.04).texture;
    this.scene.environmentIntensity = 0.55;
    pmrem.dispose();
    this.sun = new THREE.DirectionalLight(0xfff6ea, 2.4);
    this.sun.castShadow = true;
    this.sun.shadow.mapSize.set(2048, 2048);
    this.sun.shadow.bias = -0.0004;
    this.sun.shadow.normalBias = 0.03;
    this.scene.add(this.sun, this.sun.target);
    this.camera = new THREE.PerspectiveCamera(40, 1, 0.05, 2000);
    this.controls = new OrbitControls(this.camera, this.canvas);
    this.controls.enableDamping = true;
    this.controls.maxPolarAngle = Math.PI / 2 - 0.02;
    this.controls.enableZoom = !options.hero;
    this.controls.enablePan = !options.hero;
    this.root = new THREE.Group();
    this.scene.add(this.root);
    this.followed = new THREE.Vector3();
    this.time = 0;
    this.playing = !calm.matches;
    this.clock = new THREE.Timer();
    this.watchTheme = new MutationObserver(() => this.theme());
    this.watchTheme.observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] });
    this.dark = matchMedia('(prefers-color-scheme: dark)');
    this.onDark = () => this.theme();
    this.dark.addEventListener('change', this.onDark);
    this.theme();
    this.resize = new ResizeObserver(() => this.size());
    this.resize.observe(host);
    this.visible = true;
    this.seen = new IntersectionObserver(e => { this.visible = e[0].isIntersecting; });
    this.seen.observe(host);
    this.bind();
    this.size();
    this.renderer.setAnimationLoop(t => this.frame(t));
  }

  theme() {
    const color = getComputedStyle(document.documentElement).getPropertyValue('--stage').trim();
    this.scene.background = new THREE.Color(color);
    this.scene.fog = new THREE.Fog(color, 60, 260);
    this.paintFloor();
  }

  // The ground follows the page theme; everything else keeps its real colour.
  paintFloor() {
    const dark = this.scene.background.getHSL({}).l < 0.4, road = this.nodes?.get('road');
    if (road?.material) { road.userData.color ??= road.material.color.clone(); road.material.color.copy(road.userData.color).multiplyScalar(dark ? 0.32 : 1); }
    const floor = this.nodes?.get('floor') ?? this.nodes?.get('ground');
    if (floor?.material) floor.material.color.copy(this.scene.background).lerp(new THREE.Color(0xffffff), dark ? 0.04 : 0.45);
  }

  size() {
    const { clientWidth: w, clientHeight: h } = this.host;
    if (!w || !h) return;
    this.renderer.setSize(w, h, false);
    this.camera.aspect = w / h;
    // The hero keeps the car on the right, beside the headline.
    if (this.options.hero && w > 900) this.camera.setViewOffset(w, h, -w * 0.2, -h * 0.02, w, h); else if (this.options.hero) this.camera.setViewOffset(w, h, 0, -h * 0.17, w, h); else this.camera.clearViewOffset();
    this.camera.updateProjectionMatrix();
  }

  bind() {
    this.button = this.host.querySelector('[data-play]');
    this.slider = this.host.querySelector('[data-seek]');
    this.label = this.host.querySelector('[data-time]');
    this.button?.addEventListener('click', () => { if (this.time >= this.duration) this.time = 0; this.playing = !this.playing; this.state(); });
    this.slider?.addEventListener('input', () => { this.time = this.slider.value / 1000 * this.duration; this.playing = false; this.state(); });
    this.host.querySelector('[data-reset-view]')?.addEventListener('click', () => this.home());
  }

  state() {
    if (!this.button) return;
    this.button.textContent = this.playing ? this.button.dataset.pause : this.button.dataset.play;
  }

  load(model, keepView) {
    const seen = new Set();
    this.root.traverse(o => { if (o.isMesh) { seen.add(o.geometry); seen.add(o.material); } });
    seen.forEach(x => x.dispose());
    this.root.clear();
    this.tracks = [];
    this.nodes = new Map();
    const materials = new Map();
    const add = (node, parent) => {
      let o;
      if (node.shape) {
        const m = node.material ?? { color: 0x8b9694, metallic: 0, roughness: 0.7, opacity: 1 };
        const key = JSON.stringify(m);
        if (!materials.has(key)) materials.set(key, new THREE.MeshStandardMaterial({ color: m.color, metalness: m.metallic, roughness: m.roughness, opacity: m.opacity, transparent: m.opacity < 1 }));
        o = new THREE.Mesh(geometryOf(node.shape), materials.get(key));
        o.castShadow = m.opacity === 1 && node.name !== 'floor' && node.name !== 'road';
        o.receiveShadow = true;
      } else o = new THREE.Group();
      o.position.fromArray(node.position);
      o.quaternion.fromArray(node.rotation);
      parent.add(o);
      if (!this.nodes.has(node.name)) this.nodes.set(node.name, o);
      if (node.track) this.tracks.push({ o, ...node.track, hint: 0 });
      node.children?.forEach(c => add(c, o));
    };
    model.nodes.forEach(n => add(n, this.root));
    this.paintFloor();
    this.view = model.camera;
    this.duration = model.duration;
    this.host.classList.toggle('animated', this.duration > 0);
    this.time = keepView ? Math.min(this.time, this.duration) : 0;
    this.apply();
    if (!keepView) this.home();
    this.state();
  }

  follow() {
    const o = this.view.follow && this.nodes.get(this.view.follow);
    return o ? o.position : new THREE.Vector3();
  }

  home() {
    const yaw = THREE.MathUtils.degToRad(this.options.hero ? 62 : this.view.yawDegrees), pitch = THREE.MathUtils.degToRad(this.options.hero ? 13 : this.view.pitchDegrees);
    const narrow = this.camera.aspect < 1.2 ? 1.2 / this.camera.aspect : 1, d = this.view.distance * narrow;
    this.followed.copy(this.follow());
    this.controls.target.fromArray(this.view.target).add(this.followed);
    this.camera.position.set(Math.sin(yaw) * Math.cos(pitch), Math.sin(pitch), Math.cos(yaw) * Math.cos(pitch)).multiplyScalar(d).add(this.controls.target);
    this.controls.update();
  }

  apply() {
    for (const k of this.tracks) {
      const { times, positions, rotations } = k;
      let i = k.hint;
      if (times[i] > this.time) i = 0;
      while (i < times.length - 2 && times[i + 1] <= this.time) i++;
      k.hint = i;
      const j = Math.min(i + 1, times.length - 1), span = times[j] - times[i];
      const f = span > 0 ? THREE.MathUtils.clamp((this.time - times[i]) / span, 0, 1) : 0;
      if (positions?.length) k.o.position.fromArray(positions[i]).lerp(tmpV.fromArray(positions[j]), f);
      if (rotations?.length) k.o.quaternion.fromArray(rotations[i]).slerp(tmpQ.fromArray(rotations[j]), f);
    }
    if (this.slider && this.duration > 0) { this.slider.value = this.time / this.duration * 1000; this.slider.style.setProperty('--at', `${this.time / this.duration * 100}%`); }
    if (this.label) this.label.textContent = `${this.time.toFixed(1)} / ${(this.duration ?? 0).toFixed(1)} s`;
    this.options.onTime?.(this.time);
  }

  frame(now) {
    this.clock.update(now);
    const dt = Math.min(this.clock.getDelta(), 0.1);
    if (!this.visible || !this.view) return;
    if (this.playing && this.duration > 0) {
      this.time += dt;
      if (this.time > this.duration + 0.8) this.time = 0;
      const clamped = Math.min(this.time, this.duration), over = this.time;
      this.time = clamped; this.apply(); this.time = over;
    } else if (this.duration > 0) this.apply();
    const p = this.follow();
    tmpV.copy(p).sub(this.followed);
    this.camera.position.add(tmpV); this.controls.target.add(tmpV); this.followed.copy(p);
    this.controls.update();
    const s = Math.max(6, Math.min(this.view.distance * 1.3, 40)), c = this.sun.shadow.camera;
    this.sun.target.position.copy(this.controls.target);
    this.sun.position.copy(this.controls.target).add(tmpV.set(0.45, 1, 0.5).multiplyScalar(s * 1.6));
    if (c.right !== s) { c.left = c.bottom = -s; c.right = c.top = s; c.near = 0.1; c.far = s * 5; c.updateProjectionMatrix(); }
    this.renderer.render(this.scene, this.camera);
    this.host.dataset.ready = 'true';
  }

  dispose() {
    this.renderer.setAnimationLoop(null);
    this.watchTheme.disconnect(); this.resize.disconnect(); this.seen.disconnect();
    this.dark.removeEventListener('change', this.onDark);
    this.controls.dispose(); this.renderer.dispose();
  }
}

const tmpV = new THREE.Vector3(), tmpQ = new THREE.Quaternion(), viewers = new WeakMap();

function readout(host, gauges) {
  if (!gauges) return undefined;
  const cells = gauges.map((_, i) => host.querySelector(`[data-gauge="${i}"]`));
  let last = -1;
  return t => {
    if (Math.abs(t - last) < 0.08) return;
    last = t;
    gauges.forEach((g, i) => { cells[i].textContent = g.values[Math.min(g.values.length - 1, Math.round(t / g.interval))].toFixed(g.digits); });
  };
}

/** Creates or updates the viewer in an element. Returns false when WebGL is not available. */
export function show(host, json, options = {}) {
  let v = viewers.get(host);
  const model = JSON.parse(json);
  if (!v) {
    try { v = new Viewer(host, { ...options, onTime: readout(host, options.gauges) }); }
    catch (e) { console.warn('3D view unavailable:', e); host.classList.add('unavailable'); return false; }
    viewers.set(host, v);
    v.load(model, false);
  } else v.load(model, true);
  return true;
}

export function dispose(host) { viewers.get(host)?.dispose(); viewers.delete(host); }
