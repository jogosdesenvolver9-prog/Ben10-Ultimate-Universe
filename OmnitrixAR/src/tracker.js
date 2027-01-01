import { FilesetResolver, HandLandmarker, PoseLandmarker } from "@mediapipe/tasks-vision";
import { classifyGesture } from "./core.js";

const TASKS_VERSION = "0.10.35";
const WASM_ROOT = `https://cdn.jsdelivr.net/npm/@mediapipe/tasks-vision@${TASKS_VERSION}/wasm`;
const HAND_MODEL = "https://storage.googleapis.com/mediapipe-models/hand_landmarker/hand_landmarker/float16/1/hand_landmarker.task";
const POSE_MODEL = "https://storage.googleapis.com/mediapipe-models/pose_landmarker/pose_landmarker_lite/float16/1/pose_landmarker_lite.task";
const clamp = (value, min, max) => Math.max(min, Math.min(max, value));

export async function createVisionTasks() {
  const vision = await FilesetResolver.forVisionTasks(WASM_ROOT);
  let handLandmarker;
  let poseLandmarker = null;
  const handOptions = {
    runningMode: "VIDEO",
    numHands: 1,
    minHandDetectionConfidence: 0.55,
    minHandPresenceConfidence: 0.5,
    minTrackingConfidence: 0.5
  };

  try {
    handLandmarker = await HandLandmarker.createFromOptions(vision, {
      ...handOptions,
      baseOptions: { modelAssetPath: HAND_MODEL, delegate: "GPU" }
    });
  } catch {
    handLandmarker = await HandLandmarker.createFromOptions(vision, {
      ...handOptions,
      baseOptions: { modelAssetPath: HAND_MODEL, delegate: "CPU" }
    });
  }

  try {
    poseLandmarker = await PoseLandmarker.createFromOptions(vision, {
      baseOptions: { modelAssetPath: POSE_MODEL, delegate: "GPU" },
      runningMode: "VIDEO",
      numPoses: 1,
      minPoseDetectionConfidence: 0.45,
      minPosePresenceConfidence: 0.45,
      minTrackingConfidence: 0.45,
      outputSegmentationMasks: false
    });
  } catch {
    // The hand model still provides a measured wrist point and palm orientation.
  }

  return { handLandmarker, poseLandmarker };
}

export function createWristPose(hand, poseLandmarks, viewport, mirrored = true, handedness = "Right") {
  if (!Array.isArray(hand) || hand.length < 21) return null;
  const wrist = hand[0];
  const indexMcp = hand[5];
  const middleMcp = hand[9];
  const pinkyMcp = hand[17];

  const stageWidth = Math.max(1, viewport.width);
  const stageHeight = Math.max(1, viewport.height);
  const videoWidth = Math.max(1, viewport.videoWidth);
  const videoHeight = Math.max(1, viewport.videoHeight);
  const coverScale = Math.max(stageWidth / videoWidth, stageHeight / videoHeight);
  const renderWidth = videoWidth * coverScale;
  const renderHeight = videoHeight * coverScale;
  const offsetX = (renderWidth - stageWidth) / 2;
  const offsetY = (renderHeight - stageHeight) / 2;
  const toScreen = point => ({
    x: (mirrored ? 1 - point.x : point.x) * renderWidth - offsetX,
    y: point.y * renderHeight - offsetY
  });

  const wristPoint = toScreen(wrist);
  const middlePoint = toScreen(middleMcp);
  const indexPoint = toScreen(indexMcp);
  const pinkyPoint = toScreen(pinkyMcp);
  const palmAxis = { x: middlePoint.x - wristPoint.x, y: middlePoint.y - wristPoint.y };
  const palmLength = Math.hypot(palmAxis.x, palmAxis.y);
  const width = Math.hypot(indexPoint.x - pinkyPoint.x, indexPoint.y - pinkyPoint.y);
  if (!Number.isFinite(width) || width < 18 || palmLength < 20) return null;

  let elbowOffset = 0;
  let forearmAngle = Math.atan2(palmAxis.y, palmAxis.x);
  if (Array.isArray(poseLandmarks) && poseLandmarks.length >= 17) {
    const isRight = String(handedness).toLowerCase() === "right";
    const elbow = poseLandmarks[isRight ? 14 : 13];
    const poseWrist = poseLandmarks[isRight ? 16 : 15];
    if (elbow && poseWrist && (elbow.visibility ?? 1) > 0.25 && (poseWrist.visibility ?? 1) > 0.25) {
      const elbowScreen = toScreen(elbow);
      const poseWristScreen = toScreen(poseWrist);
      const forearm = { x: elbowScreen.x - poseWristScreen.x, y: elbowScreen.y - poseWristScreen.y };
      const length = Math.hypot(forearm.x, forearm.y);
      if (length > 10) {
        elbowOffset = clamp(length * 0.08, 4, palmLength * 0.2);
        forearmAngle = Math.atan2(forearm.y, forearm.x);
      }
    }
  }

  const palmUnit = { x: palmAxis.x / palmLength, y: palmAxis.y / palmLength };
  return {
    x: wristPoint.x + palmUnit.x * (elbowOffset + palmLength * 0.13),
    y: wristPoint.y + palmUnit.y * (elbowOffset + palmLength * 0.13),
    roll: Math.atan2(pinkyPoint.y - indexPoint.y, pinkyPoint.x - indexPoint.x),
    tilt: clamp(forearmAngle * 0.08, -0.15, 0.15),
    scale: clamp(width * 0.76, 42, 112),
    palmWidth: width,
    depth: Number.isFinite(wrist.z) ? wrist.z : 0
  };
}

