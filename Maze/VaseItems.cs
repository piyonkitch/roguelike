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
using SkiaSharp;
using static Maze.VaseMan;

#pragma warning disable CS0618     // SKPath の組み立て方（VaseArt.cs と同じ）

namespace Maze
{
    //
    // 壺絵（黒像式）の「物」。黒い影絵・きざみ線・後から塗る赤と白で描く。
    // ただし見た目で区別できる情報（Potion の色・Scroll のラベル・宝石の色と大きさ・錆び・Kerkis）は絵でも区別する
    // （Potion の瓶と宝石だけは本当の色で塗る）。各 Figure の PaintVase から呼ぶ
    //
    static class VaseItems
    {
        static readonly SKColor Clay = VaseArt.Clay, Ink = VaseArt.Ink, Red = VaseArt.Red, White = VaseArt.White;
        internal static readonly SKColor Ochre = new SKColor(0xD7, 0xAA, 0x32);     // 金貨・実の色（HP バーの黄色と同じ）

        static SKColor Sk(Color c) { return new SKColor(c.R, c.G, c.B, c.A); }
        static SKColor Mix(SKColor a, SKColor b, float k)
        {
            return new SKColor((byte)(a.Red + (b.Red - a.Red) * k), (byte)(a.Green + (b.Green - a.Green) * k), (byte)(a.Blue + (b.Blue - a.Blue) * k), a.Alpha);
        }
        static float Sin(double x) { return (float)Math.Sin(x); }
        static float Cos(double x) { return (float)Math.Cos(x); }
        static SKRect R(float x, float y, float w, float h) { return new SKRect(x, y, x + w, y + h); }
        static void OOval(SKCanvas c, SKColor fill, SKColor line, SKRect r, float ow)
        {
            c.DrawOval(r, VaseArt.Stroke(line, ow * 2));
            c.DrawOval(r, VaseArt.Fill(fill));
        }
        static void Arc(SKCanvas c, SKColor col, float w, SKRect r, float start, float sweep)
        {
            using (SKPath path = new SKPath()) { path.AddArc(r, start, sweep); c.DrawPath(path, VaseArt.Stroke(col, w)); }
        }
        static void Text(SKCanvas c, string s, float size, SKColor col, SKPoint p, Anim a)
        {
            using (SKFont f = new SKFont(VaseArt.LetterFace, size))
            {
                c.Save();
                if (a.dir < 0) { c.Translate(p.X, 0); c.Scale(-1, 1); c.Translate(-p.X, 0); }   // 左向きでも文字は読めるように
                c.DrawText(s, p.X, p.Y + size * 0.35f, SKTextAlign.Center, f, VaseArt.Fill(col));
                c.Restore();
            }
        }

        // Potion: 小さな香油瓶（アリュバロス）。胴を液体の色（未識別名の色）で塗り、黒い首と口、黒い輪郭
        internal static void Potion(SKCanvas c, Anim a, Color liquid)
        {
            SKColor body = Mix(Sk(liquid), Clay, 0.12f);
            SKPoint ctr = P(0, -10);
            float rr = 9.5f;
            OOval(c, body, Ink, R(ctr.X - rr, ctr.Y - rr, rr * 2, rr * 2), 1.1f);
            // 胴の帯（きざみの線）と、ゆれる液のつや
            Arc(c, Ink, 0.9f, R(ctr.X - rr * 0.95f, ctr.Y - rr * 0.35f, rr * 1.9f, rr * 0.7f), 0, 180);
            float sl = Sin(a.time * 3) * 1.2f;
            Arc(c, White.WithAlpha(200), 1.4f, R(ctr.X - rr * 0.7f + sl * 0.3f, ctr.Y - rr * 0.7f, rr * 1.4f, rr * 1.4f), 200, 50);
            // 首・口・取っ手
            Limb(c, Ink, P(0, -18), P(0, -24), 5, 5);
            OOval(c, Ink, Clay, R(-5, -28, 10, 4), 0.6f);
            Ring(c, Ink, 1.2f, P(4.5f, -21), 2.4f);
        }

