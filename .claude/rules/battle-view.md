---
paths:
  - "Maze/BattleView.cs"
  - "Maze/StickFigure.cs"
  - "Maze/EnemyDesigns.cs"
  - "Maze/ItemDesigns.cs"
  - "Maze/Vase*.cs"
  - "Maze/SoundFx.cs"
---

# 戦闘ビュー・壺絵・効果音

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
  - `Dig`（Dwarf の壁掘り）: `Dwarf` の「がんがんがん」（つるはし・破片・文字・音を3回ずつ、`BlowMs` の間隔でそろえる）・壁を砕く・金貨が出る（パーティが近いときのみ）
  - `Talk`・`Give`（Satyr の昔話・Silenos の依頼と宝石の話、Kerkis を渡す、乗組員・Shade のつぶやき、キルケーの降参）: `Satyr`・`CursedSailor`・`Shade`・`Circe`。手を振る動きは Satyr だけ。**同じ2人の `Talk`・`Give` が1ターンに続いたら、1つの段にまとめて順番に見せる**（`AppendChat()`。別々の段にすると同じ2人が上下に並ぶ）。立つ側は、話すときも渡すときもパーティーが左（`NewSoloLane()`）
  - `Raft`（8階で木材・帆布を浜に置く、筏ができる。`CombatLog.AddRaft()`）。大波で岩にぶつかった場面は `Wave` の `hurt`
  - `Embed`・`GemsComplete`（祭壇への嵌め込み、4つ揃った）: `Logic.tryEmbedGem()`・`Companion.doMove()`・`Logic.updateGemQuest()`
- **待機画面**: パーティ、向かい側に「一番近い生き物」か「一番近い見えている穴（6階はカリュブディス）」、Hero が階段の上か隣なら背景に階段、手前の地面に見えている拾えるもの・祭壇を近い順に最大4個（名前付き）
- **8階の海の上**は島と別の背景にする: `BattleView.SceneFloor` が `SeaScene`（80）・`StormScene`（81）を返す。海の場面ではパーティを1つの筏（`DrawRaft()`）に座らせ（`Anim.sit`・`OnRaft()`。脚だけの姿勢なので腕の動きと一緒に使える）、名前と HP は丸太の下に書く。大波の場面には乗っている全員を出す（`CombatEvent.crew`）
- **9階**: 王の宮殿の中は `PalaceScene`（90）の背景。`Feast`（宴。食卓は `DrawTable()`）・`Discus`（円盤投げ。`far` が負なら体を回す、`Motion.turn`）の場面がある。`>` の絵は `ShipFig`（壺絵と棒人間で同じ描き方）。竪琴に聞き入っている敵は頭の上に音符（`Anim.listen`、`DrawNotes()`）。番犬の大きさは `DogFig` の `size`（0.8。狼は 0.95。Hero を170cmとすると大型犬くらい。ユーザーが選んだ）。番犬は待機画面で Hero の前に立つ（相手がいるときは近いほうの1頭だけ）。番犬がいる間は、手前の物を右の端に2つだけ並べる
- **10階**: 大広間は `HallScene`（100）、寝室は `BedScene`（101）、船旅は `VoyageScene`（82。夜の海。波は静かな海と同じだが、筏は描かない＝`voyaging`）。
  - 大きな場面 `Voyage`・`AxeShot`・`Reunion` は、その場面だけを見せ、同じターンのほかの出来事は終わってから続ける（`later`・`laterAt`）。船旅では、階名も場面のあとに出す
  - `Arrow`（弓。当たれば刺さって残り、はね返されると落ちる）・`Stool`（足台。台詞も一緒に出す）は戦闘の場面
  - `Anim.cower`（おびえてしゃがむ。`frozenBy` が `Ithacan`）、`Anim.rags`（変装のぼろの外套。武器はかくすが、弓だけは持つ）
  - 求婚者が話したのと同じターンに戦ったときは、話す場面を省く（同じ2人が2段に出ないように）
  - 待機画面では、寝台は寝室の中でだけ奥に描き、壁の武具・斧の列は2マス以内の1つだけを手前に出す
