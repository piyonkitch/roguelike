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
using System.Text;
using System.Threading.Tasks;

using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;

namespace Maze
{
    [Serializable]
    class Entity
    {
        public int xpos { get; set;}
        public int ypos { get; set;}        // 座標
        public char graph { get; set; }     // "@" とか
        public char graphOrig { get; set; } // バックアップ
        public virtual string name { get; set; }    // 名前
        public bool isCompanion { get; set; }       // コンパニオンフラグ
        public bool isPartyMember { get; set; }     // パーティメンバーフラグ（Hero・Companion）
        public int hit { get; set; }        // ヒットポイント 
        public int hitmax { get; set; }     // ヒットポイント（最大） 
        public int strength { get; set; }   // 強さ
        public int strengthmax { get; set; }// 強さ（最大）
        public int toughness { get; set; }  // 耐久性
        public int gold { get; set; }       // ゴールド 
        public int experience { get; set; } // 経験値
        public bool amnesia { get; set; }   // 物忘れ症
        public bool levitation { get; set; }// 浮遊
        public int frozen { get; set; }     // 凍っているターン数
        public int charmed { get; set; }        // 魅了されている残りターン数（セイレーンの歌等）。魅了元へ強制的に近づく
        public Entity charmSource { get; set; } // 魅了元。charmed 中はこのEntityへ向かって強制移動する
        public Entity frozenBy { get; set; }    // 凍らせた者。Ice Jelly に凍らされたときだけ入る（凍っている間の凍傷の判定に使う。眠り・時間停止では空）
        public int polymorphed { get; set; }    // 豚化している残りターン数（キルケーの呪い等）。近接攻撃・魔法が封じられる
        // 以下は後から足した保存項目。古いセーブを読み込めるよう OptionalField にしている
        [field: OptionalField] public Entity rallyTarget { get; set; } // 群れる敵: 仲間を攻撃した相手。rallyTurns の間、助けに向かう
        [field: OptionalField] public int rallyTurns { get; set; }
        [field: OptionalField] public int stoneGaze { get; set; }      // ゴルゴンの首に見つめられ続けたターン数（3で石になる）
        // パーティ外かつ非可視エンティティのアイテム取得メッセージを抑制するフラグ（一時的）
        [NonSerialized] internal bool suppressConsole;
        public List<Item> itemlist;         // 持ち物リスト
        public Weapon weapon { get; set; }  // 武器 XXX public である必要があるか？
        public Armor armor { get; set; }    // 鎧 XXX public である必要があるか？

        Random rnd = Rng.Create();

        public Entity(MazeAlgo maze)
        {
            do
            {
                xpos = rnd.Next(Constant.NGRID);
                ypos = rnd.Next(Constant.NGRID);
            } while (maze.isBlocked(xpos, ypos));
            hit = hitmax = 3;
            experience = 0;
            strength = strengthmax = 1;
            toughness = 0;
            graph = graphOrig = '?';
            name = "Noname";
            itemlist = new List<Item>();
        }

        public Entity Clone()
        {
            return (Entity)MemberwiseClone();
        }

        public void changePos(MazeAlgo maze)        // 壁ではないところに配置
        {
            do
            {
                xpos = rnd.Next(Constant.NGRID);
                ypos = rnd.Next(Constant.NGRID);
            } while (maze.isBlocked(xpos, ypos) || maze.isSea(xpos, ypos));
        }

        public void changePosNear(MazeAlgo maze, int cx, int cy, int maxDist, int maxWalkDist = 10)  // 指定座標の近くに配置
        {
            int tries = 0;
            while (true)
            {
                xpos = rnd.Next(Math.Max(0, cx - maxDist), Math.Min(Constant.NGRID, cx + maxDist + 1));
                ypos = rnd.Next(Math.Max(0, cy - maxDist), Math.Min(Constant.NGRID, cy + maxDist + 1));
                tries++;
                if (tries > 200) { changePos(maze); return; }  // 見つからなければランダム配置
                if (maze.isBlocked(xpos, ypos) || maze.isSea(xpos, ypos) || maze.isPit(xpos, ypos) || (xpos == cx && ypos == cy)) continue;
                string wk = maze.walk(xpos, ypos, cx, cy);
                if (wk != "" && wk.Length <= maxWalkDist) return;
            }
        }

