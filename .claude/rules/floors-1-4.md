---
paths:
  - "Maze/Ice.cs"
  - "Maze/Dragon.cs"
  - "Maze/Acid.cs"
  - "Maze/Bat.cs"
  - "Maze/Spider.cs"
  - "Maze/Dwarf.cs"
  - "Maze/DwarfSmith.cs"
  - "Maze/Satyr.cs"
  - "Maze/CaptiveSatyr.cs"
  - "Maze/MazeDist.cs"
  - "Maze/MazeAlgo.cs"
---

# 1〜4階の敵・NPC・クエスト

### Ice Jelly と凍傷
- Ice Jelly（`I`）は動かず、近接攻撃もしない。Hero に攻撃されると怒る
- **Companion は Ice Jelly を攻撃しない**（Dwarf と同じ扱い。魔法・近接・逃走判定の対象外、`tryMove()` でも `isCompanion && e is Ice` は攻撃せず通行不可、射線上にいれば魔法を撃たない）。以前は Companion の魔法で怒り、隣の Silenos などを凍らせて凍傷にしていた
- 怒っている間、隣にいる生き物（Hero・Companion・ほかの敵）から**毎ターン1体をランダムに選び**、50%で4〜7ターン凍らせる（「○○ は凍りついた！」）。すでに凍っている相手・倒れている者・戦わない相手（`isNonHostile`）は対象外
- **凍傷**: Ice Jelly に凍らされている間、毎ターン15%で HP-1（「○○ は凍傷を負った！」）。HP が0になれば死体になり持ち物を落とす（`Entity.becomeCorpse()`。撃破の処理と共通）。Hero が凍傷で倒れたら `tick()` の凍結のループを止める
- 言葉の使い分け: **状態は「凍結」**（`Entity.frozen`＝残りターン数、`Entity.frozenBy`＝凍らせた者）、**出来事は「凍傷」**（`Entity.applyFrostbite()`、`CombatKind.Frostbite`）。凍傷は `frozenBy` が Ice Jelly のときだけ起きる。Scroll of Sleep の眠りやアンバーの時間停止で止まっているとき（`frozenBy` が空）は起きない。それらで凍結を上書きしたら `frozenBy` を空にする。凍結が解けたら `frozenBy` も空に戻す
- 敵・Companion の凍傷は `Entity.move()` の凍結の処理、Hero の凍傷は `Logic.tick()` の凍結のループで判定する

### Dragon の炎
- Dragon（`D`、HP 10・強さ4・固さ4）は、縦横の歩数で2マス以内にいるパーティーメンバー（Hero・Companion）のうち一番近い者に炎を吐く（同じ距離ならランダム）。当たる確率 30%、ダメージ 2〜3 からサファイアの結界の値（小1・大2）を引いた値。0 なら「炎は X の結界に阻まれた」（`CombatKind.Barrier`）。鎧の固さは効かない（鎧を着ても安心できない敵にし、結界の宝石を集める意味を持たせるため。2026-11-28 に決めた）。追いかける相手は Hero
- **炎は壁を越えない**（`Dragon.breathReaches()`）: 隣は届く。縦か横に2マスなら間のマスが壁でないこと。斜め隣なら角を作る2マスのどちらかが壁でないこと。届く相手がいなければ炎を吐かずに動く
- 炎で倒れた者は `becomeCorpse()`（近接攻撃で倒れたときと同じ）

