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
using SkiaSharp;
using static Maze.VaseMan;

#pragma warning disable CS0618     // SKPath の組み立て方（VaseArt.cs と同じ）

namespace Maze
{
    //
    // 壺絵（黒像式）の、人の形でない者たち。形と動きは EnemyDesigns の今の絵と同じにして、
    // 黒い影絵・きざみ線（地の色の細い線）・後から塗る赤と白で描く。
    // 各 Figure の PaintVase から呼ぶ。座標は足元中心が原点・右向き（今の絵と同じ）
    //
    static class VaseBeasts
    {
        static readonly SKColor Clay = VaseArt.Clay, Ink = VaseArt.Ink, Red = VaseArt.Red, White = VaseArt.White;

        static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
        static float Sin(double x) { return (float)Math.Sin(x); }
        static float Cos(double x) { return (float)Math.Cos(x); }

        // 点を滑らかに通る線（GDI+ の DrawCurve と同じ曲がり方）
        static SKPath CurvePath(SKPoint[] p)
        {
            SKPath path = new SKPath();
            path.MoveTo(p[0]);
            for (int i = 0; i < p.Length - 1; i++)
            {
                SKPoint p0 = p[Math.Max(i - 1, 0)], p1 = p[i], p2 = p[i + 1], p3 = p[Math.Min(i + 2, p.Length - 1)];
                path.CubicTo(P(p1.X + (p2.X - p0.X) / 6, p1.Y + (p2.Y - p0.Y) / 6), P(p2.X - (p3.X - p1.X) / 6, p2.Y - (p3.Y - p1.Y) / 6), p2);
            }
            return path;
        }
        static void Curve(SKCanvas c, SKColor col, float w, params SKPoint[] p)
        {
            using (SKPath path = CurvePath(p)) c.DrawPath(path, VaseArt.Stroke(col, w));
        }
        // 輪郭（きざみ線）つきの太い線
        static void OCurve(SKCanvas c, SKColor fill, float w, params SKPoint[] p)
        {
            using (SKPath path = CurvePath(p))
            {
                c.DrawPath(path, VaseArt.Stroke(Clay, w + 2.4f));
                c.DrawPath(path, VaseArt.Stroke(fill, w));
            }
        }
        static void OOval(SKCanvas c, SKColor fill, SKRect r, float ow = 1.2f)
        {
            c.DrawOval(r, VaseArt.Stroke(Clay, ow * 2));
            c.DrawOval(r, VaseArt.Fill(fill));
        }
        static void Arc(SKCanvas c, SKColor col, float w, SKRect r, float start, float sweep)
        {
            using (SKPath path = new SKPath())
            {
                path.AddArc(r, start, sweep);
                c.DrawPath(path, VaseArt.Stroke(col, w));
            }
        }
        static SKRect R(float x, float y, float w, float h) { return new SKRect(x, y, x + w, y + h); }
        static void OPath(SKCanvas c, SKColor fill, SKColor line, float ow, SKPath path)
        {
            c.DrawPath(path, VaseArt.Stroke(line, ow * 2));
            c.DrawPath(path, VaseArt.Fill(fill));
        }

        //
        // こうもり: 黒い翼に、指の骨のきざみ線。赤い目、白い牙
        //
        internal static void Bat(SKCanvas c, Anim a)
        {
            float alt = -78f + Sin(a.time * 4) * 4f - a.windup * 12f + a.strike * 52f;
            alt = Lerp(alt, -5f, a.fall);
            float flap = a.fall > 0 ? -0.3f * a.fall : Sin(a.time * 22);
            SKPoint b = P(0, alt);
            for (int s = -1; s <= 1; s += 2)
            {
                SKPoint[] pts = {
                    P(b.X + s * 4, b.Y - 2), P(b.X + s * 14, b.Y - 9 - 10 * flap), P(b.X + s * 27, b.Y - 5 - 13 * flap),
                    P(b.X + s * 32, b.Y + 4 - 9 * flap), P(b.X + s * 24, b.Y + 1 - 5 * flap), P(b.X + s * 18, b.Y + 6 - 3 * flap),
                    P(b.X + s * 11, b.Y + 2), P(b.X + s * 4, b.Y + 4),
                };
                OPoly(c, Ink, Clay, 0.8f, pts);
                SKPoint root = P(b.X + s * 5, b.Y);
                Ln(c, Clay, 0.8f, root, pts[2]);
                Ln(c, Clay, 0.8f, root, pts[3]);
                Ln(c, Clay, 0.8f, root, pts[5]);
            }
            OOval(c, Ink, R(b.X - 7, b.Y - 6, 14, 12), 0.9f);
            Poly(c, Ink, P(b.X - 4, b.Y - 4), P(b.X - 2, b.Y - 12), P(b.X + 1, b.Y - 5));
            Poly(c, Ink, P(b.X + 1, b.Y - 5), P(b.X + 4, b.Y - 12), P(b.X + 5, b.Y - 3));
            if (a.fall < 0.5f)
            {
                Disc(c, Red, P(b.X + 2, b.Y - 2), 1.6f);
                Disc(c, Red, P(b.X + 5.5f, b.Y - 2), 1.6f);
            }
            Ln(c, White, 1f, P(b.X + 3, b.Y + 3), P(b.X + 3.5f, b.Y + 6));
            Ln(c, White, 1f, P(b.X + 5.5f, b.Y + 3), P(b.X + 6f, b.Y + 6));
        }

