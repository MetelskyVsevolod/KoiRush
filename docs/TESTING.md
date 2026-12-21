[English](../README.md) · [日本語のガイド](TESTING.ja.md)

# Run Koi Rush locally

## Desktop and LAN

On Linux or macOS with Mono, WinForms, libgdiplus and a graphical session, run these commands from the repository root.

```sh
mcs -optimize+ -r:System.Drawing -r:System.Windows.Forms -out:KoiRush.exe Assets/Core/*.cs Packages/com.metelsky.syncshoal/Runtime/Core/*.cs Desktop/Runner.cs
mono KoiRush.exe
```

Press Enter for solo, B for language, Tab for statistics and Esc to leave. Move with WASD or the arrows and dash with Space. The cream arrow marks your fish and the bar shows dash recovery. Solo uses an ephemeral loopback port.

Press H to host and J to join. For another computer, replace 127.0.0.1 with the host’s IPv4 address using Backspace. Press Enter to connect. The first player takes red. For a dedicated server, run `mono KoiRush.exe --server` and join from two clients. Stop that process to end the server. Use only a trusted LAN. There is no authentication or NAT traversal. Keep UDP 39721 off the public Internet.

Desktop PING times a command until its first acknowledgment, including artificial delay and scheduling. ACK uses simulation ticks and includes snapshot cadence. The readings can differ, especially in recordings.

## Automated checks

Close any LAN host before running the C# tests. Node 22+ checks browser prediction, UI language and host/guest communication using a mock channel.

```sh
node Tests/browser.cjs
mcs -out:Checks.exe Assets/Core/*.cs Packages/com.metelsky.syncshoal/Runtime/Core/*.cs Tests/Checks.cs
mono Checks.exe
```

The command-line checks in Tests/Checks.cs create real IPv4 UDP sockets and step the simulation in a fixed order without waiting for wall time. Run Tests/run.sh with Mono or compile the checks in a Visual Studio developer prompt.

```
csc /codepage:65001 /out:Checks.exe Assets\Core\*.cs Packages\com.metelsky.syncshoal\Runtime\Core\*.cs Tests\Checks.cs
Checks.exe
```

Three clients also compete for two slots. The waiting client must stay offline during the grace period and join only in the expired slot. On the reference run the 20 assertions passed, including 12 scores in 3,600 ticks with one impaired client. The score count is an observation and can vary with socket scheduling. This does not measure Internet latency, production capacity or frame rate.

### Review with two clients

1. Run the desktop runner twice. In one window press H. In the other press J, then Enter. The second fish should replace the bot and both windows should agree on the score.
2. On the joining client press L twice and G once. Change direction and dash. A broken white ring follows behind your fish. Press P and compare how long it takes for turns to appear. Check that the host still sees one authoritative score.
3. Exit the guest with Esc. After three seconds the CPU should take control of the vacant side. Rejoin to take it back.
4. For a cross-runtime check repeat with a Unity player in place of one runner. This is a manual test to run on an editor-equipped workstation.

### Capture

The desktop runner's --capture option writes menu.png and match.png to the current directory. --film writes 480 numbered PNGs and chimes.wav to the current directory. Use an empty directory for these options. The film uses scripted local steering with a live loopback server and a bot opponent. The recording switches latency profiles and prediction during play.

Append `--ja` to either capture command for Japanese output. To regenerate the embedded glyphs after editing the Japanese text in Pond.cs, install Pillow and run `python Tools/glyphs.py /path/to/NotoSansCJK-Bold.ttc` from the repository root.