        // Scroll: 白い羊皮紙を黒い軸に巻き、黒でラベルを書く。赤い封蝋
        internal static void Scroll(SKCanvas c, Anim a, string label)
        {
            c.DrawRect(R(-13, -16, 26, 13), VaseArt.Stroke(Ink, 1.6f));
            c.DrawRect(R(-13, -16, 26, 13), VaseArt.Fill(White));
            foreach (float x in new[] { -13f, 13f })
            {
                OOval(c, Ink, Clay, R(x - 3, -17, 6, 15), 0.6f);
                Ln(c, Clay, 0.7f, P(x - 1.5f, -10), P(x + 1.5f, -10));
            }
            if (!string.IsNullOrEmpty(label)) Text(c, label, 6.5f, Ink, P(-1, -9.5f), a);
            ODisc(c, Red, Ink, P(8, -4), 2.4f, 0.6f);
        }

        // 宝石: 本当の色のカット面に黒い輪郭。大きな原石は白い光の線を放つ
        internal static void Gem(SKCanvas c, Anim a, Color color, bool large)
        {
            float s = large ? 11f : 7f;
            SKColor baseC = Sk(color), light = Mix(baseC, SKColors.White, 0.45f), dark = Mix(baseC, SKColors.Black, 0.4f);
            if (large)
            {
                float pulse = 0.7f + 0.3f * Sin(a.time * 3);
                SKPoint ctr = P(0, -1.1f * s);
                for (int i = 0; i < 12; i++)
                {
                    float ang = i * (float)Math.PI / 6 + a.time * 0.4f;
                    SKPoint d = P(Cos(ang), Sin(ang) * 0.8f);
                    Ln(c, White.WithAlpha((byte)(200 * pulse)), 1.1f, Add(ctr, Mul(d, s * 1.35f)), Add(ctr, Mul(d, s * (1.75f + (i % 2) * 0.35f))));
                }
            }
            SKPoint tl = P(-0.55f * s, -1.9f * s), tr = P(0.55f * s, -1.9f * s);
            SKPoint gl = P(-s, -1.4f * s), gr = P(s, -1.4f * s), tip = P(0, -0.1f * s);
            OPoly(c, baseC, Ink, 1.0f, tl, tr, gr, tip, gl);
            Poly(c, light, tl, tr, gr, gl);
            Poly(c, dark, P(0, -1.4f * s), gr, tip);
            Ln(c, Ink, 0.8f, gl, gr);
            Ln(c, Ink, 0.7f, tl, P(-0.3f * s, -1.4f * s), tip);
            Ln(c, Ink, 0.7f, tr, P(0.3f * s, -1.4f * s), tip);
            float tw = Math.Abs(Sin(a.time * 3 + s)) * 3.5f;
            SKPoint sp = P(0.45f * s, -1.95f * s);
            Ln(c, White, 1f, P(sp.X - tw, sp.Y), P(sp.X + tw, sp.Y));
            Ln(c, White, 1f, P(sp.X, sp.Y - tw), P(sp.X, sp.Y + tw));
        }

        // 金貨の山: 黄土色の金貨に黒い縁、白いつや
        static readonly SKPoint[] Pile = { P(0, 0), P(-7, 0), P(7, 0), P(-3.5f, -3), P(3.5f, -3), P(0, -6), P(0, -9) };
        internal static void Gold(SKCanvas c, Anim a, int coins)
        {
            for (int i = 0; i < coins; i++)
            {
                SKPoint p = Pile[i];
                OOval(c, Ochre, Ink, R(p.X - 4.5f, p.Y - 4.5f, 9, 4), 0.6f);
                Ln(c, White, 0.8f, P(p.X - 2, p.Y - 3.4f), P(p.X + 1, p.Y - 3.8f));
            }
        }

        // 地面の武器（手に持つ武器と同じ絵）
        internal static void Weapon(SKCanvas c, Anim a, WeaponKind kind, bool kerkis, bool rust)
        {
            float len = Humanoid.WeaponLength(kind) * 1.15f;
            float y = kind == WeaponKind.Pick ? -9 : -3;     // つるはしは頭が大きいので、地面にめり込まないよう少し上げる
            WeaponAt(c, kind, P(-len * 0.45f, y), 1.45f, 1.15f, kerkis, rust, Color.Empty, a);
        }

