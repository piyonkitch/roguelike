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
using System.Drawing;
using System.Linq;
using System.Runtime.Serialization;

namespace Maze
{
    //
    // 8階「カリュプソーの島」（原作『オデュッセイア』第5歌）。
    // 西が島（いつもの迷路）、中ほどに砂浜、東が海。木材4本と帆布を浜へ運ぶと筏ができて、海へ出られる。
    // 敵はいないが、長居をすると年月が過ぎ、10階（イタケー）の求婚者が増える。
    // 地形（海・浜・川の口）は MazeDist、ここには登場する者・物と、Logic のうち8階だけの処理を置く
    //

    // カリュプソー。戦わない海のニンフ（graph '&' は Teiresias と同じ「高位存在」の記号）
    [Serializable]
    class Calypso : Entity
    {
        public Calypso(MazeAlgo maze) : base(maze)
        {
            name = "Calypso";
            graph = graphOrig = '&';
            hit = hitmax = 10;
            strength = strengthmax = 0;
            toughness = 0;
        }

        public override bool isNonHostile { get { return true; } }
        public override Color mapColor { get { return Color.DarkGreen; } }
    }

    // 神々の使いヘルメース。戦闘ビューの場面に出るだけで、地図には置かない（entitylist に入れない）
    [Serializable]
    class Hermes : Entity
    {
        public Hermes(MazeAlgo maze) : base(maze)
        {
            name = "Hermes";
            graph = graphOrig = '&';
            hit = hitmax = 10;
            strength = strengthmax = 0;
            toughness = 0;
        }

        public override bool isNonHostile { get { return true; } }
    }

    // 筏の材料（木材・帆布）。graph '(' は NetHack の「道具」の記号。拾うのはパーティーだけ（Entity.tryMove()）
    [Serializable]
    class RaftPart : Entity
    {
        public RaftPart(MazeAlgo maze) : base(maze)
        {
            graph = graphOrig = '(';
            hit = hitmax = 1;
        }

        public override void pickup(Entity user)
        {
            user.itemlist.Add(new Item(this));
            if (!user.suppressConsole) Console.WriteLine("{0} は {1} を拾った", user.name, name);
        }
    }

    [Serializable]
    class Timber : RaftPart
    {
        public Timber(MazeAlgo maze) : base(maze) { name = "木材"; }
        public override Color mapColor { get { return Color.SaddleBrown; } }
    }

    [Serializable]
    class SailCloth : RaftPart
    {
        public SailCloth(MazeAlgo maze) : base(maze) { name = "帆布"; }
        public override Color mapColor { get { return Color.SlateGray; } }     // 白は地図の地の色にまぎれる
    }

    // アンブロシア（神々の食べ物）。HP が満タンになり最大 HP も増えるが、一気に2年が過ぎる
    [Serializable]
    class Ambrosia : Entity
    {
        public const int HitUp = 5, Years = 2;
        // 食べて過ぎた年数。次の Logic.tick() が CalypsoQuest に足す（食べた者から Logic は見えないため）
        internal static int yearsEaten;

        public Ambrosia(MazeAlgo maze) : base(maze)
        {
            name = "アンブロシア";
            graph = graphOrig = '%';
            hit = hitmax = 1;
        }

        public override void pickup(Entity user)
        {
            user.itemlist.Add(new Item(this));
            if (!user.suppressConsole) Console.WriteLine("{0} は {1} を拾った", user.name, name);
        }

        public override bool isUsable() { return true; }

        public override void use(Entity user)
        {
            CombatLog.SetUseEffect(user, UseEffect.Ambrosia, true);
            user.hitmax += HitUp;
            user.hit = user.hitmax;
            yearsEaten += Years;
            Console.WriteLine("神々の食べ物だ…力が満ちて、{0} の最大 HP が {1} 増えた。だが、時のたつのを忘れてしまう…", user.name, HitUp);
        }
    }

    // 8階のクエストの進み具合
    [Serializable]
    class CalypsoQuest
    {
        public const int TimberNeeded = 4, MaxYears = 7, TurnsPerYear = 60, SongFromYear = 3, HermesYear = 1;