        private bool tryMove(int x, int y, MazeAlgo maze, List<Entity> entitylist)
        {
            if (maze.isBlocked(x, y)) return false;
            if (isCompanion && maze.isSea(x, y)) return false;      // 海へは Hero の漕ぐ筏でしか出ない（Logic.syncRaft()）

            // 王の贈り物・市の品は床の物ではないので、拾えず、上も通れない（Hero がぶつかったときは Logic.phaeaciaStep()）
            // 壁の武具・オリーブの寝台も同じ（Logic.ithacaStep()）
            if (entitylist.Any(o => o.isFixture && o.xpos == x && o.ypos == y)) return false;

            List<Entity> thigsOnGrid = new List<Entity>(); 
            foreach (Entity e in entitylist)
            {
                if ((e.xpos == x) && (e.ypos == y)) // 誰かいる
                {
                    if (e is AxeRow) continue;      // 弓の競技の斧の列: 上を歩ける。拾えない
                    if (e.graph == ' ' ||           // 敵か物がなくなった、空間
                        e.graph == '%' ||           // 食べ物
                        e.graph == '$' ||           // ゴールド
                        e.graph == ')' ||           // 武器
                        e.graph == '[' ||           // 鎧
                        e.graph == '!' ||           // ポーション
                        e.graph == '?' ||           // 巻物
                        e.graph == '*' ||           // 宝石
                        e.graph == '(' ||           // 筏の材料（木材・帆布）
                        e.graph == '"')             // イーノーのヴェール
                    {
                        thigsOnGrid.Add(e);
                    }
                    else if (e.graph == '>')             // 下への階段
                    {
                        ;
                    }
                    else if (e.graph == '<')             // 上への階段
                    {
                        ;
                    }
                    else if (e.graph == '_')             // 祭壇: 通過可能（拾わない）
                    {
                        ;
                    }
                    else if (e is DiscusMark || (e is Companion down && down.isHelper && down.isDown))
                    {                                    // 円盤投げの印と、倒れて止まっている番犬・気を失った仲間: 上を通れる
                        ;
                    }
                    else if (e is GorgonHead && this.isPartyMember)
                    {                                    // ゴルゴンの首は宙に浮いているので、下をくぐり抜けられる（細い通路で帰り道をふさがないように）
                        ;
                    }
                    else if (e is CaptiveSatyr ch && ch.rescued && ch.hit > 0 && this.isPartyMember && !this.isCompanion)
                    {                                    // Hero → 助け出した Satyr: 位置を入れ替える（ついて歩く Satyr が細い通路で行く手をふさがないように）
                        e.xpos = this.xpos;
                        e.ypos = this.ypos;
                        return true;
                    }
                    else if (e.isPartyMember && this.isPartyMember && (!this.isCompanion || swapsWith(e)))
                    {                                    // Hero → Companion・番犬: 位置を入れ替える
                        e.xpos = this.xpos;
                        e.ypos = this.ypos;
                        return true;
                    }
                    else if (e.isPartyMember && this.isPartyMember)
                    {                                    // Companion → @: 通れない
                        return false;
                    }
                    else
                    {
                        //
                        // 上記以外は、生きている敵の処理
                        //
                        // Companion は Satyr を攻撃しない（通れないが攻撃もしない）
                        if (this.isCompanion && e is Satyr) return false;
                        // Companion は Ice Jelly も攻撃しない（怒らせると隣の Satyr なども凍らせてしまう）
                        if (this.isCompanion && e is Ice) return false;
                        // Companion は大蜘蛛も攻撃しない（巣に近づかなければ戦わずに済む相手なので、自分からは手を出さない）
                        if (this.isCompanion && e is Spider) return false;
                        // Companion は、自分からは戦わない相手（怒る前のほかのキュクロプス）も攻撃しない。
                        // Hero について歩く道の上にいると、ぶつかって攻撃になり、怒らせていた
                        // ただし、飢えて誘惑に負けた Companion（tempted）は太陽神の牛を狩る
                        if (this.isCompanion && e.isPeaceful && !(e is HeliosCattle && this.tempted)) return false;
                        // パーティー以外の者は太陽神の牛を攻撃しない（牛を倒した罰は、倒したパーティーメンバーにだけ下る）
                        if (!this.isPartyMember && e is HeliosCattle) return false;
                        // パーティー以外の者は大蜘蛛を攻撃しない（Kobold などが巣に迷い込んでぶつかり、宝の番人を倒してしまわないように）
                        if (!this.isPartyMember && e is Spider) return false;
                        // 敵は、捕らわれた Satyr を攻撃しない（見張りの Orc が群れで歩き回るうちにぶつかって倒してしまい、助ける前にほとんど倒れていた）
                        if (!this.isPartyMember && e is CaptiveSatyr) return false;
                        // 求婚者どうしは攻撃し合わない
                        if (this is Suitor && e is Suitor) return false;
                        // 戦わない相手（Teiresias・降参した Circe）は誰からも攻撃されない（クエストの案内役を倒してしまわないため）
                        if (e.isNonHostile) return false;
                        // @ と h は Dwarf を攻撃しない（通れないが攻撃もしない）
                        if ((this.graph == '@' || this.graph == 'h') && e is Dwarf) return false;
                        // 群れる敵（Orc・Kobold）は、勝てそうにない Dwarf には手を出さない
                        if (this.isPackAnimal && e is Dwarf && !canBeat(e, entitylist)) return false;
                        // 豚化中は近接攻撃できない（通れないが攻撃もしない）
                        if (this.polymorphed > 0) return false;
                        // 魅了中は魅了元へ引き寄せられるだけで攻撃できない（通れないが攻撃もしない）
                        if (this.charmed > 0) return false;

                        attack(e, entitylist);
                        // 銀の柄の剣: ひと振りで、ほかの隣の敵もすべて斬る（自分からは戦わない相手は巻き込まない）
                        if (this.weapon != null && this.weapon.sweep)
                            foreach (Entity o in entitylist)
                                if (o != e && isFoe(o) && Dist(o, this) == 1) attack(o, entitylist);
                        return false;                   // 生物がいるところは通れない
                    }
                }
            }

            // 拾えるものを拾う (浮遊していなければ)
            if (!levitation)
            {
                this.suppressConsole = !this.isPartyMember && !maze.isVisible(x, y);
                foreach (Entity e in thigsOnGrid)
                {
                    // このターンにすでに誰かが拾った物（空白の印。ターンの終わりまで床の一覧に残っている）と、
                    // すでに持っている物は拾わない（同じ物が2人の持ち物や、1人の持ち物に2回入ってしまうため）
                    if (e.graph == ' ' || itemlist.Any(it => ReferenceEquals(it.entity, e))) continue;
                    if (this.isCompanion && e is Weapon left && left.putDown) continue;   // 仲間が置いたつるはしは、Companion は拾わない
                    if (e is RaftPart && !this.isPartyMember) continue;                   // 筏の材料を敵が持っていくと、島から出られなくなる
                    if (this.leavesLargeGems && e is Gem big && big.isLarge) continue;    // 大きな原石を取り戻せなくなると、4階から先へ進めない
                    if ((e is Lyre || e is Bow) && !(this is Hero)) continue;             // 竪琴と弓を使うのは Hero だけ
                    if (this.isCompanion && e.graphOrig != '%' && e.graph == '%' && hit >= hitmax) continue;   // HP が満タンの Companion は、死体を食べずに残す
                    // 戦闘ビュー: パーティメンバーか、見えている者が拾ったとき
                    if (e.graph != ' ' && (this.isPartyMember || !this.suppressConsole)) CombatLog.AddPickup(this, e);
                    e.pickup(this);
                    e.graph = ' ';
                }
                // 人型の敵は、拾った武器・鎧が今より強ければ装備する
                if (!this.isPartyMember && this.canEquip && thigsOnGrid.Count > 0) equipBest();
                this.suppressConsole = false;
            }

            return true; // 誰もいない
        }

