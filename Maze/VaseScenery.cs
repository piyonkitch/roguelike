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
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using SkiaSharp;

#pragma warning disable CS0618     // SKPath の組み立て方（VaseArt.cs と同じ）

namespace Maze
{
    //
    // 壺絵の背景の模様（階ごと）。人物の黒い影絵が埋もれないよう、「薄く溶いた釉」の茶色で描く。
    // 1段の場面（広い）では上のほうに飾りも描き、2〜3段の場面では柱や木だけにする。
    //
    static class VaseScenery
    {
        static readonly SKColor Clay = VaseArt.Clay, Ink = VaseArt.Ink, Red = VaseArt.Red, White = VaseArt.White;
        static readonly SKColor Thin = Blend(0.20f);        // 薄い釉（遠くの物）
        static readonly SKColor Thick = Blend(0.38f);       // 少し濃い釉（近くの物・線）
        static readonly Color ThickG = Color.FromArgb(Thick.Red, Thick.Green, Thick.Blue);

        static SKColor Blend(float t)
        {
            SKColor a = VaseArt.Clay, b = VaseArt.Ink;
            return new SKColor((byte)(a.Red + (b.Red - a.Red) * t), (byte)(a.Green + (b.Green - a.Green) * t), (byte)(a.Blue + (b.Blue - a.Blue) * t));
        }

        static SKPoint P(float x, float y) { return new SKPoint(x, y); }
        static void Line(SKCanvas c, SKColor col, float w, float x0, float y0, float x1, float y1) { c.DrawLine(x0, y0, x1, y1, VaseArt.Stroke(col, w)); }
        static void Rect(SKCanvas c, SKColor col, float x, float y, float w, float h) { c.DrawRect(x, y, w, h, VaseArt.Fill(col)); }
        static void Disc(SKCanvas c, SKColor col, float x, float y, float r) { c.DrawCircle(x, y, r, VaseArt.Fill(col)); }
        static void Ring(SKCanvas c, SKColor col, float w, float x, float y, float r) { c.DrawCircle(x, y, r, VaseArt.Stroke(col, w)); }
        static void Poly(SKCanvas c, SKColor col, params SKPoint[] pts)
        {
            using (SKPath path = new SKPath()) { path.AddPoly(pts, true); c.DrawPath(path, VaseArt.Fill(col)); }
        }

        // 1段分の背景。top＝その段で使える上端、gy＝地面
        public static void Draw(SKCanvas c, int floor, float W, float top, float gy, float scale)
        {
            float s = Math.Max(0.5f, scale);
            bool roomy = gy - top >= 200;       // 1段の場面: 人物の頭の上に飾りを描く余裕がある
            switch (floor)
            {
                case 5: Cave(c, W, top, gy, s, roomy); break;
                case 6: Strait(c, W, top, gy, s, roomy); break;
                case 7: Underworld(c, W, top, gy, s, roomy); break;
                case 8: Isle(c, W, top, gy, s, roomy); break;
                case 9: Harbour(c, W, top, gy, s, roomy); break;
                case 90: Palace(c, W, top, gy, s, roomy); break;             // 9階の宮殿の中（BattleView の PalaceScene）
                case 80: OpenSea(c, W, top, gy, s, roomy, false); break;     // 8階の海（静か・嵐）
                case 81: OpenSea(c, W, top, gy, s, roomy, true); break;
                case 82: NightSea(c, W, top, roomy); break;                   // 9階から10階への船旅
                case 10: Homeland(c, W, top, gy, s, roomy); break;
                case 100: Hall(c, W, top, gy, s, roomy); break;               // 10階の大広間と寝室（BattleView の HallScene・BedScene）
                case 101: Bedroom(c, W, top, gy, s, roomy); break;
                default:
                    if (floor == 4) Lintel(c, W, top, s);
                    float capTop = floor == 4 ? top + 15 * s : top;
                    Column(c, 24 * s, capTop, gy, 20 * s);
                    Column(c, W - 24 * s, capTop, gy, 20 * s);
                    if (!roomy) break;
                    if (floor == 1) Labyrinth(c, W / 2, top + 62, 44);
                    else if (floor == 2) Tools(c, W, top + 26);
                    else if (floor == 3) Arms(c, W, top + 62);
                    else ThroneRoom(c, W, top + 15 * s);
                    break;
            }
        }

        // 溝のある柱（ドーリア式）
        static void Column(SKCanvas c, float x, float top, float gy, float w)
        {
            float b = w / 2, t = b * 0.8f;
            Rect(c, Thin, x - w * 0.75f, top, w * 1.5f, w * 0.28f);
            Poly(c, Thin, P(x - w * 0.7f, top + w * 0.33f), P(x + w * 0.7f, top + w * 0.33f), P(x + t, top + w * 0.7f), P(x - t, top + w * 0.7f));
            Poly(c, Thin, P(x - t, top + w * 0.76f), P(x + t, top + w * 0.76f), P(x + b, gy), P(x - b, gy));
            for (int i = -1; i <= 1; i++) Line(c, Clay, 1.2f, x + i * t * 0.5f, top + w * 0.95f, x + i * b * 0.5f, gy - 3);
        }