        public bool triggered;      // 島に着いた
        public bool met;            // カリュプソーに会い、帆布とアンブロシアをもらった
        public int timber;          // 浜に運んだ木材の数
        public bool sail;           // 帆布を浜に運んだ
        public bool launched;       // 初めて海へ出た
        public bool completed;      // 海を渡り切った
        public int years;           // 島で過ぎた年数（10階の求婚者の数に使う）
        public int stayTurns;       // 今の年に入ってからのターン数
        public int songCountdown;   // 次にカリュプソーが歌うまでのターン数
        public bool nextTo;         // 前のターンもカリュプソーの隣にいた（同じ話を繰り返さないため）
        public int waveCountdown;   // 次の大波までのターン数（2 で予告、0 で大波）
        public bool waveFromWest;   // 予告した大波の向き
        [OptionalField] public bool asked;      // カリュプソーに「残ってほしい」と誘われた（後から足した項目）
        [OptionalField] public bool hermes;     // ヘルメースがゼウスの命令を伝えに来た（同上）
    }

    // 海の大波から逃れられる所か
    static class SeaStorm
    {
        public const int ShelterRange = 2;      // 波が来る側の、この距離までに岩があれば、陰に入っている

        // 波の来る側に岩があるか。dx は波の進む向き（+1 なら東へ）
        public static bool IsSheltered(MazeAlgo maze, int x, int y, int dx)
        {
            for (int k = 1; k <= ShelterRange; k++)
            {
                int sx = x - dx * k;
                if (sx < 0 || sx >= Constant.NGRID) return false;
                if (!maze.isSea(sx, y)) return true;     // 岩（島のそばでは、島そのもの）
            }
            return false;
        }

        // 大波が来ても流されない所か（陸・川の口・岩の陰）
        public static bool IsSafe(MazeAlgo maze, int x, int y, int dx)
        {
            return !maze.isSea(x, y) || maze.isCalm(x, y) || IsSheltered(maze, x, y, dx);
        }
    }

    partial class Logic
    {
        public const int LastFloor = 10;            // 今ある一番下の階
        const int IsleFloor = 8;
        const int SeaX = 13;                        // ここから東が海。1つ西の列が砂浜
        const int IsleArrivalX = 5;                 // 島に着く場所は、この列より西
        const int IsleRegen = 50;                   // 島にいる間の自然回復（%）
        const int StormDamage = 5;                  // 大波で岩に叩きつけられたときのダメージ（筏の全員）
        const int WashDamage = 2;                   // 大波に流されただけのときのダメージ（同上）
        public CalypsoQuest calypsoQuest = new CalypsoQuest();
        private bool isleValid;                     // 8階に必要な物をすべて置けた（isMazeAcceptable() で見る）

        // (sx,sy) から各マスまで歩いて何歩か（行けなければ -1）。穴と、blocked にいる者のマスは通らない
        private int[,] stepsFrom(int sx, int sy, Func<Entity, bool> blocked = null)
        {
            int N = Constant.NGRID;
            int[,] d = new int[N, N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) d[x, y] = -1;
            bool[,] shut = new bool[N, N];
            if (blocked != null) foreach (Entity e in entitylist) if (blocked(e)) shut[e.xpos, e.ypos] = true;
            var q = new Queue<int[]>();
            d[sx, sy] = 0; q.Enqueue(new[] { sx, sy });
            while (q.Count > 0)
            {
                int[] p = q.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    int x = p[0] + (i == 0 ? 1 : i == 1 ? -1 : 0), y = p[1] + (i == 2 ? 1 : i == 3 ? -1 : 0);
                    if (x < 0 || y < 0 || x >= N || y >= N || d[x, y] >= 0 || shut[x, y]) continue;
                    if (maze.isBlocked(x, y) || maze.isPit(x, y)) continue;
                    d[x, y] = d[p[0], p[1]] + 1;
                    q.Enqueue(new[] { x, y });
                }
            }
            return d;
        }

        private static List<int[]> cellsWhere(Func<int, int, bool> ok)
        {
            var list = new List<int[]>();
            for (int y = 0; y < Constant.NGRID; y++) for (int x = 0; x < Constant.NGRID; x++) if (ok(x, y)) list.Add(new[] { x, y });
            return list;
        }

        // ── 地図 ──

