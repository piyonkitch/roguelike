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
using System.Runtime.Serialization;

namespace Maze
{
    // キュクロプス（一つ目の巨人の一族）。Polyphemus もこの一族（class Polyphemus : Cyclops）。
    // 巨人に共通なこと: 記号 P、武器・鎧は装備しない（人間用の鎧は着られない）、近くの Hero を追いかける。
    // Cyclops そのもの（ほかのキュクロプス）は、原作『オデュッセイア』第9歌のとおり、ポリュペモスの叫びで
    // 駆けつけるが「誰でもない（ウーティス）にやられた」と聞いて帰っていく。攻撃されない限りパーティーとは戦わない
    [Serializable]
    class Cyclops : Entity
    {
        // 後から足したクラスなので、Polyphemus の古いセーブに無い項目はすべて OptionalField か NonSerialized にする
        [NonSerialized] Random crnd;
        protected Random Rnd { get { return crnd ?? (crnd = new Random(Guid.NewGuid().GetHashCode())); } }
        [OptionalField] int phase;      // 0: ポリュペモスのもとへ駆けつける  1: 帰る
        [OptionalField] int callTurns;  // 駆けつけ始めてからのターン数
        [OptionalField] bool enraged;   // パーティーに攻撃されて怒った

        const int ArriveDistance = 3;   // ポリュペモスにここまで近づいたら返事をして帰る
        const int MaxCallTurns = 6;     // 近づけなくても、このターン数で帰る
        const int ChaseDistance = 6;    // 怒っているとき・Polyphemus が Hero を追いかける距離

        public Cyclops(MazeAlgo maze) : base(maze)
        {
            name = "Cyclops";
            graph = graphOrig = 'P';
            hit = hitmax = 12;
            strength = strengthmax = 5;
            toughness = 2;
        }

        // 地図の文字はポリュペモス（赤）と見分けられるよう橙
        public override Color mapColor { get { return Color.DarkOrange; } }

        public override void beat(Entity attacker)
        {
            if (attacker.isPartyMember) enraged = true;
        }

        // 怒るまでは自分から戦わない（Companion も攻撃しない）
        public override bool isPeaceful { get { return !enraged && hit > 0; } }

        // 巨人の追いかけ方: Hero が近ければ最短経路で向かい（隣なら攻撃になる）、遠ければランダムに歩く。
        // 同じ一族（記号 P）にはぶつからない
        protected void giantStep(MazeAlgo maze, List<Entity> entitylist, Entity target)
        {
            string dir;
            if (Math.Abs(target.xpos - xpos) + Math.Abs(target.ypos - ypos) <= ChaseDistance)
            {
                dir = maze.walk(xpos, ypos, target.xpos, target.ypos);
                dir = (dir == "") ? "？" : dir.Substring(0, 1);
            }
            else
            {
                dir = "←→↑↓"[Rnd.Next(4)].ToString();
            }
            int nx, ny;
            Next(dir, out nx, out ny);
            foreach (Entity e in entitylist)
                if (e.xpos == nx && e.ypos == ny && e.graph == graph) return;
            base.manualmove(dir, maze, entitylist);
        }

        void Next(string dir, out int nx, out int ny)
        {
            nx = xpos + (dir == "→" ? 1 : dir == "←" ? -1 : 0);
            ny = ypos + (dir == "↓" ? 1 : dir == "↑" ? -1 : 0);
        }

        // 生き物（敵・パーティー・NPC）のいるマスか。駆けつける・帰るときは、そこへは入らない（体当たりで攻撃しないため）
        static bool Occupied(List<Entity> entitylist, int x, int y)
        {
            foreach (Entity e in entitylist)
                if (e.xpos == x && e.ypos == y && e.hit > 0 && (char.IsLetter(e.graph) || e.graph == '@' || e.graph == '&')) return true;
            return false;
        }

        // 生き物のいないマスへだけ1歩動く
        void PeacefulStep(string dir, MazeAlgo maze, List<Entity> entitylist)
        {
            int nx, ny;
            Next(dir, out nx, out ny);
            if (nx < 0 || ny < 0 || nx >= Constant.NGRID || ny >= Constant.NGRID || maze.isWall(nx, ny)) return;
            if (Occupied(entitylist, nx, ny)) return;
            base.manualmove(dir, maze, entitylist);
        }

        void Say(string line, Entity target)
        {
            Console.WriteLine("{0}：「{1}」", name, line);
            CombatLog.AddTalk(this, target, line);
        }

        protected override void doMove(MazeAlgo maze, List<Entity> entitylist, Entity target)
        {
            if (enraged) { giantStep(maze, entitylist, target); return; }

            if (phase == 0)
            {
                Polyphemus poly = null;
                foreach (Entity e in entitylist) if (e is Polyphemus p && p.hit > 0) { poly = p; break; }
                if (poly == null)
                {
                    Say("…死んだのか。ウーティスとやらに関わるのはごめんだ", target);
                    phase = 1;
                    return;
                }
                callTurns++;
                int dist = Math.Abs(poly.xpos - xpos) + Math.Abs(poly.ypos - ypos);
                if (dist <= ArriveDistance || callTurns >= MaxCallTurns)
                {
                    // 原作の返事: 誰でもない者にやられたのなら、それは神の下された病だ。父ポセイドンに祈れ
                    Say("誰でもない者にやられたのなら、神の病だ。父ポセイドンに祈っておけ", target);
                    phase = 1;
                    return;
                }
                string route = maze.walk(xpos, ypos, poly.xpos, poly.ypos);
                if (route != "") PeacefulStep(route.Substring(0, 1), maze, entitylist);
                return;
            }

            // 帰る: Hero の視界の外まで離れたら消える
            int heroDist = Math.Abs(target.xpos - xpos) + Math.Abs(target.ypos - ypos);
            if (heroDist > Constant.VISION_DISTANCE + 1)
            {
                entitylist.Remove(this);
                return;
            }
            string best = null;
            int bestDist = heroDist;
            foreach (char c in "←→↑↓")
            {
                string dir = c.ToString();
                int nx, ny;
                Next(dir, out nx, out ny);
                if (nx < 0 || ny < 0 || nx >= Constant.NGRID || ny >= Constant.NGRID || maze.isWall(nx, ny)) continue;
                if (Occupied(entitylist, nx, ny)) continue;
                int d = Math.Abs(target.xpos - nx) + Math.Abs(target.ypos - ny);
                if (d > bestDist) { bestDist = d; best = dir; }
            }
            // 離れられる道がなければ（行き止まり）、どこかへ歩いて道を探す
            if (best == null) best = "←→↑↓"[Rnd.Next(4)].ToString();
            PeacefulStep(best, maze, entitylist);
        }
    }
}
