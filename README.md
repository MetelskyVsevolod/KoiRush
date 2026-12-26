<p align="center"><a href="https://metelskyvsevolod.github.io/KoiRush/?lang=en"><img src="media/pond.png" width="960" alt="Koi Rush — play in your browser"></a></p>

<p align="center"><strong>English</strong>　·　<a href="README.ja.md">日本語</a></p>
<h3 align="center"><a href="https://metelskyvsevolod.github.io/KoiRush/?lang=en">▶ Play Koi Rush</a>　 · 　<a href="docs/TESTING.md">Run the demo locally</a></h3>

Two koi, one pearl. Carry it through your gate three times to win. Red swims left, gold swims right. A dash can steal the pearl, but miss and you’ll spend the next **1.5 seconds** watching your rival swim away.

![The koi chase the pearl past the stone lanterns and dash toward the gold gate](media/race.gif)

**Koi Rush** is a multiplayer game built around a question you can test in the first minute. How do you make a turn feel instant when the server takes a quarter of a second to answer?

The Unity game and Windows runner share a C# simulation and a UDP server. The [browser edition](docs/game.js) ports the game to JavaScript and uses the same pixel art. You can play without installing Unity. Browser and native players use separate protocols and cannot join each other.

## Pick a race

| Browser mode | How to play |
| --- | --- |
| **Solo race** | Race the bot. Swim with WASD or the arrow keys and dash with Space. On touchscreens, use the pad and Dash button. |
| **Two players** | Share a keyboard. Red uses WASD and Space. Gold uses the arrows and Enter. |
| **Play online** | Create an invite, send it privately, then paste the other player’s reply. The host runs the match and the guest sends inputs. |
| **Network test** | Race the bot with added delay and packet loss. Change the settings while you swim. |

Select **日本語** below the pond to change languages. The browser remembers your choice. In Unity or the desktop runner, press **B** at any time.

> **Playing online** • Only share codes with someone you trust. They can reveal IP addresses. WebRTC uses Google STUN without a TURN relay, so some networks block pairing. Two visible windows in the same browser can pair locally via BroadcastChannel.

## Try a turn at 233 ms

[Open the game](https://metelskyvsevolod.github.io/KoiRush/?lang=en), choose **Network test**, then hold **D** and turn up with **W**. The pale fish marks the last confirmed position. Press **P** to disable prediction and repeat the turn. Your fish now waits for confirmation before moving.

![Desktop recording showing the confirmed position, packet loss and prediction switching off and back on](media/delay-en.gif)

*Both clips use scripted steering against a bot on a live local UDP server. The desktop recording runs at capture speed, so its PING reading includes recording time.*

| Key | What changes |
| --- | --- |
| **L** | Added round-trip delay and loss. The browser cycles through 0 ms, 133 ms, 233 ms with 8% loss and 400 ms with 12% loss. Native builds use the first three, then **JITTER**. Each direction adds 1–9 ticks of delay per packet at 60 Hz with no simulated loss. **LATE** counts snapshots rejected during this session because their server tick was already seen or superseded. Press L again for **BURST**, then once more for LAN. |
| **P** | Predict movement locally or wait for the server. The server always decides steals and scores. |
| **G** | Show the confirmed position as a pale fish in the browser or a broken white ring on desktop. |

**Native burst test.** From LAN, press L four times, then dash as you enter BURST. The client drops the first six outgoing commands (100 ms) and repeats this every two seconds. Incoming snapshots still arrive. Watch DROP increase in groups of six. The next command repeats the dash sequence so the server can recover a missed dash once.

In the browser, **SITE** times a small HTTP request, **PEER** times a direct connection and **TAB** times a connection between windows. **SIM** is the artificial delay. **ACK** and the graph show the age of the last acknowledged input. **REPLAY** counts inputs reapplied after a snapshot, **FIX** shows the position correction in pixels and **DROP** counts simulated losses.

In native builds, **ACK** grows every simulation tick while the server is silent. **PING** holds the last measured round trip and **REPLAY** shows only the inputs actually reapplied at the last snapshot.

## Inside a match

| Source | What to look for |
| --- | --- |
| [Arena](Assets/Core/Arena.cs) | Movement, collisions, pickup protection, bot steering and scoring at 60 ticks per second. |
| [Server](Assets/Core/Server.cs) · [Protocol](Assets/Core/Protocol.cs) | A 13-byte input packet carries commands. The server sends self-contained 121-byte snapshots at 20 Hz. Clients never submit positions. |
| [Client](Assets/Core/Client.cs) | Reconciliation replays unacknowledged inputs from a 256-slot buffer. The remote fish interpolates snapshots starting six ticks behind. |
| [Session](Assets/Core/Session.cs) · [Unity](Assets/KoiRushGame.cs) · [Desktop](Desktop/Runner.cs) | Fixed-step timing, input, audio and platform adapters. |
| [Pond](Assets/Core/Pond.cs) · [Pixel art](Assets/Core/PixelArt.cs) · [Chimes](Assets/Core/Chimes.cs) | A 480 × 304 framebuffer, articulated fins, wakes and synthesized sound effects. |
| [Browser physics](docs/physics.js) · [Game](docs/game.js) · [Language](docs/language.js) | Browser simulation, WebRTC pairing, latency display and English/Japanese controls. |

The server accepts one direction per tick and expires it after nine missed ticks. Repeating the latest dash sequence helps a press survive packet loss without triggering a second dash. There’s no hit rewind, so two players can see a close steal differently under high latency.

The native client and server use [SyncShoal](Packages/com.metelsky.syncshoal) for UDP, simulated impairment, input replay and interpolation. This embedded package is pinned in [syncshoal.revision](Packages/syncshoal.revision). The game owns its wire format and movement rules. The browser demo uses JavaScript and WebRTC.

## Build and test

- **Unity 6.7 LTS** — Open the repository in Unity Hub with 6000.7.1f1. Use the built-in pipeline and Input Manager or Both. Press Play in an empty scene and focus the Game view. For a build, select a desktop target and **KoiRush → Build desktop player**.
- **Windows** — Run `build.cmd` in a Visual Studio Developer Command Prompt with Roslyn and .NET Framework 4.8.
- **Browser** — GitHub Pages serves the `docs` directory on `main`. Run `python -m http.server 8000 --directory docs` and open [localhost](http://localhost:8000). No bundler is required.

See the [test guide](docs/TESTING.md) for Mono builds, LAN setup, dedicated server, automated checks and recording. The Japanese bitmap lettering uses [Noto Sans CJK JP Bold](docs/OFL.txt). The [glyph generator](Tools/glyphs.py) is only needed when changing the character set.