        //
        // Acid Blob: 黒いかたまりに、波打つきざみ線と赤い斑点。白い泡が立ちのぼり、白い酸を吐く
        //
        internal static void Acid(SKCanvas c, Anim a)
        {
            float wob = Sin(a.time * 5);
            float w = 24f * (1 + 0.15f * a.windup - 0.05f * a.strike + 0.03f * wob) * (1 + 0.8f * a.fall);
            float h = 30f * (1 - 0.2f * a.windup + 0.15f * a.strike - 0.03f * wob) * (1 - 0.85f * a.fall);
            float lean = a.strike * 10f - a.recoil * 6f;
            using (SKPath path = new SKPath())
            {
                path.MoveTo(-w, 0);
                path.CubicTo(-w, -h * 0.7f, -w * 0.3f + lean, -h, lean, -h);
                path.CubicTo(w * 0.3f + lean, -h, w, -h * 0.7f, w, 0);
                path.Close();
                OPath(c, Ink, Clay, 1.2f, path);
                c.Save();
                c.ClipPath(path);
                for (int i = 0; i < 2; i++)
                {
                    float y = -h * (0.25f + i * 0.3f);
                    Bez(c, Clay, 0.9f, P(-w, y + 2), P(-w * 0.4f, y - 4 + wob), P(w * 0.3f, y + 4 - wob), P(w, y - 1));
                }
                for (int i = 0; i < 5; i++)
                    Disc(c, Red, P(-w * 0.6f + i * w * 0.3f + lean * 0.3f, -h * (0.15f + (i % 2) * 0.5f)), 1.6f);
                c.Restore();
            }
            for (int i = 0; i < 3; i++)
            {
                float ph = (a.time * 0.6f + i / 3f) % 1f;
                Ring(c, White.WithAlpha((byte)(230 * (1 - ph))), 1.1f, P(-8 + i * 8, -3 - ph * h * 1.1f - 4), 2.4f);
            }
            if (a.fall < 0.3f)
            {
                ODisc(c, White, Clay, P(lean + w * 0.15f, -h * 0.6f), 2.2f, 0.6f);
                ODisc(c, White, Clay, P(lean + w * 0.45f, -h * 0.6f), 2.2f, 0.6f);
                Disc(c, Ink, P(lean + w * 0.15f + 0.8f, -h * 0.6f), 1f);
                Disc(c, Ink, P(lean + w * 0.45f + 0.8f, -h * 0.6f), 1f);
            }
            if (a.strike > 0.35f && a.fall == 0)
                for (int i = 0; i < 3; i++)
                    ODisc(c, White, Ink, P(w + 6 + a.strike * 30 + i * 7, -h * 0.5f - i * 4 + a.strike * 8), 3f - i * 0.5f, 0.7f);
        }

        //
        // ゴルゴンの首: 壺絵のゴルゴネイオン（正面を向いた顔、大きな目、牙と突き出した赤い舌、蛇の髪）
        //
        internal static void GorgonHead(SKCanvas c, Anim a)
        {
            float bob = Sin(a.time * 2.2f) * 4f;
            SKPoint h = P(0, -50 + bob);
            float hr = 17f;
            // 蛇の髪
            for (int i = 0; i < 11; i++)
            {
                double baseAng = Math.PI * (0.85 + i * 0.13);
                SKPoint root = P(h.X + Cos(baseAng) * hr * 0.85f, h.Y + Sin(baseAng) * hr * 0.85f);
                SKPoint[] pts = new SKPoint[6];
                for (int k = 0; k < pts.Length; k++)
                {
                    float d = 3 + k * 4.0f;
                    float wv = Sin(a.time * 5 + i * 1.3f + k * 0.9f) * 3.5f;
                    pts[k] = P(root.X + Cos(baseAng) * d - Sin(baseAng) * wv, root.Y + Sin(baseAng) * d + Cos(baseAng) * wv);
                }
                OCurve(c, Ink, 2.8f, pts);
                SKPoint tip = pts[pts.Length - 1];
                ODisc(c, Ink, Clay, tip, 2.6f, 0.8f);
                Disc(c, Red, tip, 0.9f);
            }
            // 顔
            ODisc(c, Ink, Clay, h, hr, 1.4f);
            // まゆ・鼻のきざみ線
            Arc(c, Clay, 1f, R(h.X - 12, h.Y - 11, 10, 8), 200, 140);
            Arc(c, Clay, 1f, R(h.X + 2, h.Y - 11, 10, 8), 200, 140);
            Ln(c, Clay, 1f, P(h.X, h.Y - 4), P(h.X - 1.5f, h.Y + 3), P(h.X + 1.5f, h.Y + 3));
            // 大きな目（にらむと赤い輪が広がる）
            float glow = Math.Max(a.windup, a.strike);
            for (int k = -1; k <= 1; k += 2)
            {
                SKPoint eye = P(h.X + k * 6.5f, h.Y - 4);
                if (glow > 0.05f) Ring(c, Red, 1.5f, eye, 5f + glow * 3f);
                ODisc(c, White, Clay, eye, 3.6f, 0.6f);
                Disc(c, Ink, eye, 1.6f);
            }
            // 口: 赤い舌と白い牙
            Arc(c, Clay, 1.1f, R(h.X - 10, h.Y + 1, 20, 10), 15, 150);
            Poly(c, Red, P(h.X - 3.5f, h.Y + 9), P(h.X + 3.5f, h.Y + 9), P(h.X + 2.5f, h.Y + 17), P(h.X, h.Y + 19), P(h.X - 2.5f, h.Y + 17));
            Poly(c, White, P(h.X - 8, h.Y + 7), P(h.X - 6, h.Y + 7.5f), P(h.X - 6.5f, h.Y + 13));
            Poly(c, White, P(h.X + 8, h.Y + 7), P(h.X + 6, h.Y + 7.5f), P(h.X + 6.5f, h.Y + 13));
        }

