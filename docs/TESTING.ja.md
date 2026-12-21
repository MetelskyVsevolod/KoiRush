[日本語版README](../README.ja.md) · [English guide](TESTING.md)

# Koi Rush の動作確認

## デスクトップ版とLAN対戦

LinuxまたはmacOSでMono、WinForms、libgdiplusとデスクトップ環境を用意し、リポジトリのルートで実行します。

```sh
mcs -optimize+ -r:System.Drawing -r:System.Windows.Forms -out:KoiRush.exe Assets/Core/*.cs Packages/com.metelsky.syncshoal/Runtime/Core/*.cs Desktop/Runner.cs
mono KoiRush.exe
```

Enterでひとりプレイ、Bで言語切り替え、Tabで通信情報の表示、Escで退出します。WASDまたは矢印キーで泳ぎ、スペースキーでダッシュします。クリーム色の矢印が自分の鯉の目印です。下のバーはダッシュの回復状況を示します。ひとりプレイではループバックの一時ポートを使います。

Hで部屋を作り、Jで参加します。別のPCから参加する場合は、Backspaceで127.0.0.1を消してホストのIPv4アドレスを入力し、Enterで接続します。先に接続した人が赤になります。専用サーバーを使う場合は `mono KoiRush.exe --server` を実行し、２台のクライアントから参加します。終了するにはサーバーのプロセスを停止します。認証やNAT越えの機能はありません。信頼できるLANでのみ使用し、UDPポート39721をインターネットに公開しないでください。

デスクトップ版のPINGは、入力を送信待ちにしてから最初の確認応答を受けるまでの実時間です。模擬遅延と処理待ちも含みます。ACKはシミュレーションのティックを基準とし、スナップショットの送信間隔も反映します。特に録画時は両者の値が異なる場合があります。

## 自動テスト

LANホストを終了してからC#のテストを実行してください。Node 22以降では模擬通信を使ってブラウザ版の予測、言語設定、ホストとゲストの通信を確認できます。

```sh
node Tests/browser.cjs
mcs -out:Checks.exe Assets/Core/*.cs Packages/com.metelsky.syncshoal/Runtime/Core/*.cs Tests/Checks.cs
mono Checks.exe
```

C#のテストは実際のIPv4 UDPソケットを使用し、実時間を待たずに決まった順序で処理を進めます。Monoでは `Tests/run.sh` も使えます。Visual Studioの開発者コマンドプロンプトでは以下を実行します。

```bat
csc /codepage:65001 /out:Checks.exe Assets\Core\*.cs Packages\com.metelsky.syncshoal\Runtime\Core\*.cs Tests\Checks.cs
Checks.exe
```

3人目のクライアントが猶予期間中は参加できず、タイムアウト後に空いた枠だけに入れることも検証します。確認時は20項目すべてに合格し、片方に通信障害を加えた3,600ティックの試合で12回の得点を記録しました。得点数はソケット処理のタイミングで変わります。インターネット遅延、処理容量、フレームレートを測るテストではありません。

## ２台での確認

1. デスクトップ版を２つ起動し、一方でH、もう一方でJ、Enterの順に押します。CPUが参加者に切り替わり、両方の得点が一致することを確認します。
2. 参加側でLを２回、Gを１回押し、方向転換とダッシュを試します。白い点線の輪が鯉を追います。Pを押して旋回時の反応を比べ、ホスト側と得点が一致するか確認します。
3. 参加側でEscを押して退出します。３秒後にCPUが引き継ぎ、再参加すると操作が戻ります。
4. Unityを使える環境では、片方をUnity版に替えて同じ手順を試します。

## 録画

空のフォルダーでデスクトップ版を起動します。`--capture` はmenu.pngとmatch.pngを、`--film` は連番のPNG画像480枚とchimes.wavを出力します。どちらも末尾に `--ja` を付けると日本語になります。録画ではローカルのUDPサーバー上でCPUを相手に操作を自動化し、遅延と予測の設定を途中で変更します。

Pond.csの日本語を変更して収録文字を再生成するには、Pillowをインストールし、リポジトリのルートで `python Tools/glyphs.py /path/to/NotoSansCJK-Bold.ttc` を実行してください。
