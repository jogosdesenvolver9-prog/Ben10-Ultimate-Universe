export const OMNITRIX_STATES = Object.freeze({
  IDLE: "idle",
  SELECTING: "selecting",
  TRANSFORMING: "transforming",
  TRANSFORMED: "transformed",
  RECHARGING: "recharging"
});

export const SECRET_CODES = Object.freeze({
  "MASTER-10": { id: "master", title: "MASTER CONTROL", description: "Controle mestre liberado." },
  "OMNI-PRIME": { id: "prime", title: "PRIME ENERGY", description: "Efeito de energia Prime liberado." }
});

export function normalizeCode(value) {
  return String(value ?? "").trim().toUpperCase().replace(/\s+/g, "");
}

export function redeemSecretCode(value, profile) {
  const code = normalizeCode(value);
  const reward = SECRET_CODES[code];
  if (!reward) return { ok: false, reason: "invalid", message: "CÓDIGO NÃO RECONHECIDO." };
  profile.redeemedCodes ??= [];
  if (profile.redeemedCodes.includes(code)) {
    return { ok: false, reason: "already-used", message: "ESTE CÓDIGO JÁ FOI UTILIZADO." };
  }
  profile.redeemedCodes.push(code);
  if (reward.id === "master") profile.masterControl = true;
  if (reward.id === "prime") profile.primeEnergy = true;
  return { ok: true, reward, message: reward.description };
}

const distance2D = (a, b) => Math.hypot(a.x - b.x, a.y - b.y);

export function classifyGesture(landmarks) {
  if (!Array.isArray(landmarks) || landmarks.length < 21) return "UNKNOWN";
  const wrist = landmarks[0];
  const fingers = [[8, 6], [12, 10], [16, 14], [20, 18]];
  let extended = 0;
  for (const [tip, pip] of fingers) {
    if (distance2D(wrist, landmarks[tip]) > distance2D(wrist, landmarks[pip]) * 1.12) extended++;
  }
  const pinchDistance = distance2D(landmarks[4], landmarks[8]);
  if (extended >= 1 && pinchDistance < 0.055) return "PINCH";
  if (extended <= 1) return "FIST";
  if (extended >= 4) return "OPEN_PALM";
  return "UNKNOWN";
}

export class OmnitrixController {
  constructor(onChange = () => {}) {
    this.state = OMNITRIX_STATES.IDLE;
    this.selectedAlienId = "heatblast";
    this.masterControl = false;
    this.transformElapsed = 0;
    this.rechargeRemaining = 0;
    this.transformDuration = 1.45;
    this.rechargeDuration = 6;
    this.onChange = onChange;
  }

  setState(next) {
    if (this.state === next) return;
    const previous = this.state;
    this.state = next;
    this.onChange(next, previous);
  }

  selectAlien(id) {
    if (this.state === OMNITRIX_STATES.TRANSFORMING) return false;
    if (this.state === OMNITRIX_STATES.RECHARGING && !this.masterControl) return false;
    this.selectedAlienId = id;
    return true;
  }

  openSelection() {
    if ([OMNITRIX_STATES.TRANSFORMING, OMNITRIX_STATES.RECHARGING].includes(this.state) && !this.masterControl) return false;
    this.setState(OMNITRIX_STATES.SELECTING);
    return true;
  }

  closeSelection() {
    if (this.state === OMNITRIX_STATES.SELECTING) this.setState(OMNITRIX_STATES.IDLE);
  }

  transform() {
    if ([OMNITRIX_STATES.TRANSFORMING, OMNITRIX_STATES.TRANSFORMED].includes(this.state)) return false;
    if (this.state === OMNITRIX_STATES.RECHARGING && !this.masterControl) return false;
    this.transformElapsed = 0;
    this.setState(OMNITRIX_STATES.TRANSFORMING);
    return true;
  }

  revert(masterControl = this.masterControl) {
    if (this.state !== OMNITRIX_STATES.TRANSFORMED) return false;
    if (masterControl) {
      this.rechargeRemaining = 0;
      this.setState(OMNITRIX_STATES.IDLE);
    } else {
      this.rechargeRemaining = this.rechargeDuration;
      this.setState(OMNITRIX_STATES.RECHARGING);
    }
    return true;
  }

  update(deltaSeconds) {
    const dt = Math.max(0, Math.min(deltaSeconds, 0.1));
    if (this.state === OMNITRIX_STATES.TRANSFORMING) {
      this.transformElapsed += dt;
      if (this.transformElapsed >= this.transformDuration) this.setState(OMNITRIX_STATES.TRANSFORMED);
    } else if (this.state === OMNITRIX_STATES.RECHARGING) {
      this.rechargeRemaining = Math.max(0, this.rechargeRemaining - dt);
      if (this.rechargeRemaining <= 0) this.setState(OMNITRIX_STATES.IDLE);
    }
  }
}
