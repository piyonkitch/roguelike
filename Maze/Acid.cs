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
    class Acid : Entity
    {
        bool angry;
        Random rnd = Rng.Create();

        public Acid(MazeAlgo maze) : base(maze)
        {
            name = "Acid Blob";
            graph = graphOrig = 'A';
            hitmax = hit = 3;
            angry = false;
        }

        // 2ターンに1歩さまよう酸のかたまり（2・3階）。隣のパーティーメンバーに 30% で酸を吐き、鎧を錆びさせる（錆は1回だけ −1）。
        // 殴られると、殴った武器が錆びる（beat()）。錆は Protect の Scroll で防げ、Dwarf の鍛冶屋で直せる。
        // 以前は動かず、怒ると隣の Hero の鎧を毎ターン錆びさせて固さを0まで下げていたうえ、どの階にも出ていなかった
        const int SpitChance = 30;
        int stepWait;

        protected override void doMove(MazeAlgo maze, List<Entity> entitylist, Entity target)
        {
            foreach (Entity e in entitylist)
            {
                if (!e.isPartyMember || e.hit <= 0 || e.isInvisible) continue;
                if (e is Companion c && c.isInactive) continue;
                if (Math.Abs(e.xpos - xpos) + Math.Abs(e.ypos - ypos) != 1) continue;
                if (rnd.Next(100) >= SpitChance) break;
                Console.WriteLine("{0} が {1} に酸を吐いた！", name, e.name);
                bool rusted = e.armor != null && !e.armor.isRust && e.armor.needsProtect;
                if (e.armor != null) e.armor.rust();
                CombatLog.Add(this, e, CombatKind.AcidSpit, rusted ? 1 : 0);
                return;
            }
            if (++stepWait % 2 != 0) return;
            string dir = "←→↑↓"[rnd.Next(4)].ToString();
            int nx = xpos + (dir == "→" ? 1 : dir == "←" ? -1 : 0), ny = ypos + (dir == "↓" ? 1 : dir == "↑" ? -1 : 0);
            foreach (Entity e in entitylist)   // 生き物のいるマスには入らない（体当たりはしない。酸を吐くだけ）
                if (e.xpos == nx && e.ypos == ny && e.hit > 0 && (char.IsLetter(e.graph) || e.graph == '@' || e.graph == '&')) return;
            manualmove(dir, maze, entitylist);
        }

        public override void beat(Entity attacker)
        {
            if (attacker.graph == '@')
            {
                angry = true;
            }
            if (attacker.weapon != null)
            {
                attacker.weapon.rust();
            }
        }
    }
}
