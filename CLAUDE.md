# roguelike

C# Windows Forms製のローグライクゲーム。

## プロジェクト構造

```
roguelike/
├── roguelike.sln
└── Maze/
    ├── Program.cs          # エントリーポイント
    ├── Form1.cs            # UI・キー入力 (RogueLike クラス)
    ├── Logic.cs            # ゲームロジック全体
    ├── Entity.cs           # 全エンティティの基底クラス
    ├── Hero.cs             # プレイヤー
    ├── MazeAlgo.cs         # 迷路の抽象基底クラス
    ├── MazeDist.cs         # 迷路生成・経路探索の実装
    ├── Grid.cs             # グリッド管理
    ├── Constant.cs         # 定数 (NGRID=20, VISION_DISTANCE=4)
    ├── Companion.cs        # AI制御のコンパニオン（2体）
    ├── [敵].cs             # Acid, Bat, Dragon, Dwarf, Hobbit, Ice, Kobold, Orc
    ├── Spider.cs           # 大蜘蛛（graph='s'）。1階に2体。巣から離れず、2マス先まで糸を投げる
    ├── DwarfSmith.cs       # Dwarf の鍛冶屋（graph='d'、金色）。2階。金貨で錆を落とし、武器・鎧を鍛える
    ├── CaptiveHobbit.cs    # Orc に捕らわれた Hobbit（Hobbit を継承）。3階。助けて > まで連れて行くとお礼
    ├── [オデュッセイア系敵].cs # Siren, Polyphemus, CursedSailor, Scylla, Circe, Shade（5〜7階）
    ├── LotusFruit.cs       # ロートスの実（graph='%'）。5階。Companion が食べると座り込み、置いていくこともある
    ├── Laestrygonian.cs    # ライストリューゴーン族（graph='H'。Cyclops を継承）。6階の手前側。岩を投げる巨人
    ├── HeliosCattle.cs     # 太陽神ヘーリオスの牛（graph='q'）。6階の奥側。倒すとゼウスの雷が落ちる
    ├── Cyclops.cs          # キュクロプスの一族（graph='P'）。Polyphemus の基底クラス。そのものはポリュペモスの叫びで来て帰る仲間
    ├── Elpenor.cs          # エルペーノールの霊（Shade を継承、graph='G'）。7階で櫂を届けてもらう依頼役
    ├── InoVeil.cs          # イーノーのヴェール（graph='"'）。ポリュペモス討伐の報酬。大波に流されない所持品
    ├── Teiresias.cs        # 冥府の予言者NPC（graph='&'）。戦わないクエスト完了役
    ├── MolyRoot.cs         # モーリュの根（graph='%'）。キルケーの豚化を無効化する所持品
    ├── CirceBeast.cs       # キルケーの館の狼（Wolf, graph='W'）と獅子（Lion, graph='L'）。7階。キルケーが降参するとおとなしくなる
    ├── GorgonHead.cs       # ゴルゴンの首（graph='M'）。7階でテイレシアスに会うと現れる。攻撃できず、見つめられると石になる
    ├── [アイテム].cs       # Gold, Weapon, Armor, Potion, Scroll, Stair, StairUp, Item
    ├── StairUp.cs          # 上り階段エンティティ（graph='<'）
    ├── MagicArmor.cs       # 特別な鎧: 透明のクローク（Cloak。2階）と氷のクリスタルのチェインメール（CrystalMail。3階）
    ├── Rng.cs              # 乱数の配り役。種を指定しない乱数は必ず Rng.Create() で作る
    ├── Gem.cs              # 宝石エンティティ（graph='*'）本物・偽物共通クラス
    ├── Altar.cs            # 祭壇エンティティ（graph='_'）4階に4つ配置
    ├── BattleView.cs       # 戦闘ビュー（画面左）: CombatLog・タイムライン・エフェクト・背景
    ├── StickFigure.cs      # スティックマン描画基盤（Pose・Anim・Figure・Humanoid・WeaponArt）
    ├── EnemyDesigns.cs     # 全キャラクターの戦闘ビュー用デザイン
    ├── ItemDesigns.cs      # 戦闘ビュー用の物の絵（拾えるもの・祭壇・落とし穴・カリュブディス・階段・岩の壁）
    ├── VaseArt.cs          # 戦闘ビューの壺絵（黒像式。SkiaSharp）: 色・貼り付け・人型の絵・武器・つや
    ├── VaseBeasts.cs       # 壺絵の、人型でない敵（Bat・大蜘蛛・Dragon・狼・獅子・Scylla など）
    ├── VaseItems.cs        # 壺絵の、物（Potion・宝石・武器・祭壇・階段など）
    ├── VaseScenery.cs      # 壺絵の、階ごとの背景と6階の動く波
    └── SoundFx.cs          # 効果音（プログラムで波形を合成。音源ファイルなし）
```

## アーキテクチャ

- **Entity** がすべての登場物（プレイヤー・敵・アイテム）の基底クラス
- `entitylist: List<Entity>` に全エンティティをフラットに管理
- **Logic** がゲームループ（`tick()`）と全操作を担当。Form から呼ばれる
- **Form1** (RogueLike) は描画とボタンイベントのみ。ロジックは持たない
- マップ表示は `PictureBox` への `Bitmap` 直接描画（**20px/マス**＝`Form1.Dots`）。Designer の地図は 17px 用の 340x340 のままで、`Form1` のコンストラクタが **401x401**（20マス×20px＋1。一番右の列・一番下の行の枠線は 400 ピクセル目に引かれるため）に広げ、地図より右の部品を右へ、ウィンドウを下へ広げ、メッセージ欄を下へ伸ばす。操作ボタン（矢印・＜＞・u i d w W t T）は、← と ＜ の左端がステータス欄の左端にそろうよう左へ寄せる。ウィンドウの幅は一番右の部品（メッセージ欄）の右に 12px の余白を残す大きさにする
- 地図の文字は **Consolas の太字**（マスの9割＝18px、ピクセル指定）でマスの中央に描く。ポイント指定だと画面では大きくなり `_` が下のマスにはみ出していた。日本語フォントは `\` が `¥` になる（魔法の斜めの記号が崩れる）ので地図には使わない
- 日本語を出す文字（戦闘ビューの吹き出し・名前・数字・階名、ボタン、メニュー、持ち物の一覧、ステータス欄、メッセージ欄、知らせ）は **Meiryo UI**（`Form1.UiFont`）。フォーム自体の Font を変えると `AutoScaleMode.Font` で部品の大きさまで変わるので、コンストラクタで部品ごと（メニューは `SetMenuFont()`）に設定している。ヘルプとゲームオーバーの知らせは `MessageBox` ではなく `Form1.ShowInfo()`（キーと説明の2列の表。キーは Consolas）で出す。`MessageBox` は Windows 標準のフォントになり、空白でそろえた桁もずれるため。ステータス欄は1行が高くなるため、`Form1` のコンストラクタでメッセージ欄の上端をステータス欄（8行）の下まで下げている
- コンソール出力は `TextBoxWriter` でフォーム内 TextBox にリダイレクト
- `MagicEffect` クラス（Logic.cs 内）が魔法エフェクトの一時描画データを保持

## ゲーム仕様

### 操作（キーボード）
- 画面のボタンをクリックしても、物理キーでも操作できる。キーは `Form1` が受け取り、各ボタンのクリック処理をそのまま呼ぶ（`KeyPreview = true`。矢印キーと Esc は `ProcessCmdKey()`、文字キーは `OnKeyPress()`）
- 移動: カーソルキー／NumLock を解除したテンキーの 8・2・4・6（カーソルキーと同じキーとして届く）／`k`・`j`・`h`・`l`
- `>`・`<`: 下り階段・上り階段。`i`: 持ち物の一覧を開く・閉じる。`u`・`d`・`w`・`W`: 一覧で選んだ物を使う・落とす・構える・着る。`t`・`T`: 武器を外す・鎧を脱ぐ（文字キーは大文字・小文字を区別）
- **持ち物の一覧が開いている間**は、↑↓（`k`・`j`）で一覧の選択を動かし、Hero は動かさない。`i` か Esc で閉じる。キーで開いたときは先頭の物を選んだ状態にする
- 一覧が開いているときの Enter は選んだ物を使う（`u` と同じ）。それ以外の Enter・Space は何もしない（Windows の標準動作のままだと、最後にクリックしてフォーカスが残っているボタンを押してしまうため `ProcessCmdKey()` で受け取って捨てる）
- 持ち物の一覧（`listBoxItemlist`）は ＜ などのボタンに重なる位置にあるため、起動時に `BringToFront()` で一番手前に出している（Designer では一覧よりボタンを先に追加しており、先に追加した部品ほど手前に表示される）
- **デバッグ用のワープ**（5F・6F・7F）はメニューの「Debug」にある。`#if DEBUG` で囲んであり、Debug ビルドのときだけ出る（`Form1` のコンストラクタと `Logic.ctrlDebugWarp()`）。Release ビルドには入らない。キーは割り当てない（ボタンにすると操作ボタンと重なるためメニューにした）

### マップ・視界
- マップサイズ: 20×20
- 視界: 半径4マス（壁による遮蔽判定あり）。**Heroの視界のみを表示**。Companion自身は常時表示されるが視界は合成しない
- フロア数: 7階層（1〜4階は既存コンテンツ、5〜7階はオデュッセイア由来のクエスト・敵を追加。7階が最終フロアで下り階段はない）
- 下り階段（`>`）で次の階へ。上り階段（`<`）で前の階に戻れる
- `<` は各フロアの Hero 入口位置に固定配置される（1階には存在しない）
- `<` で戻ると Hero は元の `>` の位置に、Companion は Hero 近くに再配置される
- フロア状態（maze・entitylist・`>` 座標）は `FloorState` として `savedFloors: Dictionary<int, FloorState>` に保存される

### 迷路品質チェック
- `init()` / `generateNewFloor()` は条件を満たすまで迷路を再生成する（`do...while` ループ）
- 条件: Hero から BFS(幅優先サーチ) で到達可能なマスが **80マス以上**、かつ **到達可能な武器が1個以上**
- 1階では到達可能な武器として **Sting** が存在することを必須とする
- 下り階段を置けなかった地図（`stairMissing`）は作り直す。階段・鍛冶屋・特別な鎧の置き直しは200回までにしている（Hero が小さな囲いの中にいる地図では行ける空きマスがなく、永遠に置き直して止まっていた）
- 1階は、大蜘蛛の巣の危ない範囲（`Spider.DangerCells()`）を通らずにスタート地点から `>` と Sting へ歩いて行けること、スタート地点が危ない範囲に入っていないこと（`nestsLeaveWayOpen()`）

