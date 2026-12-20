process.chdir(require("path").join(__dirname, "../docs"));
const fs = require("fs"),
  vm = require("vm"),
  assert = require("assert");
const read = (n) => fs.readFileSync(n, "utf8");
const js =
  read("physics.js") + "\n" + read("language.js") + "\n" + read("game.js");
function instance() {
  const ctx = new Proxy({}, { get: () => () => {} });
  const el = {
    getContext: () => ctx,
    focus() {},
    setAttribute() {},
    style: {},
    open: false,
  };
  const x = vm.createContext({
    window: { addEventListener() {} },
    document: {
      documentElement: {},
      querySelectorAll: () => [],
      querySelector: () => el,
      getElementById: () => el,
      createElement: () => el,
    },
    Image: class {
      decode() {}
    },
    requestAnimationFrame() {},
    structuredClone,
    performance,
  });
  vm.runInContext(js, x);
  return (str) => vm.runInContext(str, x);
}
const a = instance(),
  b = instance();
a("japanese=true;applyLanguage();draw()");
assert.equal(a("options()[2]"), "通信テスト");
a('draw();start("lab");keys.add("KeyD");tick();draw()');
assert(a("local.x>world.fish[0].x"));
a("for(let i=0;i<300;i++){if(i===55)keys.clear();tick();if(i%3===0)draw()}");
assert(a("loss>0&&pending>=14"));
a("start('two');keys.add('ArrowLeft'); for(let i=0;i<20;i++)tick();draw()");
assert(a("world.fish[1].x<985"));
a('start("host")');
b('start("guest")');
for (const f of [a, b])
  f(
    'var wire=[];bind({readyState:"open",bufferedAmount:0,send:s=>wire.push(s)},mode==="host");keys.add(slot?"KeyA":"KeyD")',
  );
for (let i = 0; i < 210; i++) {
  for (const [f, g] of [
    [a, b],
    [b, a],
  ]) {
    const packets = f("tick();draw();wire.splice(0)");
    for (const data of packets)
      g("link.onmessage({data:" + JSON.stringify(data) + "})");
  }
}
assert(b("lastSnapshot>195&&rtt!==null"));
assert(a("remoteCmd.n>195&&rtt!==null"));
assert(a("shown.owner") === b("shown.owner"));
console.log(
  "PASS menu, prediction, delay, drops, two keyboard players, host and guest message routing, ping and snapshots (mock channel)",
);
