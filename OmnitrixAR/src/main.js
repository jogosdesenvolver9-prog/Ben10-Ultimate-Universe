import "./style.css";
import { ALIENS, DEVICES, getAlien, getDevice } from "./catalog.js";
import { OmnitrixController, OMNITRIX_STATES, redeemSecretCode } from "./core.js";
import { HandTracker } from "./tracker.js";
import { AlienPreview, WristRenderer } from "./renderer.js";

const $ = selector => document.querySelector(selector);
const stage = $("#stage");
const video = $("#camera-feed");
const watch = new WristRenderer($("#ar-canvas"));
const preview = new AlienPreview($("#alien-preview"));
const profile = loadProfile();

let selectedAlienId = "heatblast";
let selectedDeviceId = "classic";
let panelType = null;
let activeFilter = "all";
let cameraFacing = "user";
let manualMode = false;
let gestureStartedAt = 0;
let gestureFired = false;
let lastFrame = performance.now();
let fpsFrames = 0;
let fpsStart = performance.now();
let lastToast = 0;

const controller = new OmnitrixController((next, previous) => {
  updateStateUI(next, previous);
});
controller.masterControl = Boolean(profile.masterControl);

const tracker = new HandTracker({
  video,
  stage,
  onPose: pose => {
    if (!manualMode && pose) watch.setPose(pose);
    if (!pose && !manualMode) $("#anchor-label").textContent = "SEARCHING";
  },
  onGesture: gesture => handleGesture(gesture),
  onStatus: status => updateTrackingStatus(status)
});

preview.setAlien(selectedAlienId);
renderDevices();
renderAliens();
refreshMasterPanel();
refreshRedeemedCodes();
updateReadouts();

function loadProfile() {
  try {
    const stored = JSON.parse(localStorage.getItem("omnitrix-ar-profile") || "{}");
    return {
      masterControl: Boolean(stored.masterControl),
      primeEnergy: Boolean(stored.primeEnergy),
      redeemedCodes: Array.isArray(stored.redeemedCodes) ? stored.redeemedCodes : []
    };
  } catch {
    return { masterControl: false, primeEnergy: false, redeemedCodes: [] };
  }
}

function saveProfile() {
  localStorage.setItem("omnitrix-ar-profile", JSON.stringify(profile));
}

function toast(message, tone = "success") {
  const node = $("#toast");
  node.textContent = message;
  node.dataset.tone = tone;
  node.classList.add("visible");
  const stamp = ++lastToast;
  window.setTimeout(() => {
    if (stamp === lastToast) node.classList.remove("visible");
  }, 2500);
}

function updateCameraStatus(online, text) {
  const chip = $("#camera-status");
  chip.innerHTML = `<i></i> ${text}`;
  chip.classList.toggle("online", online);
  chip.classList.toggle("muted", !online);
}

function updateTrackingStatus(status) {
  const chip = $("#tracking-status");
  const states = {
    "camera-loading": ["CÂMERA INICIANDO", false],
    "model-loading": ["CARREGANDO MODELO", false],
    "camera-ready": ["CÂMERA PRONTA", false],
    tracking: ["PULSO RASTREADO", true],
    "hand-lost": ["MÃO NÃO DETECTADA", false],
    "tracking-error": ["ERRO DE RASTREAMENTO", false]
  };
  const [label, active] = states[status] || ["SEM RASTREAMENTO", false];
  chip.innerHTML = `<i></i> ${label}`;
  chip.classList.toggle("online", active);
  chip.classList.toggle("muted", !active);
  $("#anchor-label").textContent = active ? "LOCKED" : "SEARCHING";
  if (status === "camera-ready") updateCameraStatus(true, "CÂMERA ONLINE");
  if (status === "tracking") updateCameraStatus(true, "CÂMERA ONLINE");
}

async function startCamera() {
  if (!navigator.mediaDevices?.getUserMedia) {
    toast("Este navegador não oferece acesso à câmera. Use o modo de calibração manual.", "error");
    updateCameraStatus(false, "CÂMERA INDISPONÍVEL");
    return;
  }
  try {
    $("#start-camera").disabled = true;
    $("#start-camera").textContent = "INICIALIZANDO...";
    await tracker.start(cameraFacing);
    $("#welcome").classList.add("hidden");
    toast("Câmera ativa. Posicione sua mão diante dela.");
    sound("boot");
  } catch (error) {
    console.error(error);
    updateCameraStatus(false, "CÂMERA BLOQUEADA");
    toast("Não foi possível abrir a câmera. Verifique a permissão do navegador.", "error");
    $("#start-camera").disabled = false;
    $("#start-camera").textContent = "◉ TENTAR NOVAMENTE";
  }
}

