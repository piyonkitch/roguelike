---
paths:
  - "Web/**"
  - "Maze/MapCells.cs"
---

# ブラウザ版（Web フォルダー）

- Blazor WebAssembly（.NET 10）。`Web/RogueLike.Web.csproj` が `Maze/*.cs` をそのままビルドに入れる（コピーしない）。外しているのは Windows の画面そのもの（Form1・Program）だけ。**ゲームの中身（Logic・Entity など）に `System.Windows.Forms` や GDI+ を使わないこと**（`System.Drawing.Color` は使える）
- 起動: `Web` フォルダーで `dotnet run --urls http://localhost:5199`。`roguelike.sln` には入れていないので、Windows 版とは別にビルドする
- 画面は `Game.razor`（Form1 と同じく `Logic` の `ctrl*()` を呼ぶだけ）。キーは `wwwroot/js/game.js` が受け取って `OnKey()` に渡す。操作を足す・変えるときは `Form1` と両方を直す
- 画面の高さは地図（401px）＋余白だけに収める。右の列にステータス・メッセージ・画面のキー（QWERTY に近い並びで2段。`h j k l` は出さない。`W`・`T` は `w`・`t` を長押しして上へずらすと働く＝`game.js` の `holdKeys()`）を縦に積む。メニュー（ヘルプ・セーブ・ロード・音を消す・新しく始める・ライセンス・言語・Debug のワープ）は普段は隠し、右上の ☰ で開く
- ステータスは4行（Hero／COM1／COM2／階と宝石）。iPhone 13 mini の幅で1行に収まる長さにしている。項目を足すときは、数字が大きいとき（HP 120/120・金貨 1288 など）に折り返さないか確かめる
- スマホを縦に持ったとき（指で操作する幅480px以下の画面。大きい iPhone も）だけ、メッセージを3行（64px。欄の中はスクロールできる）にして戦闘ビューを上げる（`app.css` の `pointer: coarse`）。**ほかの画面（横持ち・iPad・PC の狭い窓）ではメッセージの行数を変えない**。このとき持ち物の一覧は、キーのすぐ上から上へ伸ばす（ほかの画面では右の列の上から下へ。キーの段の高さを変えたら `.side .bag` の `bottom` も直す）。以前は画面そのものの高さ820px以下で決めていたが、実機の iPhone 13 mini で12行のままだった（Edge でまねると3行になり、原因ははっきりしていない。2026-12-31 に変更）
- 地図のマスに何を何色で描くかは `MapCells`（両方の版で共用）、場面の記録は `CombatLog.cs`（共用）
- やり直しはページの読み直し（Potion・Scroll のラベルなど static の値も作り直すため。Windows 版の `Application.Restart()` と同じ）
- **セーブ・ロード**: `BinaryFormatter` はブラウザで動かないので、`ctrlSave()`・`ctrlLoad()` は呼ばず、`Logic.toSaveData()`・`restore()` と `SaveCodec.cs` を使う。置き場所は `localStorage` の `roguelike.save`（1つだけ。1行目に日時と階、2行目に中身。10〜50KB）。Windows 版のセーブとは互いに読めない
  - `SaveCodec` は `SaveData` からたどれる物を、項目の名前つきで全部書き出す。`[Serializable]` のクラスと項目は、足すだけで自動的にセーブされる（`[NonSerialized]` は書かない）。項目を足しても・消しても古いセーブは読める
  - **`[Serializable]` のクラスの名前を変えたら `SaveCodec.Renamed` に「前の名前 → 今の名前」を足す**（足さないと前のセーブが読めない）。`Potion`・`Scroll` の効果（`myuse`）はメソッドの名前で書いているので、そのメソッドの名前も変えない
  - 書けない型（新しい種類の入れ物など）の項目を足すと「セーブできない型」の例外になる。`SaveCodec` の読み書きに足すこと
  - 読めなかったときは、今のゲームをそのまま続ける（詳しい理由はブラウザの開発者ツールに出る）
