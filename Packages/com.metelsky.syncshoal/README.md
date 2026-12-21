# SyncShoal

**0.1.0 · Unity 6.7 · C# · Experimental**

SyncShoal extracts the reusable networking code from [Koi Rush](https://github.com/MetelskyVsevolod/KoiRush). Keep game rules, authority checks and packet schemas in the game. Use the core in a headless server or Unity.

## Install and try

In Unity Package Manager choose **Install package from disk** and select this folder’s package.json. Alternatively copy the package into Packages/com.metelsky.syncshoal. Use only one installation per project. For Mono builds compile Runtime/Core/*.cs alongside the game. Run `bash Tests~/run.sh` with Mono installed.

- **UdpChannel** connects to an IPv4 server or listens on loopback by default. Poll a bounded number of packets per simulation tick. Network errors surface as SocketException. Trusted LAN prototypes only. No authentication, encryption, relay, guaranteed delivery or browser UDP.
- **PacketDelay** simulates FIFO delay and loss. Pass a seeded Random for repeatable runs.
- **InputHistory&lt;T&gt;** records local commands and timestamps. Check Contains before replaying from authoritative state. Use a fresh history per session.
- **SnapshotBuffer&lt;T&gt;** accepts increasing nonnegative server ticks. Clear on a clock reset. Advance once per simulation tick to get two snapshots and a clamped blend fraction.
- **Replica&lt;T&gt;** delivers spawn, state and despawn to an ISyncTarget&lt;T&gt;. Route validated messages by object ID. Keep each replica for the session, even across despawns. Increase generation before reusing an ID. Late packets cannot revive an old generation. The game must resend despawns or reconcile from a full roster.

## First remote object

Add SyncPose to an active parent and point Visual at its mesh child. Call on the Unity main thread after Awake from your own session handler.

```csharp
// fish is a SyncShoal.SyncPose mapped to a single network ID.
fish.Receive(0, 10, new UnityEngine.Pose(UnityEngine.Vector3.zero, UnityEngine.Quaternion.identity));
fish.Despawn(0, 11);
fish.Receive(0, 12, default(UnityEngine.Pose)); // returns false
fish.Receive(1, 0, new UnityEngine.Pose(UnityEngine.Vector3.right, UnityEngine.Quaternion.identity));  // new generation
```

The first accepted pose shows the child. Despawn hides it. For custom data implement Capture, OnSpawn, Apply and OnDespawn on your target. Capture is an explicit sender hook. The adapter does not automatically send transforms, create prefabs or assign ownership. Koi Rush uses its own swimmer simulation and rendering.

## 日本語

Unity 6.7 向けの試作版です。Package Manager の「ディスクからパッケージをインストール」で package.json を選択します。UDP 通信、遅延とパケットロスの再現、入力の再適用、スナップショット補間を提供します。UDP は信頼できる LAN 内で使用してください。ブラウザ版の通信は対象外です。

有効な親に SyncPose を追加し、表示用の子を Visual に指定します。受信側で検証した姿勢を Receive に渡し、削除時は Despawn を呼びます。同じ ID の再利用時は世代番号を増やします。独自の状態には ISyncTarget&lt;T&gt; を実装します。送信処理、所有権の判定、パケット形式はゲーム側で管理します。

## Update a consumer / 更新手順

From a clean standalone checkout at a tested revision, run `python3 Tools~/install.py ../KoiRush` with the game directory as the argument. Review and commit the embedded package and Packages/syncshoal.revision together after the game tests pass. The installer rejects local changes and non-forward updates. It does not commit or push.

テスト済みのコミットをチェックアウトし、ゲームのディレクトリを指定して上記のコマンドを実行します。ゲームのテスト後、パッケージとリビジョンファイルを一緒にコミットしてください。