        // 防具: 胸当て。種類で模様を描き分ける（人物の鎧と同じ考え方）。錆びは赤い点
        internal static void Armor(SKCanvas c, Anim a, string kindName, bool rust)
        {
            SKPoint[] shape = { P(-12, -26), P(-6, -28), P(6, -28), P(12, -26), P(13, -17), P(10, -3), P(-10, -3), P(-13, -17) };
            bool cloak = kindName.Contains("Cloak"), crystal = kindName.Contains("Crystal"), leather = kindName.Contains("Leather");
            if (cloak)
            {
                // 透明のクローク: たたんだ黒い外套に、白い点の縁取り
                SKPoint[] cl = { P(-12, -24), P(-4, -27), P(4, -27), P(12, -24), P(14, -4), P(0, -2), P(-14, -4) };
                OPoly(c, Ink, Clay, 1.0f, cl);
                Ln(c, Clay, 0.9f, P(-5, -25), P(-7, -5));
                Ln(c, Clay, 0.9f, P(4, -25), P(6, -5));
                for (int i = 0; i < 7; i++) Disc(c, White, P(-12 + i * 4, -4.5f + Math.Abs(i - 3) * 0.6f), 0.9f);
                return;
            }
            OPoly(c, crystal ? White : leather ? Red : Ink, crystal ? Ink : Clay, 1.0f, shape);
            c.Save();
            using (SKPath clip = new SKPath())
            {
                clip.MoveTo(shape[0]); for (int i = 1; i < shape.Length; i++) clip.LineTo(shape[i]); clip.Close();
                c.ClipPath(clip);
            }
            if (crystal)
                for (float k = -40; k < 40; k += 5) { Ln(c, Ink, 0.7f, P(k, -30), P(k + 30, 0)); Ln(c, Ink, 0.7f, P(k, -30), P(k - 30, 0)); }
            else if (leather)
            {
                Ln(c, Ink, 0.8f, P(-6, -26), P(-6, -4)); Ln(c, Ink, 0.8f, P(6, -26), P(6, -4));
                for (float y = -24; y < -4; y += 3) { Disc(c, Ink, P(-6, y), 0.5f); Disc(c, Ink, P(6, y), 0.5f); }
            }
            else if (kindName.Contains("Ring"))
            {
                for (float y = -24; y < -3; y += 4)
                    for (float x = -12 + (((int)(y / 4)) % 2 == 0 ? 0 : 2); x < 13; x += 4) Ring(c, Clay, 0.7f, P(x, y), 1.4f);
            }
            else if (kindName.Contains("Scale"))
            {
                for (float y = -26; y < -3; y += 3.5f)
                    for (float x = -13 + (((int)(y / 3.5f)) % 2 == 0 ? 0 : 2); x < 13; x += 4) Arc(c, Clay, 0.7f, R(x - 2, y - 1, 4, 4), 0, 180);
            }
            else if (kindName.Contains("Chain"))
            {
                for (float k = -40; k < 40; k += 3) { Ln(c, Clay, 0.6f, P(k, -30), P(k + 30, 0)); Ln(c, Clay, 0.6f, P(k, -30), P(k - 30, 0)); }
            }
            else if (kindName.Contains("Banded"))
            {
                for (float y = -23; y < -4; y += 6) Ln(c, Clay, 1.3f, P(-14, y), P(14, y));
            }
            else
            {
                // 板金（Plate Mail）: 胸の稜線と、白いつや
                Ln(c, Clay, 1.2f, P(0, -27), P(0, -4));
                Arc(c, Clay, 0.9f, R(-11, -26, 10, 10), 180, 150);
                Arc(c, Clay, 0.9f, R(1, -26, 10, 10), 210, 150);
                Ln(c, White, 1.2f, P(-8, -22), P(-7, -10));
            }
            if (rust) for (int i = 0; i < 8; i++) Disc(c, Red, P(-9 + (i * 7) % 19, -24 + (i * 5) % 19), 1.2f);
            c.Restore();
            Arc(c, crystal ? Ink : Clay, 1.2f, R(-6, -31, 12, 7), 0, 180);    // 首まわり
        }

        // イーノーのヴェール: 白い布がゆるやかに波打つ。黒い縁と赤い飾りの帯
        internal static void Veil(SKCanvas c, Anim a)
        {
            float t = a.time * 2.2f;
            SKPoint[] top = new SKPoint[7], bottom = new SKPoint[7];
            for (int i = 0; i < 7; i++)
            {
                float x = -13 + i * 26f / 6f;
                top[i] = P(x, -22 + Sin(t + i * 0.9f) * 2.5f);
                bottom[i] = P(x, -2 + Sin(t + i * 0.9f + 1.2f) * 1.5f);
            }
            SKPoint[] cloth = new SKPoint[14];
            for (int i = 0; i < 7; i++) { cloth[i] = top[i]; cloth[13 - i] = bottom[i]; }
            OPoly(c, White.WithAlpha(225), Ink, 0.7f, cloth);
            SKPoint[] band = new SKPoint[7];
            for (int i = 0; i < 7; i++) band[i] = Mid(top[i], bottom[i], 0.82f);
            Ln(c, Red, 1.6f, band);
            for (int i = 1; i < 6; i += 2) Ln(c, Ink, 0.6f, top[i], Mid(top[i], bottom[i], 0.75f));
        }