        // 1階: 迷宮の印
        static void Labyrinth(SKCanvas c, float cx, float cy, float r)
        {
            const int n = 5;
            for (int i = 0; i < n; i++)
            {
                float q = r * (n - i) / n, gap = r / n * 0.9f;
                float side = i % 2 == 0 ? 1 : -1;       // 入口は外から交互に下・上
                using (SKPath p = new SKPath())
                {
                    p.MoveTo(cx - gap / 2, cy + side * q); p.LineTo(cx - q, cy + side * q); p.LineTo(cx - q, cy - side * q);
                    p.LineTo(cx + q, cy - side * q); p.LineTo(cx + q, cy + side * q); p.LineTo(cx + gap / 2, cy + side * q);
                    c.DrawPath(p, VaseArt.Stroke(Thick, 2.6f));
                }
            }
        }

        // 2階: 鍛冶屋の道具が壁に掛かっている（槌・やっとこ・鋸・斧）
        static void Tools(SKCanvas c, float W, float y)
        {
            Line(c, Thick, 2f, 60, y, W - 60, y);
            float[] xs = { 88, 146, W - 146, W - 88 };
            foreach (float x in xs) Line(c, Thick, 1.4f, x, y, x, y + 9);
            // 槌
            Line(c, Thick, 4f, xs[0], y + 10, xs[0], y + 50); Rect(c, Thick, xs[0] - 13, y + 46, 26, 13);
            // やっとこ
            c.DrawOval(new SKRect(xs[1] - 7, y + 40, xs[1] + 7, y + 60), VaseArt.Stroke(Thick, 3f));
            Line(c, Thick, 3f, xs[1], y + 40, xs[1] - 7, y + 10); Line(c, Thick, 3f, xs[1], y + 40, xs[1] + 7, y + 10);
            // 鋸
            float sx = xs[2];
            Poly(c, Thick, P(sx - 4, y + 10), P(sx + 4, y + 10), P(sx + 5, y + 58), P(sx - 5, y + 58));
            for (int i = 0; i < 7; i++) Poly(c, Thick, P(sx + 4, y + 14 + i * 6), P(sx + 9, y + 18 + i * 6), P(sx + 4, y + 20 + i * 6));
            // 両刃の斧
            float ax = xs[3];
            Line(c, Thick, 3.4f, ax, y + 10, ax, y + 62);
            Poly(c, Thick, P(ax, y + 24), P(ax - 17, y + 14), P(ax - 17, y + 42), P(ax, y + 32), P(ax + 17, y + 42), P(ax + 17, y + 14));
        }

        // 3階: 見張り小屋の盾と、交差した槍
        static void Arms(SKCanvas c, float W, float cy)
        {
            foreach (float x in new[] { W * 0.31f, W * 0.69f })
            {
                foreach (int d in new[] { -1, 1 })
                {
                    Line(c, Thick, 2.4f, x - d * 34, cy + 36, x + d * 34, cy - 36);
                    Poly(c, Thick, P(x + d * 40, cy - 43), P(x + d * 28, cy - 37), P(x + d * 35, cy - 29));
                }
                Disc(c, Clay, x, cy, 27); Disc(c, Thick, x, cy, 25);
                Ring(c, Clay, 1.4f, x, cy, 20);
            }
            // 左の盾は星、右の盾は三日月
            float lx = W * 0.31f, rx = W * 0.69f;
            for (int i = 0; i < 8; i++)
            {
                double a = i * Math.PI / 4;
                Line(c, White, 2f, lx, cy, lx + (float)Math.Cos(a) * 14, cy + (float)Math.Sin(a) * 14);
            }
            Disc(c, White, rx, cy, 13); Disc(c, Thick, rx + 6, cy - 2, 11);
        }

        // 4階: 王の間の梁
        static void Lintel(SKCanvas c, float W, float top, float s)
        {
            Rect(c, Thin, 0, top, W, 13 * s);
            for (float x = 10 * s; x < W; x += 30 * s)
                for (int i = 0; i < 3; i++) Line(c, Clay, 1.2f, x + i * 4 * s, top + 3 * s, x + i * 4 * s, top + 10 * s);
        }

        // 4階: 空の玉座と、四方を示す4つの花の印
        static void ThroneRoom(SKCanvas c, float W, float top)
        {
            float x = W / 2, y = top + 104;
            Rect(c, Thin, x - 50, y, 100, 7); Rect(c, Thin, x - 38, y - 7, 76, 6);         // 段
            Rect(c, Thick, x - 24, y - 40, 48, 8);                                          // 座
            Line(c, Thick, 4f, x - 21, y - 34, x - 23, y - 9); Line(c, Thick, 4f, x + 21, y - 34, x + 23, y - 9);
            Rect(c, Thick, x - 22, y - 88, 5, 50); Rect(c, Thick, x + 17, y - 88, 5, 50);
            Rect(c, Thin, x - 17, y - 82, 34, 42);
            Poly(c, Thick, P(x - 26, y - 88), P(x, y - 101), P(x + 26, y - 88));
            foreach (float rx in new[] { 74f, 112f, W - 112, W - 74 })
            {
                for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4; Disc(c, White, rx + (float)Math.Cos(a) * 8, y - 60 + (float)Math.Sin(a) * 8, 3.2f); }
                Disc(c, Red, rx, y - 60, 4);
            }
        }

