---
paths:
  - "Maze/MagicArmor.cs"
  - "Maze/Armor.cs"
  - "Maze/Weapon.cs"
  - "Maze/Scroll.cs"
  - "Maze/Potion.cs"
  - "Maze/Item.cs"
  - "Maze/Orc.cs"
  - "Maze/Kobold.cs"
  - "Maze/CursedSailor.cs"
---

# 特別な鎧・Potion・Scroll・敵の群れと装備

### 特別な鎧（MagicArmor.cs）
- **透明のクローク**（`Cloak`、name「Cloak of Invisibility」、固さ2・錆びない。2階に1個、Hero から行ける場所に置く）: 着ている者は敵に見えない（`Entity.isInvisible`）
  - 敵は追いかけてこない（`Logic.targetFor()`: Hero が透明なら、敵には本物の Hero のかわりに適当な床のマスを「追いかける相手」として渡す。パーティーと、`Entity.noticesCloak` の者には本物を渡す）。群れの仲間呼び（`rallyTarget`）も見えない相手には向かわない
  - Dragon は狙って炎を吐かない。Siren の魅了・Ice Jelly の凍結・Scylla の攻撃・キルケーの豚化も見えない相手を選ばない。ゴルゴンの首は「こちらが首を見ると石になる」ので効く
  - 攻撃しても姿は出ない。ただし敵が歩いてきて着ている者のマスに入ろうとすれば、体がそこにあるので攻撃になる
  - 見えない者に攻撃された Dragon は、3ターンのあいだ、狙える相手がいなければ手探りで2マス以内の適当なマスに炎を吐く（そこにいれば当たる。地図の外には吐かない）
  - **話し相手も、クロークの Hero には気づかない**: Satyr・鍛冶屋・9階と10階の町の人は、隣に行っても黙っている。ぶつかると驚いて気づき（`Logic.touch()`・`Entity.feltHero`。離れると忘れる）、ふだんの話や仕事をする。はじめから気づくのは `Entity.noticesCloak` の者（Elpenor・女神アテーナー・老犬アルゴス・助け出した Satyr・ゴルゴンの首）と、クロークを見ない Teiresias・Calypso。人を足したら `noticesHero()` で確かめること。Companion のクロークは会話に関係しない（捕らわれた Satyr だけは、見えない者には助けを求めない）
  - 地図では着ている者の `@` を灰色、戦闘ビューでは半透明（`Anim.alpha`）で描く
- **氷のクリスタルのチェインメール**（`CrystalMail`、name「Crystal Chain Mail」、固さ3・錆びない。3階に1個）: Dragon の炎のダメージを2減らす（`CrystalMail.BreathGuard`。サファイアの結界とは別に効く。「氷の鎧が炎を受け止めた」）
- 敵はどちらも拾いに行かず、着ない（`Entity.GearPower()` が -1。透明の敵になってしまうため）
- Companion は鎧を `Companion.ArmorValue()` で比べる: クロークはいつも一番（100）、氷の鎧は固さ+2。固さだけで比べると「弱い鎧」として捨ててしまうため
- ボットで測った遊び方（約200回ずつ）: 「クロークと氷の鎧を別々の Companion に渡す」と、5階に着く Companion が平均0.04→1.2体に増えた。「氷の鎧は Hero が4階まで着る」と4階の死亡が減るかわりに Companion が減る。クリア率はどちらも5%前後

### Potion
- 5種類: Healing（HP 満タン）・Gain Strength・Poison・Lose Strength・Amnesia（あとの3つは有害）
- **飲めば名前がわかる**（`Potion.use()`。誰が飲んでも、パーティーみんなにわかる）。どの Potion も効果がはっきり出るので、Scroll と違って例外はない

### Scroll
- 6種類: Identify・Enchant Weapon（構えている武器 +1）・Enchant Armor（着ている鎧 +1）・Protect Weapon・Protect Armor（錆びなくする）・Sleep（有害、4〜7ターン眠る）。強化に上限はない（読むたびに +1）。武器・鎧を替えると強化した分はなくなる
- **効果がはっきり出たら、その場で識別される**（Rogue・NetHack と同じ。`Scroll.use()`。各効果の関数が成功したときに `effectShown` を立てる）。「（Scroll of ... だとわかった）」と出る。武器・鎧がなくて何も起きなかった（「損した気がする」）、識別する物がなかった（「損した気分がした」）ときは識別されない
- ラベルと効果の対応・識別済みかどうかは `static`（`Scroll.scrolldef`・`Potion.potiondef`）で、起動のたびに並べ直す。そのままではセーブに入らないので、`SaveData.potionDefs`・`scrollDefs` に書き出して戻す（`save-load.md` の「セーブ・ロード」の節）

