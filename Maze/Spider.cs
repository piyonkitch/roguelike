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

namespace Maze
{
    // 大蜘蛛（1階に2体。graph 's'）。1階の Hero には強すぎる敵で、避けておき、Kerkis を手に入れたり強くなったりしてから倒しに来る相手。
    // 巣（homeX, homeY。巣の宝が置いてある）から NestRange マス以内しか動かず、巣の外へは追ってこない。
    // 8方向・2マス先まで糸を投げ（壁で止まる。Companion の魔法と同じ届き方）、2ターン動けなくする。隣の相手には噛みつく。
    // Kerkis は蜘蛛によく効く（Entity.tryMove() でダメージ +2）。
    // 1階を作るとき、巣の危ない範囲（DangerCells）を通らずに > と Kerkis へ行けることを Logic.isMazeAcceptable() が確かめる
    [Serializable]
    class Spider : Entity
    {
        Random rnd = Rng.Create();
        public int homeX = -1, homeY = -1;      // 巣
        public const int NestRange = 2;         // 巣からこのマス数（縦横の歩数）以内しか動かない
        public const int WebRange = 2;          // 糸の届くマス数（8方向）
        const int WebChance = 25;
        public const int WebTurns = 2;

        static readonly int[][] Dirs8 = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 }, new[] { 1, 1 }, new[] { 1, -1 }, new[] { -1, 1 }, new[] { -1, -1 } };

        public Spider(MazeAlgo maze) : base(maze)
        {
            name = "Giant Spider";
            graph = graphOrig = 's';
            hit = hitmax = 8;
            strength = strengthmax = 3;
            toughness = 1;
            levitation = true;      // 物は拾わない（巣の宝の上に陣取る）
        }

        static bool In(int x, int y) { return x >= 0 && y >= 0 && x < Constant.NGRID && y < Constant.NGRID; }

        // (fx,fy) から8方向に WebRange マス先まで、壁で止まりながら糸が届くマス
        public static IEnumerable<int[]> WebCells(MazeAlgo maze, int fx, int fy)
        {
            return RayCells(maze, fx, fy, WebRange);
        }

        // (fx,fy) から8方向に range マス先まで、壁で止まりながら届くマス（Companion の魔法・大蜘蛛の糸・ライストリュゴネスの岩）
        public static IEnumerable<int[]> RayCells(MazeAlgo maze, int fx, int fy, int range)
        {
            foreach (var d in Dirs8)
                for (int k = 1; k <= range; k++)
                {
                    int x = fx + d[0] * k, y = fy + d[1] * k;
                    if (!In(x, y) || maze.isWall(x, y)) break;
                    yield return new[] { x, y };
                }
        }

        // 巣の危ない範囲: 巣から NestRange 以内の床と、そこから糸が届くマス
        public HashSet<int> DangerCells(MazeAlgo maze)
        {
            var set = new HashSet<int>();
            if (homeX < 0) return set;
            for (int x = homeX - NestRange; x <= homeX + NestRange; x++)
                for (int y = homeY - NestRange; y <= homeY + NestRange; y++)
                {
                    if (!In(x, y) || maze.isWall(x, y) || Math.Abs(x - homeX) + Math.Abs(y - homeY) > NestRange) continue;
                    set.Add(x * Constant.NGRID + y);
                    foreach (var c in WebCells(maze, x, y)) set.Add(c[0] * Constant.NGRID + c[1]);
                }
            return set;
        }

        // 巣そのもの: 巣から NestRange 以内の床（Companion が入らないマス）
        public HashSet<int> NestCells(MazeAlgo maze)
        {
            var set = new HashSet<int>();
            if (homeX < 0) return set;
            for (int x = homeX - NestRange; x <= homeX + NestRange; x++)
                for (int y = homeY - NestRange; y <= homeY + NestRange; y++)
                    if (In(x, y) && !maze.isWall(x, y) && Math.Abs(x - homeX) + Math.Abs(y - homeY) <= NestRange) set.Add(x * Constant.NGRID + y);
            return set;
        }

        bool InNest(int x, int y) { return homeX < 0 || Math.Abs(x - homeX) + Math.Abs(y - homeY) <= NestRange; }

        protected override void doMove(MazeAlgo maze, List<Entity> entitylist, Entity target)
        {
            // 糸: 届くところにいるパーティーメンバーへ
            var cells = new HashSet<int>(WebCells(maze, xpos, ypos).Select(c => c[0] * Constant.NGRID + c[1]));
            Entity victim = entitylist.FirstOrDefault(e => e.isPartyMember && e.hit > 0 && e.frozen <= 0 && !e.isInvisible &&
                !(e is Companion c && c.isInactive) && cells.Contains(e.xpos * Constant.NGRID + e.ypos));
            if (victim != null && rnd.Next(100) < WebChance)
            {
                victim.frozen = WebTurns;
                victim.frozenBy = this;
                Console.WriteLine("{0} の糸が {1} にからみついた！", name, victim.name);
                CombatLog.Add(this, victim, CombatKind.Web, 0);
                return;
            }

            // 噛みつき: 隣のパーティーメンバー（見えている者）
            foreach (Entity e in entitylist)
            {
                if (!e.isPartyMember || e.hit <= 0 || e.isInvisible) continue;
                if (Math.Abs(e.xpos - xpos) + Math.Abs(e.ypos - ypos) != 1) continue;
                manualmove(e.xpos > xpos ? "→" : e.xpos < xpos ? "←" : e.ypos > ypos ? "↓" : "↑", maze, entitylist);
                return;
            }

            // 動く: Hero が近ければ巣の範囲の中で寄る。遠ければ巣のまわりをうろつく。巣の外へは出ない
            string dir = null;
            string route = maze.walk(xpos, ypos, target.xpos, target.ypos);
            if (route != "" && route.Length <= NestRange * 2 + WebRange) dir = route.Substring(0, 1);
            if (dir == null || rnd.Next(4) == 0) dir = "←→↑↓"[rnd.Next(4)].ToString();
            int nx = xpos + (dir == "→" ? 1 : dir == "←" ? -1 : 0), ny = ypos + (dir == "↓" ? 1 : dir == "↑" ? -1 : 0);
            if (!InNest(nx, ny)) return;
            foreach (Entity e in entitylist)
                if (e.xpos == nx && e.ypos == ny && e.hit > 0 && (char.IsLetter(e.graph) || e.graph == '@' || e.graph == '&')) return;
            manualmove(dir, maze, entitylist);
        }
    }
}
