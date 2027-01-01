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
    class MagicEffect
    {
        public int fromX, fromY, dx, dy;
        public char symbol;
        public DateTime expiry;
    }

    // フロア状態（上の階に戻る / 穴で落ちた後に戻る ために保存）
    [Serializable]
    class FloorState
    {
        public MazeAlgo maze;
        public List<Entity> entitylist;
        public int stairX, stairY;  // Hero がこのフロアを離れた座標（戻り先）
    }

    // 宝石クエスト進捗：4階の祭壇に大きな原石4種を嵌め込む
    [Serializable]
    class GemQuest
    {
        public bool roseQuartzEmbedded;
        public bool sapphireEmbedded;
        public bool amberEmbedded;
        public bool aquamarineEmbedded;
        public bool IsCompleted =>
            roseQuartzEmbedded && sapphireEmbedded && amberEmbedded && aquamarineEmbedded;
        // 4階の下り階段は、4つの祭壇すべてに宝石をはめるまで隠しておく。後から足した項目なので OptionalField
        [OptionalField] public bool hiddenStair;     // 隠した階段の位置を持っている（古いセーブは false。そのときは階段がすでに出ている）
        [OptionalField] public int stairX, stairY;
        [OptionalField] public bool noStairHinted;   // 「下り階段が見当たらない」を一度出した
    }

    // ポリュペモス討伐クエスト進捗：5階のポリュペモスを倒す
    [Serializable]
    class PolyphemusQuest
    {
        public bool triggered;
        public bool completed;
        // ポリュペモスを倒すと、父の海神ポセイドンの怒りを買う（原作『オデュッセイア』第9歌）。6階に大波が来るようになる
        // 後から足した保存項目なので OptionalField（古いセーブも読める）
        [OptionalField] public bool poseidonWrath;
        [OptionalField] public int waveCountdown;    // 次の大波までのターン数（1 で予告、0 で大波）
        [OptionalField] public bool waveFromWest;    // 予告した大波の向き（西から来れば東へ押す）
        [OptionalField] public bool veilGiven;       // ポリュペモスを倒した報酬のイーノーのヴェールを渡した
        [OptionalField] public bool cyclopsCalled;   // ポリュペモスが叫んで、ほかのキュクロプスを呼んだ
    }

    // 海峡越えクエスト進捗：6階でスキュラかカリュブディスの危険を乗り越えて7階へ渡る
    [Serializable]
    class StraitQuest
    {
        public bool triggered;
        public bool completed;
        // 太陽神の牛を倒した者に落ちるゼウスの雷（後から足した保存項目）
        [OptionalField] public List<HeliosBolt> bolts;
    }

    // 落ちるのを待っているゼウスの雷: target に turns ターン後に落ちる
    [Serializable]
    class HeliosBolt
    {
        public Entity target;
        public int turns;
    }

    // 冥府探訪クエスト進捗：7階でキルケーの豚化を越え、テイレシアスと出会う
    [Serializable]
    class UnderworldQuest
    {
        public bool triggered;
        public bool completed;
    }

    // セーブデータ一式。1回の Serialize でまとめて書き出すことで、現フロアと savedFloors の
    // entitylist に共通で入っている Hero・Companion の参照が共有されたまま保存される
    // （別々に Serialize すると、ロード後に他フロアのリストの Hero・Companion が別物のコピーになる）
    [Serializable]
    class SaveData
    {
        public MazeAlgo maze;
        public int floor;
        public Entity hero;
        public List<Entity> companions;     // 別フロアに落下中の Companion は entitylist にいないため別に保存する
        public List<Entity> entitylist;
        public Dictionary<int, FloorState> savedFloors;
        public GemQuest gemQuest;
        public int turnCounter;
        public PolyphemusQuest polyphemusQuest;
        public StraitQuest straitQuest;
        public UnderworldQuest underworldQuest;
        [OptionalField] public CalypsoQuest calypsoQuest;   // 8階。後から足した項目
        [OptionalField] public PhaeaciaQuest phaeaciaQuest; // 9階。同上
        [OptionalField] public IthacaQuest ithacaQuest;     // 10階。同上
        // Potion・Scroll のラベルと効果の対応・識別済みかどうか（static なので、ここに書き出す）。後から足した項目
        [OptionalField] public List<string[]> potionDefs;
        [OptionalField] public List<string[]> scrollDefs;
    }

    // クラスの名前を変える前の Windows 版のセーブを読む（前の名前 → 今のクラス）
    class OldNameBinder : SerializationBinder
    {
        public override Type BindToType(string assemblyName, string typeName)
        {
            if (typeName == "Maze.Hobbit") return typeof(Satyr);
            if (typeName == "Maze.CaptiveHobbit") return typeof(CaptiveSatyr);
            return null;        // null ならいつもどおりに探す
        }
    }

    partial class Logic      // 8階（カリュプソーの島）だけの処理は CalypsoIsle.cs
    {
        public List<MagicEffect> magicEffects = new List<MagicEffect>();
        public MazeAlgo maze { get; set; }
        public Entity hero { get; set;  }
        public List<Entity> companions { get; set; }
        public int floor { get; set;  }
        public List<Entity> entitylist { get; set; }

        // 全フロア状態をフロア番号をキーに保持（Stack→Dictionaryに変更）
        // これにより「一度戻った階」への再移動でも状態が保持される
        private Dictionary<int, FloorState> savedFloors = new Dictionary<int, FloorState>();

        public GemQuest gemQuest = new GemQuest();
        public PolyphemusQuest polyphemusQuest = new PolyphemusQuest();
        public StraitQuest straitQuest = new StraitQuest();
        public UnderworldQuest underworldQuest = new UnderworldQuest();
        private int turnCounter;

        // Hero から到達可能なマス数を BFS(幅優先サーチ) で数える
        private int countReachableCells(int startX, int startY)
        {
            bool[,] visited = new bool[Constant.NGRID, Constant.NGRID];
            var queue = new Queue<int[]>();
            queue.Enqueue(new int[] { startX, startY });
            visited[startX, startY] = true;
            int count = 0;
            int[][] dirs = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };
            while (queue.Count > 0)
            {
                int[] pos = queue.Dequeue();
                count++;
                foreach (int[] d in dirs)
                {
                    int nx = pos[0] + d[0], ny = pos[1] + d[1];
                    if (nx >= 0 && nx < Constant.NGRID && ny >= 0 && ny < Constant.NGRID
                        && !visited[nx, ny] && !maze.isBlocked(nx, ny))
                    {
                        visited[nx, ny] = true;
                        queue.Enqueue(new int[] { nx, ny });
                    }
                }
            }
            return count;
        }

        // 迷路の品質チェック: 広さ十分 かつ 必要な武器・大きな原石が到達可能
        private bool isMazeAcceptable()
        {
            if (countReachableCells(hero.xpos, hero.ypos) < 80) return false;
            // 下り階段を置けなかった地図は作り直す（Hero から行ける場所がない）
            if (stairMissing) return false;
            // 大蜘蛛の巣は、下り階段と Kerkis への道の妨げにしない: 巣の危ない範囲を通らずに、スタート地点から > と Kerkis へ行けること
            if (entitylist.Any(e => e is Spider) && !nestsLeaveWayOpen()) return false;
            // 6階は海峡の両ゲートが通れ、奥側に下り階段が置けていること
            if (floor == 6 && !strait6Valid) return false;
            // 8階は、カリュプソー・木材・下り階段を置けていること（敵がいないので、武器はなくてよい）
            if (floor == IsleFloor) return isleValid;
            if (floor == PhaeaciaFloor || floor == IthacaFloor) return true;        // 9・10階はいつも同じ地図
            // 大きな原石は Hero から到達可能でなければならない
            foreach (Entity e in entitylist)
            {
                if (e is Gem g && g.isLarge)
                {
                    if (maze.walk(hero.xpos, hero.ypos, e.xpos, e.ypos) == "") return false;
                }
            }
            // 7階のクエストに関わる者・物（テイレシアス・キルケー・モーリュの根・エルペーノール・櫂）は
            // Hero から行けなければならない（行けないとクエストを終えられず、8階へも進めない）。
            // 動かない3人（倒せない・降参すると倒せなくなる）が通路をふさぐことがあるので、そのマスを通らずに隣まで行けるかを見る
            if (floor == 7)
            {
                int[,] d = stepsFrom(hero.xpos, hero.ypos, e => e is Teiresias || e is Circe || e is Elpenor);
                foreach (Entity e in entitylist)
                {
                    if (e is Teiresias || e is Circe || e is Elpenor)
                    {
                        if (!cellsWhere((x, y) => d[x, y] >= 0 && Math.Abs(x - e.xpos) + Math.Abs(y - e.ypos) == 1).Any()) return false;
                    }
                    else if (e is MolyRoot || (e is Weapon w && w.engraveName == Elpenor.OarName))
                    {
                        if (d[e.xpos, e.ypos] < 0) return false;
                    }
                }
            }
            // Polyphemus はクエスト撃破対象のため Hero から到達可能でなければならない
            foreach (Entity e in entitylist)
            {
                if (e is Polyphemus)
                {
                    if (maze.walk(hero.xpos, hero.ypos, e.xpos, e.ypos) == "") return false;
                }
            }
            foreach (Entity e in entitylist)
            {
                if (e.graph != ')') continue;
                if (maze.walk(hero.xpos, hero.ypos, e.xpos, e.ypos) == "") continue;
                // 1階はKerkisが到達可能であることが必須
                if (floor == 1)
                {
                    if (e is Weapon w && w.engraveName == "Kerkis") return true;
                }
                else
                {
                    return true;  // 2階以降は通常武器で可
                }
            }
            return false;
        }

        // Form の RogueLike() から呼ばれる
        public void init()
        {
            floor = 1;
            savedFloors = new Dictionary<int, FloorState>();
            gemQuest = new GemQuest();
            polyphemusQuest = new PolyphemusQuest();
            straitQuest = new StraitQuest();
            underworldQuest = new UnderworldQuest();
            calypsoQuest = new CalypsoQuest();
            phaeaciaQuest = new PhaeaciaQuest();
            ithacaQuest = new IthacaQuest();
            turnCounter = 0;

            do
            {
                maze = new MazeDist();
                maze.initmaze();
                entitylist = new List<Entity>();

                hero = new Hero(maze);
                entitylist.Add(hero);

                companions = new List<Entity>();
                companions.Add(new Companion(maze));
                placeCompanionNearHero(companions[0]);
                companions.Add(new Companion(maze));
                placeCompanionNearHero(companions[1]);
                foreach (Entity c in companions) entitylist.Add(c);

                initEnemyAndThings();
                rejoinCutOffCompanions();
            } while (!isMazeAcceptable());

            newvision();
        }

        // ─────────────────────────────────────────
        // フロア遷移ヘルパー
        // ─────────────────────────────────────────

        // 現フロアの状態を savedFloors[floor] に保存
        private void saveCurrentFloor(int heroLeaveX, int heroLeaveY)
        {
            savedFloors[floor] = new FloorState
            {
                maze       = this.maze,
                entitylist = this.entitylist,
                stairX     = heroLeaveX,
                stairY     = heroLeaveY
            };
        }

        // targetFloor を savedFloors から復元し、Hero を (heroX, heroY) に配置
        private void restoreFloor(int targetFloor, int heroX, int heroY)
        {
            FloorState saved = savedFloors[targetFloor];
            floor      = targetFloor;
            maze       = saved.maze;
            entitylist = saved.entitylist;
            hero.xpos  = heroX;
            hero.ypos  = heroY;
            ensurePartyInEntitylist();
            reactivateCompanionsOnCurrentFloor();
            foreach (Entity c in companions)
            {
                if (c is Companion comp && comp.isInactive) continue; // 別フロアは触らない
                placeCompanionNearHero(c);
            }
            newvision();
        }

        // 新規フロアを生成して切り替える（floor はすでにインクリメント済みであること）
        private void generateNewFloor(int heroX = -1, int heroY = -1)
        {
            do
            {
                maze = new MazeDist();
                maze.initmaze();
                if (floor == IsleFloor) carveIsle();
                if (floor == PhaeaciaFloor) carvePhaeacia();
                if (floor == IthacaFloor) carveIthaca();
                entitylist = new List<Entity>();

                entitylist.Add(hero);
                // 指定座標が有効なら使用、そうでなければランダム配置
                if (floor == PhaeaciaFloor || floor == IthacaFloor)
                {
                    int[] beach = floor == IthacaFloor ? ithacaCells('<')[0] : townCell('<');        // 9・10階では、いつも西の浜に着く
                    hero.xpos = beach[0];
                    hero.ypos = beach[1];
                }
                else if (heroX >= 0 && heroY >= 0 && !maze.isBlocked(heroX, heroY))
                {
                    hero.xpos = heroX;
                    hero.ypos = heroY;
                }
                else
                {
                    // 8階では、海から遠い島の西側に着く
                    do hero.changePos(maze); while (floor == IsleFloor && hero.xpos > IsleArrivalX);
                }

                // 上り階段を Hero の入口位置に配置（1階と、船で来る10階にはない）
                if (floor > 1 && floor != IthacaFloor)
                    entitylist.Add(new StairUp(maze, hero.xpos, hero.ypos));

                foreach (Entity c in companions)
                {
                    if (c is Companion comp && comp.isInactive) continue; // 別フロアは追加しない
                    entitylist.Add(c);
                    placeCompanionNearHero(c);
                }

                initEnemyAndThings();
                rejoinCutOffCompanions();
            } while (!isMazeAcceptable());

            reactivateCompanionsOnCurrentFloor();
            newvision();
        }

        // ロートスの実を食べて座り込んでいる Companion は、Hero が階を移るとき、その階に置いていく（その階の entitylist に残す）。
        // Hero がその階に戻ると reactivateCompanionsOnCurrentFloor() で合流する
        private void leaveDazedCompanions()
        {
            foreach (Entity c in companions)
            {
                if (!(c is Companion comp) || comp.isInactive || comp.lotusDazed <= 0 || !entitylist.Contains(comp)) continue;
                comp.isInactive = true;
                comp.lotusDazed = 0;
                comp.leftOnFloor = floor;
                Lang.WriteLine("{0} はロートスの島に座り込んだまま、置いていかれた…（この階に戻れば合流できる）", comp.name);
            }
        }

        // 現フロアの entitylist に含まれる非アクティブ Companion を復活させる。
        // entitylist 未登録（未訪問フロアへ落下）の Companion も Hero 近くに追加して復活させる。
        private void reactivateCompanionsOnCurrentFloor()
        {
            foreach (Entity c in entitylist)
            {
                if (c is Companion comp && comp.isInactive)
                {
                    if (comp.leftOnFloor != 0) Lang.WriteLine("置いていった {0} と再会した", comp.name);
                    comp.isInactive = false;
                    comp.leftOnFloor = 0;
                }
            }

            // entitylist に入っていない非アクティブ Companion を拾い直す
            foreach (Entity c in companions)
            {
                if (!(c is Companion fallen) || !fallen.isInactive) continue;
                if (entitylist.Contains(fallen)) continue;
                if (fallen.leftOnFloor != 0) continue;   // ロートスの実で座り込んで、別の階に置いていかれた（その階の entitylist にいる）
                fallen.isInactive = false;
                placeCompanionNearHero(fallen);
                entitylist.Add(fallen);
            }
        }

        // ─────────────────────────────────────────
        // 穴落下処理
        // ─────────────────────────────────────────

        // Dwarfが5x5壁クリアした通知を受け取り、一つ上の階（floor-1）に穴を追加する
        private void processPendingPits()
        {
            List<int[]> pending = maze.takePendingPits();
            if (pending.Count == 0) return;

            int upperFloor = floor - 1;
            if (!savedFloors.ContainsKey(upperFloor)) return;

            foreach (int[] pit in pending)
            {
                int cx = pit[0], cy = pit[1];
                savedFloors[upperFloor].maze.addPit(cx, cy);
                Lang.WriteLine("{0}階の崩落が{1}階に穴を開けた！ ({2},{3})", floor, upperFloor, cx, cy);
            }
        }

        // Hero が穴マスにいる場合、1階下へ落下させる
        public void heroFall()
        {
            int pitX = hero.xpos, pitY = hero.ypos;
            CombatLog.AddFall(hero, floor, floor == 6);   // 6階の穴はカリュブディスの渦

            // 現フロアを保存（> 階段の座標を戻り先とする）
            int returnX = pitX, returnY = pitY;
            foreach (Entity e in entitylist)
            {
                if (e.graph == '>') { returnX = e.xpos; returnY = e.ypos; break; }
            }
            leaveDazedCompanions();
            saveCurrentFloor(returnX, returnY);

            floor++;
            Lang.WriteLine("ズドーン！ Hero は穴に落ちた！ ({0},{1}) → 地下{2}階", pitX, pitY, floor);

            if (savedFloors.ContainsKey(floor))
            {
                // 既訪問フロアを復元
                FloorState saved = savedFloors[floor];
                maze       = saved.maze;
                entitylist = saved.entitylist;
                hero.xpos  = pitX;
                hero.ypos  = pitY;
                ensurePartyInEntitylist();
                reactivateCompanionsOnCurrentFloor();
                foreach (Entity c in companions)
                {
                    if (c is Companion comp && comp.isInactive) continue; // 別フロアは触らない
                    placeCompanionNearHero(c);
                }
                newvision();
            }
            else
            {
                // 未訪問フロア：新規生成（穴座標に着地）
                generateNewFloor(pitX, pitY);
            }
            arriveOnFloor();
        }

        // p が Hero に気づいているか。透明のクロークを着た Hero には、ふつうの人は、ぶつかられるまで気づかない
        private bool noticesHero(Entity p) { return !hero.isInvisible || p.noticesCloak || p.feltHero; }

        // 透明のクロークを着た Hero が、話し相手 p にぶつかった: 驚いて、そこにいると気づく
        private void touch(Entity p)
        {
            if (noticesHero(p)) return;
            p.feltHero = true;
            const string s = "おや、姿が見えないのに誰かいる！";
            Lang.WriteLine("{0}：「{1}」", p.name, s);
            CombatLog.AddTalk(p, hero, s);
        }

        // Hero が階に着いたとき（階段・穴・船）: その階の知らせを出し、隣にいる者が話しかける。
        // 会話はふだん tick() の中で始まるが、階を移ってもターンは進まないので、1歩動くまで黙っていた。
        // ここではワールドのターンを進めない（敵は動かず、島の年月や待ち時間も進まない）。
        // 戻ってきたときも話すように、「前のターンも隣にいた」の印は消してから確かめる
        private void arriveOnFloor()
        {
            DwarfSmith.gemsReturned = gemQuest.IsCompleted;
            foreach (Entity e in entitylist) e.feltHero = false;
            foreach (Entity e in entitylist.ToList())
                if (e.hit > 0 && e.frozen <= 0 && e.charmed <= 0) e.greetArrival(maze, entitylist, targetFor(e));
            updateStraitQuest();
            updateUnderworldQuest();
            if (floor == IsleFloor)
            {
                tellAboutIsle();
                calypsoQuest.nextTo = false;
                meetCalypso();
            }
            foreach (Phaeacian p in entitylist.OfType<Phaeacian>()) p.wasNextTo = false;
            updatePhaeaciaQuest();
            if (floor == IthacaFloor && !ithacaQuest.arrived) updateIthacaQuest();
        }

        // Companion が穴マスに落ちた場合の処理
        private void companionFall(Companion comp)
        {
            int pitX = comp.xpos, pitY = comp.ypos;
            Lang.WriteLine("{0} は穴に落ちた！ 地下{1}階へ…", comp.name, floor + 1);
            CombatLog.AddFall(comp, floor, floor == 6);

            // 現フロアの entitylist から除外
            entitylist.Remove(comp);
            comp.isInactive = true;
            comp.xpos = pitX;
            comp.ypos = pitY;

            // 1階下の entitylist にいる（Companionは全フロアのentitylistに共通参照で存在）
            // 既訪問フロアなら同一オブジェクトが savedFloors[floor+1].entitylist にも入っている
            // ただし初回生成時に追加されていない場合（Hero が穴落下で先行したとき）のみ追加
            int nextFloor = floor + 1;
            if (savedFloors.ContainsKey(nextFloor))
            {
                var nextList = savedFloors[nextFloor].entitylist;
                if (!nextList.Contains(comp))
                    nextList.Add(comp);
            }
        }

        // 敵など一般エンティティが穴に落ちた場合の処理
        private void entityFall(Entity e)
        {
            int pitX = e.xpos, pitY = e.ypos;
            if (char.IsLetter(e.graph) && e.hit > 0 && isEntitySeeable(e)) CombatLog.AddFall(e, floor, floor == 6);
            entitylist.Remove(e);
            e.xpos = pitX;
            e.ypos = pitY;

            int nextFloor = floor + 1;
            if (savedFloors.ContainsKey(nextFloor))
            {
                var nextList = savedFloors[nextFloor].entitylist;
                if (!nextList.Contains(e))
                    nextList.Add(e);
            }
        }

        // tick() 内でHero以外の穴落下を一括チェック
        private void checkPitFalls()
        {
            foreach (Entity e in entitylist.ToList())
            {
                if (e == hero) continue;
                if (!maze.isPit(e.xpos, e.ypos)) continue;

                if (e is Companion comp)
                    companionFall(comp);
                else
                    entityFall(e);
            }
        }

        // ─────────────────────────────────────────
        // 既存メソッド群
        // ─────────────────────────────────────────

        // Satyr の名前プール（Silenos はクエストギバーとして別途生成）
        private static readonly string[] SATYR_NAMES = { "Komos", "Dorkis", "Simos", "Skirtos", "Terpon", "Briakos" };
        private int satyrNameIdx = 0;

        private string nextSatyrName()
        {
            return SATYR_NAMES[satyrNameIdx++ % SATYR_NAMES.Length];
        }

        private void initEnemyAndThings()
        {
            stairMissing = false;
            if (floor == IthacaFloor) { placeIthaca(); return; }
            if (floor == PhaeaciaFloor) { placePhaeacia(); return; }     // 9階の町は、決まった場所に置く
            // 6階は中央に壁の帯を作り、Scylla側かCharybdis側のどちらかを必ず通らないと
            // 反対側（下り階段）へ渡れないようにする。他の配置より先に地形を確定させる
            if (floor == 6)
            {
                carveStrait6();
                // 海峡が不良なら作り直しになるので、残りの配置を省いて早めに抜ける
                if (!strait6Valid) return;

                // Companion は海峡を作る前に配置されているため、壁の帯に埋まったり、渦の上や向こう側に
                // 置かれていることがある。渦も Scylla も通らずに Hero のもとへ行ける位置に置き直す
                rejoinCutOffCompanions();
            }

            string   clist =     "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz$[)!?>";
            string[] elist = {
                                 "0300000000400000000000000000000000000000000020000000522941",
                                 "1000000220400020000000000000010000000000000000000000522341",
                                 "2000000240000060000000000000000000000000000000000000522341",
                                 "0006000000000020000000000000000000000000000000000000522341",
                                 "0000000000300031003000000000000200000000000000000000522341",
                                 "0040000000020000000000000000000000000000003000000000512340",   // 6・7階の鎧は1個（7階に着く前に固くなりすぎないよう）
                                 "0000000000000000000000000000000000000000000000000000512340",
                                 "0000000000000000000000000000000000000000000000000000300210",   // 8階（敵はいない。ほかは placeIsle() で置く）
                             };
            // AcidBlob
            for (int i = 0; i < int.Parse(elist[floor - 1].Substring(clist.IndexOf("A"), 1)); i++)
            {
                entitylist.Add(apart(new Acid(maze)));
            }
            // Bat
            for (int i = 0; i < int.Parse(elist[floor - 1].Substring(clist.IndexOf("B"), 1)); i++)
            {
                entitylist.Add(apart(new Bat(maze)));
            }
            // Dragon
            for (int i = 0; i < int.Parse(elist[floor - 1].Substring(clist.IndexOf("D"), 1)); i++)
            {
                entitylist.Add(apart(new Dragon(maze)));
            }
            // Satyr（全員に名前をつける。3階の最後の1体はSilenos＝クエストギバー。1階の Kerkis を3階まで運ぶ依頼になる）
            // Silenos 以外は宝石クエストの昔話を1つずつ語る（2階の1人目＝話0、2人目＝話1、3階の1人目＝話2）
            int satyrCount = int.Parse(elist[floor - 1].Substring(clist.IndexOf("H"), 1));
            for (int i = 0; i < satyrCount; i++)
            {
                Satyr h = apart(new Satyr(maze));
                h.loreIndex = Math.Max(0, (floor - 2) * 2 + i);
                if (floor == 3 && i == satyrCount - 1)
                {
                    h.name = "Silenos";
                    h.isQuestGiver = true;
                    h.hitmax = h.hit = 10;  // クエストギバーはタフ
                }
                else
                {
                    h.name = nextSatyrName();
                }
                entitylist.Add(h);
            }
            // Ice
            for (int i = 0; i < int.Parse(elist[floor - 1].Substring(clist.IndexOf("I"), 1)); i++)
            {
                entitylist.Add(apart(new Ice(maze)));
            }
            // Kobold
            for (int i = 0; i < int.Parse(elist[floor - 1].Substring(clist.IndexOf("K"), 1)); i++)
            {
                entitylist.Add(apart(new Kobold(maze)));
            }
            // Orc
            for (int i = 0; i < int.Parse(elist[floor - 1].Substring(clist.IndexOf("O"), 1)); i++)
            {
                entitylist.Add(apart(new Orc(maze)));
            }
            // 大蜘蛛（clist の 's'）
            for (int i = 0; i < int.Parse(elist[floor - 1].Substring(clist.IndexOf("s"), 1)); i++)
            {
                Spider sp = apart(new Spider(maze));
                sp.homeX = sp.xpos; sp.homeY = sp.ypos;     // 最初にいた場所が巣
                entitylist.Add(sp);
                // 巣の宝: 金貨と、1つ目の巣は Mace（錆びない）、2つ目は Ring Mail（2階相当の装備）
                entitylist.Add(new Gold(maze, floor, NestGold, sp.xpos, sp.ypos));
                Entity gear = i == 0 ? (Entity)new Weapon(maze, 2) : new Armor(maze, 2);
                gear.xpos = sp.xpos; gear.ypos = sp.ypos;
                entitylist.Add(gear);
            }
            // 2階: Dwarf の鍛冶屋（Hero から行ける場所に1人）
            if (floor == 2)
            {
                // 置き直しは200回まで（Hero が小さな囲いの中にいる地図では行ける空きマスがなく、永遠に置き直して止まっていた。
                // そういう地図は isMazeAcceptable() で作り直しになるので、置けなければ置かずに進む）
                for (int tries = 0; tries < 200; tries++)
                {
                    DwarfSmith smith = new DwarfSmith(maze);
                    if (maze.walk(hero.xpos, hero.ypos, smith.xpos, smith.ypos) == "" ||
                        entitylist.Any(o => o.xpos == smith.xpos && o.ypos == smith.ypos)) continue;
                    entitylist.Add(smith);
                    break;
                }
            }
            // 3階: Orc に捕らわれた Satyr。Hero から遠い場所に置き、Orc を2体見張りにつける
            if (floor == 3)
            {
                int[] cell = pickFarCell(8);
                if (cell != null)
                {
                    CaptiveSatyr captive = new CaptiveSatyr(maze) { xpos = cell[0], ypos = cell[1] };
                    captive.name = nextSatyrName();
                    entitylist.Add(captive);
                    foreach (Orc guard in entitylist.OfType<Orc>().Take(2).ToList())
                        placeNear(guard, cell[0], cell[1], 2);
                }
            }
            // Gold
            for (int i = 0; i < int.Parse(elist[floor - 1].Substring(clist.IndexOf("$"), 1)); i++)
            {
                entitylist.Add(new Gold(maze, floor));
            }
            // Potion
            for (int i = 0; i < int.Parse(elist[floor - 1].Substring(clist.IndexOf("!"), 1)); i++)
            {
                entitylist.Add(new Potion(maze, floor));
            }
            // Scroll
            for (int i = 0; i < int.Parse(elist[floor - 1].Substring(clist.IndexOf("?"), 1)); i++)
            {
                entitylist.Add(new Scroll(maze, floor));
            }
            // Weapon
            for (int i = 0; i < int.Parse(elist[floor - 1].Substring(clist.IndexOf(")"), 1)); i++)
            {
                entitylist.Add(new Weapon(maze, floor));
            }
            // クエストアイテム: 1階にのみ「Kerkis」を配置
            if (floor == 1)
            {
                Weapon kerkis = new Weapon(maze, 1);
                kerkis.engraveName = "Kerkis";
                entitylist.Add(kerkis);
            }

            // Dwarf（elist の d 列。大文字 D は Dragon が使用済みのため小文字 d を割り当てている）
            for (int i = 0; i < int.Parse(elist[floor - 1].Substring(clist.IndexOf("d"), 1)); i++)
            {
                entitylist.Add(apart(new Dwarf(maze)));
            }
            // Siren
            for (int i = 0; i < int.Parse(elist[floor - 1].Substring(clist.IndexOf("S"), 1)); i++)
            {
                entitylist.Add(apart(new Siren(maze)));
            }
            // Polyphemus
            for (int i = 0; i < int.Parse(elist[floor - 1].Substring(clist.IndexOf("P"), 1)); i++)
            {
                entitylist.Add(apart(new Polyphemus(maze)));
            }
            // 呪われた乗組員（Scylla・Charybdisは6階生成時に carveStrait6() で別途配置される）
            for (int i = 0; i < int.Parse(elist[floor - 1].Substring(clist.IndexOf("C"), 1)); i++)
            {
                entitylist.Add(apart(new CursedSailor(maze)));
            }
            // ロートスの実（clist の 'f'。5階）
            for (int i = 0; i < int.Parse(elist[floor - 1].Substring(clist.IndexOf("f"), 1)); i++)
            {
                entitylist.Add(new LotusFruit(maze));
            }
            // ライストリュゴネス（clist の 'L'）は海峡の手前（Hero の側）、太陽神の牛（clist の 'q'）は海峡の向こう（下り階段の側）。
            // 原作の順（ライストリュゴネス → … → スキュラとカリュブディス → トリナキエの牛）に合わせる
            for (int i = 0; i < int.Parse(elist[floor - 1].Substring(clist.IndexOf("L"), 1)); i++)
            {
                Laestrygonian giant = new Laestrygonian(maze);
                if (placeOnStraitSide(giant, false, 7)) entitylist.Add(giant);
            }
            for (int i = 0; i < int.Parse(elist[floor - 1].Substring(clist.IndexOf("q"), 1)); i++)
            {
                HeliosCattle cow = new HeliosCattle(maze);
                if (placeOnStraitSide(cow, true, 0)) entitylist.Add(cow);
            }

            // Circe・モーリュの根・冥府の霊・テイレシアス: 7階にのみ配置
            if (floor == 7)
            {
                Circe circe = apart(new Circe(maze));
                entitylist.Add(circe);
                // キルケーの館を守る狼2頭と獅子1頭（原作第10歌）。キルケーのそばに置く
                foreach (Entity beast in new Entity[] { new Wolf(maze), new Wolf(maze), new Lion(maze) })
                {
                    placeNear(beast, circe.xpos, circe.ypos, 4);
                    entitylist.Add(apart(beast));
                }
                entitylist.Add(new MolyRoot(maze));
                for (int i = 0; i < 3; i++)
                {
                    entitylist.Add(apart(new Shade(maze)));
                }
                entitylist.Add(apart(new Teiresias(maze)));
                // エルペーノールの霊と、届けてほしいと頼まれる櫂（名前付きの武器。弱い）
                entitylist.Add(apart(new Elpenor(maze)));
                Weapon oar = new Weapon(maze, 2);   // 木の櫂なので錆びない（2階の武器を元にすると錆びない）
                oar.name = "櫂";
                oar.engraveName = Elpenor.OarName;
                oar.sharpness = 1;
                entitylist.Add(oar);
            }

            // Armor
            for (int i = 0; i < int.Parse(elist[floor - 1].Substring(clist.IndexOf("["), 1)); i++)
            {
                entitylist.Add(new Armor(maze, floor));
            }
            // 特別な鎧: 2階に透明のクローク、3階に氷のクリスタルのチェインメール（Hero から行ける場所に置く）
            if (floor == 2 || floor == 3)
            {
                for (int tries = 0; tries < 200; tries++)   // 置き直しは200回まで（上の鍛冶屋と同じ理由）
                {
                    Armor special = floor == 2 ? (Armor)new Cloak(maze) : new CrystalMail(maze);
                    if (maze.walk(hero.xpos, hero.ypos, special.xpos, special.ypos) == "") continue;
                    entitylist.Add(special);
                    break;
                }
            }
            // Stair: Hero から行ける場所が出るまで置き直し、行ける階段だけを足す
            // （以前は行けなかった階段も entitylist に残り、壁に囲まれた余分な > ができていた）
            for (int i = 0; i < int.Parse(elist[floor - 1].Substring(clist.IndexOf(">"), 1)); i++)
            {
                Stair stair = null;
                for (int tries = 0; tries < 200; tries++)   // 置き直しは200回まで（上の鍛冶屋と同じ理由）
                {
                    Stair s = new Stair(maze);
                    if (maze.walk(hero.xpos, hero.ypos, s.xpos, s.ypos) != "") { stair = s; break; }
                }
                if (stair == null) { stairMissing = true; continue; }
                if (floor == 4)
                {
                    // 4階の下り階段は、4つの祭壇すべてに宝石をはめるまで隠しておく（updateGemQuest() が出す）
                    gemQuest.hiddenStair = true;
                    gemQuest.stairX = stair.xpos;
                    gemQuest.stairY = stair.ypos;
                    continue;
                }
                entitylist.Add(stair);
            }

            // 宝石: フロア2-4に大きな原石（フロア1には登場しない）、小さな宝石2個
            // 4階のみ大アンバーと大アクアマリンの2個が登場する
            switch (floor)
            {
                case 2: entitylist.Add(Gem.CreateLargeRoseQuartz(maze)); break;
                case 3: entitylist.Add(Gem.CreateLargeSapphire(maze)); break;
                case 4:
                    entitylist.Add(Gem.CreateLargeAmber(maze));
                    entitylist.Add(Gem.CreateLargeAquamarine(maze));
                    break;
            }
            // 小さな宝石は宝石クエストの対象である1-4階にのみ配置する
            if (floor <= 4)
            {
                for (int i = 0; i < 2; i++)
                {
                    entitylist.Add(createRandomSmallGem(maze));
                }
            }

            // 4階に祭壇を4つ配置（東南西北、季節との対応はプレイヤーには秘密）
            if (floor == 4) placeAltars();
            // 8階のカリュプソー・木材・下り階段
            if (floor == IsleFloor) placeIsle();
        }

        // 階を作るとき、生き物を Hero・Companion やほかの生き物と同じマスに置かない（空くまで置き直す）
        private T apart<T>(T e) where T : Entity
        {
            for (int tries = 0; tries < 200 && sharesCell(e); tries++)
                e.changePos(maze);
            return e;
        }

        // 4階の四方向の端に祭壇を配置する
        private void placeAltars()
        {
            // BFS(幅優先サーチ) で Hero から到達可能な全マスを収集
            bool[,] visited = new bool[Constant.NGRID, Constant.NGRID];
            List<int[]> bfsQueue = new List<int[]> { new int[] { hero.xpos, hero.ypos } };
            visited[hero.xpos, hero.ypos] = true;
            List<int[]> reachable = new List<int[]>();
            int head = 0;
            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };

            while (head < bfsQueue.Count)
            {
                int[] cur = bfsQueue[head++];
                reachable.Add(cur);
                for (int i = 0; i < 4; i++)
                {
                    int nx = cur[0] + dx[i], ny = cur[1] + dy[i];
                    if (nx < 0 || nx >= Constant.NGRID || ny < 0 || ny >= Constant.NGRID) continue;
                    if (maze.isWall(nx, ny) || visited[nx, ny]) continue;
                    visited[nx, ny] = true;
                    bfsQueue.Add(new int[] { nx, ny });
                }
            }

            // 既存エンティティの座標を除外
            HashSet<string> occupied = new HashSet<string>(entitylist.Select(e => e.xpos + "," + e.ypos));
            List<int[]> altarCandidates = reachable.Where(c => !occupied.Contains(c[0] + "," + c[1])).ToList();
            if (altarCandidates.Count < 4) return;

            int mid = Constant.NGRID / 2;
            int[] east  = altarCandidates.OrderByDescending(c => c[0]).ThenBy(c => Math.Abs(c[1] - mid)).First();
            altarCandidates.Remove(east);
            int[] south = altarCandidates.OrderByDescending(c => c[1]).ThenBy(c => Math.Abs(c[0] - mid)).First();
            altarCandidates.Remove(south);
            int[] west  = altarCandidates.OrderBy(c => c[0]).ThenBy(c => Math.Abs(c[1] - mid)).First();
            altarCandidates.Remove(west);
            int[] north = altarCandidates.OrderBy(c => c[1]).ThenBy(c => Math.Abs(c[0] - mid)).First();

            // 方角と季節の対応（プレイヤーには秘密）: 東=春, 南=夏, 西=秋, 北=冬
            entitylist.Add(new Altar(maze, east[0],  east[1],  Gem.GemAbility.Heal));
            entitylist.Add(new Altar(maze, south[0], south[1], Gem.GemAbility.Barrier));
            entitylist.Add(new Altar(maze, west[0],  west[1],  Gem.GemAbility.TimeStop));
            entitylist.Add(new Altar(maze, north[0], north[1], Gem.GemAbility.CritBoost));
        }

        // 6階中央に南北に貫く壁の帯を作り、2箇所だけ通路（ゲート）を開ける。
        // 一方にはScyllaを配置し、もう一方にはCharybdis（渦=既存の穴システム）を仕込む。
        // 下り階段はHeroから見て奥側（壁の帯の向こう）に強制配置するため、
        // どちらかのゲートを通らなければ先に進めない。
        // carveStrait6() の結果が「両方のゲートが通れる海峡」になっているか（isMazeAcceptable() で参照）
        private bool strait6Valid;
        private int strait6Column, strait6FarSide;   // 6階の海峡の壁の帯の列と、Hero から見た向こう側の向き（+1 なら東）

        // 6階で e を海峡の手前（farSide が false）か向こう（true）の床に置く。手前は Hero から歩いて minWalk 歩以上、
        // マンハッタン距離でもライストリュゴネスの岩が届かない所。壁・穴・生き物のいるマスには置かない。置けなければ false
        private bool placeOnStraitSide(Entity e, bool farSide, int minWalk)
        {
            if (floor != 6 || strait6FarSide == 0) return true;   // 海峡のない階では、コンストラクタが選んだ場所のまま
            Random r = Rng.Create();
            for (int tries = 0; tries < 300; tries++)
            {
                int x = r.Next(Constant.NGRID), y = r.Next(Constant.NGRID);
                if (maze.isWall(x, y) || maze.isPit(x, y)) continue;
                if (Math.Sign(x - strait6Column) != (farSide ? strait6FarSide : -strait6FarSide)) continue;
                if (entitylist.Any(o => o.xpos == x && o.ypos == y && o.hit > 0 && (char.IsLetter(o.graph) || o.graph == '@' || o.graph == '&'))) continue;
                if (!farSide)
                {
                    if (Math.Abs(x - hero.xpos) + Math.Abs(y - hero.ypos) <= Laestrygonian.RockRange + 1) continue;
                    if (!isReachableAvoidingPits(hero.xpos, hero.ypos, x, y)) continue;
                    string w = maze.walk(hero.xpos, hero.ypos, x, y);
                    if (w == "" || w.Length < minWalk) continue;
                }
                e.xpos = x; e.ypos = y;
                return true;
            }
            return false;
        }
        private bool stairMissing;
        private const int NestGold = 25;     // 大蜘蛛の巣の宝の金貨

        // 大蜘蛛の巣の危ない範囲（巣から2マス以内と、そこから糸が届くマス）を通らずに、
        // Hero のスタート地点から下り階段と Kerkis へ歩いて行けるか。スタート地点そのものも危ない範囲に入っていないこと
        private bool nestsLeaveWayOpen()
        {
            var danger = new HashSet<int>();
            foreach (Spider sp in entitylist.OfType<Spider>()) danger.UnionWith(sp.DangerCells(maze));
            int N = Constant.NGRID;
            if (danger.Contains(hero.xpos * N + hero.ypos)) return false;
            bool[,] seen = new bool[N, N];
            var q = new Queue<int[]>();
            q.Enqueue(new[] { hero.xpos, hero.ypos }); seen[hero.xpos, hero.ypos] = true;
            while (q.Count > 0)
            {
                int[] p = q.Dequeue();
                foreach (var d in new[] { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } })
                {
                    int x = p[0] + d[0], y = p[1] + d[1];
                    if (x < 0 || y < 0 || x >= N || y >= N || seen[x, y] || maze.isWall(x, y) || danger.Contains(x * N + y)) continue;
                    seen[x, y] = true; q.Enqueue(new[] { x, y });
                }
            }
            foreach (Entity e in entitylist)
            {
                bool needed = e.graph == '>' || (e is Weapon w && w.engraveName == "Kerkis");
                if (needed && !seen[e.xpos, e.ypos]) return false;
            }
            return true;
        }   // initEnemyAndThings() で下り階段を置けなかった（isMazeAcceptable() で作り直させる）

        private void carveStrait6()
        {
            strait6Valid = false;
            int column = (hero.xpos < Constant.NGRID / 2) ? Constant.NGRID / 2 : Constant.NGRID / 2 - 1;
            for (int y = 0; y < Constant.NGRID; y++)
                maze.setWall(column, y, true);

            Random rnd = Rng.Create();
            int scyllaGateY = rnd.Next(1, Constant.NGRID - 1);
            int charybdisGateY;
            do { charybdisGateY = rnd.Next(1, Constant.NGRID - 1); } while (Math.Abs(charybdisGateY - scyllaGateY) < 4);

            // ゲートは帯のマスと、その左右のマスも床にして3マスの通り道にする
            // （左右が元の迷路の壁のままだと、手前側から入れない「飾りのゲート」になってしまう）
            foreach (int gy in new[] { scyllaGateY, charybdisGateY })
                for (int dx = -1; dx <= 1; dx++)
                    maze.setWall(column + dx, gy, false);

            int farSide  = (hero.xpos < column) ? 1 : -1; // Heroから見て下り階段側の方向
            strait6Column = column;
            strait6FarSide = farSide;
            int nearX    = column - farSide;              // ゲートの手前側（Hero側）の列
            int farX     = column + farSide;              // ゲートの向こう側の列
            int scyllaX  = farX;

            Scylla scylla = new Scylla(maze);
            scylla.xpos = scyllaX;
            scylla.ypos = scyllaGateY;
            entitylist.Add(scylla);

            maze.addPit(column, charybdisGateY); // 踏むと即座に7階へ落下する

            // Hero から両方のゲートの手前まで、穴を踏まずに行けること
            if (!isReachableAvoidingPits(hero.xpos, hero.ypos, nearX, scyllaGateY)) return;
            if (!isReachableAvoidingPits(hero.xpos, hero.ypos, nearX, charybdisGateY)) return;

            // 下り階段を奥側に強制配置する。どちらのゲートの向こう側からも（穴を踏まずに）行ける場所を選ぶ。
            // 見つからなければ配置せずに終え、isMazeAcceptable() で作り直させる（無限ループで固まるのを防ぐ）
            for (int attempt = 0; attempt < 400; attempt++)
            {
                int sx = (farSide > 0) ? rnd.Next(column + 1, Constant.NGRID) : rnd.Next(0, column);
                int sy = rnd.Next(Constant.NGRID);
                if (maze.isWall(sx, sy) || maze.isPit(sx, sy)) continue;
                if (!isReachableAvoidingPits(farX, scyllaGateY, sx, sy)) continue;
                if (!isReachableAvoidingPits(farX, charybdisGateY, sx, sy)) continue;

                Stair stair = new Stair(maze);
                stair.xpos = sx;
                stair.ypos = sy;
                entitylist.Add(stair);
                strait6Valid = true;
                return;
            }
        }

        // e を (cx,cy) から歩いて maxWalk 歩以内の、壁・穴・生き物のいないマスに置く（見つからなければ元の位置のまま）
        private void placeNear(Entity e, int cx, int cy, int maxWalk)
        {
            var cells = new List<int[]>();
            for (int x = Math.Max(0, cx - maxWalk); x <= Math.Min(Constant.NGRID - 1, cx + maxWalk); x++)
                for (int y = Math.Max(0, cy - maxWalk); y <= Math.Min(Constant.NGRID - 1, cy + maxWalk); y++)
                {
                    if ((x == cx && y == cy) || maze.isWall(x, y) || maze.isPit(x, y)) continue;
                    if (entitylist.Any(o => o.xpos == x && o.ypos == y && o.hit > 0 && (char.IsLetter(o.graph) || o.graph == '@' || o.graph == '&'))) continue;
                    string w = maze.walk(cx, cy, x, y);
                    if (w != "" && w.Length <= maxWalk) cells.Add(new[] { x, y });
                }
            if (cells.Count == 0) return;
            int[] c = cells[new Random(Guid.NewGuid().GetHashCode()).Next(cells.Count)];
            e.xpos = c[0]; e.ypos = c[1];
        }

        // 敵に渡す「追いかける相手」。Hero が透明のクロークを着ていれば、敵には見えないので、
        // かわりに適当な床のマスを渡す（敵はそちらへ向かったり、ふだんどおり歩き回ったりする）。
        // パーティーと、気づく者（Entity.noticesCloak。話しかけてくる者とゴルゴンの首）には本物の Hero を渡す
        private Entity targetFor(Entity e)
        {
            if (!hero.isInvisible || e.isPartyMember || e.noticesCloak) return hero;
            Entity blind = hero.Clone();
            for (int t = 0; t < 50; t++)
            {
                int x = waveRnd.Next(Constant.NGRID), y = waveRnd.Next(Constant.NGRID);
                if (!maze.isWall(x, y)) { blind.xpos = x; blind.ypos = y; break; }
            }
            return blind;
        }

        // Companion を Hero の近くに置く。穴も敵のいるマス（6階の Scylla 等）も通らずに
        // Hero のもとへ歩いて行ける位置を選ぶ（どこにもなければ最後の候補のまま）。ほかの者のいるマスそのものも選ばない
        private void placeCompanionNearHero(Entity c)
        {
            int lastX = -1, lastY = -1;
            for (int tries = 0; tries < 50; tries++)
            {
                c.changePosNear(maze, hero.xpos, hero.ypos, 3);
                if (canJoinHero(c)) return;
                if (lastX >= 0 && sharesCell(c)) continue;
                lastX = c.xpos;
                lastY = c.ypos;
            }
            // 近くにないときは、Hero から歩いて一番近いマスを探す
            int[,] d = stepsFrom(hero.xpos, hero.ypos, blocksCompanion);
            foreach (int[] p in cellsWhere((x, y) => d[x, y] > 0 && !maze.isSea(x, y) && !maze.isPit(x, y)).OrderBy(p => d[p[0], p[1]]))
            {
                c.xpos = p[0];
                c.ypos = p[1];
                if (canJoinHero(c)) return;
            }
            c.xpos = lastX;
            c.ypos = lastY;
        }

        // ほかの者のいないマスにいて、穴も敵のいるマスも通らずに Hero のもとへ行けるか
        private bool canJoinHero(Entity c)
        {
            return !sharesCell(c) && isReachableAvoidingPits(c.xpos, c.ypos, hero.xpos, hero.ypos, true);
        }

        // ほかの生き物（パーティーの者も）と同じマスにいるか
        private bool sharesCell(Entity c)
        {
            return entitylist != null && entitylist.Any(e => e != c && (e.isPartyMember || blocksCompanion(e)) && e.xpos == c.xpos && e.ypos == c.ypos);
        }

        // Companion の道をふさぐ者（パーティー以外の生き物と、カリュプソーなど「&」の者）
        private static bool blocksCompanion(Entity e)
        {
            return !e.isPartyMember && e.hit > 0 && (Entity.IsCreature(e) || e.graph == '&');
        }

        // 階を作るときは Companion を先に置くので、あとから置いた者（カリュプソー・Ice Jelly など）が狭い道をふさぎ、
        // Hero のもとへ行けなくなったり、同じマスに重なったりすることがある。そういう Companion を置き直す
        private void rejoinCutOffCompanions()
        {
            foreach (Entity c in companions)
            {
                if (c is Companion comp && comp.isInactive) continue;
                if (!canJoinHero(c)) placeCompanionNearHero(c);
            }
        }

        // 壁と穴を通らずに (fromX,fromY) から (toX,toY) へ行けるかを BFS(幅優先サーチ) で調べる
        // （maze.walk() は穴を床として扱うため、海峡のゲート判定には使えない）
        // avoidCreatures が true なら、生きている敵（パーティ以外の生き物）のいるマスも通れないものとする
        private bool isReachableAvoidingPits(int fromX, int fromY, int toX, int toY, bool avoidCreatures = false)
        {
            if (maze.isBlocked(fromX, fromY) || maze.isPit(fromX, fromY)) return false;
            bool[,] visited = new bool[Constant.NGRID, Constant.NGRID];
            if (avoidCreatures && entitylist != null)
                foreach (Entity e in entitylist)
                    if (blocksCompanion(e) && !(e.xpos == fromX && e.ypos == fromY) && !(e.xpos == toX && e.ypos == toY))
                        visited[e.xpos, e.ypos] = true;
            var queue = new Queue<int[]>();
            queue.Enqueue(new[] { fromX, fromY });
            visited[fromX, fromY] = true;
            int[][] dirs = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };
            while (queue.Count > 0)
            {
                int[] p = queue.Dequeue();
                if (p[0] == toX && p[1] == toY) return true;
                foreach (int[] d in dirs)
                {
                    int nx = p[0] + d[0], ny = p[1] + d[1];
                    if (nx < 0 || nx >= Constant.NGRID || ny < 0 || ny >= Constant.NGRID) continue;
                    if (visited[nx, ny] || maze.isBlocked(nx, ny) || maze.isPit(nx, ny)) continue;
                    visited[nx, ny] = true;
                    queue.Enqueue(new[] { nx, ny });
                }
            }
            return false;
        }

        private Gem createRandomSmallGem(MazeAlgo maze)
        {
            Random rnd = Rng.Create();
            switch (rnd.Next(8))
            {
                case 0: return Gem.CreateSmallRoseQuartz(maze);
                case 1: return Gem.CreateRhodonite(maze);
                case 2: return Gem.CreateSmallSapphire(maze);
                case 3: return Gem.CreateIolite(maze);
                case 4: return Gem.CreateSmallAmber(maze);
                case 5: return Gem.CreateCitrine(maze);
                case 6: return Gem.CreateSmallAquamarine(maze);
                default: return Gem.CreateBlueTopaz(maze);
            }
        }

        public bool isSeeThru(int fromx, int fromy, int tox, int toy) {
            // 隣は、からなず見える
            if (Math.Abs(tox - fromx) <= 1 && Math.Abs(toy - fromy) <= 1)
            {
                return true;
            }

            if (fromx < tox && Math.Abs(tox - fromx) > Math.Abs(toy - fromy) /*Xの差のほうが大きい*/)
            { // 右側の視界
                for (int tmpx = fromx; tmpx < tox; tmpx++)
                {
                    int tmpy = (int)((double)(tmpx - fromx) * /*傾きΔy/Δx*/(double)(toy - fromy) / (tox - fromx) + fromy + .5);
                    if (maze.isWall(tmpx, tmpy)) return false; // 壁ならば視界探索終わり
                }
                return true;
            }
            else if (tox < fromx && Math.Abs(tox - fromx) > Math.Abs(toy - fromy)/*Xの差のほうが大きい*/)
            { // 左側の視界
                for (int tmpx = fromx; tox < tmpx; tmpx--)
                {
                    int tmpy = (int)((double)(tmpx - fromx) * /*傾きΔy/Δx*/(double)(toy - fromy) / (tox - fromx) + fromy + .5);
                    if (maze.isWall(tmpx, tmpy)) return false; // 壁ならば視界探索終わり
                }
                return true;
            }
            else if (fromy < toy)
            {
                // 下側の視界で、Yの差のほうが大きい
                for (int tmpy = fromy; tmpy < toy; tmpy++)
                {
                    int tmpx = (int)((double)(tmpy - fromy) * /*傾きΔx/Δy*/(double)(tox - fromx) / (toy - fromy) + fromx + .5);
                    if (maze.isWall(tmpx, tmpy)) return false; // 壁ならば視界探索終わり
                }
                return true;
            }
            else
            {
                // 上側の視界で、Yの差のほうが大きい
                for (int tmpy = fromy; toy < tmpy; tmpy--)
                {
                    int tmpx = (int)((double)(tmpy - fromy) * /*傾きΔx/Δy*/(double)(tox - fromx) / (toy - fromy) + fromx + .5);
                    if (maze.isWall(tmpx, tmpy)) return false; // 壁ならば視界探索終わり
                }
                return true;
            }
        }

        private void newvision() // hero の周りを見えるようにする
        {
            if (hero.amnesia)       // 忘れ薬
            {
                for (int y = 0; y < Constant.NGRID; y++)
                {
                    for (int x = 0; x < Constant.NGRID; x++)
                    {
                        if (maze.isVisible(x, y)) // 見えるところだけ描画
                            maze.Invisible(x, y);
                    }
                }
                hero.amnesia = false;
            }

            // Hero の視界のみ（Companion の視界は画面に反映しない）
            addVision(hero.xpos, hero.ypos);
        }

        private void addVision(int cx, int cy)
        {
            for (int visiondist = 1; visiondist <= visionRange; visiondist++)
            {
                for (int y = Math.Max(cy - visiondist, 0); y <= Math.Min(cy + visiondist, Constant.NGRID - 1); y++)
                {
                    for (int x = Math.Max(cx - visiondist, 0); x <= Math.Min(cx + visiondist, Constant.NGRID - 1); x++)
                    {
                        if (isSeeThru(cx, cy, x, y)) maze.Visible(x, y);
                    }
                }
            }
        }

        private void visionAllGrid() // 全迷路を見えるようにする
        {
            for (int y = 0; y < Constant.NGRID; y++)
            {
                for (int x = 0; x < Constant.NGRID; x++)
                {
                    maze.Visible(x, y);
                }
            }
        }

        public bool isEntitySeeable(Entity e)
        {
            // Companion 自身は常時表示（視界には依存しない）
            if (e.isCompanion && e.hit > 0 && !(e is Companion ci && ci.isInactive))
                return true;

            // それ以外は Hero の視界のみで判定
            return isSeeThru(hero.xpos, hero.ypos, e.xpos, e.ypos) &&
                   Math.Sqrt(Math.Pow(e.xpos - hero.xpos, 2) + Math.Pow(e.ypos - hero.ypos, 2)) <= visionRange;
        }

        // Hero が凍結・魅了で動けない間に、1回の tick() で進めるワールドのターン数の上限。
        // 上限に達したらいったん画面に戻り、次の操作で続きを進める（凍結の重ねがけ等でゲームが固まるのを防ぐ）
        private const int MaxWorldTurnsPerTick = 50;

        public void tick()
        {
            bool wasFrozen;
            int worldTurns = 0;
            do
            {                    // hero.frozen が > 0、または hero.charmed が > 0 なら繰り返す
                if (hero.polymorphed > 0) hero.polymorphed--;
                prepareIsleTurn();                // 8階: 回復の速さと、筏の乗り降り
                prepareGifts();                   // 9階の贈り物: 倒れた番犬を起こす、竪琴の音を聞かせる
                prepareIthacaTurn();              // 10階: 求婚者を攻撃していたら、戦いを始める
                hero.naturalRegen();              // 自然回復（ほかの者は Entity.move() で）
                Companion.currentFloor = floor;   // Companion が強化の Scroll を読む時期（5階から）の判断に使う
                DwarfSmith.gemsReturned = gemQuest.IsCompleted;   // 鍛冶屋がお礼のつるはしを渡すかの判断に使う

                foreach (Entity e in entitylist.ToList())  // ToList() でスナップショットを作りループ中の変更を許容
                {
                    e.move(maze, entitylist, targetFor(e));
                }

                // 死体の持ち物を entitylist へ戻す。
                // 倒れたターンのうちに食べられた死体（' '）の持ち物も出すため、下で ' ' を削る前に行う（後にすると持ち物ごと消えていた）
                List<Entity> dropThings = new List<Entity>();
                foreach (Entity e in entitylist)        // 持ち物を dropThings に列挙する
                {
                    if (e.graph == '%' || (e.graph == ' ' && e.hit <= 0))
                    {
                        foreach (Item i in e.itemlist)
                        {
                            dropThings.Add(i.entity);
                            for (int k = 1; k < i.num; k++) dropThings.Add(i.entity.Clone());     // まとめて持っていた分（以前は1個しか落ちなかった）
                        }
                        e.itemlist.Clear();
                        if (e.gold > 0)
                        {
                            dropThings.Add(new Gold(maze, floor, e.gold, e.xpos, e.ypos)); // gold があれば '$' を作る
                            e.gold = 0;     // 落としたら持っていない（0 にしないと、死体から毎ターン同じ金貨が出ていた）
                        }
                    }
                }
                foreach (Entity e in dropThings)        // foreach(entitylist) の外で、entitylist に dropThigs を追加する
                {
                    // 拾ったターンに倒された者の持ち物は、まだ床の一覧に残っている（倒れたとき印が元に戻るので片づけられない）。
                    // 2つ並べないよう、すでにある物は足さない
                    if (!entitylist.Contains(e)) entitylist.Add(e);
                }

                // ' ' になってしまった Entity を削る (他の Entity と重なった時にうまくいかないので)
                for (int i = entitylist.Count - 1; i >= 0; i--)
                {
                    Entity eDel = entitylist[i];
                    if (eDel.graph == ' ')
                    {
                        // 倒したその場で肉を食べられた太陽神の牛も、罰を数えてから消す
                        if (eDel is HeliosCattle eaten) countCattleKill(eaten);
                        entitylist.Remove(eDel);
                    }
                }

                // ポセイドンの怒りの大波（6階）。Hero が渦に押し流されたら落ちて、このターンを終える
                if (applyPoseidonWave()) return;
                // 8階の海の嵐
                applySeaStorm();
                if (hero.hit <= 0) return;

                // Hero以外の穴落下チェック
                checkPitFalls();

                // 2階Dwarfが5x5壁クリアした場合、1階に穴を追加する
                processPendingPits();

                // ローズクォーツ回復・クエスト更新
                turnCounter++;
                applyGemHealing();
                updateGemQuest();
                updatePolyphemusQuest();
                updateStraitQuest();
                updateHeliosWrath();
                if (hero.hit <= 0) return;   // ゼウスの雷で倒れた
                updateUnderworldQuest();
                updateGorgonGaze();
                updateCalypsoQuest();
                updatePhaeaciaQuest();
                updateIthacaQuest();

                // 視界を更新
                newvision();

                // Companion の魔法エフェクトを収集する
                foreach (Entity e in entitylist)
                {
                    if (!e.isCompanion) continue;
                    Companion comp = e as Companion;
                    if (comp?.pendingMagicEffects != null && comp.pendingMagicEffects.Count > 0)
                    {
                        magicEffects.AddRange(comp.pendingMagicEffects);
                        comp.pendingMagicEffects.Clear();
                    }
                }
                // 期限切れエフェクトを削除
                magicEffects.RemoveAll(ef => ef.expiry <= DateTime.Now);

                wasFrozen = hero.frozen > 0;
                if (wasFrozen)
                {
                    hero.applyFrostbite();      // Ice Jelly に凍らされている間は凍傷を負うことがある
                    hero.frozen--;
                    if (hero.frozen <= 0) { hero.frozenBy = null; hero.asleep = false; }
                }
                // Hero が倒れたら（凍傷など）、続きのターンは進めない
            } while (hero.hit > 0 && ++worldTurns < MaxWorldTurnsPerTick && (wasFrozen || applyHeroCharm()));
        }

        // 魅了状態のHeroを魅了元へ強制的に1マス近づける。まだ魅了が残っていれば true を返す（tick()のループ継続条件）
        private bool applyHeroCharm()
        {
            if (hero.charmed <= 0) return false;
            if (hero.charmSource != null && hero.charmSource.hit > 0)
            {
                string path = maze.walk(hero.xpos, hero.ypos, hero.charmSource.xpos, hero.charmSource.ypos);
                if (path != "") hero.manualmove(path.Substring(0, 1), maze, entitylist);
            }
            hero.charmed--;
            return hero.charmed > 0;
        }

        // ローズクォーツのパッシブ回復を全エンティティに適用する（同季節は最強1個のみ有効）
        private void applyGemHealing()
        {
            foreach (Entity pm in entitylist)
            {
                if (pm.hit <= 0 || pm.hit >= pm.hitmax) continue;
                if (pm is Companion comp && comp.isInactive) continue;
                Gem bestHeal = null;
                foreach (Item item in pm.itemlist)
                    if (item.entity is Gem g && g.ability == Gem.GemAbility.Heal)
                        if (bestHeal == null || g.power > bestHeal.power) bestHeal = g;
                if (bestHeal == null) continue;
                int interval = bestHeal.power >= 2 ? 3 : 5;
                if (turnCounter % interval == 0)
                {
                    pm.hit++;
                    Lang.WriteLine("{0} の体が温まった（{1}の加護）", pm.name, bestHeal.name);
                    bestHeal.revealByEffect();
                }
            }
        }

        // 4階の祭壇の嵌め込み状態を確認してクエスト進捗を更新する
        private void updateGemQuest()
        {
            if (gemQuest.IsCompleted) return;

            // 祭壇はフロア4にのみ存在するため、フロア4にいるときのみ状態を更新する
            if (floor != 4) return;

            bool wasCompleted = gemQuest.IsCompleted;
            bool rq = false, sa = false, am = false, aq = false;
            foreach (Entity e in entitylist)
            {
                if (!(e is Altar altar) || altar.embeddedGem == null) continue;
                switch (altar.season)
                {
                    case Gem.GemAbility.Heal:      rq = true; break;
                    case Gem.GemAbility.Barrier:   sa = true; break;
                    case Gem.GemAbility.TimeStop:  am = true; break;
                    case Gem.GemAbility.CritBoost: aq = true; break;
                }
            }
            gemQuest.roseQuartzEmbedded  = rq;
            gemQuest.sapphireEmbedded    = sa;
            gemQuest.amberEmbedded       = am;
            gemQuest.aquamarineEmbedded  = aq;

            if (!wasCompleted && gemQuest.IsCompleted)
            {
                Lang.WriteLine("★★ 伝説の宝石４種を全て祭壇に嵌め込んだ！ 大クエスト完了！ ★★");
                CombatLog.AddGemsComplete(hero);
                hero.gold += 200;
                // 隠していた下り階段を出す（すでに階段がある古いセーブでは出さない）
                if (gemQuest.hiddenStair && !entitylist.Any(e => e.graph == '>'))
                {
                    Stair stair = new Stair(maze);
                    stair.xpos = gemQuest.stairX;
                    stair.ypos = gemQuest.stairY;
                    entitylist.Add(stair);
                    Lang.WriteLine("玉座の間が震え、床に下り階段が現れた！");
                }
                gemQuest.hiddenStair = false;
                Lang.WriteLine("地下2階の鍛冶屋に知らせよう。");
                return;
            }

            // 行ける場所の8割を見ても下り階段がなければ、一度だけ知らせる
            if (gemQuest.hiddenStair && !gemQuest.noStairHinted && !entitylist.Any(e => e.graph == '>'))
            {
                int reachable = 0, seen = 0;
                bool[,] visited = new bool[Constant.NGRID, Constant.NGRID];
                var queue = new Queue<int[]>();
                queue.Enqueue(new[] { hero.xpos, hero.ypos });
                visited[hero.xpos, hero.ypos] = true;
                int[][] dirs = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };
                while (queue.Count > 0)
                {
                    int[] p = queue.Dequeue();
                    reachable++;
                    if (maze.isVisible(p[0], p[1])) seen++;
                    foreach (int[] d in dirs)
                    {
                        int nx = p[0] + d[0], ny = p[1] + d[1];
                        if (nx < 0 || ny < 0 || nx >= Constant.NGRID || ny >= Constant.NGRID) continue;
                        if (visited[nx, ny] || maze.isWall(nx, ny)) continue;
                        visited[nx, ny] = true;
                        queue.Enqueue(new[] { nx, ny });
                    }
                }
                if (seen * 10 >= reachable * 8)
                {
                    gemQuest.noStairHinted = true;
                    Lang.WriteLine("下り階段が見当たらない…。祭壇に宝石を戻せば、道が開けるかもしれない");
                }
            }
        }

        // 5階のポリュペモス討伐クエストの進捗を確認する
        private void updatePolyphemusQuest()
        {
            if (polyphemusQuest.completed) return;
            if (floor != 5) return;

            Polyphemus poly = entitylist.OfType<Polyphemus>().FirstOrDefault();
            if (poly == null) return;

            if (!polyphemusQuest.triggered && isEntitySeeable(poly))
            {
                polyphemusQuest.triggered = true;
                Lang.WriteLine("一つ目の巨人ポリュペモスが目の前に現れた！");
            }

            // HP が半分以下になると、仲間のキュクロプスを呼んで叫ぶ（原作第9歌）
            if (!polyphemusQuest.cyclopsCalled && poly.hit > 0 && poly.hit <= poly.hitmax / 2)
            {
                polyphemusQuest.cyclopsCalled = true;
                string shout = "ウーティス（誰でもない）にやられた！ 仲間たち、来てくれ！";
                Lang.WriteLine("ポリュペモスが仲間を呼んで叫んだ！");
                Lang.WriteLine("Polyphemus：「{0}」", shout);
                CombatLog.AddTalk(poly, hero, shout);
                int called = 0;
                for (int i = 0; i < 2; i++)
                {
                    int[] pos = pickFarCell(8);
                    if (pos == null) break;
                    entitylist.Add(new Cyclops(maze) { xpos = pos[0], ypos = pos[1] });
                    called++;
                }
                if (called > 0) Lang.WriteLine("遠くから、ほかのキュクロプスたちの足音が近づいてくる…");
            }

            if (polyphemusQuest.triggered && poly.hit <= 0)
            {
                polyphemusQuest.completed = true;
                Lang.WriteLine("★ ポリュペモスを打ち倒した！ クエスト達成！ ★");
                polyphemusQuest.poseidonWrath = true;
                Lang.WriteLine("ポリュペモスの父、海神ポセイドンの怒りを買ってしまった…");
                // 報酬: イーノーのヴェール（原作第5歌。ポセイドンの嵐の中で海の女神イーノーが授けた）。大波に流されなくなる
                if (!polyphemusQuest.veilGiven)
                {
                    polyphemusQuest.veilGiven = true;
                    hero.itemlist.Add(new Item(new InoVeil(maze) { graph = ' ' }));
                    Lang.WriteLine("海の女神イーノーが現れ、波から身を守るヴェールを授けてくれた（イーノーのヴェール）");
                }
            }
        }

        // 6階の海峡越えクエストの進捗を確認する（Scylla側の突破・Charybdisでの強制落下のどちらでも達成扱い）
        public const int BoltDelay = 3;    // 太陽神の牛を倒してから雷が落ちるまでのターン数
        public const int BoltDamage = 4;   // ゼウスの雷のダメージ（鎧も結界も効かない）

        // 倒された太陽神の牛を1回だけ数え、倒したパーティーメンバーに雷を予約する
        private void countCattleKill(HeliosCattle cow)
        {
            if (cow.hit > 0 || cow.wrathCounted) return;
            cow.wrathCounted = true;
            if (cow.killer == null || !cow.killer.isPartyMember) return;
            if (straitQuest.bolts == null) straitQuest.bolts = new List<HeliosBolt>();
            straitQuest.bolts.Add(new HeliosBolt { target = cow.killer, turns = BoltDelay });
            Lang.WriteLine("空が急に暗くなった…太陽神ヘリオスが、牛を殺した {0} のことをゼウスに訴えている…", cow.killer.name);
        }

        // 太陽神の牛を倒した者に、数ターン後ゼウスの雷を落とす（原作第12歌）。倒した者がこの階にいないときは、戻ってくるまで待つ
        private void updateHeliosWrath()
        {
            foreach (HeliosCattle cow in entitylist.OfType<HeliosCattle>().ToList()) countCattleKill(cow);
            if (straitQuest.bolts == null) return;
            foreach (HeliosBolt bolt in straitQuest.bolts.ToList())
            {
                Entity t = bolt.target;
                if (t == null || t.hit <= 0) { straitQuest.bolts.Remove(bolt); continue; }
                if (!entitylist.Contains(t) || (t is Companion c && c.isInactive)) continue;
                if (--bolt.turns > 0) continue;
                straitQuest.bolts.Remove(bolt);
                t.hit -= BoltDamage;
                Lang.WriteLine("ゼウスの雷が {0} を打った！（{1} のダメージ）", t.name, BoltDamage);
                CombatLog.AddLightning(t, BoltDamage);
                if (t.hit <= 0)
                {
                    Lang.WriteLine("{0} は雷に打たれて倒れた", t.name);
                    t.becomeCorpse();
                }
            }
        }

        private void updateStraitQuest()
        {
            if (straitQuest.completed) return;

            if (floor == 6)
            {
                if (!straitQuest.triggered)
                {
                    straitQuest.triggered = true;
                    Lang.WriteLine("危険な海峡だ…！ スキュラかカリュブディスか、慎重に選ばねば。");
                }
                return;
            }

            if (floor == 7 && straitQuest.triggered)
            {
                straitQuest.completed = true;
                Lang.WriteLine("★ 危険な海峡を渡り切った！ クエスト達成！ ★");
                // 報酬は未定（後日検討）
            }
        }

        // 7階の冥府探訪クエストの進捗を確認する（Hero・Companionどちらがテイレシアスに隣接しても達成）
        // ポセイドンの怒りの大波（6階）。10〜16ターンおきに、1ターン前に予告してから、
        // 生き物を波の向きへ最大2マス押す。Hero が穴（カリュブディス）に押し流されたら落として true を返す
        private readonly Random waveRnd = Rng.Create();
        private bool applyPoseidonWave()
        {
            PolyphemusQuest q = polyphemusQuest;
            if (!q.poseidonWrath || floor != 6) return false;
            if (q.waveCountdown <= 0) { q.waveCountdown = waveRnd.Next(10, 17); return false; }
            q.waveCountdown--;
            if (q.waveCountdown == 1)
            {
                q.waveFromWest = waveRnd.Next(2) == 0;
                Lang.WriteLine("{0}の沖から、大きな波の音が近づいてくる…", q.waveFromWest ? "西" : "東");
                return false;
            }
            if (q.waveCountdown > 0) return false;

            int dx = q.waveFromWest ? 1 : -1;
            Lang.WriteLine("ポセイドンの怒りの大波が押し寄せた！");
            // 波の先頭側から順に押す（前の者に押し返されて止まらないように）。スキュラは岩場に根を張っていて動かない
            List<Entity> movers = entitylist.Where(e => e.hit > 0 && (char.IsLetter(e.graph) || e.graph == '@') &&
                                                        !(e is Scylla) && !(e is Companion c && c.isInactive))
                                            .OrderBy(e => -dx * e.xpos).ToList();
            foreach (Entity e in movers)
            {
                if (e.itemlist.Any(i => i.entity is InoVeil))
                {
                    if (e.isPartyMember || isEntitySeeable(e)) Lang.WriteLine("{0} はイーノーのヴェールに守られ、波に流されなかった", e.name);
                    continue;
                }
                int moved = 0;
                for (int k = 0; k < 2; k++)
                {
                    int nx = e.xpos + dx;
                    if (nx < 0 || nx >= Constant.NGRID || maze.isWall(nx, e.ypos)) break;
                    if (entitylist.Any(o => o != e && o.hit > 0 && o.xpos == nx && o.ypos == e.ypos &&
                                            (char.IsLetter(o.graph) || o.graph == '@'))) break;
                    e.xpos = nx;
                    moved++;
                    if (maze.isPit(e.xpos, e.ypos)) break;   // 渦に入ったら、そこで落ちる
                }
                if (moved > 0 && (e.isPartyMember || isEntitySeeable(e))) CombatLog.AddWave(e, dx * moved);
            }
            if (maze.isPit(hero.xpos, hero.ypos))
            {
                heroFall();
                return true;
            }
            return false;
        }

        // Hero から歩いて minWalk 歩以上離れた、何も置かれていない床（穴でない）をランダムに選ぶ。
        // なければ一番遠いマス、どこへも行けなければ null（ゴルゴンの首・ほかのキュクロプスを出す場所）
        private int[] pickFarCell(int minWalk)
        {
            List<int[]> far = new List<int[]>();
            int[] farthest = null;
            int farthestLen = 0;
            for (int y = 0; y < Constant.NGRID; y++)
                for (int x = 0; x < Constant.NGRID; x++)
                {
                    if (maze.isWall(x, y) || maze.isPit(x, y)) continue;
                    if (entitylist.Any(e => e.xpos == x && e.ypos == y && e.graph != ' ')) continue;
                    string route = maze.walk(x, y, hero.xpos, hero.ypos);
                    if (route == "") continue;
                    if (route.Length >= minWalk) far.Add(new[] { x, y });
                    if (route.Length > farthestLen) { farthestLen = route.Length; farthest = new[] { x, y }; }
                }
            return far.Count > 0 ? far[waveRnd.Next(far.Count)] : farthest;
        }

        // テイレシアスに会ったあと、冥府の奥からゴルゴンの首が送られてくる（原作『オデュッセイア』第11歌の終わり）
        private void spawnGorgonHead()
        {
            if (entitylist.Any(e => e is GorgonHead)) return;
            int[] pos = pickCellNearWayBack() ?? pickFarCell(8);
            if (pos == null) return;
            GorgonHead head = new GorgonHead(maze) { xpos = pos[0], ypos = pos[1] };
            entitylist.Add(head);
            Lang.WriteLine("冥府の奥から、ペルセポネがゴルゴンの首を送ってきた！ 見つめられると石になる。逃げろ…");
        }

        // ゴルゴンの首を、Hero が下り階段（>。openWayHome() が出す）へ逃げる道の近くに出す（道から2マス以内、Hero から歩いて7歩以上、> から2歩より遠い所）。
        // 首の視線を避ける回り道を探すか、壁の陰を伝って抜けるかを考えさせるため。首の下はくぐり抜けられるので、道がふさがって詰むことはない。
        // 帰り道が短いなどで良い場所がなければ null（呼ぶ側が pickFarCell() を使う）
        private int[] pickCellNearWayBack()
        {
            Entity up = entitylist.FirstOrDefault(e => e.graph == '>') ?? entitylist.FirstOrDefault(e => e.graph == '<');
            if (up == null) return null;
            string route = maze.walk(hero.xpos, hero.ypos, up.xpos, up.ypos);
            if (route.Length < 9) return null;
            var path = new List<int[]>();
            int px = hero.xpos, py = hero.ypos;
            foreach (char c in route)
            {
                px += c == '→' ? 1 : c == '←' ? -1 : 0;
                py += c == '↓' ? 1 : c == '↑' ? -1 : 0;
                path.Add(new[] { px, py });
            }
            var cands = new List<int[]>();
            for (int y = 0; y < Constant.NGRID; y++)
                for (int x = 0; x < Constant.NGRID; x++)
                {
                    if (maze.isWall(x, y) || maze.isPit(x, y)) continue;
                    if (entitylist.Any(e => e.xpos == x && e.ypos == y && e.graph != ' ')) continue;
                    if (!path.Any(p => Math.Abs(p[0] - x) + Math.Abs(p[1] - y) <= 2)) continue;
                    string fromHero = maze.walk(hero.xpos, hero.ypos, x, y);
                    if (fromHero == "" || fromHero.Length < 7) continue;
                    string toUp = maze.walk(x, y, up.xpos, up.ypos);
                    if (toUp.Length <= 2) continue;
                    cands.Add(new[] { x, y });
                }
            return cands.Count > 0 ? cands[waveRnd.Next(cands.Count)] : null;
        }

        // テイレシアスに会ったあと、死者の霊たちが血を求めて押し寄せる（原作第11歌）。ゴルゴンの首と同時に。
        // ただし、エルペーノールに櫂を届けて弔っていれば、霊たちはもう静まっている
        const int ShadeSwarmExtra = 5;      // 押し寄せてくる霊の数（2026-12-06 に 3→5）
        private void releaseShades()
        {
            Elpenor el = entitylist.OfType<Elpenor>().FirstOrDefault();
            if (el != null && el.questCompleted)
            {
                Lang.WriteLine("エルペーノールを弔ったので、冥府の霊たちは静かなままだ…");
                return;
            }
            foreach (Shade s in entitylist.OfType<Shade>().Where(s => !(s is Elpenor) && s.hit > 0)) s.swarming = true;
            for (int i = 0; i < ShadeSwarmExtra; i++)
            {
                int[] pos = pickFarCell(6);
                if (pos == null) break;
                entitylist.Add(new Shade(maze) { xpos = pos[0], ypos = pos[1], swarming = true });
            }
            Lang.WriteLine("死者の霊たちが、血を求めて群がってきた…！ 冷たい手は鎧も通り抜ける");
        }

        // ゴルゴンの首の視線: 首から見えている（6マス以内・壁にさえぎられない）パーティーメンバーは、
        // 毎ターン石化が進み、2ターン続くと6ターン動けなくなる。見えない所へ逃げると数え直し。
        // すでに凍っている（石になっている）相手には効かない（凍結の重ねがけで固まらないように）
        const int GorgonGazeRange = 6;
        const int GorgonStoneTurns = 6;
        const int GorgonGazeTurns = 2;      // 見つめられ続けてこのターン目に石になる（2026-12-06 に 3→2）
        private void updateGorgonGaze()
        {
            if (floor != 7) return;
            GorgonHead head = entitylist.OfType<GorgonHead>().FirstOrDefault();
            if (head == null) return;
            foreach (Entity p in entitylist.Where(e => e.isPartyMember && e.hit > 0).ToList())
            {
                if (p is Companion c && c.isInactive) continue;
                bool seen = Math.Abs(p.xpos - head.xpos) + Math.Abs(p.ypos - head.ypos) <= GorgonGazeRange &&
                            isSeeThru(head.xpos, head.ypos, p.xpos, p.ypos);
                if (!seen || p.frozen > 0) { p.stoneGaze = 0; continue; }
                p.stoneGaze++;
                if (p.stoneGaze < GorgonGazeTurns)
                {
                    Lang.WriteLine("{0} の体が石になりかけている…（{1}/{2}）", p.name, p.stoneGaze, GorgonGazeTurns);
                    CombatLog.Add(head, p, CombatKind.Petrify, p.stoneGaze);
                }
                else
                {
                    p.frozen = GorgonStoneTurns;
                    p.frozenBy = head;
                    p.stoneGaze = 0;
                    Lang.WriteLine("{0} は石になった！", p.name);
                    CombatLog.Add(head, p, CombatKind.Petrify, 3);   // 戦闘ビューは damage 3 を「石になった」として描く
                }
            }
        }

        private void updateUnderworldQuest()
        {
            if (floor != 7) return;
            if (underworldQuest.completed) { openWayHome(); return; }   // 8階ができる前のセーブでは、ここで下り階段が現れる

            if (!underworldQuest.triggered)
            {
                underworldQuest.triggered = true;
                Lang.WriteLine("ここがキルケーの島…この先に冥府へ続く道があるという。");
                Lang.WriteLine("島のどこかに、白い花をつけた黒い根の草が生えているらしい。魔女の魔法から身を守るお守りになるという…");
            }

            Teiresias sage = entitylist.OfType<Teiresias>().FirstOrDefault();
            if (sage == null || sage.hit <= 0) return;

            bool heroAdjacent = Math.Abs(hero.xpos - sage.xpos) + Math.Abs(hero.ypos - sage.ypos) <= 1;
            bool companionAdjacent = companions.Any(c => c.hit > 0 &&
                Math.Abs(c.xpos - sage.xpos) + Math.Abs(c.ypos - sage.ypos) <= 1);

            if (heroAdjacent || companionAdjacent)
            {
                underworldQuest.completed = true;
                Lang.WriteLine("★ 盲目の予言者テイレシアスと出会った！ クエスト達成！ ★");
                Entity visitor = heroAdjacent ? hero : companions.First(c => c.hit > 0 &&
                    Math.Abs(c.xpos - sage.xpos) + Math.Abs(c.ypos - sage.ypos) <= 1);
                CombatLog.Add(sage, visitor, CombatKind.Meet, 0);
                hero.gold += 100;
                if (polyphemusQuest.poseidonWrath)
                {
                    // 原作でテイレシアスは、ポセイドンが息子の目をつぶされた恨みを忘れていないと告げる
                    string word = "海神ポセイドンは、息子ポリュペモスを傷つけられた恨みを忘れていない。海の上では気をつけよ";
                    Lang.WriteLine("Teiresias: 「{0}」", word);
                    CombatLog.AddTalk(sage, visitor, word);
                }
                openWayHome();
                spawnGorgonHead();
                releaseShades();
            }
        }

        //
        // ユーザ操作から呼ばれる処理
        //

        // 移動後に Hero が穴マスにいれば落下させ true を返す
        private bool checkAndHandleHeroFall()
        {
            if (!maze.isPit(hero.xpos, hero.ypos)) return false;
            heroFall();
            return true;
        }

        // Hero を1マス動かしてワールドを1ターン進める（穴に落ちたらそちらの処理へ）
        private void heroStep(string dir)
        {
            int ox = hero.xpos, oy = hero.ypos;
            foreach (Entity e in entitylist)
                if (Math.Abs(e.xpos - ox) + Math.Abs(e.ypos - oy) > 1) e.feltHero = false;       // 離れたら、透明の Hero のことは忘れる
            // Dwarf の鍛冶屋にぶつかったら、仕事を頼む（そのターンは動かない）
            int tx = ox + (dir == "→" ? 1 : dir == "←" ? -1 : 0), ty = oy + (dir == "↓" ? 1 : dir == "↑" ? -1 : 0);
            // 9階の町: 人・贈り物・市の品にぶつかった、円盤投げの円の上にいる
            if (phaeaciaStep(dir, tx, ty)) { tick(); return; }
            // 10階: 人・壁の武具・寝台にぶつかった。弓を構えていれば、一直線の先の敵を射る
            if (ithacaStep(dir, tx, ty)) { tick(); return; }
            DwarfSmith smith = entitylist.OfType<DwarfSmith>().FirstOrDefault(d => d.xpos == tx && d.ypos == ty && d.hit > 0);
            if (smith != null && hero.charmed <= 0)
            {
                // 透明の Hero に気づいていなければ、まず気づいて、ふだんの案内をする（仕事は次から）
                if (noticesHero(smith)) smith.Serve(hero);
                else touch(smith);
                tick();
                return;
            }
            // 怒っていない Satyr にぶつかったら、攻撃せずにもう一度話を聞く。続けてもう一度ぶつかると攻撃する
            // （話しかけるつもりでぶつかって怒らせると、二度と話してくれなくなるため）
            foreach (Satyr s in entitylist.OfType<Satyr>())
                if (Math.Abs(s.xpos - ox) + Math.Abs(s.ypos - oy) > 1) s.warned = false;        // 離れたら、また話すところから
            Satyr satyr = entitylist.OfType<Satyr>().FirstOrDefault(s => s.xpos == tx && s.ypos == ty && s.hit > 0 && !s.isAngry && !s.warned);
            if (satyr != null && hero.charmed <= 0 && !(satyr is CaptiveSatyr led && led.rescued))
            {
                if (satyr.frozen <= 0)
                {
                    touch(satyr);
                    satyr.greetArrival(maze, entitylist, hero);
                }
                if (!(satyr is CaptiveSatyr freed && freed.rescued))
                {
                    satyr.warned = true;
                    Lang.WriteLine("（もう一度 {0} にぶつかると攻撃する）", satyr.name);
                }
                tick();
                return;
            }
            // 太陽神の牛に初めてぶつかったときは手を止めて知らせる（もう一度ぶつかると攻撃する）
            HeliosCattle cow = entitylist.OfType<HeliosCattle>().FirstOrDefault(c => c.xpos == tx && c.ypos == ty && c.hit > 0);
            if (cow != null && !cow.warned && hero.charmed <= 0)
            {
                cow.warned = true;
                Lang.WriteLine("金色に輝く牛だ…太陽神ヘリオスの牛に手を出せば、神々の怒りを買うだろう。（もう一度ぶつかると攻撃する）");
                tick();
                return;
            }
            // つるはしを構えて壁にぶつかったら、壁を掘る（そのターンは動かない）
            if (hero.weapon is Weapon pick && pick.isPickaxe && hero.hit > 0 && hero.charmed <= 0 && hero.frozen <= 0 && hero.polymorphed <= 0 &&
                tx >= 0 && ty >= 0 && tx < Constant.NGRID && ty < Constant.NGRID && maze.isWall(tx, ty))
            {
                digWall(tx, ty);
                tick();
                return;
            }
            if (hero.charmed <= 0) hero.manualmove(dir, maze, entitylist);
            if (checkAndHandleHeroFall()) return;
            if (hero.xpos != ox || hero.ypos != oy) tellAltarHint();
            tick();
        }

        // Hero が壁を1回たたく。崩れる確率は素の強さで変わる（1 なら 20%、2 なら 30%…4 以上は 50%）。
        // 5x5 の壁がなくなると、Dwarf が掘ったときと同じく上の階に穴が開く（breakWall()）
        private readonly Random digRnd = Rng.Create();
        private void digWall(int x, int y)
        {
            if (isStraitWall(x) || (floor == IsleFloor && x >= SeaX))      // 6階の海峡の壁と、8階の海の岩
            {
                Lang.WriteLine("この岩は硬くて歯が立たない");
                return;
            }
            Lang.WriteLine("がんがんがん");
            CombatLog.AddDig(hero, DigStage.Knock);
            if (digRnd.Next(100) >= Math.Max(10, Math.Min(50, 10 + hero.strength * 10))) return;
            maze.breakWall(x, y);
            Lang.WriteLine("{0} は壁を砕いた！", hero.name);
            CombatLog.AddDig(hero, DigStage.Break);
        }

        // 6階の海峡の壁の帯か。掘れると、スキュラも渦も避けて渡れてしまう。
        // 帯はゲート2つを除く18マスが壁の列なので、壁の数で見分ける（帯の列の番号はセーブに入っていない）
        private bool isStraitWall(int x)
        {
            if (floor != 6 || (x != Constant.NGRID / 2 && x != Constant.NGRID / 2 - 1)) return false;
            int walls = 0;
            for (int y = 0; y < Constant.NGRID; y++) if (maze.isWall(x, y)) walls++;
            return walls >= Constant.NGRID - 2;
        }

        // 空いている祭壇の上に乗ったら、宝石のはめ込み方を教える
        private void tellAltarHint()
        {
            Altar altar = entitylist.OfType<Altar>().FirstOrDefault(a => a.xpos == hero.xpos && a.ypos == hero.ypos);
            if (altar == null || altar.embeddedGem != null) return;
            Lang.WriteLine("台座には宝石をはめるくぼみがある。（持ち物の一覧で宝石を選び、u ではめ込む）");
        }

        public void ctrlUp()
        {
            heroStep("↑");
        }

        public void ctrlLeft()
        {
            heroStep("←");
        }

        public void ctrlRight()
        {
            heroStep("→");
        }

        public void ctrlDown()
        {
            heroStep("↓");
        }

        public void ctrlStairDown()
        {
            // Hero が > の上にいるか確認
            bool onStair = false;
            foreach (Entity e in entitylist)
            {
                if (e.xpos == hero.xpos && e.ypos == hero.ypos && e.graph == '>')
                { onStair = true; break; }
            }
            if (!onStair) return;
            if (floor == PhaeaciaFloor) { boardShip(); return; }        // 9階の > は、故郷への船
            CombatLog.AddSound(Sfx.StairsDown);

            // 3階: 助け出した Satyr が近くにいれば、ここで別れてお礼をくれる
            CaptiveSatyr captive = entitylist.OfType<CaptiveSatyr>().FirstOrDefault(c => c.rescued && !c.delivered && c.hit > 0 &&
                Math.Abs(c.xpos - hero.xpos) + Math.Abs(c.ypos - hero.ypos) <= 3);
            if (captive != null)
            {
                captive.delivered = true;
                hero.gold += CaptiveSatyr.RewardGold;
                Potion potion = Potion.CreateHealing(maze);
                potion.graph = ' ';
                hero.itemlist.Add(new Item(potion));
                Lang.WriteLine("{0}：「ここまで来れば大丈夫。ありがとう！ これはお礼だよ」（金貨{1}枚と Healing Potion をもらった）", captive.name, CaptiveSatyr.RewardGold);
                CombatLog.AddGive(captive, hero, potion, CaptiveSatyr.RewardGold);
                captive.leaveBelongings(maze, floor, entitylist);       // 持ち物ごと消えないように
                entitylist.Remove(captive);
            }

            // 現フロアを保存（> 座標を戻り先に）
            leaveDazedCompanions();
            saveCurrentFloor(hero.xpos, hero.ypos);
            floor++;

            if (savedFloors.ContainsKey(floor))
            {
                // 既訪問フロアを復元（< 階段の位置に着地）
                FloorState saved = savedFloors[floor];
                maze       = saved.maze;
                entitylist = saved.entitylist;
                int hx = hero.xpos, hy = hero.ypos; // fallback
                foreach (Entity e in entitylist)
                    if (e.graph == '<') { hx = e.xpos; hy = e.ypos; break; }
                hero.xpos = hx;
                hero.ypos = hy;
                ensurePartyInEntitylist();
                reactivateCompanionsOnCurrentFloor();
                foreach (Entity c in companions)
                {
                    if (c is Companion comp && comp.isInactive) continue; // 別フロアは触らない
                    placeCompanionNearHero(c);
                }
                newvision();
            }
            else
            {
                // 未訪問フロア：新規生成
                generateNewFloor();
            }
            syncRaft();         // 8階の海から9階へ着いたら、筏から降ろす
            arriveOnFloor();
        }

        public void ctrlStairUp()
        {
            // Hero が < の上にいるか確認
            bool onStairUp = false;
            foreach (Entity e in entitylist)
            {
                if (e.xpos == hero.xpos && e.ypos == hero.ypos && e.graph == '<')
                { onStairUp = true; break; }
            }
            if (!onStairUp) return;
            if (floor <= 1) return;
            CombatLog.AddSound(Sfx.StairsUp);

            // 現フロアを保存
            leaveDazedCompanions();
            saveCurrentFloor(hero.xpos, hero.ypos);
            floor--;

            // 一つ上の階がまだ無い（Debug のワープで飛ばした階）なら、ここで作って > の上に立つ
            if (!savedFloors.ContainsKey(floor))
            {
                generateNewFloor();
                // 4階は下り階段を隠しているが、下の階から上ってきたのだから、その階段は出しておく
                if (floor == 4 && gemQuest.hiddenStair)
                {
                    Stair stair = new Stair(maze);
                    stair.xpos = gemQuest.stairX;
                    stair.ypos = gemQuest.stairY;
                    entitylist.Add(stair);
                    gemQuest.hiddenStair = false;
                }
                foreach (Entity e in entitylist)
                    if (e.graph == '>') { hero.xpos = e.xpos; hero.ypos = e.ypos; break; }
                foreach (Entity c in companions)
                {
                    if (c is Companion comp && comp.isInactive) continue; // 別フロアは触らない
                    placeCompanionNearHero(c);
                }
                newvision();
                arriveOnFloor();
                return;
            }

            // 一つ上の階を復元（> 階段の位置に着地）
            FloorState prev = savedFloors[floor];
            maze       = prev.maze;
            entitylist = prev.entitylist;
            hero.xpos  = prev.stairX;
            hero.ypos  = prev.stairY;

            ensurePartyInEntitylist();
            reactivateCompanionsOnCurrentFloor();
            foreach (Entity c in companions)
            {
                if (c is Companion comp && comp.isInactive) continue; // 別フロアは触らない
                placeCompanionNearHero(c);
            }
            syncRaft();         // 8階へ戻ったときは海の上なので、すぐ同じ筏に乗せる
            newvision();
            arriveOnFloor();
        }

