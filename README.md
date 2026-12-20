# Koi Rush

A pearl drops into a garden pond. Bring it back to your gate three times to win. A well-timed dash can steal it from the other fish, but missing leaves you without a dash for a second and a half.

![Two koi circling the garden pond](docs/title.png)

## Browser edition

[Play Koi Rush](https://koi-rush-pond-duel.metelskyvsevolod.chatgpt.site/)

Choose **Network test**. Hold D, dash with Space and make a sharp turn. The pale fish is the latest acknowledged position. Press P to turn off prediction, then repeat. L cycles added round-trip delays of 0, 133, 233 and 400 ms with 0%, 0%, 8% and 12% loss respectively. G toggles the ghost. The graph shows the age of acknowledged input samples. SITE is the elapsed HTTP request time for a tiny same-origin file every five seconds while statistics are shown locally. It is independent of the simulated delay. PEER measures the direct data channel, TAB measures the same-browser channel. These are application timings including scheduling overhead. Background tabs may throttle the simulation.

**Solo race** plays against a bot. **Two players** shares one keyboard (WASD and Space, arrows and Enter). **Play online** pairs two players by exchanging connection codes privately. The host runs the authoritative simulation and the guest sends inputs. The browser uses an unordered WebRTC data channel, with Google STUN and no TURN relay. Only exchange codes with trusted people because they can reveal network addresses. Networks that block direct connections can prevent pairing. A pair of windows in the same browser can use a BroadcastChannel, labeled TAB. Keep both windows visible.

This is a JavaScript port of the C# game. The browser and desktop builds use separate protocols and cannot cross-play. The browser version uses the art exported from the C# renderer by Tools/Export.cs. Run `node Tests/browser.cjs` with Node 22+ to check simulation and message flow using a mock channel.

**GitHub Pages** — The static browser build lives in docs. Serve the main branch's /docs directory with GitHub Pages. It needs no build step. To preview locally, run `python -m http.server 8000 --directory docs` and open http://localhost:8000.

## Desktop play

- **Unity 6.3** — Open this folder in Unity Hub. The project targets 6000.3.6f1 with the built-in render pipeline. Use the legacy Input Manager or Both. Press Play in an empty scene and focus the Game view. A bootstrap component sets up the camera and audio automatically. For a desktop build, switch to a desktop target and select **KoiRush → Build desktop player**.
- **Windows desktop runner** — Run KoiRush.exe from the separate Windows archive or run build.cmd from a Visual Studio Developer Command Prompt with Roslyn and .NET Framework 4.8 installed. This small WinForms host uses the same game, pixel renderer and UDP code as Unity.
- **Mac or Linux with Mono** — Run the commands below. The graphical runner needs WinForms, libgdiplus and a desktop session.

```sh
mcs -optimize+ -r:System.Drawing -r:System.Windows.Forms -out:KoiRush.exe Assets/Core/*.cs Desktop/Runner.cs
mono KoiRush.exe
```

Press **Enter** for solo. Swim with **WASD** or the arrow keys. Press **Space** to dash in your current direction. The cream arrow marks your fish. Go left for red and right for gold. The small bar beneath your fish shows dash recovery. **Esc** leaves the match.

**Two players** — Press **H** to host. In a second instance press **J** and **Enter** for the same machine. On a second computer on the same trusted network, use Backspace to replace 127.0.0.1 with the host's LAN IPv4 address before pressing Enter. The first connected player takes red. A bot fills the empty seat, including after three seconds of silence. A new player takes over the current fish and score. Solo runs on an ephemeral loopback port. Only LAN hosting and the standalone server listen on UDP 39721.

**Dedicated server** — Run the desktop executable with `--server` and join from two clients. Stop that process to end the server. Use a trusted LAN only. The demo has no authentication, relay, matchmaking or NAT traversal. Do not expose its port to the public Internet.

## Try the networking experiment

![Prediction enabled with an authoritative ghost behind the red fish](docs/latency.png)

1. In solo play, press **Tab** for the network display. Even the local player sends real UDP packets.
2. Press **L** once to add four ticks of delay in each direction. Press **G** to show the latest confirmed position as a white ripple. Swim in tight turns and compare the two positions.
3. Toggle **P** to disable prediction. You'll see movement lag behind input. Switch it on again and the local fish responds immediately. The server still decides who owns the pearl.
4. Press **L** again for seven ticks of delay each way and an 8% drop probability per datagram. Try a dash. The input includes the last dash sequence so a single lost packet need not swallow a button press. Press **L** once more to clear impairment.

In the desktop runner PING measures the time from queuing an input to receiving its first acknowledgment, including artificial delay and tick scheduling. Fast-forward test captures do not have real-time pacing. ACK is the age of the acknowledged input in simulation milliseconds. It includes tick scheduling and snapshot cadence, so it can exceed the selected delay. REPLAY counts pending inputs replayed at the last snapshot. FIX is the last reconciliation displacement in world pixels before scaling to the pond. DROP counts simulated drops in both directions on this client.

## Code tour

| File | Responsibility |
| --- | --- |
| [Arena](Assets/Core/Arena.cs) | Fixed 60 Hz simulation, movement, collisions, bot steering, steal protection, scoring and match resets |
| [Server](Assets/Core/Server.cs) | Two UDP endpoints, bounded receives, command sequencing, stale input expiry, bot fallback and 20 Hz snapshots |
| [Protocol](Assets/Core/Protocol.cs) | Versioned little-endian datagrams. 13-byte input, 121-byte full state. No client-authored positions |
| [Client](Assets/Core/Client.cs) | Local prediction, input history, replay after acknowledgment, remote interpolation and delay/loss injection |
| [Session](Assets/Core/Session.cs) | Accumulator, lobby, controls and sound events |
| [Pond](Assets/Core/Pond.cs) and [PixelArt](Assets/Core/PixelArt.cs) | A 480 × 304 pixel buffer, custom lettering, seeded shoreline, fin motion and wakes |
| [Chimes](Assets/Core/Chimes.cs) | Synthesized sounds for dashes, pickups, steals, scores and victories |
| [Unity adapter](Assets/KoiRushGame.cs) and [desktop adapter](Desktop/Runner.cs) | Platform input, pixel presentation and audio output |

The server takes the most recent valid direction per tick. Faster senders cannot gain extra moves. Direction expires after nine missed ticks. The server accepts a repeated dash edge only if it is new and within nine sequence numbers of the latest command. Snapshots are self-contained so recovery does not depend on receiving a lost baseline.

The client resets to authoritative movement and replays unacknowledged commands from a 256-slot ring. The remote fish renders from a small snapshot history with an initial six-tick delay. The view holds the newest sample when it runs out. Stuns, steals and scoring are confirmed by the server. There is no hit rewind, so a close steal under high latency can look different on the two screens. The renderer and wire format favor clarity over scaling to large lobbies.

## Run checks

```sh
mcs -out:Checks.exe Assets/Core/*.cs Tests/Checks.cs
mono Checks.exe
```

Close any active LAN host first. The checks include real sockets, bot fallback, invalid input, a complete 3,600-tick two-client run under simulated impairment, and rejoining after a timeout. They do not require a Unity license. The Unity adapter and native Windows UI require separate platform checks.

The art, font and sound are generated by the included source. No Asset Store packages, art downloads or service credentials are required.