        //
        // Ice Jelly: 後から塗る白で氷のかたまりを描き、黒い輪郭と氷の結晶のきざみ。倒れると白い破片に砕ける
        //
        internal static void Ice(SKCanvas c, Anim a)
        {
            float wob = Sin(a.time * 6);
            float w = 26f * (1 + 0.04f * wob + 0.1f * a.windup), h = 36f * (1 - 0.04f * wob - 0.1f * a.windup + 0.08f * a.strike);
            if (a.fall > 0)
            {
                for (int i = 0; i < 8; i++)
                {
                    float ang = i * 0.8f;
                    SKPoint c0 = P(Cos(ang) * 10, -h / 2 + Sin(ang) * 10);
                    SKPoint ct = P(c0.X + Cos(ang) * a.fall * 40, Lerp(c0.Y, -3, a.fall));
                    float s = 7f, rot = ang + a.fall * 4;
                    OPoly(c, White, Ink, 0.7f, Add(ct, Dir(rot, s)), Add(ct, Dir(rot + 2.2f, s * 0.7f)), Add(ct, Dir(rot + 4.1f, s * 0.9f)));
                }
                return;
            }
            using (SKPath path = new SKPath())
            {
                path.MoveTo(-w, 0);
                path.CubicTo(-w, -h * 1.1f, w, -h * 1.1f, w, 0);
                for (int i = 0; i < 4; i++)
                {
                    float x0 = w - i * w / 2, x1 = w - (i + 1) * w / 2;
                    path.CubicTo(x0 - w / 8, 5, x1 + w / 8, 5, x1, 0);
                }
                path.Close();
                OPath(c, White, Ink, 1.1f, path);
            }
            Crystal(c, P(-9, -16), 5);
            Crystal(c, P(3, -28), 4);
            Disc(c, Ink, P(9, -19), 2f);
            Disc(c, Ink, P(16, -19), 2f);
            Ln(c, Ink, 0.9f, P(8, -12), P(14, -11.5f), P(18, -13));
            if (a.strike > 0.1f)
                for (int i = 0; i < 6; i++)
                {
                    float d = a.strike * 45 * (i + 1) / 6f;
                    ODisc(c, White, Ink, P(w + d, -h * 0.5f + Sin(i * 2.1f) * 6), 2.2f, 0.6f);
                }
        }
        static void Crystal(SKCanvas c, SKPoint p, float s)
        {
            for (int i = 0; i < 3; i++) Ln(c, Ink, 0.9f, Add(p, Dir(i * 1.047f, s)), Add(p, Dir(i * 1.047f + 3.14f, s)));
        }

        //
        // 大蜘蛛: 黒い胴と8本の脚。腹に赤い印と節のきざみ線、赤い目。
        // 振りかぶりで体を起こし、前の2対の脚を高く上げて白い牙を見せる（蜘蛛の威嚇の姿）。
        // 攻撃で体ごと前へ跳んで噛みつく。倒れると脚を縮める
        //
        internal static void Spider(SKCanvas c, Anim a)
        {
            c.Save();
            c.Translate(0, 6f * a.fall);
            float bob = Sin(a.time * 5) * 1.5f * (1 - a.fall);
            float K = a.fall > 0 ? 0 : a.windup, L = a.fall > 0 ? 0 : a.strike;
            float raise = Math.Max(K, L * 0.8f);                  // 前の脚を上げる量
            // 胴: 腹の後ろを軸に起こし、跳ぶときは前へ・上へ
            const float px = -20, py = -12;
            float ang = -24 * K - 10 * L;
            float dx = 20 * L - 3 * K, dy = -16 * L * (1 - L) * 4 / 4 - 4 * L + bob;
            float rad = ang * (float)Math.PI / 180, cs = Cos(rad), sn = Sin(rad);
            Func<float, float, SKPoint> T = (x, y) =>
                P(px + (x - px) * cs - (y - py) * sn + dx, py + (x - px) * sn + (y - py) * cs + dy);
            float lift = Math.Min(0, dy + 2) * 0.8f;              // 跳んでいる間は足先も地面から離れる

            // 脚: 8本とも頭胸部から出て、ほぼ同じ長さ。ひざを胴より高く上げ、そこから折れて地面へ下りる。
            // 前の2対は前へ、後ろの2対は腹の上を越えて後ろへ折りたたむ。
            // 奥（向こう側）の4本は胴の後ろに、手前の4本は胴の前に、地の色の縁取りをつけて描く（黒像式で重なりを分けるきざみ線）。
            // 手前と奥で足先とひざの位置を少しずらし、左右の脚が重ならないようにする
            SKPoint[,] leg = new SKPoint[2 * 4, 3];
            float[] reachX = { 26, 17, -24, -38 };          // 付け根から足先までの横の距離（前→後ろ）
            float[] kneeX = { 10, 6, -10, -18 }, kneeH = { 17, 18, 19, 18 };
            for (int side = 0; side < 2; side++)
            {
                bool near = side == 1;
                float sc = near ? 1f : 0.86f;
                float shift = near ? 3f : -3f;                     // 手前は前へ、奥は後ろへずらす
                for (int j = 0; j < 4; j++)
                {
                    float k = Sin(a.time * 8 + j * 1.7f + side * 2.1f) * 2.5f * (1 - a.fall);
                    SKPoint root = T(near ? 11 - j * 2 : 10 - j * 2, near ? -20 : -23);
                    SKPoint knee = P(root.X + kneeX[j] * sc + shift * 0.5f, root.Y - kneeH[j] * sc - (near ? 0 : 3));
                    SKPoint foot = P(root.X + (reachX[j] + (near ? k : -k)) * sc + shift, lift - (near ? 0 : 2));
                    if (j < 2 && raise > 0)
                    {
                        // 威嚇: 前の2対を前の上へ高く上げる。噛みつき: 前の下へ伸ばして相手をつかむ
                        float up = raise * (j == 0 ? 1f : 0.75f);
                        SKPoint kT = L > K ? P(root.X + 15 * sc, root.Y - 13 * sc) : P(root.X + (8 - j * 2) * sc + shift, root.Y - (24 - j * 3) * sc);
                        SKPoint fT = L > K ? P(root.X + (27 - j * 4) * sc + shift, root.Y + 9) : P(root.X + (21 - j * 4) * sc + shift, root.Y - (12 - j * 3) * sc);
                        knee = Mid(knee, kT, up); foot = Mid(foot, fT, up);
                    }
                    // 倒れると脚を胴の下へ縮める
                    knee = Mid(knee, P(root.X + kneeX[j] * 0.6f, root.Y - 6), 0.6f * a.fall);
                    foot = Mid(foot, P(root.X + reachX[j] * 0.35f, root.Y + 10), 0.6f * a.fall);
                    leg[side * 4 + j, 0] = root; leg[side * 4 + j, 1] = knee; leg[side * 4 + j, 2] = foot;
                }
            }
            for (int j = 0; j < 4; j++) Ln(c, Ink, 2.0f, leg[j, 0], leg[j, 1], leg[j, 2]);    // 奥の脚

            c.Save();
            c.Translate(dx, dy);
            c.RotateDegrees(ang, px, py);
            SKRect belly = R(-26, -32, 28, 24);
            OOval(c, Ink, belly);
            for (int i = 1; i <= 2; i++)
                Arc(c, Clay, 0.9f, R(belly.Left + i * 6, belly.Top + 3, 20 - i * 3, 18), 100, 160);
            Poly(c, Red, P(belly.MidX - 3, belly.Top + 5), P(belly.MidX + 1, belly.MidY), P(belly.MidX - 3, belly.Bottom - 5), P(belly.MidX - 7, belly.MidY));
            c.Restore();
            // 手前の脚（腹の前を通る。地の色で縁取る）。付け根は頭胸部に隠れる
            for (int j = 3; j >= 0; j--)
            {
                Ln(c, Clay, 3.8f, leg[4 + j, 0], leg[4 + j, 1], leg[4 + j, 2]);
                Ln(c, Ink, 2.1f, leg[4 + j, 0], leg[4 + j, 1], leg[4 + j, 2]);
            }
            c.Save();
            c.Translate(dx, dy);
            c.RotateDegrees(ang, px, py);
            OOval(c, Ink, R(0, -28, 18, 16));
            Disc(c, Red, P(12, -23), 1.8f);
            Disc(c, Red, P(15, -21), 1.4f);
            // 牙: 根元が太く先のとがった、曲がった白い牙。ふだんは小さく、威嚇と噛みつきで大きく開く
            float open = Math.Max(K, L);
            Fang(c, P(12.5f, -14.5f), P(15.5f, -15), P(13 + open * 4, -6 + open * 2), P(17 + open * 3, -10), 1 + open * 0.5f);
            Fang(c, P(16, -15.5f), P(19, -16), P(18 + open * 6, -7 + open * 2), P(21 + open * 5, -11), 1 + open * 0.5f);
            c.Restore();
            c.Restore();
        }