### 戦闘
- ダメージ = `攻撃者のstrength - 防御者のtoughness + ランダム(-1〜+1)`（0以下なら無効）
- 武器装備で strength 加算、鎧装備で toughness 加算
- HP0で死亡 → グラフィックが `%`（死体）に変わる
- 死体の所持品と gold が床に落ちる（落としたら `gold` を 0 にする。0 にしないと死体から毎ターン同じ金貨が出る）

### Ice Jerry と凍傷
- Ice Jerry（`I`）は動かず、近接攻撃もしない。Hero に攻撃されると怒る
- **Companion は Ice Jerry を攻撃しない**（Dwarf と同じ扱い。魔法・近接・逃走判定の対象外、`tryMove()` でも `isCompanion && e is Ice` は攻撃せず通行不可、射線上にいれば魔法を撃たない）。以前は Companion の魔法で怒り、隣の Bilbo などを凍らせて凍傷にしていた
- 怒っている間、隣にいる生き物（Hero・Companion・ほかの敵）から**毎ターン1体をランダムに選び**、50%で4〜7ターン凍らせる（「○○ は凍りついた！」）。すでに凍っている相手・倒れている者・戦わない相手（`isNonHostile`）は対象外
- **凍傷**: Ice Jerry に凍らされている間、毎ターン15%で HP-1（「○○ は凍傷を負った！」）。HP が0になれば死体になり持ち物を落とす（`Entity.becomeCorpse()`。撃破の処理と共通）。Hero が凍傷で倒れたら `tick()` の凍結のループを止める
- 言葉の使い分け: **状態は「凍結」**（`Entity.frozen`＝残りターン数、`Entity.frozenBy`＝凍らせた者）、**出来事は「凍傷」**（`Entity.applyFrostbite()`、`CombatKind.Frostbite`）。凍傷は `frozenBy` が Ice Jerry のときだけ起きる。Scroll of Sleep の眠りやアンバーの時間停止で止まっているとき（`frozenBy` が空）は起きない。それらで凍結を上書きしたら `frozenBy` を空にする。凍結が解けたら `frozenBy` も空に戻す
- 敵・Companion の凍傷は `Entity.move()` の凍結の処理、Hero の凍傷は `Logic.tick()` の凍結のループで判定する

### Dragon の炎
- Dragon（`D`、HP 10・強さ4・固さ4）は、縦横の歩数で2マス以内にいるパーティーメンバー（Hero・Companion）のうち一番近い者に炎を吐く（同じ距離ならランダム）。当たる確率 30%、ダメージ 2〜3 からサファイアの結界の値（小1・大2）を引いた値。0 なら「炎は X の結界に阻まれた」（`CombatKind.Barrier`）。鎧の固さは効かない（鎧を着ても安心できない敵にし、結界の宝石を集める意味を持たせるため。2026-11-28 に決めた）。追いかける相手は Hero
- **炎は壁を越えない**（`Dragon.breathReaches()`）: 隣は届く。縦か横に2マスなら間のマスが壁でないこと。斜め隣なら角を作る2マスのどちらかが壁でないこと。届く相手がいなければ炎を吐かずに動く
- 炎で倒れた者は `becomeCorpse()`（近接攻撃で倒れたときと同じ）

### 特別な鎧（MagicArmor.cs）
- **透明のクローク**（`Cloak`、name「Cloak of Invisibility」、固さ2・錆びない。2階に1個、Hero から行ける場所に置く）: 着ている者は敵に見えない（`Entity.isInvisible`）
  - 敵は追いかけてこない（`Logic.targetFor()`: Hero が透明なら、敵には本物の Hero のかわりに適当な床のマスを「追いかける相手」として渡す。パーティーとゴルゴンの首には本物を渡す）。群れの仲間呼び（`rallyTarget`）も見えない相手には向かわない
  - Dragon は狙って炎を吐かない。Siren の魅了・Ice Jerry の凍結・Scylla の攻撃・キルケーの豚化も見えない相手を選ばない。ゴルゴンの首は「こちらが首を見ると石になる」ので効く
  - 攻撃しても姿は出ない。ただし敵が歩いてきて着ている者のマスに入ろうとすれば、体がそこにあるので攻撃になる
  - 見えない者に攻撃された Dragon は、3ターンのあいだ、狙える相手がいなければ手探りで2マス以内の適当なマスに炎を吐く（そこにいれば当たる。地図の外には吐かない）
  - 地図では着ている者の `@` を灰色、戦闘ビューでは半透明（`Anim.alpha`）で描く
- **氷のクリスタルのチェインメール**（`CrystalMail`、name「Crystal Chain Mail」、固さ3・錆びない。3階に1個）: Dragon の炎のダメージを2減らす（`CrystalMail.BreathGuard`。サファイアの結界とは別に効く。「氷の鎧が炎を受け止めた」）
- 敵はどちらも拾いに行かず、着ない（`Entity.GearPower()` が -1。透明の敵になってしまうため）
- Companion は鎧を `Companion.ArmorValue()` で比べる: クロークはいつも一番（100）、氷の鎧は固さ+2。固さだけで比べると「弱い鎧」として捨ててしまうため
- ボットで測った遊び方（約200回ずつ）: 「クロークと氷の鎧を別々の Companion に渡す」と、5階に着く Companion が平均0.04→1.2体に増えた。「氷の鎧は Hero が4階まで着る」と4階の死亡が減るかわりに Companion が減る。クリア率はどちらも5%前後

### Scroll
- 6種類: Identify・Enchant Weapon（構えている武器 +1）・Enchant Armor（着ている鎧 +1）・Protect Weapon・Protect Armor（錆びなくする）・Sleep（有害、4〜7ターン眠る）。強化に上限はない（読むたびに +1）。武器・鎧を替えると強化した分はなくなる
- **効果がはっきり出たら、その場で識別される**（Rogue・NetHack と同じ。`Scroll.use()`。各効果の関数が成功したときに `effectShown` を立てる）。「（Scroll of ... だとわかった）」と出る。武器・鎧がなくて何も起きなかった（「損した気がする」）、識別する物がなかった（「損した気分がした」）ときは識別されない
- ラベルと効果の対応・識別済みかどうかは `static`（`Scroll.scrolldef`・`Potion.potiondef`）で、起動のたびに並べ直す。そのままではセーブに入らないので、`SaveData.potionDefs`・`scrollDefs` に書き出して戻す（「セーブ・ロード」の節）

### 成長
- 経験値5点でHPmax増加（+1〜3）・**MPmax増加（+1〜3）**、経験値リセット
- **自然回復**: 毎ターン、生きている者は（動いても立ち止まっていても）20% で HP+1（`Entity.naturalRegen()`。Hero は `Logic.tick()`、ほかの者は `Entity.move()` から呼ぶ）。凍っている・石になっている・時間が止まっている間は回復しない。眠っている間（Scroll of Sleep。`Entity.asleep`）は回復する。以前は「1歩動こうとしたとき」（`manualmove()`）だけ回復していたので、Hero のそばで待つ Companion や動かない敵（Scylla・キルケー・Ice Jerry など）は回復しなかった（2026-12-06 に変更）

### パーティ
- Hero（赤）+ Companion 2体（青）の3人パーティ
- Companion は `isPartyMember = true`、`isCompanion = true`
- Hero が Companion のマスへ移動すると位置を入れ替える。Companion は自発的に入れ替えない
- Companion の AI（`Companion.move()`）の優先順位:
  0. **Heroから離れすぎ**（マンハッタン距離 > 8）: 他の行動をキャンセルして即座にHeroへ追従（`MAX_HERO_DISTANCE = 8`）
  1. **クエストアイテム配達**（名前付き武器を所持）: その物を欲しがっている者（`Entity.wantedQuestItem` が engraveName と一致する者。Bilbo＝Sting、Elpenor＝櫂）がこの階にいればそちらへ移動。隣接したら待機（受け取りは受け取る側の `doMove()`）
  2. **魔法攻撃**（HP > max/3 かつ MP > 0）: 8方向2マスに敵がいて射線上に味方がいなければ魔法を放つ
  3. **射線確保移動**（HP > max/3 かつ MP > 0）: 隣接セルに移動すれば射線が開く場合は移動（**実際に移動できた場合のみ次の行動をスキップ**）
  4. **近接攻撃フォールバック**（HP > max/3）: 隣接敵を装備武器で攻撃
  5. **逃走**（HP ≤ max/3 かつ視界内に敵）: 敵から遠ざかる方向へ移動。Heroから6マス以内に留まる
  6. **アイテム探索**: 視界内・6マス以内・Heroから8マス以内のアイテムに向かう
  7. **Hero追従**: `maze.walk()` の実経路長が `FOLLOW_DISTANCE`（2）を超えていれば最短経路で1マス移動。壁を挟むとマンハッタン距離だけでは近く見えて動かなくなるため、経路長で判定する
- **Companion は Hobbit を一切攻撃しない**（魔法・近接・素手すべて）。`Entity.tryMove()` 内でも `isCompanion && e is Hobbit` の場合は攻撃せず通行不可とする。魔法は経路上の誰にでも当たる（下記「Companion の魔法」）ので、Hobbit が射線上にいるときは撃たない
- フロア移動時、CompanionはHeroの近く（距離3以内・歩行距離10ステップ以内）に再配置される
- Companion の配置（`changePosNear`）は `maze.walk()` で到達可能性と歩行距離（`maxWalkDist=10`）を確認してから確定する。到達不能または遠すぎる位置には配置しない
- `changePosNear` は壁に加えて穴のマスも選ばない。Logic から Companion を Hero の近くに置くときは必ず `Logic.placeCompanionNearHero()` を使う。これは「穴も生きている敵のいるマス（6階の Scylla 等）も通らずに Hero のもとへ歩いて行けるか」を `isReachableAvoidingPits(..., avoidCreatures: true)` で確かめて位置を選ぶ（`maze.walk()` は穴も敵も通れるものとして扱うため、海峡の向こう側に置かれてしまう）。6階は Companion を配置した後に海峡の壁の帯を作るため、`initEnemyAndThings()` で海峡を作った直後にも同じ条件で置き直す