        // 近接攻撃を1回する（攻撃してよい相手かどうかは呼ぶ側で確かめる）
        // arrow: 弓で射た（Bow。強さ・固さの計算は同じで、戦闘ビューの場面だけが違う）
        private void attack(Entity e, List<Entity> entitylist, bool arrow = false)
        {
            e.beat(this);                   // 攻撃していることを相手に伝える
            e.callPack(this, entitylist);   // 群れる敵なら、周りの同じ種類が助けに来る

            // 攻撃をすり抜ける相手（Shade等）には、ダメージ処理を行わず通行不可のまま終える
            if (e.avoidsAttack(this))
            {
                Lang.WriteLine("{0} の攻撃は {1} をすり抜けた", this.name, e.name);
                CombatLog.Add(this, e, CombatKind.Pass, 0);
                return;
            }
            //
            // ヒットポイントの変化、経験値の変化は、ここから下に書く
            //
            // 自分の強さ - 相手の耐久性 - サファイア結界（±1のランダム性を持たせる）
            int naturalDiff = this.getStrength() - e.getToughness() + rnd.Next(-1, 2);
            // Kerkis は大蜘蛛によく効く（ダメージ +2）
            if (e is Spider && this.weapon != null && this.weapon.engraveName == "Kerkis") naturalDiff += 2;
            int barrier     = e.getGemBarrier();
            int critChance  = this.getGemCritChance();
            bool isCrit     = critChance > 0 && rnd.Next(100) < critChance;
            int diff        = naturalDiff - barrier;
            if (isCrit && diff > 0)
            {
                int critPower = this.getGemCritPower();
                diff = critPower >= 2 ? (int)(diff * 1.5) : (int)(diff * 1.3);
            }

            if (diff > 0)
            {
                e.hit -= diff;
                CombatLog.Add(this, e, arrow ? CombatKind.Arrow : isCrit ? CombatKind.Crit : CombatKind.Hit, diff);
                if (isCrit)
                {
                    if (this.innateCrit > 0) Lang.WriteLine("{0} の牙が深く食い込んだ！ {1} に {2} のダメージ", this.name, e.name, diff);
                    else Lang.WriteLine("クリティカルヒット！ {0} は {1} に {2} のダメージ", this.name, e.name, diff);
                    revealGemEffect(this, Gem.GemAbility.CritBoost);
                }
                else
                {
                    Lang.WriteLine("{0} は {1} にヒット", this.name, e.name);
                }
                // アンバー時間停止（30%の確率）。倒した相手には発動しない
                int freezeTime = this.getGemFreezeTime();
                if (freezeTime > 0 && e.hit > 0 && rnd.Next(100) < 30)
                {
                    if (freezeTime > e.frozen) { e.frozen = freezeTime; e.frozenBy = null; }   // 時間停止で上書きしたら凍傷は止まる
                    Lang.WriteLine("{0} は時間が止まった！（{1}ターン）", e.name, freezeTime);
                    revealGemEffect(this, Gem.GemAbility.TimeStop);
                }
            }
            else if (barrier > 0 && naturalDiff > 0)
            {
                if (e.innateBarrier > 0) Lang.WriteLine("{0} のたてがみが {1} の攻撃を阻んだ", e.name, this.name);
                else Lang.WriteLine("{0} は {1} を攻撃したが、結界に阻まれた", this.name, e.name);
                CombatLog.Add(this, e, CombatKind.Barrier, 0);
                revealGemEffect(e, Gem.GemAbility.Barrier);
            }
            else
            {
                Lang.WriteLine("{0} は {1} を攻撃したが、はじき返された", this.name, e.name);
                CombatLog.Add(this, e, arrow ? CombatKind.Arrow : CombatKind.Miss, 0);
            }

            if (e.hit <= 0)
            {
                e.becomeCorpse();           // 死体に変え、持ち物を落とす準備をする
                Lang.WriteLine("{0} は {1} を倒した", this.name, e.name);

                if (gainsLevels) experience++;
                if (experience >= 5)
                {
                    hitmax += rnd.Next(3) + 1;
                    experience = 0;
                    if (this is Hero) CombatLog.AddSound(Sfx.LevelUp);
                }
            }
        }

        // 弓で射る（Logic.bowStep()）
        internal void shoot(Entity e, List<Entity> entitylist) { attack(e, entitylist, true); }

