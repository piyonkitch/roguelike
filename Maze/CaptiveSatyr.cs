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
    // 3階の Orc に捕らわれた Satyr（Satyr の一種なので、Companion は攻撃しない）。
    // 3マス以内に生きている Orc がいなくなってから、パーティーメンバーが隣に来ると助け出せる。
    // 助けると Hero について歩き、Hero が近くにいる状態で > から下りると（Logic.ctrlStairDown()）お礼をくれる。倒れると失敗
    [Serializable]
    class CaptiveSatyr : Satyr
    {
        public bool rescued;
        public bool delivered;
        bool spoke;
        const int GuardRange = 3;
        public const int RewardGold = 60;

        public CaptiveSatyr(MazeAlgo maze) : base(maze) { hit = hitmax = 8; }

        // 助け出されたあとは、連れて歩いてくれる Hero が透明でもついていく
        internal override bool noticesCloak { get { return rescued || feltHero; } }

        void Say(string line, Entity to)
        {
            Lang.WriteLine("{0}：「{1}」", name, line);
            CombatLog.AddTalk(this, to, line);
        }

        internal override void greetArrival(MazeAlgo maze, List<Entity> entitylist, Entity target)
        {
            warned = false;
            spoke = false;
            if (!rescued) CallForHelp(entitylist, target);
        }

        // パーティーの誰かが隣にいれば、助けを求める。見張りがいなければ、助け出される
        void CallForHelp(List<Entity> entitylist, Entity target)
        {
            bool guarded = entitylist.Any(e => e is Orc && e.hit > 0 && Math.Abs(e.xpos - xpos) + Math.Abs(e.ypos - ypos) <= GuardRange);
            Entity helper = entitylist.FirstOrDefault(e => e.isPartyMember && e.hit > 0 && (!e.isInvisible || (e is Hero && feltHero)) && Math.Abs(e.xpos - xpos) + Math.Abs(e.ypos - ypos) <= 1);
            if (helper != null && !guarded)
            {
                rescued = true;
                Say("助けてくれてありがとう！ 下の階への階段まで連れて行ってくれないか。オークたちが怖いんだ", target);
            }
            else if (helper != null && !spoke)
            {
                spoke = true;
                Say("助けて！ 見張りのオークがまだいる…", target);
            }
        }

        // 階段で去るので、大きな原石は拾わない（去るときは、ほかの持ち物も置いていく。Logic.ctrlStairDown()）
        protected override bool leavesLargeGems { get { return true; } }

        protected override void doMove(MazeAlgo maze, List<Entity> entitylist, Entity target)
        {
            putDownLargeGems(maze, entitylist);
            if (!rescued) { CallForHelp(entitylist, target); return; }
            // Hero について歩く（生き物のいるマスには入らない。Hero のすぐ後ろで止まる）
            string route = maze.walk(xpos, ypos, target.xpos, target.ypos);
            if (route.Length <= 1) return;
            string d = route.Substring(0, 1);
            int nx = xpos + (d == "→" ? 1 : d == "←" ? -1 : 0), ny = ypos + (d == "↓" ? 1 : d == "↑" ? -1 : 0);
            foreach (Entity e in entitylist)
                if (e.xpos == nx && e.ypos == ny && e.hit > 0 && (char.IsLetter(e.graph) || e.graph == '@' || e.graph == '&')) return;
            manualmove(d, maze, entitylist);
        }
    }
}
