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
    public abstract class MazeAlgo
    {
        // 迷路の初期化、探索
        abstract public void initmaze();
        abstract public string walk(int oldx, int oldy, int newx, int newy);
        // 壁
        abstract public bool isWall(int x, int y);
        abstract public void breakWall(int x, int y);
        // 生成時のマップ編集用（Dwarfの壁掘りとは無関係。5x5クリア判定などの副作用を発生させない）
        abstract public void setWall(int x, int y, bool isWall);
        // 穴（床抜け）
        abstract public bool isPit(int x, int y);
        abstract public void addPit(int x, int y);
        abstract public List<int[]> takePendingPits();
        // 海（8階）: 筏ができる（openSea()）までは入れない。物陰は isWall()、浜は海のすぐ西の列、川の口は下り階段のまわり
        abstract public void makeSea(int seaX, int mouthY);
        abstract public void openSea();
        abstract public bool isSeaOpen { get; }
        abstract public bool isSea(int x, int y);
        abstract public bool isBeach(int x, int y);
        abstract public bool isCalm(int x, int y);
        // 9階の町の地形（1文字1マス、左上から右へ400文字）。'~' の海には入れない。',' は砂浜
        abstract public void setTerrain(string map);
        abstract public bool isSand(int x, int y);
        abstract public int mouthX { get; }
        abstract public int mouthY { get; }
        // 歩いて入れないか（壁と、筏のない海）。見通しをさえぎるかどうかは isWall() で見る
        public bool isBlocked(int x, int y) { return isWall(x, y) || (!isSeaOpen && isSea(x, y)); }
        // 見えるかどうか
        abstract public bool isVisible(int x, int y);
        abstract public bool Visible(int x, int y);
        abstract public bool Invisible(int x, int y);
    }
}
