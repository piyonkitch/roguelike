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
    // Dwarf の鍛冶屋（2階に1人。graph 'd'、地図は金色）。動かず、攻撃されない（isNonHostile）。
    // Hero がぶつかると（Logic.heroStep()）、金貨と引きかえに仕事をする。優先順:
    //   錆びた武器を直す・錆びた鎧を直す（金貨 RepairPrice。錆で下がった1を戻し、錆を落とす）
    //   → 武器か鎧を +1 鍛える（金貨 enchantPrice。頼むたびに EnchantStep ずつ高くなる。武器の強さが鎧の固さ以下なら武器、それ以外は鎧）
    // 金貨に使い道を作るため（それまで金貨は集めても使えなかった）
    [Serializable]
    class DwarfSmith : Entity
    {
        public const int RepairPrice = 10;
        public const int FirstEnchantPrice = 30;
        public const int EnchantStep = 10;
        public int enchantPrice = FirstEnchantPrice;
        bool wasAdjacent;
        [OptionalField] bool gemsAsked;         // 宝石を祭壇に戻すよう頼んだ
        [OptionalField] bool pickaxeGiven;      // お礼のつるはしを渡した
        internal static bool gemsReturned;      // 4つの宝石がすべて祭壇に戻った。Logic.tick() が毎ターン入れる

        public DwarfSmith(MazeAlgo maze) : base(maze)
        {
            name = "Dwarf Smith";
            graph = graphOrig = 'd';
            hit = hitmax = 20;
            strength = strengthmax = 3;
            toughness = 2;
            levitation = true;
        }

        public override bool isNonHostile { get { return true; } }
        public override System.Drawing.Color mapColor { get { return System.Drawing.Color.Gold; } }

        void Say(string line, Entity to)
        {
            Lang.WriteLine("{0}：「{1}」", name, line);
            CombatLog.AddTalk(this, to, line);
        }

        // Hero が隣に来た最初のターンに、宝石のことを頼み（1回だけ）、商売の案内をする。
        // 宝石が4つとも祭壇に戻ったあとに会うと、お礼につるはしをくれる（1回だけ）。
        // target は Hero が透明のクロークを着ていると別の場所になるので、本物の Hero を見る
        protected override void doMove(MazeAlgo maze, List<Entity> entitylist, Entity target)
        {
            target = entitylist.OfType<Hero>().FirstOrDefault() ?? target;
            // 透明のクロークを着た Hero には、ぶつかられるまで気づかない
            bool adjacent = (!target.isInvisible || feltHero) && Math.Abs(target.xpos - xpos) + Math.Abs(target.ypos - ypos) <= 1;
            if (adjacent && gemsReturned && !pickaxeGiven)
            {
                GivePickaxe(maze, target);
                wasAdjacent = true;
                return;
            }
            if (adjacent && !gemsAsked && !gemsReturned)
            {
                gemsAsked = true;
                Say("玉座の宝石は、わしの一族が磨いたものだ。盗まれて困っておる。4つとも地下4階の祭壇に戻してくれたら、礼にわしのつるはしをやろう", target);
            }
            if (adjacent && !wasAdjacent)
                Say(Lang.F("金貨を払えば、錆を落としたり、武器や鎧を鍛えたりしてやろう。（ぶつかると頼める。直すのは{0}枚、鍛えるのは{1}枚）", RepairPrice, enchantPrice), target);
            wasAdjacent = adjacent;
        }

        internal override void greetArrival(MazeAlgo maze, List<Entity> entitylist, Entity target)
        {
            wasAdjacent = false;
            doMove(maze, entitylist, target);       // 動かないので、ふだんの番と同じでよい
        }

        void GivePickaxe(MazeAlgo maze, Entity hero)
        {
            pickaxeGiven = true;
            Weapon pick = Weapon.CreatePickaxe(maze);
            pick.graph = ' ';                   // 拾われた物と同じく、床には表示しない
            hero.itemlist.Add(new Item(pick));
            Say("宝石を戻してくれたのか！ 恩に着る。約束のつるはしだ。構えて壁にぶつかれば、壁を掘れるぞ", hero);
            Lang.WriteLine("{0} は {1} をもらった", hero.name, pick.name);
            CombatLog.AddGive(this, hero, pick, 0, true);
        }

        // Hero がぶつかったときの仕事。何かしたら true
        public bool Serve(Entity hero)
        {
            Weapon w = hero.weapon; Armor a = hero.armor;
            if (w != null && w.isRust) return Repair(hero, w, "武器");
            if (a != null && a.isRust) return Repair(hero, a, "鎧");
            if (w == null && a == null) { Say("鍛える物を身につけてから来な", hero); return false; }
            bool doWeapon = a == null || (w != null && w.sharpness <= a.hardness);
            if (hero.gold < enchantPrice) { Say(Lang.F("金貨が足りないな（{0}枚いる）", enchantPrice), hero); return false; }
            hero.gold -= enchantPrice;
            if (doWeapon) w.enchant(); else a.enchant();
            Say(Lang.F("{0}を鍛えてやった（+1）。金貨{1}枚だ", doWeapon ? w.name : a.name, enchantPrice), hero);
            CombatLog.AddGive(this, hero, doWeapon ? (Entity)w : a, 0);
            enchantPrice += EnchantStep;
            return true;
        }

        bool Repair(Entity hero, Entity gear, string what)
        {
            if (hero.gold < RepairPrice) { Say(Lang.F("錆を落とすには金貨{0}枚いるぞ", RepairPrice), hero); return false; }
            hero.gold -= RepairPrice;
            gear.repairRust();
            Say(Lang.F("{0}の錆を落としてやった。金貨{1}枚だ", what, RepairPrice), hero);
            CombatLog.AddGive(this, hero, gear, 0);
            return true;
        }
    }
}