        // 5階: 岩屋。黒い岩が上と左右をふちどり、ぶどうのつるが下がる
        static void Cave(SKCanvas c, float W, float top, float gy, float s, bool roomy)
        {
            Random r = new Random(5 * 7919 + (int)gy);
            foreach (bool near in new[] { false, true })
            {
                float side = (near ? 13 : 30) * s, drop = (near ? 12 : 30) * s;
                using (SKPath p = new SKPath())
                {
                    p.MoveTo(0, top - 1); p.LineTo(0, gy);
                    p.LineTo(side * 0.7f, gy);
                    for (int i = 1; i <= 6; i++) p.LineTo(side * (0.6f + 0.6f * (float)r.NextDouble()), gy + (top + drop - gy) * i / 6.5f);
                    int n = 9;
                    for (int i = 0; i <= n; i++)
                        p.LineTo(side + (W - side * 2) * i / n, top + drop * (i % 2 == 0 ? 0.45f : 0.9f + 0.7f * (float)r.NextDouble()));
                    for (int i = 6; i >= 1; i--) p.LineTo(W - side * (0.6f + 0.6f * (float)r.NextDouble()), gy + (top + drop - gy) * i / 6.5f);
                    p.LineTo(W - side * 0.7f, gy); p.LineTo(W, gy); p.LineTo(W, top - 1); p.Close();
                    c.DrawPath(p, VaseArt.Fill(near ? Ink : Thin));
                }
            }
            if (!roomy) return;
            foreach (float x in new[] { W * 0.3f, W * 0.7f }) Vine(c, x, top + 14);
        }

        // 下がったぶどうのつる
        static void Vine(SKCanvas c, float x, float y0)
        {
            using (SKPath p = new SKPath())
            {
                p.MoveTo(x, y0); p.CubicTo(x + 16, y0 + 22, x - 16, y0 + 42, x + 4, y0 + 66);
                c.DrawPath(p, VaseArt.Stroke(Thick, 2.4f));
            }
            foreach (int d in new[] { -1, 1 })
            {
                float ly = y0 + (d < 0 ? 26 : 46);
                Poly(c, Thick, P(x, ly), P(x + d * 9, ly - 11), P(x + d * 14, ly - 4), P(x + d * 23, ly - 3), P(x + d * 16, ly + 4), P(x + d * 14, ly + 12));
            }
            for (int row = 0; row < 4; row++)       // ぶどうの房
                for (int i = 0; i < 4 - row; i++) Disc(c, row % 2 == 0 ? Red : Thick, x + 4 + (i - (3 - row) / 2f) * 8, y0 + 70 + row * 7, 4.2f);
        }

        // 8階: カリュプソーの島。茂った木と、枝に渡したぶどうのつる、木にとまる海の鳥
        static void Isle(SKCanvas c, float W, float top, float gy, float s, bool roomy)
        {
            float h = Math.Min(gy - top - 4, 225 * s);
            LeafyTree(c, 26 * s, gy, 58 * s, h); LeafyTree(c, W - 26 * s, gy, 58 * s, h * 0.94f);
            if (roomy)
            {
                using (SKPath p = new SKPath())
                {
                    p.MoveTo(40, top + 22); p.CubicTo(W * 0.3f, top + 6, W * 0.7f, top + 6, W - 40, top + 22);
                    c.DrawPath(p, VaseArt.Stroke(Thick, 3f));
                }
                Vine(c, W * 0.34f, top + 12); Vine(c, W * 0.66f, top + 12);
                foreach (int d in new[] { -1, 1 })      // 飛ぶ鳥
                {
                    float x = W / 2 + d * 16, y = top + 52 + d * 9;
                    using (SKPath p = new SKPath())
                    {
                        p.MoveTo(x - 13, y - 6); p.QuadTo(x - 5, y - 9, x, y); p.QuadTo(x + 5, y - 9, x + 13, y - 6);
                        c.DrawPath(p, VaseArt.Stroke(Thick, 2.2f));
                    }
                }
            }
            // 足元の草（すみれとセロリの原）
            Random r = new Random(8 * 7919 + (int)gy);
            for (float x = 10 * s; x < W; x += (22 + r.Next(14)) * s)
            {
                float fh = (9 + r.Next(8)) * s;
                Line(c, Thick, 1.3f, x, gy, x - 3 * s, gy - fh); Line(c, Thick, 1.3f, x, gy, x + 4 * s, gy - fh * 0.8f);
                Disc(c, r.Next(3) == 0 ? Red : White.WithAlpha(190), x - 3 * s, gy - fh, 1.8f * s);
            }
        }

