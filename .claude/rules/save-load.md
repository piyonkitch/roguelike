---
paths:
  - "Maze/Logic.cs"
---

# セーブ・ロード

### セーブ・ロード
- `BinaryFormatter` で `roguelike.bin` に保存
- 保存するもの一式を `SaveData`（Logic.cs）にまとめ、**1回の `Serialize` で書き出す**。Hero・Companion は現フロアと `savedFloors` の各 `entitylist` に同じ参照で入っているため、別々に `Serialize` するとロード後に他フロアのリストの Hero・Companion が別物のコピーになる（本物の Hero がマップに出ず、敵からも攻撃されなくなる不具合の原因だった）
- `SaveData` を作る・戻すのは `toSaveData()`・`restore()`（後始末は `afterLoad()`）。ブラウザ版も同じ物を使い、形だけが違う（`Web/SaveCodec.cs`。`.claude/rules/web.md`）。**セーブする物を足すときは `SaveData`・`toSaveData()`・`takeFrom()` の3か所**を直す
- `SaveData` には `hero` と `companions` も入れる（別フロアに落下中の Companion は `entitylist` にいないため）
- 旧形式（各データを別々に `Serialize`）のセーブも読める（`loadOldFormat()`）。ロード後に `removeStalePartyCopies()` で他フロアのリストから本物でない Hero・Companion を取り除く
- 保存済みフロアへ戻る処理（階段・落下）は `ensurePartyInEntitylist()` で、本物の Hero と行動中の Companion が `entitylist` にいることを保証する
- ロード後は `ensureTransients()` で非シリアライズフィールドを再初期化し、`newvision()` で視界を更新する
- **Potion・Scroll のラベルと効果の対応・識別済みかどうか**（static）は、`SaveData.potionDefs`・`scrollDefs`（`[OptionalField]`）に `Potion.ExportDefs()`・`Scroll.ExportDefs()` で書き出し、ロードで `ImportDefs()` で戻す。戻さないと、起動し直したあとに新しく出た物とセーブにあった物で同じラベルの意味が食い違い、持ち物の中で名前でまとめられてしまう。古いセーブ（項目なし）は、セーブにある物（`allSavedThings()`）から対応を拾い直す（`RebuildFrom()`。識別は戻せない）