        public virtual void move(MazeAlgo maze, List<Entity> entitylist, Entity target)
        {
            if (!isLive()) return;
            naturalRegen();
            if (frozen > 0)
            {
                applyFrostbite();               // Ice Jelly に凍らされている間は凍傷を負うことがある
                frozen--;
                if (frozen <= 0) { frozenBy = null; asleep = false; }
                return;
            }
            if (charmed > 0)
            {
                // 移動してから減らす（移動中は charmed > 0 なので tryMove() で攻撃しない）
                moveTowardCharmSource(maze, entitylist);
                charmed--;
                return;
            }
            if (polymorphed > 0) polymorphed--;
            if (!isPartyMember && canEquip) shareGear(maze, entitylist);   // 余った武器・鎧を近くの仲間に渡す
            doMove(maze, entitylist, target);
        }

        //
        // 群れる敵（Orc・Kobold・呪われた乗組員）と、人型の敵の装備
        //

        // 同じ種類で群れて歩き、仲間が攻撃されると助けに来る
        public virtual bool isPackAnimal { get { return false; } }
        // 拾った武器・鎧を装備できる（人型の敵）。巨人の Polyphemus などは false
        public virtual bool canEquip { get { return false; } }

        const int PackCallRange = 6;     // 攻撃されたとき、助けを呼べる距離
        const int PackFightRange = 3;    // 勝てそうか考えるとき、相手からこの距離の中にいる仲間を数に入れる
        const int PackRallyTurns = 8;    // 助けに向かい続けるターン数
        const int PackGatherRange = 8;   // この距離の中にいる仲間のそばへ寄る
        const int PackKeepClose = 3;     // 仲間からこれ以上離れていたら寄る
        const int GearSeekRange = 4;     // この距離の中に自分より強い武器・鎧が落ちていれば拾いに行く
        const int GearShareRange = 3;    // この距離の中の仲間に、余った武器・鎧を渡す

        // 生き物の記号か。地図の文字が英字の者と、人間の敵（求婚者。'@'）。パーティーと戦わない人（'@'・'&'）は入らない
        internal static bool IsCreature(Entity e) { return char.IsLetter(e.graph) || (e.isHumanFoe && e.graph == '@'); }
        public virtual bool isHumanFoe { get { return false; } }

        // 床の物ではないので、誰も拾えず、上も通れない物（贈り物・市の品、壁の武具、オリーブの寝台）
        public virtual bool isFixture { get { return false; } }

        // パーティーの敵か（自分からは戦わない相手・Companion が手を出さない相手は入らない）
        internal static bool isFoe(Entity e)
        {
            return !e.isPartyMember && e.hit > 0 && IsCreature(e) && !(e is Satyr) && !(e is Dwarf) && !(e is Ice) && !(e is Spider) &&
                   !e.isNonHostile && !e.isPeaceful;
        }

        // Companion と番犬が狭い道で行き合ったとき、この者が相手と入れ替わって進めるか。
        // 向きを決めておく（Companion → 番犬、金の犬 → 銀の犬）。お互いに入れ替われると、毎ターン入れ替わり続けて進めない
        bool swapsWith(Entity e)
        {
            return e is GuardDog dog && (this is GuardDog me ? !me.silver && dog.silver : true);
        }

        // 敵を倒すと経験値が入るか（作り物の番犬は育たない）
        public virtual bool gainsLevels { get { return true; } }

        protected static int Dist(Entity a, Entity b) { return Math.Abs(a.xpos - b.xpos) + Math.Abs(a.ypos - b.ypos); }

        // 攻撃された。群れる種類なら、周りの同じ種類に攻撃した相手を知らせる
        public void callPack(Entity attacker, List<Entity> entitylist)
        {
            if (!isPackAnimal || attacker == null || attacker.graph == graph) return;
            foreach (Entity e in entitylist)
            {
                if (e == this || e.graph != graph || e.hit <= 0) continue;
                if (Dist(e, this) > PackCallRange) continue;
                e.rallyTarget = attacker;
                e.rallyTurns = PackRallyTurns;
            }
        }

        // 相手（Dwarf）に勝てそうか。両方の強さ・固さ・HP と、近くの仲間の数を見る。
        // 「仲間みんなで相手を倒すまでのターン数」が「自分が倒されるまでのターン数」より短ければ勝てそう
        bool canBeat(Entity foe, List<Entity> entitylist)
        {
            double damage = AverageDamage(this, foe);
            foreach (Entity e in entitylist)
                if (e != this && e.graph == graph && e.hit > 0 && Dist(e, foe) <= PackFightRange) damage += AverageDamage(e, foe);
            double taken = AverageDamage(foe, this) / 2;        // Dwarf は2ターンに1回しか動かない
            return damage > 0 && foe.hit * taken < hit * damage;
        }

        // 1回の攻撃の平均ダメージ（強さ−固さに −1〜+1 が付き、0以下は0）
        static double AverageDamage(Entity a, Entity b)
        {
            int d = a.getStrength() - b.getToughness();
            return (Math.Max(0, d - 1) + Math.Max(0, d) + Math.Max(0, d + 1)) / 3.0;
        }