$("#start-camera").addEventListener("click", startCamera);

$("#camera-switch").addEventListener("click", async () => {
  cameraFacing = cameraFacing === "user" ? "environment" : "user";
  if (!tracker.stream) {
    video.classList.toggle("mirrored", cameraFacing === "user");
    toast(cameraFacing === "user" ? "Câmera frontal selecionada." : "Câmera traseira selecionada.");
    return;
  }
  try {
    await tracker.start(cameraFacing);
    toast(cameraFacing === "user" ? "Câmera frontal ativa." : "Câmera traseira ativa.");
  } catch (error) {
    console.error(error);
    toast("A troca de câmera falhou. A câmera atual foi interrompida.", "error");
  }
});

$("#manual-mode").addEventListener("click", () => {
  manualMode = !manualMode;
  watch.setManual(manualMode);
  $("#manual-mode").classList.toggle("selected", manualMode);
  $("#gesture-hint").textContent = manualMode
    ? "CALIBRAÇÃO MANUAL: arraste o Omnitrix até o pulso na imagem."
    : "PINÇA: abrir catálogo · PUNHO FECHADO: transformar";
  toast(manualMode ? "Modo manual ativado. Arraste o dispositivo até o pulso." : "Rastreamento automático retomado.");
});

$("#calibrate").addEventListener("click", () => {
  watch.calibrate();
  toast(manualMode ? "Posição manual centralizada." : "Calibração de rastreamento atualizada.");
});

stage.addEventListener("pointerdown", event => {
  if (!manualMode || event.target.closest("button")) return;
  watch.setManualPosition(event.offsetX, event.offsetY);
});
stage.addEventListener("pointermove", event => {
  if (!manualMode || event.buttons !== 1 || event.target.closest("button")) return;
  const rect = stage.getBoundingClientRect();
  watch.setManualPosition(event.clientX - rect.left, event.clientY - rect.top);
});

function handleGesture(gesture) {
  const now = performance.now();
  if (gesture === "FIST") {
    if (!gestureStartedAt) {
      gestureStartedAt = now;
      gestureFired = false;
    }
    if (!gestureFired && now - gestureStartedAt > 720) {
      gestureFired = true;
      activateTransform();
    }
    return;
  }
  gestureStartedAt = 0;
  gestureFired = false;

  if (gesture === "PINCH" && !handleGesture.pinching) {
    handleGesture.pinching = true;
    if (panelType === "aliens") {
      closePanel();
      activateTransform();
    } else {
      controller.openSelection();
      openPanel("aliens");
      sound("select");
    }
  } else if (gesture !== "PINCH") {
    handleGesture.pinching = false;
  }
}
handleGesture.pinching = false;

function activateTransform() {
  if (controller.state === OMNITRIX_STATES.TRANSFORMED) {
    revertTransform();
    return;
  }
  if (!controller.transform()) {
    toast(controller.state === OMNITRIX_STATES.RECHARGING
      ? "Sistema em recarga. Aguarde ou desbloqueie Master Control."
      : "O Omnitrix não pode iniciar outra transformação agora.", "warning");
    return;
  }
  watch.triggerPulse();
  $("#transform-overlay").classList.add("active");
  $("#transform-alien-name").textContent = getAlien(selectedAlienId).name.toUpperCase();
  sound("transform");
}

function revertTransform() {
  if (!controller.revert(profile.masterControl)) {
    toast("Nenhuma transformação ativa.", "warning");
    return;
  }
  $("#transform-overlay").classList.remove("active");
  watch.triggerPulse();
  sound("revert");
}

$("#transform").addEventListener("click", () => {
  if (controller.state === OMNITRIX_STATES.TRANSFORMED) revertTransform();
  else activateTransform();
});

function updateStateUI(next) {
  const labels = {
    idle: "STANDBY",
    selecting: "SELECTING",
    transforming: "TRANSFORMING",
    transformed: "ALIEN ACTIVE",
    recharging: "RECHARGING"
  };
  $("#state-readout").textContent = labels[next] || next.toUpperCase();
  const button = $("#transform");
  button.classList.toggle("is-revert", next === OMNITRIX_STATES.TRANSFORMED);
  button.querySelector("small").textContent = next === OMNITRIX_STATES.TRANSFORMED ? "REVERTER" : "TRANSFORMAR";
  if (next === OMNITRIX_STATES.TRANSFORMED) {
    window.setTimeout(() => $("#transform-overlay").classList.remove("active"), 520);
    $("#transform-alien-name").textContent = getAlien(selectedAlienId).name.toUpperCase();
    toast(`${getAlien(selectedAlienId).name.toUpperCase()} ONLINE`);
    sound("complete");
  }
  if (next === OMNITRIX_STATES.RECHARGING) toast("Transformação revertida. Recarga iniciada.", "warning");
  updateReadouts();
}