        // 9階: 海の民の町。左に家、右に舟をつないだ港。上に、王の果樹園の実の飾り
        static void Harbour(SKCanvas c, float W, float top, float gy, float s, bool roomy)
        {
            float h = Math.Min(gy - top - 4, 190 * s);
            // 家: 三角の屋根と戸口
            float hx = 34 * s, hw = 34 * s, wall = gy - h * 0.42f;
            Rect(c, Thin, hx - hw, wall, hw * 2, gy - wall);
            Poly(c, Thin, P(hx - hw - 7 * s, wall - 1), P(hx, wall - 20 * s), P(hx + hw + 7 * s, wall - 1));
            Rect(c, Clay, hx - 7 * s, gy - 34 * s, 14 * s, 34 * s);
            Line(c, Clay, 1.3f, hx - hw, wall + 7 * s, hx + hw, wall + 7 * s);
            // 港の舟の帆柱と、反り返った船尾
            for (int i = 0; i < 3; i++)
            {
                float x = W - (14 + i * 26) * s, t = gy - h * (0.95f - i * 0.17f);
                Line(c, Thin, 3f * s, x, gy, x, t);
                Line(c, Thin, 2.4f * s, x - 13 * s, t + 9 * s, x + 13 * s, t + 9 * s);
                Line(c, Thin, 1.2f, x, t, x - 24 * s, gy - 14 * s);
            }
            using (SKPath p = new SKPath())
            {
                p.MoveTo(W - 96 * s, gy - 34 * s); p.CubicTo(W - 104 * s, gy - 12 * s, W - 88 * s, gy, W - 70 * s, gy); p.LineTo(W, gy); p.LineTo(W, gy - 13 * s); p.LineTo(W - 70 * s, gy - 13 * s);
                p.CubicTo(W - 82 * s, gy - 13 * s, W - 90 * s, gy - 20 * s, W - 96 * s, gy - 34 * s); p.Close();
                c.DrawPath(p, VaseArt.Fill(Thin));
            }
            if (roomy) Garland(c, W, top);
        }

        // 実と葉の飾り綱（アルキノオスの果樹園）
        static void Garland(SKCanvas c, float W, float top)
        {
            for (int k = 0; k < 3; k++)
            {
                float x0 = 40 + k * (W - 80) / 3, x1 = 40 + (k + 1) * (W - 80) / 3, mid = (x0 + x1) / 2;
                using (SKPath p = new SKPath()) { p.MoveTo(x0, top + 8); p.QuadTo(mid, top + 44, x1, top + 8); c.DrawPath(p, VaseArt.Stroke(Thick, 2.6f)); }
                for (int i = 1; i < 8; i++)
                {
                    float t = i / 8f, x = x0 + (x1 - x0) * t, y = top + 8 + 2 * t * (1 - t) * 36;
                    foreach (int d in new[] { -1, 1 }) Poly(c, Thick, P(x, y), P(x + d * 5, y + 3), P(x + d * 9, y + 10), P(x + d * 3, y + 8));
                }
                Disc(c, Red, mid, top + 38, 6); Poly(c, Red, P(mid - 3, top + 43), P(mid, top + 48), P(mid + 3, top + 43));      // ざくろ
                Disc(c, White, x0 + (x1 - x0) * 0.28f, top + 30, 3.4f); Disc(c, White, x0 + (x1 - x0) * 0.72f, top + 30, 3.4f);
            }
        }

        // 9階: アルキノオスの宮殿。柱と梁、松明を掲げる若者の像（原作では黄金の像）
        static void Palace(SKCanvas c, float W, float top, float gy, float s, bool roomy)
        {
            Lintel(c, W, top, s);
            Column(c, 24 * s, top + 15 * s, gy, 20 * s);
            Column(c, W - 24 * s, top + 15 * s, gy, 20 * s);
            if (!roomy) return;
            Garland(c, W, top + 14);
            foreach (float x in new[] { 74f, W - 74 })
            {
                float d = x < W / 2 ? 1 : -1, y = gy - 58;
                Rect(c, Thin, x - 13, gy - 14, 26, 14);                                          // 台
                Poly(c, Thin, P(x - 7, gy - 14), P(x + 7, gy - 14), P(x + 5, y), P(x - 5, y));
                Poly(c, Thin, P(x - 8, y + 24), P(x + 8, y + 24), P(x + 6, y - 22), P(x - 6, y - 22));
                Disc(c, Thin, x, y - 31, 8);
                Line(c, Thin, 5f, x + d * 4, y - 17, x + d * 17, y - 30);
                Line(c, Thick, 3f, x + d * 17, y - 24, x + d * 17, y - 50);                       // 松明
                Poly(c, Red, P(x + d * 17 - 5, y - 50), P(x + d * 17 - 3, y - 61), P(x + d * 17, y - 70), P(x + d * 17 + 4, y - 60), P(x + d * 17 + 5, y - 50));
            }
        }

        // 船旅の夜の海: 三日月と、船乗りの目じるしの大熊座
        static void NightSea(SKCanvas c, float W, float top, bool roomy)
        {
            if (!roomy) return;
            Disc(c, White, W - 62, top + 40, 17); Disc(c, Clay, W - 54, top + 36, 15);
            SKPoint[] bear = { P(52, top + 34), P(74, top + 28), P(94, top + 36), P(114, top + 46), P(118, top + 66), P(148, top + 64), P(150, top + 42) };
            for (int i = 0; i < bear.Length - 1; i++) Line(c, Thin, 1.2f, bear[i].X, bear[i].Y, bear[i + 1].X, bear[i + 1].Y);
            Line(c, Thin, 1.2f, bear[6].X, bear[6].Y, bear[3].X, bear[3].Y);
            foreach (SKPoint q in bear) Star(c, q.X, q.Y, 5);
            Random r = new Random(82 * 7919);
            for (int i = 0; i < 12; i++) Disc(c, White, 20 + r.Next((int)W - 40), top + 16 + r.Next(80), 1.3f);
        }

