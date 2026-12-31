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

namespace Maze
{
    // ゴルゴンの首（7階・冥府）。原作『オデュッセイア』第11歌の終わりで、オデュッセウスは
    // 「ペルセポネが冥府の奥からゴルゴンの首を送ってくるのでは」と恐れて逃げ帰る。
    // テイレシアスに会ったあとに現れ、ゆっくり Hero へ漂ってくる。誰からも攻撃できない。
    // 見つめられ続けると石になる（視線の判定は Logic.updateGorgonGaze()）。逃げるのが正解
    [Serializable]
    class GorgonHead : Entity
    {
        int stepCounter;

        public GorgonHead(MazeAlgo maze) : base(maze)
        {
            name = "ゴルゴンの首";
            graph = graphOrig = 'M';
            hit = hitmax = 99;
            strength = strengthmax = 0;
            toughness = 99;
            levitation = true;      // 浮かんでいる（物を拾わない）
        }

        // 攻撃できない（クエストの案内役と同じ扱い。仲間も狙わず、魔法も効かない）
        public override bool isNonHostile { get { return true; } }
        internal override bool noticesCloak { get { return true; } }

        // 2ターンに1歩、Hero のほうへ漂う。生き物のいるマスには入らない（体当たりで攻撃しないため）
        protected override void doMove(MazeAlgo maze, List<Entity> entitylist, Entity target)
        {
            if (++stepCounter % 2 != 0) return;
            string route = maze.walk(xpos, ypos, target.xpos, target.ypos);
            if (route.Length <= 1) return;          // 隣まで来たら止まる
            string dir = route.Substring(0, 1);
            int nx = xpos + (dir == "→" ? 1 : dir == "←" ? -1 : 0);
            int ny = ypos + (dir == "↓" ? 1 : dir == "↑" ? -1 : 0);
            foreach (Entity e in entitylist)
                if (e.xpos == nx && e.ypos == ny && e.hit > 0 && (char.IsLetter(e.graph) || e.graph == '@' || e.graph == '&')) return;
            manualmove(dir, maze, entitylist);
        }
    }
}