        // 戦っている Dwarf が隣にいて、勝てそうになければ離れる方向（なければ ""）。Dwarf は追いかけてこない
        string retreatStep(MazeAlgo maze, List<Entity> entitylist)
        {
            Entity foe = entitylist.FirstOrDefault(e => e is Dwarf d && d.hit > 0 && d.foe == this && Dist(d, this) == 1);
            if (foe == null || canBeat(foe, entitylist)) return "";
            for (int i = 0, k = rnd.Next(4); i < 4; i++, k = (k + 1) % 4)
            {
                int x = xpos + (k == 0 ? -1 : k == 1 ? 1 : 0), y = ypos + (k == 2 ? -1 : k == 3 ? 1 : 0);
                if (x < 0 || y < 0 || x >= Constant.NGRID || y >= Constant.NGRID || maze.isWall(x, y) || maze.isPit(x, y)) continue;
                if (entitylist.Any(e => e.xpos == x && e.ypos == y && e.hit > 0 && (char.IsLetter(e.graph) || e.graph == '@'))) continue;
                return "←→↑↓"[k].ToString();
            }
            return "";
        }

        // 群れる敵の次の1歩の方向（"" なら動かない）。chaseDist は Hero を追いかけ始める距離
        protected string packStep(MazeAlgo maze, List<Entity> entitylist, Entity target, int chaseDist)
        {
            string r;
            // 0. 勝てそうにない Dwarf にやり返されていたら、離れる
            r = retreatStep(maze, entitylist);
            if (r != "") return r;
            // 1. 仲間を攻撃した相手へ向かう
            if (rallyTurns > 0)
            {
                rallyTurns--;
                if (rallyTarget != null && rallyTarget.isLive() && entitylist.Contains(rallyTarget) && !rallyTarget.isInvisible)
                {
                    r = maze.walk(xpos, ypos, rallyTarget.xpos, rallyTarget.ypos);
                    if (r != "") return r.Substring(0, 1);
                }
                else
                {
                    rallyTurns = 0;
                    rallyTarget = null;
                }
            }
            // 2. Hero が近ければ追いかける（今までと同じ）
            if (Dist(this, target) <= chaseDist)
            {
                r = maze.walk(xpos, ypos, target.xpos, target.ypos);
                return r == "" ? "" : r.Substring(0, 1);
            }
            // 3. 自分の装備より強い武器・鎧が近くに落ちていれば拾いに行く（弱い物は拾いに行かない）
            if (canEquip)
            {
                Entity gear = findBetterGear(entitylist);
                if (gear != null)
                {
                    r = maze.walk(xpos, ypos, gear.xpos, gear.ypos);
                    if (r != "") return r.Substring(0, 1);
                }
            }
            // 4. 余った武器・鎧を欲しがる仲間がいれば、手渡しできるよう隣まで行く
            if (canEquip)
            {
                Item spare;
                Entity needy = needyAlly(entitylist, out spare);
                if (needy != null && Dist(needy, this) > 1)
                {
                    r = maze.walk(xpos, ypos, needy.xpos, needy.ypos);
                    if (r != "") return r.Substring(0, 1);
                }
            }
            // 5. 仲間から離れていれば、そばへ寄る
            Entity ally = null;
            foreach (Entity e in entitylist)
            {
                if (e == this || e.graph != graph || e.hit <= 0) continue;
                int d = Dist(e, this);
                if (d > PackGatherRange) continue;
                if (ally == null || d < Dist(ally, this)) ally = e;
            }
            if (ally != null && Dist(ally, this) >= PackKeepClose)
            {
                r = maze.walk(xpos, ypos, ally.xpos, ally.ypos);
                if (r != "") return r.Substring(0, 1);
            }
            // 6. それ以外はランダムに歩く
            return "←→↑↓"[rnd.Next(4)].ToString();
        }

        // 敵（パーティー以外）は武器・鎧を使いこなせず、強さの半分（切り上げ）しか生かせない。
        // 鎧を着た敵が固くなりすぎて Hero の攻撃が通らなくなるのを防ぐ（ダメージは「強さ−固さ」なので固さが効きすぎる）。
        // 落とした物は元の強さのまま（Hero が拾えば全部効く）
        public static int EnemyGearBonus(int v) { return v <= 0 ? v : (v + 1) / 2; }

        // 敵が装備したときの武器・鎧の強さ（EnemyGearBonus 後）。武器・鎧でなければ -1。
        // 拾いに行く・着替える・仲間に渡すの判断はこれで比べる（Leather Armor と Ring Mail のように、
        // 敵にとって同じ強さの物は拾いに行かない。Hero の分を取らないように）
        static int GearPower(Entity e)
        {
            if (e is Weapon w) return EnemyGearBonus(w.sharpness);
            if (e is Cloak || e is CrystalMail) return -1;   // 特別な鎧は敵が拾いに行ったり着たりしない（透明の敵になってしまうため）
            if (e is Armor a) return EnemyGearBonus(a.hardness);
            return -1;
        }

        // 今の装備（同じ種類の物）の強さ（EnemyGearBonus 後）。装備していなければ -1
        int EquippedPower(Entity gear)
        {
            if (gear is Weapon) return weapon != null ? EnemyGearBonus(weapon.sharpness) : -1;
            if (gear is Armor) return armor != null ? EnemyGearBonus(armor.hardness) : -1;
            return int.MaxValue;
        }

        // 近くに落ちている、自分の装備より強い武器・鎧（名前付きのクエストアイテムは除く）
        Entity findBetterGear(List<Entity> entitylist)
        {
            Entity best = null;
            foreach (Entity e in entitylist)
            {
                if (e.graph != ')' && e.graph != '[') continue;   // 床にある武器・鎧だけ（拾われた物は ' '）
                if (e is Weapon w && w.engraveName != null) continue;
                if (GearPower(e) <= EquippedPower(e)) continue;
                if (Dist(e, this) > GearSeekRange) continue;
                if (best == null || Dist(e, this) < Dist(best, this)) best = e;
            }
            return best;
        }

