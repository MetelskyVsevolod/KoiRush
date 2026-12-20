"use strict";
const $ = (id) => document.getElementById(id),
  canvas = document.querySelector("canvas"),
  ctx = canvas.getContext("2d");
ctx.imageSmoothingEnabled = false;
const chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.:/+-%!?",
  cream = "#ffefbe",
  gold = "#ffc554",
  red = "#ff8160",
  ink = "#152633",
  dark = "#133445";
const images = {},
  fonts = {};
const ready = Promise.all(
  ["fish", "pond", "garden", "logo", "font"].map(async (name) => {
    const img = (images[name] = new Image());
    img.src = name + ".png";
    await img.decode();
  }),
);
function box(x, y, w, h, c) {
  ctx.fillStyle = c;
  ctx.fillRect(x | 0, y | 0, w | 0, h | 0);
}
function text(x, y, str, c = cream) {
  if (/[^\x00-\x7f]/.test(str)) {
    ctx.save();
    ctx.font = 'bold 12px "Noto Sans CJK JP", "Yu Gothic", sans-serif';
    ctx.textAlign = "center";
    ctx.textBaseline = "middle";
    ctx.fillStyle = c;
    ctx.fillText(
      str,
      x,
      y + 4,
      y === 290 && x === 201 ? 396 : 2 * Math.min(x, 480 - x),
    );
    ctx.restore();
    return;
  }
  if (!fonts[c]) {
    const b = (fonts[c] = document.createElement("canvas"));
    b.width = images.font.width;
    b.height = 7;
    const g = b.getContext("2d");
    g.drawImage(images.font, 0, 0);
    g.globalCompositeOperation = "source-in";
    g.fillStyle = c;
    g.fillRect(0, 0, b.width, 7);
  }
  x -= str.length * 3;
  for (const ch of str.toUpperCase()) {
    const n = chars.indexOf(ch);
    if (n >= 0) ctx.drawImage(fonts[c], n * 6, 0, 6, 7, x | 0, y | 0, 6, 7);
    x += 6;
  }
}
function sign(x, y, w, s, fill = ink) {
  for (let a = 0; a < 2; a++) {
    let b = a ? 0 : 2;
    for (let j = 0; j < 4; j++)
      box(
        x - w / 2 - j + b,
        y + 2 * j + b,
        w + 2 * j,
        17 - 4 * j,
        a ? fill : "#091721",
      );
  }
  text(x, y + 5, s);
}
function fish(x, y, angle, i, scale = 1, ghost = false) {
  ctx.save();
  ctx.translate(Math.round(x), Math.round(y));
  ctx.rotate(angle);
  ctx.scale(scale, scale);
  if (ghost) {
    ctx.globalAlpha = 0.53;
    ctx.filter = "brightness(3) grayscale(1)";
  }
  ctx.drawImage(
    images.fish,
    (Math.floor(time * 17) % 12) * 40,
    i * 36,
    40,
    36,
    -25,
    -18,
    40,
    36,
  );
  ctx.restore();
}
function ripple(x, y, r, color) {
  for (let j = 0; j < 30; j++)
    if (j % 7 < 5)
      box(
        x + r * Math.cos(j * 0.21),
        y + r * 0.55 * Math.sin(j * 0.21),
        2,
        1,
        color,
      );
}
function pearl(x, y, r = 7) {
  for (let [n, c] of [
    [r, "#8d4529"],
    [r - 1, "#ffa13e"],
    [r - 2, "#ffdf77"],
  ])
    for (let i = -n; i <= n; i++) {
      let h = Math.sqrt(n * n - i * i) | 0;
      box(x - h, y + i, h * 2 + 1, 1, c);
    }
  box(x - r / 2, y - r / 2, 3, 2, "white");
  if (r > 5)
    for (let i = 0; i < 3; i++) {
      let a = i * 2.094 + time * 2,
        u = x + 12 * Math.cos(a),
        v = y + 11 * Math.sin(a);
      box(u - 2, v, 5, 1, cream);
      box(u, v - 2, 1, 5, cream);
    }
}
let sitePing = null,
  siteTime = -Infinity,
  channel,
  timer;
