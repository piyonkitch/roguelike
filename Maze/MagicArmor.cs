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

namespace Maze
{
    // 透明のクローク（2階に1個）: 鎧の一種（固さ2・錆びない）。着ている者は敵に見えない（Entity.isInvisible）。
    // 敵は追いかけてこず、Dragon も狙って炎を吐かず、Siren・Ice Jerry・Scylla・群れの仲間呼びも見えない相手を選ばない。
    // 攻撃しても姿は出ない。ただし敵が歩いてきて着ている者のマスに入ろうとすれば、体がそこにあるので攻撃になる。
    // 見えない者に攻撃された Dragon は、まわりに見える相手がいなければ手探りで炎を吐く（そこにいれば当たる）
    [Serializable]
    class Cloak : Armor
    {
        public Cloak(MazeAlgo maze) : base(maze, 2)
        {
            name = "Cloak of Invisibility";
            hardness = 2;
            protect();      // 布なので錆びない
        }
    }

    // 氷のクリスタルのチェインメール（3階に1個）: 固さ3・錆びない。Dragon の炎のダメージを2減らす（サファイアの結界とは別に効く）
    [Serializable]
    class CrystalMail : Armor
    {
        public const int BreathGuard = 2;
        public CrystalMail(MazeAlgo maze) : base(maze, 3)
        {
            name = "Crystal Chain Mail";
            hardness = 3;
            protect();      // 氷の結晶なので錆びない
        }
    }
}