### 1〜4階の追加の敵・NPC（2026-12）
- 1〜4階が単調だったので、使っていなかった「錆」を生かす敵と、金貨の使い道・寄り道のクエストを足した。配置数は `elist`（Acid は `A` 列、大蜘蛛は `s` 列）
- **錆**: `Weapon.rust()`・`Armor.rust()` は錆びていない錆びる物だけを錆びさせる（1回だけ −1。何度錆びても −1 のまま）。Protect の Scroll で錆びなくなる。鎧は材料に合わせ、革（Leather Armor）と特別な鎧だけが錆びず、鉄の鎧（Ring・Scale・Chain・Banded・Plate Mail）は錆びる。`repairRust()` で錆を落とすと1が戻る
- **Acid Blob**（`A`、HP 3。2階に1体、3階に2体）: 2ターンに1歩さまよい、生き物のいるマスには入らない。隣のパーティーメンバー（見えない者は除く）に 30% で酸を吐き、鎧を錆びさせる（`CombatKind.AcidSpit`）。殴られると、殴った武器が錆びる（`beat()`）
- **Dwarf の鍛冶屋**（`DwarfSmith`、`d`、金色、HP 20、`isNonHostile`。2階に1人、Hero から行ける場所）: 初めて隣に来たときに案内する。Hero がぶつかると（`Logic.heroStep()`）仕事を1つ頼める（そのターンは進む）。順番は「錆びた武器を直す → 錆びた鎧を直す（金貨10枚）→ 武器か鎧を +1 鍛える（武器の強さが鎧の固さ以下なら武器、それ以外は鎧。30枚から、頼むたびに10枚ずつ高くなる）」
  - **宝石の頼みごと**: 初めて会うと「玉座の宝石を4つとも地下4階の祭壇に戻してくれたら、つるはしをやろう」と頼む（`gemsAsked`）。4つはめたあと（`DwarfSmith.gemsReturned`。`Logic.tick()` が `GemQuest.IsCompleted` を入れる）に隣へ行くと、つるはしを1回だけくれる（`pickaxeGiven`）。透明のクロークを着た Hero には、ぶつかられるまで気づかない（1回目は案内だけ、次から仕事）
- **大蜘蛛**（`Spider`、`s`、HP 8・強さ3・固さ1。1階に2体）: 1階の Hero には強すぎる敵で、最初は避けて、Kerkis を手に入れたり強くなったりしてから倒しに来る相手
  - 最初にいた場所が巣（`homeX`・`homeY`）。巣から2マス以内（`NestRange`）しか動かず、Hero が歩いて6歩以内なら近づく
  - 8方向・2マス先まで糸を投げる（`WebRange`。壁で止まる。Companion の魔法と同じ届き方）。25% で当たり、2ターン動けなくする（`frozen`。`CombatKind.Web`、戦闘ビューは蜘蛛の巣の膜 `Anim.web`）。見えない者・すでに動けない者には投げない。隣の相手には噛みつく
  - **巣の宝**: 巣に金貨25枚と、1つ目の巣は武器（`Weapon(maze, 2)`）、2つ目は鎧（`Armor(maze, 2)`）を置く
  - **Kerkis がよく効く**（`Entity.tryMove()` でダメージ +2）
  - パーティー以外は大蜘蛛を攻撃しない。Kobold は巣（巣から2マス以内）に入らない
  - **Companion は大蜘蛛を攻撃せず（魔法・近接とも）、巣の危ない範囲（巣から2マス以内と、そこから糸が届くマス。`DangerCells()`）に外から入らない**。中にいたら、まず外へ出る（`Entity.avoidCells`・`Companion.stepOutOf()`）。その範囲の物は拾いに行かない。ボットで約400回ずつ測ると、大蜘蛛に倒される Companion は「避けない」43回・「巣だけ避ける」45回・「範囲を避ける」2回だった
- **捕らわれた Satyr**（`CaptiveSatyr`、`h`、HP 8。3階、Hero から遠い場所に1人、Orc 2体が見張り）: 見張りの Orc が3マス以内にいなくなってからパーティーメンバーが隣に来ると助け出せる。助けたあとは Hero について歩き、Hero がそのマスへ進むと位置を入れ替える。3階の `>` から下りるとき3マス以内にいれば、お礼に金貨60枚と Healing Potion（`Potion.CreateHealing()`）をくれて去る（歩く間に拾った物と金貨は足元に置いていく。`Entity.leaveBelongings()`）。敵は捕らわれた Satyr を攻撃しない