        // とがった牙: 根元 b0〜b1 から、ふくらみ ctl を通って先 tip へ細くなる三日月形
        static void Fang(SKCanvas c, SKPoint b0, SKPoint b1, SKPoint tip, SKPoint ctl, float scale)
        {
            SKPoint m = Mid(b0, b1, 0.5f);
            b0 = Add(m, Mul(Sub(b0, m), scale)); b1 = Add(m, Mul(Sub(b1, m), scale));
            using (SKPath path = new SKPath())
            {
                path.MoveTo(b0);
                path.QuadTo(Mid(ctl, b0, 0.35f), tip);
                path.QuadTo(ctl, b1);
                path.Close();
                c.DrawPath(path, VaseArt.Stroke(Ink, 1.0f));
                c.DrawPath(path, VaseArt.Fill(White));
            }
        }

        //
        // Dragon: 黒い胴に、うろこのきざみ線と赤い腹。背中のとげは赤と黒を交互に。
        // 奥の翼は赤、手前の翼は黒に骨のきざみ線。白い牙、白い目
        //
        internal static void Dragon(SKCanvas c, Anim a)
        {
            const float S = 0.85f;
            c.Save();
            c.Scale(S, S);
            c.Translate(0, 14f * a.fall);
            float flap = Sin(a.time * 3) * 6 * (1 - a.fall);
            float breath = Sin(a.time * 2) * 1.5f;

            DragonWing(c, P(-12, -60 + breath), flap * 0.7f - 6, Red, Ink);
            OLimb(c, Ink, Clay, P(4, -34), P(8, -14), 7, 6, 1f); OLimb(c, Ink, Clay, P(8, -14), P(14, 0), 6, 5, 1f);
            OLimb(c, Ink, Clay, P(-44, -34), P(-50, -14), 7, 6, 1f); OLimb(c, Ink, Clay, P(-50, -14), P(-42, 0), 6, 5, 1f);
            OCurve(c, Ink, 9, P(-52, -46), P(-82, -40), P(-96, -14), P(-122, -20));
            OPoly(c, Red, Clay, 0.8f, P(-122, -26), P(-134, -18), P(-120, -14));
            // 背中のとげ
            for (int i = 0; i < 5; i++)
                OPoly(c, i % 2 == 0 ? Red : Ink, Clay, 0.7f, P(-40 + i * 12, -57 + breath), P(-35 + i * 12, -69 + breath), P(-30 + i * 12, -57 + breath));
            // 胴
            SKRect body = R(-58, -60 + breath, 84, 36);
            OOval(c, Ink, body, 1.3f);
            Arc(c, Red, 4.5f, R(-52, -58 + breath, 72, 32), 25, 115);
            c.Save();
            using (SKPath clip = new SKPath()) { clip.AddOval(body); c.ClipPath(clip); }
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 7; col++)
                {
                    float x = -48 + col * 10 + (row % 2) * 5, y = -54 + breath + row * 7;
                    Arc(c, Clay, 0.8f, R(x - 3, y - 3, 6, 6), 10, 160);
                }
            c.Restore();
            OLimb(c, Ink, Clay, P(12, -34), P(18, -14), 8, 7); OLimb(c, Ink, Clay, P(18, -14), P(24, 0), 7, 6);
            OLimb(c, Ink, Clay, P(-36, -34), P(-40, -14), 8, 7); OLimb(c, Ink, Clay, P(-40, -14), P(-32, 0), 7, 6);
            Ln(c, Clay, 0.9f, P(8, -40), P(16, -30));     // 肩のきざみ