- **階名タイトル**: 表示中の階が変わったら（階段・落下・ロード）画面中央に階名を約1.6秒出す（ロジック側の変更は不要）
- **物の絵**（`ItemDesigns.Create()`）: 見た目で区別できる情報は絵でも区別する。Potion は未識別名の色（`Potion.appearance`）で液体を塗り、Scroll は羊皮紙にラベル（`Scroll.label`）を書く。宝石は `DisplayColor` と大小、武器・防具は錆びを赤茶色、Kerkis は青白い縁取り、死体はその生き物の倒れた姿、モーリュの根は本来の姿（黒い根に乳白色の花）。**新しいアイテムを追加したら `ItemDesigns.Create()` にも絵を足すこと**（未登録は戦闘ビューに出ない）
- 武器の絵は `WeaponArt.Draw()` に一本化しており、手に持つ武器と地面の武器で共用する（手に持つ武器の錆びも見える）
- **背景のアニメーション**: 背景は階ごとに1枚の画像にキャッシュしているので、動かしたいものはキャッシュに含めず `BattleView.DrawAnimatedBackground()` で毎フレーム描く。今は6階と8階の海の波のみ。ほかの階の動きもここに足す
- 手前の地面の物の名前は 9pt（左上の階名タイトルと同じ）。`LayoutFrontLabels()` が名前の幅を測り、隣と重ならないよう上下2段に振り分け、必要なら右へずらす
- **番犬の金属の見た目**（ユーザーが選んだ）: 磨いた金と銀の濃淡に、約3.2秒に1度、しっぽから鼻先へ走る光と、背・肩・頭の星形のきらめきを重ねる。光の時刻と場所は `DogFig.GlintX()`・`Twinkles()` にあり、壺絵（`VaseBeasts.MetalDog()`）と棒人間（`Polish()`・`Gleam()`・`LegShine()`）で共通。金と銀は時をずらす。倒れている・凍っている間は光らず、跳びかかる間は星だけ消す
- 四つ足の者（番犬・狼・獅子・太陽神の牛）は、立っている間は足を動かさず、呼吸としっぽだけをゆっくり動かす。足が動くのは跳びかかる間だけ（前に進まないのに足踏みするのはおかしいと言われた）
- キャラの名前は `LayoutNameLabels()` が隣と重ならないよう横にずらす
- **近接攻撃の間合い**（人型の攻撃だけ）: `Humanoid.StrikePoint()` が腕と武器の長さから「武器が当たる所」を求め、`BattleView.LungeDist()` はその位置が相手の体に来るところまで踏み込む。当たったときの光の線も同じ所に出す（`ImpactPoint()`）。自分よりずっと小さい相手と Bat には、`AimY()` の高さに合わせて腕を振る（`Anim.aimY`）。人型でない敵は体の幅から決め、光は相手の体のまん中（大蜘蛛・Dragon・太陽神の牛などは少ししか踏み込まない）。狼・獅子・番犬（`BeastFig`）は `StrikePoint()` を持ち、口（`Bite`。壺絵の獅子は立ち上がるので前足の爪）が届く所まで跳びかかる（高さは `Leap()`）。飛んでいる Bat にはその高さまで跳ぶ

### 戦闘ビューの壺絵（黒像式）
- 戦闘ビューの絵は2種類あり、メニューの「表示」→「壺絵（黒像式）」で切り替える（`VaseArt.Enabled`。はじめは壺絵）。設定はセーブと同じフォルダーの `roguelike_view.txt` に書く。**絵を足す・直すときは両方を直すこと**
- 絵は SkiaSharp（NuGet）で描く。戦闘ビュー全体は GDI+ で（ブラウザ版では `Web/Gdi.cs` が同じ名前で代わりをする。`web.md`）、`Figure.Render()` が `VaseArt.TryRender()` で1体ずつ画像に描いて貼る。演出（`DrawEffect()` など）は GDI+ のまま、`Vz` が true のとき壺絵の色にする
- 色は素焼きの橙（地）・黒・赤・白・黄土だけ。細部は黒の中に地の色で線をきざむ。重なる黒い形は地の色の縁で分ける。女性の肌は白。Companion の頭（`VaseHead.Hood`）は、ヘーラクレースとゲーリュオーンの壺（ミュンヘン 1379）をまねた毛皮の帽子（`FurCap()`）・二重の丸の目（`ManEye()`）・とがった鼻（ユーザーが選んだ）。同じ目を、王アルキノオス・エウリュアロス・ヘルメース・サテュロス・Dwarf・冥府の霊にも使う（女性は細い線の目、目の見えない予言者と歌い手は閉じた目）。COM1 と COM2 は帽子のふちの赤と白で見分ける。見分けに使う色（Potion の液体・宝石・錆び・Scroll のラベル）は残す
- **新しい人型を足したら `Humanoid.Vase`（`VaseLook`）を上書き、人型でない敵・物を足したら `HasVase` を true にして `PaintVase()` を実装すること**（なければ今までの絵で出る）。`VaseBox` からはみ出した所は切れる
- 人物を描く画像（`Figure.vaseCache`）は、場面が変わるときに `BattleView.Play()` が `ReleaseVase()` で片づける。その場で作って描く `Figure` も、描いたら `ReleaseVase()` を呼ぶ（ブラウザ版でメモリが増え続けるため）
- 絵の中の英字は `VaseArt.LetterFace` を使う（ブラウザには Consolas がない）
- 背景（`VaseScenery`）は、黒い人物が埋もれないよう薄い釉の茶色で描く。2〜3段の場面では頭上の飾りを描かない。背景は画像にキャッシュし、6階と8階の海の波だけ `DrawWaves()` が毎フレーム描く（左へ流れ、左へ崩れる。筏が東へ進んで見えるように）。同じ形の巻き波を、海面のゆったりしたうねり（`Swell()`。強さと流れる速さに 1/f ゆらぎ `Pink()`）に乗せる。筏と乗っている人も同じうねりで上下し、少し傾く（`DrawLane()` の `rock`）。嵐の海は波もうねりも大きく、速い。**波の1つ1つを伸び縮みさせたり形を変えたりしない**（生き物のようで気持ちが悪いと言われた）