#if DEBUG
        // デバッグ用（Debug ビルドのみ）: 現在地を保存し、指定フロアへ直接ワープする
        public void ctrlDebugWarp(int targetFloor)
        {
            if (targetFloor == floor) return;

            saveCurrentFloor(hero.xpos, hero.ypos);

            if (savedFloors.ContainsKey(targetFloor))
            {
                restoreFloor(targetFloor, hero.xpos, hero.ypos);
            }
            else
            {
                floor = targetFloor;
                generateNewFloor();
            }
            arriveOnFloor();
        }
#endif

        public void ctrlUse(int index)
        {
            Item item = hero.itemlist[index];

            // 宝石を選んでいて、Heroが祭壇の上にいる場合は嵌め込みを試みる
            if (item.entity is Gem gem)
            {
                Altar altar = entitylist.OfType<Altar>().FirstOrDefault(
                    a => a.xpos == hero.xpos && a.ypos == hero.ypos);
                if (altar != null)
                {
                    tryEmbedGem(gem, altar, hero, index);
                    return;
                }
            }

            item.use(hero);
            if (item.num == 0) hero.itemlist.RemoveAt(index);
        }

        // 宝石を祭壇に嵌め込む（Hero用）
        private void tryEmbedGem(Gem gem, Altar altar, Entity user, int itemIndex)
        {
            if (altar.embeddedGem != null)
            {
                Lang.WriteLine("この祭壇にはすでに宝石が嵌まっている");
                CombatLog.AddEmbed(user, gem, altar, false);
                return;
            }
            if (!gem.isLarge || gem.ability == Gem.GemAbility.None || gem.ability != altar.season)
            {
                Lang.WriteLine("…何も起きなかった");
                CombatLog.AddEmbed(user, gem, altar, false);
                return;
            }
            altar.embeddedGem = gem;
            user.itemlist.RemoveAt(itemIndex);
            gem.revealByEffect();
            Lang.WriteLine("{0} を祭壇に嵌め込んだ！", gem.name);
            CombatLog.AddEmbed(user, gem, altar, true);
        }

        public void ctrlDrop(int index)
        {
            if (hero.itemlist[index].drop(hero) == false) return; // 数を1個減らす

            // Potion などでは、entity は1個にまとまってしまっている。
            // entity をコピーしてから、entitylist に置く必要がある。
            Entity e = hero.itemlist[index].entity.Clone();
            e.xpos = hero.xpos;
            e.ypos = hero.ypos;
            e.graph = e.graphOrig;
            if (e is Weapon w && w.isPickaxe) w.putDown = true;     // 自分で置いたつるはしは、Companion が拾って持ってこない
            entitylist.Add(e);

            if (hero.itemlist[index].num == 0) hero.itemlist.RemoveAt(index);
        }

        public void ctrlWield(int index)
        {
            hero.itemlist[index].wield(hero);

            if (hero.itemlist[index].num == 0)
            {
                hero.itemlist.RemoveAt(index);
            }
        }

        public void ctrlTakeOffWeapon()
        {
            hero.takeOffWeapon();
        }

        public void ctrlWear(int index)
        {
            hero.itemlist[index].wear(hero);

            if (hero.itemlist[index].num == 0)
            {
                hero.itemlist.RemoveAt(index);
            }
        }

        public void ctrlTakeOffArmor()
        {
            hero.takeOffArmor();
        }

        // 今のゲームをセーブデータ一式にまとめる・セーブデータ一式から戻す。ブラウザ版（Web/SaveCodec.cs）も使う
        internal SaveData toSaveData()
        {
            return new SaveData
            {
                maze            = maze,
                floor           = floor,
                hero            = hero,
                companions      = companions,
                entitylist      = entitylist,
                savedFloors     = savedFloors,
                gemQuest        = gemQuest,
                turnCounter     = turnCounter,
                polyphemusQuest = polyphemusQuest,
                straitQuest     = straitQuest,
                underworldQuest = underworldQuest,
                calypsoQuest    = calypsoQuest,
                phaeaciaQuest   = phaeaciaQuest,
                ithacaQuest     = ithacaQuest,
                potionDefs      = Potion.ExportDefs(),
                scrollDefs      = Scroll.ExportDefs(),
            };
        }

        internal void restore(SaveData sd)
        {
            takeFrom(sd);
            afterLoad(sd);
        }

        private void takeFrom(SaveData sd)
        {
            maze            = sd.maze;
            floor           = sd.floor;
            hero            = sd.hero;
            companions      = sd.companions;
            entitylist      = sd.entitylist;
            savedFloors     = sd.savedFloors;
            gemQuest        = sd.gemQuest;
            turnCounter     = sd.turnCounter;
            polyphemusQuest = sd.polyphemusQuest;
            straitQuest     = sd.straitQuest;
            underworldQuest = sd.underworldQuest;
            calypsoQuest    = sd.calypsoQuest ?? new CalypsoQuest();     // 8階ができる前のセーブ
            phaeaciaQuest   = sd.phaeaciaQuest ?? new PhaeaciaQuest();   // 9階ができる前のセーブ
            ithacaQuest     = sd.ithacaQuest ?? new IthacaQuest();       // 10階ができる前のセーブ
        }

        // 読み込んだあとの後始末。sdata は、旧形式のセーブなら null
        private void afterLoad(SaveData sdata)
        {
            renameOldThings();

            // Potion・Scroll のラベルと効果の対応・識別を戻す。古いセーブ（対応表がない）なら、セーブにある物から拾い直す
            if (sdata != null && sdata.potionDefs != null) Potion.ImportDefs(sdata.potionDefs);
            else Potion.RebuildFrom(allSavedThings().OfType<Potion>());
            if (sdata != null && sdata.scrollDefs != null) Scroll.ImportDefs(sdata.scrollDefs);
            else Scroll.RebuildFrom(allSavedThings().OfType<Scroll>());

            // 他フロアのリストに残った Hero・Companion のコピー（旧形式のセーブで発生）を取り除く
            removeStalePartyCopies();

            // 以前の不具合で、持ち物や床の一覧に同じ物が2回入っていることがある。1つにまとめる
            removeDuplicateThings();

            // 以前の不具合で消えた大きな原石を置き直す（ないと4階の下り階段が現れない）
            restoreLostGems();

            // Companion の非シリアライズフィールドを再初期化
            foreach (Entity c in companions)
            {
                if (c is Companion comp) comp.ensureTransients();
            }

            // 魔法エフェクトをリセット
            magicEffects.Clear();

            // 視界を現在のHero・Companion位置で更新
            newvision();
        }

        public void ctrlSave()
        {
            try
            {
                using (Stream stream = File.Create("roguelike.bin"))
                {
                    BinaryFormatter formatter = new BinaryFormatter();
                    formatter.Serialize(stream, toSaveData());
                }
            }
            catch (System.IO.IOException ex)
            {
                Lang.WriteLine("ファイルを開けませんでした");
                Console.WriteLine(ex.Message);
            }
            catch (System.UnauthorizedAccessException ex)
            {
                Lang.WriteLine("ファイルの書き込み権限がありません");
                Console.WriteLine(ex.Message);
            }
        }

        public void ctrlLoad()
        {
            try{
                using (Stream stream = File.OpenRead("roguelike.bin"))
                {
                    BinaryFormatter formatter = new BinaryFormatter { Binder = new OldNameBinder() };

                    object first = formatter.Deserialize(stream);
                    if (first is SaveData sd) takeFrom(sd);
                    else
                    {
                        loadOldFormat((MazeDist)first, formatter, stream);
                    }

                    afterLoad(first as SaveData);
                }
            }
            catch (System.IO.IOException ex)
            {
                Lang.WriteLine("ファイルを開けませんでした");
                Console.WriteLine(ex.Message);
            }
            catch (System.UnauthorizedAccessException ex)
            {
                Lang.WriteLine("ファイルの読み込み権限がありません");
                Console.WriteLine(ex.Message);
            }
            catch (System.Runtime.Serialization.SerializationException ex)
            {
                Lang.WriteLine("セーブデータの形式が古いため読み込めません（新規ゲームを開始してください）");
                Console.WriteLine(ex.Message);
            }
        }

        // 持ち物と床の一覧で、同じ物（同じ参照）が2回入っていれば1つにまとめる。
        // 以前は、敵が拾ったターンに倒されると、その物が床に2つ並び、拾うと持ち物に2回入っていた
        private void removeDuplicateThings()
        {
            var lists = new List<List<Entity>> { entitylist };
            if (savedFloors != null) foreach (FloorState fs in savedFloors.Values) lists.Add(fs.entitylist);
            foreach (List<Entity> list in lists.Where(x => x != null).Distinct())
            {
                var seen = new HashSet<Entity>();
                list.RemoveAll(e => !seen.Add(e));
            }
            foreach (Entity holder in allSavedThings().Where(e => e != null && e.itemlist != null).Distinct().ToList())
            {
                var seen = new HashSet<Entity>();
                holder.itemlist.RemoveAll(it => it.entity != null && !seen.Add(it.entity));
            }
        }

        // もう行った階にあったはずの大きな原石が、床にも、誰の持ち物にも、祭壇にもなければ、その階に置き直す。
        // 以前は、助けた Satyr が持ったまま去る、食べられた死体ごと消える、ということがあった
        private void restoreLostGems()
        {
            if (gemQuest == null || gemQuest.IsCompleted || floor == IthacaFloor) return;      // 10階からは戻れない
            restoreLostGem(2, Gem.GemAbility.Heal,      gemQuest.roseQuartzEmbedded, Gem.CreateLargeRoseQuartz);
            restoreLostGem(3, Gem.GemAbility.Barrier,   gemQuest.sapphireEmbedded,   Gem.CreateLargeSapphire);
            restoreLostGem(4, Gem.GemAbility.TimeStop,  gemQuest.amberEmbedded,      Gem.CreateLargeAmber);
            restoreLostGem(4, Gem.GemAbility.CritBoost, gemQuest.aquamarineEmbedded, Gem.CreateLargeAquamarine);
        }

        private void restoreLostGem(int home, Gem.GemAbility ability, bool embedded, Func<MazeAlgo, Gem> create)
        {
            if (embedded) return;
            FloorState saved = null;
            if (floor != home && (savedFloors == null || !savedFloors.TryGetValue(home, out saved))) return;    // まだ行っていない
            if (allSavedThings().Any(e => (e is Gem g && g.isLarge && g.ability == ability) ||
                                          (e is Altar a && a.embeddedGem != null && a.embeddedGem.ability == ability))) return;

            MazeAlgo homeMaze = saved == null ? maze : saved.maze;
            List<Entity> things = saved == null ? entitylist : saved.entitylist;
            // 2・3階は下り階段の近く、4階は（下り階段がまだないので）上り階段の近く
            Entity stair = things.FirstOrDefault(e => e.graph == (home == 4 ? '<' : '>')) ?? things.FirstOrDefault(e => e.graph == '<' || e.graph == '>');
            if (stair == null) return;
            int[] cell = freeCellNear(homeMaze, things, stair.xpos, stair.ypos);
            Gem gem = create(homeMaze);
            gem.xpos = cell[0];
            gem.ypos = cell[1];
            things.Add(gem);
            Lang.WriteLine("なくなっていた{0}が、地下{1}階の階段の近くに戻ってきた", gem.name, home);
        }

        // (x, y) から歩いて一番近い、何もないマス（なければ (x, y)）
        private static int[] freeCellNear(MazeAlgo m, List<Entity> things, int x, int y)
        {
            var seen = new bool[Constant.NGRID, Constant.NGRID];
            var queue = new Queue<int[]>();
            queue.Enqueue(new int[] { x, y });
            seen[x, y] = true;
            while (queue.Count > 0)
            {
                int[] p = queue.Dequeue();
                if (!things.Any(e => e.xpos == p[0] && e.ypos == p[1])) return p;
                foreach (int[] d in new[] { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } })
                {
                    int nx = p[0] + d[0], ny = p[1] + d[1];
                    if (nx < 0 || ny < 0 || nx >= Constant.NGRID || ny >= Constant.NGRID || seen[nx, ny] || m.isBlocked(nx, ny) || m.isPit(nx, ny)) continue;
                    seen[nx, ny] = true;
                    queue.Enqueue(new int[] { nx, ny });
                }
            }
            return new int[] { x, y };
        }

        // 前の名前で保存された者・物を、今の名前にする（前の名前 → 今の名前）
        private static readonly Dictionary<string, string> OldNames = new Dictionary<string, string> {
            { "Hobbit", "Satyr" }, { "Bilbo", "Silenos" }, { "Frodo", "Komos" }, { "Samwise", "Dorkis" }, { "Merry", "Simos" },
            { "Pippin", "Skirtos" }, { "Lobelia", "Terpon" }, { "Fatty", "Briakos" }, { "Ice Jerry", "Ice Jelly" },
        };
        private void renameOldThings()
        {
            foreach (Entity e in allSavedThings())
            {
                if (e is Weapon w)
                {
                    if (w.engraveName == "Sting") w.engraveName = "Kerkis";
                    if (w.name.EndsWith("Vopal Weapon")) w.name = "Vorpal Weapon";
                }
                else if (e != null && e.name != null && OldNames.TryGetValue(e.name, out string now)) e.name = now;
            }
        }

        // セーブにある物すべて（今の階と保存済みの階の床、生き物の持ち物、Hero・Companion の持ち物）
        private IEnumerable<Entity> allSavedThings()
        {
            var lists = new List<List<Entity>> { entitylist };
            if (savedFloors != null) foreach (FloorState fs in savedFloors.Values) lists.Add(fs.entitylist);
            var holders = new List<Entity> { hero };
            if (companions != null) holders.AddRange(companions);
            foreach (List<Entity> list in lists)
                if (list != null) holders.AddRange(list);
            foreach (Entity e in holders)
            {
                if (e == null) continue;
                yield return e;
                if (e.itemlist != null) foreach (Item it in e.itemlist) yield return it.entity;
            }
        }

        // 旧形式のセーブ（各データを別々に Serialize していた）の残りを読み込む
        private void loadOldFormat(MazeDist loadedMaze, BinaryFormatter formatter, Stream stream)
        {
            maze = loadedMaze;
            calypsoQuest = new CalypsoQuest();
            phaeaciaQuest = new PhaeaciaQuest();
            ithacaQuest = new IthacaQuest();
            floor = (int)formatter.Deserialize(stream);
            entitylist = (List<Entity>)formatter.Deserialize(stream);
            hero = entitylist[0];
            savedFloors = (Dictionary<int, FloorState>)formatter.Deserialize(stream);

            // 宝石クエスト・ターンカウンター（旧セーブには存在しない場合あり）
            try
            {
                gemQuest         = (GemQuest)formatter.Deserialize(stream);
                turnCounter      = (int)formatter.Deserialize(stream);
                polyphemusQuest  = (PolyphemusQuest)formatter.Deserialize(stream);
                straitQuest      = (StraitQuest)formatter.Deserialize(stream);
                underworldQuest  = (UnderworldQuest)formatter.Deserialize(stream);
            }
            catch
            {
                gemQuest        = new GemQuest();
                turnCounter     = 0;
                polyphemusQuest = new PolyphemusQuest();
                straitQuest     = new StraitQuest();
                underworldQuest = new UnderworldQuest();
            }

            // companions リストを entitylist から再構築。
            // 別フロアに落下中の Companion は現フロアにいないので、他フロアのリストから拾う
            companions = entitylist.Where(e => e.isCompanion).ToList();
            foreach (FloorState fs in savedFloors.Values)
                foreach (Entity e in fs.entitylist)
                    if (e is Companion fallen && fallen.isInactive && !companions.Contains(fallen) && companions.Count < 2)
                        companions.Add(fallen);
        }

        // 他フロアのリストに入っている「本物ではない」Hero・Companion（旧形式のセーブで生じたコピー）を取り除く
        private void removeStalePartyCopies()
        {
            foreach (FloorState fs in savedFloors.Values)
                fs.entitylist.RemoveAll(e => e.isPartyMember && e != hero && !companions.Contains(e));
        }

        // 保存済みフロアへ戻ったとき、本物の Hero と行動中の Companion が entitylist にいることを保証する
        private void ensurePartyInEntitylist()
        {
            if (!entitylist.Contains(hero)) entitylist.Insert(0, hero);
            foreach (Entity c in companions)
            {
                if (c is Companion comp && comp.isInactive) continue;
                if (!entitylist.Contains(c)) entitylist.Add(c);
            }
        }

    }
}
