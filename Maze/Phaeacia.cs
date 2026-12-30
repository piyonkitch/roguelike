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
    // 9階「パイエーケス人の国」（原作『オデュッセイア』第6〜13歌）。
    // 敵のいない町。王妃に頼むと宴が開かれ、歌い手がこの冒険の歌を歌い、王が贈り物を1つくれる。円盤投げと市は、しなくてもよい。
    // 港の > が故郷への船。地図は作り変えず、いつも同じ町（市の品だけが毎回変わる）
    //

    // パイエーケス人。戦わない。地図の文字は人間なので '@'（紫）
    [Serializable]
    class Phaeacian : Entity
    {
        public enum Role { Nausicaa, Arete, Alcinous, Demodocus, Euryalus }
        public readonly Role role;
        internal bool wasNextTo;        // 前のターンも Hero が隣にいた（同じ話を繰り返さないため）

        public Phaeacian(MazeAlgo maze, Role role) : base(maze)
        {
            this.role = role;
            name = role.ToString();
            graph = graphOrig = '@';
            hit = hitmax = 10;
            strength = strengthmax = 0;
            toughness = 0;
            levitation = true;
        }

        public override bool isNonHostile { get { return true; } }
        public override Color mapColor { get { return Color.Purple; } }
    }

    // 王の贈り物と、市の品。中に本物の物（thing）が入っている。Hero が1度ぶつかると説明と値段、もう1度ぶつかると手に入る。
    // 床の物ではないので、誰も拾えず、上も通れない（Entity.tryMove()）
    [Serializable]
    class Offer : Entity
    {
        public readonly Entity thing;
        public readonly int price;      // 市の値段。0 なら王の贈り物
        public bool shown;              // 説明を見せた（次にぶつかると手に入る）

        public Offer(MazeAlgo maze, Entity thing, int price, int x, int y) : base(maze)
        {
            this.thing = thing;
            this.price = price;
            graph = graphOrig = thing.graphOrig;
            hit = hitmax = 1;
            levitation = true;
            xpos = x; ypos = y;
        }

        public bool isGift { get { return price == 0; } }
        public override string name { get { return thing == null ? "" : thing.name; } set { } }
        public override bool isNonHostile { get { return true; } }
        public override Color mapColor { get { return thing is GuardDog ? thing.mapColor : isGift ? Color.DarkGoldenrod : Color.Teal; } }
    }

    // 円盤投げの場所の印。graph '0'（円いもの）。上を歩ける
    [Serializable]
    class DiscusMark : Entity
    {
        public enum Kind { Ring, Best, Landed }     // 投げる円、若者たちの記録、落ちた円盤
        public readonly Kind kind;

        public DiscusMark(MazeAlgo maze, Kind kind, int x, int y) : base(maze)
        {
            this.kind = kind;
            name = kind == Kind.Ring ? "円盤投げの円" : kind == Kind.Best ? "若者たちの記録" : "円盤";
            graph = graphOrig = '0';
            hit = hitmax = 1;
            levitation = true;
            xpos = x; ypos = y;
        }

        public override bool isNonHostile { get { return true; } }
        public override Color mapColor { get { return kind == Kind.Ring ? Color.Gray : kind == Kind.Best ? Color.Purple : Color.SaddleBrown; } }
    }

    //
    // 金銀の番犬（ヘーパイストスが作った、アルキノオスの宮殿の番犬）。2頭で1つの贈り物。
    // 金の犬は近くの敵へかかっていき、銀の犬は Hero のそばを守る。倒れても、しばらくすると起き上がる。物は拾わない
    //
    [Serializable]
    class GuardDog : Companion
    {
        public const int DownTurns = 30;        // 倒れてから起き上がるまで
        const int GoldRange = 4;                // 金の犬がかかっていく敵の、Hero からの距離
        public readonly bool silver;
        public int downTurns;

        public GuardDog(MazeAlgo maze, bool silver) : base(maze)
        {
            this.silver = silver;
            name = silver ? "銀の番犬" : "金の番犬";
            graph = graphOrig = 'W';
            hit = hitmax = 15;         // 強さは、固さ8の胸当て・竪琴と同じくらい役に立つように決めた（floor-9.md）
            mp = mpmax = 0;
            strength = strengthmax = silver ? 6 : 8;
            toughness = silver ? 5 : 3;
            levitation = true;
        }

        public override Color mapColor { get { return isDown ? Color.Gray : silver ? Color.SteelBlue : Color.DarkGoldenrod; } }
        public override bool gainsLevels { get { return false; } }      // 作り物なので育たない
        public bool isDown { get { return hit <= 0; } }

        // 倒れても死体にならず、その場で止まる。Logic.prepareGifts() が数えて起こす
        public override void becomeCorpse()
        {
            hit = 0;
            downTurns = DownTurns;
            frozen = charmed = polymorphed = 0;
            frozenBy = null;
        }

        protected override void doMove(MazeAlgo maze, List<Entity> entitylist, Entity hero)
        {
            if (isInactive || onRaft) return;
            Entity foe = null;
            foreach (Entity e in entitylist)
            {
                if (!isFoe(e) || !maze.isVisible(e.xpos, e.ypos)) continue;
                // 金: Hero から GoldRange マス以内の敵へ。銀: 自分か Hero の隣に来た敵だけ
                if (silver ? Dist(e, this) > 1 && Dist(e, hero) > 1 : Dist(e, hero) > GoldRange && Dist(e, this) > 1) continue;
                if (foe == null || Dist(e, this) < Dist(foe, this)) foe = e;
            }
            if (foe != null && polymorphed <= 0)
            {
                string r = safeRoute(maze, entitylist, foe.xpos, foe.ypos, true, true);
                if (r == "") r = safeRoute(maze, entitylist, foe.xpos, foe.ypos, true, false);    // 狭い道に仲間がいる
                if (r != "" && r.Length <= GoldRange * 2) { manualmove(r.Substring(0, 1), maze, entitylist); return; }
            }
            string follow = routeToFollow(maze, entitylist, hero);
            if (follow.Length > (silver ? 1 : 2)) manualmove(follow.Substring(0, 1), maze, entitylist);
        }
    }

    // デーモドコスの竪琴。奏でると、Hero から見えている敵がみな手を止めて聞き入る。何度でも使えるが、次に奏でるまで間がいる。Hero だけが持つ
    [Serializable]
    class Lyre : Entity
    {
        public const int CharmTurns = 8, WaitTurns = 30;
        public int wait;                        // 次に奏でられるまでのターン数
        internal static bool played;            // 奏でた。次の Logic.tick() が敵の手を止める（使った者から Logic は見えないため）

        public Lyre(MazeAlgo maze) : base(maze)
        {
            graph = graphOrig = '(';
            hit = hitmax = 1;
        }

        public override string name { get { return "デーモドコスの竪琴" + (wait > 0 ? "（あと" + wait + "）" : ""); } set { } }
        public override Color mapColor { get { return Color.DarkGoldenrod; } }
        public override bool isUsable() { return true; }
        public override bool isReusable { get { return true; } }

        public override void use(Entity user)
        {
            CombatLog.SetUseEffect(user, UseEffect.Lyre, wait <= 0);
            if (wait > 0)
            {
                Console.WriteLine("弦がまだ震えている。あと {0} ターンは奏でられない", wait);
                return;
            }
            wait = WaitTurns;
            played = true;
            Console.WriteLine("{0} は竪琴を奏でた…", user.name);
        }

        public override void pickup(Entity user)
        {
            user.itemlist.Add(new Item(this));
            if (!user.suppressConsole) Console.WriteLine("{0} は {1} を拾った", user.name, name);
        }
    }

    // 9階のクエストの進み具合
    [Serializable]
    class PhaeaciaQuest
    {
        public const int GoldPerDeed = 20;      // 歌われた手柄1つにつき、王がくれる金貨
        public const int Throws = 3, WinDistance = 10, MaxWindups = 3;

        public bool triggered;      // 国に着いた
        public bool advised;        // ナウシカアーに、王妃に頼むよう教わった
        public bool kingAsked;      // 宴の前に王に話しかけた（王は黙って王妃を見る）
        public bool feast;          // 王妃に頼んで、宴が開かれた
        public bool song;           // デーモドコスが歌った
        public bool gift;           // 贈り物を1つ選んだ
        public bool completed;      // 故郷への船に乗った
        public bool taunted;        // エウリュアロスにからかわれた
        public int throws;          // 円盤を投げた回数
        public int windups;         // 今、体を回した回数
        public int best;            // 一番遠くまで投げた距離
        public bool sword;          // 銀の柄の剣をもらった
    }

    partial class Logic
    {
        internal const int PhaeaciaFloor = 9;
        public PhaeaciaQuest phaeaciaQuest = new PhaeaciaQuest();

        // 町の地図。~ 海、, 砂浜、# 建物の壁、< 着く所、> 船。
        // N ナウシカアー、A 王妃アレーテー、K 王アルキノオス、D デーモドコス、E エウリュアロス、1・2 贈り物、g・s 金銀の番犬、m 市の品、o 円盤投げの円
        internal static readonly string[] PhaeaciaMap =
        {
            "~~~~~~~~~~~~~~~~~~~~",
            "~~................~~",
            "~~..############..~~",
            "~~..#...A..K...#..~~",
            "~~..#..........#..~~",
            "~~..#..1....2..#..~~",
            "~~..#..........#..~~",
            "~~..#..D.......#..~~",
            "~,,.#..........#..~~",
            "~,,.#####..#####..~~",
            "~<,,....g..s......~~",
            "~,,N..............~~",
            "~~,..m.m.m.m.m.m..>~",
            "~~................~~",
            "~~................~~",
            "~~...###########..~~",
            "~~.Eo.............~~",
            "~~...###########..~~",
            "~~................~~",
            "~~~~~~~~~~~~~~~~~~~~",
        };
        const int LaneStart = 5;                    // 円盤が飛ぶ道の始まり（円のすぐ東の列）

        // Hero が王の宮殿の中にいるか（戦闘ビューの背景に使う）
        internal bool isInPalace { get { return floor == PhaeaciaFloor && hero.xpos >= 4 && hero.xpos <= 15 && hero.ypos >= 2 && hero.ypos <= 9; } }

        private static int[] townCell(char c)
        {
            for (int y = 0; y < Constant.NGRID; y++) { int x = PhaeaciaMap[y].IndexOf(c); if (x >= 0) return new[] { x, y }; }
            return null;
        }

        // ── 地図 ──

        private void carvePhaeacia()
        {
            for (int y = 0; y < Constant.NGRID; y++)
                for (int x = 0; x < Constant.NGRID; x++) maze.setWall(x, y, PhaeaciaMap[y][x] == '#');
            maze.setTerrain(string.Concat(PhaeaciaMap));
        }

        private void placePhaeacia()
        {
            Random rnd = Rng.Create();
            foreach (var p in new[] { Tuple.Create('N', Phaeacian.Role.Nausicaa), Tuple.Create('A', Phaeacian.Role.Arete), Tuple.Create('K', Phaeacian.Role.Alcinous),
                                      Tuple.Create('D', Phaeacian.Role.Demodocus), Tuple.Create('E', Phaeacian.Role.Euryalus) })
            {
                int[] at = townCell(p.Item1);
                entitylist.Add(new Phaeacian(maze, p.Item2) { xpos = at[0], ypos = at[1] });
            }
            int[] ship = townCell('>'), ring = townCell('o');
            entitylist.Add(new Stair(maze) { xpos = ship[0], ypos = ship[1] });
            entitylist.Add(new DiscusMark(maze, DiscusMark.Kind.Ring, ring[0], ring[1]));
            entitylist.Add(new DiscusMark(maze, DiscusMark.Kind.Best, ring[0] + PhaeaciaQuest.WinDistance, ring[1]));

            // 王の贈り物: 青銅の胸当て、デーモドコスの竪琴、金銀の番犬（宮殿の門の両側）
            Action<char, Entity> gift = (c, thing) => { int[] at = townCell(c); entitylist.Add(new Offer(maze, thing, 0, at[0], at[1])); };
            gift('1', new Armor(maze, 1) { name = "青銅の胸当て", hardness = 8 });      // 1階の鎧（革）を元にすると錆びない
            gift('2', new Lyre(maze));
            gift('g', new GuardDog(maze, false));
            gift('s', new GuardDog(maze, true));

            // 市: いつもある品と、日替わりの品
            var goods = new List<KeyValuePair<Entity, int>>
            {
                new KeyValuePair<Entity, int>(Potion.Create(maze, "Healing Potion"), HealingPrice),
                new KeyValuePair<Entity, int>(Scroll.Create(maze, "Scroll of Enchant Weapon"), EnchantPrice),
                new KeyValuePair<Entity, int>(Scroll.Create(maze, "Scroll of Enchant Armor"), EnchantPrice),
            };
            var extra = new List<KeyValuePair<Entity, int>>
            {
                new KeyValuePair<Entity, int>(Potion.Create(maze, "Healing Potion"), HealingPrice),
                new KeyValuePair<Entity, int>(Potion.Create(maze, "Gain Strength Potion"), StrengthPrice),
                new KeyValuePair<Entity, int>(new Weapon(maze, 5), WeaponPrice),
                new KeyValuePair<Entity, int>(new Armor(maze, 6), ArmorPrice),
                new KeyValuePair<Entity, int>(Scroll.Create(maze, "Scroll of Protect Armor"), ProtectPrice),
            };
            goods.AddRange(extra.OrderBy(o => rnd.Next()).Take(rnd.Next(1, 4)));
            int row = townCell('m')[1], gx = -1;
            foreach (var good in goods.OrderBy(o => rnd.Next()))
            {
                gx = PhaeaciaMap[row].IndexOf('m', gx + 1);
                entitylist.Add(new Offer(maze, good.Key, good.Value, gx, row));
            }

            // Companion は人や品より先に置かれているので、重なっていたら置き直す
            foreach (Entity c in companions)
            {
                if (c is Companion comp && comp.isInactive) continue;
                for (int tries = 0; tries < 100 && entitylist.Any(e => e != c && e.xpos == c.xpos && e.ypos == c.ypos); tries++) placeCompanionNearHero(c);
            }
        }

        // 9階に着くころの金貨は、歌のお礼を足して550枚くらい（ボットで測った）。全部は買えない値段にする
        const int HealingPrice = 50, EnchantPrice = 120, StrengthPrice = 180, WeaponPrice = 200, ArmorPrice = 200, ProtectPrice = 60;

        // ── Hero が人・品・円盤にぶつかったとき ──

        // Hero が dir へ進もうとした。ここで済んだら true（そのターンは動かない）
        private bool phaeaciaStep(string dir, int tx, int ty)
        {
            if (floor != PhaeaciaFloor || hero.charmed > 0 || hero.frozen > 0) return false;
            if (discusStep(dir)) return true;
            Entity at = entitylist.FirstOrDefault(e => (e is Offer || e is Phaeacian) && e.xpos == tx && e.ypos == ty);
            if (at is Offer o) { if (o.isGift) lookAtGift(o); else lookAtGoods(o); return true; }
            if (at is Phaeacian p) { p.wasNextTo = false; return true; }       // もう一度話しかける（updatePhaeaciaQuest() が話す）
            if (tx >= 0 && ty >= 0 && tx < Constant.NGRID && ty < Constant.NGRID && maze.isWall(tx, ty) && hero.weapon is Weapon w && w.isPickaxe)
            {
                Console.WriteLine("よその国の建物を壊すわけにはいかない");
                return true;
            }
            return false;
        }

        private void lookAtGoods(Offer o)
        {
            o.thing.identify(hero);         // 市の人が何の品か教えてくれる
            if (!o.shown)
            {
                o.shown = true;
                Console.WriteLine("市の品：{0}、金貨 {1} 枚（もう一度ぶつかると買う。持っている金貨 {2} 枚）", o.name, o.price, hero.gold);
                return;
            }
            if (hero.gold < o.price)
            {
                Console.WriteLine("{0} は金貨 {1} 枚。金貨が足りない（{2} 枚）", o.name, o.price, hero.gold);
                return;
            }
            hero.gold -= o.price;
            Console.WriteLine("{0} を金貨 {1} 枚で買った", o.name, o.price);
            takeOffer(o);
        }

        private void lookAtGift(Offer o)
        {
            PhaeaciaQuest q = phaeaciaQuest;
            bool dogs = o.thing is GuardDog;
            if (!q.song)
            {
                Console.WriteLine(dogs ? "金と銀の番犬の像だ。鍛冶の神ヘーパイストスが作ったという" : "王の宝の {0} だ。勝手に触るわけにはいかない", o.name);
                return;
            }
            if (!o.shown)
            {
                foreach (Offer g in entitylist.OfType<Offer>().Where(g => g.isGift)) g.shown = g == o || (dogs && g.thing is GuardDog);
                if (dogs) Console.WriteLine("金と銀の番犬、2頭。金の犬は敵にかかっていき、銀の犬はあなたを守る。倒れても、しばらくすると起き上がる。");
                else if (o.thing is Lyre) Console.WriteLine("デーモドコスの竪琴。奏でると、見えている敵がみな {0} ターン手を止める。何度でも使える（{1} ターンごと）。", Lyre.CharmTurns, Lyre.WaitTurns);
                else Console.WriteLine("{0}。固さ {1} で、錆びない。", o.name, ((Armor)o.thing).hardness);
                Console.WriteLine("（もう一度ぶつかると、これに決める。もらえるのは1つだけ）");
                return;
            }
            q.gift = true;
            Phaeacian king = entitylist.OfType<Phaeacian>().First(p => p.role == Phaeacian.Role.Alcinous);
            if (dogs)
            {
                Console.WriteLine("番犬の像が身を震わせて、動き出した！ 2頭の番犬が仲間になった");
                CombatLog.AddTalk(king, hero, "番犬たちよ、この客人を守れ");
                CombatLog.AddSound(Sfx.Reward);
                foreach (Offer g in entitylist.OfType<Offer>().Where(g => g.thing is GuardDog).ToList())
                {
                    GuardDog dog = (GuardDog)g.thing;
                    entitylist.Remove(g);
                    dog.xpos = g.xpos; dog.ypos = g.ypos;
                    companions.Add(dog);
                    entitylist.Add(dog);
                }
            }
            else
            {
                Console.WriteLine("王から {0} をもらった", o.name);
                CombatLog.AddGive(king, hero, o.thing, 0, true);
                takeOffer(o, true);
            }
            entitylist.RemoveAll(e => e is Offer g && g.isGift);
            Console.WriteLine("港に船の用意ができた。東の > から乗り込める。");
        }

        private void takeOffer(Offer o, bool quiet = false)
        {
            entitylist.Remove(o);
            if (!quiet) CombatLog.AddPickup(hero, o.thing);
            hero.suppressConsole = true;
            o.thing.pickup(hero);
            hero.suppressConsole = false;
            o.thing.graph = ' ';
        }

        // ── 円盤投げ ──

        private readonly Random discusRnd = Rng.Create();
        // 体を回した回数ごとの、足が円から出る確率（%）と、飛ぶ距離
        internal static readonly int[] FoulChance = { 10, 25, 45 };
        const int DiscusBase = 4, DiscusPerWindup = 2;

        // 円の上で ← なら体を回し、→ なら投げる。上・下なら円から出る
        private bool discusStep(string dir)
        {
            PhaeaciaQuest q = phaeaciaQuest;
            DiscusMark ring = entitylist.OfType<DiscusMark>().FirstOrDefault(m => m.kind == DiscusMark.Kind.Ring);
            bool inRing = ring != null && ring.xpos == hero.xpos && ring.ypos == hero.ypos;
            if (!inRing || q.sword || q.throws >= PhaeaciaQuest.Throws || (dir != "←" && dir != "→")) { q.windups = 0; return false; }
            if (dir == "←")
            {
                if (q.windups >= PhaeaciaQuest.MaxWindups)
                {
                    Console.WriteLine("目が回る…もう投げるしかない（→ で投げる）");
                    return true;
                }
                bool foul = discusRnd.Next(100) < FoulChance[q.windups];
                q.windups++;
                CombatLog.AddDiscus(hero, q.windups, -1, foul);
                if (!foul)
                {
                    Console.WriteLine("円盤を持って、ぐるりと体を回した（{0}回）", q.windups);
                    return true;
                }
                q.windups = 0;
                q.throws++;
                Console.WriteLine("勢いあまって円から足が出た！ この1投は無効だ（残り {0} 投）", PhaeaciaQuest.Throws - q.throws);
            }
            else
            {
                int far = Math.Max(1, DiscusBase + hero.strength + q.windups * DiscusPerWindup + discusRnd.Next(-1, 2));
                CombatLog.AddDiscus(hero, q.windups, far, false);
                q.windups = 0;
                q.throws++;
                q.best = Math.Max(q.best, far);
                int x = ring.xpos + far;
                entitylist.RemoveAll(e => e is DiscusMark m && m.kind == DiscusMark.Kind.Landed);
                if (x < Constant.NGRID && !maze.isBlocked(x, ring.ypos)) entitylist.Add(new DiscusMark(maze, DiscusMark.Kind.Landed, x, ring.ypos));
                Console.WriteLine("円盤が飛んだ！ {0} マス{1}（残り {2} 投）", far, maze.isBlocked(Math.Min(x, Constant.NGRID - 1), ring.ypos) ? "、海まで届いた！" : "", PhaeaciaQuest.Throws - q.throws);
                if (far >= PhaeaciaQuest.WinDistance)
                {
                    winSword();
                    return true;
                }
            }
            if (q.throws >= PhaeaciaQuest.Throws)
            {
                string s = q.best > 0 ? "いちばん遠くて " + q.best + " マスか。惜しかったな" : "やはり、競技は苦手のようだな";
                Console.WriteLine("Euryalus：「{0}」", s);
            }
            return true;
        }

        private void winSword()
        {
            phaeaciaQuest.sword = true;
            Weapon sword = new Weapon(maze, 2) { name = "銀の柄の剣", sharpness = 7, sweep = true };      // 2階の武器（Mace）を元にすると錆びない
            sword.graph = ' ';
            hero.itemlist.Add(new Item(sword));
            Console.WriteLine("若者たちの記録を越えた！ Euryalus：「無礼を許してくれ。この銀の柄の剣を受け取ってほしい」");
            Console.WriteLine("銀の柄の剣をもらった（鋭さ {0}、錆びない。ひと振りで、隣にいる敵すべてを斬る）", sword.sharpness);
            CombatLog.AddGive(entitylist.OfType<Phaeacian>().First(p => p.role == Phaeacian.Role.Euryalus), hero, sword, 0, true);
        }

        // ── 毎ターンの処理 ──

        // 生き物が動く前: 倒れた番犬を起こす、竪琴の音を聞かせる
        private void prepareGifts()
        {
            foreach (GuardDog d in companions.OfType<GuardDog>())
            {
                if (!d.isDown || d.isInactive || --d.downTurns > 0) continue;
                // 上に誰かが立っていたら、どくまで待つ
                if (entitylist.Any(e => e != d && e.xpos == d.xpos && e.ypos == d.ypos && e.hit > 0 && (e.isPartyMember || char.IsLetter(e.graph)))) continue;
                d.hit = d.hitmax;
                Console.WriteLine("{0} が身を震わせて起き上がった", d.name);
            }
            if (Lyre.played)
            {
                Lyre.played = false;
                int n = 0;
                foreach (Entity e in entitylist)
                {
                    if (e.isPartyMember || e.hit <= 0 || !char.IsLetter(e.graph) || e.isNonHostile || e.frozen > 0 || !isEntitySeeable(e)) continue;
                    e.frozen = Lyre.CharmTurns;
                    e.frozenBy = hero;          // 「竪琴に聞き入っている」の印（戦闘ビューの絵。凍傷は Ice Jelly のときだけ）
                    n++;
                }
                Console.WriteLine(n > 0 ? "敵が手を止めて、うっとりと聞き入っている（{0} ターン）" : "美しい音色が響いた", Lyre.CharmTurns);
            }
            foreach (Item i in hero.itemlist)
                if (i.entity is Lyre l && l.wait > 0) l.wait--;
        }

        // Hero が隣に来た人の話。1ターンに1人
        private void updatePhaeaciaQuest()
        {
            if (floor != PhaeaciaFloor) return;
            PhaeaciaQuest q = phaeaciaQuest;
            if (!q.triggered)
            {
                q.triggered = true;
                Console.WriteLine("ここはパイエーケス人の国。客をもてなし、船で故郷へ送ってくれる海の民の町だ。");
            }
            foreach (Phaeacian p in entitylist.OfType<Phaeacian>().ToList())
            {
                bool next = Math.Abs(p.xpos - hero.xpos) + Math.Abs(p.ypos - hero.ypos) == 1;
                bool arrived = next && !p.wasNextTo;
                p.wasNextTo = next;
                if (arrived) { talkTo(p); return; }
            }
        }

        private void talkTo(Phaeacian p)
        {
            PhaeaciaQuest q = phaeaciaQuest;
            string s;
            switch (p.role)
            {
                case Phaeacian.Role.Nausicaa:
                    s = !q.feast ? "東の宮殿へ。王より先に、王妃アレーテーに頼みなさい" : "故郷に帰っても、私のことを思い出してね";
                    q.advised = true;
                    break;

                case Phaeacian.Role.Arete:
                    if (!q.feast) { holdFeast(p); return; }
                    s = !q.song ? "歌い手デーモドコスの歌を聞いておいきなさい" : !q.gift ? "王の贈り物を、1つ選びなさい" : "よい旅を。港で船が待っています";
                    break;

                case Phaeacian.Role.Alcinous:
                    if (!q.feast)
                    {
                        if (!q.kingAsked) Console.WriteLine("王アルキノオスは何も言わず、隣の王妃のほうを見た。");
                        q.kingAsked = true;
                        CombatLog.AddTalk(p, hero, "……");
                        return;
                    }
                    s = !q.song ? "まずは歌を聞こう。デーモドコスのそばへ" : !q.gift ? "胸当てか、竪琴か、門の番犬か。1つ選ぶがよい" : "海の神が、送った船を石にするという予言があってな…";
                    break;

                case Phaeacian.Role.Demodocus:
                    if (q.feast && !q.song) { singDeeds(p); return; }
                    s = !q.feast ? "宴が始まれば、歌いましょう" : "あなたの歌は、ずっと歌い継がれるでしょう";
                    break;

                default:
                    if (q.sword) s = "見事な腕前だった";
                    else if (q.throws >= PhaeaciaQuest.Throws) s = "競技は、もう終わりだ";
                    else
                    {
                        s = "競技の心得はなさそうだな。円盤投げで、我らの記録 " + PhaeaciaQuest.WinDistance + " マスに届くかな？";
                        if (!q.taunted) Console.WriteLine("（隣の円 0 に入って、← で体を回して勢いをつけ、→ で投げる。{0} 投まで。回しすぎると足が円から出る）", PhaeaciaQuest.Throws);
                        q.taunted = true;
                    }
                    break;
            }
            Console.WriteLine("{0}：「{1}」", p.name, s);
            CombatLog.AddTalk(p, hero, s);
        }

        private void holdFeast(Phaeacian arete)
        {
            phaeaciaQuest.feast = true;
            const string s = "お客人、まずは宴を。船の用意をさせましょう";
            Console.WriteLine("{0}：「{1}」", arete.name, s);
            foreach (Entity e in entitylist)
            {
                if (!isActiveParty(e)) continue;
                e.hit = e.hitmax;
                if (e is Companion c) c.mp = c.mpmax;
            }
            Console.WriteLine("宴が開かれた！ 焼いた肉とパンと葡萄酒で、みなの HP と MP が満タンになった。");
            Console.WriteLine("歌い手デーモドコスが竪琴を手に取った。そばへ行ってみよう。");
            CombatLog.AddFeast(arete, hero, s);
        }

        // これまでの手柄（歌の一節）
        internal List<string> heroDeeds()
        {
            var list = new List<string>();
            Func<int, IEnumerable<Entity>> on = f => savedFloors.ContainsKey(f) ? savedFloors[f].entitylist : Enumerable.Empty<Entity>();
            if (on(3).OfType<Satyr>().Any(s => s.isQuestGiver && s.questCompleted)) list.Add("機織りの杼を、老いたサテュロスに届け");
            if (gemQuest.IsCompleted) list.Add("四つの宝石を、玉座の間に戻し");
            if (polyphemusQuest.completed) list.Add("一つ目の巨人を打ち負かし");
            if (straitQuest.completed) list.Add("スキュラと渦の海峡を越え");
            if (underworldQuest.completed) list.Add("冥府へ下って、予言者に会い");
            if (on(7).OfType<Elpenor>().Any(e => e.questCompleted)) list.Add("友の墓に、櫂を立て");
            if (calypsoQuest.completed) list.Add("筏で、荒れる海を渡った");
            return list;
        }

        private void singDeeds(Phaeacian singer)
        {
            phaeaciaQuest.song = true;
            List<string> deeds = heroDeeds();
            Console.WriteLine("{0} が竪琴を鳴らして歌い始めた。", singer.name);
            foreach (string d in deeds) Console.WriteLine("　♪ {0}…", d);
            if (deeds.Count == 0) Console.WriteLine("　♪ 名も知らぬ旅人、海より来たる…");
            int gold = deeds.Count * PhaeaciaQuest.GoldPerDeed;
            hero.gold += gold;
            // 戦闘ビューでは、終わりのほうの2つだけを歌う（全部だと長い）
            List<string> shown = deeds.Count > 0 ? deeds.Skip(Math.Max(0, deeds.Count - 2)).ToList() : new List<string> { "名も知らぬ旅人、海より来たる" };
            for (int i = 0; i < shown.Count; i++) CombatLog.AddTalk(singer, hero, "♪ " + shown[i] + "…", i == shown.Count - 1 ? gold : 0);
            if (gold > 0) Console.WriteLine("歌を聞いた王が、手柄 {0} つに金貨 {1} 枚をくれた。", deeds.Count, gold);
            Console.WriteLine("Alcinous：「贈り物を1つ選ぶがよい。青銅の胸当て [ か、竪琴 ( か、門の番犬 W か」");
        }

        // 港の船（>）に乗ろうとした
        private void boardShip()
        {
            PhaeaciaQuest q = phaeaciaQuest;
            if (!q.feast) { Console.WriteLine("船乗り：「王妃さまのお許しがなければ、船は出せないよ」"); return; }
            if (!q.song) { Console.WriteLine("船乗り：「宴が終わるまで、船は出ないよ。デーモドコスの歌を聞いてきたらどうだい」"); return; }
            if (!q.gift) { Console.WriteLine("船乗り：「王さまの贈り物を、まだ選んでいないだろう？」"); return; }
            if (!q.completed)
            {
                q.completed = true;
                Console.WriteLine("★ パイエーケス人の船に乗り込んだ！ 故郷イタケーへの道が開けた。クエスト達成！ ★");
                CombatLog.AddSound(Sfx.Reward);
            }
            Console.WriteLine("船は故郷イタケーへ向かう…（続きの階は、まだ作っているところ）");
        }
    }
}