        static void Star(SKCanvas c, float x, float y, float r)
        {
            for (int i = 0; i < 4; i++) { double a = i * Math.PI / 4; float q = i % 2 == 0 ? r : r * 0.6f; Line(c, White, 1.6f, x - (float)Math.Cos(a) * q, y - (float)Math.Sin(a) * q, x + (float)Math.Cos(a) * q, y + (float)Math.Sin(a) * q); }
        }

        // オリーブの木: ねじれた幹と、細い葉。reach は枝を広げる向き（0 なら両側）
        static void Olive(SKCanvas c, float x, float gy, float h, float s, int reach)
        {
            using (SKPath p = new SKPath())
            {
                p.MoveTo(x - 13 * s, gy); p.CubicTo(x - 4 * s, gy - h * 0.2f, x - 14 * s, gy - h * 0.36f, x - 5 * s, gy - h * 0.6f);
                p.LineTo(x + 5 * s, gy - h * 0.6f); p.CubicTo(x + 2 * s, gy - h * 0.4f, x + 12 * s, gy - h * 0.24f, x + 13 * s, gy); p.Close();
                c.DrawPath(p, VaseArt.Fill(Thin));
            }
            Line(c, Clay, 1.3f, x - 3 * s, gy - 4, x - 2 * s, gy - h * 0.34f); Line(c, Clay, 1.3f, x + 4 * s, gy - h * 0.12f, x + 1 * s, gy - h * 0.5f);
            for (int k = 0; k < 5; k++)
            {
                float side = reach != 0 ? reach * (k + 0.4f) * 0.62f : (k - 2) * 0.62f, ex = x + side * 34 * s, ey = gy - h * (0.98f - 0.07f * Math.Abs(k - 2));
                float mx = x + (ex - x) * 0.35f, my = gy - h * 0.74f;
                using (SKPath p = new SKPath()) { p.MoveTo(x, gy - h * 0.57f); p.QuadTo(mx, my, ex, ey); c.DrawPath(p, VaseArt.Stroke(Thin, 3f * s)); }
                for (int i = 1; i <= 5; i++)
                {
                    float t = 0.3f + i * 0.14f, v = 1 - t, lx = v * v * x + 2 * v * t * mx + t * t * ex, ly = v * v * (gy - h * 0.57f) + 2 * v * t * my + t * t * ey;
                    foreach (int d in new[] { -1, 1 }) Poly(c, Thick, P(lx, ly), P(lx + d * 6 * s, ly - 5 * s), P(lx + d * 14 * s, ly - 5 * s), P(lx + d * 8 * s, ly + 0.5f * s));
                    if (i == 3) Disc(c, Red, lx, ly + 6 * s, 2.6f * s);
                }
            }
        }

        // 10階: イタケーの野。なだらかな丘、オリーブの木、屋敷の門、飛びかうつばめ
        static void Homeland(SKCanvas c, float W, float top, float gy, float s, bool roomy)
        {
            float h = Math.Min(gy - top - 4, 190 * s), wall = gy - h * 0.5f;
            using (SKPath p = new SKPath())     // 丘の線
            {
                p.MoveTo(0, gy - h * 0.3f); p.CubicTo(W * 0.2f, gy - h * 0.62f, W * 0.34f, gy - h * 0.5f, W * 0.48f, gy - h * 0.34f);
                p.CubicTo(W * 0.62f, gy - h * 0.5f, W * 0.72f, gy - h * 0.5f, W * 0.8f, gy - h * 0.4f);
                c.DrawPath(p, VaseArt.Stroke(Thin, 2.4f));
            }
            Olive(c, 40 * s, gy, h * 0.95f, s, 0);
            // 門: 2本の柱と三角の屋根、両開きの戸
            float x0 = W - 96 * s, x1 = W - 6 * s, mid = (x0 + x1) / 2;
            Poly(c, Thin, P(x0 - 8 * s, wall), P(mid, wall - 26 * s), P(x1 + 8 * s, wall));
            Rect(c, Thin, x0 - 4 * s, wall + 2, x1 - x0 + 8 * s, 8 * s);
            foreach (float x in new[] { x0 + 5 * s, x1 - 5 * s }) { Rect(c, Thin, x - 7 * s, wall + 12 * s, 14 * s, gy - wall - 12 * s); Line(c, Clay, 1.2f, x, wall + 16 * s, x, gy - 3); }
            Rect(c, Thin, mid - 22 * s, wall + 26 * s, 21 * s, gy - wall - 26 * s); Rect(c, Thin, mid + 1 * s, wall + 26 * s, 21 * s, gy - wall - 26 * s);
            foreach (int d in new[] { -1, 1 }) Disc(c, Clay, mid + d * 5 * s, gy - 26 * s, 2 * s);
            if (!roomy) return;
            Swallow(c, W * 0.42f, top + 46, 1); Swallow(c, W * 0.56f, top + 70, 1); Swallow(c, W * 0.5f, top + 24, -1);
        }

