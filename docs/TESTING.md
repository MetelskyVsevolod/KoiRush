# Reproducing the demo

The command-line checks in Tests/Checks.cs create real IPv4 UDP sockets and step the simulation in a fixed order without waiting for wall time. Run Tests/run.sh with Mono or compile the checks in a Visual Studio developer prompt.

```
csc /out:Checks.exe Assets\Core\*.cs Tests\Checks.cs
Checks.exe
```

On the reference run the 16 assertions passed, including 12 scores in 3,600 ticks with one impaired client. The score count is an observation and can vary with socket scheduling. This does not measure Internet latency, production capacity or frame rate.

### Review with two clients

1. Run the desktop runner twice. In one window press H. In the other press J, then Enter. The second fish should replace the bot and both windows should agree on the score.
2. On the joining client press L twice and G once. Change direction and dash. A broken white ring follows behind your fish. Press P and compare how long it takes for turns to appear. Check that the host still sees one authoritative score.
3. Exit the guest with Esc. After three seconds the CPU should take control of the vacant side. Rejoin to take it back.
4. For a cross-runtime check repeat with a Unity player in place of one runner. This is a manual test to run on an editor-equipped workstation.

### Capture

The desktop runner's --capture option writes menu.png and match.png to the current directory. --film writes 480 numbered PNGs and chimes.wav to the current directory. Use an empty directory for these options. The film uses scripted local steering with a live loopback server and a bot opponent. The recording switches latency profiles and prediction during play.