let mode = "",
  time = 0,
  slot = 0,
  keys = new Set(),
  edge = [0, 0],
  touch = 0,
  world,
  shown,
  local,
  seq,
  sentDash,
  history,
  up,
  down,
  frames,
  stats,
  ghost,
  predict,
  profile,
  loss,
  correction,
  pending,
  ping,
  ackAge,
  paths,
  remoteCmd,
  localCmd,
  lastSnapshot,
  latencies,
  peer,
  link,
  rtt = null,
  activeAudio,
  sound = true,
  paused = false,
  hover = -1,
  probe = 0;
const profiles = [
  [0, 0],
  [4, 0],
  [7, 0.08],
  [12, 0.12],
];
function options() {
  return [
    tr("Solo race", "ひとりで遊ぶ"),
    tr("Two players", "ふたりで遊ぶ"),
    tr("Network test", "通信テスト"),
    tr("Play online", "オンライン対戦"),
  ];
}
function audio() {
  if (!activeAudio && window.AudioContext) activeAudio = new AudioContext();
  if (activeAudio) activeAudio.resume();
}
function chime(notes) {
  if (!sound || !activeAudio) return;
  notes.forEach((freq, i) => {
    let osc = activeAudio.createOscillator(),
      g = activeAudio.createGain(),
      t = activeAudio.currentTime + i * 0.078;
    osc.frequency.value = freq;
    osc.connect(g);
    g.connect(activeAudio.destination);
    g.gain.setValueAtTime(0.001, t);
    g.gain.exponentialRampToValueAtTime(0.09, t + 0.008);
    g.gain.exponentialRampToValueAtTime(0.0001, t + 0.37);
    osc.start(t);
    osc.stop(t + 0.4);
  });
}
function start(type) {
  audio();
  mode = type;
  slot = type === "guest" ? 1 : 0;
  world = createWorld();
  shown = structuredClone(world);
  local = { ...world.fish[slot] };
  stats = ghost = type === "lab";
  predict = true;
  profile = stats ? 2 : 0;
  seq =
    sentDash =
    loss =
    pending =
    ackAge =
    correction =
    lastSnapshot =
    probe =
      0;
  ping = null;
  rtt = null;
  history = [];
  up = [];
  down = [];
  frames = [];
  latencies = [];
  paths = [[], []];
  remoteCmd = { n: 0, k: 0, dash: 0 };
  localCmd = { ...remoteCmd };
  edge = [0, 0];
  keys.clear();
  touch = 0;
  $("touch").hidden = false;
  canvas.focus();
  chime([440, 660]);
}
function quit() {
  mode = "";
  keys.clear();
  $("touch").hidden = true;
  touch = 0;
  if (link) link.onclose = null;
  clearTimeout(timer);
  if (channel) {
    channel.postMessage("bye");
    channel.close();
    channel = null;
  }
  if (peer) peer.close();
  peer = null;
  link = null;
  hover = -1;
}
function held(i) {
  const k = i
    ? ["ArrowLeft", "ArrowRight", "ArrowUp", "ArrowDown"]
    : ["KeyA", "KeyD", "KeyW", "KeyS"];
  return k.reduce((bits, key, i) => bits | (keys.has(key) ? 1 << i : 0), 0);
}
function send(data) {
  if (link?.readyState === "open" && link.bufferedAmount < 32768)
    link.send(JSON.stringify(data));
}
function enqueue(queue, data) {
  let [ticks, chance] = profiles[profile];
  if (Math.random() < chance) {
    loss++;
    return;
  }
  queue.push({ due: seq + ticks, data });
}
function consume(q, fn) {
  while (q.length && q[0].due <= seq) fn(q.shift().data);
}
function ingest(state, c) {
  if (
    !Number.isSafeInteger(c.n) ||
    c.n <= state.n ||
    !Number.isSafeInteger(c.dash) ||
    c.dash > c.n
  )
    return;
  if (c.dash > state.n && c.n - c.dash < 10) state.boost = true;
  state.n = c.n;
  state.k = c.k & 15;
  state.tick = seq;
}
function command(s) {
  const k = (seq - s.tick > 9 ? 0 : s.k) | (s.boost ? 16 : 0);
  s.boost = false;
  return k;
}
function observe(packet) {
  const { snap, ack } = packet;
  if (
    !snap ||
    snap.tick <= lastSnapshot ||
    ack > seq ||
    seq - ack > 255 ||
    ack < 0 ||
    !Array.isArray(snap.fish) ||
    snap.fish.length !== 2
  )
    return;
  lastSnapshot = snap.tick;
  if (shown.pause === 0 && snap.pause)
    chime(
      Math.max(...snap.score) >= 3
        ? [440, 587, 740, 880, 1175]
        : [440, 587, 740, 880],
    );
  else if (snap.owner !== shown.owner && snap.owner >= 0)
    chime(shown.owner === -1 ? [587, 880] : [740, 494, 660]);
  const reset = snap.round !== shown.round;
  if (reset) {
    frames = [];
    paths = [[], []];
  }
  shown = snap;
  pending = seq - ack;
  ackAge = Math.round((pending * 1000) / 60);
  const before = local;
  local = { ...snap.fish[slot] };
  if (predict && !snap.pause)
    for (let i = ack + 1; i <= seq; i++) move(local, history[i % 256] || 0);
  correction = reset
    ? 0
    : Math.round(norm(local.x - before.x, local.y - before.y) * 0.4);
  frames.push({ at: seq, body: snap.fish[1 - slot] });
  if (frames.length > 12) frames.shift();
  latencies.push(ackAge);
  if (latencies.length > 60) latencies.shift();
}
function opponent() {
  if (!frames.length) return shown.fish[1 - slot];
  const t = seq - 5;
  while (frames.length > 1 && frames[1].at <= t) frames.shift();
  const [a, b] = frames;
  if (!b || t < a.at) return a.body;
  const u = (t - a.at) / (b.at - a.at);
  return {
    ...a.body,
    x: a.body.x + (b.body.x - a.body.x) * u,
    y: a.body.y + (b.body.y - a.body.y) * u,
  };
}
// Measure the static host separately. This HTTP probe never drives game simulation.
async function checkSite() {
  if (
    typeof location === "undefined" ||
    location.protocol === "file:" ||
    !stats ||
    link ||
    performance.now() - siteTime < 5000
  )
    return;
  siteTime = performance.now();
  try {
    const response = await fetch("ping.txt?t=" + Date.now(), {
      cache: "no-store",
      credentials: "omit",
      signal: AbortSignal.timeout(4000),
    });
    if (response.ok && (await response.text()).trim() === "pong")
      sitePing = Math.round(performance.now() - siteTime);
    else sitePing = null;
  } catch {
    sitePing = null;
  }
}
function tick() {
  if (!mode || paused) return;
  seq++;
  if (seq % 30 === 1) checkSite();
  let input = held(0) | touch | edge[0] | (mode === "two" ? 0 : held(1));
  edge[0] = 0;
  if (input & 16) {
    sentDash = seq;
    if (!local.cool && !shown.pause) chime([294, 392]);
  }
  history[seq % 256] = input;
  if (predict && !shown.pause) move(local, input);
  enqueue(up, { n: seq, k: input & 15, dash: sentDash });
  consume(up, (c) =>
    mode === "guest" ? send({ cmd: c }) : ingest(localCmd, c),
  );
  if (mode !== "guest") {
    let k =
      mode === "host"
        ? command(remoteCmd)
        : mode === "two"
          ? held(1) | edge[1]
          : pilot(world, 1);
    edge[1] = 0;
    advance(world, command(localCmd), k);
    if (seq % 3 === 0) {
      let snap = structuredClone(world);
      enqueue(down, { snap, ack: localCmd.n });
      if (mode === "host") send({ snap, ack: remoteCmd.n });
    }
  }
  consume(down, observe);
  if (link && seq % 45 === 1) {
    probe = performance.now();
    send({ probe });
  }
  const bodies = [local, opponent()];
  for (let i = 0; i < 2; i++) {
    paths[i].unshift([bodies[i].x * 0.4, bodies[i].y * 0.4]);
    paths[i].length = Math.min(20, paths[i].length);
  }
}
function net() {
  stats = !stats;
  if (stats) {
    ghost = true;
    if (!profile && !link) profile = 2;
  }
}
function draw() {
  ctx.drawImage(mode ? images.pond : images.garden, 0, 0);
  for (let j = 0; j < 62; j++) {
    let x = 28 + ((j * 137) % 424),
      y = 60 + ((j * 71) % 178),
      d = Math.sin(time * 2 + j * 45) * 4;
    if (d > 0) box(x + d, y, d, 1, "#75be9f");
  }
  for (let j = 0; j < 16; j++) {
    let x = 15 + ((j * 137 + time * ((j % 5) + 2)) % 450),
      y = 52 + ((j * 73 + time * 2) % 194);
    box(x, y, 3, 1, "#ae492a");
    box(x + 2, y - 1, 2, 1, "#ffac52");
  }
  ripple(48, 226, 4 + ((time * 14) % 12), "#99ccae");
  for (let j = 0; j < 5; j++)
    ripple(
      73 + 80 * j,
      99 + ((j * 41) % 120),
      6 + ((time * 7 + j * 7) % 18),
      "#43988a",
    );
  box(0, 0, 480, 28, dark);
  box(0, 27, 480, 1, gold);
  box(0, 268, 480, 36, dark);
  box(0, 268, 480, 1, gold);
  if (!mode) {
    text(240, 10, tr("FIRST TO THREE PEARLS", "真珠を３回運んだら勝ち"), cream);
    for (let i = 0; i < 2; i++) {
      let a = time * 0.59 + i * Math.PI;
      fish(
        240 + (i ? -139 : 139) + 23 * Math.cos(a),
        177 + 49 * Math.sin(a),
        Math.atan2(Math.cos(a), -0.47 * Math.sin(a)),
        i,
        1.65,
      );
    }
    ctx.drawImage(images.logo, 105, 69);
    options().forEach((name, i) =>
      sign(
        240,
        141 + i * 22,
        112,
        name,
        hover === i || (i === 0 && hover < 0) ? "#a52e26" : ink,
      ),
    );
    text(
      240,
      277,
      tr("SWIM THE PEARL BACK TO YOUR GATE", "真珠を自分の門まで運ぼう"),
    );
    text(
      240,
      290,
      tr(
        "DASH INTO THE CARRIER TO STEAL IT",
        "ダッシュで体当たりして真珠を奪おう",
      ),
      gold,
    );
    return;
  }
  for (let i = 0; i < 2; i++) {
    const x = i ? 358 : 45;
    text(
      x,
      10,
      (i ? tr("GOLD", "金") : tr("RED", "赤")) +
        " " +
        (mode === "two"
          ? i
            ? "P2"
            : "P1"
          : i === slot
            ? tr("YOU", "自分")
            : link
              ? tr("PAL", "相手")
              : "CPU"),
      i ? gold : red,
    );
    for (let j = 0; j < 3; j++) {
      let u = x + 40 + 15 * j;
      if (j < shown.score[i]) pearl(u, 13, 5);
      else ripple(u, 13, 6, "#799094");
    }
  }
  text(
    240,
    10,
    shown.pause
      ? tr("NEXT ROUND", "次の勝負")
      : shown.owner < 0
        ? tr("GRAB THE PEARL", "真珠を取ろう")
        : mode === "two"
          ? shown.owner
            ? tr("GOLD HAS IT", "金が持っている")
            : tr("RED HAS IT", "赤が持っている")
          : shown.owner !== slot
            ? tr("DASH TO STEAL", "ダッシュで奪おう")
            : slot
              ? tr("RETURN RIGHT", "右の門へ")
              : tr("RETURN LEFT", "左の門へ"),
  );
  const bodies = [local, opponent()];
  for (let i = 0; i < 2; i++)
    for (let j = 3; j < paths[i].length; j += 4) {
      let [x, y] = paths[i][j],
        b = bodies[i];
      if (norm(x - 0.4 * b.x, y - 0.4 * b.y) > 6)
        ripple(x, y, 3 + j / 2, b.dash ? cream : j < 9 ? "#97d9ba" : "#51a391");
    }
  let auth = shown.fish[slot],
    rx = auth.x * 0.4,
    ry = auth.y * 0.4;
  if (ghost) {
    let dx = rx - local.x * 0.4,
      dy = ry - local.y * 0.4,
      n = norm(dx, dy);
    for (let j = 0; j < n; j += 5)
      box(rx - (dx * j) / n, ry - (dy * j) / n, 2, 2, cream);
    fish(rx, ry, Math.atan2(auth.dy, auth.dx), slot, 1, true);
    ripple(rx, ry, 15, cream);
  }
  bodies.forEach((b, j) => {
    let x = b.x * 0.4,
      y = b.y * 0.4,
      i = j ^ slot;
    fish(x, y, Math.atan2(b.dy, b.dx), i);
    if (!j || mode === "two") {
      for (let a = 0; a < 4; a++)
        box(x - a, y + 15 - a, 2 * a + 1, 1, !j ? cream : gold);
      if (b.cool) {
        box(x - 9, y + 17, 18, 2, ink);
        box(x - 9, y + 17, 18 - b.cool / 5, 2, gold);
      }
    }
    if (shown.owner === i) pearl(x, y - 17);
    if (b.stun) text(x, y - 17, "!!!", gold);
  });
  if (shown.owner < 0) pearl(shown.pearl[0] * 0.4, shown.pearl[1] * 0.4);
  if (shown.pause)
    sign(
      240,
      140,
      140,
      (shown.owner ? tr("GOLD", "金") : tr("RED", "赤")) +
        (Math.max(...shown.score) >= 3
          ? tr(" WINS!", "の勝ち！")
          : tr(" SCORES!", "が得点！")),
    );
  if (stats) {
    let [delay, drop] = profiles[profile];
    text(
      78,
      275,
      tr("L  SIM ", "L 模擬通信 ") +
        Math.round((delay * 2000) / 60) +
        "MS " +
        Math.round(drop * 100) +
        "%",
      gold,
    );
    text(
      239,
      275,
      tr("P  PREDICT ", "P 予測 ") + (predict ? "ON" : "OFF"),
      cream,
    );
    text(389, 275, tr("G  GHOST ", "G 残像 ") + (ghost ? "ON" : "OFF"), cream);
    text(
      201,
      290,
      (link
        ? (channel && peer === null
            ? tr("TAB ", "タブ ")
            : tr("PEER ", "相手 ")) +
          (rtt ?? "--") +
          "MS"
        : tr("SITE ", "サイト ") + (sitePing ?? "--") + "MS") +
        "  ACK " +
        ackAge +
        tr("MS  REPLAY ", "MS  再生 ") +
        (predict ? pending : 0) +
        tr("  FIX ", "  補正 ") +
        correction +
        tr("PX  DROP ", "PX  損失 ") +
        loss,
      gold,
    );
    for (let i = 0; i < latencies.length; i++) {
      let h = Math.min(12, 1 + latencies[i] / 36);
      box(409 + i, 299 - h, 1, h, h > 8 ? red : cream);
    }
  } else {
    text(
      240,
      282,
      mode === "two"
        ? tr(
            "RED  WASD + SPACE     GOLD  ARROWS + ENTER",
            "赤 WASD + SPACE    金 矢印 + ENTER",
          )
        : link
          ? "PING " +
            (rtt ?? "--") +
            tr(
              " MS     SPACE DASH     L NETWORK",
              " MS    SPACE ダッシュ   L 通信",
            )
          : tr(
              "WASD SWIM    SPACE DASH    L NETWORK    ESC MENU",
              "WASD 泳ぐ   SPACE ダッシュ   L 通信   ESC メニュー",
            ),
    );
  }
}
// Invite exchange is manual so the static build needs no signaling service.
function closePair() {
  quit();
  $("pair").close();
  $("out").value = $("incoming").value = $("info").textContent = "";
  $("copy").disabled = true;
  $("host").disabled = false;
}
function bind(channel, isHost) {
  link = channel;
  channel.onopen = () => {
    if (channel !== link) return;
    clearTimeout(timer);
    $("pair").close();
    start(isHost ? "host" : "guest");
    stats = true;
  };
  channel.onmessage = (event) => {
    if (
      !mode ||
      channel !== link ||
      typeof event.data !== "string" ||
      event.data.length > 3200
    )
      return;
    try {
      const packet = JSON.parse(event.data);
      if (!packet) return;
      if (Number.isFinite(packet.probe)) send({ echo: packet.probe });
      else if (packet.echo === probe)
        rtt = Math.round(performance.now() - probe);
      else if (isHost && packet.cmd) ingest(remoteCmd, packet.cmd);
      else if (
        !isHost &&
        packet.snap &&
        validSnapshot(packet) &&
        down.length < 80
      )
        enqueue(down, packet);
    } catch {}
  };
  channel.onclose = () => {
    if (link === channel) {
      closePair();
      $("pair").showModal();
      $("info").textContent = tr(
        "Your friend disconnected. Exchange new codes to play again.",
        "対戦相手が切断しました。新しいコードを交換して再接続してください。",
      );
    }
  };
}
function validSnapshot({ snap: s, ack }) {
  return (
    Number.isSafeInteger(ack) &&
    Number.isSafeInteger(s.tick) &&
    [0, 1, -1].includes(s.owner) &&
    Number.isSafeInteger(s.round) &&
    Number.isSafeInteger(s.pause) &&
    Array.isArray(s.score) &&
    s.score.length === 2 &&
    s.score.every((x) => Number.isInteger(x) && x >= 0 && x <= 3) &&
    Array.isArray(s.pearl) &&
    s.pearl.length === 2 &&
    s.pearl.every(Number.isFinite) &&
    Array.isArray(s.fish) &&
    s.fish.length === 2 &&
    s.fish.every((f) =>
      ["x", "y", "dx", "dy", "vx", "vy", "stun", "dash", "cool"].every(
        (k) => Number.isFinite(f[k]) && Math.abs(f[k]) <= 2000,
      ),
    )
  );
}
// Same-browser fallback for reviewers testing with two windows on a restricted network.
// It uses a random session id from the invite and never broadcasts the connection codes.
function localRoute(id, host) {
  if (!window.BroadcastChannel || !/^\w{32}$/.test(id)) return;
  const bus = (channel = new BroadcastChannel("koi-" + id));
  let wire;
  bus.onmessage = (e) => {
    if (channel !== bus) return;
    if (e.data === "bye") {
      if (wire) wire.onclose();
      return;
    }
    if (!wire && e.data === (host ? "guest" : "host")) {
      if (host) bus.postMessage("host");
      if (link) link.onclose = null;
      if (peer) {
        peer.onconnectionstatechange = null;
        peer.ondatachannel = null;
        peer.close();
        peer = null;
      }
      wire = {
        readyState: "open",
        bufferedAmount: 0,
        send: (data) => bus.postMessage(data),
      };
      bind(wire, host);
      wire.onopen();
    } else if (wire) wire.onmessage(e);
  };
  if (!host) bus.postMessage("guest");
}
function failPair() {
  closePair();
  if (!$("pair").open) $("pair").showModal();
  $("info").textContent = tr(
    "No direct route. Try a different network or choose Two players for one keyboard.",
    "直接接続できません。別の回線か「ふたりで遊ぶ」をお試しください。",
  );
}
async function pair(host) {
  audio();
  $("info").textContent = tr("Preparing connection...", "接続準備中…");
  $("accept").disabled = true;
  try {
    const incoming = host ? null : JSON.parse(atob($("incoming").value.trim()));
    if (!host && incoming.type !== (peer ? "answer" : "offer")) throw Error();
    if (peer) {
      const current = peer;
      await current.setRemoteDescription(incoming);
      if (current === peer && !mode) {
        $("info").textContent = tr("Connecting...", "接続中…");
        timer = setTimeout(failPair, 16000);
      }
      return;
    }
    const id = host
      ? Array.from(crypto.getRandomValues(new Uint8Array(16)), (n) =>
          n.toString(16).padStart(2, "0"),
        ).join("")
      : incoming.room;
    const pc = (peer = new RTCPeerConnection({
      iceServers: [{ urls: "stun:stun.l.google.com:19302" }],
    }));
    $("host").disabled = true;
    pc.onconnectionstatechange = () => {
      if (pc === peer && pc.connectionState === "failed") {
        closePair();
        if (!$("pair").open) $("pair").showModal();
        $("info").textContent = tr(
          "Direct connection failed. Try another network or local play.",
          "接続に失敗しました。別の回線かローカル対戦をお試しください。",
        );
      }
    };
    if (host) localRoute(id, true);
    if (host)
      bind(
        pc.createDataChannel("pond", { ordered: false, maxRetransmits: 0 }),
        true,
      );
    else {
      pc.ondatachannel = (e) => bind(e.channel, false);
      await pc.setRemoteDescription(incoming);
    }
    await pc.setLocalDescription(
      host ? await pc.createOffer() : await pc.createAnswer(),
    );
    if (pc.iceGatheringState !== "complete")
      await new Promise((resolve) => {
        pc.onicegatheringstatechange = () => {
          if (pc.iceGatheringState === "complete") resolve();
        };
        setTimeout(resolve, 4800);
      });
    if (pc !== peer) return;
    $("out").value = btoa(
      JSON.stringify({ ...pc.localDescription.toJSON(), room: id }),
    );
    $("copy").disabled = false;
    if (!host) {
      localRoute(id, false);
      timer = setTimeout(failPair, 90000);
    }
    $("incoming").value = "";
    $("info").textContent = host
      ? tr(
          "Send your invite. Paste the reply below.",
          "招待コードを送り、届いた返信コードを下に貼り付けてください。",
        )
      : tr(
          "Send your reply to the host. Keep this window open.",
          "招待した人に返信コードを送り、この画面を開いたままお待ちください。",
        );
  } catch {
    if (peer?.signalingState !== "have-local-offer") closePair();
    if (!$("pair").open) $("pair").showModal();
    $("info").textContent = tr(
      "Check the code or try a browser with WebRTC support.",
      "コードを確認するか、WebRTC対応のブラウザをお試しください。",
    );
  } finally {
    $("accept").disabled = false;
  }
}
$("host").onclick = () => pair(true);
$("accept").onclick = () => pair(false);
$("cancel").onclick = closePair;
$("pair").oncancel = closePair;
$("copy").onclick = async () => {
  try {
    await navigator.clipboard.writeText($("out").value);
    $("info").textContent = tr(
      "Copied. Send this code privately.",
      "コピーしました。個別のチャットで送ってください。",
    );
  } catch {
    $("out").select();
    $("info").textContent = tr(
      "Copy the selected code.",
      "選択されたコードをコピーしてください。",
    );
  }
};
function choose(i) {
  if (i === 3) {
    closePair();
    $("pair").showModal();
    return;
  }
  start(["solo", "two", "lab"][i]);
}
function option(x, y) {
  let i = Math.floor((y - 139) / 22);
  return Math.abs(x - 240) < 65 && i >= 0 && i <= 3 ? i : -1;
}
function pos(e) {
  const b = canvas.getBoundingClientRect();
  return [
    ((e.clientX - b.left) * 480) / b.width,
    ((e.clientY - b.top) * 304) / b.height,
  ];
}
function toggle(k) {
  if (!stats) {
    stats = true;
    ghost = true;
  }
  if (k === "KeyL") profile = (profile + 1) % profiles.length;
  if (k === "KeyG") ghost = !ghost;
  if (k === "KeyP") predict = !predict;
}
canvas.onpointermove = (e) => {
  if (!mode) {
    hover = option(...pos(e));
    canvas.style.cursor = hover < 0 ? "default" : "pointer";
  }
};
canvas.onpointerdown = (e) => {
  canvas.focus();
  const [x, y] = pos(e);
  if (!mode) {
    let i = option(x, y);
    if (i >= 0) choose(i);
  } else if (y >= 268) {
    if (stats) toggle(x < 160 ? "KeyL" : x < 320 ? "KeyP" : "KeyG");
    else net();
  } else edge[0] = 16;
};
window.onkeydown = (e) => {
  if (
    $("guide").open ||
    $("pair").open ||
    (e.target.tagName === "BUTTON" && ["Space", "Enter"].includes(e.code))
  )
    return;
  const k = e.code;
  if (
    [
      "Space",
      "Enter",
      "ArrowUp",
      "ArrowDown",
      "ArrowLeft",
      "ArrowRight",
    ].includes(k)
  )
    e.preventDefault();
  if (e.repeat) return;
  if (!mode) {
    if (k === "ArrowDown" || k === "ArrowUp")
      hover = (Math.max(0, hover) + (k === "ArrowDown" ? 1 : 3)) % 4;
    if (k === "Enter") choose(Math.max(0, hover));
    if (k === "Digit2") choose(1);
    if (k === "KeyL") choose(2);
    return;
  }
  keys.add(k);
  if (k === "Escape") quit();
  if (k === "Space") edge[0] = 16;
  if (k === "Enter" && mode === "two") edge[1] = 16;
  if (["KeyP", "KeyG", "KeyL"].includes(k)) toggle(k);
};
window.onkeyup = (e) => keys.delete(e.code);
window.addEventListener("pagehide", quit);
window.onblur = () => {
  keys.clear();
  touch = 0;
};
$("home").onclick = () => {
  quit();
  canvas.focus();
};
$("sound").onclick = () => {
  audio();
  sound = !sound;
  soundLabel();
  canvas.focus();
};
$("net").onclick = () => {
  if (!mode) choose(2);
  else net();
  canvas.focus();
};
$("help").onclick = () => {
  $("guide").showModal();
  paused = !link;
  keys.clear();
};
$("guide").onclose = () => {
  paused = false;
  canvas.focus();
};
$("full").onclick = async () => {
  try {
    if (document.fullscreenElement) await document.exitFullscreen();
    else await document.documentElement.requestFullscreen();
  } catch {
    $("full").textContent = tr("Use browser zoom", "ブラウザで拡大");
  }
  canvas.focus();
};
$("dash").onpointerdown = (e) => {
  e.preventDefault();
  edge[0] = 16;
};
function steer(e) {
  const b = $("pad").getBoundingClientRect(),
    x = e.clientX - b.left - b.width / 2,
    y = e.clientY - b.top - b.height / 2,
    m = norm(x, y);
  const u = Math.min(1, 30 / (m || 1));
  $("nub").style.transform = "translate(" + x * u + "px," + y * u + "px)";
  const d = Math.max(7, m * 0.38);
  touch = (x < -d ? 1 : x > d ? 2 : 0) | (y < -d ? 4 : y > d ? 8 : 0);
}
$("pad").onpointerdown = (e) => {
  $("pad").setPointerCapture(e.pointerId);
  steer(e);
};
$("pad").onpointermove = (e) => {
  if ($("pad").hasPointerCapture(e.pointerId)) steer(e);
};
$("pad").onlostpointercapture = () => {
  touch = 0;
  $("nub").style.transform = "none";
};
let last = 0,
  elapsed = 0;
function frame(now) {
  time = now / 1000;
  elapsed += Math.min(0.15, (now - last) / 1000);
  last = now;
  while (elapsed >= 1 / 60) {
    tick();
    elapsed -= 1 / 60;
  }
  draw();
  requestAnimationFrame(frame);
}
setupLanguage();
ready.then(() => requestAnimationFrame(frame));
