"use strict";
let japanese = false;
const tr = (en, ja) => (japanese ? ja : en);
function soundLabel() {
  $("sound").textContent = sound
    ? tr("Sound on", "音あり")
    : tr("Sound off", "音なし");
}
function applyLanguage() {
  document.documentElement.lang = tr("en", "ja");
  document.title = tr("Koi Rush • Pond race", "Koi Rush • 鯉の真珠争奪戦");
  document
    .querySelector('meta[name="description"]')
    .setAttribute(
      "content",
      tr(
        "A pixel-art race for three pearls. Play solo, challenge a friend or test movement under network delay.",
        "真珠をめぐるドット絵の鯉の対戦ゲーム。ひとりでも友達とでも遊べます。通信遅延の影響も体験できます。",
      ),
    );
  canvas.setAttribute(
    "aria-label",
    tr(
      "Koi Rush. Enter for solo, 2 for two players, L for a latency experiment.",
      "Koi Rush。Enterでひとり、2でふたり、Lで通信テスト。",
    ),
  );
  for (const el of document.querySelectorAll("[data-ja]")) {
    el.dataset.en ??= el.textContent.trim();
    el.textContent = tr(el.dataset.en, el.dataset.ja);
  }
  const labels = {
    language: tr("日本語", "English"),
    home: tr("Menu", "メニュー"),
    net: tr("Network test", "通信テスト"),
    help: tr("How to play", "遊び方"),
    full: tr("Full screen", "全画面"),
    dash: tr("Dash", "ダッシュ"),
    host: tr("Create invite", "招待を作成"),
    copy: tr("Copy my code", "自分のコードをコピー"),
    accept: tr("Use their code", "相手のコードを使う"),
    cancel: tr("Cancel", "キャンセル"),
  };
  for (const [key, label] of Object.entries(labels)) $(key).textContent = label;
  $("language").lang = tr("ja", "en");
  soundLabel();
  for (const id of ["out", "incoming"]) {
    const label =
      id === "out"
        ? tr("Your code", "自分のコード")
        : tr("Paste their code here", "相手のコードを貼り付けてください");
    $(id).placeholder = label;
    $(id).setAttribute("aria-label", label);
  }
}
function setupLanguage() {
  let lang;
  try {
    lang = localStorage.getItem("koi-lang");
  } catch {}
  if (window.location) {
    const query = new URLSearchParams(window.location.search).get("lang");
    if (["en", "ja"].includes(query)) lang = query;
  }
  japanese = lang
    ? lang === "ja"
    : (window.navigator?.language?.startsWith("ja") ?? false);
  applyLanguage();
  $("language").onclick = () => {
    japanese = !japanese;
    applyLanguage();
    const lang = document.documentElement.lang;
    try {
      localStorage.setItem("koi-lang", lang);
    } catch {}
    const url = new URL(window.location.href);
    url.searchParams.set("lang", lang);
    window.history.replaceState(null, "", url);
    canvas.focus();
  };
}