        // つばめ: 長い翼と、2つに分かれた尾
        static void Swallow(SKCanvas c, float x, float y, int d)
        {
            Poly(c, Thick, P(x + d * 12, y), P(x + d * 2, y - 4), P(x - d * 22, y - 10), P(x - d * 9, y), P(x - d * 24, y + 3), P(x + d * 2, y + 4));
            Poly(c, Thick, P(x + d * 5, y - 2), P(x - d * 4, y - 22), P(x - d * 12, y - 28), P(x - d * 5, y - 3));
            Poly(c, Thick, P(x + d * 4, y + 1), P(x + d * 2, y + 16), P(x - d * 6, y + 24), P(x - d * 4, y + 2));
            Disc(c, Red, x + d * 8, y + 1, 1.8f);
        }

        // 10階: 屋敷の大広間。柱と梁、かぎ模様の帯、葡萄酒をまぜる大きな器
        static void Hall(SKCanvas c, float W, float top, float gy, float s, bool roomy)
        {
            Lintel(c, W, top, s);
            Column(c, 24 * s, top + 15 * s, gy, 22 * s);
            Column(c, W - 24 * s, top + 15 * s, gy, 22 * s);
            if (!roomy) return;
            using (SKPath p = new SKPath())     // かぎ模様
            {
                float y = top + 26;
                for (float x = 52; x < W - 66; x += 18)
                {
                    p.MoveTo(x, y + 13); p.LineTo(x, y); p.LineTo(x + 13, y); p.LineTo(x + 13, y + 9); p.LineTo(x + 6, y + 9); p.LineTo(x + 6, y + 5);
                    p.MoveTo(x, y + 13); p.LineTo(x + 18, y + 13);
                }
                c.DrawPath(p, VaseArt.Stroke(Thick, 1.8f));
            }
            // 盾の飾り（武具は、地図のとおり別の壁に掛かっている）
            float cx = W / 2, t = top + 62;
            Poly(c, Thin, P(cx - 34, t), P(cx + 34, t), P(cx + 24, t + 36), P(cx + 8, t + 48), P(cx + 8, t + 57), P(cx + 19, t + 66), P(cx - 19, t + 66), P(cx - 8, t + 57), P(cx - 8, t + 48), P(cx - 24, t + 36));
            Rect(c, Thin, cx - 38, t - 6, 76, 5);
            foreach (int d in new[] { -1, 1 }) c.DrawArc(new SKRect(cx + d * 31 - 9, t + 8, cx + d * 31 + 9, t + 32), d > 0 ? -80 : 100, 160, false, VaseArt.Stroke(Thin, 3f));
            for (int i = -3; i <= 3; i++) { float x = cx + i * 8.4f; Poly(c, Clay, P(x, t + 9), P(x + 3, t + 15), P(x, t + 21), P(x - 3, t + 15)); }
            Line(c, Red, 2.4f, cx - 27, t + 27, cx + 27, t + 27);
        }

        // 10階: 夫婦の寝室。部屋の中に根を張ったオリーブの木と、織りかけの布が掛かった織機（原作第2・23歌）
        static void Bedroom(SKCanvas c, float W, float top, float gy, float s, bool roomy)
        {
            Olive(c, 30 * s, gy, Math.Min(gy - top - 6, 225 * s), s, 1);
            float h = Math.Min(gy - top - 10, 176 * s), x0 = W - 98 * s, x1 = W - 16 * s, t = gy - h;
            Line(c, Thin, 5 * s, x0, gy, x0 + 4 * s, t); Line(c, Thin, 5 * s, x1, gy, x1 - 4 * s, t);
            Line(c, Thick, 5 * s, x0 - 5 * s, t + 6 * s, x1 + 5 * s, t + 6 * s);
            float cloth = t + h * 0.4f;
            Rect(c, Thin, x0 + 8 * s, t + 9 * s, x1 - x0 - 16 * s, cloth - t - 9 * s);
            for (int i = 0; i < 4; i++) Line(c, i % 2 == 0 ? Red : White, 2f * s, x0 + 8 * s, t + (16 + i * 13) * s, x1 - 8 * s, t + (16 + i * 13) * s);
            for (int i = 0; i <= 8; i++)
            {
                float x = x0 + 10 * s + (x1 - x0 - 20 * s) * i / 8, y = gy - (20 + i % 2 * 7) * s;
                Line(c, Thin, 1.1f, x, cloth, x, y);
                Poly(c, Thick, P(x, y), P(x + 3 * s, y + 8 * s), P(x - 3 * s, y + 8 * s));       // おもり
            }
        }

        // 葉の茂った木（はんの木・ポプラ）
        static void LeafyTree(SKCanvas c, float x, float gy, float w, float h)
        {
            Poly(c, Thin, P(x - w * 0.09f, gy), P(x - w * 0.05f, gy - h * 0.6f), P(x + w * 0.05f, gy - h * 0.6f), P(x + w * 0.09f, gy));
            float[] ox = { 0, -0.32f, 0.32f, -0.2f, 0.22f, 0 }, oy = { 0.9f, 0.74f, 0.72f, 0.56f, 0.54f, 0.68f };
            for (int i = 0; i < ox.Length; i++) Disc(c, Thin, x + ox[i] * w, gy - h * oy[i], w * 0.32f);
            for (int i = 0; i < ox.Length; i++) c.DrawArc(new SKRect(x + ox[i] * w - w * 0.2f, gy - h * oy[i] - w * 0.2f, x + ox[i] * w + w * 0.2f, gy - h * oy[i] + w * 0.2f), 200, 120, false, VaseArt.Stroke(Clay, 1.2f));
        }