### 効果音（SoundFx.cs）
- 音源ファイルは使わず、すべてプログラムで波形を合成する（44100Hz・16bit・モノラル。音ごとに1回だけ作ってキャッシュ）。**常に ON**（切り替えメニューはない。ユーザー指定）
- 鳴らす音: 武器ごとの攻撃（振る音＋当たった音）、攻撃の結果（クリティカル・はじかれた・結界・すり抜け）、武器を持たない敵の攻撃（噛みつき・炎・酸・凍結・魅了の歌・豚化・巨人の一撃・Shade）、Companion の魔法、金貨・ポーション・巻物を拾う音
- 2026-12-27 に足した音（ユーザーが見本を聞いて選んだもの。**種の番号 `R(…)` や数値を変えると音が変わる**）: 武器・鉄の鎧（鎖の音）・布や革の物・宝石（鉄琴）を拾う、死体やロートスの実を食べる、ポーションを飲む（「ゴクッ」1回）、良い効果・悪い効果（「ド→シ」）、壁掘り、落とし穴、カリュブディス、階段、大蜘蛛の糸、Satyr・Silenos の笛、クエストのお礼、祭壇、宝石がそろう、テイレシアス、Hero の最大 HP が増えた、Hero が倒れた。クエストや効果の音は竪琴（`Pluck()`・`Lyre()`）でそろえている
- 効かなかった Potion・Scroll の効果の音は鳴らさない。Satyr 以外の台詞は無音。鍛冶屋の仕事は、つるはしの当たる音（`HitPick`）を2回
- **絵のない音**（階段・最大 HP が増えた）は `CombatLog.AddSound()` で記録する（`CombatKind.Sound`。場面は作らない）。Hero が倒れた音は `CollectSounds()` が `hero.hit` を見て鳴らす
- 武器・敵のほか、**拾える物を足したら `BattleView.PickupSound()`** にも足す。`Sfx` は番号から種を作る音があるので、新しい音は必ず後ろに足す（今の最後は10階の `BowSing`・`BowShot`・`Homecoming`）
- `BattleView.Play()` が場面を組み立てたあと `CollectSounds()` で（音, 時刻）を集め、`SoundFx.PlayScene()` が1ターン分を1本に混ぜて（加算＋tanh で音割れ防止）`SoundPlayer` で非同期再生する。時刻はアニメーションに合わせる（振る音＝開始から30%、当たった音＝50%、拾う音＝55%）。新しい場面の音が来たら前の音は止まる。待機画面では鳴らさない
- 攻撃の音は `BattleView.AttackSounds()` で決める: 武器を持つ人型は `Humanoid.WeaponForSound`（武器の種類）ごと、持たない敵は種類ごと。**新しい武器・敵を追加したら `AttackSounds()` と `Sfx` にも音を足すこと**
- `SoundFx.silentForTest` は画面を使わないテスト用プログラムでスピーカーから鳴らさないためのもので、ゲームでは常に false。`SoundFx.muted`（音を消す）はブラウザ版のメニューだけが使う
