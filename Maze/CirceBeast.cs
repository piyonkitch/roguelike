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
    // キルケーの館の狼と獅子（原作『オデュッセイア』第10歌。館のまわりには、キルケーの魔法で手なずけられた狼と獅子がいた）。
    // キルケーが降参するまでは館を守り、近づくパーティーを襲う。キルケーが降参すると、おとなしくなって誰とも戦わない（isNonHostile）
    [Serializable]
    abstract class CirceBeast : Entity
    {
        [NonSerialized] Random brnd;
        protected Random Rnd { get { return brnd ?? (brnd = new Random(Guid.NewGuid().GetHashCode())); } }
        public bool tamed;              // キルケーが降参して、おとなしくなった

        protected abstract int ChaseDistance { get; }   // Hero がこの歩数以内なら襲いに行く
        const int GuardDistance = 3;                    // キルケーからこれより離れたら館へ戻る

        protected CirceBeast(MazeAlgo maze) : base(maze)
        {
            levitation = true;          // 獣なので物を拾わない
        }

        public override bool isNonHostile { get { return tamed && hit > 0; } }

        // 生き物のいるマスか（パーティーはのぞく）。獣どうし・キルケー・霊などにはぶつからない
        static bool BlockedByOther(List<Entity> entitylist, int x, int y)
        {
            foreach (Entity e in entitylist)
                if (e.xpos == x && e.ypos == y && e.hit > 0 && !e.isPartyMember && (char.IsLetter(e.graph) || e.graph == '&')) return true;
            return false;
        }
        static bool HasParty(List<Entity> entitylist, int x, int y)
        {
            foreach (Entity e in entitylist)
                if (e.xpos == x && e.ypos == y && e.hit > 0 && e.isPartyMember) return true;
            return false;
        }

        static void Next(int x, int y, string dir, out int nx, out int ny)
        {
            nx = x + (dir == "→" ? 1 : dir == "←" ? -1 : 0);
            ny = y + (dir == "↓" ? 1 : dir == "↑" ? -1 : 0);
        }

        void Step(string dir, MazeAlgo maze, List<Entity> entitylist, bool mayAttack)
        {
            int nx, ny;
            Next(xpos, ypos, dir, out nx, out ny);
            if (nx < 0 || ny < 0 || nx >= Constant.NGRID || ny >= Constant.NGRID || maze.isWall(nx, ny) || maze.isPit(nx, ny)) return;
            if (BlockedByOther(entitylist, nx, ny)) return;
            if (!mayAttack && HasParty(entitylist, nx, ny)) return;
            manualmove(dir, maze, entitylist);      // パーティーのいるマスなら攻撃になる
        }

        string Toward(MazeAlgo maze, int tx, int ty)
        {
            string r = maze.walk(xpos, ypos, tx, ty);
            return r == "" ? null : r.Substring(0, 1);
        }

        protected override void doMove(MazeAlgo maze, List<Entity> entitylist, Entity target)
        {
            Circe circe = entitylist.OfType<Circe>().FirstOrDefault();
            if (!tamed && circe != null && circe.yielded) tamed = true;

            if (tamed)
            {
                // おとなしくなったら、館のまわりをぶらぶらするだけ（誰にもぶつからない）
                if (Rnd.Next(2) == 0) Step("←→↑↓"[Rnd.Next(4)].ToString(), maze, entitylist, false);
                return;
            }

            // 仲間（同じ種類）が攻撃されたら、攻撃した相手へ向かう
            Entity foe = null;
            if (rallyTurns > 0 && rallyTarget != null && rallyTarget.hit > 0) { rallyTurns--; foe = rallyTarget; }
            else if (target != null && target.hit > 0)
            {
                string r = maze.walk(xpos, ypos, target.xpos, target.ypos);
                if (r != "" && r.Length <= ChaseDistance) foe = target;
            }
            if (foe != null)
            {
                string d = Toward(maze, foe.xpos, foe.ypos);
                if (d != null) Step(d, maze, entitylist, true);
                return;
            }
            // 館（キルケーのそば）を守る
            if (circe != null && Math.Abs(circe.xpos - xpos) + Math.Abs(circe.ypos - ypos) > GuardDistance)
            {
                string d = Toward(maze, circe.xpos, circe.ypos);
                if (d != null) { Step(d, maze, entitylist, false); return; }
            }
            if (Rnd.Next(3) == 0) Step("←→↑↓"[Rnd.Next(4)].ToString(), maze, entitylist, false);
        }
    }

    // 狼（graph 'W'）: 群れで襲う。冬の牙（大アクアマリンと同じ: 25% で1.5倍）を生まれつき持つ
    [Serializable]
    class Wolf : CirceBeast
    {
        public Wolf(MazeAlgo maze) : base(maze)
        {
            name = "Wolf";
            graph = graphOrig = 'W';
            hit = hitmax = 7;
            strength = strengthmax = 8;
            toughness = 2;
        }
        protected override int innateCrit { get { return 2; } }
        public override bool isPackAnimal { get { return true; } }   // 仲間が攻撃されると助けに来る
        protected override int ChaseDistance { get { return 5; } }
    }

    // 獅子（graph 'L'）: 1頭。夏のたてがみ（大サファイアと同じ: 受けるダメージ -2）を生まれつき持つ
    [Serializable]
    class Lion : CirceBeast
    {
        public Lion(MazeAlgo maze) : base(maze)
        {
            name = "Lion";
            graph = graphOrig = 'L';
            hit = hitmax = 12;
            strength = strengthmax = 10;
            toughness = 3;
        }
        protected override int innateBarrier { get { return 2; } }
        protected override int ChaseDistance { get { return 4; } }
    }
}