        // 8階の海: 静かなら太陽とイルカ、嵐なら渦巻く黒い雲（波は DrawWaves で毎フレーム描く）
        static void OpenSea(SKCanvas c, float W, float top, float gy, float s, bool roomy, bool storm)
        {
            if (storm)
            {
                float cy = top + 14 * s;
                for (float x = -10 * s; x < W + 20 * s; x += 46 * s)
                {
                    float y = cy + (float)Math.Sin(x * 0.05f) * 5 * s;
                    Disc(c, Thick, x, y, 22 * s); Disc(c, Thick, x + 23 * s, y - 5 * s, 20 * s);
                    c.DrawArc(new SKRect(x - 12 * s, y - 12 * s, x + 12 * s, y + 12 * s), 150, 260, false, VaseArt.Stroke(Clay, 1.5f));
                    c.DrawArc(new SKRect(x - 6 * s, y - 6 * s, x + 6 * s, y + 6 * s), 20, 230, false, VaseArt.Stroke(Clay, 1.3f));
                }
                Random r = new Random(81 * 7919);
                for (int i = 0; i < (roomy ? 26 : 12); i++)       // 横なぐりの雨
                {
                    float x = r.Next((int)W), y = top + 44 * s + (float)r.NextDouble() * (gy - top - 90 * s);
                    Line(c, Thin, 1.4f, x, y, x - 7 * s, y + 15 * s);
                }
                return;
            }
            if (!roomy) return;
            Disc(c, White, W / 2, top + 40, 17);
            for (int i = 0; i < 12; i++)
            {
                double a = i * Math.PI / 6;
                Line(c, White, 1.8f, W / 2 + (float)Math.Cos(a) * 21, top + 40 + (float)Math.Sin(a) * 21, W / 2 + (float)Math.Cos(a) * 29, top + 40 + (float)Math.Sin(a) * 29);
            }
            Dolphin(c, W * 0.2f, top + 70, 1); Dolphin(c, W * 0.82f, top + 56, 1);
        }

        // 6階: 両側の崖と、跳ねるイルカ（波は動かすので DrawWaves で毎フレーム描く）
        static void Strait(SKCanvas c, float W, float top, float gy, float s, bool roomy)
        {
            float h = gy - top;
            Poly(c, Thin, P(0, top), P(42 * s, top), P(30 * s, top + h * 0.22f), P(38 * s, top + h * 0.45f), P(20 * s, top + h * 0.7f), P(27 * s, gy), P(0, gy));
            Poly(c, Thin, P(W, top), P(W - 34 * s, top), P(W - 42 * s, top + h * 0.2f), P(W - 24 * s, top + h * 0.5f), P(W - 32 * s, top + h * 0.75f), P(W - 20 * s, gy), P(W, gy));
            Line(c, Clay, 1.3f, 14 * s, top + h * 0.12f, 22 * s, top + h * 0.4f);
            Line(c, Clay, 1.3f, W - 14 * s, top + h * 0.15f, W - 20 * s, top + h * 0.42f);
            if (!roomy) return;
            Dolphin(c, W * 0.36f, top + 62, 1); Dolphin(c, W * 0.65f, top + 40, 1);
        }

        static void Dolphin(SKCanvas c, float x, float y, int d)
        {
            using (SKPath p = new SKPath())
            {
                p.MoveTo(x + d * 37, y + 9);                                                    // 口の先
                p.CubicTo(x + d * 24, y - 12, x - d * 8, y - 20, x - d * 30, y + 9);            // 背
                p.LineTo(x - d * 43, y + 9); p.LineTo(x - d * 34, y + 15); p.LineTo(x - d * 35, y + 27);   // 尾
                p.LineTo(x - d * 25, y + 15);
                p.CubicTo(x - d * 6, y + 0, x + d * 12, y + 4, x + d * 24, y + 10); p.Close();
                c.DrawPath(p, VaseArt.Fill(Thick));
            }
            Poly(c, Thick, P(x - d * 2, y - 11), P(x - d * 14, y - 22), P(x - d * 14, y - 7));  // 背びれ
            Poly(c, Thick, P(x + d * 8, y + 1), P(x - d * 2, y + 15), P(x - d * 2, y + 1));     // 胸びれ
            Disc(c, White, x + d * 22, y + 1, 1.8f);
        }

        // 7階: 糸杉と三日月、地面に咲くアスポデロスの花
        static void Underworld(SKCanvas c, float W, float top, float gy, float s, bool roomy)
        {
            float h = Math.Min(gy - top - 4, 235 * s);
            Cypress(c, 25 * s, gy, 30 * s, h); Cypress(c, W - 25 * s, gy, 30 * s, h * 0.92f);
            if (roomy)
            {
                Cypress(c, 66, gy, 22, h * 0.6f); Cypress(c, W - 66, gy, 22, h * 0.66f);
                Disc(c, White, W / 2, top + 48, 19); Disc(c, Clay, W / 2 + 9, top + 43, 17);
            }
            Random r = new Random(7 * 7919 + (int)gy);
            for (float x = 12 * s; x < W; x += (30 + r.Next(16)) * s)
            {
                float fh = (18 + r.Next(14)) * s;
                Line(c, Thick, 1.3f, x, gy, x, gy - fh);
                Line(c, Thick, 1.3f, x, gy, x - 5 * s, gy - fh * 0.45f); Line(c, Thick, 1.3f, x, gy, x + 5 * s, gy - fh * 0.4f);
                for (int i = 0; i < 4; i++) Disc(c, White.WithAlpha(190), x + (i % 2 == 0 ? -1.8f : 1.8f) * s, gy - fh + i * 3 * s, 1.7f * s);
            }
        }