        // 持ち物の中で、今の装備より強い武器・鎧を構える・着る（捨てない）
        public void equipBest()
        {
            foreach (Item i in itemlist)
            {
                Entity e = i.entity;
                if (e is Weapon w && w.engraveName != null) continue;   // クエストアイテムは装備しない
                if (e == weapon || e == armor) continue;
                if (GearPower(e) <= EquippedPower(e)) continue;
                if (e is Weapon) { e.wield(this); if (!suppressConsole) Lang.WriteLine("{0} は {1} を構えた", name, e.name); }
                else if (e is Armor) { e.wear(this); if (!suppressConsole) Lang.WriteLine("{0} は {1} を着た", name, e.name); }
            }
        }

        // 装備していない武器・鎧を持っていて、近くの同じ種類の仲間の装備より強ければ、その場に置いて渡す
        // 床に置くと、置いた本人がその上に立って仲間が拾えなかったり、また拾い直したりするので、
        // 隣まで近づいて（packStep の 4.）手渡しする
        void shareGear(MazeAlgo maze, List<Entity> entitylist)
        {
            Item spare;
            Entity ally;
            while ((ally = needyAlly(entitylist, out spare)) != null && Dist(ally, this) == 1)
            {
                itemlist.Remove(spare);
                ally.itemlist.Add(spare);
                bool visible = maze.isVisible(xpos, ypos);
                if (visible) Lang.WriteLine("{0} は {1} を {2} に渡した", name, spare.name, ally.name);
                ally.suppressConsole = !visible;
                ally.equipBest();
                ally.suppressConsole = false;
            }
        }

        // 装備していない武器・鎧のうち、近く（GearShareRange 以内）の同じ種類の仲間の装備より強い物と、その仲間
        Entity needyAlly(List<Entity> entitylist, out Item spare)
        {
            foreach (Item it in itemlist)
            {
                Entity e = it.entity;
                if (GearPower(e) < 0 || e == weapon || e == armor) continue;
                if (e is Weapon w && w.engraveName != null) continue;
                Entity best = null;
                foreach (Entity a in entitylist)
                {
                    if (a == this || a.graph != graph || a.hit <= 0 || !a.canEquip) continue;
                    if (Dist(a, this) > GearShareRange || GearPower(e) <= a.EquippedPower(e)) continue;
                    if (best == null || Dist(a, this) < Dist(best, this)) best = a;
                }
                if (best != null) { spare = it; return best; }
            }
            spare = null;
            return null;
        }

        // 持ち物を足元に置く（拾われて ' ' になった物の代わりに、複製を床に置く）
        protected void dropToFloor(Entity item, List<Entity> entitylist)
        {
            Entity dropped = item.Clone();
            dropped.xpos = xpos;
            dropped.ypos = ypos;
            dropped.graph = dropped.graphOrig;
            entitylist.Add(dropped);
        }

        // 大きな原石（4階の祭壇にはめる物）を拾わない者。持って行かれると取り戻しにくい者（パーティーが攻撃できない Dwarf、
        // 友好的な Satyr。捕らわれた Satyr は途中で去る）は true にする
        protected virtual bool leavesLargeGems { get { return false; } }

        // 前の版のセーブで、大きな原石を持っていたら足元に置く（leavesLargeGems の者が、自分の番に呼ぶ）
        protected void putDownLargeGems(MazeAlgo maze, List<Entity> entitylist)
        {
            for (int i = itemlist.Count - 1; i >= 0; i--)
            {
                if (!(itemlist[i].entity is Gem g) || !g.isLarge) continue;
                leaveItem(i, entitylist, maze.isVisible(xpos, ypos));
            }
        }

        // 持ち物と金貨をすべて足元に置く
        internal void leaveBelongings(MazeAlgo maze, int floor, List<Entity> entitylist)
        {
            weapon = null;
            armor = null;
            for (int i = itemlist.Count - 1; i >= 0; i--) leaveItem(i, entitylist, true);
            if (gold > 0) entitylist.Add(new Gold(maze, floor, gold, xpos, ypos));
            gold = 0;
        }

        void leaveItem(int index, List<Entity> entitylist, bool tell)
        {
            Item item = itemlist[index];
            for (int k = 0; k < item.num; k++) dropToFloor(item.entity, entitylist);
            itemlist.RemoveAt(index);
            if (tell) Lang.WriteLine("{0} は {1} を置いていった", name, item.name);
        }

        // 魅了状態: 魅了元（charmSource）へ強制的に1マス近づく
        private void moveTowardCharmSource(MazeAlgo maze, List<Entity> entitylist)
        {
            if (charmSource == null || !charmSource.isLive()) return;
            string path = maze.walk(xpos, ypos, charmSource.xpos, charmSource.ypos);
            if (path == "") return;
            manualmove(path.Substring(0, 1), maze, entitylist);
        }

        protected virtual void doMove(MazeAlgo maze, List<Entity> entitylist, Entity target)
        {
            ;           // 物やheroは、tick()では移動しない
        }

        // Hero がこの階に着いた（Logic.arriveOnFloor()）。隣で会ったら話す者だけが実装する。
        // 前に別れたときの「隣にいた」印は忘れて、動かずに話すところだけを行う
        internal virtual void greetArrival(MazeAlgo maze, List<Entity> entitylist, Entity target) { }

        // Companion が入らないマス（大蜘蛛の巣の危ない範囲）。Companion.doMove() が毎ターン入れる。空なら制限なし
        [NonSerialized] internal HashSet<int> avoidCells;