            // 首と頭
            float hx = 48 - a.windup * 8 + a.strike * 20 - a.recoil * 8;
            float hy = -100 - a.windup * 10 + a.strike * 10 + breath;
            hx = Lerp(hx, 70, a.fall); hy = Lerp(hy, -10, a.fall);
            OCurve(c, Ink, 10, P(18, -52 + breath), P(36, -66), P(hx - 14, (hy - 66) / 2 - 20), P(hx, hy));
            float jaw = Math.Max(a.strike, a.windup * 0.5f) * 0.5f;
            SKPoint jb = P(hx - 2, hy + 3);
            OPoly(c, Ink, Clay, 0.9f, jb, Add(jb, Dir(1.57f + jaw, 30)), Add(jb, Dir(1.2f + jaw, 12)));
            if (jaw > 0.05f)
                for (int i = 0; i < 3; i++)
                {
                    SKPoint t0 = Add(jb, Dir(1.57f + jaw, 10 + i * 7));
                    Poly(c, White, t0, Add(t0, P(2.5f, 0)), Add(t0, Dir(3.14f + jaw, 3.5f)));
                }
            OPoly(c, Ink, Clay, 1f, P(hx - 6, hy - 8), P(hx + 14, hy - 7), P(hx + 30, hy - 2), P(hx + 30, hy + 2), P(hx + 12, hy + 1), P(hx - 4, hy + 4));
            Ln(c, Ink, 3, P(hx - 4, hy - 7), P(hx - 16, hy - 18));
            Ln(c, Ink, 3, P(hx + 2, hy - 8), P(hx - 8, hy - 20));
            Ln(c, Clay, 0.8f, P(hx + 12, hy - 1), P(hx + 27, hy));
            if (a.fall < 0.5f) { ODisc(c, White, Clay, P(hx + 8, hy - 3), 2.4f, 0.5f); Disc(c, Ink, P(hx + 8.8f, hy - 3), 1.1f); }
            else Ln(c, Clay, 1.2f, P(hx + 5, hy - 3), P(hx + 11, hy - 3));

            DragonWing(c, P(-6, -58 + breath), flap, Ink, Clay);
            c.Restore();
        }
        static void DragonWing(SKCanvas c, SKPoint s, float f, SKColor fill, SKColor rib)
        {
            SKPoint[] pts = {
                s, P(s.X + 4, s.Y - 52 + f), P(s.X - 14, s.Y - 74 + f), P(s.X - 34, s.Y - 64 + f),
                P(s.X - 54, s.Y - 42 + f * 0.5f), P(s.X - 44, s.Y - 22), P(s.X - 32, s.Y - 28),
                P(s.X - 24, s.Y - 10), P(s.X - 12, s.Y - 18),
            };
            OPoly(c, fill, Clay, 1f, pts);
            float w = fill == Ink ? 1.2f : 2f;
            Ln(c, rib, w, s, pts[1]); Ln(c, rib, w, pts[1], pts[2]); Ln(c, rib, w, pts[1], pts[3]); Ln(c, rib, w, pts[1], pts[4]);
        }