### 敵の群れと装備

- **群れ**（`Entity.isPackAnimal`。Orc・Kobold・CursedSailor）: 方向決めは `Entity.packStep(maze, entitylist, target, chaseDist)` に共通化。優先順位は
  1. 仲間を攻撃した相手（`rallyTarget`、残り `rallyTurns`）へ向かう
  2. Hero が `chaseDist` 以内なら Hero へ
  3. 4マス以内に今の装備より強い武器・鎧が落ちていれば拾いに行く（`canEquip` のとき。名前付きの武器は除く。自分より弱い物は拾いに行かない）
  4. 余った武器・鎧を渡せる仲間がいれば、その仲間のほうへ
  5. 8マス以内の一番近い同じ種類（同じ graph）から3マス以上離れていれば寄る
  6. ランダムに歩く
- **助けを呼ぶ**: `Entity.tryMove()` の攻撃と `Companion.castMagic()` の命中のあと `callPack(攻撃者)` で、攻撃された者の6マス以内の同じ種類に `rallyTarget`（8ターン）を伝える。違う種類どうしは今まで通りぶつかると攻撃し合う
- **Dwarf を襲うかどうかの見極め**（`Entity.canBeat()`。群れる敵が Dwarf にぶつかったとき `tryMove()` で見る）: 両方の強さ・固さ・HP と、Dwarf の3マス以内の仲間の数から「みんなで倒すまでのターン数」と「自分が倒されるまでのターン数」を比べ、勝てそうなときだけ攻撃する。HP 5 の Dwarf なら、Orc は3体以上そろうか良い武器を持ったときに襲い、1〜2体では襲わない。Dwarf が弱っていれば少ない数でも襲う。Kobold は力が弱く、ほとんど襲わない。戦っている途中で勝てそうになくなったら離れる（`retreatStep()`。`packStep()` の一番先）
- **装備**（`Entity.canEquip`。Orc・Kobold・CursedSailor・Satyr・Dwarf）: パーティー以外が物を拾ったあと `equipBest()` で、持ち物の中の今より強い武器・鎧を構える・着る（見えているときだけ知らせる）。**Polyphemus は装備しない**（人間の2倍の背丈の巨人で人間用の鎧は着られず、武器も原作どおりの棍棒のまま）。倒すと装備ごと床に落とす（`becomeCorpse()`）
- **敵は装備の強さの半分（切り上げ）しか生かせない**（`Entity.EnemyGearBonus()`。`getStrength()`・`getToughness()` でパーティー以外に適用）。ダメージは「強さ−固さ」なので、鎧の固さがそのまま足されると Hero の攻撃が通らなくなるため（シミュレーションで、今の階の1つ前の装備の Hero では鎧を着た Orc を倒せなかった）。落とした物は元の強さのまま。拾いに行く・着替える・渡すの判断（`GearPower`・`EquippedPower`）も半分の値で比べるので、敵にとって同じ強さの物（Leather Armor と Ring Mail など）は拾いに行かない
- **Orc は最初から Leather Armor を着ている**（素の固さ0＋1＝以前と同じ1）。倒すと落とす
- **余った装備を仲間に渡す**: `move()` が `doMove()` の前に `shareGear()` を呼び、装備していない武器・鎧を、隣にいる同じ種類の仲間（今の装備より強くなる者）に直接渡す（「X は Y を Z に渡した」。受け取った仲間は `equipBest()`）。床に落とす方式は、渡す側が同じマスで拾い直してしまい渡らなかったのでやめた。渡す相手がいなければ持ったまま
- `rallyTarget`・`rallyTurns`・`stoneGaze`・`PolyphemusQuest` の新しい項目は後から足した保存項目なので `[OptionalField]`（古いセーブも読める）。保存項目を足すときは同じようにすること
