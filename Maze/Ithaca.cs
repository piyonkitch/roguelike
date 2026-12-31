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
    // 10階「イタケー」（原作『オデュッセイア』第13〜24歌）。このゲームの結末。
    // 女神アテーナーの力で物乞いに変装して屋敷に入り、準備をして、弓の競技をきっかけに求婚者と戦い、妻ペーネロペーと再会する。
    // 地図はいつも同じ。求婚者の数だけが、カリュプソーの島で過ごした年数で変わる。船で来るので、9階へは戻れない
    //

    // イタケーの人たち（と女神アテーナー・老犬アルゴス）。戦わない
    [Serializable]
    class Ithacan : Entity
    {
        public enum Role { Athena, Eumaeus, Telemachus, Eurycleia, Penelope, Argos }
        public readonly Role role;
        internal bool wasNextTo;        // 前のターンも Hero が隣にいた（同じ話を繰り返さないため）
        internal bool bumped;           // Hero がぶつかって話しかけた（隣に来ただけではない）
        public bool resting;            // アルゴスが永い眠りについた

        public Ithacan(MazeAlgo maze, Role role) : base(maze)
        {
            this.role = role;
            name = role.ToString();
            graph = graphOrig = role == Role.Athena ? '&' : role == Role.Argos ? 'W' : '@';
            hit = hitmax = 10;
            strength = strengthmax = 0;
            toughness = 0;
            levitation = true;
        }

        public override bool isNonHostile { get { return true; } }
        internal override bool noticesCloak { get { return role == Role.Athena || role == Role.Argos; } }     // 女神と、においでわかる老犬
        public override Color mapColor { get { return role == Role.Athena ? Color.DarkGoldenrod : role == Role.Argos ? Color.Gray : Color.Purple; } }
    }

    //
    // 求婚者。変装を見破られるまでは宴をしていて、大広間の中を歩き回る（isPeaceful）。
    // 戦いになると、一番近いパーティーの者へ向かう。頭はアンティノオスとエウリュマコス
    //
    [Serializable]
    class Suitor : Entity
    {
        public readonly string leader;  // 頭の名前（ふつうの求婚者は null）
        public int homeX, homeY;        // 座る席（宴の間は、ときどき変える）
        public bool angry;              // 戦っている
        public bool warned;             // Hero が1度ぶつかった（もう1度ぶつかると攻撃になる）
        Random rnd = Rng.Create();

        public Suitor(MazeAlgo maze, string leader) : base(maze)
        {
            this.leader = leader;
            name = leader ?? "Suitor";
            graph = graphOrig = '@';
            // 強さは、弓・狭い入口・市での買い物の分も入れて、ボットで測って決めた（.claude/rules/floor-10.md）
            hit = hitmax = leader != null ? 14 : 10;
            strength = strengthmax = leader != null ? 12 : 11;
            toughness = leader != null ? 2 : 1;
            levitation = true;          // 床の物は拾わない
            take(new Weapon(maze, leader != null ? 4 : 3));     // 腰の剣（宴に来るときも身につけている）
        }

        void take(Entity gear)
        {
            gear.graph = ' ';
            itemlist.Add(new Item(gear));
            if (gear is Weapon w) weapon = w; else armor = gear as Armor;
        }

        // 壁の槍と鎧を取る（槍を構え、腰の剣も持ったまま）
        public void arm(MazeAlgo maze)
        {
            take(new Weapon(maze, 2) { name = "Spear", sharpness = 5 });
            take(new Armor(maze, 2));
        }

        public bool isArmed { get { return armor != null; } }
        public override bool isHumanFoe { get { return true; } }
        public override bool isPeaceful { get { return !angry; } }
        public override Color mapColor { get { return leader != null ? Color.Goldenrod : Color.DarkOrange; } }
        public override void beat(Entity attacker) { angry = true; }

        protected override void doMove(MazeAlgo maze, List<Entity> entitylist, Entity target)
        {
            if (!angry) { stroll(maze, entitylist); return; }

            var foes = entitylist.Where(e => e.isPartyMember && e.hit > 0 && !(e is Companion c && c.isInactive)).ToList();
            // 透明のクロークを着た者は見えない。隣にいれば、手さぐりで当たることがある
            var near = foes.Where(e => Dist(e, this) == 1 && (!e.isInvisible || rnd.Next(100) < 30)).ToList();
            if (near.Count > 0)
            {
                Entity foe = near.FirstOrDefault(e => e is Hero && rnd.Next(2) == 0) ?? near[rnd.Next(near.Count)];
                manualmove(toward(foe.xpos, foe.ypos), maze, entitylist);
                return;
            }
            var seen = foes.Where(e => !e.isInvisible).ToList();
            var goals = new HashSet<int>(seen.Count > 0 ? seen.Select(e => key(e.xpos, e.ypos)) : new[] { key(target.xpos, target.ypos) });
            string step = stepTo(goals, maze, entitylist, true);
            if (step == "") step = stepTo(goals, maze, entitylist, false);      // 前がつかえている: 後ろに並んで待つ
            if (step != "") manualmove(step, maze, entitylist);
        }

        // 宴の間: 大広間の中で、ときどき席を移る（頭の2人は動かない）。同じ者がいつまでも武具のそばにいないようにするため。
        // 斧の列と、寝室の入口には座らない
        void stroll(MazeAlgo maze, List<Entity> entitylist)
        {
            if (leader != null) return;
            if (xpos == homeX && ypos == homeY)
            {
                if (rnd.Next(100) >= 20) return;
                int hx = rnd.Next(10, 18), hy = rnd.Next(5, 14);
                if (hy == Logic.AxeRowY || (hx == 10 && hy < 7) || entitylist.Any(e => e.xpos == hx && e.ypos == hy)) return;
                homeX = hx; homeY = hy;
            }
            string step = stepTo(new HashSet<int> { key(homeX, homeY) }, maze, entitylist, true, true);
            if (step == "") step = stepTo(new HashSet<int> { key(homeX, homeY) }, maze, entitylist, true);      // 仲間がふさいでいる: 押しのけて（入れ替わって）通る
            int x = xpos + (step == "→" ? 1 : step == "←" ? -1 : 0), y = ypos + (step == "↓" ? 1 : step == "↑" ? -1 : 0);
            Entity mate = entitylist.FirstOrDefault(e => e.isPartyMember && e.xpos == x && e.ypos == y && e.hit > 0);
            if (step == "" || !Logic.InHall(x, y) || mate is Hero)      // 道がふさがっている: そこに座る（斧の列の上なら、別の席をさがす）
            {
                homeX = xpos; homeY = ypos;
                if (ypos == Logic.AxeRowY) { homeX = rnd.Next(10, 18); homeY = rnd.Next(2) == 0 ? ypos - 1 : ypos + 1; }
                return;
            }
            if (mate != null) { mate.xpos = xpos; mate.ypos = ypos; }
            xpos = x; ypos = y;
        }

        static int key(int x, int y) { return x * Constant.NGRID + y; }

        string toward(int x, int y) { return x > xpos ? "→" : x < xpos ? "←" : y > ypos ? "↓" : "↑"; }

        // goals のどれかへ一番近い道の、最初の1歩。others なら、ほかの求婚者のいるマスをよける。party なら、パーティーの者もよける
        string stepTo(HashSet<int> goals, MazeAlgo maze, List<Entity> entitylist, bool others, bool party = false)
        {
            var shut = new HashSet<int>(entitylist.Where(e => e != this && (e.isFixture || (e.hit > 0 && (e.isNonHostile || (others && e is Suitor) || (party && e.isPartyMember)) && !(e is AxeRow))))
                                                  .Select(e => key(e.xpos, e.ypos)));
            var from = new Dictionary<int, int>();
            var q = new Queue<int>();
            int start = key(xpos, ypos);
            from[start] = -1; q.Enqueue(start);
            int[] dx = { 1, -1, 0, 0 }, dy = { 0, 0, 1, -1 };
            while (q.Count > 0)
            {
                int p = q.Dequeue();
                if (goals.Contains(p) && p != start)
                {
                    while (from[p] != start) p = from[p];
                    return toward(p / Constant.NGRID, p % Constant.NGRID);
                }
                for (int i = 0; i < 4; i++)
                {
                    int x = p / Constant.NGRID + dx[i], y = p % Constant.NGRID + dy[i];
                    if (x < 0 || y < 0 || x >= Constant.NGRID || y >= Constant.NGRID || maze.isBlocked(x, y) || maze.isSea(x, y)) continue;
                    int n = key(x, y);
                    if (from.ContainsKey(n) || shut.Contains(n)) continue;
                    from[n] = p; q.Enqueue(n);
                }
            }
            return "";
        }
    }

    // 大広間の壁に掛けた武具（槍と鎧、3人分）。Hero がぶつかると、はずしてかくす。残っていると、戦いのとき求婚者が身につける
    [Serializable]
    class ArmsRack : Entity
    {
        public const int Sets = 3;
        public ArmsRack(MazeAlgo maze, int x, int y) : base(maze)
        {
            name = "壁の武具";
            graph = graphOrig = ')';
            hit = hitmax = 1;
            levitation = true;
            xpos = x; ypos = y;
        }
        public override bool isNonHostile { get { return true; } }
        public override bool isFixture { get { return true; } }
        public override Color mapColor { get { return Color.DimGray; } }
    }

    // 弓の競技の的。1マスに2本ずつ、6マスで12本の斧。上を歩ける
    [Serializable]
    class AxeRow : Entity
    {
        public AxeRow(MazeAlgo maze, int x, int y) : base(maze)
        {
            name = "斧の列";
            graph = graphOrig = ')';
            hit = hitmax = 1;
            levitation = true;
            xpos = x; ypos = y;
        }
        public override bool isNonHostile { get { return true; } }
        public override Color mapColor { get { return Color.Gray; } }
    }

    // オデュッセウスが、生きたオリーブの木の幹を柱にして作った寝台。動かせない。夫婦だけの秘密
    [Serializable]
    class OliveBed : Entity
    {
        public OliveBed(MazeAlgo maze, int x, int y) : base(maze)
        {
            name = "オリーブの木の寝台";
            graph = graphOrig = '_';
            hit = hitmax = 1;
            levitation = true;
            xpos = x; ypos = y;
        }
        public override bool isNonHostile { get { return true; } }
        public override bool isFixture { get { return true; } }
        public override Color mapColor { get { return Color.SaddleBrown; } }
    }

    // オデュッセウスの弓。構えて、敵が一直線に見える方向へ進もうとすると矢を射る（Logic.bowStep()）。Hero だけが持つ
    [Serializable]
    class Bow : Weapon
    {
        public const int Quiver = 12, Range = 9;
        public int arrows = Quiver;

        public Bow(MazeAlgo maze) : base(maze, 2) { sharpness = Power; }      // 2階の武器（Mace）を元にすると錆びない
        internal const int Power = 8;

        public override string name { get { return "オデュッセウスの弓（矢" + arrows + "）"; } set { } }
        public override void enchant() { if (arrows > 0) base.enchant(); }
    }

    //
    // イタケーで仲間になる2人（息子テーレマコスと豚飼いエウマイオス）。Companion と違い、魔法は使わず、物も拾わない。
    // 倒れると気を失い、戦いが終わると起き上がる
    //
    [Serializable]
    class Ally : Companion
    {
        const int ChargeRange = 4;      // テーレマコスがかかっていく敵の、Hero からの距離
        public readonly bool son;

        // years: カリュプソーの島で過ごした年数。その分、テーレマコスは大人になっている
        public Ally(MazeAlgo maze, bool son, int years) : base(maze)
        {
            this.son = son;
            name = son ? "Telemachus" : "Eumaeus";
            hit = hitmax = son ? 8 + years : 8;
            mp = mpmax = 0;
            strength = strengthmax = son ? 3 + years / 2 : 3;
            toughness = son ? 3 + years / 3 : 3;
            levitation = true;
            Weapon sword = new Weapon(maze, son ? 4 : 3) { graph = ' ' };
            itemlist.Add(new Item(sword));
            weapon = sword;
        }

        internal override bool isHelper { get { return true; } }
        internal override bool isDown { get { return hit <= 0; } }
        public override bool gainsLevels { get { return false; } }
        public override Color mapColor { get { return isDown ? Color.Gray : Color.Purple; } }

        public override void becomeCorpse()
        {
            hit = 0;
            frozen = charmed = polymorphed = 0;
            frozenBy = null;
        }

        protected override void doMove(MazeAlgo maze, List<Entity> entitylist, Entity hero)
        {
            if (isInactive) return;
            chaseOrFollow(maze, entitylist, hero, e => son ? Dist(e, hero) <= ChargeRange || Dist(e, this) <= 1 : Dist(e, this) <= 1 || Dist(e, hero) <= 1, ChargeRange * 2, 2);
        }
    }

    // 10階のクエストの進み具合
    [Serializable]
    class IthacaQuest
    {
        public const int BaseSuitors = 5;           // これに、島で過ごした年数（最低1）と、頭の2人を足した数の求婚者がいる
        public const int MaxSuspicion = 3;          // これだけ怪しまれると、変装がばれる
        public const int ReinforceTurn = 15;        // 裏口が開いていると、戦いが始まってからこのターンに2人来る
        public const int AegisTurns = 5, ShockTurns = 2, StoolWait = 10;

        public bool arrived;        // 浜に着いて、アテーナーに変装させてもらった
        public bool disguised;      // 変装している（求婚者に襲われない）
        public bool allies;         // テーレマコスとエウマイオスが仲間になった
        public bool argos;          // アルゴスに会った
        public int hidden;          // かくした武具の数
        public int suspicion;       // 怪しまれた回数
        public bool scar;           // 乳母が足の傷あとに気づいた
        public bool doorShut;       // 裏口を閉めた
        public int stool;           // アンティノオスが次に足台を投げるまで
        public bool queenMet;       // ペーネロペーに会った（もう一度話しかけると、弓の競技が始まる）
        public bool contest;        // 弓の競技が始まった（弓を持っている）
        public bool axesShot;       // 12本の斧の穴を射通した
        public bool fighting;       // 戦いになった
        public int fightTurns;
        public bool reinforced;     // 裏口からの2人が来た（または、来ないと決まった）
        public bool aegis;          // アテーナーが盾をかざした（1度だけ）
        public bool won;            // 求婚者をみな倒した
        public bool bedAsked;       // ペーネロペーが寝台の話で試した
        public bool bedSeen;        // 寝台を調べた
        public bool completed;      // 再会した
    }

    partial class Logic
    {
        internal const int IthacaFloor = 10;
        public IthacaQuest ithacaQuest = new IthacaQuest();
        // 再会した。画面（Form1・Game.razor）が結末の窓を1度出したら false に戻す
        internal bool endingPending;

        // イタケーの地図。~ 海、, 砂浜、# 壁、< 着く所、a アテーナー、E エウマイオス、T テーレマコス、G アルゴス、c 乳母エウリュクレイア、
        // P ペーネロペー、z 戦いのあいだ彼女がいる寝室、B 寝台、r 壁の武具、x 斧の列、v 大広間の敷居、K アンティノオス、M エウリュマコス、b 裏口、s 武器庫
        internal static readonly string[] IthacaMap =
        {
            "~~~~~~~~~##########~",
            "~~~......#B...#ss.#~",
            "~~.......#..z.#...#~",
            "~~.......#....#...#~",
            "~,,..#####.#####b##~",
            "~,,..#...#.P.....r#~",
            "~,,..#...#........#~",
            "~<,a.#...#........#~",
            "~,,..#...#.......M#~",
            "~,,..#...v.xxxxxxK#~",
            "~,,..#c..#........#~",
            "~,,......#........#~",
            "~,,.G#...#........#~",
            "~,,..#...#r......r#~",
            "~,,..##############~",
            "~~,..######~~~~~~~~~",
            "~~,......E#~~~~~~~~~",
            "~~,..#..T.#~~~~~~~~~",
            "~~~..######~~~~~~~~~",
            "~~~~~~~~~~~~~~~~~~~~",
        };
        internal const int AxeRowY = 9;

        // 大広間の中か（敷居は入らない）
        internal static bool InHall(int x, int y) { return x >= 10 && x <= 17 && y >= 5 && y <= 13; }

        private static List<int[]> ithacaCells(char c)
        {
            var list = new List<int[]>();
            for (int y = 0; y < Constant.NGRID; y++)
                for (int x = 0; x < Constant.NGRID; x++) if (IthacaMap[y][x] == c) list.Add(new[] { x, y });
            return list;
        }

        internal bool isInHall { get { return floor == IthacaFloor && (InHall(hero.xpos, hero.ypos) || atThreshold); } }
        private bool atThreshold { get { return hero.xpos == 9 && hero.ypos == AxeRowY; } }
        internal bool isInBedroom { get { return floor == IthacaFloor && hero.xpos >= 10 && hero.xpos <= 13 && hero.ypos >= 1 && hero.ypos <= 4; } }
        // Hero に見える距離。大広間はたいまつが明るいので、端から端まで見える（弓で遠くをねらえる）
        internal int visionRange { get { return isInHall ? 9 : Constant.VISION_DISTANCE; } }

        // 変装しているか（戦闘ビューで、パーティーを物乞いの姿に描く）
        internal bool isDisguised { get { return floor == IthacaFloor && ithacaQuest.disguised; } }

        // ── 船旅と地図 ──

        // 9階の港から船で出発する。眠っている間に着くので、みなの HP・MP は満タンになる
        private void sailHome()
        {
            foreach (Entity e in entitylist)
            {
                if (!isActiveParty(e) || (e is GuardDog d && d.isDown)) continue;
                e.hit = e.hitmax;
                if (e is Companion c) c.mp = c.mpmax;
            }
            bool wrath = polyphemusQuest.poseidonWrath;
            Lang.WriteLine("船が港を出た。Hero は甲板に横になると、深く眠った…（HP と MP が満タンになった）");
            CombatLog.AddVoyage(hero, wrath);
            leaveDazedCompanions();
            saveCurrentFloor(hero.xpos, hero.ypos);
            floor = IthacaFloor;
            generateNewFloor();
            if (wrath) Lang.WriteLine("沖へ帰っていく船が、見る間に石に変わった。海神ポセイドンの怒りだ…");
            Lang.WriteLine("目を覚ますと、浜にいた。");
            arriveOnFloor();
        }

        private void carveIthaca()
        {
            for (int y = 0; y < Constant.NGRID; y++)
                for (int x = 0; x < Constant.NGRID; x++) maze.setWall(x, y, IthacaMap[y][x] == '#');
            maze.setTerrain(string.Concat(IthacaMap));
        }

        private void placeIthaca()
        {
            ithacaQuest = new IthacaQuest();
            Random rnd = Rng.Create();
            foreach (var p in new[] { Tuple.Create('a', Ithacan.Role.Athena), Tuple.Create('E', Ithacan.Role.Eumaeus), Tuple.Create('T', Ithacan.Role.Telemachus),
                                      Tuple.Create('c', Ithacan.Role.Eurycleia), Tuple.Create('P', Ithacan.Role.Penelope), Tuple.Create('G', Ithacan.Role.Argos) })
            {
                int[] at = ithacaCells(p.Item1)[0];
                entitylist.Add(new Ithacan(maze, p.Item2) { xpos = at[0], ypos = at[1] });
            }
            foreach (int[] at in ithacaCells('r')) entitylist.Add(new ArmsRack(maze, at[0], at[1]));
            foreach (int[] at in ithacaCells('x')) entitylist.Add(new AxeRow(maze, at[0], at[1]));
            int[] bed = ithacaCells('B')[0];
            entitylist.Add(new OliveBed(maze, bed[0], bed[1]));

            // 求婚者: 頭の2人は奥の席。ほかの者は大広間のあちこち。武具のそばには、必ず1人ずつ席がある
            foreach (var p in new[] { Tuple.Create('K', "Antinous"), Tuple.Create('M', "Eurymachus") })
            {
                int[] at = ithacaCells(p.Item1)[0];
                entitylist.Add(new Suitor(maze, p.Item2) { xpos = at[0], ypos = at[1], homeX = at[0], homeY = at[1] });
            }
            var free = cellsWhere((x, y) => InHall(x, y) && y != AxeRowY && (x > 10 || y >= 7) && !entitylist.Any(e => e.xpos == x && e.ypos == y)).OrderBy(c => rnd.Next()).ToList();
            List<int[]> racks = ithacaCells('r');
            int count = IthacaQuest.BaseSuitors + Math.Max(1, calypsoQuest.years);
            for (int i = 0; i < count && free.Count > 0; i++)
            {
                int[] at = (i < racks.Count ? free.FirstOrDefault(c => Math.Abs(c[0] - racks[i][0]) + Math.Abs(c[1] - racks[i][1]) == 2) : null) ?? free[0];
                free.Remove(at);
                entitylist.Add(new Suitor(maze, null) { xpos = at[0], ypos = at[1], homeX = at[0], homeY = at[1] });
            }
            stepAsideFromPeople();
        }

        // Companion は人や物より先に置かれているので、重なっていたら置き直す
        private void stepAsideFromPeople()
        {
            foreach (Entity c in companions)
            {
                if (c is Companion comp && comp.isInactive) continue;
                for (int tries = 0; tries < 100 && entitylist.Any(e => e != c && e.xpos == c.xpos && e.ypos == c.ypos); tries++) placeCompanionNearHero(c);
            }
        }

        // ── Hero が動こうとしたとき ──

        // Hero が dir へ進もうとした。ここで済んだら true（そのターンは動かない）
        private bool ithacaStep(string dir, int tx, int ty)
        {
            if (hero.charmed > 0 || hero.frozen > 0 || hero.polymorphed > 0 || hero.hit <= 0) return false;
            if (hero.weapon is Bow bow && bowStep(bow, dir)) return true;
            if (floor != IthacaFloor) return false;
            IthacaQuest q = ithacaQuest;
            Entity at = entitylist.FirstOrDefault(e => e.xpos == tx && e.ypos == ty && (e is Ithacan || e is ArmsRack || e is OliveBed || (e is Suitor s0 && s0.hit > 0)));
            if (at is ArmsRack rack) { hideArms(rack); return true; }
            if (at is OliveBed) { lookAtBed(); return true; }
            if (at is Ithacan p) { touch(p); p.wasNextTo = false; p.bumped = true; return true; }        // もう一度話しかける（updateIthacaQuest() が話す）
            if (at is Suitor s && !s.angry && !s.warned)
            {
                s.warned = true;
                Lang.WriteLine("{0}：「じゃまだ、物乞いめ」（もう一度ぶつかると攻撃する。変装は解け、戦いになる）", s.name);
                CombatLog.AddTalk(s, hero, "じゃまだ、物乞いめ");
                return true;
            }
            if (tx >= 0 && ty >= 0 && tx < Constant.NGRID && ty < Constant.NGRID && maze.isWall(tx, ty) && hero.weapon is Weapon w && w.isPickaxe)
            {
                Lang.WriteLine("自分の屋敷を壊すわけにはいかない");
                return true;
            }
            return false;
        }

        // 弓を構えている: 斧の穴を射通すか、一直線の先に見える敵を射る。射たら true
        private bool bowStep(Bow bow, string dir)
        {
            int dx = dir == "→" ? 1 : dir == "←" ? -1 : 0, dy = dir == "↓" ? 1 : dir == "↑" ? -1 : 0;
            if (floor == IthacaFloor && ithacaQuest.contest && !ithacaQuest.axesShot && !ithacaQuest.fighting && atThreshold && dir == "→")
            {
                shootAxes(bow);
                return true;
            }
            if (bow.arrows <= 0) return false;
            for (int i = 1; i <= Bow.Range; i++)
            {
                int x = hero.xpos + dx * i, y = hero.ypos + dy * i;
                if (x < 0 || y < 0 || x >= Constant.NGRID || y >= Constant.NGRID || maze.isWall(x, y)) return false;
                Entity at = entitylist.FirstOrDefault(e => e != hero && e.xpos == x && e.ypos == y && e.hit > 0 && !(e is AxeRow) &&
                    (e.isPartyMember || Entity.IsCreature(e) || e.isNonHostile || e.isFixture));
                if (at == null) continue;
                if (!Entity.isFoe(at) || !isEntitySeeable(at)) return false;    // 味方や、戦わない相手が間にいる
                bow.arrows--;
                hero.shoot(at, entitylist);
                if (bow.arrows == 0) putAwayBow(bow);
                return true;
            }
            return false;
        }

        // 矢がなくなった: 持ち物の中で一番鋭い武器に持ち替える（ターンは使わない）
        private void putAwayBow(Bow bow)
        {
            bow.sharpness = 1;
            Weapon best = hero.itemlist.Select(i => i.entity).OfType<Weapon>().Where(w => w != bow && w.engraveName == null).OrderByDescending(w => w.sharpness).FirstOrDefault();
            Lang.WriteLine(best != null ? "矢がなくなった。{0} に持ち替えた" : "矢がなくなった", best != null ? best.name : "");
            if (best != null) best.wield(hero);
        }

        private void hideArms(ArmsRack rack)
        {
            IthacaQuest q = ithacaQuest;
            if (q.fighting || q.won)
            {
                Lang.WriteLine("槍と鎧が掛けてある");
                return;
            }
            Suitor eye = entitylist.OfType<Suitor>().FirstOrDefault(s => s.hit > 0 && Math.Abs(s.xpos - hero.xpos) + Math.Abs(s.ypos - hero.ypos) <= 2);
            if (eye != null)
            {
                q.suspicion++;
                string line = q.suspicion >= IthacaQuest.MaxSuspicion ? "こいつ、ただの物乞いではないぞ！" : "おい、壁の武具に何の用だ？";
                Lang.WriteLine("{0}：「{1}」", eye.name, line);
                CombatLog.AddTalk(eye, hero, line);
                if (q.suspicion >= IthacaQuest.MaxSuspicion) startFight(false);
                else Lang.WriteLine("（2マス以内の求婚者に見られた。怪しまれた回数 {0}/{1}）", q.suspicion, IthacaQuest.MaxSuspicion);
                return;
            }
            entitylist.Remove(rack);
            q.hidden++;
            Lang.WriteLine("誰も見ていないすきに、壁の槍と鎧をはずしてかくした（{0}/{1}）", q.hidden, ithacaCells('r').Count);
            CombatLog.AddSound(Sfx.PickArmor);
        }

        private void lookAtBed()
        {
            IthacaQuest q = ithacaQuest;
            Lang.WriteLine("寝台の柱は、地面に根を張った生きたオリーブの木だ。自分が作ったこの寝台は、誰にも動かせない。");
            if (!q.bedAsked) return;
            if (!q.bedSeen && !q.completed) Lang.WriteLine("（ペーネロペーに伝えよう）");
            q.bedSeen = true;
        }

        // ── 弓の競技 ──

        private void startContest(Ithacan queen)
        {
            IthacaQuest q = ithacaQuest;
            q.contest = true;
            const string s = "夫の弓に弦を張り、12本の斧の穴を射通した方の妻になりましょう";
            Lang.WriteLine("{0}：「{1}」", queen.name, s);
            CombatLog.AddTalk(queen, hero, s);
            Lang.WriteLine("求婚者たちが次々に試したが、誰も弦を張れない。Eurymachus：「くっ…なんという固い弓だ」");
            Lang.WriteLine("物乞い姿の Hero が弓を手に取ると、やすやすと弦を張った。弦は、つばめの声のように鳴いた。");
            Bow bow = new Bow(maze) { graph = ' ' };
            hero.itemlist.Add(new Item(bow));
            bow.wield(hero);
            CombatLog.AddGive(queen, hero, bow, 0, true);
            CombatLog.AddSound(Sfx.BowSing);
            Lang.WriteLine("（弓を構えた。大広間の西の入口に立って → を押すと、斧の穴を射通す）");
            // 求婚者たちは、斧の列から離れて見物する
            foreach (Suitor x in entitylist.OfType<Suitor>().Where(x => x.hit > 0 && x.leader == null && x.ypos == AxeRowY).ToList()) leaveAxeRow(x);
        }

        // 斧の列（弓の的）から、近くの空いたマスへどかす
        private void leaveAxeRow(Entity e)
        {
            int[] to = cellsWhere((x, y) => InHall(x, y) && y != AxeRowY && !entitylist.Any(o => o.xpos == x && o.ypos == y))
                       .OrderBy(c => Math.Abs(c[0] - e.xpos) + Math.Abs(c[1] - e.ypos)).FirstOrDefault();
            if (to == null) return;
            e.xpos = to[0]; e.ypos = to[1];
        }

        private void shootAxes(Bow bow)
        {
            foreach (Entity e in entitylist.Where(e => e != hero && e.ypos == AxeRowY && InHall(e.xpos, e.ypos) && e.hit > 0 && (e.isPartyMember || (e is Suitor s && s.leader == null))).ToList())
                leaveAxeRow(e);
            ithacaQuest.axesShot = true;
            Lang.WriteLine("Hero の矢は、12本の斧の穴をすべて射通した！ 空に、ゼウスの雷がとどろいた。");
            CombatLog.AddAxeShot(hero);
            Lang.WriteLine("Hero：「競技は終わった。次は、誰も射たことのない的をねらおう」");
            startFight(true);
        }

        // ── 戦い ──

        // 変装が解けて戦いになる。shot なら、弓の競技のあと（求婚者は驚いて、しばらく動けない）
        private void startFight(bool shot)
        {
            IthacaQuest q = ithacaQuest;
            if (q.fighting || q.won) return;
            q.fighting = true;
            q.disguised = false;
            Lang.WriteLine("変装が解けた！ 求婚者たち：「オデュッセウスだ…！ 帰ってきたのか！」");
            List<Suitor> men = entitylist.OfType<Suitor>().Where(s => s.hit > 0).ToList();
            foreach (Suitor s in men)
            {
                s.angry = true;
                if (shot) { s.frozen = Math.Max(s.frozen, IthacaQuest.ShockTurns); s.frozenBy = queenOrNull(); }
            }
            // 壁に残っている武具を取る（頭の2人から先に）
            List<ArmsRack> racks = entitylist.OfType<ArmsRack>().ToList();
            int sets = racks.Count * ArmsRack.Sets;
            foreach (Suitor s in men.OrderBy(s => s.leader != null ? 0 : 1).Take(sets)) s.arm(maze);
            foreach (ArmsRack r in racks) entitylist.Remove(r);
            Lang.WriteLine(sets == 0 ? "求婚者たちは壁を見たが、槍も鎧もない！ 腰の剣を抜いた。"
                                        : "求婚者の {0} 人が、壁の槍と鎧を取った！", Math.Min(sets, men.Count));
            Ithacan queen = queenOrNull();
            if (queen != null)
            {
                int[] room = ithacaCells('z')[0];
                queen.xpos = room[0]; queen.ypos = room[1];
                Lang.WriteLine("ペーネロペーは寝室へ下がった。");
            }
        }

        private Ithacan queenOrNull() { return entitylist.OfType<Ithacan>().FirstOrDefault(p => p.role == Ithacan.Role.Penelope); }

        // 生き物が動く前: Hero・仲間が求婚者を攻撃していたら、戦いにする
        private void prepareIthacaTurn()
        {
            if (floor != IthacaFloor || ithacaQuest.fighting || ithacaQuest.won) return;
            if (entitylist.OfType<Suitor>().Any(s => s.angry)) startFight(false);
        }

        private void updateFight()
        {
            IthacaQuest q = ithacaQuest;
            q.fightTurns++;
            bool alive = entitylist.OfType<Suitor>().Any(s => s.hit > 0);

            // 裏口が開いていれば、山羊飼いが武器庫から2人を連れてくる
            if (!q.reinforced && (q.fightTurns >= IthacaQuest.ReinforceTurn || !alive))
            {
                q.reinforced = true;
                if (!q.doorShut)
                {
                    foreach (int[] at in ithacaCells('s'))
                    {
                        Suitor s = new Suitor(maze, null) { xpos = at[0], ypos = at[1], homeX = at[0], homeY = at[1], angry = true };
                        s.arm(maze);
                        entitylist.Add(s);
                    }
                    Lang.WriteLine("裏口から、槍と鎧の求婚者が2人飛び出してきた！");
                    alive = true;
                }
            }

            // Hero が危なくなると、1度だけアテーナーが助ける（原作第22歌）
            if (!q.aegis && alive && hero.hit > 0 && hero.hit * 3 <= hero.hitmax)
            {
                q.aegis = true;
                Ithacan athena = entitylist.OfType<Ithacan>().FirstOrDefault(p => p.role == Ithacan.Role.Athena) ?? new Ithacan(maze, Ithacan.Role.Athena);
                foreach (Suitor s in entitylist.OfType<Suitor>().Where(s => s.hit > 0)) { s.frozen = Math.Max(s.frozen, IthacaQuest.AegisTurns); s.frozenBy = athena; }
                Lang.WriteLine("天井近くで、女神アテーナーが盾をかざした！ 求婚者たちはおびえて立ちすくんだ（{0} ターン）", IthacaQuest.AegisTurns);
                CombatLog.AddTalk(athena, hero, "恐れるな、オデュッセウス！");
            }
            if (alive) return;

            q.fighting = false;
            q.won = true;
            foreach (Ally a in companions.OfType<Ally>().Where(a => a.isDown)) { a.hit = 1; Lang.WriteLine("{0} が目を覚ました", a.name); }
            Lang.WriteLine("★ 求婚者をみな倒した！ 屋敷を取り戻した！ ★");
            Lang.WriteLine("寝室のペーネロペーに会いに行こう。");
            CombatLog.AddSound(Sfx.AllGems);
        }

        // ── 毎ターンの処理 ──

        private void updateIthacaQuest()
        {
            if (floor != IthacaFloor || hero.hit <= 0) return;
            IthacaQuest q = ithacaQuest;
            if (!q.arrived)
            {
                q.arrived = q.disguised = true;
                Ithacan athena = entitylist.OfType<Ithacan>().First(p => p.role == Ithacan.Role.Athena);
                const string s = "ここはイタケー。だが屋敷は求婚者でいっぱいです。物乞いの姿にしましょう";
                Lang.WriteLine("{0}：「{1}」", athena.name, s);
                Lang.WriteLine("女神が杖で触れると、Hero たちは物乞いの姿になった。（変装している間は襲われない。こちらから攻撃すると解ける）");
                Lang.WriteLine("（まずは、南の豚飼いの小屋へ）");
                CombatLog.AddTalk(athena, hero, s);
                athena.wasNextTo = true;
                return;
            }
            if (q.fighting) { updateFight(); if (q.fighting) return; }
            if (q.stool > 0) q.stool--;
            if (q.disguised && q.stool == 0 && !hero.isInvisible)
            {
                Suitor a = entitylist.OfType<Suitor>().FirstOrDefault(s => s.leader == "Antinous" && s.hit > 0 && nextTo(s));
                if (a != null)
                {
                    q.stool = IthacaQuest.StoolWait;
                    Lang.WriteLine("Antinous：「物乞いは出ていけ！」 足台が飛んできた。Hero は黙ってこらえた。{0}", hero.hit > 1 ? "（HP-1）" : "");
                    if (hero.hit > 1) { hero.hit--; CombatLog.AddStool(a, hero, "物乞いは出ていけ！"); }
                    else CombatLog.AddTalk(a, hero, "物乞いは出ていけ！");
                    return;
                }
            }
            foreach (Ithacan p in entitylist.OfType<Ithacan>().ToList())
            {
                bool next = noticesHero(p) && nextTo(p), came = next && !p.wasNextTo;
                p.wasNextTo = next;
                if (came) { talkTo(p); p.bumped = false; return; }
                p.bumped = false;
            }
        }

        private bool nextTo(Entity e) { return Math.Abs(e.xpos - hero.xpos) + Math.Abs(e.ypos - hero.ypos) == 1; }

        private void talkTo(Ithacan p)
        {
            IthacaQuest q = ithacaQuest;
            string s = null;
            switch (p.role)
            {
                case Ithacan.Role.Athena:
                    s = q.completed ? "長い旅でしたね" : q.won ? "ペーネロペーが寝室で待っています"
                      : !q.allies ? "南の小屋に、豚飼いのエウマイオスと、あなたの息子がいます"
                      : q.contest ? "大広間の入口から、斧の列をねらいなさい"
                      : "壁の武具をかくし、裏口を閉めてから、ペーネロペーに会いなさい";
                    break;

                case Ithacan.Role.Eumaeus:
                case Ithacan.Role.Telemachus:
                    if (!q.won && !q.fighting) { joinAllies(); return; }
                    s = "おかえりなさい";
                    break;

                case Ithacan.Role.Eurycleia:
                    if (q.won) s = "おかえりなさいませ、旦那さま";
                    else if (!q.scar)
                    {
                        q.scar = true;
                        s = "その足の傷あと…！ 旦那さまですね。誰にも言いません";
                        Lang.WriteLine("（もう一度ぶつかると、大広間の裏口を閉めてもらえる）");
                    }
                    else if (!q.doorShut && !p.bumped)
                    {
                        s = "裏口を閉めておきましょうか";
                        Lang.WriteLine("（もう一度ぶつかると、大広間の裏口を閉めてもらえる）");
                    }
                    else if (!q.doorShut)
                    {
                        q.doorShut = true;
                        int[] door = ithacaCells('b')[0];
                        maze.setWall(door[0], door[1], true);
                        s = "武器庫へ続く裏口は、私が閉めておきましょう";
                        CombatLog.AddSound(Sfx.PickWeapon);
                    }
                    else s = "裏口は閉めました。ご武運を";
                    break;

                case Ithacan.Role.Argos:
                    if (q.argos) return;
                    q.argos = true;
                    p.resting = true;
                    Lang.WriteLine("老いた犬のアルゴスだ。変装した主人に気づいて、しっぽを振った。");
                    if (companions.Any(c => c is GuardDog)) Lang.WriteLine("金と銀の番犬が、そばで静かに頭を下げた。");
                    Lang.WriteLine("二十年待った犬は、主人の顔を見ると、静かに目を閉じた…");
                    CombatLog.AddTalk(p, hero, "…クゥン");
                    return;

                default:
                    if (q.completed) s = "もう、どこへも行かないで";
                    else if (q.won) { testWithBed(p); return; }
                    else if (!q.queenMet)
                    {
                        // そばを通っただけで競技が始まると、準備の途中で戦いになるので、1度目は話をするだけ
                        q.queenMet = true;
                        s = "旅の方、夫のうわさを聞きませんでしたか？ もう待てません。弓の競技で、次の夫を決めます";
                        Lang.WriteLine("（もう一度ぶつかると、弓の競技が始まる。準備は、その前に済ませよう）");
                    }
                    else if (!q.contest)
                    {
                        if (p.bumped) { startContest(p); return; }
                        s = "競技の用意はできています";
                        Lang.WriteLine("（もう一度ぶつかると、弓の競技が始まる）");
                    }
                    else s = "大広間の入口に立って、斧の列へ矢を";
                    break;
            }
            Lang.WriteLine("{0}：「{1}」", p.name, s);
            CombatLog.AddTalk(p, hero, s);
        }

        // 小屋の2人が仲間になる
        private void joinAllies()
        {
            IthacaQuest q = ithacaQuest;
            if (q.allies) return;
            q.allies = true;
            foreach (Ithacan p in entitylist.OfType<Ithacan>().Where(p => p.role == Ithacan.Role.Eumaeus || p.role == Ithacan.Role.Telemachus).ToList())
            {
                Ally a = new Ally(maze, p.role == Ithacan.Role.Telemachus, Math.Max(1, calypsoQuest.years)) { xpos = p.xpos, ypos = p.ypos };
                entitylist.Remove(p);
                entitylist.Add(a);
                companions.Add(a);
                string s = a.son ? "父上…！ 本当に、父上なのですか" : "旅の人よ、火にあたりなされ。…なんと、旦那さま！";
                Lang.WriteLine("{0}：「{1}」", a.name, s);
                CombatLog.AddTalk(a, hero, s);
            }
            Lang.WriteLine("息子テーレマコスと、豚飼いエウマイオスが仲間になった！");
            Lang.WriteLine("Telemachus：「大広間の壁に槍と鎧があります。戦う前に、求婚者に見られないようにかくしましょう」");
            Lang.WriteLine("Eumaeus：「大広間には武器庫への裏口もあります。中庭の乳母に相談なされ」");
            CombatLog.AddSound(Sfx.Reward);
        }

        // ペーネロペーは、夫しか知らない寝台の秘密で Hero を試す
        private void testWithBed(Ithacan queen)
        {
            IthacaQuest q = ithacaQuest;
            string s;
            if (!q.bedAsked || !q.bedSeen)
            {
                s = "本当に夫なのかしら…。では、寝台を部屋の外へ運ばせましょう";
                if (!q.bedAsked) Lang.WriteLine("（あの寝台 _ は動かせるだろうか？ 調べてみよう）");
                q.bedAsked = true;
                Lang.WriteLine("{0}：「{1}」", queen.name, s);
                CombatLog.AddTalk(queen, hero, s);
                return;
            }
            q.completed = true;
            endingPending = true;
            Lang.WriteLine("Hero：「あの寝台は動かせない。生きたオリーブの木を柱にして、私が作ったのだから」");
            s = "それを知っているのは、夫だけ…。おかえりなさい、オデュッセウス！";
            Lang.WriteLine("{0}：「{1}」", queen.name, s);
            Lang.WriteLine("★★ 二十年の旅が終わった。オデュッセウスは故郷へ帰った！ ★★");
            CombatLog.AddReunion(queen, hero, s);
        }

        // ── 結末 ──

        // 結末の窓に出す表（Windows 版とブラウザ版で共用）
        internal List<string[]> endingRows()
        {
            var rows = new List<string[]>();
            List<string> deeds = heroDeeds().Select(d => d.Replace("渡った", "渡り")).ToList();
            if (phaeaciaQuest.sword) deeds.Add("円盤を、若者たちの記録より遠くへ投げ");
            deeds.Add("求婚者を倒し、妻と再会した");
            rows.Add(new[] { "手柄", string.Join("\n", deeds.Select(Lang.T)) });
            rows.Add(new[] { "カリュプソーの島", Lang.F("{0}年", calypsoQuest.years) });
            int alive = companions.Count(c => c.hit > 0 && !(c is Companion h && (h.isHelper || h.isInactive)));
            rows.Add(new[] { "ともに帰った仲間", alive == 0 ? Lang.T("なし") : Lang.F("{0}人", alive) });
            string gift = companions.Any(c => c is GuardDog) ? "金銀の番犬" : hero.itemlist.Any(i => i.entity is Lyre) ? "デーモドコスの竪琴"
                        : hero.itemlist.Any(i => i.entity is Armor && i.entity.name.Contains("青銅の胸当て")) ? "青銅の胸当て" : "なし";
            rows.Add(new[] { "パイエーケス人の贈り物", Lang.T(gift) });
            rows.Add(new[] { "金貨", Lang.F("{0}枚", hero.gold) });
            rows.Add(new[] { "ターン", turnCounter.ToString() });
            foreach (string[] row in rows) row[0] = Lang.T(row[0]);
            return rows;
        }

        // 番犬・テーレマコスたち（魔法を使わない仲間）の、ステータス欄の行。1行に2人ずつ
        internal List<string> helperLines()
        {
            List<string> each = companions.OfType<Companion>().Where(c => c.isHelper).Select(c => Lang.T(c.name) + " " +
                (c.isInactive ? Lang.T("別の階") : c is GuardDog d && d.isDown ? Lang.F("倒れている（あと{0}）", d.downTurns) : c.isDown ? Lang.T("気絶") : c.hit + "/" + c.hitmax) + (c.onRaft ? Lang.T("（筏）") : "")).ToList();
            var lines = new List<string>();
            for (int i = 0; i < each.Count; i += 2) lines.Add(string.Join("　", each.Skip(i).Take(2)));
            return lines;
        }
    }
}
