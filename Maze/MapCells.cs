/*
Copyright(c) 2026, piyonkitch<kazuo.horikawa.ko@gmail.com>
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
using System.Collections.Generic;
using System.Drawing;

namespace Maze
{
    //
    // 地図の1マスに何を何色で描くか（Windows 版の Form1 とブラウザ版で共用）
    //
    static class MapCells
    {
        public static int Priority(Entity e)
        {
            if (e is Hero && e.hit > 0)            return 4;
            if (e.isCompanion && e.hit > 0)        return 3; // Companion・番犬
            if (e is Companion)                    return 1; // 倒れて止まっている番犬・気を失った仲間
            if (e is DiscusMark || e is AxeRow)    return 0; // 円盤投げの印・斧の列
            if (e is Gem)                          return 0; // 宝石はアイテム扱い（hit=1だが生物ではない）
            if (e is Altar)                        return 0; // 祭壇はアイテム扱い
            if (e is InoVeil || e is MolyRoot || e is RaftPart || e is Ambrosia || e is Lyre) return 0; // 持ち物（hit=1だが生物ではない）
            if (e.hit > 0)                         return 2; // 生きている敵
            if (e.graph == '%')                    return 1; // 死体
            return 0;                                        // アイテム
        }

        // マスの地形: null（まだ見えていない）・pit・wall・sea（海）・calm（波の来ない川の口）・beach（砂浜）・floor
        public static string Terrain(Logic logic, int x, int y)
        {
            MazeAlgo m = logic.maze;
            if (!m.isVisible(x, y)) return null;
            if (m.isPit(x, y)) return "pit";
            if (m.isWall(x, y)) return "wall";
            if (m.isSea(x, y)) return m.isCalm(x, y) ? "calm" : "sea";
            return m.isSand(x, y) ? "beach" : "floor";
        }

        // 海・川の口・砂浜の色と、海に描く波の文字の色（ブラウザ版は app.css と同じ色にすること）
        public static readonly Color Sea = Color.FromArgb(158, 200, 226), Calm = Color.FromArgb(214, 236, 244),
                                     Beach = Color.FromArgb(238, 218, 168), Ripple = Color.FromArgb(74, 122, 164);

        // 今見えている生き物と物のうち、各マスで一番上に描くもの
        public static IEnumerable<Entity> Top(Logic logic)
        {
            var cellTop = new Dictionary<int, Entity>();
            foreach (Entity e in logic.entitylist)
            {
                bool seeable = logic.isEntitySeeable(e);
                // 階段・祭壇は一度見たら遠ざかっても表示し続ける
                if (!seeable && (e.graph == '>' || e.graph == '<' || e.graph == '_')) seeable = logic.maze.isVisible(e.xpos, e.ypos);
                if (!seeable) continue;
                int key = e.ypos * Constant.NGRID + e.xpos;
                if (!cellTop.ContainsKey(key) || Priority(e) > Priority(cellTop[key])) cellTop[key] = e;
            }
            return cellTop.Values;
        }

        // 文字の色。宝石と祭壇（はめた宝石）は宝石の色、透明のクロークを着ている者は灰色、Companion は青、ほかは各自の mapColor（既定は赤）
        public static Color ColorOf(Entity e)
        {
            if (e is Gem gem) return gem.DisplayColor;
            if (e is Altar altar) return altar.embeddedGem != null ? altar.embeddedGem.DisplayColor : Color.Gray;
            return e.isInvisible ? Color.Gray : e is Companion c && !c.isHelper ? Color.Blue : e.mapColor;
        }
    }
}
