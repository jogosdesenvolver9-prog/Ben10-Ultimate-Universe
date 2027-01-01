import test from "node:test";
import assert from "node:assert/strict";
import { normalizeCode, redeemSecretCode, classifyGesture, OmnitrixController } from "../src/core.js";

function makeHand(mode) {
  const points = Array.from({ length: 21 }, () => ({ x: 0.5, y: 0.5, z: 0 }));
  points[0] = { x: 0.5, y: 0.8, z: 0 };
  for (const [tip,pip] of [[8,6],[12,10],[16,14],[20,18]]) {
    points[pip] = { x: 0.5, y: mode === "open" ? 0.42 : 0.62, z: 0 };
    points[tip] = { x: 0.5, y: mode === "open" ? 0.2 : 0.66, z: 0 };
  }
  points[4] = mode === "pinch" || mode === "fist"
    ? { x: 0.54, y: 0.45, z: 0 }
    : { x: 0.2, y: 0.3, z: 0 };
  if (mode === "pinch") {
    points[8] = { x: 0.55, y: 0.45, z: 0 };
    points[6] = { x: 0.5, y: 0.65, z: 0 };
  }
  return points;
}

test("normaliza códigos ignorando espaços e caixa", () => {
  assert.equal(normalizeCode(" master - 10 "), "MASTER-10");
});

test("MASTER-10 desbloqueia Master Control uma única vez", () => {
  const profile = { masterControl: false, redeemedCodes: [] };
  assert.equal(redeemSecretCode("master-10", profile).ok, true);
  assert.equal(profile.masterControl, true);
  assert.equal(redeemSecretCode("MASTER-10", profile).reason, "already-used");
});

test("código inválido não altera o perfil", () => {
  const profile = { masterControl: false, redeemedCodes: [] };
  assert.equal(redeemSecretCode("INVALID", profile).ok, false);
  assert.equal(profile.masterControl, false);
});

test("reconhece gesto de punho fechado e mão aberta", () => {
  assert.equal(classifyGesture(makeHand("fist")), "FIST");
  assert.equal(classifyGesture(makeHand("open")), "OPEN_PALM");
});

test("reconhece gesto de pinça", () => {
  assert.equal(classifyGesture(makeHand("pinch")), "PINCH");
});

test("estado percorre transformação, recarga e retorno ao repouso", () => {
  const controller = new OmnitrixController();
  assert.equal(controller.transform(), true);
  for (let i = 0; i < 16; i++) controller.update(0.1);
  assert.equal(controller.state, "transformed");
  assert.equal(controller.revert(false), true);
  assert.equal(controller.state, "recharging");
  for (let i = 0; i < 70; i++) controller.update(0.1);
  assert.equal(controller.state, "idle");
});

test("Master Control elimina a recarga normal", () => {
  const controller = new OmnitrixController();
  controller.transform();
  for (let i = 0; i < 16; i++) controller.update(0.1);
  controller.revert(true);
  assert.equal(controller.state, "idle");
});