        // 木材: 黒い丸太に木目を刻み、切り口は黄土色
        internal static void Timber(SKCanvas c, Anim a)
        {
            OPoly(c, Ink, Clay, 0.7f, P(-6, -11), P(-10, -17), P(-7, -17), P(-2, -11));
            OPoly(c, Ink, Clay, 0.8f, P(-19, -12), P(15, -13), P(15, -1), P(-19, -2));
            Ln(c, Clay, 0.8f, P(-16, -9), P(4, -9.5f)); Ln(c, Clay, 0.8f, P(-9, -5), P(9, -5));
            OOval(c, Ochre, Ink, R(11, -13, 8, 12), 0.7f);
            Ring(c, Ink, 0.8f, P(15, -7), 2.2f);
        }

        // 帆布: たたんだ白い布に、赤い縁取りと縄
        internal static void SailCloth(SKCanvas c, Anim a)
        {
            OPoly(c, White, Ink, 0.9f, P(-15, 0), P(-16, -13), P(-9, -18), P(10, -18), P(16, -12), P(15, 0));
            for (int i = 1; i <= 3; i++) Ln(c, i == 1 ? Red : Ink, i == 1 ? 1.6f : 0.8f, P(-15, -i * 4), P(15, -i * 4));
            Ln(c, Ink, 1.8f, P(-5, -18), P(-5, 0)); Ln(c, Ink, 1.8f, P(6, -18), P(6, 0));
        }

        // アンブロシア: 黒い杯に盛った白い実。まわりに白い光
        internal static void Ambrosia(SKCanvas c, Anim a)
        {
            float glow = Sin(a.time * 2.5f) * 0.6f;
            for (int i = 0; i < 8; i++)
            {
                SKPoint d = Dir(i * 0.785f + a.time * 0.4f, 1);
                Ln(c, White, 1f, Add(P(0, -17), Mul(d, 9.5f)), Add(P(0, -17), Mul(d, 12.5f + glow)));
            }
            ODisc(c, White, Ink, P(-4, -16), 3.6f, 0.6f); ODisc(c, White, Ink, P(4, -16), 3.6f, 0.6f); ODisc(c, White, Ink, P(0, -20), 3.6f, 0.6f);
            OPoly(c, Ink, Clay, 0.7f, P(-11, -15), P(11, -15), P(6, -7), P(1.5f, -6), P(1.5f, -2), P(6, 0), P(-6, 0), P(-1.5f, -2), P(-1.5f, -6), P(-6, -7));
            Ln(c, Ochre, 1.2f, P(-8.5f, -12.5f), P(8.5f, -12.5f));
        }

        // 竪琴: 亀の甲羅の胴、曲がった2本の腕、横木と弦。base（下の端）が原点
        internal static void Lyre(SKCanvas c, Anim a)
        {
            for (int pass = 0; pass < 2; pass++)     // 地の色の縁 → 黒
            {
                SKColor col = pass == 0 ? Clay : Ink; float w = pass == 0 ? 4.6f : 2.8f;
                foreach (int d in new[] { -1, 1 }) Bez(c, col, w, P(d * 6, -9), P(d * 14, -16), P(d * 12, -24), P(d * 7, -30));
                Ln(c, col, w, P(-11, -27), P(11, -27));
            }
            OOval(c, Ink, Clay, R(-9, -13, 18, 13), 1f);
            Arc(c, Ochre, 1.4f, R(-6, -11, 12, 8), 190, 160);
            for (int i = -2; i <= 2; i++) Ln(c, White, 0.9f, P(i * 2.2f, -5), P(i * 2.6f + Sin(a.time * 14 + i) * 0.3f, -27));
        }