        // 8階の地形を作る（Hero や物を置く前に呼ぶ）: 東側の壁を片づけて海にし、岩を散らす。
        // 岩は、海のほとんどの場所から2歩以内に、どちら向きの波でも陰に入れるように置く
        private void carveIsle()
        {
            int N = Constant.NGRID;
            Random rnd = Rng.Create();
            int mouth = rnd.Next(2, N - 2);
            maze.makeSea(SeaX, mouth);
            for (int y = 0; y < N; y++) maze.setWall(SeaX - 1, y, false);
            for (int tries = 0; tries < 300; tries++)
            {
                for (int y = 0; y < N; y++) for (int x = SeaX; x < N; x++) maze.setWall(x, y, false);
                for (int i = 0, n = rnd.Next(20, 25); i < n; i++)
                {
                    int x = rnd.Next(SeaX + 1, N), y = rnd.Next(N);     // 浜のすぐ前の列には置かない
                    if (!maze.isCalm(x, y)) maze.setWall(x, y, true);
                }
                if (seaIsFair(mouth)) return;
            }
        }

        // 海を渡れて、ほとんどの場所から2歩以内に陰（か川の口・浜）へ入れるか
        private bool seaIsFair(int mouth)
        {
            int N = Constant.NGRID, open = 0, good = 0;
            List<int[]> sea = cellsWhere((x, y) => maze.isSea(x, y));
            var from = new Queue<int[]>();
            bool[,] seen = new bool[N, N];
            seen[N - 1, mouth] = true; from.Enqueue(new[] { N - 1, mouth });
            int reached = 0;
            while (from.Count > 0)
            {
                int[] p = from.Dequeue(); reached++;
                foreach (int[] d in new[] { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } })
                {
                    int x = p[0] + d[0], y = p[1] + d[1];
                    if (x < SeaX || y < 0 || x >= N || y >= N || seen[x, y] || maze.isWall(x, y)) continue;
                    seen[x, y] = true; from.Enqueue(new[] { x, y });
                }
            }
            if (reached < sea.Count) return false;      // 岩に囲まれた海がある
            foreach (int[] p in sea)
            {
                if (maze.isCalm(p[0], p[1])) continue;
                foreach (int dx in new[] { -1, 1 })
                {
                    open++;
                    bool safe = false;
                    for (int oy = -2; oy <= 2 && !safe; oy++)
                        for (int ox = -2 + Math.Abs(oy); ox <= 2 - Math.Abs(oy) && !safe; ox++)
                        {
                            int x = p[0] + ox, y = p[1] + oy;
                            if (x < 0 || y < 0 || x >= N || y >= N || maze.isWall(x, y)) continue;
                            safe = SeaStorm.IsSafe(maze, x, y, dx);
                        }
                    if (safe) good++;
                }
            }
            return good >= open * 0.95;
        }

        // カリュプソー・木材・下り階段を置く。どれにも、カリュプソーのマスを通らずに行けるようにする
        private void placeIsle()
        {
            isleValid = false;
            Random rnd = Rng.Create();
            int[,] all = stepsFrom(hero.xpos, hero.ypos);
            Func<int, int, bool> free = (x, y) => !entitylist.Any(e => e.xpos == x && e.ypos == y);

            List<int[]> homes = cellsWhere((x, y) => x < SeaX - 2 && all[x, y] >= 7 && free(x, y));
            if (homes.Count == 0) return;
            int[] home = homes[rnd.Next(homes.Count)];
            Calypso calypso = new Calypso(maze) { xpos = home[0], ypos = home[1] };
            entitylist.Add(calypso);

            int[,] d = stepsFrom(hero.xpos, hero.ypos, e => e is Calypso);
            if (d[SeaX - 1, 0] < 0) return;             // 浜は一続きなので、1マス見れば足りる
            var logs = new List<int[]>();
            List<int[]> cells = cellsWhere((x, y) => x < SeaX - 1 && d[x, y] >= 4 && free(x, y)).OrderBy(c => rnd.Next()).ToList();
            foreach (int[] c in cells)
            {
                if (logs.Any(l => Math.Abs(l[0] - c[0]) + Math.Abs(l[1] - c[1]) < 5)) continue;   // 島じゅうに散らす
                logs.Add(c);
                if (logs.Count == CalypsoQuest.TimberNeeded) break;
            }
            if (logs.Count < CalypsoQuest.TimberNeeded) return;
            foreach (int[] c in logs) entitylist.Add(new Timber(maze) { xpos = c[0], ypos = c[1] });

            entitylist.Add(new Stair(maze) { xpos = maze.mouthX, ypos = maze.mouthY });
            isleValid = true;
        }

        // ── 7階の下り階段 ──

        // テイレシアスに会ったあと、故郷への道（下り階段）を開く。すでに会っているセーブでも、7階にいれば現れる
        private void openWayHome()
        {
            if (entitylist.Any(e => e.graph == '>')) return;
            // 道をふさぐ、動かない相手（テイレシアス・降参したキルケー・エルペーノール）を通らずに行ける所から選ぶ
            int[,] d = stepsFrom(hero.xpos, hero.ypos, e => e.isNonHostile && e.hit > 0 && !(e is GorgonHead) && !(e is CirceBeast));
            List<int[]> cells = cellsWhere((x, y) => d[x, y] > 0 && !entitylist.Any(e => e.xpos == x && e.ypos == y && e.graph != ' '));
            if (cells.Count == 0) return;               // 次のターンにまた探す
            List<int[]> far = cells.Where(c => d[c[0], c[1]] >= 12).ToList();
            int[] at = far.Count > 0 ? far[waveRnd.Next(far.Count)] : cells.OrderByDescending(c => d[c[0], c[1]]).First();
            entitylist.Add(new Stair(maze) { xpos = at[0], ypos = at[1] });
            maze.Visible(at[0], at[1]);                 // 地図に > が出る
            Console.WriteLine("故郷への道が開けた！ {0}のほうに、下り階段が現れた", directionName(at[0] - hero.xpos, at[1] - hero.ypos));
        }

        private static string directionName(int dx, int dy)
        {
            string ns = dy < 0 ? "北" : "南", ew = dx < 0 ? "西" : "東";
            if (Math.Abs(dx) > Math.Abs(dy) * 2) return ew;
            if (Math.Abs(dy) > Math.Abs(dx) * 2) return ns;
            return ns + ew;
        }

        // ── 毎ターンの処理 ──

        private bool isActiveParty(Entity e)
        {
            return e.isPartyMember && e.hit > 0 && !(e is Companion c && c.isInactive);
        }

        // 生き物が動く前: 島での回復の速さと、筏の乗り降り
        private void prepareIsleTurn()
        {
            bool ashore = floor == IsleFloor && !maze.isSea(hero.xpos, hero.ypos);
            Entity.partyRegen = ashore ? IsleRegen : Entity.NormalRegen;
            syncRaft();
        }

        // 筏は1つなので、Hero が海の上にいる間、Companion は全員同じ筏に乗り（onRaft）、Hero と同じマスにいる。
        // 陸に戻ったら Hero の近くに降ろす。Companion が自分で海に入ることはない（Entity.tryMove()・Companion.shut()）
        private void syncRaft()
        {
            bool atSea = floor == IsleFloor && maze.isSea(hero.xpos, hero.ypos);
            var boarded = new List<string>();
            foreach (Companion c in companions.OfType<Companion>())
            {
                if (c.isInactive || c.hit <= 0) { c.onRaft = false; continue; }
                if (atSea)
                {
                    if (!c.onRaft) boarded.Add(c.name);
                    c.onRaft = true;
                    c.xpos = hero.xpos;
                    c.ypos = hero.ypos;
                }
                else if (c.onRaft || (floor == IsleFloor && maze.isSea(c.xpos, c.ypos)))
                {
                    c.onRaft = false;
                    if (floor == IsleFloor) placeCompanionNearHero(c);      // 階を移ったときは、移る処理が置く
                }
            }
            if (boarded.Count > 0) Console.WriteLine("{0} も筏に乗り込んだ", string.Join(" と ", boarded));
        }

        private void updateCalypsoQuest()
        {
            CalypsoQuest q = calypsoQuest;
            if (Ambrosia.yearsEaten > 0)
            {
                int eaten = Ambrosia.yearsEaten;
                Ambrosia.yearsEaten = 0;
                passYears(eaten);
            }
            if (floor != IsleFloor) return;

            tellAboutIsle();
            if (!meetCalypso()) sendHermes();       // カリュプソーと話したターンは待つ（場面が重ならないように）
            bringRaftParts();
            if (q.completed) return;

            if (maze.isSea(hero.xpos, hero.ypos))
            {
                if (!q.launched)
                {
                    q.launched = true;
                    Console.WriteLine("帆を上げ、東の海へ漕ぎ出した！ 川の口（>）を目指そう。");
                    if (polyphemusQuest.poseidonWrath)
                        Console.WriteLine("黒い雲が湧いてきた。海神ポセイドンが嵐を起こそうとしている…！（波が来る側に岩があれば、陰に入ってよけられる）");
                    else
                        Console.WriteLine("海は鏡のように静かだ。");
                }
                if (entitylist.Any(e => e.graph == '>' && e.xpos == hero.xpos && e.ypos == hero.ypos))
                {
                    q.completed = true;
                    Console.WriteLine("★ 海を渡り、波の静かな川の口にたどり着いた！ クエスト達成！ ★");
                }
                return;
            }

            // 島で年月が過ぎる（海の上では過ぎない）
            if (q.years < CalypsoQuest.MaxYears && ++q.stayTurns >= CalypsoQuest.TurnsPerYear)
            {
                q.stayTurns = 0;
                passYears(1);
            }
            singCalypso();
        }

        private void tellAboutIsle()
        {
            if (calypsoQuest.triggered) return;
            calypsoQuest.triggered = true;
            Console.WriteLine("ここはカリュプソーの島…泉が湧き、葡萄が実る。ここでは傷の治りが早い。");
            Console.WriteLine("だが、この島に長くいると、年月が飛ぶように過ぎていくという。早く海へ出る手立てを探そう。");
        }

        private void passYears(int n)
        {
            CalypsoQuest q = calypsoQuest;
            int before = q.years;
            q.years = Math.Min(CalypsoQuest.MaxYears, q.years + n);
            if (q.years == before) return;
            Console.WriteLine("…いつのまにか、{0}年が過ぎていた（合わせて{1}年）。", q.years - before, q.years);
            if (q.years >= CalypsoQuest.MaxYears) Console.WriteLine("七年もの歳月…故郷の屋敷は、求婚者であふれているだろう。");
            else if (before == 0) Console.WriteLine("故郷では、妻に言い寄る求婚者が増えているという…");
        }

        // 島で HermesYear 年が過ぎると、ヘルメースがカリュプソーのもとへ来て、Hero を帰せというゼウスの命令を伝える。
        // これより前は、カリュプソーは引き止めるだけで帆布をくれない（原作では7年目にようやく来る）
        private void sendHermes()
        {
            CalypsoQuest q = calypsoQuest;
            if (q.hermes || q.met || q.years < CalypsoQuest.HermesYear) return;
            Calypso c = entitylist.OfType<Calypso>().FirstOrDefault();
            if (c == null) return;
            q.hermes = true;
            string order = "ゼウスの命令だ。その者を故郷へ帰せ";
            Console.WriteLine("空から、神々の使いヘルメースがカリュプソーのもとへ舞い降りた。「{0}」", order);
            int dx = c.xpos - hero.xpos, dy = c.ypos - hero.ypos;
            if (Math.Abs(dx) + Math.Abs(dy) > 1) Console.WriteLine("カリュプソーは{0}のほうにいる。会いに行こう。", directionName(dx, dy));
            CombatLog.AddTalk(new Hermes(maze), c, order);
        }

        // カリュプソーの隣に来たとき: 初めては「残ってほしい」と誘う。ヘルメースが来たあとなら、帆布とアンブロシアをくれる。
        // 何か話したら true
        private bool meetCalypso()
        {
            CalypsoQuest q = calypsoQuest;
            Calypso c = entitylist.OfType<Calypso>().FirstOrDefault();
            bool near = c != null && Math.Abs(c.xpos - hero.xpos) + Math.Abs(c.ypos - hero.ypos) <= 1;
            bool first = near && !q.nextTo;
            q.nextTo = near;
            if (!near || q.completed) return false;
            bool invited = !q.asked && !q.met;
            if (invited)
            {
                q.asked = true;
                // ヘルメースが先に来ていたら、もう帰すよう命じられているので誘わない
                string word = q.hermes ? "あなたが、ゼウスの言っていた人ね。不死にして、ずっとここに置いておきたかったのに"
                                       : "ここに残って、わたしと暮らしませんか。そうすれば、不死にしてあげましょう";
                Console.WriteLine("Calypso: 「{0}」", word);
                CombatLog.AddTalk(c, hero, word);
                if (!q.hermes)
                {
                    Console.WriteLine("Calypso: 「帰りたいと言っても、船も漕ぎ手もないのでしょう？」");
                    Console.WriteLine("帆になる布は、機を織るカリュプソーしか持っていない。今は木材を東の浜に集めながら、神々の助けを待とう。");
                    return true;
                }
            }
            if (q.hermes && !q.met)
            {
                // 隣にいるあいだにヘルメースが来たときも、離れて戻らなくてももらえる
                q.met = true;
                string yield = string.Format("…神々は、なんて妬み深いのでしょう。いいわ、筏を作りなさい。木材を{0}本、東の浜へ運ぶのです", CalypsoQuest.TimberNeeded);
                Console.WriteLine("Calypso: 「{0}」", yield);
                CombatLog.AddTalk(c, hero, yield);
                SailCloth sail = new SailCloth(maze) { graph = ' ' };
                Ambrosia food = new Ambrosia(maze) { graph = ' ' };
                hero.itemlist.Add(new Item(sail));
                hero.itemlist.Add(new Item(food));
                Console.WriteLine("{0} は {1} と {2} をもらった", hero.name, sail.name, food.name);
                CombatLog.AddGive(c, hero, sail, 0, true);
                return true;
            }
            if (!first) return false;
            string hint = !q.met ? "まだ帰りたいのですか。…ここなら、老いることもないのに" :
                          maze.isSeaOpen ? "行ってしまうのですね。…どうか、よい風が吹きますように" :
                          q.timber < CalypsoQuest.TimberNeeded ? "島のあちこちに、筏になる木があります。東の浜へ運びなさい" :
                          "あとは帆布です。東の浜へ持っておいきなさい";
            Console.WriteLine("Calypso: 「{0}」", hint);
            CombatLog.AddTalk(c, hero, hint);
            return true;
        }

        // 木材・帆布を持った者が浜に立つと、その場に置く。そろうと筏ができて海へ出られる
        private void bringRaftParts()
        {
            CalypsoQuest q = calypsoQuest;
            if (maze.isSeaOpen) return;
            foreach (Entity p in entitylist.Where(e => isActiveParty(e) && maze.isBeach(e.xpos, e.ypos)).ToList())
            {
                List<Item> parts = p.itemlist.Where(i => i.entity is RaftPart).ToList();
                if (parts.Count == 0) continue;
                foreach (Item i in parts)
                {
                    p.itemlist.Remove(i);
                    if (i.entity is SailCloth) q.sail = true; else q.timber++;
                }
                bool done = q.sail && q.timber >= CalypsoQuest.TimberNeeded;
                Console.WriteLine("{0} は {1} を浜に運んだ（木材 {2}/{3}{4}）", p.name, string.Join("・", parts.Select(i => i.name).Distinct()),
                                  q.timber, CalypsoQuest.TimberNeeded, q.sail ? "、帆布あり" : "、帆布なし");
                if (done)
                {
                    maze.openSea();
                    Console.WriteLine("★ 筏ができた！ 東の海へ漕ぎ出せる ★");
                }
                else if (q.timber >= CalypsoQuest.TimberNeeded) Console.WriteLine("あとは帆布があれば、筏ができる。");
                CombatLog.AddRaft(p, q.timber, q.sail, done);
                if (done) return;
            }
        }

        // 長居をすると、カリュプソーが機を織りながら歌い、Hero を引き寄せる（魅了）
        private void singCalypso()
        {
            CalypsoQuest q = calypsoQuest;
            if (q.years < CalypsoQuest.SongFromYear || hero.hit <= 0) return;
            if (q.songCountdown <= 0) { q.songCountdown = waveRnd.Next(25, 41); return; }
            if (--q.songCountdown > 0) return;
            Calypso c = entitylist.OfType<Calypso>().FirstOrDefault();
            if (c == null || hero.charmed > 0 || hero.frozen > 0 || Math.Abs(c.xpos - hero.xpos) + Math.Abs(c.ypos - hero.ypos) <= 1) return;
            hero.charmed = waveRnd.Next(3, 6);
            hero.charmSource = c;
            Console.WriteLine("機を織るカリュプソーの歌が聞こえる…{0} は引き寄せられていく", hero.name);
            CombatLog.Add(c, hero, CombatKind.Charm, 0);
        }

        // 海の大波（ポセイドンの怒りを買っているときだけ）。2ターン前に来る向きを予告する。
        // 岩の陰・川の口にいるときと、乗っている誰かがイーノーのヴェールを持っているときは流されない。
        // 筏ごと流され、乗っている全員がダメージを受ける（岩にぶつかると大きい）
        private void applySeaStorm()
        {
            CalypsoQuest q = calypsoQuest;
            if (floor != IsleFloor || !maze.isSeaOpen || !polyphemusQuest.poseidonWrath) return;
            if (q.waveCountdown <= 0) { q.waveCountdown = waveRnd.Next(3, 6); return; }    // 大波は4〜6ターンおき
            q.waveCountdown--;
            bool atSea = maze.isSea(hero.xpos, hero.ypos), hears = atSea || maze.isBeach(hero.xpos, hero.ypos);
            string from = q.waveFromWest ? "西" : "東", to = q.waveFromWest ? "東" : "西";
            if (q.waveCountdown == 2)
            {
                q.waveFromWest = waveRnd.Next(2) == 0;
                if (hears) Console.WriteLine("{0}の沖から、大きな波の音が近づいてくる…（あと2ターン）", q.waveFromWest ? "西" : "東");
                return;
            }
            if (q.waveCountdown == 1)
            {
                if (hears) Console.WriteLine("{0}から、大波がすぐそこまで来ている！", from);
                return;
            }
            if (q.waveCountdown > 0) return;

            int dx = q.waveFromWest ? 1 : -1;
            if (hears) Console.WriteLine("ポセイドンの大波が、{0}から{1}へ海を駆け抜けた！", from, to);
            if (!atSea || maze.isCalm(hero.xpos, hero.ypos)) return;

            var crew = new List<Entity> { hero };
            crew.AddRange(companions.Where(c => c is Companion k && k.onRaft && k.hit > 0));
            Entity holder = crew.FirstOrDefault(e => e.itemlist.Any(i => i.entity is InoVeil));
            if (holder != null)
            {
                Console.WriteLine("{0} の持つイーノーのヴェールに守られ、筏は波に流されなかった", holder.name);
                return;
            }
            if (SeaStorm.IsSheltered(maze, hero.xpos, hero.ypos, dx))
            {
                Console.WriteLine("筏は陰に入って、大波をやり過ごした");
                return;
            }
            int moved = 0;
            bool crash = false;
            for (int k = 0; k < 2; k++)
            {
                int nx = hero.xpos + dx;
                if (nx < 0 || nx >= Constant.NGRID) break;
                if (maze.isWall(nx, hero.ypos)) { crash = true; break; }
                hero.xpos = nx;
                moved++;
                if (!maze.isSea(nx, hero.ypos) || maze.isCalm(nx, hero.ypos)) break;      // 浜に打ち上げられた・川の口に入った
            }
            foreach (Entity e in crew) { e.xpos = hero.xpos; e.ypos = hero.ypos; }
            if (moved == 0 && !crash) return;
            int hurt = crash ? StormDamage : WashDamage;
            foreach (Entity e in crew) e.hit -= hurt;
            Console.WriteLine("{0}（{1}に {2} のダメージ）", crash ? "筏が岩に叩きつけられた！" : "筏は" + to + "へ流され、波をかぶった", crew.Count > 1 ? "乗っている全員" : hero.name, hurt);
            CombatLog.AddWave(hero, dx * Math.Max(1, moved), hurt, crash, crew);
            foreach (Entity e in crew.Where(e => e.hit <= 0))
            {
                Console.WriteLine("{0} は波にのまれて倒れた", e.name);
                e.becomeCorpse();
            }
            syncRaft();
        }
    }
}