function updateReadouts() {
  $("#device-readout").textContent = getDevice(selectedDeviceId).name.toUpperCase();
  $("#alien-readout").textContent = getAlien(selectedAlienId).name.toUpperCase();
}

document.querySelectorAll("[data-open]").forEach(button => {
  button.addEventListener("click", () => openPanel(button.dataset.open));
});
$("#panel-close").addEventListener("click", closePanel);

function openPanel(type) {
  panelType = type;
  $("#control-panel").hidden = false;
  $("#control-panel").classList.add("open");
  const data = {
    devices: ["DEVICE CONFIGURATION", "OMNITRIX ARCHIVE"],
    aliens: ["DNA DATABASE", "ALIEN CATALOG"],
    codes: ["ACCESS TERMINAL", "SECRET CODES"],
    master: ["OVERRIDE PROTOCOL", "MASTER CONTROL"]
  };
  $("#panel-eyebrow").textContent = data[type][0];
  $("#panel-title").textContent = data[type][1];
  ["devices", "aliens", "codes", "master"].forEach(key => {
    $(`#${key}-panel`).hidden = key !== type;
  });
  if (type === "aliens") {
    controller.openSelection();
    preview.setAlien(selectedAlienId);
  }
  if (type === "master") refreshMasterPanel();
  if (type === "codes") refreshRedeemedCodes();
}

function closePanel() {
  $("#control-panel").classList.remove("open");
  window.setTimeout(() => { $("#control-panel").hidden = true; }, 260);
  if (panelType === "aliens") controller.closeSelection();
  panelType = null;
}

function renderDevices() {
  $("#device-list").innerHTML = DEVICES.map(device => `
    <button class="device-card ${device.id === selectedDeviceId ? "active" : ""}" data-device="${device.id}">
      <span class="device-orb" style="--device-color:#${device.accent.toString(16).padStart(6,"0")}"></span>
      <span><strong>${device.name}</strong><small>${device.subtitle}</small><em>3D MODEL READY</em></span>
    </button>
  `).join("");
  document.querySelectorAll("[data-device]").forEach(button => {
    button.addEventListener("click", () => {
      selectedDeviceId = button.dataset.device;
      watch.setDevice(selectedDeviceId);
      renderDevices();
      updateReadouts();
      sound("select");
      toast(`${getDevice(selectedDeviceId).name.toUpperCase()} INSTALADO`);
    });
  });
}

function renderAliens() {
  const query = ($("#alien-search").value || "").trim().toLowerCase();
  const list = ALIENS.filter(alien => {
    const matchesFilter = activeFilter === "all" || alien.category === activeFilter;
    const matchesSearch = `${alien.name} ${alien.description}`.toLowerCase().includes(query);
    return matchesFilter && matchesSearch;
  });
  $("#alien-list").innerHTML = list.map(alien => `
    <button class="alien-card ${alien.id === selectedAlienId ? "active" : ""}" data-alien="${alien.id}">
      <span class="alien-swatch" style="--alien-color:#${alien.color.toString(16).padStart(6,"0")}"></span>
      <span><strong>${alien.name}</strong><small>${alien.category.toUpperCase()}</small></span>
      <span class="alien-arrow">›</span>
    </button>
  `).join("") || "<p class='empty-state'>Nenhum alienígena encontrado.</p>";

  document.querySelectorAll("[data-alien]").forEach(button => {
    button.addEventListener("click", () => selectAlien(button.dataset.alien));
  });
  updatePreviewInfo();
}

function selectAlien(id) {
  if (!controller.selectAlien(id)) {
    toast("A seleção está bloqueada durante a recarga. Master Control permite troca rápida.", "warning");
    return;
  }
  selectedAlienId = id;
  preview.setAlien(id);
  renderAliens();
  updateReadouts();
  sound("select");
  toast(`${getAlien(id).name.toUpperCase()} SELECIONADO`);
}

function updatePreviewInfo() {
  const alien = getAlien(selectedAlienId);
  $("#preview-name").textContent = alien.name.toUpperCase();
  $("#preview-description").textContent = alien.description;
}

$("#alien-search").addEventListener("input", renderAliens);
document.querySelectorAll("[data-filter]").forEach(button => {
  button.addEventListener("click", () => {
    activeFilter = button.dataset.filter;
    document.querySelectorAll("[data-filter]").forEach(item => item.classList.toggle("active", item === button));
    renderAliens();
  });
});

