/*
Copyright(c) 2015, piyonkitch<kazuo.horikawa.ko@gmail.com>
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
    class Weapon : Entity
    {
        Random rnd = Rng.Create();
        private string origName;
        public override string name
        {
            get {
                string engraved = (engraveName != null) ? "「" + engraveName + "」の" : "";
                return ((isRust) ? "錆びた" : "") + engraved + origName;
            }
            set { origName = value; }
        }
        public string engraveName { get; set; }  // 刻まれた名前（クエストアイテム等）
        public int sharpness { get; set; }
        private bool rustable; // 錆びやすい
        public bool needsProtect { get { return rustable || isRust; } }  // Protect の Scroll がまだ役に立つか（錆びる・錆びている）
        public bool isRust;    // 錆びた

        // つるはし。Hero が構えて壁にぶつかると壁を掘れる（Logic.digWall()）。Companion は構えず、Hero のところへ運ぶ
        public bool isPickaxe { get { return origName == "Pickaxe"; } }
        // つるはし: Hero か Companion が床に置いた。Companion はもう拾わない（拾っては置くのを繰り返さないため）。誰かが拾うと戻る
        [OptionalField] public bool putDown;
        // 銀の柄の剣（9階の円盤投げの賞品）: ひと振りで、隣にいる敵すべてを斬る（Entity.tryMove()）
        [OptionalField] public bool sweep;

        public Weapon(MazeAlgo maze, int floor)
            : base(maze)
        {
            graph = graphOrig = ')';

            switch (floor) 
            {
                case 1: 
                    name = "Dagger";
                    sharpness = 1;
                    rustable = true;
                    break;
                case 2:
                    name = "Mace";
                    sharpness = 2;
                    rustable = false;
                    break;
                case 3:
                    name = "Short Sword";
                    sharpness = 3;
                    rustable = true;
                    break;
                case 4:
                    name = "Long Sword";
                    rustable = true;
                    sharpness = 4;
                    break;
                default:
                    name = "Vorpal Weapon";
                    rustable = false;
                    sharpness = 5;
                    break;
            }
        }

        // Dwarf が持っているつるはし（強さは Short Sword と同じ）。床には落ちておらず、鍛冶屋がお礼にくれるか、倒された Dwarf が落とす
        public static Weapon CreatePickaxe(MazeAlgo maze)
        {
            return new Weapon(maze, 3) { name = "Pickaxe" };
        }

        public override bool isWieldable()
        {
            return true;
        }

        public override void wield(Entity user)
        {
            user.weapon = this;
        }

        public override void rust()
        {
            // 錆は1回だけ（−1まで）。何度錆びても、それ以上は下がらない
            if (rustable && !isRust)
            {
                isRust = true;
                sharpness = (sharpness > 0) ? sharpness - 1 : 0;
                Console.WriteLine("武器が錆びた");
            }
        }

        public override void repairRust()
        {
            if (!isRust) return;
            isRust = false;
            sharpness++;
        }

        public override void enchant()
        {
            sharpness++;
        }

        public override void protect()
        {
            isRust = rustable = false;
        }

        public override void pickup(Entity user)
        {
            user.itemlist.Add(new Item(this));          // weapon はまとめない
            putDown = false;
            if (!user.suppressConsole)
                Console.WriteLine("{0} は {1} を拾った", user.name, this.name);
        }
    }
}
