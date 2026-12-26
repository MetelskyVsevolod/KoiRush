# SyncShoal

**0.6.2 · Unity 6.7 · C# · Experimental**

SyncShoal extracts the reusable networking code from [Koi Rush](https://github.com/MetelskyVsevolod/KoiRush). Keep game rules, authority checks and packet schemas in the game. Use the core in a headless server or Unity.

## Install and try

In Unity Package Manager choose **Install package from disk** and select this folder’s package.json. Alternatively copy the package into Packages/com.metelsky.syncshoal. Use only one installation per project. For Mono builds compile Runtime/Core/*.cs alongside the game. Run `bash Tests~/run.sh` with Mono installed. It checks SyncPose against a small stand-in for UnityEngine, not in Play Mode.

- **UdpChannel** connects to an IPv4 server or listens on loopback by default. Poll a bounded number of packets per simulation tick. A closed peer port only raises the `Unreachable` counter. Other network errors surface as SocketException. Trusted LAN prototypes only. No authentication, encryption, relay, guaranteed delivery or browser UDP.
- **PacketDelay** simulates FIFO delay and loss. Pass a seeded Random for repeatable runs.
- **InputHistory&lt;T&gt;** records local commands and timestamps. Check Contains before replaying from authoritative state. Use a fresh history per session.
- **SnapshotBuffer&lt;T&gt;** accepts increasing nonnegative server ticks. Clear on a clock reset. Advance once per simulation tick to get two snapshots and a clamped blend fraction.
- **Replica&lt;T&gt;** delivers spawn, state and despawn to an ISyncTarget&lt;T&gt;. Route validated messages by object ID. Keep each replica for the session, even across despawns. Increase generation before reusing an ID. Late packets cannot revive an old generation. The game must resend despawns or reconcile from a full roster.

## Simulated jitter / 遅延のゆらぎ

```csharp
var link = new SyncShoal.PacketDelay(new System.Random(725), allowReordering: true);
link.Enqueue(payload, tick, 1, 9, 0.08); // 1–9 ticks inclusive, 8% loss
while (link.TryTake(tick, out var packet)) Receive(packet);
```

Use one queue per direction. The default queue stays FIFO. With reordering enabled, earlier deadlines
win and ties retain send order. Use short simulation windows because insertion takes linear time.
For repeatable tests, replay the same inputs and seed on the same runtime. Packet loss is sampled
before delay. A fixed delay draws no jitter sample.

方向ごとにキューを用意します。既定は送信順です。並べ替えを有効にすると到着予定が早い順に取り出し、
同時刻なら送信順を維持します。挿入時間はキューの長さに比例するため、短い遅延のテストに適しています。
同じ実行環境、シード、入力で再現できます。上の例では 8% の損失判定後、1～9 ティックの遅延を加えます。

## Burst loss / 連続パケット損失

Call `link.SetLossBurst(120, 6)` before enqueueing tick 120. Every packet submitted on ticks 120–125
is dropped, even if several arrive on one tick. Tick 126 resumes the normal loss and jitter settings.
Queued packets still arrive. Forced drops count once in `Dropped` and consume no random draws.
A new call replaces the window. Pass zero duration to cancel. Query `link.InLossBurst(tick)` for the HUD.

120 ティック目の送信前に `link.SetLossBurst(120, 6)` を呼ぶと、120～125 ティックに投入した
全パケットが破棄され、126 ティック目に通常の設定へ戻ります。すでに待機中のパケットは届きます。
再設定で期間を置き換え、長さ 0 で解除できます。現在の状態は `link.InLossBurst(tick)` で確認できます。

## Route several objects / 複数のオブジェクトを振り分ける

Create one router per session and state type. Register each object once with its own target. The game must determine the sender from a trusted session. The router checks ownership but does not authenticate UDP peers. Use a new ID for an ownership change. Reuse an ID with a higher generation for the same owner only.

```csharp
// red and blue implement ISyncTarget<int>. Both can start at tick 1.
var scores = new SyncShoal.ReplicaRouter<int>();
scores.Register(10, 1, red);
scores.Register(11, 2, blue);
scores.Receive(1, 10, 0, 1, 7); // accepted
scores.Despawn(1, 11, 0, 2);    // ignored, only peer 2 owns object 11
```

セッションと状態の型ごとにルーターを作り、各 ID に専用の受信先と所有者を登録します。送信者は信頼できるセッションから判定してください。ルーター自体は UDP の送信者を認証しません。所有者が変わる場合は別の ID を使い、同じ所有者で ID を再利用する場合は世代番号を増やします。

## Late joins and missed removals / 途中参加と削除通知の再送

For each registered ID, send the last accepted state or removal on join and periodically thereafter.
Keep state immutable (reference types are retained by reference). Serialize the ID, generation, tick,
active flag and active state in your game protocol. Skip unseen IDs. Absence never means removal.
On receipt, call Restore with the trusted owner identity from the session. The same ordering and
ownership rules apply to live packets and checkpoints. Delivery and retry timing belong to the game.

```csharp
// In-memory example. Both routers have registered object 10 with owner 1.
if (scores.TryGetCheckpoint(10, out var update))
    viewer.Restore(1, 10, update);
```

参加時と定期的な再送時に、各 ID の最後に受理した状態または削除情報を送ります。
参照型の状態はコピーされないため、変更しないでください。未受信の ID は送信せず、
一覧にないだけで削除とは判断しません。受信側はセッションで確認した送信者 ID を
Restore に渡します。通常の更新と同じ所有者・世代・時刻の検証が適用されます。

## First remote object

Add SyncPose to an active parent and point Visual at its mesh child. Call on the Unity main thread after Awake from your own session handler.

```csharp
// fish is a SyncShoal.SyncPose mapped to a single network ID.
fish.Receive(0, 10, new UnityEngine.Pose(UnityEngine.Vector3.zero, UnityEngine.Quaternion.identity));
fish.Despawn(0, 11);
fish.Receive(0, 12, default(UnityEngine.Pose)); // returns false
fish.Receive(1, 0, new UnityEngine.Pose(UnityEngine.Vector3.right, UnityEngine.Quaternion.identity));  // new generation
```

The first accepted pose shows the child. Despawn hides it. Disabling the component or its object hides the child but keeps tracking, so it returns at the latest pose. For custom data implement Capture, OnSpawn, Apply and OnDespawn on your target. Capture is an explicit sender hook. The adapter does not automatically send transforms, create prefabs or assign ownership. Koi Rush uses its own swimmer simulation and rendering.

For owner checks, register the component as a target after Awake. Choose one update path per
component for the session. The router and direct Receive each maintain their own tick history.

```csharp
var poses = new SyncShoal.ReplicaRouter<UnityEngine.Pose>();
poses.Register(12, 3, fish); // object 12 belongs to peer 3
poses.Receive(3, 12, 1, 10, pose); // derive sender 3 from the trusted session
poses.Despawn(3, 12, 1, 11);
```

## 日本語

Unity 6.7 向けの試作版です。Package Manager の「ディスクからパッケージをインストール」で package.json を選択します。UDP 通信、遅延とパケットロスの再現、入力の再適用、スナップショット補間を提供します。UDP は信頼できる LAN 内で使用してください。相手のポートが閉じている場合は例外を出さず、`Unreachable` の値を増やして通信を続けます。ブラウザ版の通信は対象外です。

所有者を検証する場合は Awake 後に SyncPose を ReplicaRouter に登録します。直接受信とルーター経由では時刻を別々に管理するため、同じコンポーネントでは一方だけを使ってください。

有効な親に SyncPose を追加し、表示用の子を Visual に指定します。受信側で検証した姿勢を Receive に渡し、削除時は Despawn を呼びます。無効にしている間は表示用の子を隠したまま更新を受け取り、再び有効にすると最新の姿勢で表示します。同じ ID の再利用時は世代番号を増やします。独自の状態には ISyncTarget&lt;T&gt; を実装します。送信処理、所有権の判定、パケット形式はゲーム側で管理します。

## Update a consumer / 更新手順

From a clean standalone checkout at a tested revision, run `python3 Tools~/install.py ../KoiRush` with the game directory as the argument. Review and commit the embedded package and Packages/syncshoal.revision together after the game tests pass. The installer rejects local changes and non-forward updates. It does not commit or push.

テスト済みのコミットをチェックアウトし、ゲームのディレクトリを指定して上記のコマンドを実行します。ゲームのテスト後、パッケージとリビジョンファイルを一緒にコミットしてください。

## UDP lifecycle demo / UDP ライフサイクルの実行例

From the repository root with the .NET 9 SDK, run the demo first and the core checks second.
.NET 9 SDK を使い、リポジトリのルートでデモ、コアテストの順に実行します。

```sh
dotnet run --project Samples~/Lifecycle
dotnet run --project Samples~/Lifecycle -p:CoreChecks=true
```

Alternatively, run the sample with Mono / Mono でも実行できます。

```sh
mkdir -p Samples~/Lifecycle/bin
mcs -warnaserror+ -out:Samples~/Lifecycle/bin/Lifecycle.exe Runtime/Core/*.cs Samples~/Lifecycle/Lifecycle.cs
mono Samples~/Lifecycle/bin/Lifecycle.exe
```

Three loopback sockets carry 13 datagrams for one beacon. A second sender attempts to move and remove the first sender’s object. The demo uses the source port as a local peer ID only. The sender holds back selected
snapshots to reproduce late delivery. Watch the beacon stay hidden after a delayed spawn
and remain at x=30 when an old removal arrives. Success prints 3 spawns, 4 state
applications and 3 despawns. The five-byte format is for this local trace only.
This exercises the C# core outside Unity Play mode.

ループバック上の三つのソケットで、ビーコン1個分のデータグラムを13回送ります。所有者以外からの移動と削除は無視されます。ポート番号を ID として使うのはローカルデモのみです。
送信側で一部の状態を保留し、到着順の逆転を再現します。遅れて生成通知が届いても
ビーコンは非表示のままで、ID の再利用後に古い削除通知が届いても位置は x=30 のままです。
成功時は生成3回、状態適用4回、削除3回と表示されます。5バイト形式はこのローカルデモ専用です。
Unity のプレイモード外で C# コアを検証します。
