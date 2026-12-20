"use strict";
// Coordinates match the 1200 x 760 world in the Unity project.
const pylons = [
    [392, 259],
    [808, 259],
    [392, 491],
    [808, 491],
  ],
  gates = [
    [110, 375],
    [1090, 375],
  ];
const norm = Math.hypot;
function createWorld(round = 1, score = [0, 0], tick = 0) {
  return {
    round,
    score,
    tick,
    owner: -1,
    pause: 0,
    shield: 0,
    pearl: [600, [375, 267, 483][(round - 1) % 3]],
    fish: [0, 1].map((i) => ({
      x: i ? 985 : 215,
      y: 375,
      vx: 0,
      vy: 0,
      dx: i ? -1 : 1,
      dy: 0,
      cool: 0,
      stun: 0,
      dash: 0,
    })),
  };
}
function move(f, k) {
  if (f.cool) f.cool--;
  if (f.dash) f.dash--;
  if (f.stun) {
    f.stun--;
    f.vx *= 0.9;
    f.vy *= 0.9;
  } else if (!f.dash) {
    let x = ((k >> 1) & 1) - (k & 1),
      y = ((k >> 3) & 1) - ((k >> 2) & 1),
      m = norm(x, y);
    if (m) {
      f.dx = x /= m;
      f.dy = y /= m;
    }
    f.vx = f.vx * 0.78 + x * 1.14;
    f.vy = f.vy * 0.78 + y * 1.14;
    if (k & 16 && !f.cool) {
      f.cool = 90;
      f.dash = 10;
      f.vx = f.dx * 15;
      f.vy = f.dy * 15;
    }
  }
  f.x += f.vx;
  f.y += f.vy;
  for (const [x, y] of pylons) {
    let a = f.x - x,
      b = f.y - y,
      d = norm(a, b);
    if (d >= 60) continue;
    a = d ? a / d : f.dx;
    b = d ? b / d : f.dy;
    f.x = x + a * 60;
    f.y = y + b * 60;
    const inward = Math.min(0, a * f.vx + b * f.vy);
    f.vx -= a * inward;
    f.vy -= b * inward;
  }
  f.x = Math.max(64, Math.min(1136, f.x));
  f.y = Math.max(140, Math.min(610, f.y));
}
function pilot(w, i) {
  const f = w.fish[i],
    other = w.fish[1 - i];
  let [x, y] =
    w.owner == i ? gates[i] : w.owner < 0 ? w.pearl : [other.x, other.y];
  x -= f.x;
  y -= f.y;
  let d = norm(x, y) || 1;
  for (const [px, py] of pylons) {
    let a = px - f.x,
      b = py - f.y,
      h = (a * x + b * y) / d;
    if (h > 0 && h < Math.min(140, d) && Math.abs(a * y - b * x) / d < 66) {
      x = 0;
      y = py < 375 ? 100 : -100;
      break;
    }
  }
  return (
    (x > 14 ? 2 : x < -14 ? 1 : 0) |
    (y > 14 ? 8 : y < -14 ? 4 : 0) |
    (w.owner == 1 - i && d < 145 && w.shield < 6 ? 16 : 0)
  );
}
function advance(w, k1, k2) {
  w.tick++;
  if (w.pause) {
    if (--w.pause == 0)
      Object.assign(
        w,
        createWorld(
          w.round + 1,
          Math.max(...w.score) >= 3 ? [0, 0] : w.score,
          w.tick,
        ),
      );
    return;
  }
  move(w.fish[0], k1);
  move(w.fish[1], k2);
  if (w.shield) w.shield--;
  if (w.owner < 0) {
    const [a, b] = w.fish.map((f) => norm(f.x - w.pearl[0], f.y - w.pearl[1]));
    if (Math.min(a, b) > 36) return;
    w.owner = a == b ? w.round % 2 : a < b ? 0 : 1;
    w.shield = 12;
  }
  const old = w.fish[w.owner],
    attacker = w.fish[1 - w.owner];
  if (
    !w.shield &&
    attacker.dash &&
    norm(old.x - attacker.x, old.y - attacker.y) < 48
  ) {
    old.stun = 20;
    old.dash = 0;
    old.vx = attacker.dx * 10;
    old.vy = attacker.dy * 10;
    w.owner = 1 - w.owner;
    w.shield = 30;
  }
  let f = w.fish[w.owner],
    g = gates[w.owner];
  if (norm(f.x - g[0], f.y - g[1]) < 64)
    w.pause = ++w.score[w.owner] >= 3 ? 210 : 80;
}
