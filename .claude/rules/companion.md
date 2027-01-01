---
paths:
  - "Maze/Companion.cs"
  - "Maze/Hero.cs"
---

# パーティと Companion の AI

### パーティ
- Hero（赤）+ Companion 2体（青）の3人パーティ
- Companion は `isPartyMember = true`、`isCompanion = true`
- Hero が Companion のマスへ移動すると位置を入れ替える。Companion は自発的に入れ替えない（8階で木材を運ぶときのもう1人の Companion と、番犬とだけ入れ替わる）
- 9階で番犬（`GuardDog`。`Companion` を継承）をもらうと、パーティーは5人になる。動き方は別（`floor-9.md`）。10階のテーレマコスとエウマイオス（`Ally`）も同じ仕組み（`isHelper`。`floor-10.md`）
- Companion の AI（`Companion.move()`）の優先順位:
  - （8階だけ、下の 0 より先）**筏に乗っている間は動かない**（`onRaft`。`floor-8.md`）→ **木材・帆布を持っていれば浜へ運ぶ**（`routeToBeach()`。Hero から離れていても運ぶ。もう1人の Companion が狭い道をふさいでいたら入れ替わる。入れ替わらないと2人とも動かなくなった。前の1人も木材・帆布を運んでいれば、入れ替わらずに待つ。毎ターン入れ替わり続けて進めなくなった）
  0. **Heroから離れすぎ**（マンハッタン距離 > 8）: 他の行動をキャンセルして即座にHeroへ追従（`MAX_HERO_DISTANCE = 8`）
  1. **クエストアイテム配達**（名前付き武器を所持）: その物を欲しがっている者（`Entity.wantedQuestItem` が engraveName と一致する者。Silenos＝Kerkis、Elpenor＝櫂）がこの階にいればそちらへ移動。隣接したら待機（受け取りは受け取る側の `doMove()`）
  2. **魔法攻撃**（HP > max/3 かつ MP > 0）: 8方向2マスに敵がいて射線上に味方がいなければ魔法を放つ
  3. **射線確保移動**（HP > max/3 かつ MP > 0）: 隣接セルに移動すれば射線が開く場合は移動（**実際に移動できた場合のみ次の行動をスキップ**）
  4. **近接攻撃フォールバック**（HP > max/3）: 隣接敵を装備武器で攻撃
  5. **逃走**（HP ≤ max/3 かつ視界内に敵）: 敵から遠ざかる方向へ移動。Heroから6マス以内に留まる
  6. **アイテム探索**: 視界内・6マス以内・Heroから8マス以内のアイテムに向かう
  7. **Hero追従**: 実際の道のり（`routeToFollow()`）が `FOLLOW_DISTANCE`（2）を超えていれば最短経路で1マス移動。壁を挟むとマンハッタン距離だけでは近く見えて動かなくなるため、経路長で判定する
- **道の選び方**（`Companion.safeRoute()`・`routeToFollow()`）: `maze.walk()` は壁しか見ないので、Companion の移動には使わない（回り道があっても、大蜘蛛の範囲や Dwarf などの手前で止まり続けていた）。大蜘蛛の危ない範囲（`avoidCells`）、通れず攻撃もしない相手（`blocksWay()`。`tryMove()` で Companion が立ち止まる相手と合わせる）、仲間のいるマスをよける。よける道がないとき:
  - Hero についていく: 相手がどくのを待つか、大蜘蛛の範囲の手前で待つ。仲間をよける回り道は6歩（`PARTY_DETOUR`）までで、それより遠ければ待つ
  - 物・祭壇・届け物: あきらめて次の行動（Hero についていくなど）に進む
- **Companion は Satyr を一切攻撃しない**（魔法・近接・素手すべて）。`Entity.tryMove()` 内でも `isCompanion && e is Satyr` の場合は攻撃せず通行不可とする。魔法は経路上の誰にでも当たる（下記「Companion の魔法」）ので、Satyr が射線上にいるときは撃たない
- フロア移動時、CompanionはHeroの近く（距離3以内・歩行距離10ステップ以内）に再配置される
- Companion の配置（`changePosNear`）は `maze.walk()` で到達可能性と歩行距離（`maxWalkDist=10`）を確認してから確定する。到達不能または遠すぎる位置には配置しない
- `changePosNear` は壁に加えて穴のマスも選ばない。Logic から Companion を Hero の近くに置くときは必ず `Logic.placeCompanionNearHero()` を使う。これは「穴も生きている敵のいるマス（6階の Scylla 等）も通らずに Hero のもとへ歩いて行けるか」を `isReachableAvoidingPits(..., avoidCreatures: true)` で確かめて位置を選ぶ（`maze.walk()` は穴も敵も通れるものとして扱うため、海峡の向こう側に置かれてしまう）。道をふさぐ者は `blocksCompanion()`（パーティー以外の生き物と、カリュプソーなど `&` の者）で、そのいるマスと、ほかのパーティーの者のいるマスも選ばない
- 階を作るときは Companion を先に置くので、あとから置いた海峡の壁（6階）や動かない者（カリュプソー・Ice Jelly・鍛冶屋など）に道をふさがれることがある。`rejoinCutOffCompanions()` が、海峡を作った直後と、物や敵を全部置いたあとに、Hero のもとへ行けない Companion と、ほかの者と同じマスに重なった Companion を置き直す