export class HandTracker {
  constructor({ video, stage, onPose, onGesture, onStatus }) {
    this.video = video;
    this.stage = stage;
    this.onPose = onPose;
    this.onGesture = onGesture;
    this.onStatus = onStatus;
    this.tasks = null;
    this.stream = null;
    this.facingMode = "user";
    this.lastHandFrame = 0;
    this.lastPoseFrame = 0;
    this.poseLandmarks = null;
    this.running = false;
  }

  async start(facingMode = this.facingMode) {
    this.stopCamera();
    this.facingMode = facingMode;
    this.onStatus("camera-loading");
    this.stream = await navigator.mediaDevices.getUserMedia({
      audio: false,
      video: {
        facingMode: { ideal: facingMode },
        width: { ideal: 1280 },
        height: { ideal: 720 },
        frameRate: { ideal: 30, max: 30 }
      }
    });
    this.video.srcObject = this.stream;
    this.video.classList.toggle("mirrored", facingMode === "user");
    await this.video.play();

    if (!this.tasks) {
      this.onStatus("model-loading");
      this.tasks = await createVisionTasks();
    }
    this.running = true;
    this.lastHandFrame = 0;
    this.lastPoseFrame = 0;
    this.onStatus("camera-ready");
  }

  stopCamera() {
    if (this.stream) {
      this.stream.getTracks().forEach(track => track.stop());
      this.stream = null;
    }
    this.video.srcObject = null;
    this.running = false;
  }

  async detect(timestamp) {
    if (!this.running || !this.tasks || this.video.readyState < 2) return;
    if (timestamp - this.lastHandFrame < 48) return;
    this.lastHandFrame = timestamp;

    try {
      const handResult = this.tasks.handLandmarker.detectForVideo(this.video, timestamp);
      if (this.tasks.poseLandmarker && timestamp - this.lastPoseFrame > 100) {
        this.lastPoseFrame = timestamp;
        const poseResult = this.tasks.poseLandmarker.detectForVideo(this.video, timestamp);
        this.poseLandmarks = poseResult.landmarks?.[0] ?? null;
      }

      const hand = handResult.landmarks?.[0];
      if (!hand) {
        this.onStatus("hand-lost");
        this.onPose(null);
        this.onGesture("UNKNOWN");
        return;
      }

      const viewport = {
        width: this.stage.clientWidth,
        height: this.stage.clientHeight,
        videoWidth: this.video.videoWidth,
        videoHeight: this.video.videoHeight
      };
      const handedness = handResult.handednesses?.[0]?.[0]?.categoryName ?? "Right";
      const pose = createWristPose(hand, this.poseLandmarks, viewport, this.facingMode === "user", handedness);
      this.onPose(pose);
      this.onGesture(classifyGesture(hand));
      this.onStatus("tracking");
    } catch (error) {
      this.onStatus("tracking-error");
      throw error;
    }
  }

  destroy() {
    this.stopCamera();
    this.tasks?.handLandmarker?.close();
    this.tasks?.poseLandmarker?.close();
    this.tasks = null;
  }
}
