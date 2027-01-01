# roguelike

C# Windows Forms製のローグライクゲーム「黒絵の迷宮」（題名はウィンドウとブラウザのページに出る。フォルダー・アセンブリの名前は `roguelike`・`Maze` のまま。アセンブリ名を変えると Windows 版のセーブが読めなくなる）。ブラウザ版を公開するので、**ほかの作品から来た固有名（トールキンの Hobbit など）は使わない**。名前はギリシャ神話か、一般的な言葉から選ぶ。

## プロジェクト構造

```
roguelike/
├── roguelike.sln
├── .github/workflows/      # ブラウザ版の公開（手で開始したときだけ動く）
├── Web/                    # ブラウザ版（Blazor WebAssembly）。Maze の .cs を共用する。.claude/rules/web.md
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
    ├── [敵].cs             # Acid, Bat, Dragon, Dwarf, Satyr, Ice, Kobold, Orc
    ├── Spider.cs           # 大蜘蛛（graph='s'）。1階に2体。巣から離れず、2マス先まで糸を投げる
    ├── DwarfSmith.cs       # Dwarf の鍛冶屋（graph='d'、金色）。2階。金貨で錆を落とし、武器・鎧を鍛える
    ├── CaptiveSatyr.cs     # Orc に捕らわれた Satyr（Satyr を継承）。3階。助けて > まで連れて行くとお礼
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
    ├── CalypsoIsle.cs      # 8階カリュプソーの島: Calypso（graph='&'）・木材と帆布（graph='('）・アンブロシア・クエスト・嵐（Logic の partial）
    ├── Phaeacia.cs         # 9階パイエーケス人の国: Phaeacian（graph='@' 紫）・贈り物と市の Offer・番犬 GuardDog（graph='W'）・竪琴 Lyre（graph='('）・円盤投げ（Logic の partial）
    ├── Ithaca.cs           # 10階イタケー（結末）: Ithacan・求婚者 Suitor（graph='@' 橙）・弓 Bow・仲間 Ally・壁の武具・斧の列・寝台（Logic の partial）
    ├── IthacaDesigns.cs    # 戦闘ビュー用の、10階の人物と物の絵
    ├── [アイテム].cs       # Gold, Weapon, Armor, Potion, Scroll, Stair, StairUp, Item
    ├── StairUp.cs          # 上り階段エンティティ（graph='<'）
    ├── MagicArmor.cs       # 特別な鎧: 透明のクローク（Cloak。2階）と氷のクリスタルのチェインメール（CrystalMail。3階）
    ├── Rng.cs              # 乱数の配り役。種を指定しない乱数は必ず Rng.Create() で作る
    ├── Gem.cs              # 宝石エンティティ（graph='*'）本物・偽物共通クラス
    ├── Altar.cs            # 祭壇エンティティ（graph='_'）4階に4つ配置
    ├── CombatLog.cs        # 戦闘ビューに出す場面の記録（CombatEvent・CombatLog）。ブラウザ版と共用
    ├── Lang.cs             # 言語の切り替え。画面に出す文はここを通す（Lang.WriteLine・F・T）
    ├── LangEn.cs           # 英語の訳の表（日本語の文 → 英語）
    ├── MapCells.cs         # 地図のマスに何を何色で描くか。ブラウザ版と共用
    ├── BattleView.cs       # 戦闘ビュー（画面左）: タイムライン・エフェクト・背景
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
- `MagicEffect` クラス（Logic.cs 内）が魔法エフェクトの一時描画データを保持

## 詳しい仕様の置き場所（.claude/rules/）

分野ごとの詳しい仕様は `.claude/rules/` にある。先頭の `paths` に書いた `.cs` を読むと自動で読み込まれる。
**`Logic.cs`・`Entity.cs` にはすべての分野の処理が入っているので、そこだけを直すときも、関係するファイルを先に読むこと。** 仕様を足す・変えるときは、この表のファイルのほうを直す（ここには全体に関わることだけを書く）。新しい `.cs` を足したら、合うファイルの `paths` にも足す。

| ファイル | 内容 |
|---|---|
| `.claude/rules/ui.md` | 地図の描き方・フォント・ウィンドウの配置、キー操作、持ち物の一覧、デバッグ用のワープ |
| `.claude/rules/companion.md` | Companion の AI の優先順位、魔法、アイテムの扱い、Hero の近くへの再配置 |
| `.claude/rules/floors-1-4.md` | Ice Jelly と凍傷、Dragon の炎、Acid・錆、鍛冶屋、大蜘蛛、Dwarf の壁掘りと穴、Satyr、Kerkis のクエスト |
| `.claude/rules/gear-and-packs.md` | 透明のクローク・氷の鎧、Scroll、敵の群れ・装備・受け渡し |
| `.claude/rules/gems.md` | 宝石の力、4階の祭壇のクエスト（下り階段が現れる条件） |
| `.claude/rules/floors-5-7.md` | ポリュペモス・海峡・キルケーと冥府の敵、クエスト、大波、ゴルゴンの首 |
| `.claude/rules/floor-8.md` | カリュプソーの島: 海と浜、筏のクエスト、年月、嵐の大波、7階の下り階段 |
| `.claude/rules/floor-9.md` | パイエーケス人の国: 町の地図、宴と歌、3つの贈り物（番犬・竪琴）、市、円盤投げ、強さを測った数字 |
| `.claude/rules/floor-10.md` | イタケー: 船旅、変装と準備、弓の競技、求婚者との戦い、再会と結末の窓、強さを測った数字 |
| `.claude/rules/battle-view.md` | 戦闘ビューの場面と演出、壺絵、効果音（敵・武器・アイテムを足したときに直す所） |
| `.claude/rules/lang.md` | 言語の切り替え（日本語・英語）: 文の書き方、訳し漏れの探し方、言語の足し方 |
| `.claude/rules/web.md` | ブラウザ版の作り、起動のしかた、進み具合 |
| `.claude/rules/save-load.md` | セーブの形、古いセーブの読み込み |

## ゲーム仕様

### マップ・視界
- マップサイズ: 20×20
- 視界: 半径4マス（壁による遮蔽判定あり）。**Heroの視界のみを表示**。Companion自身は常時表示されるが視界は合成しない
- フロア数: 10階層（1〜4階は既存コンテンツ、5〜10階はオデュッセイア由来のクエスト・敵を追加。最終フロアは10階＝`Logic.LastFloor`。9階から船で行き、戻れない）
- 下り階段（`>`）で次の階へ。上り階段（`<`）で前の階に戻れる
- `<` は各フロアの Hero 入口位置に固定配置される（1階には存在しない）
- `<` で戻ると Hero は元の `>` の位置に、Companion は Hero 近くに再配置される
- **階に着いたときの会話**: 会話は `tick()` の中で始まるが、階を移ってもターンは進まない。階段・穴・船・ワープで着いたときは `Logic.arriveOnFloor()` が、ターンを進めずに、その階の知らせと隣にいる者の会話だけを始める。自分の `doMove()` で話す者を足したら `Entity.greetArrival()` も、`Logic` のクエストの処理で話す者を足したら `arriveOnFloor()` も直すこと
- フロア状態（maze・entitylist・`>` 座標）は `FloorState` として `savedFloors: Dictionary<int, FloorState>` に保存される

### 迷路品質チェック
- `init()` / `generateNewFloor()` は条件を満たすまで迷路を再生成する（`do...while` ループ）
- 条件: Hero から BFS(幅優先サーチ) で到達可能なマスが **80マス以上**、かつ **到達可能な武器が1個以上**
- 1階では到達可能な武器として **Kerkis** が存在することを必須とする
- 下り階段を置けなかった地図（`stairMissing`）は作り直す。階段・鍛冶屋・特別な鎧の置き直しは200回までにしている（Hero が小さな囲いの中にいる地図では行ける空きマスがなく、永遠に置き直して止まっていた）
- 1階は、大蜘蛛の巣の危ない範囲（`Spider.DangerCells()`）を通らずにスタート地点から `>` と Kerkis へ歩いて行けること、スタート地点が危ない範囲に入っていないこと（`nestsLeaveWayOpen()`）

### 戦闘
- ダメージ = `攻撃者のstrength - 防御者のtoughness + ランダム(-1〜+1)`（0以下なら無効）
- 武器装備で strength 加算、鎧装備で toughness 加算
- HP0で死亡 → グラフィックが `%`（死体）に変わる
- 死体の所持品（まとめて持っていた物は全部の個数）と gold が床に落ちる。`tick()` では、倒れたターンのうちに食べられた死体の分も出すため、` ` になった物を片づける前に行う（後にすると持ち物の約12%が死体ごと消えていた）（落としたら `gold` を 0 にする。0 にしないと死体から毎ターン同じ金貨が出る）

### 成長
- 経験値5点でHPmax増加（+1〜3）・**MPmax増加（+1〜3）**、経験値リセット
- **自然回復**: 毎ターン、生きている者は（動いても立ち止まっていても）20% で HP+1（`Entity.naturalRegen()`。Hero は `Logic.tick()`、ほかの者は `Entity.move()` から呼ぶ）。凍っている・石になっている・時間が止まっている間は回復しない。眠っている間（Scroll of Sleep。`Entity.asleep`）は回復する。以前は「1歩動こうとしたとき」（`manualmove()`）だけ回復していたので、Hero のそばで待つ Companion や動かない敵（Scylla・キルケー・Ice Jelly など）は回復しなかった（2026-12-06 に変更）

### フロア状態管理（savedFloors）
- `floorHistory: Stack<FloorState>` を廃止し `savedFloors: Dictionary<int, FloorState>` に変更
- 全フロアの状態を番号をキーに保持するため、「一度戻った階」への再移動でも状態が保持される
- セーブ/ロード: `formatter.Serialize(stream, savedFloors)` で永続化。旧フォーマットのセーブは SerializationException をキャッチして案内メッセージを出す

### アイテム記号
| 記号 | 種類 |
|------|------|
| `@`  | Hero / Companion（紫は9階のパイエーケス人・10階のイタケーの人と仲間。橙は10階の求婚者、黄はその頭の2人） |
| `d`  | Dwarf（金色は2階の鍛冶屋） |
| `s`  | 大蜘蛛（1階） |
| `A`  | Acid Blob（2・3階） |
| `$`  | Gold |
| `)`  | Weapon（灰色は10階の壁の武具と斧の列。拾えない） |
| `[`  | Armor |
| `!`  | Potion |
| `?`  | Scroll |
| `%`  | 食べ物・死体（7階のモーリュの根・5階のロートスの実・8階のアンブロシアも同じ記号） |
| `>`  | 下り階段 |
| `<`  | 上り階段 |
| `*`  | 宝石（Gem）本物・偽物共通。色で種類を推測する |
| `_`  | 祭壇（Altar）4階。空=灰色、嵌め込み済=宝石色／オリーブの木の寝台（10階、茶） |
| `S`  | Siren（5階） |
| `P`  | Polyphemus（5階、赤）／ほかのキュクロプス（5階、橙。ポリュペモスの叫びで来る） |
| `H`  | ライストリューゴーン族（6階、灰緑） |
| `q`  | 太陽神の牛（6階、金色） |
| `C`  | CursedSailor（6階） |
| `Y`  | Scylla（6階） |
| `X`  | Circe（7階） |
| `W`  | 狼（7階。キルケーの館）／金銀の番犬（9階の贈り物。金色・銀色、倒れている間は灰色）／老犬アルゴス（10階、灰色） |
| `L`  | 獅子（7階。キルケーの館） |
| `G`  | Shade（7階、赤）／Elpenor（7階、青白） |
| `"`  | イーノーのヴェール（5階の報酬） |
| `(`  | 筏の材料: 木材（茶）・帆布（灰）（8階）／竪琴（9階） |
| `0`  | 円盤投げの円・記録・落ちた円盤（9階。上を歩ける） |
| `~`  | 海（8〜10階。地形。砂浜は砂色の塗りつぶしで文字なし） |
| `&`  | Teiresias（7階）・Calypso（8階）・Athena（10階）。「唯一の高位存在」向けの記号として今後も共用予定 |
| `M`  | ゴルゴンの首（7階。テイレシアスに会ったあと） |
| (穴) | DarkSlateGray塗りつぶし（文字なし）。6階のカリュブディスもこの仕組みを流用 |

## 既知の設計上の注意点

- **画面に出す文は `Lang` を通す**: メッセージは `Console.WriteLine` ではなく `Lang.WriteLine`、数字の入る文は `Lang.F("金貨{0}枚", n)`。文を足す・直したら `Maze/LangEn.cs` の訳も直し、`python Web/tools/check-lang.py` で漏れがないか確かめる（`.claude/rules/lang.md`）
- ゲームオーバー判定は `Logic` ではなく `Form1.show()` 内で行われている（`Form1.cs` にコメントあり）
- **乱数は `Rng.Create()` で作る**（`Rng.cs`）。`new Random()` は時計から種を作るので、短い間に続けて作ると同じ種になる。`Rng` は1つの乱数から種を配るので、続けて作っても同じ種にならない。種を固定したい所（戦闘ビューの背景・効果音）だけは `new Random(種)` のまま
- `entitylist` を `foreach` 中に変更できないため、死体の持ち物ドロップは `tick()` 内でループ外に分離して処理している
- **同じ物を2回拾わない**: 拾われた物は、そのターンの終わりまで床の一覧に空白の印（`graph == ' '`）で残る。`tryMove()` は空白の物と自分がすでに持っている物は拾わない。死体の持ち物を床へ戻すときも、すでに床の一覧にある物は足さない（拾ったターンに倒されると、倒れたとき印が元に戻って片づけられず、同じ物が床に2つ並び、Hero の持ち物に2回入っていた）。ロードしたときは `Logic.removeDuplicateThings()` が、以前の不具合で重なった持ち物と床の一覧を1つにまとめる
- **生き物を同じマスに重ねて置かない**: 階を作るとき、コンストラクタが選んだ場所のまま生き物を足すなら `entitylist.Add(apart(new Orc(maze)))` のように `Logic.apart()` を通す（以前は、着いた階の1〜4%で敵が Hero と同じマスにいた）
- `tick()` の `foreach` は `entitylist.ToList()` でスナップショットを取っている。Companion の自動装備drop など `move()` 内で `entitylist` を変更する処理があるため
- `Entity` に `isPartyMember`・`isCompanion` フラグあり。敵との `@` 衝突を攻撃にするか入れ替えにするかの判定に使用
- `tryMove()` の `else` 分岐はすべての未知グラフ記号を「敵」として攻撃する。新しいエンティティを追加する際は `>` や `<` のように明示的に素通り処理を追加すること
- 攻撃されてはいけない NPC（クエストの案内役など）は `Entity.isNonHostile` を true にする（Teiresias、降参した Circe、Elpenor）。攻撃はできるが自分からは戦わない相手は `Entity.isPeaceful`（怒る前のほかのキュクロプス。Companion が攻撃しない）。`tryMove()` の攻撃分岐、Companion の敵選び・魔法を撃つかどうかの判断、魔法が当たったときのダメージ（無効）がこれを見る。`e is Teiresias` のような個別の型判定は増やさないこと
- 視界は `Logic.addVision()` にまとめられており、`newvision()` から **Heroのみ** 呼ぶ。Companion の視界は合成しない。`isEntitySeeable()` でも Hero の視界のみ判定し、Companion 自身は `isInactive` でなければ常時 `true` を返す
- 描画時に同一マスに複数エンティティが重なった場合、`Form1.entityPriority()` で優先度を判定し最上位のものだけ表示する（Hero > Companion > 生きている敵 > 死体 > アイテム）
- `MazeAlgo.breakWall()` / `MazeDist.breakWall()` は壁フラグ（`isWall`）のみ変更し、`isVisible` は変更しない。視界への反映は通常の `newvision()` に委ねる
- `Entity.suppressConsole`（`[NonSerialized] internal bool`）: パーティ外かつ非可視エンティティがアイテムを拾う際に `tryMove()` 内でセットし、各 `pickup()` でメッセージを抑制する。pickup 後に `false` にリセットする
- `MazeDist.initmaze()` の末尾で、四方が壁（または盤外）に囲まれた孤立床マスを壁に変換する（1パスのみ・連鎖しない）
- **`frozen` のデクリメント責任**: `Entity.move()` がテンプレートメソッドとして一元管理する（`if (!isLive()) return; if (frozen > 0) { frozen--; return; } doMove(...)`）。個々のエンティティ（Companion・敵）は `move()` を直接オーバーライドせず、`doMove()` だけを実装すればよい。例外は `Hero` で、`frozen` は `Logic.tick()` の `while (hero.frozen-- > 0)` が管理するため `move()` 自体を空実装でオーバーライドしている。新規エンティティ追加時は `move()` ではなく `doMove()` を実装すること（`move()` を誤って直接オーバーライドするとこの一元管理から外れ、永久凍結バグを再発させる）
- **Hero が動けない間のワールドのターン**: `Logic.tick()` は Hero が凍結・魅了で動けない間、解けるまでワールドのターンを繰り返すが、1回の呼び出しで進めるのは最大 `MaxWorldTurnsPerTick`（50）ターンまで（超えたらいったん画面に戻り、次の操作で続きを進める）。凍結を**加算**する処理があると、解けるより速く凍結が増えてループが終わらずゲームが固まる（Ice Jelly の `frozen += 4〜7` で実際に起きた）。凍結させる処理を足すときは、すでに凍っている相手には効かないようにすること（Ice Jelly は `frozen > 0` の相手を選ばない）
- **`charmed`（魅了）**: `Entity.charmed`（残りターン数）と `Entity.charmSource`（魅了元）。`Entity.move()` テンプレートが `frozen` の次にチェックし、`charmed > 0` の間は `doMove()` を呼ばず `charmSource` へ向かって強制的に1マス移動する（`maze.walk()` で経路を求め `manualmove()` を呼ぶ）。Hero は `move()` をバイパスするため、`Logic.tick()` の `applyHeroCharm()` が同じロジックを担当し、`while (hero.frozen-- > 0 || applyHeroCharm())` で、Heroが魅了により行動不能な間もワールドの1ターン分の処理（`tick()` 本体）を魅了が解けるまで繰り返す。プレイヤー操作側も `ctrlUp/Down/Left/Right` で `hero.charmed <= 0` のときのみ `manualmove()` を呼ぶようガードしている（魅了中は自分で操作できない）。**魅了中は攻撃できない**: `Entity.tryMove()` の攻撃分岐で `this.charmed > 0` なら `return false`（魅了元の隣で立ち止まるだけ。経路上の他の敵も攻撃しない）。このため `Entity.move()` と `applyHeroCharm()` はどちらも「移動してから `charmed--`」の順にしている
- **`polymorphed`（豚化）**: `Entity.polymorphed`（残りターン数）。`frozen`・`charmed` と異なり移動そのものは妨げず、`Entity.move()` テンプレートでデクリメントした後 `doMove()` は通常どおり呼ぶ。攻撃・魔法の封じ込めは各所で個別にガードする方式: 近接攻撃は `Entity.tryMove()` の攻撃分岐で `this.polymorphed > 0` なら `return false`（通れないが攻撃もしない）、Companion の魔法発動・射線確保移動は `Companion.doMove()` 内で `polymorphed <= 0` を条件に追加している。Hero の `polymorphed` は `move()` をバイパスするため `Logic.tick()` の冒頭で毎ターンデクリメントする
- **`RogueLike.csproj` は SDK スタイル**（`<Project Sdk="Microsoft.NET.Sdk">`、`TargetFramework` は `net48`、`UseWindowsForms`）。フォルダーにある `.cs`・`.resx`・`App.config` は自動でビルドに入るので、新しい `.cs` を足しても csproj は書き換えなくてよい（逆に、ビルドに入れたくない `.cs` を Maze フォルダーに置かないこと）。出力先は `bin\Debug`・`bin\Release` のまま（`AppendTargetFrameworkToOutputPath=false`）。バージョンなどは `Properties\AssemblyInfo.cs`（`GenerateAssemblyInfo=false`）。`Form1.resx` は `DependentUpon` で `Form1.cs` に結び付けている（ないとリソース名がクラス名の `Maze.RogueLike.resources` ではなく `Maze.Form1.resources` になり、起動時にアイコンを読めない）。ClickOnce の設定は外した。ビルドは MSBuild に `-restore` を付ける（Visual Studio は自動で行う）
- **`MazeAlgo.isWall()` と `isBlocked()` は別物**: `isBlocked()` は「壁か、まだ入れない海（8階）」。歩く・置く・道を探す処理は `isBlocked()`、視線・魔法・壁掘りは `isWall()` を使う
- **`MazeAlgo.setWall()` と `breakWall()` は別物**: `breakWall()` はDwarfの壁掘り専用で、呼ぶと `check5x5ForPit()` が走り、5x5エリアが全クリアになった際に「1階上に穴を開ける」という副作用（`pendingPits`）を発生させる。フロア生成時にマップ形状を意図的に編集したい場合（例: 6階の海峡=`Logic.carveStrait6()`で中央に壁の帯を作りゲートを開ける処理）はこの副作用のない `setWall(x, y, isWall)` を使うこと。生成時の地形編集に `breakWall()` を誤用すると、無関係なフロアに意図しない穴が発生する
- **`clist`/`elist` によるフロア別配置数の指定**: `Logic.initEnemyAndThings()` の `clist` はA-Z・a-zの全52文字＋記号6種（58文字）を定義済みで、`elist` は各フロアにつき58桁の数字列（`clist` と同じ位置の文字に対応する出現数）。新しい敵を任意のフロアに配置可能にしたい場合は、`clist` 内の未使用文字（`initEnemyAndThings()` 内で `clist.IndexOf()` により実際に参照されている文字と重複しないもの）を選び、`elist` の該当桁を設定してパースループを追加する。**`clist` の文字は各敵の表示グラフ（`graph`）とは無関係な内部インデックス**であり、大文字・小文字も区別されるので、表示グラフと同じ文字を使いたい場合は大文字・小文字どちらかが既存の敵と衝突していないか確認すること（例: Dwarf の表示グラフは小文字 `d` で、大文字 `D` は既に Dragon が使用しているが、小文字 `d` は空いていたためそのまま `clist` 側の索引にも使っている）