        // 川の口: 岸に横たえた水がめから、白い水が海へ流れ出る（川の神の水がめ）。木と葦
        internal static void Shore(SKCanvas c, Anim a)
        {
            Func<float, float, SKPoint> water = (s, t) => { System.Drawing.PointF w = ShoreFig.Water(s, t); return P(w.X, w.Y); };
            OPoly(c, Ink, Clay, 0.9f, P(-26, 5), P(-16, -14), P(4, -24), P(40, -28), P(80, -26), P(80, 5));
            Ln(c, Ink, 2.9f, P(68, -26), P(69, -35), P(67, -42));
            foreach (SKPoint q in new[] { P(60, -45), P(75, -45), P(67, -51) }) ODisc(c, Ink, Clay, q, 8f, 0.8f);
            using (SKPath w = new SKPath())
            {
                w.MoveTo(water(0, 0));
                for (int i = 1; i <= 12; i++) w.LineTo(water(0, i / 12f));
                for (int i = 12; i >= 0; i--) w.LineTo(water(1, i / 12f));
                w.Close();
                c.DrawPath(w, VaseArt.Stroke(Ink, 2f)); c.DrawPath(w, VaseArt.Fill(White));
            }
            for (int i = 0; i < 8; i++)      // 流れ落ちる水の線
            {
                float t = ShoreFig.Flow(i, a), s = ShoreFig.Lane(i);
                Ln(c, Ink, 1f, water(s, t), water(s, Math.Min(1, t + 0.09f)), water(s, Math.Min(1, t + 0.18f)));
            }
            for (int i = 0; i < 5; i++) ODisc(c, White, Ink, P(-46 + i * 10, 2 - Math.Abs(Sin(a.time * 4 + i * 1.7f)) * 5), 2.6f, 0.8f);      // しぶき
            // 水がめ: 赤い帯と、ぎざぎざの模様
            c.Save(); c.Translate(4, -38); c.RotateDegrees(-8);
            OOval(c, Ink, Clay, R(4, -14, 36, 28), 1f); OPoly(c, Ink, Clay, 1f, P(8, -7), P(-2, -9), P(-2, 9), P(8, 7)); OOval(c, White, Ink, R(-5, -10, 6, 20), 1f);
            OPoly(c, Ink, Clay, 1f, P(37, -6), P(45, -9), P(45, 9), P(37, 6));
            Ln(c, Red, 2.2f, P(14, -12), P(14, 12)); Ln(c, Red, 2.2f, P(32, -11), P(32, 11));
            for (int i = -1; i <= 1; i++) Ln(c, Clay, 1f, P(18, i * 6), P(21, i * 6 - 3), P(24, i * 6), P(27, i * 6 - 3), P(29, i * 6 - 1));
            c.Restore();
            for (int i = 0; i < 5; i++)      // 葦
            {
                float x = 22 + i * 6, y = -14 - i % 3 * 5, sway = Sin(a.time * 1.5f + i) * 2;
                Ln(c, Clay, 3f, P(x, 4), P(x + sway, y)); Ln(c, Ink, 1.5f, P(x, 4), P(x + sway, y)); OOval(c, Red, Clay, R(x + sway - 1.6f, y - 7, 3.2f, 8), 0.7f);
            }
        }

        // モーリュの根: 黒い根と茎に、白い（乳白色の）花。花の芯は赤
        internal static void Moly(SKCanvas c, Anim a)
        {
            OOval(c, Ink, Clay, R(-5, -7, 10, 6), 0.6f);
            Ln(c, Ink, 1.2f, P(-3, -3), P(-9, 0));
            Ln(c, Ink, 1.2f, P(2, -3), P(8, 1));
            Ln(c, Ink, 1f, P(0, -2), P(1, 1));
            Ln(c, Ink, 1.5f, P(0, -6), P(1, -22));
            OPoly(c, Ink, Clay, 0.5f, P(0, -12), P(-8, -16), P(-1, -15));
            OPoly(c, Ink, Clay, 0.5f, P(1, -16), P(8, -20), P(1, -19));
            SKPoint fc = P(1 + Sin(a.time * 2) * 0.8f, -24);
            for (int i = 0; i < 5; i++) ODisc(c, White, Ink, Add(fc, Dir(i * 1.2566f, 3f)), 2.4f, 0.5f);
            Disc(c, Red, fc, 1.5f);
        }