### Dwarf
- 宝石のあるマスを通ると小さな宝石を拾うが、**大きな原石は拾わない**（`gems.md`）。鍛冶屋は動かないので何も拾わない
- 文字: `d`、HP=5、素の strength=3、toughness=1。**最初からつるはし（`Weapon.CreatePickaxe()`、name「Pickaxe」、鋭さ3・錆びる）と Ring Mail を装備している**（敵は装備の半分を生かすので、強さ5・固さ2）。倒されると両方落とす。つるはしは床には置かれず、倒された Dwarf が落とすか、鍛冶屋がお礼にくれる
- **攻撃されたら、相手が隣にいる間は壁をたたくのをやめてやり返す**（`foe`。追いかけない。自分からは誰も攻撃せず、歩く先に生き物がいれば進まない。Hero・Companion・Satyr とは戦わない）。300ターンで倒される割合は、装備とやり返しがないとき12〜13%、今は1%くらい（Orc・Kobold が勝てそうにないと手を出さないため。`gear-and-packs.md` の `canBeat()`）
- **2ターンに1回**行動（迅速性が低い）
- **壁優先移動**: 隣接する壁がある方向からランダムに選択。なければランダム移動
- **壁掘り**: 同じ壁に4回以上押し当てると、4回目以降は毎ターン20%の確率で壁を崩す
  - 壁が崩れた場合、さらに20%の確率で `$`（金貨3〜7枚）が出現する
  - 壁が崩れても視野外なら画面には反映されない（`breakWall()` は `isVisible` を変更しない）
- **パーティと不可侵**: `@`（Hero・Companion）と `h`（Satyr）は Dwarf を攻撃しない。Dwarf も `@` と `h` を攻撃しない
- **近くで掘ると音**: パーティメンバーとのユークリッド距離が5以内で壁に押し当てると「がんがんがん」と出力
- **配置**: `elist`（`initEnemyAndThings()`）の小文字 `d` 列で階ごとの出現数を指定（デフォルトは2階のみ1体）。`clist` の大文字 `D` は Dragon が使用済みのため、Dwarf には小文字 `d` を割り当てている
- Companion の AI から完全に除外: 魔法攻撃・射線確保・近接攻撃・逃走判定（`getNearestEnemy()`）すべて対象外。魔法の経路上にいれば Companion は撃たない（撃った魔法は経路上の Dwarf にも当たる）
- **5x5壁クリアで1階上に穴発生**: Dwarf が壁を崩し続け、任意の5x5エリアが壁ゼロになると、その中心座標に対応する1階上の床タイルが穴（`MazeDist.pits`）になる。重複トリガー防止のため `triggeredPits` HashSet で管理。穴は `MazeAlgo.takePendingPits()` → `Logic.processPendingPits()` のパイプラインで `savedFloors[floor-1].maze` に反映される

### Hero の壁掘り（つるはし）
- つるはし（`Weapon.isPickaxe`）を**構えて**壁にぶつかると掘る（`Logic.heroStep()` → `digWall()`）。1回で1ターン。崩れる確率は**素の強さ**（`hero.strength`。武器の分は入れない）で決まる: 10%＋強さ×10%（10〜50%）。金貨は出ない。絵と音は Dwarf と同じ `CombatLog.AddDig()`
- `breakWall()` を使うので、5x5 の壁がなくなると、Dwarf のときと同じく上の階に穴が開く
- **6階の海峡の壁の帯だけは掘れない**（`isStraitWall()`。掘れるとスキュラも渦も避けて渡れてしまう）。帯の列は、ゲート2つを除く18マスが壁であることで見分ける。ここを通らずに進めない壁をほかに作ったら、同じように掘れなくすること
- Companion は構えず、掘らない（`companion.md`）

### 穴タイルと落下
- 穴は `MazeDist.pits` (HashSet<string>) で管理。`isPit(x,y)` / `addPit(x,y)` で操作
- 表示: `Form1.show()` で `isPit` を先に判定し DarkSlateGray で塗りつぶす
- **Hero が穴マスに進む**: `ctrlUp/Down/Left/Right` の `manualmove()` 後に `checkAndHandleHeroFall()` を呼ぶ。穴なら `heroFall()` を実行して tick() をスキップ
- **Companion が穴マスに進む**: `tick()` 内の `checkPitFalls()` で検出。`companionFall()` を呼び、現フロアの entitylist から除いて `isInactive = true` にする
- **その他のエンティティ**: 同様に `entityFall()` で現フロア除外・下フロアへ追加
- `heroFall()`: 現フロア状態を `savedFloors[floor]` に保存 → `floor++` → 既訪問なら復元、未訪問なら `generateNewFloor()` で新規生成。Hero は穴の XY 座標に着地
- `companionFall()`: entitylist.Remove → isInactive=true → `savedFloors[floor+1].entitylist` に未登録なら追加（同一参照が既にある場合はスキップ）
- 非アクティブ Companion: `isInactive == true` の間は `Companion.move()` でスキップ。`newvision()`・`isEntitySeeable()` でも除外。ステータス欄に「(別フロア)」と表示
- **Hero が同じフロアに来ると復活**: `reactivateCompanionsOnCurrentFloor()` がフロア切り替え時に entitylist を走査し `isInactive = false` にする