        //
        // 狼と獅子: 壺の動物の帯の描き方（肩と腰の弧のきざみ、あばら）。獅子は赤いたてがみと赤い腹の帯。
        // 狼は体ごと前へ飛びかかって噛みつく（後ろ足で蹴り、前足を前へ伸ばす）。
        // 獅子は後ろ足で立ち上がり、爪を出した前足を上げて襲いかかる（壺絵の「獲物に襲いかかる獅子」）。
        // 頭は首で胴とつなぎ、胴と同じ向きに傾けるので、どの瞬間でも離れない
        //
        // coat・line は体と線の色（金銀の番犬。なければ黒と地の色）
        internal static void Beast(SKCanvas c, Anim a, bool lion, SKColor? coat = null, SKColor? line = null)
        {
            SKColor Ink = coat ?? VaseArt.Ink, Clay = line ?? VaseArt.Clay;
            float S = lion ? 1.0f : 0.85f;
            c.Save();
            c.Scale(S, S);
            c.Translate(0, 10f * a.fall);
            float breath = Sin(a.time * 3) * 1.2f;
            float sway = Sin(a.time * 2.1f) * (1 - a.fall);         // しっぽ。立っている間、足は動かさない（その場で足踏みして見えるため）
            float L = a.fall > 0 ? 0 : a.strike, K = a.fall > 0 ? 0 : a.windup, rc = a.recoil;

            // 胴の傾き（後ろ足の付け根を軸に回し、前へずらす）。振りかぶりでは身を低くしてためる
            const float px = -24, py = -26;
            float ang, dx, dy;
            if (lion) { ang = -38 * L + 4 * K + 5 * rc; dx = 6 * L - 2 * K - 3 * rc; dy = 2 * K; }
            else { ang = -10 * L + 7 * K + 4 * rc; dx = 16 * L - 6 * K - 4 * rc; dy = -4 * L + 4 * K; }
            float rad = ang * (float)Math.PI / 180, cs = Cos(rad), sn = Sin(rad);
            Func<float, float, SKPoint> T = (x, y) =>
                P(px + (x - px) * cs - (y - py) * sn + dx, py + (x - px) * sn + (y - py) * cs + dy);

            // 足先: 地面の位置から、飛びかかる・立ち上がる位置へ
            SKPoint hindFar = P(-27 + (lion ? 5 * L : -5 * L), 0), hindNear = P(-18 - (lion ? 2 * L : 14 * L), 0);
            SKPoint hipFarF = T(16, -26), hipNearF = T(20, -26);
            SKPoint foreFar = Mid(P(14, 0), Add(hipFarF, lion ? P(14, -8) : P(20, 14)), L);
            SKPoint foreNear = Mid(P(22, 0), Add(hipNearF, lion ? P(22, -2) : P(24, 10)), L);

            // 奥の脚
            OLimb(c, Ink, Clay, hipFarF, foreFar, 6, 4.5f, 1f);
            OLimb(c, Ink, Clay, T(-24, -26), hindFar, 6, 4.5f, 1f);

            // 胴（傾けて描く）
            c.Save();
            c.Translate(dx, dy);
            c.RotateDegrees(ang, px, py);
            if (lion) { float tx = -56 + 4 * L + 4 * sway; OCurve(c, Ink, 3.5f, P(-34, -36), P(-50 + 1.5f * sway, -32 - 8 * L), P(tx, -14 - 22 * L)); ODisc(c, Red, Clay, P(tx, -12 - 22 * L), 4, 0.8f); }   // 立ち上がっても尾が地面にもぐらないよう持ち上げる
            else OCurve(c, Ink, 7, P(-34, -36), P(-52, -40 - 4 * L + 2 * sway), P(-60, -30 - 8 * L + 5 * sway));
            SKRect body = R(-38, -46 + breath, 70, 26);
            OOval(c, Ink, body, 1.2f);
            if (lion) Arc(c, Red, 3.5f, R(-32, -45 + breath, 58, 24), 30, 120);
            Arc(c, Clay, 1f, R(8, -44 + breath, 22, 24), 120, 140);       // 肩
            Arc(c, Clay, 1f, R(-38, -44 + breath, 22, 24), 290, 140);     // 腰
            for (int i = 0; i < 3; i++) Ln(c, Clay, 0.8f, P(-8 + i * 6, -40 + breath), P(-10 + i * 6, -28 + breath));
            c.Restore();

            // 手前の脚
            OLimb(c, Ink, Clay, T(-20, -26), hindNear, 7, 5);
            OLimb(c, Ink, Clay, hipNearF, foreNear, 7, 5);
            if (L < 0.2f) Ln(c, Clay, 0.8f, P(foreNear.X - 3, foreNear.Y - 2), P(foreNear.X + 3, foreNear.Y - 2));
            if (L > 0.3f)
            {
                // 前足の爪（獅子は大きく、狼は小さく）
                float cl = lion ? 4.5f : 3f;
                foreach (SKPoint paw in new[] { foreNear, foreFar })
                    for (int k = -1; k <= 1; k++)
                        Ln(c, White, 1.1f, Add(paw, P(2, k * 2)), Add(paw, P(2 + cl, k * 2 + cl * 0.5f)));
            }

            // 首と頭（胴と同じ向きに傾ける）
            c.Save();
            c.Translate(dx, dy);
            c.RotateDegrees(ang, px, py);
            float hx = 36 + 4 * L - 2 * K - 4 * rc, hy = -46 + breath + 3 * K;
            hx = Lerp(hx, 42, a.fall); hy = Lerp(hy, -24, a.fall);     // 倒れると頭を胴の高さまで下ろす（首を長く伸ばさない）
            OLimb(c, Ink, Clay, P(20, -40 + breath), P(hx - 3, hy + 2), 15, 12, 1.1f);
            Ln(c, Clay, 0.9f, P(24, -42 + breath), P(hx - 6, hy - 4));
            if (lion)
            {
                ODisc(c, Red, Clay, P(hx - 1, hy + 0), 15, 1.2f);
                for (int i = 0; i < 9; i++)
                {
                    SKPoint m0 = Add(P(hx - 1, hy), Dir(1.2f + i * 0.5f, 8)), m1 = Add(P(hx - 1, hy), Dir(1.2f + i * 0.5f + 0.25f, 14));
                    Ln(c, Ink, 1f, m0, m1);
                }
            }
            float jaw = Math.Max(L, K * 0.4f) * 0.8f;
            SKPoint jb = P(hx + 6, hy + 2);
            if (jaw > 0.1f) Poly(c, Red, jb, Add(jb, P(15, -1)), Add(jb, Dir(0.3f + jaw + 1.27f, 13)));   // 口の中
            OPoly(c, Ink, Clay, 0.9f, jb, Add(jb, Dir(0.3f + jaw + 1.27f, 14)), P(hx + 4, hy + 6));
            OOval(c, Ink, R(hx - 10, hy - 10, 20, 18), 1f);
            OPoly(c, Ink, Clay, 0.9f, P(hx + 6, hy - 6), P(hx + 22, hy - 2), P(hx + 8, hy + 2));
            if (jaw > 0.1f)
            {
                // 牙（上あごと下あご）
                Poly(c, White, P(hx + 15, hy + 0.5f), P(hx + 18, hy + 1), P(hx + 16, hy + 5));
                SKPoint lt = Add(jb, Dir(0.3f + jaw + 1.27f, 10));
                Poly(c, White, lt, Add(lt, P(2.5f, 0.3f)), Add(lt, Dir(3.14f + jaw, 4)));
            }
            if (!lion) OPoly(c, Ink, Clay, 0.9f, P(hx - 6, hy - 8), P(hx - 2, hy - 20), P(hx + 2, hy - 8));
            if (a.fall < 0.5f) { ODisc(c, White, Clay, P(hx + 4, hy - 3), 2.1f, 0.5f); Disc(c, Ink, P(hx + 4.7f, hy - 3), 1f); }
            else Ln(c, Clay, 1.2f, P(hx + 1, hy - 3), P(hx + 7, hy - 3));
            Ln(c, Clay, 0.8f, P(hx + 10, hy - 3), P(hx + 20, hy - 1));
            c.Restore();
            c.Restore();
        }

