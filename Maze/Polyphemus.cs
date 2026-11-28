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
    // 一つ目の巨人ポリュペモス（5階のクエスト対象）。キュクロプスの一族（追いかけ方・絵・音は Cyclops と共通）
    [Serializable]
    class Polyphemus : Cyclops
    {
        Random rnd = new Random();   // 古いセーブとの互換のため残している（使っていない）

        public Polyphemus(MazeAlgo maze) : base(maze)
        {
            name = "Polyphemus";
            graph = graphOrig = 'P';
            hit = hitmax = 16;
            strength = strengthmax = 6;
            toughness = 3;
        }

        // 地図の文字はほかのキュクロプス（橙）と違い、ほかの敵と同じ赤
        public override System.Drawing.Color mapColor { get { return System.Drawing.Color.Red; } }

        // 叫んで仲間を呼ぶことはあっても、自分は帰らない。いつも巨人の追いかけ方で動く
        public override void beat(Entity attacker) { }
        public override bool isPeaceful { get { return false; } }

        protected override void doMove(MazeAlgo maze, List<Entity> entitylist, Entity target)
        {
            giantStep(maze, entitylist, target);
        }
    }
}
