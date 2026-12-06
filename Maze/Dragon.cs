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
    [Serializable]
    class Dragon : Entity
    {
        Random rnd = Rng.Create();

        public Dragon(MazeAlgo maze) : base(maze) {
            graph = graphOrig = 'D';
            name = "Dragon";
            hit = hitmax = 10;
            strength = strengthmax = 4;
            toughness = 4;
        }

        // 見えない者（透明のクローク）に攻撃されてから、手探りで炎を吐くターン数
        [System.Runtime.Serialization.OptionalField] int gropeTurns;
        public override void beat(Entity attacker)
        {
            if (attacker != null && attacker.isInvisible) gropeTurns = 3;
        }

        // 炎が (tx,ty) まで届くか（壁を越えない）。隣は届く。縦か横に2マスなら間のマスが壁でないこと。
        // 斜め隣なら、角を作る2マスのどちらかが壁でないこと（両方が壁なら角の隙間を抜けられない）
        bool breathReaches(MazeAlgo maze, int tx, int ty)
        {
            int dx = tx - xpos, dy = ty - ypos;
            int d = Math.Abs(dx) + Math.Abs(dy);
            if (d <= 1) return true;
            if (dx == 0 || dy == 0) return !maze.isWall(xpos + dx / 2, ypos + dy / 2);
            return !maze.isWall(xpos + dx, ypos) || !maze.isWall(xpos, ypos + dy);
        }

        protected override void doMove(MazeAlgo maze, List<Entity> entitylist, Entity target)
        {
            String dir;

            // 炎: 2マス以内（縦横の歩数）で、間に壁のないパーティーメンバー（Hero・Companion）のうち一番近い者に吐く。
            // 炎は壁を越えない
            Entity victim = null;
            int victimDist = int.MaxValue;
            foreach (Entity e in entitylist)
            {
                if (!e.isPartyMember || e.hit <= 0 || e.isInvisible) continue;   // 見えない相手は狙えない
                if (e is Companion c && c.isInactive) continue;
                int d = Math.Abs(e.xpos - xpos) + Math.Abs(e.ypos - ypos);
                if (d > 2 || !breathReaches(maze, e.xpos, e.ypos)) continue;
                if (d < victimDist || (d == victimDist && rnd.Next(2) == 0)) { victim = e; victimDist = d; }
            }
            // 見えない者に攻撃されたばかりで、狙える相手がいなければ、手探りで適当な方向へ炎を吐く（そこにいれば当たる）
            bool groping = false;
            if (victim == null && gropeTurns > 0)
            {
                gropeTurns--;
                int gx = xpos + rnd.Next(-2, 3), gy = ypos + rnd.Next(-2, 3);
                bool inside = gx >= 0 && gy >= 0 && gx < Constant.NGRID && gy < Constant.NGRID;   // 地図の外には吐かない
                if (inside && Math.Abs(gx - xpos) + Math.Abs(gy - ypos) <= 2 && !(gx == xpos && gy == ypos) && breathReaches(maze, gx, gy))
                {
                    Console.WriteLine("{0} は見えない相手に向かって、手探りで炎を吐いた", name);
                    foreach (Entity e in entitylist)
                        if (e.isPartyMember && e.hit > 0 && e.xpos == gx && e.ypos == gy) { victim = e; break; }
                    if (victim == null) return;     // 誰もいない所に吐いた
                    groping = true;
                }
            }
            if (victim != null)
            {
                if (!groping) Console.WriteLine("{0} は {1} に炎を吐いた", name, victim.name);
                // 炎は鎧（固さ）では防げないが、サファイアの結界は効く（ダメージ 2〜3 から結界の値を引く）。
                // 鎧で防げると Dragon が「固い敵」の1つになってしまうので、鎧を着ても安心できない敵のままにし、
                // 結界の宝石（2階・3階の宝石クエスト）を集める意味を持たせる
                if (rnd.Next(100) < 30)             // 30%の確率でヒット
                {
                    int barrier = victim.getGemBarrier();
                    // 氷のクリスタルのチェインメールは炎をさらに2減らす（結界とは別に効く）
                    int iceGuard = victim.armor is CrystalMail ? CrystalMail.BreathGuard : 0;
                    int fire = rnd.Next(2) + 2;
                    int damage = Math.Max(0, fire - barrier - iceGuard);
                    if (iceGuard > 0 && fire - barrier > 0) Console.WriteLine("氷の鎧が炎を受け止めた");
                    if (barrier > 0) Entity.revealGemEffect(victim, Gem.GemAbility.Barrier);
                    if (damage == 0)
                    {
                        Console.WriteLine("炎は {0} の結界に阻まれた", victim.name);
                        CombatLog.Add(this, victim, CombatKind.Barrier, 0);
                        return;
                    }
                    victim.hit = victim.hit - damage;
                    CombatLog.Add(this, victim, CombatKind.Breath, damage);
                    if (victim.hit <= 0)
                    {
                        victim.becomeCorpse();      // 近接攻撃で倒れたときと同じく、死体になり持ち物を落とす
                        Console.WriteLine("{0} は {1} を倒した", name, victim.name);
                    }
                }
                else
                {
                    CombatLog.Add(this, victim, CombatKind.Breath, 0);
                }
                return;
            }
            else if (Math.Abs(target.xpos - xpos) + Math.Abs(target.ypos - ypos) <= 3)
            {
                dir = maze.walk(xpos, ypos, target.xpos, target.ypos);
                dir = (dir == "") ? "？" : maze.walk(xpos, ypos, target.xpos, target.ypos).Substring(0, 1); // 最短経路の最初の方向を得る
            }
            else
            {
                dir = "←→↑↓"[rnd.Next(4)].ToString();
            }

            // 仲間は攻撃しない。
            switch (dir)
            {
                case "←":
                    foreach (Entity e in entitylist)
                    {
                        if (e.xpos == xpos - 1 && e.ypos == ypos && (e.graph == graph)) return;
                    }
                    break;
                case "→":
                    foreach (Entity e in entitylist)
                    {
                        if (e.xpos == xpos + 1 && e.ypos == ypos && (e.graph == graph)) return;
                    }
                    break;
                case "↑":
                    foreach (Entity e in entitylist)
                    {
                        if (e.xpos == xpos && e.ypos == ypos - 1 && (e.graph == graph)) return;
                    }
                    break;
                case "↓":
                    foreach (Entity e in entitylist)
                    {
                        if (e.xpos == xpos && e.ypos == ypos + 1 && (e.graph == graph)) return;
                    }
                    break;
            }
            base.manualmove(dir, maze, entitylist);
        }
    }
}
