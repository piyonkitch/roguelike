/*
Copyright(c) 2015, 2026, piyonkitch<kazuo.horikawa.ko@gmail.com>
All rights reserved.

Redistribution and use in source and binary forms, with or without
modification, are permitted provided that the following conditions are met:

* Redistributions of source code must retain the above copyright notice, this
 list of conditions and the following disclaimer.

* Redistributions in binary form must reproduce the above copyright notice,
 this list of conditions and the following disclaimer in the documentation
  and/or other materials provided with the distribution.

* Neither the name of roguelike nor the names of its
 contributors may be used to endorse or promote products derived from
  this software without specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS"
AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE
DISCLAIMED.IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE
FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL
DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR
SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER
CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY,
OR TORT(INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
*/
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace Maze
{
    [Serializable]
    class Companion : Entity
    {
        // この距離以上離れたらヒーローを追いかける（マンハッタン距離）
        private const int FOLLOW_DISTANCE = 2;
        // この距離を超えたら他の行動をキャンセルして即座に追従する
        private const int MAX_HERO_DISTANCE = 8;

        public int mp { get; set; }
        public int mpmax { get; set; }

        // 別フロアに落下中：true の間はAI・表示・戦闘すべて停止
        public bool isInactive { get; set; } = false;
        public const int TemptDistance = 4;   // Hero がこれより遠いと、弱った Companion は太陽神の牛の誘惑に負ける
        // ロートスの実を食べて座り込んでいる残りターン数（5階）。Hero が隣に来ると連れ戻せる
        [OptionalField] public int lotusDazed;
        // 座り込んだまま置いていかれた階（0 なら置いていかれていない）。Hero がその階に戻ると合流する（Logic.leaveDazedCompanions()）
        [OptionalField] public int leftOnFloor;
        // 8階の筏に乗っている間 true（Hero と同じマスにいて、自分では動かない）。後から足した項目
        [OptionalField] public bool onRaft;

        // 魔法を使わず、物も拾わない仲間（番犬・テーレマコスとエウマイオス）。動き方は chaseOrFollow()。
        // 倒れても死体にならず、その場で止まる（isDown）
        internal virtual bool isHelper { get { return false; } }
        internal virtual bool isDown { get { return false; } }

        // 魔法エフェクト（非シリアライズ：描画用一時データ）
        [NonSerialized]
        public List<MagicEffect> pendingMagicEffects;

        [NonSerialized]
        private Random magicRnd;

        // 宝石ごとに「失敗した祭壇座標」を記憶する。Amnesia で消去される。
        [NonSerialized]
        private Dictionary<Gem, HashSet<string>> failedAltars;

        private struct MagicDir
        {
            public int dx, dy;
            public char sym;
            public MagicDir(int dx, int dy, char sym) { this.dx = dx; this.dy = dy; this.sym = sym; }
        }

        // 8方向: 左右は-, 上下は|, 右上/左下は/, 左上/右下は\
        private static readonly MagicDir[] MAGIC_DIRS = {
            new MagicDir( 1,  0, '-'),  // 右
            new MagicDir(-1,  0, '-'),  // 左
            new MagicDir( 0,  1, '|'),  // 下
            new MagicDir( 0, -1, '|'),  // 上
            new MagicDir( 1, -1, '/'),  // 右上
            new MagicDir(-1,  1, '/'),  // 左下
            new MagicDir( 1,  1, '\\'), // 右下
            new MagicDir(-1, -1, '\\'), // 左上
        };

        public Companion(MazeAlgo maze) : base(maze)
        {
            graph = graphOrig = '@';
            name = "Companion";
            isCompanion = true;
            isPartyMember = true;
            hit = hitmax = 5;
            mp = mpmax = 1;
            strength = strengthmax = 2;
            toughness = 0;
            pendingMagicEffects = new List<MagicEffect>();
            magicRnd = new Random(Guid.NewGuid().GetHashCode());
        }

        internal void ensureTransients()
        {
            if (pendingMagicEffects == null) pendingMagicEffects = new List<MagicEffect>();
            if (magicRnd == null) magicRnd = new Random(Guid.NewGuid().GetHashCode());
            if (failedAltars == null) failedAltars = new Dictionary<Gem, HashSet<string>>();
        }

        // Amnesia Potion で祭壇の失敗記憶を消去する
        public void clearFailedAltars()
        {
            ensureTransients();
            failedAltars.Clear();
            Console.WriteLine("{0} は祭壇のことを忘れてしまった！", name);
        }

        // 持っている大きな宝石と、それを運ぶ先の祭壇（最も近い空き祭壇で失敗記憶なし）を返す
        // 対象がなければ altar は null を返す
        private Altar findAltarTarget(List<Entity> entitylist, out Gem gemToDeliver)
        {
            gemToDeliver = null;
            ensureTransients();
            foreach (Item item in itemlist)
            {
                if (!(item.entity is Gem gem)) continue;
                if (!gem.isLarge || gem.ability == Gem.GemAbility.None) continue;

                Altar nearest = null;
                int nearestDist = int.MaxValue;
                foreach (Entity e in entitylist)
                {
                    if (!(e is Altar altar)) continue;
                    if (altar.embeddedGem != null) continue;
                    string key = altar.xpos + "," + altar.ypos;
                    HashSet<string> failed;
                    if (failedAltars.TryGetValue(gem, out failed) && failed.Contains(key)) continue;
                    int dist = Math.Abs(altar.xpos - xpos) + Math.Abs(altar.ypos - ypos);
                    if (dist < nearestDist) { nearestDist = dist; nearest = altar; }
                }
                if (nearest != null) { gemToDeliver = gem; return nearest; }
            }
            return null;
        }

        // 持っている名前付きの武器（クエストアイテム）を欲しがっている者が、この階にいれば返す
        private Entity findQuestReceiver(List<Entity> entitylist)
        {
            foreach (Item i in itemlist)
            {
                if (!(i.entity is Weapon w) || w.engraveName == null) continue;
                foreach (Entity e in entitylist)
                    if (e != this && e.wantedQuestItem == w.engraveName) return e;
            }
            return null;
        }

        protected override void doMove(MazeAlgo maze, List<Entity> entitylist, Entity target)
        {
            if (isInactive) return;   // 別フロアに落下中は行動しない
            ensureTransients();

            // ロートスの実を食べて座り込んでいる: 戦わず、ついても来ない。Hero が隣に来ると連れ戻せる（原作では引きずって船へ連れ戻した）
            if (lotusDazed > 0)
            {
                if (Math.Abs(target.xpos - xpos) + Math.Abs(target.ypos - ypos) <= 1)
                {
                    lotusDazed = 0;
                    Console.WriteLine("{0} は {1} を引きずって連れ戻した", target.name, name);
                }
                else if (--lotusDazed == 0)
                {
                    Console.WriteLine("{0} は我に返った", name);
                }
                return;
            }

            // 取っておいた回復の Potion を、HP が半分以下になったら飲む（筏の上でも、逃げる前でも）
            drinkHealing();

            // 太陽神の牛の誘惑（6階。原作では、オデュッセウスが眠っている間に飢えた仲間が牛を食べた）:
            // HP が 1/3 以下で、Hero が離れている（4マスより遠い）と、隣の牛を狩ってしまう
            if (hit <= hitmax / 3 && Math.Abs(target.xpos - xpos) + Math.Abs(target.ypos - ypos) > TemptDistance)
            {
                HeliosCattle cow = entitylist.OfType<HeliosCattle>().FirstOrDefault(c => c.hit > 0 && Math.Abs(c.xpos - xpos) + Math.Abs(c.ypos - ypos) == 1);
                if (cow != null)
                {
                    if (cow.killer != this) Console.WriteLine("{0} は飢えに耐えかね、太陽神の牛に手をかけた！", name);
                    tempted = true;
                    base.manualmove(cow.xpos > xpos ? "→" : cow.xpos < xpos ? "←" : cow.ypos > ypos ? "↓" : "↑", maze, entitylist);
                    tempted = false;
                    autoEquip(entitylist);
                    return;
                }
            }

            // 大蜘蛛の巣の危ない範囲（巣から2マス以内と、そこから糸が届くマス）には入らない。中にいたら、まず外へ出る。
            // 巣だけを避けても、外側で糸を受けて噛まれるので守れなかった（ボットで約400回: 大蜘蛛に倒された Companion 43→45。範囲まで避けると 2）
            avoidCells = null;
            foreach (Entity e in entitylist)
                if (e is Spider sp && sp.hit > 0)
                {
                    if (avoidCells == null) avoidCells = new HashSet<int>();
                    avoidCells.UnionWith(sp.DangerCells(maze));
                }
            if (avoidCells != null && avoidCells.Contains(xpos * Constant.NGRID + ypos))
            {
                string outDir = stepOutOf(avoidCells, maze, entitylist);
                if (outDir != null) { base.manualmove(outDir, maze, entitylist); autoEquip(entitylist); return; }
            }

            // MP自然回復（20%）
            if (magicRnd.Next(100) < 20 && mp < mpmax) mp++;

            // 筏に乗っている（8階）: 筏を漕ぐのは Hero。Logic.syncRaft() が Hero と同じマスに置く
            if (onRaft) return;

            // 筏の材料を拾ったら、Hero から離れていても浜まで運ぶ（この階に敵はいない）
            string beach = routeToBeach(maze, entitylist, true);
            if (beach == "")
            {
                // 狭い道をもう1人の Companion がふさいでいたら、場所を入れ替わる（2人とも動かなくなっていた）
                beach = routeToBeach(maze, entitylist, false);
                Entity ahead = null;
                if (beach != "")
                {
                    int bx = xpos + (beach[0] == '→' ? 1 : beach[0] == '←' ? -1 : 0), by = ypos + (beach[0] == '↓' ? 1 : beach[0] == '↑' ? -1 : 0);
                    ahead = entitylist.FirstOrDefault(o => o.xpos == bx && o.ypos == by && isOtherParty(o));
                }
                // 前の1体も材料を運んでいれば、自分で先へ進むので待つ（2体が毎ターン入れ替わり続けて、進めないことがあった）
                if (ahead is Companion && ahead.itemlist.Any(i => i.entity is RaftPart)) { autoEquip(entitylist); return; }
                if (ahead is Companion)
                {
                    int ox = xpos, oy = ypos;
                    xpos = ahead.xpos; ypos = ahead.ypos;
                    ahead.xpos = ox; ahead.ypos = oy;
                    autoEquip(entitylist);
                    return;
                }
                if (ahead != null) beach = "";      // Hero がふさいでいる: どくのを待つ（ふだんの行動をする）
            }
            if (beach != "")
            {
                base.manualmove(beach.Substring(0, 1), maze, entitylist);
                autoEquip(entitylist);
                return;
            }

            // Heroから離れすぎている場合は即座に追従
            int heroManhattan = Math.Abs(target.xpos - xpos) + Math.Abs(target.ypos - ypos);
            if (heroManhattan > MAX_HERO_DISTANCE)
            {
                string routeToHero = routeToFollow(maze, entitylist, target);
                if (routeToHero != "") base.manualmove(routeToHero.Substring(0, 1), maze, entitylist);
                autoEquip(entitylist);
                return;
            }

            // クエストアイテム配達: 名前付きの武器を欲しがっている者（Silenos の Kerkis、エルペーノールの櫂）へ届ける
            {
                Entity questGiver = findQuestReceiver(entitylist);
                if (questGiver != null)
                {
                    int distToGiver = Math.Abs(questGiver.xpos - xpos) + Math.Abs(questGiver.ypos - ypos);
                    if (distToGiver > 1)
                    {
                        string routeToGiver = safeRoute(maze, entitylist, questGiver.xpos, questGiver.ypos, true, true);
                        if (routeToGiver != "")
                        {
                            base.manualmove(routeToGiver.Substring(0, 1), maze, entitylist);
                            autoEquip(entitylist);
                            return;
                        }
                    }
                    else
                    {
                        // 隣接: 受け取る側（Satyr・Elpenor）の move() が受け取る。ここでは待機
                        autoEquip(entitylist);
                        return;
                    }
                }
            }

            // 祭壇への宝石配達（大きな原石を持っていて、entitylistに空き祭壇がある場合）
            Gem gemToDeliver;
            Altar altarTarget = findAltarTarget(entitylist, out gemToDeliver);
            if (altarTarget != null)
            {
                if (xpos == altarTarget.xpos && ypos == altarTarget.ypos)
                {
                    // 祭壇の上にいる: 嵌め込みを試みる
                    string altarKey = altarTarget.xpos + "," + altarTarget.ypos;
                    if (altarTarget.season == gemToDeliver.ability && altarTarget.embeddedGem == null)
                    {
                        altarTarget.embeddedGem = gemToDeliver;
                        for (int i = itemlist.Count - 1; i >= 0; i--)
                            if (itemlist[i].entity == gemToDeliver) { itemlist.RemoveAt(i); break; }
                        gemToDeliver.revealByEffect();
                        Console.WriteLine("{0} は {1} を祭壇に嵌め込んだ！", name, gemToDeliver.name);
                        CombatLog.AddEmbed(this, gemToDeliver, altarTarget, true);
                    }
                    else
                    {
                        // 季節が合わない: 失敗記憶に記録
                        if (!failedAltars.ContainsKey(gemToDeliver))
                            failedAltars[gemToDeliver] = new HashSet<string>();
                        failedAltars[gemToDeliver].Add(altarKey);
                        CombatLog.AddEmbed(this, gemToDeliver, altarTarget, false);
                    }
                    autoEquip(entitylist);
                    return;
                }
                else
                {
                    string routeToAltar = safeRoute(maze, entitylist, altarTarget.xpos, altarTarget.ypos, true, true);
                    if (routeToAltar != "")
                    {
                        base.manualmove(routeToAltar.Substring(0, 1), maze, entitylist);
                        autoEquip(entitylist);
                        return;
                    }
                }
            }

            if (hit * 3 > hitmax)
            {
                // 魔法攻撃を試みる（MP > 0 かつ豚化していないときのみ）
                if (mp > 0 && polymorphed <= 0)
                {
                    foreach (Entity e in entitylist)
                    {
                        if (e.isPartyMember) continue;
                        if (!IsCreature(e)) continue;
                        if (e.hit <= 0) continue;
                        if (e is Satyr) continue;  // Satyrは攻撃しない
                        if (e is Dwarf) continue;   // Dwarfは攻撃しない
                        if (e is Ice) continue;     // Ice Jelly は攻撃しない（怒らせると隣の Satyr なども凍らせてしまう）
                        if (e is Spider) continue;  // 大蜘蛛は攻撃しない（巣から出てこないので、近づかなければ戦わずに済む。近づくと糸と噛みつきでやられる）
                        if (e.isNonHostile || e.isPeaceful) continue; // 戦わない相手（Teiresias・降参した Circe・帰っていくキュクロプス）は攻撃しない

                        foreach (MagicDir dir in MAGIC_DIRS)
                        {
                            if (!isEnemyInMagicRangeFrom(e, xpos, ypos, dir.dx, dir.dy, maze)) continue;
                            if (hasFriendlyFireFrom(xpos, ypos, dir.dx, dir.dy, maze, entitylist)) continue;

                            castMagic(dir.dx, dir.dy, dir.sym, maze, entitylist);
                            autoEquip(entitylist);
                            return;
                        }
                    }
                }

                // 魔法のために移動して射線を確保する（MP > 0 かつ豚化していないときのみ）
                if (mp > 0 && polymorphed <= 0)
                foreach (Entity e in entitylist)
                {
                    if (e.isPartyMember) continue;
                    if (!IsCreature(e)) continue;
                    if (e.hit <= 0) continue;
                    if (e is Satyr) continue;  // Satyrは攻撃しない
                    if (e is Dwarf) continue;   // Dwarfは攻撃しない
                    if (e is Ice) continue;     // Ice Jelly は攻撃しない（怒らせると隣の Satyr なども凍らせてしまう）
                    if (e is Spider) continue;  // 大蜘蛛は攻撃しない（巣から出てこないので、近づかなければ戦わずに済む。近づくと糸と噛みつきでやられる）
                    if (e.isNonHostile || e.isPeaceful) continue; // 戦わない相手（Teiresias・降参した Circe・帰っていくキュクロプス）は攻撃しない

                    string[] moves4 = { "←", "→", "↑", "↓" };
                    foreach (string mv in moves4)
                    {
                        int nx = xpos + (mv == "→" ? 1 : mv == "←" ? -1 : 0);
                        int ny = ypos + (mv == "↓" ? 1 : mv == "↑" ? -1 : 0);
                        if (nx < 0 || nx >= Constant.NGRID || ny < 0 || ny >= Constant.NGRID) continue;
                        if (shut(maze, nx, ny)) continue;

                        foreach (MagicDir dir in MAGIC_DIRS)
                        {
                            if (!isEnemyInMagicRangeFrom(e, nx, ny, dir.dx, dir.dy, maze)) continue;
                            if (hasFriendlyFireFrom(nx, ny, dir.dx, dir.dy, maze, entitylist)) continue;

                            // この方向に移動すれば射線が開く（実際に移動できた場合のみ return）
                            int prevX = xpos, prevY = ypos;
                            base.manualmove(mv, maze, entitylist);
                            if (xpos != prevX || ypos != prevY)
                            {
                                autoEquip(entitylist);
                                return;
                            }
                        }
                    }
                }

                // 近接攻撃フォールバック: 装備武器で隣接する敵を攻撃
                foreach (Entity e in entitylist)
                {
                    if (e.isPartyMember) continue;
                    if (!IsCreature(e)) continue;
                    if (e is Satyr) continue;  // Satyrは攻撃しない
                    if (e is Dwarf) continue;   // Dwarfは攻撃しない
                    if (e is Ice) continue;     // Ice Jelly は攻撃しない（怒らせると隣の Satyr なども凍らせてしまう）
                    if (e is Spider) continue;  // 大蜘蛛は攻撃しない（巣から出てこないので、近づかなければ戦わずに済む。近づくと糸と噛みつきでやられる）
                    if (e.isNonHostile || e.isPeaceful) continue; // 戦わない相手（Teiresias・降参した Circe・帰っていくキュクロプス）は攻撃しない
                    bool adjacent = (Math.Abs(e.xpos - xpos) == 1 && e.ypos == ypos) ||
                                    (e.xpos == xpos && Math.Abs(e.ypos - ypos) == 1);
                    if (!adjacent) continue;

                    string dir = "";
                    if      (e.xpos == xpos - 1) dir = "←";
                    else if (e.xpos == xpos + 1) dir = "→";
                    else if (e.ypos == ypos - 1) dir = "↑";
                    else if (e.ypos == ypos + 1) dir = "↓";

                    base.manualmove(dir, maze, entitylist);
                    autoEquip(entitylist);
                    return;
                }
            }
            else
            {
                // HP が低い → 近くの敵から逃走（Hero から離れすぎない）
                Entity nearest = getNearestEnemy(entitylist);
                if (nearest != null)
                {
                    string fleeMove = getBestFleeMove(nearest, target, maze);
                    if (fleeMove != "")
                    {
                        base.manualmove(fleeMove, maze, entitylist);
                        autoEquip(entitylist);
                        return;
                    }
                }
            }

            // 近くにアイテムがあれば拾いに行く（Hero から離れすぎない範囲で）
            Entity nearItem = findNearestItem(entitylist, target, maze);
            if (nearItem != null)
            {
                string itemRoute = safeRoute(maze, entitylist, nearItem.xpos, nearItem.ypos, true, true);
                if (itemRoute != "")
                {
                    base.manualmove(itemRoute.Substring(0, 1), maze, entitylist);
                    autoEquip(entitylist);
                    return;
                }
            }

            // Hero 追従（マンハッタン距離ではなく実際の経路長で判定する。
            // 壁を挟むとマンハッタン距離だけでは近く見えてしまい、動かなくなるバグを防ぐ）
            string route = routeToFollow(maze, entitylist, target);
            // つるはしを運んでいる間は、渡せるよう隣まで行く
            if (route == "" || route.Length <= (hasPickaxe(this) ? 1 : FOLLOW_DISTANCE))
            {
                autoEquip(entitylist);
                return;
            }

            base.manualmove(route.Substring(0, 1), maze, entitylist);
            autoEquip(entitylist);
        }

        // 番犬・テーレマコスたちの動き: wants に合う、見えている一番近い敵へかかっていく（maxRoute 歩まで）。いなければ Hero についていく
        protected void chaseOrFollow(MazeAlgo maze, List<Entity> entitylist, Entity hero, Func<Entity, bool> wants, int maxRoute, int follow)
        {
            Entity foe = null;
            foreach (Entity e in entitylist)
            {
                if (!isFoe(e) || !maze.isVisible(e.xpos, e.ypos) || !wants(e)) continue;
                if (foe == null || Dist(e, this) < Dist(foe, this)) foe = e;
            }
            if (foe != null && polymorphed <= 0)
            {
                string r = safeRoute(maze, entitylist, foe.xpos, foe.ypos, true, true);
                if (r == "") r = safeRoute(maze, entitylist, foe.xpos, foe.ypos, true, false);    // 狭い道に仲間がいる
                if (r != "" && r.Length <= maxRoute) { manualmove(r.Substring(0, 1), maze, entitylist); return; }
            }
            string route = routeToFollow(maze, entitylist, hero);
            if (route.Length > follow) manualmove(route.Substring(0, 1), maze, entitylist);
        }

        // 近くの拾えるアイテムを探す（Heroから離れすぎない範囲）
        private const int MAX_ITEM_SEEK_DIST = 8;   // Heroからこの距離まで離れて良い
        private const int ITEM_SEARCH_RANGE  = 6;   // Companionからこの距離以内のアイテムを探す

        private Entity findNearestItem(List<Entity> entitylist, Entity hero, MazeAlgo maze)
        {
            Entity nearest = null;
            int bestDist = int.MaxValue;
            foreach (Entity e in entitylist)
            {
                // 床に落ちているアイテムのみ対象（宝石'*'も含む）
                if (e.graph != '$' && e.graph != '%' &&
                    e.graph != '!' && e.graph != '?' &&
                    e.graph != ')' && e.graph != '[' &&
                    e.graph != '*' && e.graph != '"' && e.graph != '(') continue;
                if (e.isFixture || e is AxeRow || e is Lyre || e is Bow) continue;    // 贈り物・市の品・壁の武具（床の物ではない）と、Hero だけが持つ竪琴・弓
                // % は HP が満タンなら不要（ただしモーリュの根は食料ではないので対象外）
                if (e.graph == '%' && !(e is MolyRoot) && hit >= hitmax) continue;
                // 拾ってもすぐ捨てるだけの物は探しに行かない（拾う→捨てる→離れる→また拾いに戻る、を繰り返して動けなくなるため）
                if (wouldDiscard(e)) continue;
                // つるはしは Hero に運ぶために拾う。仲間が置いた物と、Hero がもう持っているときは拾いに行かない
                if (e is Weapon p && p.isPickaxe && (p.putDown || hasPickaxe(hero))) continue;
                // 大蜘蛛の巣の宝など、生きている大蜘蛛の近くの物は拾いに行かない（巣に入って糸と噛みつきでやられるため）
                if (entitylist.Any(sp => sp is Spider && sp.hit > 0 && Math.Abs(sp.xpos - e.xpos) + Math.Abs(sp.ypos - e.ypos) <= Spider.NestRange + Spider.WebRange)) continue;
                int distToItem = Math.Abs(e.xpos - xpos) + Math.Abs(e.ypos - ypos);
                if (distToItem == 0) continue;                  // すでに同じマスにいる
                if (distToItem > ITEM_SEARCH_RANGE) continue;  // 遠すぎる
                if (!maze.isVisible(e.xpos, e.ypos)) continue; // 見えていない
                // アイテム地点がHeroから離れすぎるなら除外
                int heroDistAtItem = Math.Abs(e.xpos - hero.xpos) + Math.Abs(e.ypos - hero.ypos);
                if (heroDistAtItem > MAX_ITEM_SEEK_DIST) continue;
                if (distToItem >= bestDist) continue;
                // 安全に行ける道がない物はあきらめる（道の途中で止まり続け、Hero についていかなくなるため）
                if (entitylist.Any(o => o.xpos == e.xpos && o.ypos == e.ypos && (blocksWay(o) || isOtherParty(o)))) continue;
                if (avoidCells != null && avoidCells.Contains(e.xpos * Constant.NGRID + e.ypos) && !avoidCells.Contains(xpos * Constant.NGRID + ypos)) continue;
                if (safeRoute(maze, entitylist, e.xpos, e.ypos, true, true) == "") continue;
                bestDist = distToItem; nearest = e;
            }
            return nearest;
        }

        // 拾っても autoEquip() ですぐ捨てる物か: 今の装備以下の武器・鎧（名前付きのクエストアイテムは除く）、識別済みで有害な物、
        // 自分ではもう役に立たない Scroll
        private bool wouldDiscard(Entity e)
        {
            if (e is Weapon w)
                return w.engraveName == null && !w.isPickaxe && weapon != null && w.sharpness <= ((Weapon)weapon).sharpness;
            if (e is Armor a)
                return armor != null && ArmorValue(a) <= ArmorValue((Armor)armor);
            if (e is Scroll s) return scrollUseless(s);
            if (e is Gem g) return gemPower(this, g.ability) >= g.power && g.ability != Gem.GemAbility.None;  // 効かない宝石は拾いに行かない
            return e.isUsable() && e.isHarmful();
        }

        // who が持っている、その季節の宝石の一番強い力（持っていなければ 0）
        static int gemPower(Entity who, Gem.GemAbility ability)
        {
            int best = 0;
            foreach (Item it in who.itemlist)
                if (it.entity is Gem g && g.ability == ability) best = Math.Max(best, g.power);
            return best;
        }

        // 宝石は季節ごとに一番強い1個しか効かない。効いていない宝石（同じ季節で、ほかに同じ強さ以上の物を持っている）を、
        // 隣にいて、その季節の宝石を持っていない（またはもっと弱い物しか持っていない）仲間のために足元に置く。拾うのは受け取る側。
        // 床に置くので、敵に拾われることもある。偽物（効果なし）は置かない。大きな原石は季節ごとに1個しかないので置く対象にならない
        private void dropSpareGems(List<Entity> entitylist)
        {
            for (int i = itemlist.Count - 1; i >= 0; i--)
            {
                if (!(itemlist[i].entity is Gem g) || g.ability == Gem.GemAbility.None) continue;
                bool spare = false;
                for (int j = 0; j < itemlist.Count; j++)
                    if (j != i && itemlist[j].entity is Gem o && o.ability == g.ability && o.power >= g.power) { spare = true; break; }
                if (!spare) continue;
                Entity needy = null;
                foreach (Entity e in entitylist)
                {
                    if (e == this || !e.isPartyMember || e.hit <= 0) continue;
                    if (e is Companion c && c.isInactive) continue;
                    if (Math.Abs(e.xpos - xpos) + Math.Abs(e.ypos - ypos) != 1) continue;
                    if (gemPower(e, g.ability) < g.power) { needy = e; break; }
                }
                if (needy == null) continue;
                string itemName = itemlist[i].name;
                dropToFloor(g, entitylist);
                itemlist.RemoveAt(i);
                Console.WriteLine("{0} は {1} を {2} のために置いた", name, itemName, needy.name);
                return;     // 1ターンに1個
            }
        }

        static bool hasPickaxe(Entity who)
        {
            return who.itemlist.Any(i => i.entity is Weapon w && w.isPickaxe);
        }

        // 持っているつるはしを、Hero の隣（同じマスも）に来たら足元に置く。壁を掘るのは Hero だけ
        private void bringPickaxe(List<Entity> entitylist)
        {
            if (weapon is Weapon held && held.isPickaxe) weapon = null;      // 前の版のセーブで構えていた
            Hero hero = entitylist.OfType<Hero>().FirstOrDefault(h => h.hit > 0);
            if (hero == null || Math.Abs(hero.xpos - xpos) + Math.Abs(hero.ypos - ypos) > 1) return;
            for (int i = itemlist.Count - 1; i >= 0; i--)
            {
                if (!(itemlist[i].entity is Weapon w) || !w.isPickaxe) continue;
                w.putDown = true;
                dropToFloor(w, entitylist);
                itemlist.RemoveAt(i);
                Console.WriteLine("{0} は {1} を {2} のために置いた", name, w.name, hero.name);
            }
        }

        // 鎧の値打ち: 固さに、特別な鎧の力を足して比べる（固さだけで比べると、クロークや氷の鎧を「弱い鎧」として捨ててしまう）
        static int ArmorValue(Armor a)
        {
            if (a is Cloak) return 100;                     // 透明: 敵に狙われない。Companion を守る一番の力なので、いつもこれを選ぶ
            if (a is CrystalMail) return a.hardness + 2;    // Dragon の炎に強い（Chain Mail より選び、Banded Mail とは同じ）
            return a.hardness;
        }

        // Companion が自分では入れないマスか（壁と海。海へは Hero の漕ぐ筏でしか出ない）
        private static bool shut(MazeAlgo maze, int x, int y) { return maze.isBlocked(x, y) || maze.isSea(x, y); }

        // 筏の材料（8階）を持っていれば、一番近い浜のマスへの道。持っていなければ・行けなければ ""
        // party が true なら仲間のいるマスをよける
        private string routeToBeach(MazeAlgo maze, List<Entity> entitylist, bool party)
        {
            if (maze.isSeaOpen || !itemlist.Any(i => i.entity is RaftPart)) return "";
            string best = "";
            for (int y = 0; y < Constant.NGRID; y++)
                for (int x = 0; x < Constant.NGRID; x++)
                {
                    if (!maze.isBeach(x, y) || entitylist.Any(o => o.xpos == x && o.ypos == y && (blocksWay(o) || isOtherParty(o)))) continue;
                    string r = safeRoute(maze, entitylist, x, y, true, party);
                    if (r != "" && (best == "" || r.Length < best.Length)) best = r;
                }
            return best;
        }

        // 今の階。Logic.tick() が毎ターン入れる（強化の Scroll を読む時期の判断に使う）
        internal static int currentFloor;
        const int ENCHANT_FLOOR = 5;    // 強化・錆止めの Scroll は、この階から（良い武器・鎧が手に入ってから）読む

        // 自分ではもう役に立たない Scroll か（Hero が使えるよう、床に置いていく）
        private bool scrollUseless(Scroll s)
        {
            if (!s.isIdentified()) return false;            // 未識別なら読んで確かめる
            if (s.isHarmful()) return true;                 // Scroll of Sleep
            string n = s.name;
            if (n.Contains("Identify")) return true;        // わからない Potion はすぐ飲んで確かめるので、識別する物がない
            if (n.Contains("Protect Weapon")) return weapon != null && !((Weapon)weapon).needsProtect;
            if (n.Contains("Protect Armor")) return armor != null && !((Armor)armor).needsProtect;
            return false;                                   // Enchant は貯めておく
        }

        // Scroll の使い方（Hero と同じ考え方）:
        //   未識別なら、近くに敵がいないときに読んで確かめる（効果が出れば識別される）。強化・錆止めだったとき無駄にしないよう、
        //   ENCHANT_FLOOR 階より上では、武器と鎧の両方を身につけてから読む
        //   Enchant・Protect は貯めておき、ENCHANT_FLOOR 階から今の武器・鎧に使う
        //   自分ではもう役に立たない物（Sleep・Identify・錆びない装備への Protect）は床に置いていく
        private void manageScrolls(List<Entity> entitylist)
        {
            for (int i = itemlist.Count - 1; i >= 0; i--)
            {
                if (!(itemlist[i].entity is Scroll s)) continue;
                string itemName = itemlist[i].name;
                if (scrollUseless(s))
                {
                    int n = itemlist[i].num;
                    for (int k = 0; k < n; k++) dropToFloor(s, entitylist);
                    itemlist.RemoveAt(i);
                    Console.WriteLine("{0} は {1} を置いていった", name, itemName);
                    continue;
                }
                bool use;
                if (!s.isIdentified())
                    use = getNearestEnemy(entitylist) == null && (currentFloor >= ENCHANT_FLOOR || (weapon != null && armor != null));
                else
                {
                    string sn = s.name;
                    bool late = currentFloor >= ENCHANT_FLOOR;
                    use = late && ((sn.Contains("Weapon") && weapon != null) || (sn.Contains("Armor") && armor != null));
                }
                if (!use) continue;
                itemlist[i].use(this);
                if (itemlist[i].num == 0) itemlist.RemoveAt(i);
                return;     // 1ターンに1枚
            }
        }

        // 視界内で最も近い敵を返す
        private Entity getNearestEnemy(List<Entity> entitylist)
        {
            Entity nearest = null;
            int minDist = int.MaxValue;
            foreach (Entity e in entitylist)
            {
                if (e.isPartyMember) continue;
                if (!IsCreature(e)) continue;
                if (e.hit <= 0) continue;
                if (e is Satyr) continue;  // Satyrは敵扱いしない
                if (e is Dwarf) continue;   // Dwarfは敵扱いしない
                if (e is Ice) continue;     // Ice Jelly は敵扱いしない
                if (e.isNonHostile) continue; // 戦わない相手（Teiresias・降参した Circe）は敵扱いしない
                if (e.isPeaceful) continue;   // 自分からは戦わない相手（帰っていくキュクロプス）は敵扱いしない
                int d = Math.Abs(e.xpos - xpos) + Math.Abs(e.ypos - ypos);
                if (d <= Constant.VISION_DISTANCE && d < minDist) { minDist = d; nearest = e; }
            }
            return nearest;
        }

        // 敵から遠ざかり、かつHeroから離れすぎない方向を返す（なければ""）
        // 危ない範囲の中から、外へ出る一番近い道の最初の1歩（なければ null）
        private string stepOutOf(HashSet<int> danger, MazeAlgo maze, List<Entity> entitylist)
        {
            // 通れない相手をよけて出る道を探し、なければ相手がどくのを待つ道を返す
            return stepOutOf(danger, maze, blockedCells(entitylist, true, true)) ?? stepOutOf(danger, maze, new HashSet<int>());
        }

        private string stepOutOf(HashSet<int> danger, MazeAlgo maze, HashSet<int> blocked)
        {
            int N = Constant.NGRID;
            var prev = new Dictionary<int, int>();
            var q = new Queue<int>();
            int s = xpos * N + ypos;
            prev[s] = -1; q.Enqueue(s);
            int[][] dirs = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };
            while (q.Count > 0)
            {
                int p = q.Dequeue();
                if (p != s && !danger.Contains(p))
                {
                    int cur = p;
                    while (prev[cur] != s) cur = prev[cur];
                    int dx = cur / N - xpos, dy = cur % N - ypos;
                    return dx == 1 ? "→" : dx == -1 ? "←" : dy == 1 ? "↓" : "↑";
                }
                foreach (var d in dirs)
                {
                    int x = p / N + d[0], y = p % N + d[1];
                    if (x < 0 || y < 0 || x >= N || y >= N || shut(maze, x, y) || maze.isPit(x, y) || prev.ContainsKey(x * N + y) || blocked.Contains(x * N + y)) continue;
                    prev[x * N + y] = p; q.Enqueue(x * N + y);
                }
            }
            return null;
        }

        // 通れず、攻撃もしない相手か（Entity.tryMove() で Companion が立ち止まる相手と合わせること）
        private static bool blocksWay(Entity e)
        {
            if (e.hit <= 0 || e.isPartyMember || e is GorgonHead) return false;     // ゴルゴンの首は下をくぐれる
            return e is Satyr || e is Dwarf || e is Ice || e is Spider || e.isNonHostile || e.isPeaceful;
        }

        // 自分以外のパーティーメンバー（通れない）
        private bool isOtherParty(Entity e)
        {
            return e != this && e.isPartyMember && e.hit > 0 && !(e is Companion c && c.isInactive);
        }

        private HashSet<int> blockedCells(List<Entity> entitylist, bool creatures, bool party)
        {
            var set = new HashSet<int>();
            foreach (Entity e in entitylist)
                if ((creatures && blocksWay(e)) || (party && isOtherParty(e))) set.Add(e.xpos * Constant.NGRID + e.ypos);
            return set;
        }

        // (tox, toy) までの一番短い道。大蜘蛛の危ない範囲（avoidCells）と、creatures なら攻撃しない相手、party なら仲間のいるマスをよける。
        // 行き先のマスそのものはよけない。道がなければ ""。
        // maze.walk() は壁しか見ないので、Companion がそれで歩くと、回り道があっても危ない範囲や相手の手前で止まり続けていた
        protected string safeRoute(MazeAlgo maze, List<Entity> entitylist, int tox, int toy, bool creatures, bool party)
        {
            int N = Constant.NGRID, start = xpos * N + ypos, goal = tox * N + toy;
            if (start == goal) return "";
            HashSet<int> blocked = blockedCells(entitylist, creatures, party);
            if (avoidCells != null && !avoidCells.Contains(start)) blocked.UnionWith(avoidCells);   // 中にいて出られないときは、範囲の中も歩く
            blocked.Remove(goal);
            int[] dx = { -1, 1, 0, 0 }, dy = { 0, 0, -1, 1 };
            const string names = "←→↑↓";
            var from = new Dictionary<int, int>();      // マス → そこへ入った向き
            var q = new Queue<int>();
            from[start] = -1; q.Enqueue(start);
            while (q.Count > 0)
            {
                int p = q.Dequeue();
                if (p == goal)
                {
                    var route = new System.Text.StringBuilder();
                    for (int c = goal; c != start; )
                    {
                        int d = from[c];
                        route.Insert(0, names[d]);
                        c -= dx[d] * N + dy[d];
                    }
                    return route.ToString();
                }
                for (int d = 0; d < 4; d++)
                {
                    int x = p / N + dx[d], y = p % N + dy[d], n = x * N + y;
                    if (x < 0 || y < 0 || x >= N || y >= N || shut(maze, x, y) || blocked.Contains(n) || from.ContainsKey(n)) continue;
                    from[n] = d; q.Enqueue(n);
                }
            }
            return "";
        }

        // 仲間をよけるための回り道はこの歩数まで。仲間はすぐ動くことが多いので、それより遠回りになるなら待つ
        private const int PARTY_DETOUR = 6;

        // Hero についていく道。安全な回り道がなければ、相手がどくのを待つ道や、大蜘蛛の範囲の手前まで行く道
        // （manualmove() が範囲の手前で止める）を返す
        protected string routeToFollow(MazeAlgo maze, List<Entity> entitylist, Entity hero)
        {
            string throughParty = safeRoute(maze, entitylist, hero.xpos, hero.ypos, true, false);
            string around = safeRoute(maze, entitylist, hero.xpos, hero.ypos, true, true);
            if (around != "" && around.Length <= throughParty.Length + PARTY_DETOUR) return around;
            if (throughParty != "") return throughParty;
            string wait = safeRoute(maze, entitylist, hero.xpos, hero.ypos, false, false);
            return wait != "" ? wait : maze.walk(xpos, ypos, hero.xpos, hero.ypos);
        }

        private string getBestFleeMove(Entity enemy, Entity hero, MazeAlgo maze)
        {
            const int MAX_DIST_FROM_HERO = 6;
            string bestMove = "";
            int bestScore = int.MinValue;
            string[] moves = { "←", "→", "↑", "↓" };
            foreach (string mv in moves)
            {
                int nx = xpos + (mv == "→" ? 1 : mv == "←" ? -1 : 0);
                int ny = ypos + (mv == "↓" ? 1 : mv == "↑" ? -1 : 0);
                if (nx < 0 || nx >= Constant.NGRID || ny < 0 || ny >= Constant.NGRID) continue;
                if (shut(maze, nx, ny)) continue;
                // Heroから遠くなりすぎる方向は除外
                int heroDistAfter = Math.Abs(nx - hero.xpos) + Math.Abs(ny - hero.ypos);
                if (heroDistAfter > MAX_DIST_FROM_HERO) continue;
                // 敵から遠ざかるほど高スコア
                int enemyDistAfter = Math.Abs(nx - enemy.xpos) + Math.Abs(ny - enemy.ypos);
                if (enemyDistAfter > bestScore) { bestScore = enemyDistAfter; bestMove = mv; }
            }
            return bestMove;
        }

        // (fromX, fromY) から (dx,dy) 方向 1〜2マスにenemyがいるか（壁で止まる）
        private bool isEnemyInMagicRangeFrom(Entity enemy, int fromX, int fromY, int dx, int dy, MazeAlgo maze)
        {
            for (int step = 1; step <= 2; step++)
            {
                int tx = fromX + step * dx;
                int ty = fromY + step * dy;
                if (tx < 0 || tx >= Constant.NGRID || ty < 0 || ty >= Constant.NGRID) return false;
                if (maze.isWall(tx, ty)) return false;
                if (enemy.xpos == tx && enemy.ypos == ty) return true;
            }
            return false;
        }

        // (fromX, fromY) から (dx,dy) 方向の射線上にパーティメンバーがいるか（壁で止まる）
        private bool hasFriendlyFireFrom(int fromX, int fromY, int dx, int dy, MazeAlgo maze, List<Entity> entitylist)
        {
            for (int step = 1; step <= 2; step++)
            {
                int tx = fromX + step * dx;
                int ty = fromY + step * dy;
                if (tx < 0 || tx >= Constant.NGRID || ty < 0 || ty >= Constant.NGRID) return false;
                if (maze.isWall(tx, ty)) return false;
                foreach (Entity f in entitylist)
                {
                    if (f == this) continue;
                    // 魔法は経路上の誰にでも当たるので、味方と、敵ではない相手（Satyr・Dwarf・Teiresias・降参した Circe）が
                    // 射線上にいるときは撃たない
                    bool mustNotHit = f.isPartyMember || ((f is Satyr || f is Dwarf || f is Ice || f is Spider || f.isNonHostile || f.isPeaceful) && f.hit > 0);
                    if (!mustNotHit) continue;
                    if (f.xpos == tx && f.ypos == ty) return true;
                }
            }
            return false;
        }

        private void castMagic(int dx, int dy, char sym, MazeAlgo maze, List<Entity> entitylist)
        {
            mp--;   // MP消費
            Console.WriteLine("{0} は魔法を放った！ (MP {1}/{2})", name, mp, mpmax);

            for (int step = 1; step <= 2; step++)
            {
                int tx = xpos + step * dx;
                int ty = ypos + step * dy;
                if (tx < 0 || tx >= Constant.NGRID || ty < 0 || ty >= Constant.NGRID) break;
                if (maze.isWall(tx, ty)) break;

                foreach (Entity e in entitylist.ToList())
                {
                    if (e == this) continue;
                    if (e.xpos != tx || e.ypos != ty) continue;
                    if (!IsCreature(e) && !e.isNonHostile) continue;   // 物には当たらない（記号が & の Teiresias は生き物として扱う）
                    // 魔法は経路上の誰にでも当たる（Nethack と同じ。撃つかどうかは hasFriendlyFireFrom() で判断済み）
                    e.beat(this);   // 当てられた相手は攻撃されたとみなす（Ice Jelly・Satyr などが怒る）
                    e.callPack(this, entitylist);   // 群れる敵なら、周りの同じ種類が助けに来る
                    if (e.isNonHostile)
                    {
                        // Teiresias・降参した Circe は当たっても倒れない（クエストの案内役を倒してしまわないため）
                        Console.WriteLine("{0} に魔法が当たったが、びくともしない", e.name);
                        CombatLog.Add(this, e, CombatKind.Magic, 0);
                        continue;
                    }

                    int damage = magicRnd.Next(1, 3); // 1〜2ダメージ
                    e.hit -= damage;
                    CombatLog.Add(this, e, CombatKind.Magic, damage);
                    Console.WriteLine("{0} は {1} に魔法で {2} のダメージを与えた", name, e.name, damage);

                    if (e.hit <= 0)
                    {
                        e.becomeCorpse();
                        Console.WriteLine("{0} は {1} を魔法で倒した", name, e.name);
                        experience++;
                        if (experience >= 5)
                        {
                            hitmax += magicRnd.Next(3) + 1;
                            mpmax += magicRnd.Next(3) + 1;
                            experience = 0;
                            Console.WriteLine("{0} はレベルアップした！ MPmax={1}", name, mpmax);
                        }
                    }
                }
            }

            pendingMagicEffects.Add(new MagicEffect
            {
                fromX  = xpos,
                fromY  = ypos,
                dx     = dx,
                dy     = dy,
                symbol = sym,
                expiry = DateTime.Now.AddSeconds(1)
            });
        }

        // HP が半分以下か（回復の Potion を飲む目安）
        private bool needsHealing { get { return hit * 2 <= hitmax; } }

        // 回復の Potion だとわかっている物を持っていて、HP が半分以下なら1つ飲む
        private void drinkHealing()
        {
            if (!needsHealing) return;
            int i = itemlist.FindIndex(it => it.entity is Potion p && p.isKnownHealing);
            if (i < 0) return;
            itemlist[i].use(this);
            if (itemlist[i].num == 0) itemlist.RemoveAt(i);
        }

        private void autoEquip(List<Entity> entitylist)
        {
            // つるはしは構えず、Hero の隣に来たら足元に置く
            bringPickaxe(entitylist);

            // 武器の自動装備・弱い武器のdrop
            for (int i = itemlist.Count - 1; i >= 0; i--)
            {
                Entity e = itemlist[i].entity;
                if (!e.isWieldable()) continue;
                if (e == weapon) continue;                      // 装備中はスキップ
                if (e is Weapon qw && (qw.engraveName != null || qw.isPickaxe)) continue;  // クエストアイテムとつるはしは装備しない

                Weapon newWeapon = (Weapon)e;
                if (weapon == null || newWeapon.sharpness > ((Weapon)weapon).sharpness)
                {
                    // 古い武器をunequip & drop
                    if (weapon != null)
                    {
                        for (int j = itemlist.Count - 1; j >= 0; j--)
                        {
                            if (itemlist[j].entity == weapon)
                            {
                                dropToFloor(weapon, entitylist);
                                itemlist.RemoveAt(j);
                                break;
                            }
                        }
                        weapon = null;
                    }
                    newWeapon.wield(this);
                    Console.WriteLine("{0} は {1} を装備した", name, newWeapon.name);
                }
                else
                {
                    // 弱い武器はdrop
                    dropToFloor(e, entitylist);
                    itemlist.RemoveAt(i);
                    Console.WriteLine("{0} は弱い {1} を捨てた", name, e.name);
                }
            }

            // 鎧の自動装備・弱い鎧のdrop
            for (int i = itemlist.Count - 1; i >= 0; i--)
            {
                Entity e = itemlist[i].entity;
                if (!e.isWearable()) continue;
                if (e == armor) continue;                       // 装備中はスキップ

                Armor newArmor = (Armor)e;
                if (armor == null || ArmorValue(newArmor) > ArmorValue((Armor)armor))
                {
                    // 古い鎧をunequip & drop
                    if (armor != null)
                    {
                        for (int j = itemlist.Count - 1; j >= 0; j--)
                        {
                            if (itemlist[j].entity == armor)
                            {
                                dropToFloor(armor, entitylist);
                                itemlist.RemoveAt(j);
                                break;
                            }
                        }
                        armor = null;
                    }
                    newArmor.wear(this);
                    Console.WriteLine("{0} は {1} を着用した", name, newArmor.name);
                }
                else
                {
                    // 弱い鎧はdrop
                    dropToFloor(e, entitylist);
                    itemlist.RemoveAt(i);
                    Console.WriteLine("{0} は弱い {1} を捨てた", name, e.name);
                }
            }

            // スクロール: Hero と同じ考え方で使う（manageScrolls()）
            manageScrolls(entitylist);

            // 宝石: 効いていない宝石を、それを持っていない仲間のために足元に置く（dropSpareGems()）
            dropSpareGems(entitylist);

            // ポーション: 識別済みで害があればdrop、回復だとわかっている物は HP が半分以下になるまで取っておく、それ以外は使用
            for (int i = itemlist.Count - 1; i >= 0; i--)
            {
                if (!itemlist[i].entity.isUsable()) continue;
                if (itemlist[i].entity is Scroll) continue;
                string itemName = itemlist[i].name;
                if (itemlist[i].entity.isHarmful())
                {
                    for (int k = 0; k < itemlist[i].num; k++) dropToFloor(itemlist[i].entity, entitylist);
                    itemlist.RemoveAt(i);
                    Console.WriteLine("{0} は害のある {1} を捨てた", name, itemName);
                }
                else if (!(itemlist[i].entity is Potion p && p.isKnownHealing) || needsHealing)
                {
                    itemlist[i].use(this);
                    if (itemlist[i].num == 0) itemlist.RemoveAt(i);
                }
            }
        }

    }
}