        public void manualmove(string dir, MazeAlgo maze, List<Entity> entitylist)
        {
            // 生きていなかったら、動けない
            if (!isLive()) return;
            // 凍ってたら、動けない
            if (frozen > 0) return;
            // 危ない範囲の外から中へは入らない（その場で待つ）。中にいるときは出る方向へだけ動く（Companion）
            if (avoidCells != null && avoidCells.Count > 0)
            {
                int tx = xpos + (dir == "→" ? 1 : dir == "←" ? -1 : 0), ty = ypos + (dir == "↓" ? 1 : dir == "↑" ? -1 : 0);
                if (avoidCells.Contains(tx * Constant.NGRID + ty) && !avoidCells.Contains(xpos * Constant.NGRID + ypos)) return;
            }

            switch (dir) {
                case "←": { if (xpos > 0                  && tryMove(xpos-1, ypos, maze, entitylist)) xpos--; break; }
                case "→": { if (xpos < Constant.NGRID - 1 && tryMove(xpos+1, ypos, maze, entitylist)) xpos++; break; }
                case "↑": { if (ypos > 0                  && tryMove(xpos, ypos-1, maze, entitylist)) ypos--; break; }
                case "↓": { if (ypos < Constant.NGRID - 1 && tryMove(xpos, ypos+1, maze, entitylist)) ypos++; break; }
            }
        }

        // 自然回復: 毎ターン、生きている者は（動いても立ち止まっていても）20% で HP+1。
        // 凍っている・石になっている・時間が止まっている間は回復しない。眠っている間（Scroll of Sleep）は回復する。
        // 以前は「1歩動こうとしたとき」（manualmove）だけ回復していたので、立ち止まっている Companion や
        // 動かない敵（Scylla・キルケー・Ice Jelly など）は回復しなかった。Hero は Logic.tick()、ほかの者は move() から呼ぶ
        [OptionalField] public bool asleep;     // Scroll of Sleep で眠っている（frozen が 0 になったら false に戻す）
        // 透明のクロークを着ていて、敵から見えない（MagicArmor.cs の Cloak）
        public bool isInvisible { get { return armor is Cloak && hit > 0; } }

        // パーティーの自然回復の確率（%）。カリュプソーの島（8階）にいる間だけ高くなる。Logic.tick() が毎ターン入れる
        internal const int NormalRegen = 20;
        internal static int partyRegen = NormalRegen;

        internal void naturalRegen()
        {
            if (hit <= 0 || hit >= hitmax) return;
            if (frozen > 0 && !(asleep && frozenBy == null)) return;
            if (rnd.Next(100) < (isPartyMember ? partyRegen : NormalRegen)) hit++;
        }

        public virtual bool isUsable()
        {
            return false;                           // 通常のものは何も役に立たない
        }

        public virtual void use(Entity user)        // user が使う
        {
            ;                                       // 通常のものは何も役に立たない
        }

        public virtual bool isReusable { get { return false; } }    // 使ってもなくならない（デーモドコスの竪琴）

        public virtual bool isWieldable()
        {
            return false;                           // 通常のものは武器ではない
        }

        public virtual void wield(Entity user)      // user が構える
        {
            ;                                       // 通常のものは武器ではない
        }

        public virtual void takeOffWeapon()
        {
            if (weapon != null)
            {
                weapon = null;
                Lang.WriteLine("{0} は武器を外した", name);
            }
            else
            {
                Lang.WriteLine("{0} は外す武器がない", name);
            }
        }

        public virtual bool isWearable()
        {
            return false;                           // 通常のものは鎧ではない
        }

        public virtual void wear(Entity user)       // user が着る
        {
            ;                                       // 通常のものは鎧ではない
        }

        public virtual bool isIdentified()
        {
            return true;                            // 通常のものは識別済み
        }

        public virtual bool isHarmful()
        {
            return false;                           // 通常のものは無害
        }

        public virtual void identify(Entity user)   // user が識別する
        {
            ;                                       // 通常のものは識別済み
        }

        public virtual void takeOffArmor()
        {
            if (armor != null)
            {
                armor = null;
                Lang.WriteLine("{0} は鎧を脱いだ", name);
            }
            else
            {
                Lang.WriteLine("{0} は脱ぐものがない", name);
            }
        }

        public int getStrength()
        {
            if (weapon != null) return strength + (isPartyMember ? weapon.sharpness : EnemyGearBonus(weapon.sharpness));
            return strength;
        }

        public int getToughness()
        {
            if (armor != null) return toughness + (isPartyMember ? armor.hardness : EnemyGearBonus(armor.hardness));
            return toughness;
        }
        
        public virtual void pickup(Entity user)     // user が拾う
        {
            if (graph == '%')
            {
                if (user.hit < user.hitmax) user.hit++;    // 食べて hit を増やす
                if (!user.suppressConsole)
                    Lang.WriteLine("{0} は {1} を食べた", user.name, name);
            }
        }

        public virtual void beat(Entity attacker)   // attacker が殴る
        {
            ;                                       // 通常のものは殴られても何も変わらない
        }

        // 倒れて死体になる。持ち物を落とす準備をする（床への配置は Logic.tick() で行う）
        public virtual void becomeCorpse()
        {
            graph = '%';
            foreach (Item i in itemlist)
            {
                i.entity.xpos = xpos;   // 物のX,Yには、拾われた場所が入っているので、生物のX,Yで更新する
                i.entity.ypos = ypos;
                i.entity.graph = i.entity.graphOrig; // 例：' ' から '!' に戻す
            }
        }