        //
        // 金銀の番犬: 狼と同じ形を金か銀で描き、その上だけに（SrcATop）磨いた金属の濃淡と、走る光を重ねる。
        // 最後に星形のきらめき。光の時刻と場所は棒人間と同じ（DogFig）
        //
        static readonly float[] metalAt = { 0f, 0.2f, 0.32f, 0.4f, 0.46f, 0.56f, 0.64f, 0.75f, 1f };
        internal static void MetalDog(SKCanvas c, Anim a, bool silver)
        {
            SKColor coat = silver ? new SKColor(0xB4, 0xBA, 0xC0) : new SKColor(0xD9, 0xA5, 0x2C);
            SKColor hi = silver ? SKColors.White : new SKColor(0xFF, 0xF6, 0xC0), lo = silver ? new SKColor(0x3C, 0x46, 0x54) : new SKColor(0x6A, 0x3A, 0x08);
            c.SaveLayer();
            Beast(c, a, false, coat, VaseArt.Ink);
            // 頭と背は明るく、背の下に細い照り、腹に暗い映り込み、その下に照り返し
            Sheen(c, P(0, -56), P(0, 0), metalAt, hi.WithAlpha(150), hi.WithAlpha(30), hi.WithAlpha(215), hi.WithAlpha(40),
                lo.WithAlpha(150), lo.WithAlpha(120), hi.WithAlpha(60), lo.WithAlpha(70), lo.WithAlpha(150));
            float x = DogFig.GlintX(a, silver);
            if (x > -110 && x < 110) Sheen(c, P(x - 13, -10), P(x + 13, 0), null, SKColors.White.WithAlpha(0), SKColors.White.WithAlpha(235), SKColors.White.WithAlpha(0));
            c.Restore();
            foreach (float[] s in DogFig.Twinkles(a, silver))
            {
                SKPoint[] p = new SKPoint[8];
                for (int i = 0; i < 8; i++) p[i] = Add(P(s[0], s[1]), Dir(i * (float)Math.PI / 4, i % 2 == 0 ? s[2] : s[2] * 0.16f));
                Poly(c, SKColors.White, p);
            }
        }
        // すでに描いた所だけに、from から to への色の移り変わりを重ねる
        static void Sheen(SKCanvas c, SKPoint from, SKPoint to, float[] at, params SKColor[] cols)
        {
            using (SKShader sh = SKShader.CreateLinearGradient(from, to, cols, at, SKShaderTileMode.Clamp))
            using (SKPaint p = new SKPaint { Shader = sh, BlendMode = SKBlendMode.SrcATop })
                c.DrawRect(R(-120, -120, 240, 160), p);
        }

        //
        // 太陽神の牛: 黒い牛に白い竪琴形の角、赤い首の垂れ皮、聖なる白い斑点
        //
        internal static void Cattle(SKCanvas c, Anim a)
        {
            c.Save();
            c.Translate(0, 10f * a.fall);
            float breath = Sin(a.time * 2) * 1f;
            float sway = Sin(a.time * 2.1f) * (1 - a.fall);         // しっぽ。足は動かさない
            OLimb(c, Ink, Clay, P(16, -26), P(13, 0), 6, 4.5f, 1f);
            OLimb(c, Ink, Clay, P(-22, -26), P(-25, 0), 6, 4.5f, 1f);
            OCurve(c, Ink, 2.6f, P(-36, -40), P(-44 + sway, -30), P(-42 + 4 * sway, -16));
            ODisc(c, Ink, Clay, P(-42 + 4 * sway, -14), 2.6f, 0.6f);
            SKRect body = R(-38, -50 + breath, 72, 30);
            OOval(c, Ink, body, 1.2f);
            Arc(c, Clay, 1f, R(10, -48 + breath, 22, 28), 120, 140);
            Arc(c, Clay, 1f, R(-38, -48 + breath, 22, 28), 290, 140);
            for (int i = 0; i < 6; i++) Disc(c, White, P(-24 + i * 9, -40 + breath + (i % 2) * 5), 1.3f);
            Ln(c, White, 1.4f, P(-30, -24 + breath), P(22, -24 + breath));
            OLimb(c, Ink, Clay, P(20, -26), P(21, 0), 7, 5);
            OLimb(c, Ink, Clay, P(-18, -26), P(-17, 0), 7, 5);

            float hx = Lerp(38 - a.recoil * 6, 44, a.fall), hy = Lerp(-44 + breath, -10, a.fall);
            OPoly(c, Red, Clay, 0.8f, P(hx - 10, hy + 4), P(hx - 2, hy + 6), P(hx - 8, hy + 18), P(hx - 16, hy + 12));   // 垂れ皮
            OOval(c, Ink, R(hx - 11, hy - 10, 22, 20), 1.1f);
            OOval(c, Ink, R(hx + 3, hy - 2, 12, 9), 0.9f);
            Disc(c, Clay, P(hx + 12, hy + 1.5f), 0.9f);
            Arc(c, White, 2.6f, R(hx - 14, hy - 20, 14, 14), 180, 120);
            Arc(c, White, 2.6f, R(hx - 2, hy - 20, 14, 14), 240, 120);
            if (a.fall < 0.5f) { ODisc(c, White, Clay, P(hx + 2, hy - 3), 2.1f, 0.5f); Disc(c, Ink, P(hx + 2.7f, hy - 3), 1f); }
            else Ln(c, Clay, 1.2f, P(hx - 1, hy - 3), P(hx + 5, hy - 3));
            c.Restore();
        }