$("#redeem-code").addEventListener("click", () => {
  const result = redeemSecretCode($("#secret-code").value, profile);
  const feedback = $("#code-feedback");
  feedback.textContent = result.message;
  feedback.classList.toggle("success", result.ok);
  feedback.classList.toggle("error", !result.ok);
  if (result.ok) {
    controller.masterControl = Boolean(profile.masterControl);
    saveProfile();
    refreshMasterPanel();
    refreshRedeemedCodes();
    sound("unlock");
    toast(`${result.reward.title} DESBLOQUEADO`);
    $("#secret-code").value = "";
  } else {
    sound("error");
  }
});

$("#secret-code").addEventListener("keydown", event => {
  if (event.key === "Enter") $("#redeem-code").click();
});

$("#master-activate").addEventListener("click", () => {
  if (!profile.masterControl) {
    openPanel("codes");
    toast("Valide MASTER-10 para liberar este protocolo.", "warning");
    return;
  }
  controller.masterControl = true;
  toast("MASTER CONTROL ONLINE");
  sound("unlock");
});

function refreshMasterPanel() {
  const unlocked = Boolean(profile.masterControl);
  $("#master-indicator").textContent = unlocked ? "UNLOCKED" : "LOCKED";
  $("#master-indicator").classList.toggle("unlocked", unlocked);
  $("#master-description").textContent = unlocked
    ? "Controle mestre ativo. Troca imediata de alienígenas, seleção livre e recarga removida."
    : "Protocolo bloqueado. Valide MASTER-10 na área Secret Codes para ativar a seleção rápida e remover a recarga entre transformações.";
  $("#master-activate").disabled = !unlocked;
  $("#master-activate").textContent = unlocked ? "MASTER CONTROL ONLINE" : "MASTER CONTROL LOCKED";
}

function refreshRedeemedCodes() {
  $("#redeemed-list").innerHTML = profile.redeemedCodes.length
    ? profile.redeemedCodes.map(code => `<span>✓ ${code}</span>`).join("")
    : "<span>NENHUM CÓDIGO VALIDADO</span>";
}

let audioContext;
function sound(type) {
  try {
    audioContext ??= new (window.AudioContext || window.webkitAudioContext)();
    if (audioContext.state === "suspended") audioContext.resume();
    const presets = {
      boot: [180, 640, 0.16], select: [420, 720, 0.08], transform: [110, 880, 0.5],
      complete: [650, 1040, 0.22], revert: [700, 180, 0.18], unlock: [480, 1280, 0.34], error: [180, 90, 0.18]
    };
    const [from, to, duration] = presets[type] || presets.select;
    const oscillator = audioContext.createOscillator();
    const gain = audioContext.createGain();
    oscillator.type = type === "transform" ? "sawtooth" : "sine";
    oscillator.frequency.setValueAtTime(from, audioContext.currentTime);
    oscillator.frequency.exponentialRampToValueAtTime(Math.max(35, to), audioContext.currentTime + duration);
    gain.gain.setValueAtTime(0.0001, audioContext.currentTime);
    gain.gain.exponentialRampToValueAtTime(0.075, audioContext.currentTime + 0.018);
    gain.gain.exponentialRampToValueAtTime(0.0001, audioContext.currentTime + duration);
    oscillator.connect(gain).connect(audioContext.destination);
    oscillator.start();
    oscillator.stop(audioContext.currentTime + duration + 0.02);
  } catch (error) {
    console.debug("Audio feedback unavailable", error);
  }
}

function frame(now) {
  const dt = Math.min(0.05, Math.max(0, (now - lastFrame) / 1000));
  lastFrame = now;
  if (tracker.running) tracker.detect(now).catch(error => console.warn("Hand tracker:", error));
  controller.update(dt);
  watch.update(dt);
  if (!$("#aliens-panel").hidden) preview.update(dt);

  fpsFrames++;
  if (now - fpsStart > 1000) {
    $("#fps-label").textContent = `${Math.round(fpsFrames * 1000 / (now - fpsStart))} FPS`;
    fpsFrames = 0;
    fpsStart = now;
  }
  requestAnimationFrame(frame);
}
requestAnimationFrame(frame);

if ("serviceWorker" in navigator && import.meta.env.PROD) {
  navigator.serviceWorker.register("./sw.js").catch(error => console.warn("Service worker:", error));
}

window.addEventListener("pagehide", () => {
  tracker.destroy();
  watch.dispose();
  preview.dispose();
});