### Companion の魔法
- MP初期値1、レベルアップで +1〜3 増加
- 毎ターン20%でMP自然回復
- 魔法を放つと MP を1消費
- 8方向2マスに飛ぶ。壁で止まる
- **経路上の誰にでも当たる**（Nethack と同じ。`castMagic()` は相手を選ばない）。当てられた相手は攻撃されたとみなす（`beat()`。Ice Jerry・Hobbit などが怒る）。ただし戦わない相手（`isNonHostile`＝Teiresias・降参した Circe）は当たっても HP が減らない（「びくともしない」。クエストの案内役を倒してしまわないため）
- **撃つかどうかの判断**（`hasFriendlyFireFrom()`）: 経路上に味方（Hero・Companion）か、敵ではない相手（Hobbit・Dwarf・Ice Jerry・Teiresias・降参した Circe・怒る前のキュクロプス）がいれば撃たない
- ランダムダメージ（1〜2）。敵・Heroどちらにも当たる
- 魔法記号: 左右`-` 上下`|` 右上左下`/` 左上右下`\`（シアン色で1秒表示）

### Companion のアイテム挙動
- 地図の文字の色は `Entity.mapColor`（既定は赤。Companion は青）。同じ記号の者を見分けたいときに上書きする（ほかのキュクロプス＝橙、Elpenor＝青白）
- `%`（死体）: 歩いた時に食べる（HP+1）
- `$`（ゴールド）: 歩いた時に拾う
- `!`（ポーション）: 拾ったターンに即使用。識別済みで有害なら drop
- `?`（スクロール）: Hero と同じ考え方で使う（`Companion.manageScrolls()`。`autoEquip()` から毎ターン呼ぶ。1ターンに1枚）
  - 未識別なら、視界に敵がいないときに読んで確かめる（効果が出れば識別される。下の「Scroll」の節）
  - Enchant Weapon・Enchant Armor・Protect は貯めておき、`ENCHANT_FLOOR`（5）階から今の武器・鎧に使う。階は `Logic.tick()` が `Companion.currentFloor` に入れる
  - 自分ではもう役に立たない物（`scrollUseless()`: Sleep、Identify＝Potion はすぐ飲むので識別する物がない、錆びない装備への Protect）は床に置いていく（「X は Y を置いていった」）。Hero が拾える
- `)`（武器）・`[`（鎧）: 拾って自動装備。今より弱い or 同レベルなら drop
- **名前付き武器（`engraveName` あり）**: 装備・dropせずクエストアイテムとして保持
- 有害判定: Poison/LoseStrength/Amnesia Potion、Scroll of Sleep
- **拾っても捨てるだけの物は探しに行かない**（`Companion.wouldDiscard()`）: 今の装備以下の武器・鎧（名前付きのクエストアイテムは除く）、識別済みで有害な Potion、`scrollUseless()` の Scroll。探しに行くと「拾う→すぐ捨てる→Hero について1歩離れる→また拾いに戻る」を繰り返してそばから離れなくなるため

### 1〜4階の追加の敵・NPC（2026-12）
- 1〜4階が単調だったので、使っていなかった「錆」を生かす敵と、金貨の使い道・寄り道のクエストを足した。配置数は `elist`（Acid は `A` 列、大蜘蛛は `s` 列）
- **錆**: `Weapon.rust()`・`Armor.rust()` は錆びていない錆びる物だけを錆びさせる（1回だけ −1。何度錆びても −1 のまま）。Protect の Scroll で錆びなくなる。`repairRust()` で錆を落とすと1が戻る
- **Acid Blob**（`A`、HP 3。2階に1体、3階に2体）: 2ターンに1歩さまよい、生き物のいるマスには入らない。隣のパーティーメンバー（見えない者は除く）に 30% で酸を吐き、鎧を錆びさせる（`CombatKind.AcidSpit`）。殴られると、殴った武器が錆びる（`beat()`）
- **Dwarf の鍛冶屋**（`DwarfSmith`、`d`、金色、HP 20、`isNonHostile`。2階に1人、Hero から行ける場所）: 初めて隣に来たときに案内する。Hero がぶつかると（`Logic.heroStep()`）仕事を1つ頼める（そのターンは進む）。順番は「錆びた武器を直す → 錆びた鎧を直す（金貨10枚）→ 武器か鎧を +1 鍛える（武器の強さが鎧の固さ以下なら武器、それ以外は鎧。30枚から、頼むたびに10枚ずつ高くなる）」
- **大蜘蛛**（`Spider`、`s`、HP 8・強さ3・固さ1。1階に2体）: 1階の Hero には強すぎる敵で、最初は避けて、Sting を手に入れたり強くなったりしてから倒しに来る相手
  - 最初にいた場所が巣（`homeX`・`homeY`）。巣から2マス以内（`NestRange`）しか動かず、Hero が歩いて6歩以内なら近づく
  - 8方向・2マス先まで糸を投げる（`WebRange`。壁で止まる。Companion の魔法と同じ届き方）。25% で当たり、2ターン動けなくする（`frozen`。`CombatKind.Web`、戦闘ビューは蜘蛛の巣の膜 `Anim.web`）。見えない者・すでに動けない者には投げない。隣の相手には噛みつく
  - **巣の宝**: 巣に金貨25枚と、1つ目の巣は武器（`Weapon(maze, 2)`）、2つ目は鎧（`Armor(maze, 2)`）を置く
  - **Sting がよく効く**（`Entity.tryMove()` でダメージ +2）
  - パーティー以外は大蜘蛛を攻撃しない。Kobold は巣（巣から2マス以内）に入らない
  - **Companion は大蜘蛛を攻撃せず（魔法・近接とも）、巣の危ない範囲（巣から2マス以内と、そこから糸が届くマス。`DangerCells()`）に外から入らない**。中にいたら、まず外へ出る（`Entity.avoidCells`・`Companion.stepOutOf()`）。その範囲の物は拾いに行かない。ボットで約400回ずつ測ると、大蜘蛛に倒される Companion は「避けない」43回・「巣だけ避ける」45回・「範囲を避ける」2回だった
- **捕らわれた Hobbit**（`CaptiveHobbit`、`h`、HP 8。3階、Hero から遠い場所に1人、Orc 2体が見張り）: 見張りの Orc が3マス以内にいなくなってからパーティーメンバーが隣に来ると助け出せる。助けたあとは Hero について歩き、Hero がそのマスへ進むと位置を入れ替える。3階の `>` から下りるとき3マス以内にいれば、お礼に金貨60枚と Healing Potion（`Potion.CreateHealing()`）をくれて去る。敵は捕らわれた Hobbit を攻撃しない

### Dwarf
- 文字: `d`、HP=5、strength=3、toughness=1
- **2ターンに1回**行動（迅速性が低い）
- **壁優先移動**: 隣接する壁がある方向からランダムに選択。なければランダム移動
- **壁掘り**: 同じ壁に4回以上押し当てると、4回目以降は毎ターン20%の確率で壁を崩す
  - 壁が崩れた場合、さらに20%の確率で `$`（金貨3〜7枚）が出現する
  - 壁が崩れても視野外なら画面には反映されない（`breakWall()` は `isVisible` を変更しない）
- **パーティと不可侵**: `@`（Hero・Companion）と `h`（Hobbit）は Dwarf を攻撃しない。Dwarf も `@` と `h` を攻撃しない
- **近くで掘ると音**: パーティメンバーとのユークリッド距離が5以内で壁に押し当てると「がんがんがん」と出力
- **配置**: `elist`（`initEnemyAndThings()`）の小文字 `d` 列で階ごとの出現数を指定（デフォルトは2階のみ1体）。`clist` の大文字 `D` は Dragon が使用済みのため、Dwarf には小文字 `d` を割り当てている
- Companion の AI から完全に除外: 魔法攻撃・射線確保・近接攻撃・逃走判定（`getNearestEnemy()`）すべて対象外。魔法の経路上にいれば Companion は撃たない（撃った魔法は経路上の Dwarf にも当たる）
- **5x5壁クリアで1階上に穴発生**: Dwarf が壁を崩し続け、任意の5x5エリアが壁ゼロになると、その中心座標に対応する1階上の床タイルが穴（`MazeDist.pits`）になる。重複トリガー防止のため `triggeredPits` HashSet で管理。穴は `MazeAlgo.takePendingPits()` → `Logic.processPendingPits()` のパイプラインで `savedFloors[floor-1].maze` に反映される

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

### フロア状態管理（savedFloors）
- `floorHistory: Stack<FloorState>` を廃止し `savedFloors: Dictionary<int, FloorState>` に変更
- 全フロアの状態を番号をキーに保持するため、「一度戻った階」への再移動でも状態が保持される
- セーブ/ロード: `formatter.Serialize(stream, savedFloors)` で永続化。旧フォーマットのセーブは SerializationException をキャッチして案内メッセージを出す

### Hobbit
- 全Hobbitに名前あり（Frodo, Samwise, Merry, Pippin, Lobelia, Fatty 等）。2階に2体、3階に2体
- 話しかける（Hero が隣に来る）と名前を名乗る。**話すのは隣に来た最初のターンだけ**（`wasAdjacent`。隣にいる間は繰り返さない。離れてまた隣に来ると話す）
- Bilbo 以外の Hobbit は、名乗ったあと宝石クエストの昔話を1つずつ語る（`Hobbit.loreIndex`。2階の1人目＝話0、2人目＝話1、3階の1人目＝話2）。内容は「宝石クエスト」の節を参照
- 3階の Hobbit 1体が **Bilbo**（クエストギバー）: HP=10、攻撃されても怒らない。1階の Sting を3階まで運ぶ依頼になる
- Bilbo は毎ターン隣接するパーティメンバー（Hero・Companion）が Sting を持っているか確認する。持っていれば受け取りクエスト完了（Heroの位置によらず実行）

### クエスト: Stingを届けよ
- **発生**: 3階で Bilbo に隣接すると依頼される
- **目標**: 1階にスポーンする名前付きダガー「Sting」（`engraveName = "Sting"`）を Bilbo に届ける
- **完了条件**: Bilbo に隣接した状態で Sting を所持（Hero または Companion どちらでも可）
- **報酬**: Gold +30
- Companion が Sting を拾った場合、自動的に Bilbo のもとへ届けに向かう
- Sting を受け取ったあとの Bilbo は、次のターンに「玉座の大きな宝石は2階から4階に散らばっている。似た色の偽物もあるが、本物は不思議な力を持つ」と宝石クエストの手がかりを話す（以後も会うたびに話す）

### アイテム記号
| 記号 | 種類 |
|------|------|
| `@`  | Hero / Companion |
| `d`  | Dwarf（金色は2階の鍛冶屋） |
| `s`  | 大蜘蛛（1階） |
| `A`  | Acid Blob（2・3階） |
| `$`  | Gold |
| `)`  | Weapon |
| `[`  | Armor |
| `!`  | Potion |
| `?`  | Scroll |
| `%`  | 食べ物・死体（7階のモーリュの根・5階のロートスの実も同じ記号） |
| `>`  | 下り階段 |
| `<`  | 上り階段 |
| `*`  | 宝石（Gem）本物・偽物共通。色で種類を推測する |
| `_`  | 祭壇（Altar）4階のみ。空=灰色、嵌め込み済=宝石色 |
| `S`  | Siren（5階） |
| `P`  | Polyphemus（5階、赤）／ほかのキュクロプス（5階、橙。ポリュペモスの叫びで来る） |
| `H`  | ライストリューゴーン族（6階、灰緑） |
| `q`  | 太陽神の牛（6階、金色） |
| `C`  | CursedSailor（6階） |
| `Y`  | Scylla（6階） |
| `X`  | Circe（7階） |
| `W`  | 狼（7階。キルケーの館） |
| `L`  | 獅子（7階。キルケーの館） |
| `G`  | Shade（7階、赤）／Elpenor（7階、青白） |
| `"`  | イーノーのヴェール（5階の報酬） |
| `&`  | Teiresias（7階）。「唯一の高位存在」向けの記号として今後も共用予定 |
| `M`  | ゴルゴンの首（7階。テイレシアスに会ったあと） |
| (穴) | DarkSlateGray塗りつぶし（文字なし）。6階のカリュブディスもこの仕組みを流用 |

### 敵の群れと装備

- **群れ**（`Entity.isPackAnimal`。Orc・Kobold・CursedSailor）: 方向決めは `Entity.packStep(maze, entitylist, target, chaseDist)` に共通化。優先順位は
  1. 仲間を攻撃した相手（`rallyTarget`、残り `rallyTurns`）へ向かう
  2. Hero が `chaseDist` 以内なら Hero へ
  3. 4マス以内に今の装備より強い武器・鎧が落ちていれば拾いに行く（`canEquip` のとき。名前付きの武器は除く。自分より弱い物は拾いに行かない）
  4. 余った武器・鎧を渡せる仲間がいれば、その仲間のほうへ
  5. 8マス以内の一番近い同じ種類（同じ graph）から3マス以上離れていれば寄る
  6. ランダムに歩く
- **助けを呼ぶ**: `Entity.tryMove()` の攻撃と `Companion.castMagic()` の命中のあと `callPack(攻撃者)` で、攻撃された者の6マス以内の同じ種類に `rallyTarget`（8ターン）を伝える。違う種類どうしは今まで通りぶつかると攻撃し合う
- **装備**（`Entity.canEquip`。Orc・Kobold・CursedSailor・Hobbit・Dwarf）: パーティー以外が物を拾ったあと `equipBest()` で、持ち物の中の今より強い武器・鎧を構える・着る（見えているときだけ知らせる）。**Polyphemus は装備しない**（人間の2倍の背丈の巨人で人間用の鎧は着られず、武器も原作どおりの棍棒のまま）。倒すと装備ごと床に落とす（`becomeCorpse()`）
- **敵は装備の強さの半分（切り上げ）しか生かせない**（`Entity.EnemyGearBonus()`。`getStrength()`・`getToughness()` でパーティー以外に適用）。ダメージは「強さ−固さ」なので、鎧の固さがそのまま足されると Hero の攻撃が通らなくなるため（シミュレーションで、今の階の1つ前の装備の Hero では鎧を着た Orc を倒せなかった）。落とした物は元の強さのまま。拾いに行く・着替える・渡すの判断（`GearPower`・`EquippedPower`）も半分の値で比べるので、敵にとって同じ強さの物（Leather Armor と Ring Mail など）は拾いに行かない
- **Orc は最初から Leather Armor を着ている**（素の固さ0＋1＝以前と同じ1）。倒すと落とす
- **余った装備を仲間に渡す**: `move()` が `doMove()` の前に `shareGear()` を呼び、装備していない武器・鎧を、隣にいる同じ種類の仲間（今の装備より強くなる者）に直接渡す（「X は Y を Z に渡した」。受け取った仲間は `equipBest()`）。床に落とす方式は、渡す側が同じマスで拾い直してしまい渡らなかったのでやめた。渡す相手がいなければ持ったまま
- `rallyTarget`・`rallyTurns`・`stoneGaze`・`PolyphemusQuest` の新しい項目は後から足した保存項目なので `[OptionalField]`（古いセーブも読める）。保存項目を足すときは同じようにすること

### 宝石システム（Gem）

- 表示文字: `*`。色で本物・偽物の種類を推測する
- 本物の宝石は **効果が発動したとき** または **Scroll of Identify** によって名前が判明する
- 識別前は「ピンクの宝石」「青い宝石」「琥珀色の宝石」「水色の宝石」のような見た目名で表示

| 本物 | 色 | 能力 | 偽物 | 偽物色 |
|------|----|------|------|--------|
| ローズクォーツ（春） | ローズピンク | **回復**：5ターンごとHP+1（大:3ターン） | ロードナイト | 赤みピンク |
| サファイア（夏） | ロイヤルブルー | **結界**：受けるダメージ-1（大:-2） | アイオライト | 青紫 |
| アンバー（秋） | 琥珀色 | **時間停止**：攻撃時30%で敵1ターン凍結（大:2ターン） | シトリン | 黄金色 |
| アクアマリン（冬） | アクアマリン | **クリティカル**：攻撃時15%で1.3倍ダメージ・端数切捨て（大:25%で1.5倍） | ブルートパーズ | 空色 |

- `power` フィールド: 1=小さな原石（通常効果）, 2=大きな原石（強化効果・クエスト対象）
- 宝石は Bat 以外のすべてのキャラクター（Hero・Companion・Hobbit・Orc・Kobold 等）が拾える（Bat は `levitation=true` のため不可）
- Companion は宝石を `findNearestItem()` で検索・自動収集する
- 同一セルに複数の宝石がある場合は歩くだけですべて拾う（スタックしない）
- **生まれつきの力**: `Entity.innateBarrier`・`innateCrit`（virtual、既定 0）を上書きすると、宝石を持たせずに同じ力を持たせられる（`getGemBarrier()`・`getGemCritChance()`・`getGemCritPower()` が宝石と合わせて一番強いものを使う）。宝石を持たせると倒したとき床に落ちるため。今は7階の狼（冬の牙＝クリティカル 2）と獅子（夏のたてがみ＝結界 2）
- **同じ季節は最強1個のみ有効**（大+小を持っても大単独と同じ効果。結界は合算ではなく最大値）
- **効いていない宝石は仲間のために床に置く**（`Companion.dropSpareGems()`）: Companion は、同じ季節でほかに同じ強さ以上の本物を持っているとき、隣にその季節の宝石を持っていない（またはもっと弱い物しか持っていない）仲間（Hero・もう1体の Companion）がいれば、効いていない方を足元に置く（「X は Y を Z のために置いた」。1ターンに1個）。拾うのは受け取る側で、床にあるので敵に拾われることもある（ゲーム性のため、手渡しにはしていない）。偽物は置かない。Hero は自動では置かない（プレイヤーが `d` で落とす）
- Companion は自分に効かない宝石（同じ季節で同じ強さ以上を持っている）を拾いに行かない（`wouldDiscard()`。置いた宝石を自分で拾い直さないため）
- ローズクォーツの回復効果は敵を含む**全エンティティ**に適用される

### クエスト：伝説の宝石を集めよ（祭壇に捧げよ）

- **目標**: 大きな原石4種（大ローズクォーツ・大サファイア・大アンバー・大アクアマリン）を4階の祭壇4つに嵌め込む
- **大きな原石の配置**: 1階=なし、2階=大ローズクォーツ、3階=大サファイア、4階=大アンバー+大アクアマリン（4階のみ2個）
- **小さな原石**: 各フロアに2個のランダムな石（本物・偽物混在）が散在
- **祭壇（Altar）**: 4階にのみ4つ配置（graph=`_`）。東南西北の端に近いマスをBFS(幅優先サーチ)で選択。通行可能
  - 空き祭壇は灰色の `_`、宝石嵌め込み済みは宝石色の `_` で表示
  - 一度見たら遠ざかっても表示される（階段と同様）
  - 祭壇ごとに受け入れる宝石の季節がある（東＝春・南＝夏・西＝秋・北＝冬）。直接は教えず、**Hobbit の謎かけで示す**:
    - 話0（2階）: 地下4階の王の間には季節の女神の玉座があり、四方の台座に大きな宝石がはめられていた。今は盗まれて台座だけ。宝石を台座に戻した者には女神の褒美がある（クエストの目的）
    - 話1（2階）: 『日の昇る方には、花咲く季節の石を。日の最も高い方には、深い海の色の石を』（東＝春の薔薇色、南＝夏の青）
    - 話2（3階）: 『日の沈む方には、実りの季節の蜜の色の石を。日の届かぬ方には、凍った水の色の石を』（西＝秋の琥珀色、北＝冬の水色）
    - 祭壇の配置（`Logic` の東南西北と季節の対応）を変えるときは、謎かけ（`Hobbit.Lore`）も合わせて直すこと
- **嵌め込み方法**: Heroが祭壇の上に立ち、インベントリから大きな宝石を選んで `u` を押す。Hero が空いている祭壇の上に乗ると「台座には宝石をはめるくぼみがある。（持ち物の一覧で宝石を選び、u ではめ込む）」と表示する（`Logic.tellAltarHint()`。移動は `Logic.heroStep()` に共通化）。Help にも記載
  - 季節が一致すれば嵌め込み成功 → 宝石が識別され、宝石の効果は消える
  - 一致しなければ「何も起きなかった」（拾い直し可能）
- **完了条件**: 4つの祭壇すべてに正しい宝石が嵌め込まれた状態でフロア4に滞在中
- **4階の下り階段は、4つすべてをはめるまで現れない**（宝石のクエストが5階へ進む条件）。生成時は `>` を置かず、Hero から行ける位置を `GemQuest.stairX/stairY`（`hiddenStair = true`）に覚えておき、4つ目をはめたとき `updateGemQuest()` が置く（「玉座の間が震え、床に下り階段が現れた！」）。すでに `>` がある古いセーブでは2つ目を置かない。Help の `u` にも書いてある
  - 4階で、Hero から行ける場所の8割を見ても階段がなければ、一度だけ「下り階段が見当たらない…。祭壇に宝石を戻せば、道が開けるかもしれない」と出す（`GemQuest.noStairHinted`）
  - 大きな原石をはめると効果が消えるので、5階より下は大サファイアの結界なしで進むことになる（4階の Dragon と戦う間はまだ持っている）
- **報酬**: Gold +200と勝利メッセージ
- **進捗表示**: ステータスラベルに `★/☆` で各祭壇の嵌め込み状況を表示（フロア4滞在中のみ更新）
- **クエスト管理**: `GemQuest` クラス（Logic.cs内）。フィールドは `roseQuartzEmbedded` 等。`gemQuest` はセーブ/ロード対応

**Companion の祭壇配達AI**（`Companion.doMove()` の優先順位3.5として挿入）:
- 大きな原石を持っていてフロアに空き祭壇がある場合、最も近い空き祭壇へ向かう
- 祭壇の上で自動的に嵌め込みを試みる。失敗（季節不一致）した祭壇を `failedAltars: Dictionary<Gem, HashSet<string>>` に記憶し、次に近い未試行の空き祭壇を探す
- **Amnesia Potionを飲むと `failedAltars` がクリアされ、すべての祭壇を再試行する**
- `failedAltars` は `[NonSerialized]`（セーブ/ロード後にリセット）

### 5〜7階：オデュッセイア由来のクエスト・敵

『オデュッセイア』の挿話をモチーフにした追加フロア。4階に下り階段（`>`）を1つ追加して接続している（4つの祭壇に宝石をはめると現れる）。

#### 5階：一つ目の巨人ポリュペモス

| 敵 | graph | HP | str | tough | 行動 |
|---|---|---|---|---|---|
| Siren | `S` | 4 | 3 | 0 | `elist`の`S`列で階ごとに配置数を指定（デフォルトは5階に3体）。待ち伏せ型で自分からは追跡しない。隣接するパーティメンバーには近接攻撃、そうでなければ射程5マス以内・射線が通る相手を40%の確率で`charmed`にする |
| Polyphemus | `P` | 16 | 6 | 3 | `elist`の`P`列で階ごとに配置数を指定（デフォルトは5階に1体）。Orc/Kobold型の追跡ロジック（距離6以内なら`maze.walk()`で追跡、それ以外はランダム移動） |

- **クエスト「一つ目の巨人を欺け」**: 5階でPolyphemusを視認すると自動発生（`PolyphemusQuest.triggered`）。撃破で完了（討伐のみ、原典のような目つぶし搦め手は未実装）
- **報酬**: **イーノーのヴェール**（`InoVeil`、graph `"`。原作第5歌で、ポセイドンの嵐の中で海の女神イーノーが授けた）。倒すと「海の女神イーノーが現れ…」と Hero の持ち物に入る（`PolyphemusQuest.veilGiven` で1回だけ）。持っている者は `applyPoseidonWave()` で押されない（渦に自分から入れば落ちる）。落とせば Companion が拾って持つ（`findNearestItem()` の対象）
- **ほかのキュクロプスたち**（原作第9歌）: `class Polyphemus : Cyclops`。巨人に共通なこと（記号 `P`、装備しない、追いかけ方 `giantStep()`、戦闘ビューの巨人の絵・重い攻撃音・倒れる演出＝`is Cyclops`）は `Cyclops` に置く。Polyphemus は継承にしたので古いセーブの `Polyphemus` 型も読める（`Cyclops` の項目は `[OptionalField]`／`[NonSerialized]`）
  - ポリュペモスの HP が初めて半分以下になると「ウーティス（誰でもない）にやられた！」と叫び（`PolyphemusQuest.cyclopsCalled`）、`Logic.pickFarCell(8)`（ゴルゴンの首と共通）で Hero から遠い床に `Cyclops` を2体出す（HP12・強さ5・固さ2、地図は橙、戦闘ビューは `CyclopsFig`＝色違いで少し小柄）
  - `Cyclops.doMove()`: ポリュペモスへ向かい、3マス以内か6ターンで「誰でもない者にやられたなら、神の病だ…」と返事して帰る（ポリュペモスが先に倒れていれば「…ウーティスとやらに関わるのはごめんだ」）。帰るときは Hero から離れ、Hero から6マスより離れたら `entitylist` から消える。駆けつける・帰るときは生き物のいるマスに入らない（体当たりで攻撃しない）
  - 怒るまでは `isPeaceful`（Companion は敵として扱わず、射線上にいれば魔法を撃たない）。パーティーに攻撃される（`beat()`）と怒り、巨人の追いかけ方で戦う
- **ポセイドンの怒り**（原作どおり、ポセイドンは直接戦わない）: Polyphemus を倒すと `PolyphemusQuest.poseidonWrath = true`（「海神ポセイドンの怒りを買ってしまった…」）。以後6階にいる間、`Logic.applyPoseidonWave()` が10〜16ターンおきに大波を起こす（`waveCountdown`。1で「西/東の沖から、大きな波の音が近づいてくる…」と予告し、向き `waveFromWest` を決める。0で大波）
  - 生きている生き物（文字の敵と `@`。Scylla と別フロアの Companion は除く）を波の向きへ最大2マス押す。波の先頭側から順に押し、壁・生き物の手前で止まる。穴（カリュブディス）に入ったらそこで止まり、Hero なら `heroFall()` で7階へ（そのターンは終わる）、ほかの者は直後の `checkPitFalls()` で落ちる
  - 戦闘ビューは戦闘以外の場面 `CombatKind.Wave`（`CombatLog.AddWave(who, dx)`。波が横切り人物が押される）、効果音 `Sfx.Wave`
  - 7階でテイレシアスに会ったとき、怒りを買っていれば「海神ポセイドンは、息子ポリュペモスを傷つけられた恨みを忘れていない…」と語る

- **ロートスの実**（`LotusFruit`、graph `%`、name「ロートスの実」。原作第9歌の食べると故郷を忘れる実。`elist` の `f` 列、5階に2個）
  - Companion が上を歩くと食べてしまい、`LotusTurns`（15）ターン座り込んで動かない（`Companion.lotusDazed`、`[OptionalField]`）。Hero が隣（マンハッタン距離1）に来ると「X は Y を引きずって連れ戻した」で元に戻る。時間が過ぎれば「我に返った」
  - **座り込んだまま Hero が階を移ると置いていかれる**（`Logic.leaveDazedCompanions()`。`ctrlStairDown`・`ctrlStairUp`・`heroFall` が `saveCurrentFloor` の前に呼ぶ）。`isInactive = true`・`leftOnFloor = 階`（`[OptionalField]`）にしてその階に残す。Hero がその階に戻ると「置いていった X と再会した」（`reactivateCompanionsOnCurrentFloor()`）。置いていかれた Companion は、ほかの階へ移るときの「Hero の近くに置き直す」対象にならない
  - Hero は食べずに持ち物に入れる（「甘い香り…」と注意）。`u` で食べると HP が満タンになるかわりに、その階の地図を忘れる（`amnesia`。`UseEffect.Lotus`）。パーティー以外が拾うと食べるが何も起きない
#### 6階：スキュラとカリュブディスの海峡

| 敵/ギミック | graph | HP | str | tough | 行動 |
|---|---|---|---|---|---|
| CursedSailor（呪われた乗組員） | `C` | 5 | 4 | 0 | `elist`の`C`列で階ごとに配置数を指定（デフォルトは6階に4体）。Orc/Kobold型の追跡雑魚。Hero が4歩以内にいると8〜13ターンおきに海峡の手がかりをつぶやく（スキュラの強さ、渦は何でも飲み込む、飲み込まれた者は深い底へ吐き出される、渡る道は二つ、魔女の島へは白い花の黒い根を持っていけ。全員で順番に回す） |
| Scylla | `Y` | 14 | 7 | 2 | 固定1体、移動しない。隣接する最大2体を1ターンで攻撃する |
| Charybdis（渦） | ― | ― | ― | ― | 敵Entityではなく既存の穴システム（`MazeAlgo.addPit()`）を流用した地形ギミック。踏むと即座に7階へ強制落下する |

- **強制チョークポイント**（`Logic.carveStrait6()`）: 6階生成時、他の配置より先にHeroの位置を基準としてマップ中央付近に南北の壁の帯を作り、通行可能な隙間（ゲート）を2箇所だけ残す
  - 一方のゲートにはScyllaを隣接配置、もう一方のゲートにはCharybdis（渦）を配置
  - 下り階段は壁の帯の向こう側（Heroから見て奥側）に強制配置されるため、**ゲートのどちらかを必ず通らないと下り階段・7階へ渡れない**
  - ゲートは帯のマスとその左右のマスを床にした3マスの通り道。生成後に「Heroから両ゲートの手前へ行ける」「両ゲートの向こう側から下り階段へ行ける」を**穴を壁とみなした BFS(幅優先サーチ)**（`isReachableAvoidingPits()`）で確認し、満たさなければ `strait6Valid = false` として `isMazeAcceptable()` でマップを作り直す（`maze.walk()` は穴を床として扱うのでこの判定には使えない）。下り階段の配置は試行回数に上限があり、固まらない
  - 地形編集には `breakWall()` ではなく副作用のない `MazeAlgo.setWall()` を使う（詳細は「既知の設計上の注意点」を参照）
- **クエスト「危険な海峡を渡れ」**: 6階到達で自動発生（`StraitQuest.triggered`）。7階へ渡り切れば（階段経由でもCharybdis経由でも）完了
- **報酬**: 未定（後日検討）
- **ライストリューゴーン族**（`Laestrygonian : Cyclops`、graph `H`、灰緑、HP 10・強さ5・固さ2。原作第10歌の岩を投げる巨人族。`elist` の `L` 列、6階に2体）
  - 海峡の手前側（Hero のいる側）に置く（`Logic.placeOnStraitSide()`。Hero から歩いて7歩以上、マンハッタン距離で岩の届く距離＋1より遠く、穴を通らずに行ける床）。`carveStrait6()` が `strait6Column`・`strait6FarSide` を覚える
  - 隣のパーティーメンバーは殴る。そうでなければ、8方向・`RockRange`（3）マス先まで（壁で止まる。`Spider.RayCells()`。大蜘蛛の糸と共通）の一番近いパーティーメンバーへ岩を投げる。当たる確率 `RockChance`（35%）、ダメージは `RockDamage`（3）〜4 − 鎧の固さの半分 − サファイアの結界。0以下なら「はね返った」。投げたら次のターンは投げない（`reload = 2`。次のターンの頭で1減るため）。それ以外は巨人の追いかけ方（`giantStep()`）で、群れ（`isPackAnimal`）
  - 戦闘ビューは `CombatKind.Rock`（弧を描いて飛ぶ岩が砕ける）。音は重く振る音＋当たれば巨人の一撃
- **太陽神ヘーリオスの牛**（`HeliosCattle`、graph `q`、金色、HP 6・強さ0・固さ1、`levitation`。原作第12歌。`elist` の `q` 列、6階の奥側に3頭）
  - 生きている間は `isPeaceful`。50% でぶらぶら歩く（壁・穴・生き物のマスには入らない）。パーティー以外は攻撃しない
  - Hero が初めてぶつかると「金色に輝く牛だ…」と警告してそのターンは進む（`warned`）。2回目からは攻撃になる
  - 倒した者（`killer`）がパーティーメンバーなら「空が急に暗くなった…」。`BoltDelay`（3）ターン後にゼウスの雷が `BoltDamage`（4）ダメージ（鎧も結界も効かない。`StraitQuest.bolts`＝`HeliosBolt` の一覧、`[OptionalField]`。`Logic.updateHeliosWrath()`）。狙われた者がその階にいない間は落ちない。数えるのは1頭につき1回（`countCattleKill()`。倒したターンに肉を食べられても数えるよう、`tick()` の床から片づけるループからも呼ぶ）
  - 肉（死体）は食べると HP +`MeatHeal`（3）
  - **Companion は牛を攻撃しないが、HP が最大の1/3以下で Hero が `TemptDistance`（4）より遠いと、隣の牛を「飢えに耐えかね」て攻撃する**（`Entity.tempted` を立てて `tryMove()`。原作の、オデュッセウスが眠っている間に仲間が牛を食べた話）
  - 戦闘ビューは戦闘以外の場面 `CombatKind.Lightning`（`CombatLog.AddLightning()`。空が光りジグザグの稲妻）、効果音 `Sfx.Thunder`
- 乗組員のつぶやきに「金色の牛には手を出すな」「岩を投げる巨人」の2つを足した
- ボットで測った（5階の手前で保存した状態56個から約400回ずつ、2026-12-20）: クリア率は追加あり 49.5%・なし 46.8%、5〜7階の死亡率も同じで、全体の難しさはほとんど変わらない。岩で Hero は死なず、Companion が6階で倒れる数が 9→15 体に増えた。ロートスの実はボットが必ず連れ戻すので置いていく場面、牛はボットが近づかないので雷の場面は測れていない（テスト OdyAddTest で動きのみ確認）

#### 7階：キルケーの島と冥府（最終フロア）

| 敵/NPC/アイテム | graph | HP | str | tough | 行動 |
|---|---|---|---|---|---|
| Circe | `X` | 8 | 2 | 1 | 固定1体、移動しない（Iceと同型）。隣接するパーティメンバーに30%の確率で`polymorphed`（豚化）を付与。モーリュの根を所持している相手・既に豚化中の相手には効果なし。**モーリュの根を持つパーティメンバーが隣に来ると降参する**（原典どおり。`Circe.yielded`、セーブ対象）: 豚にした者を元に戻し、「冥府の奥の盲目の予言者テイレシアスに会え」と案内し、以後は誰も豚にせず、誰からも攻撃されない（`isNonHostile`） |
| Wolf（狼）×2 | `W` | 7 | 8 | 2 | キルケーの館を守る（原作第10歌）。**冬の牙**: 生まれつき大アクアマリンと同じ力（25% で1.5倍。「Wolf の牙が深く食い込んだ！」）。`Logic.placeNear()` でキルケーから歩いて4歩以内に置く。Hero が歩いて5歩以内なら襲い、そうでなければキルケーから3マス以内に戻る。群れ（`isPackAnimal`。仲間が攻撃されると助けに来る）。物は拾わない（`levitation`） |
| Lion（獅子）×1 | `L` | 12 | 10 | 3 | 狼と同じ。**夏のたてがみ**: 生まれつき大サファイアと同じ力（受けるダメージ -2。「Lion のたてがみが X の攻撃を阻んだ」）。襲う距離は4歩。キルケーが降参すると狼も獅子も「尾を振り、おとなしくなった」（`CirceBeast.tamed`）。以後は誰とも戦わず（`isNonHostile`）、生き物のいるマスに入らずにぶらぶらする |
| MolyRoot（モーリュの根） | `%` | 1 | ― | ― | 敵ではなくアイテム。見た目は食料と区別がつかないが、拾っても食べられることはなく、所持しているだけでキルケーの豚化を無効化する。拾うと「食べない方がよさそうだ」という警告が出る |
| Shade（冥府の霊） | `G` | 1 | 1 | 0 | Bat型のランダム徘徊。複数体配置。`Entity.avoidsAttack()`により物理攻撃を50%の確率ですり抜ける。乗組員と同じ仕組みで、近くでテイレシアスのことや原典の仲間エルペーノールのことをささやく |
| Teiresias | `&` | 10 | 0 | 0 | 固定1体、移動せず戦わない冥府の予言者NPC。Hero・Companion問わず誰からも攻撃できない（`Entity.isNonHostile` が true。`Entity.tryMove()` の攻撃分岐と Companion の AI がこれを見る。魔法は当たるが HP は減らない）。クエスト完了役を誤って倒してソフトロックする事故を防ぐための措置 |

- 5〜7階のバランス調整（2026-11-29）: 呪われた乗組員を HP 3→5・強さ 2→4、Siren の強さを 1→3、6・7階の鎧を2個→1個（`elist`）にした。5階より下の Hero（固さ5前後）にも攻撃が通り、7階に着く前に固くなりすぎないようにするため
- 7階には下り階段がない（最終フロア）。小さな宝石も1〜4階の宝石クエスト専用のため7階では出現しない
- **クエスト「キルケーの呪いを越えて冥府へ」**: 7階到達で自動発生（`UnderworldQuest.triggered`）。到着時に「ここがキルケーの島…」に続けて、白い花をつけた黒い根の草（モーリュの根）がお守りになることを語る。Hero・Companionのいずれかがテイレシアスに隣接すると完了。報酬はGold+100
- **エルペーノールの霊**（原作第10〜11歌）: `class Elpenor : Shade`（graph `G`、地図は青白、戦闘ビューは `ElpenorFig`＝少し青い霊）。7階に1体と「エルペーノール」の櫂（`Weapon`、name「櫂」、engraveName `Elpenor.OarName`、強さ1、錆びない。戦闘ビューでは棒として描く）を置く。動かず、攻撃されない（`isNonHostile`）
  - Hero が隣に来た最初のターンに依頼（「わたしの櫂を見つけて、ここへ持ってきてくれ…」）。毎ターン、隣のパーティーメンバーが櫂を持っていれば受け取り、Gold +50。ほかの Shade は「静まり、消えていった」（ゴルゴンの首から逃げやすくなる）
  - Companion が櫂を拾うと、自分で届けに行く（`wantedQuestItem`）。Shade のささやきは「エルペーノールが…自分の櫂を探している…」
- **7階の到達確認**: `isMazeAcceptable()` は7階で Teiresias・Circe・MolyRoot・Elpenor・櫂のすべてに Hero から `maze.walk()` で行けることを確かめ、行けなければ作り直す（以前はテイレシアスが壁に囲まれて行けない地図が数%あった）
- 物語の流れ: 6階の乗組員がモーリュの根を教える → 7階でモーリュの根を拾う → キルケーが降参してテイレシアスへ案内する → Shade もテイレシアスのことをささやく → テイレシアスに会う
- **ゴルゴンの首**（`GorgonHead`、graph `M`。ゴルゴン三姉妹は原作に出ないので、原作第11歌の終わりの「ペルセポネがゴルゴンの首を送ってくる」だけを使う）: テイレシアスに会うと `Logic.spawnGorgonHead()` が置く。置き場所は、Hero が `<` へ逃げる道から2マス以内・Hero から歩いて7歩以上・`<` から3歩以上の床（`pickCellNearWayBack()`。帰り道が短いなどで見つからなければ、Hero から歩いて8マス以上離れた床）。首は宙に浮いているので、**Hero と Companion は首の下をくぐり抜けられる**（`Entity.tryMove()`。細い通路で帰り道がふさがって詰まないように）。誰からも攻撃できない（`isNonHostile`）。2ターンに1歩 Hero のほうへ漂い、隣まで来たら止まる。生き物のいるマスには入らない
  - **視線**（`Logic.updateGorgonGaze()`、7階のみ）: 首から6マス以内で `isSeeThru()` が通るパーティーメンバーは、毎ターン `Entity.stoneGaze` が1ずつ増え（「石になりかけている…（n/2）」）、2で `frozen = 6`（`GorgonGazeTurns`。2026-12-06 に 3→2）・`frozenBy = 首`（「石になった！」）。HP は減らない。見えない所へ逃げると0に戻る。すでに凍っている相手には効かない（凍結の重ねがけで `tick()` が固まらないように）。首は階をまたがないので、`<` で6階へ逃げれば逃げ切れる
  - **死者の霊が群がる**（原作第11歌。テイレシアスと話したあと、死者の霊が押し寄せてオデュッセウスは逃げ帰る）: 首と同時に `Logic.releaseShades()` が、生きている Shade を `swarming` にし、Hero から遠い床に Shade を5体足す（`ShadeSwarmExtra`）。群がる霊は Hero へ10歩以内なら向かい（生き物のいるマスには入らない）、隣のパーティーメンバーに 50% で**冷たい手**（鎧も結界も通り抜けて HP-1。`CombatKind.Hit`）。石になって動けない間に囲まれると危ない。**エルペーノールに櫂を届けて弔っていれば、霊は群がらない**（「冥府の霊たちは静かなままだ…」）
  - 戦闘ビューは `CombatKind.Petrify`（戦闘の種類。目からの視線、damage 3 で灰色の石の破片）。石になった者は氷のブロックのかわりに石の膜（`Anim.stone`・`DrawStoneCoat()`）。効果音 `Sfx.Petrify`
- graph `&` は「唯一の高位存在」向けの記号としてTeiresiasが使用している（Nethack由来）。将来「悪しき神」「魔王」のような敵を追加する場合も同じ記号を共用する想定

### 戦闘ビュー（画面左 360x401＝地図と同じ高さ）
- `Form1` のコンストラクタで `battlePic` を画面左に追加し、Designer 上の既存コントロールは実行時に X を +372 ずらしている（Designer ファイル自体は変更していない）。各段の地面の高さ（`Grounds`）は高さ 340 での値で、`GroundY()` が画面の高さに比例させる
- 戦闘の記録: `CombatLog.Add(attacker, defender, CombatKind, damage)`（静的・セーブ対象外）。`Entity.tryMove()` の攻撃分岐、`Companion.castMagic()`、Dragon（炎）、Ice（凍結）、Siren（魅了）、Circe（豚化）、`Logic.updateUnderworldQuest()`（テイレシアスとの対面）から呼ぶ
- `Form1.afterAction()` が `CombatLog.Drain()` → `BattleView.Play()` を呼ぶ。`show()` より先に呼ぶのはゲームオーバーのダイアログ中も倒れる演出を再生するため
- `Drain()` は各 defender の最後のイベントに、その時点で `hit <= 0` なら `killed` を付ける
- 再生: Timer 33ms で描画。1イベント 400ms（同じ相手との複数イベントは 320ms ずつ）、撃破は +300ms の倒れ込み。**入力はブロックせず、次の `Play()` で即座に場面が切り替わる**
- 場面は「敵（非パーティ側）1体 vs パーティ」を1段として最大3段。Hero が関わる段を優先。戦闘がないときはパーティと視界内で最も近い生き物の待機姿
- Hero の視界外（攻撃者・防御者とも `isEntitySeeable()` が false で Hero も無関係）の戦闘は表示しない
- 状態表示: 凍結=氷のブロック、魅了=頭上のハート、豚化=豚の頭。Hero の frozen/charmed は `tick()` のループ内で解けてしまうため、イベント由来でも表示する
- **新しい敵を追加したら `EnemyDesigns.Create()` にデザインを追加すること**（未登録は `GenericFig`＝頭に graph 文字の灰色スティックマンで表示される）。新しい攻撃手段を追加したら `CombatKind` を追加し、`BattleView.DrawEffect()`・`TextFor()` に演出を足す
- 描画座標系: 足元中心が原点・右向き・Hero の身長 100。左向きは `ScaleTransform(-1, 1)` で反転するので、文字は `Figure.Text()`（反転補正あり）で描く
- **戦闘以外の場面**も同じ仕組みで再生する（`CombatLog.IsCombat()` が false の種類）。記録する場所:
  - `Pickup`（拾う・死体を食べる）: `Entity.tryMove()` の拾うループ。パーティメンバーか、見えている者のみ
  - `Use`（Potion を飲む・Scroll を読む）: `Item.use()` が `AddUse()`、各効果の関数（`Potion.useHealing` 等・`Scroll.useIdentify` 等）が `SetUseEffect(user, 効果, 効いたか)` を書き込む。**新しい Potion・Scroll を追加したら `UseEffect` と `BattleView.DrawUse()` にも演出を足すこと**
  - `Fall`（穴・カリュブディスに落ちる）: `Logic.heroFall()`・`companionFall()`・`entityFall()`。Hero が落ちた場面は落ちる前の階の背景で描く
  - `Dig`（Dwarf の壁掘り）: `Dwarf` の「がんがんがん」・壁を砕く・金貨が出る（パーティが近いときのみ）
  - `Talk`・`Give`（Hobbit の昔話・Bilbo の依頼と宝石の話、Sting を渡す、乗組員・Shade のつぶやき、キルケーの降参）: `Hobbit`・`CursedSailor`・`Shade`・`Circe`。手を振る動きは Hobbit だけ
  - `Embed`・`GemsComplete`（祭壇への嵌め込み、4つ揃った）: `Logic.tryEmbedGem()`・`Companion.doMove()`・`Logic.updateGemQuest()`
- **待機画面**: パーティ、向かい側に「一番近い生き物」か「一番近い見えている穴（6階はカリュブディス）」、Hero が階段の上か隣なら背景に階段、手前の地面に見えている拾えるもの・祭壇を近い順に最大4個（名前付き）
- **階名タイトル**: 表示中の階が変わったら（階段・落下・ロード）画面中央に階名を約1.6秒出す（ロジック側の変更は不要）
- **物の絵**（`ItemDesigns.Create()`）: 見た目で区別できる情報は絵でも区別する。Potion は未識別名の色（`Potion.appearance`）で液体を塗り、Scroll は羊皮紙にラベル（`Scroll.label`）を書く。宝石は `DisplayColor` と大小、武器・防具は錆びを赤茶色、Sting は青白い縁取り、死体はその生き物の倒れた姿、モーリュの根は本来の姿（黒い根に乳白色の花）。**新しいアイテムを追加したら `ItemDesigns.Create()` にも絵を足すこと**（未登録は戦闘ビューに出ない）
- 武器の絵は `WeaponArt.Draw()` に一本化しており、手に持つ武器と地面の武器で共用する（手に持つ武器の錆びも見える）
- **背景のアニメーション**: 背景は階ごとに1枚の画像にキャッシュしているので、動かしたいものはキャッシュに含めず `BattleView.DrawAnimatedBackground()` で毎フレーム描く。今は6階の海の波のみ。ほかの階の動きもここに足す
- 手前の地面の物の名前は 9pt（左上の階名タイトルと同じ）。`LayoutFrontLabels()` が名前の幅を測り、隣と重ならないよう上下2段に振り分け、必要なら右へずらす
- キャラの名前は `LayoutNameLabels()` が隣と重ならないよう横にずらす
- **近接攻撃の間合い**（人型の攻撃だけ）: `Humanoid.StrikePoint()` が腕と武器の長さから「武器が当たる所」を求め、`BattleView.LungeDist()` はその位置が相手の体に来るところまで踏み込む。当たったときの光の線も同じ所に出す（`ImpactPoint()`）。自分よりずっと小さい相手と Bat には、`AimY()` の高さに合わせて腕を振る（`Anim.aimY`）。人型でない敵は体の幅から決め、光は相手の体のまん中

### 戦闘ビューの壺絵（黒像式）
- 戦闘ビューの絵は2種類あり、メニューの「表示」→「壺絵（黒像式）」で切り替える（`VaseArt.Enabled`。はじめは壺絵）。設定はセーブと同じフォルダーの `roguelike_view.txt` に書く。**絵を足す・直すときは両方を直すこと**
- 絵は SkiaSharp（NuGet）で描く。ブラウザ版（Blazor WebAssembly）でも使う予定のため。戦闘ビュー全体はまだ GDI+ で、`Figure.Render()` が `VaseArt.TryRender()` で1体ずつ画像に描いて貼る。演出（`DrawEffect()` など）は GDI+ のまま、`Vz` が true のとき壺絵の色にする
- 色は素焼きの橙（地）・黒・赤・白・黄土だけ。細部は黒の中に地の色で線をきざむ。重なる黒い形は地の色の縁で分ける。女性の肌は白。見分けに使う色（Potion の液体・宝石・錆び・Scroll のラベル）は残す
- **新しい人型を足したら `Humanoid.Vase`（`VaseLook`）を上書き、人型でない敵・物を足したら `HasVase` を true にして `PaintVase()` を実装すること**（なければ今までの絵で出る）。`VaseBox` からはみ出した所は切れる
- 背景（`VaseScenery`）は、黒い人物が埋もれないよう薄い釉の茶色で描く。2〜3段の場面では頭上の飾りを描かない。背景は画像にキャッシュし、6階の波だけ `DrawWaves()` が毎フレーム描く

### 効果音（SoundFx.cs）
- 音源ファイルは使わず、すべてプログラムで波形を合成する（22050Hz・16bit・モノラル。音ごとに1回だけ作ってキャッシュ）。**常に ON**（切り替えメニューはない。ユーザー指定）
- 鳴らす音: 武器ごとの攻撃（振る音＋当たった音）、攻撃の結果（クリティカル・はじかれた・結界・すり抜け）、武器を持たない敵の攻撃（噛みつき・炎・酸・凍結・魅了の歌・豚化・巨人の一撃・Shade）、Companion の魔法、金貨・ポーション・巻物を拾う音。それ以外の場面は無音
- `BattleView.Play()` が場面を組み立てたあと `CollectSounds()` で（音, 時刻）を集め、`SoundFx.PlayScene()` が1ターン分を1本に混ぜて（加算＋tanh で音割れ防止）`SoundPlayer` で非同期再生する。時刻はアニメーションに合わせる（振る音＝開始から30%、当たった音＝50%、拾う音＝55%）。新しい場面の音が来たら前の音は止まる。待機画面では鳴らさない
- 攻撃の音は `BattleView.AttackSounds()` で決める: 武器を持つ人型は `Humanoid.WeaponForSound`（武器の種類）ごと、持たない敵は種類ごと。**新しい武器・敵を追加したら `AttackSounds()` と `Sfx` にも音を足すこと**
- `SoundFx.silentForTest` は画面を使わないテスト用プログラムでスピーカーから鳴らさないためのもので、ゲームでは常に false

### セーブ・ロード
- `BinaryFormatter` で `roguelike.bin` に保存
- 保存するもの一式を `SaveData`（Logic.cs）にまとめ、**1回の `Serialize` で書き出す**。Hero・Companion は現フロアと `savedFloors` の各 `entitylist` に同じ参照で入っているため、別々に `Serialize` するとロード後に他フロアのリストの Hero・Companion が別物のコピーになる（本物の Hero がマップに出ず、敵からも攻撃されなくなる不具合の原因だった）
- `SaveData` には `hero` と `companions` も入れる（別フロアに落下中の Companion は `entitylist` にいないため）
- 旧形式（各データを別々に `Serialize`）のセーブも読める（`loadOldFormat()`）。ロード後に `removeStalePartyCopies()` で他フロアのリストから本物でない Hero・Companion を取り除く
- 保存済みフロアへ戻る処理（階段・落下）は `ensurePartyInEntitylist()` で、本物の Hero と行動中の Companion が `entitylist` にいることを保証する
- ロード後は `ensureTransients()` で非シリアライズフィールドを再初期化し、`newvision()` で視界を更新する
- **Potion・Scroll のラベルと効果の対応・識別済みかどうか**（static）は、`SaveData.potionDefs`・`scrollDefs`（`[OptionalField]`）に `Potion.ExportDefs()`・`Scroll.ExportDefs()` で書き出し、ロードで `ImportDefs()` で戻す。戻さないと、起動し直したあとに新しく出た物とセーブにあった物で同じラベルの意味が食い違い、持ち物の中で名前でまとめられてしまう。古いセーブ（項目なし）は、セーブにある物（`allSavedThings()`）から対応を拾い直す（`RebuildFrom()`。識別は戻せない）

## 既知の設計上の注意点

- ゲームオーバー判定は `Logic` ではなく `Form1.show()` 内で行われている（`Form1.cs` にコメントあり）
- **乱数は `Rng.Create()` で作る**（`Rng.cs`）。`new Random()` は時計から種を作るので、短い間に続けて作ると同じ種になる。以前は物を1つ置くたびに `Thread.Sleep(20)` で待って避けていた（1階を作るのに1〜数秒かかっていた）が、`Rng` が1つの乱数から種を配るので待たなくてよくなった（2026-12-06。7階を20回作る時間が約50秒→0.1秒）。種を固定したい所（戦闘ビューの背景・効果音）だけは `new Random(種)` のまま
- `entitylist` を `foreach` 中に変更できないため、死体の持ち物ドロップは `tick()` 内でループ外に分離して処理している
- **同じ物を2回拾わない**: 拾われた物は、そのターンの終わりまで床の一覧に空白の印（`graph == ' '`）で残る。`tryMove()` は空白の物と自分がすでに持っている物は拾わない。死体の持ち物を床へ戻すときも、すでに床の一覧にある物は足さない（拾ったターンに倒されると、倒れたとき印が元に戻って片づけられず、同じ物が床に2つ並び、Hero の持ち物に2回入っていた）。ロードしたときは `Logic.removeDuplicateThings()` が、以前の不具合で重なった持ち物と床の一覧を1つにまとめる
- `tick()` の `foreach` は `entitylist.ToList()` でスナップショットを取っている。Companion の自動装備drop など `move()` 内で `entitylist` を変更する処理があるため
- `Entity` に `isPartyMember`・`isCompanion` フラグあり。敵との `@` 衝突を攻撃にするか入れ替えにするかの判定に使用
- `Companion` の `pendingMagicEffects`・`magicRnd` は `[NonSerialized]`。デシリアライズ後は `ensureTransients()` で再初期化される
- `tryMove()` の `else` 分岐はすべての未知グラフ記号を「敵」として攻撃する。新しいエンティティを追加する際は `>` や `<` のように明示的に素通り処理を追加すること
- 攻撃されてはいけない NPC（クエストの案内役など）は `Entity.isNonHostile` を true にする（Teiresias、降参した Circe、Elpenor）。攻撃はできるが自分からは戦わない相手は `Entity.isPeaceful`（怒る前のほかのキュクロプス。Companion が攻撃しない）。`tryMove()` の攻撃分岐、Companion の敵選び・魔法を撃つかどうかの判断、魔法が当たったときのダメージ（無効）がこれを見る。`e is Teiresias` のような個別の型判定は増やさないこと
- `Companion` が `tryMove()` で Hobbit のいるマスに踏み込もうとした場合、攻撃せず通行不可とする処理を `tryMove()` 内に追加済み（`isCompanion && e is Hobbit`）。Ice Jerry と、自分からは戦わない相手（`isPeaceful`＝怒る前のほかのキュクロプス）も同じ（Hero について歩く道の上にいると、ぶつかって攻撃になり怒らせていた）
- 視界は `Logic.addVision()` にまとめられており、`newvision()` から **Heroのみ** 呼ぶ。Companion の視界は合成しない。`isEntitySeeable()` でも Hero の視界のみ判定し、Companion 自身は `isInactive` でなければ常時 `true` を返す
- 描画時に同一マスに複数エンティティが重なった場合、`Form1.entityPriority()` で優先度を判定し最上位のものだけ表示する（Hero > Companion > 生きている敵 > 死体 > アイテム）
- 射線確保移動（Companion AI）で `manualmove()` が失敗した場合（Hobbit等に阻まれた場合）は `return` せず次の行動に進む。移動成功判定は座標変化で確認する
- `@` と `h` が Dwarf を攻撃しないチェックは `Entity.tryMove()` 内（`e is Dwarf`）で行う。Companion の AI では魔法・近接・逃走の各ループに `if (e is Dwarf) continue;` を追加している
- `MazeAlgo.breakWall()` / `MazeDist.breakWall()` は壁フラグ（`isWall`）のみ変更し、`isVisible` は変更しない。視界への反映は通常の `newvision()` に委ねる
- Dwarf の壁掘りカウント（`digCounts`）は壁座標をキーとする `Dictionary<string, int>`。シリアライズ可能
- `Entity.suppressConsole`（`[NonSerialized] internal bool`）: パーティ外かつ非可視エンティティがアイテムを拾う際に `tryMove()` 内でセットし、各 `pickup()` でメッセージを抑制する。pickup 後に `false` にリセットする
- `MazeDist.initmaze()` の末尾で、四方が壁（または盤外）に囲まれた孤立床マスを壁に変換する（1パスのみ・連鎖しない）
- `Altar` は `tryMove()` で `_` を明示的に素通り処理（階段と同様）。`entityPriority()` でもアイテムと同扱い（優先度0）にして、生物より下に描画される
- **`frozen` のデクリメント責任**: `Entity.move()` がテンプレートメソッドとして一元管理する（`if (!isLive()) return; if (frozen > 0) { frozen--; return; } doMove(...)`）。個々のエンティティ（Companion・敵）は `move()` を直接オーバーライドせず、`doMove()` だけを実装すればよい。例外は `Hero` で、`frozen` は `Logic.tick()` の `while (hero.frozen-- > 0)` が管理するため `move()` 自体を空実装でオーバーライドしている。新規エンティティ追加時は `move()` ではなく `doMove()` を実装すること（`move()` を誤って直接オーバーライドするとこの一元管理から外れ、永久凍結バグを再発させる）
- **Hero が動けない間のワールドのターン**: `Logic.tick()` は Hero が凍結・魅了で動けない間、解けるまでワールドのターンを繰り返すが、1回の呼び出しで進めるのは最大 `MaxWorldTurnsPerTick`（50）ターンまで（超えたらいったん画面に戻り、次の操作で続きを進める）。凍結を**加算**する処理があると、解けるより速く凍結が増えてループが終わらずゲームが固まる（Ice Jerry の `frozen += 4〜7` で実際に起きた）。凍結させる処理を足すときは、すでに凍っている相手には効かないようにすること（Ice Jerry は `frozen > 0` の相手を選ばない）
- **`charmed`（魅了）**: `Entity.charmed`（残りターン数）と `Entity.charmSource`（魅了元）。`Entity.move()` テンプレートが `frozen` の次にチェックし、`charmed > 0` の間は `doMove()` を呼ばず `charmSource` へ向かって強制的に1マス移動する（`maze.walk()` で経路を求め `manualmove()` を呼ぶ）。Hero は `move()` をバイパスするため、`Logic.tick()` の `applyHeroCharm()` が同じロジックを担当し、`while (hero.frozen-- > 0 || applyHeroCharm())` で、Heroが魅了により行動不能な間もワールドの1ターン分の処理（`tick()` 本体）を魅了が解けるまで繰り返す。プレイヤー操作側も `ctrlUp/Down/Left/Right` で `hero.charmed <= 0` のときのみ `manualmove()` を呼ぶようガードしている（魅了中は自分で操作できない）。**魅了中は攻撃できない**: `Entity.tryMove()` の攻撃分岐で `this.charmed > 0` なら `return false`（魅了元の隣で立ち止まるだけ。経路上の他の敵も攻撃しない）。このため `Entity.move()` と `applyHeroCharm()` はどちらも「移動してから `charmed--`」の順にしている
- **`polymorphed`（豚化）**: `Entity.polymorphed`（残りターン数）。`frozen`・`charmed` と異なり移動そのものは妨げず、`Entity.move()` テンプレートでデクリメントした後 `doMove()` は通常どおり呼ぶ。攻撃・魔法の封じ込めは各所で個別にガードする方式: 近接攻撃は `Entity.tryMove()` の攻撃分岐で `this.polymorphed > 0` なら `return false`（通れないが攻撃もしない）、Companion の魔法発動・射線確保移動は `Companion.doMove()` 内で `polymorphed <= 0` を条件に追加している。Hero の `polymorphed` は `move()` をバイパスするため `Logic.tick()` の冒頭で毎ターンデクリメントする
- **`RogueLike.csproj` は SDK スタイル**（`<Project Sdk="Microsoft.NET.Sdk">`、`TargetFramework` は `net48`、`UseWindowsForms`）。フォルダーにある `.cs`・`.resx`・`App.config` は自動でビルドに入るので、新しい `.cs` を足しても csproj は書き換えなくてよい（逆に、ビルドに入れたくない `.cs` を Maze フォルダーに置かないこと）。出力先は `bin\Debug`・`bin\Release` のまま（`AppendTargetFrameworkToOutputPath=false`）。バージョンなどは `Properties\AssemblyInfo.cs`（`GenerateAssemblyInfo=false`）。`Form1.resx` は `DependentUpon` で `Form1.cs` に結び付けている（ないとリソース名がクラス名の `Maze.RogueLike.resources` ではなく `Maze.Form1.resources` になり、起動時にアイコンを読めない）。ClickOnce の設定は外した。ビルドは MSBuild に `-restore` を付ける（Visual Studio は自動で行う）
- **`MazeAlgo.setWall()` と `breakWall()` は別物**: `breakWall()` はDwarfの壁掘り専用で、呼ぶと `check5x5ForPit()` が走り、5x5エリアが全クリアになった際に「1階上に穴を開ける」という副作用（`pendingPits`）を発生させる。フロア生成時にマップ形状を意図的に編集したい場合（例: 6階の海峡=`Logic.carveStrait6()`で中央に壁の帯を作りゲートを開ける処理）はこの副作用のない `setWall(x, y, isWall)` を使うこと。生成時の地形編集に `breakWall()` を誤用すると、無関係なフロアに意図しない穴が発生する
- **`clist`/`elist` によるフロア別配置数の指定**: `Logic.initEnemyAndThings()` の `clist` はA-Z・a-zの全52文字＋記号6種（58文字）を定義済みで、`elist` は各フロアにつき58桁の数字列（`clist` と同じ位置の文字に対応する出現数）。新しい敵を任意のフロアに配置可能にしたい場合は、`clist` 内の未使用文字（`initEnemyAndThings()` 内で `clist.IndexOf()` により実際に参照されている文字と重複しないもの）を選び、`elist` の該当桁を設定してパースループを追加する。**`clist` の文字は各敵の表示グラフ（`graph`）とは無関係な内部インデックス**であり、大文字・小文字も区別されるので、表示グラフと同じ文字を使いたい場合は大文字・小文字どちらかが既存の敵と衝突していないか確認すること（例: Dwarf の表示グラフは小文字 `d` で、大文字 `D` は既に Dragon が使用しているが、小文字 `d` は空いていたためそのまま `clist` 側の索引にも使っている）