- **戦闘ビュー**は Windows 版の描画コード（BattleView・StickFigure・EnemyDesigns・ItemDesigns・Vase*）をそのまま使う。ブラウザに GDI+ はないので、`Gdi.cs` が `Graphics`・`Pen`・`GraphicsPath`・`PictureBox` などを同じ名前で SkiaSharp の上に作っている。**描画コードで新しい GDI+ の機能を使ったら、`Gdi.cs` にも足す**（足さないとブラウザ版のビルドがエラーになる）。絵はいつも壺絵で、切り替えはない
- `BattleScreen.cs` が1コマを画像に描き、`game.js` の `showFrame()` が canvas に出す。約33ミリ秒ごとに `startBattle()` が呼ぶ
- 戦闘ビューの文字は、一緒に配る `wwwroot/fonts/NotoSansJP-Bold-subset.ttf`（Noto Sans JP。OFL）。入っている漢字は JIS 第1水準とソースに出てくる字だけ。第2水準の漢字を新しく使ったら `tools/make-font.py` で作り直す
- ビルドには `wasm-tools`（`dotnet workload install wasm-tools`。管理者で実行）が必要。.NET の SDK が更新されたら（10.0.3xx → 10.0.4xx など）入れ直す。更新のあとのビルドが `function signature mismatch` で起動しないことがあり、`Web/bin` と `Web/obj` を消して作り直すと直った（2026-12-31）。公開用は `dotnet publish -c Release`。`ctrlDebugWarp()` は Debug にしかないので `#if DEBUG` で囲む
- **効果音**: 波形は Windows 版と同じ `SoundFx` が作り、`Sound.cs`（`SoundPlayer` の代わり）が `game.js` の `playWav()` に渡して鳴らす。ブラウザは何か1回押すまで音を出させないので、押すたびに、止まっていれば動かす（`wakeSound()`）。**Safari（iPhone のブラウザはすべて中身が Safari）** では、タップが済んだ合図（`touchend`・`click`）の中で音の装置を作って動かす。画面のロックなどで `interrupted` という状態にもなるので、`running` 以外はすべて動かし直し、だめなら作り直す。iPhone の消音モードでは鳴らないままにしている。☰ の「音を出す」は、確認用に金貨の音を1つ鳴らす。合成には時間がかかるので、開いて1秒後から1音ずつ先に作っておく（`WarmSound()`）。「音を消す」は `SoundFx.muted` で、`localStorage` の `roguelike.mute` に覚える
- **読み込みの進み具合**（「読み込み中… 45%」）: `game.js` の先頭で `fetch` を包み、届いた量を `TOTAL`（公開版の全体の量。だいたいでよい）で割って出す。部品を足すなどして公開版の大きさが大きく変わったら `TOTAL` も直す。大きい2個（`dotnet.native`・`System.Private.CoreLib` の wasm）は、中身の照合（integrity）を付けると全部届くまで途中の量が見えないので、照合を外している（名前に中身から作った符号が入っている）
- **公開**: GitHub Pages（`https://piyonkitch.github.io/roguelike/`）。`.github/workflows/pages.yml` が Release でビルドして置く。**プッシュでは公開されない**。GitHub の Actions の画面で「Publish browser version」→「Run workflow」を押したときだけ動く（最初の1回の前に、リポジトリの Settings → Pages → Source を「GitHub Actions」にする）
  - **使う .NET の版は `Web/global.json` で 10 に固定している**（`dotnet` は `Web` フォルダーの中で動かす）。GitHub のマシンには新しい版も入っていて、固定しないとそちらでビルドされ、SkiaSharp の本体が組み込まれないまま（エラーなしで）公開された。公開の手順は、組み込まれているかを調べてから公開する。.NET の版を上げるときは `global.json` と `TargetFramework` を一緒に上げる
  - `/roguelike/` の下に置かれるので、ファイルの場所は `/` から始めずに書く（`index.html` の `<base href="./">` が今いるフォルダーを基準にする）
  - **ライセンスの表示**: `wwwroot/licenses/`（☰ の「ライセンス」から開く）。`dotnet.txt`・`skiasharp.txt` は部品に付いてくる LICENSE と THIRD-PARTY-NOTICES を写したもの。部品を足す・版を大きく上げるときは写し直す（`Game.razor` の `Licenses` にも足す）
- 段階: 1 地図と操作（済み）→ 2 戦闘ビュー（済み）→ 3 セーブと効果音（済み）→ 4 名前の変更（済み）・公開（済み。2026-12-26）