### Satyr
- サテュロス（馬の耳としっぽの半人半獣）。地図の文字は `h`
- 宝石のあるマスを通ると小さな宝石を拾うが、大きな原石は拾わない（Silenos・捕らわれた Satyr も。`gems.md`）
- 全Satyrに名前あり（Komos, Dorkis, Simos, Skirtos, Terpon, Briakos。`Logic.SATYR_NAMES`。壺に書かれたサテュロスの名前から取った）。2階に2体、3階に2体
- 話しかける（Hero が隣に来る）と名前を名乗る。**話すのは隣に来た最初のターンだけ**（`wasAdjacent`。隣にいる間は繰り返さない。離れてまた隣に来ると話す）。Satyr のほうから歩いて隣に来たときも、その場で話す（歩いたあとに `Meet()` をもう一度呼ぶ。以前は次の番まで黙っていて、先に Hero が離れると話さないままだった。2026-12-31 に修正）
- Hero が**ぶつかると、攻撃せずにもう一度話し**、「（もう一度 ○○ にぶつかると攻撃する）」と出る（`Satyr.warned`。太陽神の牛と同じ。離れると元に戻る）。続けてぶつかると攻撃になり、怒って二度と話さない（Silenos は怒らない）。見張りのいる捕らわれた Satyr も同じ
- Hero が透明のクロークを着ていると、隣に行っても気づかない。ぶつかると「おや、姿が見えないのに誰かいる！」と気づいて話す（`gear-and-packs.md` の「特別な鎧」）
- Silenos 以外の Satyr は、名乗ったあと宝石クエストの昔話を1つずつ語る（`Satyr.loreIndex`。2階の1人目＝話0、2人目＝話1、3階の1人目＝話2）。内容は `gems.md` の祭壇のクエストを参照
- 3階の Satyr 1体が、長老の **Silenos**（クエストギバー。`isQuestGiver`。絵は白いひげと赤い葉の冠）: HP=10、攻撃されても怒らない。1階の Kerkis を3階まで運ぶ依頼になる
- Silenos は毎ターン隣接するパーティメンバー（Hero・Companion）が Kerkis を持っているか確認する。持っていれば受け取りクエスト完了（Heroの位置によらず実行）

### クエスト: Kerkisを届けよ
- Kerkis（ケルキス）は機織りの杼。アテナに杼で打たれたアラクネーが蜘蛛にされた話から、蜘蛛によく効く
- **発生**: 3階で Silenos に隣接すると依頼される
- **目標**: 1階にスポーンする名前付きダガー「Kerkis」（`engraveName = "Kerkis"`）を Silenos に届ける
- **完了条件**: Silenos に隣接した状態で Kerkis を所持（Hero または Companion どちらでも可）
- **報酬**: Gold +30
- Companion が Kerkis を拾った場合、自動的に Silenos のもとへ届けに向かう
- Kerkis を受け取ったあとの Silenos は、次のターンに「玉座の大きな宝石は2階から4階に散らばっている。似た色の偽物もあるが、本物は不思議な力を持つ」と宝石クエストの手がかりを話す（以後も会うたびに話す）

### 実装の注意点
- `@` と `h` が Dwarf を攻撃しないチェックは `Entity.tryMove()` 内（`e is Dwarf`）で行う。Companion の AI では魔法・近接・逃走の各ループに `if (e is Dwarf) continue;` を追加している
- Dwarf の壁掘りカウント（`digCounts`）は壁座標をキーとする `Dictionary<string, int>`。シリアライズ可能