        //
        // スキュラ: 上半身は女性（女性の肌は白く塗る）、腰から犬の首が6本、下は黒い触手。犬は赤い舌と白い牙。
        // 倒れると水の下へ沈む
        //
        static readonly SKPoint[] HeadBase = { P(48, -80), P(34, -112), P(-38, -104), P(-54, -74), P(58, -50), P(-60, -40) };

        internal static void Scylla(SKCanvas c, Anim a)
        {
            c.Save();
            if (a.fall > 0)
            {
                c.ClipRect(new SKRect(-220, -320, 260, 0));
                c.Translate(0, 150 * a.fall);
            }
            SKPoint waist = P(0, -52);
            for (int i = 0; i < 6; i++)
            {
                float ex = -40 + i * 16, sw = Sin(a.time * 2 + i) * 6;
                OCurve(c, Ink, 6, P(waist.X - 8 + i * 3, waist.Y + 4), P(ex * 0.5f + sw, -28), P(ex + sw, -8), P(ex + 6 - sw, -1));
            }
            for (int i = 0; i < 6; i++)
            {
                SKPoint tip = HeadBase[i];
                float sw = Sin(a.time * 2.5f + i * 1.3f) * 4;
                tip = P(tip.X + sw, tip.Y + Cos(a.time * 2 + i) * 3);
                if (i == 0) tip = P(tip.X + a.strike * 55 - a.windup * 10, tip.Y + a.strike * 25 - a.windup * 12);
                if (i == 4) tip = P(tip.X + a.strike * 85 - a.windup * 8, tip.Y + a.strike * 20 - a.windup * 10);
                SKPoint ctrl = P(tip.X * 0.4f, (waist.Y + tip.Y) / 2 - 18);
                OCurve(c, Ink, 4.5f, P(waist.X, waist.Y - 2), ctrl, tip);
                DogHead(c, tip, tip.X >= 0 ? 1 : -1, (i == 0 || i == 4) ? a.strike : 0.15f);
            }
            // 上半身
            SKPoint head = P(1, -108);
            for (int i = 0; i < 3; i++)
                Bez(c, Ink, 2.2f, P(head.X - 3, head.Y - 9), P(head.X - 16 - i * 3, head.Y - 2), P(head.X - 10 - i * 3, head.Y + 14), P(head.X - 18 - i * 4, head.Y + 28 + Sin(a.time * 2 + i) * 3));
            float breath = Sin(a.time * 2.5f) * 0.6f;
            using (SKPath torso = new SKPath())
            {
                torso.MoveTo(-6, -52); torso.LineTo(-5, -70);
                torso.CubicTo(-7, -80, -6, -90, -3, -95);
                torso.LineTo(3, -95);
                torso.CubicTo(5, -91, 12 + breath, -87, 11 + breath, -81);
                torso.CubicTo(10 + breath, -76, 5, -75, 4, -71);
                torso.CubicTo(2, -64, 3, -58, 6, -52);
                torso.Close();
                OPath(c, White, Ink, 0.8f, torso);
            }
            Poly(c, Red, P(-6, -86), P(8 + breath, -88), P(12 + breath, -82), P(9 + breath, -77), P(-5, -78));
            Ln(c, Ink, 0.8f, P(-6, -86), P(8 + breath, -88));
            Ln(c, Ink, 5.2f, P(0, -95), P(0, -100)); Ln(c, White, 3.5f, P(0, -95), P(0, -100));
            float arm = Sin(a.time * 3) * 0.3f;
            SKPoint sh = P(0, -90);
            SKPoint e1 = Add(sh, Dir(2.3f + arm, 16)), h1 = Add(e1, Dir(2.9f + arm, 13));
            SKPoint e2 = Add(sh, Dir(-2.1f - arm, 16)), h2 = Add(e2, Dir(-2.7f, 13));
            Ln(c, Ink, 5.2f, sh, e1, h1); Ln(c, White, 3.5f, sh, e1, h1);
            Ln(c, Ink, 5.2f, sh, e2, h2); Ln(c, White, 3.5f, sh, e2, h2);
            ODisc(c, White, Ink, head, 10, 0.9f);
            using (SKPath hair = new SKPath())
            {
                hair.AddArc(new SKRect(head.X - 10, head.Y - 10, head.X + 10, head.Y + 10), 160, 170);
                hair.Close();
                c.DrawPath(hair, VaseArt.Fill(Ink));
            }
            Ln(c, Red, 1.5f, P(head.X - 9, head.Y - 5), P(head.X + 5, head.Y - 9));
            Disc(c, Ink, P(head.X + 5, head.Y - 1), 1.3f);
            c.Restore();
        }
        static void DogHead(SKCanvas c, SKPoint p, int side, float open)
        {
            float jaw = 0.25f + open * 0.5f;
            if (open > 0.3f) Poly(c, Red, P(p.X + side * 2, p.Y + 1), P(p.X + side * 12, p.Y + 1 + jaw * 4), P(p.X + side * 3, p.Y + 3));
            OPoly(c, Ink, Clay, 0.7f, P(p.X - side * 2, p.Y + 2), P(p.X + side * 11, p.Y + 2 + jaw * 8), P(p.X + side * 1, p.Y + 6));
            OPoly(c, Ink, Clay, 0.7f, P(p.X - side * 4, p.Y - 5), P(p.X + side * 13, p.Y - 2 - jaw * 4), P(p.X + side * 2, p.Y + 3));
            OPoly(c, Ink, Clay, 0.7f, P(p.X - side * 4, p.Y - 5), P(p.X - side * 7, p.Y - 12), P(p.X - side * 1, p.Y - 6));
            if (open > 0.3f) Poly(c, White, P(p.X + side * 8, p.Y - 1 - jaw * 3), P(p.X + side * 10, p.Y - 1.5f - jaw * 3), P(p.X + side * 9, p.Y + 1.5f));
            Disc(c, White, P(p.X + side * 3, p.Y - 3), 1.3f);
        }
    }
}