        // ロートスの実: 黒い枝と葉に、黄土色の実
        internal static void Lotus(SKCanvas c, Anim a)
        {
            Ln(c, Ink, 1.8f, P(-9, -1), P(8, -18));
            OPoly(c, Ink, Clay, 0.5f, P(-2, -8), P(-10, -14), P(-3, -12));
            OPoly(c, Ink, Clay, 0.5f, P(4, -14), P(4, -24), P(7, -16));
            float glow = Sin(a.time * 2) * 0.4f;
            ODisc(c, Ochre, Ink, P(-4, -4), 3.6f + glow, 0.7f);
            ODisc(c, Ochre, Ink, P(3, -9), 3.4f + glow, 0.7f);
            ODisc(c, Ochre, Ink, P(8, -17), 3f + glow, 0.7f);
            Disc(c, White, P(-5, -5), 1.1f);
        }

        // 祭壇: 黒い石の台座に、雷文の帯ときざみの石組み。くぼみは空なら黒、はめ込み済みなら宝石の色に光る
        internal static void Altar(SKCanvas c, Anim a, Altar altar)
        {
            OPoly(c, Ink, Clay, 0.8f, P(-17, -6), P(17, -6), P(17, 0), P(-17, 0));
            OPoly(c, Ink, Clay, 0.8f, P(-10, -28), P(10, -28), P(10, -6), P(-10, -6));
            Ln(c, Clay, 0.7f, P(-5, -27), P(-5, -7));
            Ln(c, Clay, 0.7f, P(5, -27), P(5, -7));
            OPoly(c, Ink, Clay, 0.8f, P(-19, -34), P(19, -34), P(19, -28), P(-19, -28));
            // 上の板の白い点の飾り
            for (int i = 0; i < 9; i++) Disc(c, White, P(-16 + i * 4, -31), 0.7f);
            SKPoint sock = P(0, -18);
            bool embedded = altar != null && altar.embeddedGem != null && !a.before;
            if (embedded)
            {
                SKColor gc = Sk(altar.embeddedGem.DisplayColor);
                float pulse = 0.7f + 0.3f * Sin(a.time * 3);
                for (int i = 0; i < 8; i++)
                {
                    SKPoint d = Dir(i * 0.785f + a.time * 0.5f, 1);
                    Ln(c, White.WithAlpha((byte)(210 * pulse)), 1f, Add(sock, Mul(d, 6.5f)), Add(sock, Mul(d, 9.5f)));
                }
                ODisc(c, gc, Clay, sock, 4.5f, 0.8f);
                Disc(c, White, P(sock.X - 1.5f, sock.Y - 1.5f), 1.2f);
            }
            else
            {
                Ring(c, Clay, 1f, sock, 4.6f);
            }
        }

        // 落とし穴: 地面に開いた黒い穴と、縁の石
        internal static void Pit(SKCanvas c, Anim a)
        {
            OOval(c, Ink, Clay, R(-28, -7, 56, 12), 0.8f);
            Arc(c, Clay, 0.9f, R(-22, -5, 44, 8), 200, 140);
            float[] xs = { -27, -18, -6, 8, 19, 27 };
            for (int i = 0; i < xs.Length; i++) OOval(c, Red, Ink, R(xs[i] - 3, (i % 2 == 0 ? -8 : 3) - 1.5f, 6, 3.5f), 0.5f);
        }

        // カリュブディス: 黒い渦に、回る渦巻きのきざみ線と白い泡
        internal static void Charybdis(SKCanvas c, Anim a)
        {
            OOval(c, Ink, Clay, R(-38, -10, 76, 18), 0.8f);
            for (int arm = 0; arm < 3; arm++)
            {
                SKPoint[] pts = new SKPoint[16];
                for (int i = 0; i < pts.Length; i++)
                {
                    float r = 34 - i * 2.1f;
                    double th = arm * 2 * Math.PI / 3 + r * 0.18 + a.time * 3;
                    pts[i] = P(Cos(th) * r, -1 + Sin(th) * r * 0.24f);
                }
                Ln(c, Clay, 1.2f, pts);
            }
            Disc(c, Red, P(0, -1), 4);
            for (int i = 0; i < 8; i++)
            {
                double th = i * 0.785 - a.time * 2;
                Disc(c, White, P(Cos(th) * 36, -1 + Sin(th) * 8.5f), 1.3f);
            }
        }

