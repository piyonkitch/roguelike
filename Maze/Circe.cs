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

using System.Runtime.Serialization;
using System.Xml;

namespace Maze
{
    // キルケー。Iceの「動かず隣接時に状態異常を付与する」パターンを踏襲する
    [Serializable]
    class Circe : Entity
    {
        Random rnd = Rng.Create();

        public Circe(MazeAlgo maze) : base(maze)
        {
            name = "Circe";
            graph = graphOrig = 'X';
            hit = hitmax = 8;
            strength = strengthmax = 2;
            toughness = 1;
        }

        // モーリュの根を持つ者に魔法を破られて降参したか（原典どおり、以後は味方としてテイレシアスへ案内する）
        public bool yielded { get; set; }
        public override bool isNonHostile { get { return yielded; } }

        protected override void doMove(MazeAlgo maze, List<Entity> entitylist, Entity target)
        {
            if (yielded) return;   // 降参したあとは誰も豚にしない

            // モーリュの根を持つパーティメンバーが隣に来たら、魔法が効かないことを悟って降参する
            Entity bearer = entitylist.FirstOrDefault(e => e.isPartyMember && e.hit > 0 &&
                Math.Abs(e.xpos - xpos) + Math.Abs(e.ypos - ypos) <= 1 &&
                e.itemlist.Any(item => item.entity is MolyRoot));
            if (bearer != null)
            {
                yielded = true;
                foreach (Entity e in entitylist)
                    if (e.isPartyMember) e.polymorphed = 0;   // 豚にした者を元に戻す
                Console.WriteLine("キルケー：「わたしの杖が効かない…！ モーリュの根を持つあなたは、ただの旅人ではないのね」");
                Console.WriteLine("キルケー：「故郷へ帰る道を知りたいなら、冥府の奥にいる盲目の予言者テイレシアスに会いなさい。帰り道を知るのは彼だけよ」");
                CombatLog.AddTalk(this, bearer, "杖が効かない…！ 帰り道を知りたいなら、冥府の奥の盲目の予言者テイレシアスに会いなさい");
                // 館を守っていた狼と獅子も、おとなしくなる（CirceBeast は自分の doMove() でも yielded を見る）
                bool beasts = false;
                foreach (Entity e in entitylist)
                    if (e is CirceBeast b && b.hit > 0) { b.tamed = true; beasts = true; }
                if (beasts) Console.WriteLine("館の狼と獅子は尾を振り、おとなしくなった");
                return;
            }

            foreach (Entity e in entitylist)
            {
                if (!e.isPartyMember || e.hit <= 0 || e.isInvisible) continue;   // 見えない相手には杖を向けられない
                if (Math.Abs(e.xpos - xpos) + Math.Abs(e.ypos - ypos) > 1) continue;
                if (e.polymorphed > 0) continue;
                if (e.itemlist.Any(item => item.entity is MolyRoot)) continue; // モーリュの根で無効化

                if (rnd.Next(100) < 30)
                {
                    e.polymorphed = rnd.Next(4) + 4; // 4〜7ターン
                    Console.WriteLine("キルケーの杖が {0} を豚に変えてしまった！", e.name);
                    CombatLog.Add(this, e, CombatKind.Polymorph, 0);
                }
            }
        }
    }
}