### Companion の魔法
- MP初期値1、レベルアップで +1〜3 増加
- 毎ターン20%でMP自然回復
- 魔法を放つと MP を1消費
- 8方向2マスに飛ぶ。壁で止まる
- **経路上の誰にでも当たる**（Nethack と同じ。`castMagic()` は相手を選ばない）。当てられた相手は攻撃されたとみなす（`beat()`。Ice Jelly・Satyr などが怒る）。ただし戦わない相手（`isNonHostile`＝Teiresias・降参した Circe）は当たっても HP が減らない（「びくともしない」。クエストの案内役を倒してしまわないため）
- **撃つかどうかの判断**（`hasFriendlyFireFrom()`）: 経路上に味方（Hero・Companion）か、敵ではない相手（Satyr・Dwarf・Ice Jelly・Teiresias・降参した Circe・怒る前のキュクロプス）がいれば撃たない
- ランダムダメージ（1〜2）。敵・Heroどちらにも当たる
- 魔法記号: 左右`-` 上下`|` 右上左下`/` 左上右下`\`（シアン色で1秒表示）

### Companion のアイテム挙動
- 地図の文字の色は `Entity.mapColor`（既定は赤。Companion は青）。同じ記号の者を見分けたいときに上書きする（ほかのキュクロプス＝橙、Elpenor＝青白）
- `%`（死体）: 歩いた時に食べる（HP+1）。HP が満タンなら食べずに残す（ロートスの実は満タンでも食べる）
- `$`（ゴールド）: 歩いた時に拾う
- `!`（ポーション）: わからない物は拾ったターンに飲んで確かめる（飲めば名前がわかる）。識別済みで有害なら drop、Gain Strength はすぐ飲む。**回復だとわかっている物（`Potion.isKnownHealing`）は取っておき、HP が半分以下になったら飲む**（`drinkHealing()`。自分の番の初めに確かめるので、逃げる前や筏の上でも飲む）。以前は HP が満タンでも飲んでいた
- `?`（スクロール）: Hero と同じ考え方で使う（`Companion.manageScrolls()`。`autoEquip()` から毎ターン呼ぶ。1ターンに1枚）
  - 未識別なら、視界に敵がいないときに読んで確かめる（効果が出れば識別される。`gear-and-packs.md` の「Scroll」の節）。4階までは、武器と鎧の両方を身につけてから読む（Enchant・Protect だったときに無駄にしないため）
  - Enchant Weapon・Enchant Armor・Protect は貯めておき、`ENCHANT_FLOOR`（5）階から今の武器・鎧に使う。階は `Logic.tick()` が `Companion.currentFloor` に入れる
  - 自分ではもう役に立たない物（`scrollUseless()`: Sleep、Identify＝わからない Potion はすぐ飲むので識別する物がない、錆びない装備への Protect）は床に置いていく（「X は Y を置いていった」）。Hero が拾える
- `)`（武器）・`[`（鎧）: 拾って自動装備。今より弱い or 同レベルなら drop
- **つるはし**（`Weapon.isPickaxe`）: 構えず、壁も掘らない。Hero が持っていなければ拾いに行き、Hero の隣まで運んで足元に置く（`bringPickaxe()`。運んでいる間は2歩手前で止まらず隣まで行く）。仲間が一度置いた物（`Weapon.putDown`。Hero が `d` で落とした物も）は拾わない
- **名前付き武器（`engraveName` あり）**: 装備・dropせずクエストアイテムとして保持
- 有害判定: Poison/LoseStrength/Amnesia Potion、Scroll of Sleep
- **拾っても捨てるだけの物は探しに行かない**（`Companion.wouldDiscard()`）: 今の装備以下の武器・鎧（名前付きのクエストアイテムは除く）、識別済みで有害な Potion、`scrollUseless()` の Scroll。探しに行くと「拾う→すぐ捨てる→Hero について1歩離れる→また拾いに戻る」を繰り返してそばから離れなくなるため

### 実装の注意点
- `Companion` の `pendingMagicEffects`・`magicRnd` は `[NonSerialized]`。デシリアライズ後は `ensureTransients()` で再初期化される
- `Companion` が `tryMove()` で Satyr のいるマスに踏み込もうとした場合、攻撃せず通行不可とする処理を `tryMove()` 内に追加済み（`isCompanion && e is Satyr`）。Ice Jelly と、自分からは戦わない相手（`isPeaceful`＝怒る前のほかのキュクロプス）も同じ（Hero について歩く道の上にいると、ぶつかって攻撃になり怒らせていた）
- 射線確保移動（Companion AI）で `manualmove()` が失敗した場合（Satyr等に阻まれた場合）は `return` せず次の行動に進む。移動成功判定は座標変化で確認する