        // 階段: 下りは黒い入口（アーチ）へ続く段、上りは黒い段を登った先に白い光
        internal static void Stair(SKCanvas c, Anim a, bool down)
        {
            if (down)
            {
                using (SKPath door = new SKPath())
                {
                    door.MoveTo(-28, 0); door.LineTo(-28, -70);
                    door.ArcTo(new SKRect(-28, -92, 28, -48), 180, 180, false);
                    door.LineTo(28, 0); door.Close();
                    c.DrawPath(door, VaseArt.Fill(Red));
                    c.DrawPath(door, VaseArt.Stroke(Ink, 1.6f));
                }
                // 石組みのきざみ
                for (int i = 0; i < 6; i++) Ln(c, Ink, 0.7f, P(-28, -10 - i * 11), P(-20, -10 - i * 11));
                for (int i = 0; i < 6; i++) Ln(c, Ink, 0.7f, P(20, -10 - i * 11), P(28, -10 - i * 11));
                using (SKPath hole = new SKPath())
                {
                    hole.MoveTo(-20, 0); hole.LineTo(-20, -64);
                    hole.ArcTo(new SKRect(-20, -80, 20, -48), 180, 180, false);
                    hole.LineTo(20, 0); hole.Close();
                    c.DrawPath(hole, VaseArt.Fill(Ink));
                }
                for (int i = 0; i < 6; i++)
                {
                    float y = -4 - i * 7, w = 19 - i * 2.2f;
                    Ln(c, Clay.WithAlpha((byte)(220 - i * 32)), 1.2f, P(-w, y), P(w, y));
                }
            }
            else
            {
                SKPoint[] steps = new SKPoint[16];
                int k = 0;
                steps[k++] = P(-30, 0);
                for (int i = 0; i < 7; i++) { steps[k++] = P(-30 + i * 8, -(i + 1) * 10); steps[k++] = P(-22 + i * 8, -(i + 1) * 10); }
                steps[k++] = P(30, 0);
                OPoly(c, Ink, Clay, 0.8f, steps);
                for (int i = 0; i < 7; i++) Ln(c, Clay, 1f, P(-29 + i * 8, -(i + 1) * 10 + 1.5f), P(-23 + i * 8, -(i + 1) * 10 + 1.5f));
                // 出口の光
                for (int i = 0; i < 7; i++)
                {
                    SKPoint d = Dir(2.2f + i * 0.3f, 1);
                    Ln(c, White.WithAlpha(190), 1f, Add(P(28, -82), Mul(d, 9)), Add(P(28, -82), Mul(d, 14)));
                }
                c.DrawRect(R(22, -92, 12, 22), VaseArt.Fill(White));
                c.DrawRect(R(22, -92, 12, 22), VaseArt.Stroke(Ink, 1.2f));
            }
        }

        // 岩の壁（Dwarf の壁掘り）: 黒と赤の石を交互に積み、地の色の目地。ひびは地の色、崩れると石が落ちて散らばる
        internal static void Wall(SKCanvas c, Anim a)
        {
            float crumble = a.fall;
            int k = 0;
            for (int row = 0; row < 8; row++)
            {
                float y = -(row + 1) * 12;
                float x0 = (row % 2 == 0) ? -24 : -32;
                for (float x = x0; x < 24; x += 16, k++)
                {
                    float bx = Math.Max(x, -24), bw = Math.Min(x + 16, 24) - bx;
                    if (bw <= 0) continue;
                    c.Save();
                    if (crumble > 0)
                    {
                        float ty = crumble * (-y - 6 - (k % 3) * 3);
                        float tx = ((k % 5) - 2) * 7 * crumble;
                        c.Translate(bx + bw / 2 + tx, y + 6 + ty);
                        c.RotateDegrees(((k % 7) - 3) * 15 * crumble);
                        c.Translate(-(bx + bw / 2), -(y + 6));
                    }
                    SKColor col = (k * 37) % 5 == 0 ? Red : Ink;
                    c.DrawRect(R(bx, y, bw, 12), VaseArt.Fill(col));
                    c.DrawRect(R(bx, y, bw, 12), VaseArt.Stroke(Clay, 1.1f));
                    c.Restore();
                }
            }
            if (a.strike > 0 && crumble < 0.3f)
            {
                int n = (int)Math.Ceiling(a.strike * 4);
                for (int i = 0; i < n; i++)
                {
                    float cy = -30 - i * 13;
                    Ln(c, White, 1.1f, P(24, cy), P(16, cy - 5), P(10, cy + 3), P(3, cy - 4));
                }
            }
        }
    }
}