        // 凍傷: Ice Jelly に凍らされている間（frozenBy が Ice）、毎ターン15%で HP-1。HP が0になったら倒れる。
        // 敵・Companion は move() の凍結の処理から、Hero は Logic.tick() の凍結のループから呼ぶ
        public void applyFrostbite()
        {
            if (!(frozenBy is Ice) || hit <= 0) return;
            if (rnd.Next(100) >= 15) return;
            hit--;
            Lang.WriteLine("{0} は凍傷を負った！（HP-1）", name);
            if (frozenBy.hit > 0) CombatLog.Add(frozenBy, this, CombatKind.Frostbite, 1);
            if (hit <= 0)
            {
                Lang.WriteLine("{0} は凍えて倒れた", name);
                becomeCorpse();
            }
        }

        // 透明のクロークを着た Hero にぶつかられて、そこにいると気づいている（Logic.touch()）。Hero が離れると忘れる
        [NonSerialized] internal bool feltHero;

        // Hero が透明のクロークを着ていても、そこにいるとわかるか（Logic.targetFor() が本物の Hero を渡す）。
        // 霊や女神、ゴルゴンの首（ペルセポネが Hero のもとへ送るもの）など。ほかの話し相手は、ぶつかられると気づく（feltHero）
        internal virtual bool noticesCloak { get { return false; } }

        // 戦わない相手か（Teiresias、降参したあとの Circe）。誰からも攻撃されず、Companion の AI も敵として扱わない
        public virtual bool isNonHostile { get { return false; } }

        // 自分からは戦わない相手か（ポリュペモスの叫びで来て帰っていくキュクロプス）。isNonHostile と違い攻撃はできる
        // （攻撃されると怒って戦う）。Companion は敵として扱わず、射線上にいれば魔法を撃たない
        public virtual bool isPeaceful { get { return false; } }

        // 飢えて誘惑に負けた Companion が、太陽神の牛を狩ろうとしている間だけ true（Companion.doMove() が立てて、すぐ戻す）
        [NonSerialized] internal bool tempted;

        // 地図に描く文字の色（Form1.show()）。既定は赤。見分けたい者だけ上書きする（ほかのキュクロプス＝橙、エルペーノール＝青白）
        public virtual System.Drawing.Color mapColor { get { return System.Drawing.Color.Red; } }

        // クエストで届けてほしい物（名前付きの武器の engraveName）。なければ null。
        // Silenos（Kerkis）・エルペーノール（櫂）が返し、Companion はそれを持っていれば届けに行く
        public virtual string wantedQuestItem { get { return null; } }

        public virtual bool avoidsAttack(Entity attacker) // 攻撃をすり抜けるか（Shade等）
        {
            return false;                           // 通常のものは避けない
        }

        public virtual void rust()                  // 錆びさせる
        {
            ;                                       // 通常のものは錆びない
        }

        public virtual void enchant()               // 魔法でエンチャントする
        {
            ;                                       // 通常の物はエンチャントできない
        }

        public virtual void repairRust()            // 錆を落とす（Dwarf の鍛冶屋）
        {
            ;
        }

        public virtual void protect()               // 魔法で錆び防止する
        {
            ;                                       // 通常の物はさびない
        }

        protected bool isLive()
        {
            if (hit <= 0) return false;
            return true;
        }

        // ─── 宝石効果ヘルパー ───────────────────────────
        // 保持しているサファイアの防御値（同季節は最強1個のみ有効）。近接攻撃と Dragon の炎に効く
        // 生まれつき宝石と同じ力を持つ者（キルケーの館の獅子＝夏の結界、狼＝冬の牙）。宝石を持たせると倒したとき床に落ちてしまうので、
        // 力だけを持たせる。値は宝石と同じ意味（結界・クリティカルの強さ: 1=小 2=大）
        protected virtual int innateBarrier { get { return 0; } }
        protected virtual int innateCrit { get { return 0; } }

        internal int getGemBarrier()
        {
            int best = innateBarrier;
            foreach (Item item in itemlist)
                if (item.entity is Gem g && g.ability == Gem.GemAbility.Barrier)
                    if (g.power > best) best = g.power;
            return best;
        }

        // 保持しているアクアマリンの最大クリティカル率（%）
        private int getGemCritChance()
        {
            int best = innateCrit >= 2 ? 25 : innateCrit == 1 ? 15 : 0;
            foreach (Item item in itemlist)
                if (item.entity is Gem g && g.ability == Gem.GemAbility.CritBoost)
                {
                    int chance = g.power >= 2 ? 25 : 15;
                    if (chance > best) best = chance;
                }
            return best;
        }

        // 保持しているアクアマリンの最大パワー（倍率計算用: 1=小1.3倍, 2以上=大1.5倍）
        private int getGemCritPower()
        {
            int best = innateCrit;
            foreach (Item item in itemlist)
                if (item.entity is Gem g && g.ability == Gem.GemAbility.CritBoost)
                    if (g.power > best) best = g.power;
            return best;
        }

        // 保持しているアンバーの最大凍結ターン数
        private int getGemFreezeTime()
        {
            int best = 0;
            foreach (Item item in itemlist)
                if (item.entity is Gem g && g.ability == Gem.GemAbility.TimeStop)
                {
                    int turns = g.power >= 2 ? 2 : 1;
                    if (turns > best) best = turns;
                }
            return best;
        }

        // 指定能力の宝石を効果発動で識別する
        internal static void revealGemEffect(Entity holder, Gem.GemAbility ability)
        {
            foreach (Item item in holder.itemlist)
                if (item.entity is Gem g && g.ability == ability)
                    g.revealByEffect();
        }
    }
}
