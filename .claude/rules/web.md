---
paths:
  - "Web/**"
  - "Maze/MapCells.cs"
---

# ブラウザ版（Web フォルダー）

- Blazor WebAssembly（.NET 10）。`Web/RogueLike.Web.csproj` が `Maze/*.cs` をそのままビルドに入れる（コピーしない）。外しているのは Windows の部品に頼るファイルだけ（Form1・BattleView・StickFigure・EnemyDesigns・ItemDesigns・Vase*・SoundFx・Program）。**ゲームの中身（Logic・Entity など）に `System.Windows.Forms` や GDI+ を使わないこと**（`System.Drawing.Color` は使える）
- 起動: `Web` フォルダーで `dotnet run --urls http://localhost:5199`。`roguelike.sln` には入れていないので、Windows 版とは別にビルドする
- 画面は `Game.razor`（Form1 と同じく `Logic` の `ctrl*()` を呼ぶだけ）。キーは `wwwroot/js/game.js` が受け取って `OnKey()` に渡す。操作を足す・変えるときは `Form1` と両方を直す
- 画面の高さは地図（401px）＋余白だけに収める。右の列にステータス・メッセージ・画面のキー（QWERTY に近い並びで2段。`h j k l` は出さない。`W`・`T` は `w`・`t` を長押しして上へずらすと働く＝`game.js` の `holdKeys()`）を縦に積む。メニュー（ヘルプ・新しく始める・Debug のワープ）は普段は隠し、右上の ☰ で開く
- 地図のマスに何を何色で描くかは `MapCells`（両方の版で共用）、場面の記録は `CombatLog.cs`（共用）
- やり直しはページの読み直し（Potion・Scroll のラベルなど static の値も作り直すため。Windows 版の `Application.Restart()` と同じ）
- セーブ: `BinaryFormatter` はブラウザで動かないので、`ctrlSave()`・`ctrlLoad()` は呼ばない
- 段階: 1 地図と操作（済み）→ 2 戦闘ビュー（壺絵だけ。`wasm-tools` が必要）→ 3 セーブと効果音 → 4 名前の変更（トールキン由来の名前をやめる）・公開（GitHub Pages）
