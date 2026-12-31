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

namespace Maze
{
    // エルペーノールの霊（7階）。原作『オデュッセイア』第10〜11歌: キルケーの館の屋根から落ちて死んだ部下で、
    // 冥府で最初に出会い、弔いと「墓に櫂を立ててくれ」を頼む。
    // Shade（冥府の霊）の1体として作る（絵・音は Shade と共通）。動かず、攻撃されず、櫂を届けてもらう依頼役
    [Serializable]
    class Elpenor : Shade
    {
        public const string OarName = "エルペーノール";   // 櫂（Weapon）の engraveName
        const int RewardGold = 50;

        public bool questCompleted { get; set; }
        bool wasAdjacent;

        public Elpenor(MazeAlgo maze) : base(maze)
        {
            name = "Elpenor";
        }

        public override bool isNonHostile { get { return true; } }
        internal override bool noticesCloak { get { return true; } }
        public override Color mapColor { get { return Color.LightSteelBlue; } }
        public override string wantedQuestItem { get { return questCompleted || hit <= 0 ? null : OarName; } }

        static Item FindOar(Entity pm)
        {
            foreach (Item i in pm.itemlist)
                if (i.entity is Weapon w && w.engraveName == OarName) return i;
            return null;
        }

        void Say(string line, Entity listener)
        {
            Console.WriteLine("{0}：「{1}」", name, line);
            CombatLog.AddTalk(this, listener, line);
        }

        void Complete(Item oar, Entity carrier, Entity hero, List<Entity> entitylist)
        {
            carrier.itemlist.Remove(oar);
            if (carrier.weapon == oar.entity) carrier.weapon = null;
            hero.gold += RewardGold;
            questCompleted = true;
            wasAdjacent = true;
            Console.WriteLine("{0}：「わたしの櫂だ…ありがとう。これを墓のしるしにして、やっと安らかに眠れる」（金貨{1}枚）", name, RewardGold);
            CombatLog.AddGive(carrier, this, oar.entity, RewardGold);
            // 弔われたエルペーノールの声で、ほかの冥府の霊たちは静まって消える
            List<Entity> shades = entitylist.Where(e => e is Shade && !(e is Elpenor) && e.hit > 0).ToList();
            foreach (Entity s in shades) entitylist.Remove(s);
            if (shades.Count > 0) Console.WriteLine("冥府の霊たちは静まり、消えていった…");
        }

        internal override void greetArrival(MazeAlgo maze, List<Entity> entitylist, Entity target)
        {
            wasAdjacent = false;
            doMove(maze, entitylist, target);       // 動かないので、ふだんの番と同じでよい
        }

        protected override void doMove(MazeAlgo maze, List<Entity> entitylist, Entity target)
        {
            if (!questCompleted)
            {
                foreach (Entity pm in entitylist.ToList())
                {
                    if (!pm.isPartyMember || pm.hit <= 0) continue;
                    if (pm is Companion c && c.isInactive) continue;
                    if (Math.Abs(pm.xpos - xpos) + Math.Abs(pm.ypos - ypos) > 1) continue;
                    Item oar = FindOar(pm);
                    if (oar != null) { Complete(oar, pm, target, entitylist); return; }
                }
            }

            bool adjacent = Math.Abs(target.xpos - xpos) + Math.Abs(target.ypos - ypos) <= 1;
            bool justArrived = adjacent && !wasAdjacent;   // Hero が隣に来た最初のターンだけ話す
            wasAdjacent = adjacent;
            if (!justArrived) return;
            if (questCompleted)
                Say("ありがとう…あなたが無事に故郷へ帰れるよう祈っている", target);
            else
                Say("わたしはエルペーノール。魔女の館の屋根から落ちて死んだ…。わたしの櫂を見つけて、ここへ持ってきてくれ。それを墓のしるしにしたい", target);
        }
    }
}