        static void Cypress(SKCanvas c, float x, float gy, float w, float h)
        {
            Rect(c, Thin, x - w * 0.09f, gy - h * 0.12f, w * 0.18f, h * 0.12f);
            using (SKPath p = new SKPath())
            {
                p.MoveTo(x, gy - h);
                p.CubicTo(x + w * 0.3f, gy - h * 0.7f, x + w * 0.75f, gy - h * 0.2f, x, gy - h * 0.07f);
                p.CubicTo(x - w * 0.75f, gy - h * 0.2f, x - w * 0.3f, gy - h * 0.7f, x, gy - h); p.Close();
                c.DrawPath(p, VaseArt.Fill(Thin));
            }
            Line(c, Clay, 1.1f, x, gy - h * 0.8f, x, gy - h * 0.2f);
        }

        //
        // 動く波（6階と8階の海）。同じ形の巻き波を、海面のゆったりしたうねりに乗せて流す。
        // 波の1つ1つを伸び縮みさせたり形を変えたりすると、生き物のように見えて気持ちが悪いので、しない
        //

        // 1/f ゆらぎ: 速さを約2倍ずつ変えた波を同じ強さで足す（ゆっくりした変化も速い変化も同じくらい含まれる）。およそ -1〜1
        static float Pink(float t, int seed)
        {
            double s = 0, f = 0.045;
            for (int i = 0; i < 5; i++, f *= 2.07) s += Math.Sin(2 * Math.PI * f * t + seed * 1.7 + i * i * 2.4);
            return (float)(s / 2.6);
        }

        // 海面のうねり（左へ進む長い波2つ。強さは 1/f ゆらぎでゆっくり変わる）。下がプラスで、およそ -1〜1。筏の揺れにも使う
        internal static float Swell(float x, float t)
        {
            double a = Math.Sin(0.95 * t + 0.0125 * x), b = Math.Sin(1.45 * t + 0.027 * x + 2.1);
            return (float)(a + 0.6 * b) * (1 + 0.3f * Pink(t * 0.4f, 9)) / 1.3f;
        }

        // うねりの高さ（ピクセル）
        internal static float SwellHeight(float scale, bool storm) { return (storm ? 4.5f : 2.6f) * Math.Max(0.55f, scale); }

        // 波が流れた距離。流れる速さも 1/f ゆらぎで少し変わる
        internal static float Drift(float speed, float t, int seed) { return speed * (t + 0.33f * Pink(t * 0.3f, seed)); }

        public static void DrawWaves(Graphics g, float W, float gy, float scale, float time, bool storm)
        {
            // 奥の波は薄い色でゆっくり、手前の黒い波は速く
            float k = Math.Max(0.55f, scale), rise = SwellHeight(scale, storm);
            WaveRow(g, W, gy - 7 * k, k, time, rise, storm, false);
            WaveRow(g, W, gy, k, time, rise, storm, true);
        }

        static void WaveRow(Graphics g, float W, float gy, float k, float time, float rise, bool storm, bool front)
        {
            float period = 26 * k, tall = storm ? 1.3f : 1f, sx = front ? 0 : 90;
            float pos = Drift((front ? 15 : 7) * (storm ? 1.5f : 1) * k, time, front ? 3 : 4) + (front ? 0 : period / 2);
            float first = -((pos % period + period) % period) - period;
            using (Brush body = new SolidBrush(front ? VaseArt.InkG : ThickG))
            using (Brush white = new SolidBrush(VaseArt.WhiteG))
                for (float x0 = first; x0 < W + period; x0 += period)
                {
                    float x1 = x0 + period, d0 = Swell(x0 + sx, time) * rise, d1 = Swell(x1 + sx, time) * rise;
                    // 巻き波。進む向きの左へ崩れるよう、x は右端から左へ測る
                    Func<float, float, PointF> at = (x, y) => new PointF(x1 - x * k, gy + (y < 0 ? y * tall : y) * k + d1 + (d0 - d1) * x / 26);
                    using (GraphicsPath p = new GraphicsPath())
                    {
                        p.AddBezier(at(0, 3), at(5, -17), at(24, -17), at(21, -3));
                        p.AddBezier(at(21, -3), at(19, 2), at(11, 1), at(13, -5));
                        p.AddLine(at(13, -5), at(26, 3));
                        p.AddLine(at(26, 3), new PointF(x0 - 0.5f, gy + 9 * k));
                        p.AddLine(new PointF(x0 - 0.5f, gy + 9 * k), new PointF(x1 + 0.5f, gy + 9 * k));
                        p.CloseFigure();
                        g.FillPath(body, p);
                    }
                    if (!front) continue;
                    PointF c = at(16, -5);
                    float r = 1.5f * k;
                    g.FillEllipse(white, c.X - r, c.Y - r, r * 2, r * 2);
                }
        }
    }
}
