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
using System.Drawing.Imaging;
using SkiaSharp;

// SkiaSharp 4 では SKPath を直接組み立てる書き方が古い形式（SKPathBuilder へ移行予定）になった。動きは同じなので、移すまで警告を止める
#pragma warning disable CS0618

namespace Maze
{
    //
    // 戦闘ビューの壺絵（黒像式）。ギリシャの壺のように、素焼きの橙色の地に黒い影絵で人物を描く。
    // 細部は「きざみ線」（黒の中を細く削って地の色を見せる線）と、後から塗る赤・白で描く。
    // 女性の肌は白く塗る（実際の黒像式のきまり）。
    //
    // 描画は SkiaSharp（ブラウザ版でもそのまま使えるように）。今はまだ戦闘ビュー全体は GDI+ なので、
    // 人物は1体ずつ SkiaSharp で画像に描いてから GDI+ に貼る（TryRender）。
    // 人の形でない敵・物・演出は、描き直すまで今の絵のまま。
    //
    static class VaseArt
    {
        // 絵の中の英字（巻物のラベルなど）のフォント。ブラウザには Consolas がないので、ブラウザ版は起動時に自分のフォントを入れる
        static SKTypeface letterFace;
        internal static SKTypeface LetterFace
        {
            get { return letterFace ?? (letterFace = SKTypeface.FromFamilyName("Consolas", SKFontStyle.Bold)); }
            set { letterFace = value; }
        }

        public static bool Enabled = true;      // メニューの「表示」→「壺絵（黒像式）」で切り替える

        public static readonly SKColor Clay = new SKColor(0xC9, 0x6E, 0x3A);     // 素焼きの地
        public static readonly SKColor Ink = new SKColor(0x1E, 0x17, 0x12);      // 黒い釉
        public static readonly SKColor Red = new SKColor(0x8C, 0x2C, 0x1E);      // 後から塗る赤
        public static readonly SKColor White = new SKColor(0xEE, 0xE4, 0xCF);    // 後から塗る白
        public static readonly Color ClayG = Color.FromArgb(0xC9, 0x6E, 0x3A);
        public static readonly Color InkG = Color.FromArgb(0x1E, 0x17, 0x12);
        public static readonly Color RedG = Color.FromArgb(0x8C, 0x2C, 0x1E);
        public static readonly Color WhiteG = Color.FromArgb(0xEE, 0xE4, 0xCF);
        public static readonly Color OchreG = Color.FromArgb(0xD7, 0xAA, 0x32);  // 金貨・実（VaseItems と同じ）

        //
        // 人物1体を描いて GDI+ に貼る。描いたら true（描けない絵なら false を返し、今の絵で描く）
        //
        public static bool TryRender(Figure f, Graphics g, Anim a)
        {
            // 人型は VaseLook（見た目の指定）で描く。人の形でない者は、それぞれの Figure が PaintVase で描く
            Humanoid h = f as Humanoid;
            VaseLook look = h != null ? h.Vase : null;
            if (look == null && !f.HasVase) return false;

            float px;
            using (Matrix m = g.Transform)
            {
                float[] el = m.Elements;
                px = Math.Max((float)Math.Sqrt(el[0] * el[0] + el[1] * el[1]), (float)Math.Sqrt(el[2] * el[2] + el[3] * el[3]));
            }
            if (px < 0.02f) return true;

            SKRect box;
            if (look != null)
            {
                float H = h.height;
                if (look.ghost) h.LiftValue = 8 + (float)Math.Sin(a.time * 2.2f) * 5 + a.fall * 30;
                float lift = h.LiftValue;
                box = new SKRect(-115 * H, -190 * H - lift - 12, 135 * H, 30);
            }
            else box = f.VaseBox;
            int bw = Math.Max(1, Math.Min(1400, (int)Math.Ceiling(box.Width * px)));
            int bh = Math.Max(1, Math.Min(1400, (int)Math.Ceiling(box.Height * px)));

            SKBitmap skb = f.vaseCache as SKBitmap;
            if (skb == null || skb.Width != bw || skb.Height != bh)
            {
                if (skb != null) skb.Dispose();
                skb = new SKBitmap(new SKImageInfo(bw, bh, SKColorType.Bgra8888, SKAlphaType.Premul));
                f.vaseCache = skb;
            }

            using (SKCanvas c = new SKCanvas(skb))
            {
                c.Clear(SKColors.Transparent);
                c.Scale(px);
                c.Translate(-box.Left, -box.Top);
                if (look != null) Paint(c, h, look, a, box);
                else PaintFigure(c, f, a, box);
            }

            using (Bitmap bmp = new Bitmap(bw, bh, skb.RowBytes, PixelFormat.Format32bppPArgb, skb.GetPixels()))
            {
                InterpolationMode im = g.InterpolationMode;
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.DrawImage(bmp, new RectangleF(box.Left, box.Top, bw / px, bh / px));
                g.InterpolationMode = im;
            }
            return true;
        }

        // 人の形でない者を描く（倒れる動きはそれぞれの PaintVase が描く）。地の色に沈ませる・白く光らせるのは人型と同じ
        internal static void PaintFigure(SKCanvas c, Figure f, Anim a, SKRect bounds)
        {
            if (a.alpha <= 0.01f) return;
            using (SKPaint layer = new SKPaint { Color = new SKColor(255, 255, 255, (byte)(255 * Math.Min(1f, a.alpha))) })
            {
                c.SaveLayer(layer);
                c.Save();
                f.PaintVase(c, a);
                c.Restore();
                if (a.fall > 0 && f.VaseTintOnFall)
                    using (SKPaint p = new SKPaint { Color = Clay.WithAlpha((byte)(90 * Math.Min(1f, a.fall))), BlendMode = SKBlendMode.SrcATop })
                        c.DrawRect(bounds, p);
                if (a.flash > 0)
                    using (SKPaint p = new SKPaint { Color = White.WithAlpha((byte)(95 * Math.Min(1f, a.flash))), BlendMode = SKBlendMode.SrcATop })
                        c.DrawRect(bounds, p);
                c.Restore();
            }
        }

        // 人物を SkiaSharp で描く（足元中心が原点・右向き・Hero の身長 100）。テスト用の画像にもこれを使う
        internal static void Paint(SKCanvas c, Humanoid h, VaseLook look, Anim a, SKRect bounds)
        {
            float alpha = a.alpha;
            if (look.ghost) alpha *= 0.6f * (1 - a.fall);
            if (look.fall == VaseFall.Scatter) alpha *= 1 - 0.75f * a.fall;
            if (alpha <= 0.01f) return;

            using (SKPaint layer = new SKPaint { Color = new SKColor(255, 255, 255, (byte)(255 * Math.Min(1f, alpha))) })
            {
                c.SaveLayer(layer);
                if (look.rock) VaseMan.Rock(c);

                c.Save();
                if (a.fall > 0)
                {
                    switch (look.fall)
                    {
                        case VaseFall.Squash: c.Scale(1, 1 - 0.8f * a.fall); break;
                        case VaseFall.Fade: break;
                        default:
                            // 足元を軸に後ろへ倒れる（Figure.Render と同じ）
                            c.Translate(45f * h.height * a.fall, -3f * a.fall + (look.rock ? h.LiftValue * a.fall : 0));
                            c.RotateDegrees(-86f * a.fall);
                            break;
                    }
                }
                Rig r = h.RigFor(a);
                VaseMan.Draw(c, h, r, look, a);
                c.Restore();

                // 倒れた者は地の色に沈ませ、攻撃を受けた瞬間は白く光らせる（描いた所だけに重ねる）
                if (a.fall > 0)
                    using (SKPaint p = new SKPaint { Color = Clay.WithAlpha((byte)(90 * Math.Min(1f, a.fall))), BlendMode = SKBlendMode.SrcATop })
                        c.DrawRect(bounds, p);
                if (a.flash > 0)
                    using (SKPaint p = new SKPaint { Color = White.WithAlpha((byte)(95 * Math.Min(1f, a.flash))), BlendMode = SKBlendMode.SrcATop })
                        c.DrawRect(bounds, p);
                c.Restore();
            }
        }

        //
        // 背景: 壺の胴の帯。上に黒い帯（階名を書く）と舌の形の模様、各段の地面の線、一番下に雷文
        //
        public static Bitmap Background(int floor, int W, int H, float[] grounds, float scale)
        {
            using (SKBitmap skb = new SKBitmap(new SKImageInfo(W, H, SKColorType.Bgra8888, SKAlphaType.Premul)))
            {
                using (SKCanvas c = new SKCanvas(skb))
                {
                    c.Clear(Clay);
                    // 上の帯
                    c.DrawRect(0, 0, W, 21, Fill(Ink));
                    for (int i = 0; i * 20 < W; i++)
                    {
                        SKPaint p = Fill((i % 2 == 0) ? Ink : Red);
                        c.DrawRect(i * 20 + 2, 21, 16, 9, p);
                        c.DrawOval(new SKRect(i * 20 + 2, 23, i * 20 + 18, 38), p);
                    }
                    c.DrawLine(0, 43, W, 43, Stroke(Ink, 2.2f));
                    c.DrawLine(0, 47, W, 47, Stroke(Ink, 1.1f));

                    for (int i = 0; i < grounds.Length; i++)
                    {
                        float gy = grounds[i];
                        // 階ごとの模様（VaseScenery）。使えるのは、上の帯か、1つ上の段の名前と HP の札より下
                        float top = i == 0 ? 49 : grounds[i - 1] + 44 * Math.Max(0.6f, scale);
                        VaseScenery.Draw(c, floor, W, top, gy, scale);
                        if (floor != 6 && (floor < 80 || floor > 82))     // 6階と、海の場面（BattleView の SeaScene・StormScene・VoyageScene）の地面は動く波（VaseScenery.DrawWaves）
                            c.DrawLine(0, gy + 1.5f, W, gy + 1.5f, Stroke(Ink, 3f * Math.Max(0.6f, scale)));
                    }

                    // 一番下: 名前と HP の札の下に、余裕があれば雷文の帯
                    float last = grounds[grounds.Length - 1];
                    float space = H - last;
                    if (space >= 60)
                    {
                        float y0 = last + 38;
                        Meander(c, Ink, 4, W - 4, y0, 13);
                        c.DrawRect(0, y0 + 19, W, H - (y0 + 19), Fill(Ink));
                    }
                    else
                    {
                        c.DrawRect(0, H - 4, W, 4, Fill(Ink));
                    }
                }
                return ToGdi(skb);
            }
        }

        // 壺の丸み（左右の端が暗い）とつや。人物の上にも重ねる
        static Bitmap gloss;
        public static Bitmap Gloss(int W, int H)
        {
            if (gloss != null && gloss.Width == W && gloss.Height == H) return gloss;
            if (gloss != null) gloss.Dispose();
            using (SKBitmap skb = new SKBitmap(new SKImageInfo(W, H, SKColorType.Bgra8888, SKAlphaType.Premul)))
            {
                using (SKCanvas c = new SKCanvas(skb))
                using (SKShader sh = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(W, 0),
                    new[] { new SKColor(0, 0, 0, 95), new SKColor(0, 0, 0, 0), new SKColor(255, 240, 220, 26), new SKColor(0, 0, 0, 0), new SKColor(0, 0, 0, 105) },
                    new[] { 0f, 0.17f, 0.3f, 0.55f, 1f }, SKShaderTileMode.Clamp))
                using (SKPaint p = new SKPaint { Shader = sh })
                {
                    c.Clear(SKColors.Transparent);
                    c.DrawRect(0, 0, W, H, p);
                }
                gloss = ToGdi(skb);
            }
            return gloss;
        }

        internal static Bitmap ToGdi(SKBitmap skb)
        {
            Bitmap b = new Bitmap(skb.Width, skb.Height, PixelFormat.Format32bppPArgb);
            BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            byte[] buf = skb.Bytes;
            for (int y = 0; y < b.Height; y++)
                System.Runtime.InteropServices.Marshal.Copy(buf, y * skb.RowBytes, d.Scan0 + y * d.Stride, b.Width * 4);
            b.UnlockBits(d);
            return b;
        }

        static void Meander(SKCanvas c, SKColor col, float x0, float x1, float y0, float U)
        {
            SKPaint p = Stroke(col, 2f);
            p.StrokeCap = SKStrokeCap.Butt; p.StrokeJoin = SKStrokeJoin.Miter;
            for (float x = x0; x + U <= x1 + 0.1f; x += U)
            {
                using (SKPath path = new SKPath())
                {
                    path.MoveTo(x, y0 + U); path.LineTo(x, y0); path.LineTo(x + 0.8f * U, y0);
                    path.LineTo(x + 0.8f * U, y0 + 0.66f * U); path.LineTo(x + 0.34f * U, y0 + 0.66f * U); path.LineTo(x + 0.34f * U, y0 + 0.34f * U);
                    c.DrawPath(path, p);
                }
            }
            c.DrawLine(x0, y0 + U, x1, y0 + U, p);
            c.DrawLine(x0, y0 - 4, x1, y0 - 4, p);
            p.StrokeCap = SKStrokeCap.Round; p.StrokeJoin = SKStrokeJoin.Round;
        }

        //
        // 塗りと線（使い回す）
        //
        static readonly SKPaint fillP = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill };
        static readonly SKPaint strokeP = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round };
        internal static SKPaint Fill(SKColor c) { fillP.Color = c; return fillP; }
        internal static SKPaint Stroke(SKColor c, float w) { strokeP.Color = c; strokeP.StrokeWidth = w; strokeP.StrokeCap = SKStrokeCap.Round; strokeP.StrokeJoin = SKStrokeJoin.Round; return strokeP; }
    }

    enum VaseHead { Plain, Helmet, Hood, Cyclops, Giant, Pig, Woman, Jackal, Boar, Dwarf, Satyr, Skull, Elder, Letter, Traveller }
    enum VaseFall { Topple, Squash, Fade, Scatter }

    // 壺絵での見た目（EnemyDesigns の各絵が Humanoid.Vase で返す）
    class VaseLook
    {
        public VaseHead head = VaseHead.Plain;
        public bool beard;          // あごひげ
        public bool shield;         // 丸い盾（奥の腕に持つ）
        public bool robe;           // 長い衣（脚を描かない）
        public bool white;          // 肌を白く塗る（女性）
        public bool wings;          // 背中の翼（Siren・霊）
        public bool talons;         // 鳥の足（Siren）
        public bool rock;           // 岩の上にいる（Siren）
        public bool ghost;          // 霊（脚のかわりに揺らめく尾。半透明で宙に浮く）
        public bool tail;           // 馬のしっぽ（Satyr）
        public bool ribs;           // あばら骨（呪われた乗組員）
        public bool apron;          // 鍛冶屋の前掛け
        public bool elder;          // 白いひげと赤い葉の冠（Silenos）
        public bool hide;           // 毛皮の腰巻き（巨人）
        public bool herald;         // ヘルメースの外套・翼のあるサンダル・伝令の杖
        public bool crown;          // 金の冠（パイエーケス人の王と王妃）
        public bool lyre;           // 竪琴を抱える（歌い手デーモドコス）
        public bool discus;         // 円盤を持つ（若者エウリュアロス）
        public bool athena;         // 女神アテーナー（飾りの高い兜と、蛇のふちどりのアイギス）
        public bool veil;           // 頭からかぶる布（ペーネロペー・乳母エウリュクレイア）
        public bool wreath;         // 宴の葉の冠（求婚者。頭の2人は金）
        public bool mantle;         // 片方の肩から掛ける布（求婚者・テーレマコス。鎧を着たら描かない）
        public int trim;            // 飾りの色（0 なし・1 赤・2 白）
        public VaseFall fall = VaseFall.Topple;
    }

    //
    // 壺絵の人物
    //
    static class VaseMan
    {
        static readonly SKColor Clay = VaseArt.Clay, Ink = VaseArt.Ink, Red = VaseArt.Red, White = VaseArt.White;

        internal static SKPoint P(float x, float y) { return new SKPoint(x, y); }
        internal static SKPoint V(PointF p) { return new SKPoint(p.X, p.Y); }
        internal static SKPoint Add(SKPoint a, SKPoint b) { return new SKPoint(a.X + b.X, a.Y + b.Y); }
        internal static SKPoint Sub(SKPoint a, SKPoint b) { return new SKPoint(a.X - b.X, a.Y - b.Y); }
        internal static SKPoint Mul(SKPoint a, float k) { return new SKPoint(a.X * k, a.Y * k); }
        internal static SKPoint Dir(float ang, float len) { return new SKPoint((float)Math.Sin(ang) * len, (float)Math.Cos(ang) * len); }
        internal static SKPoint Norm(SKPoint v) { float l = (float)Math.Sqrt(v.X * v.X + v.Y * v.Y); return l < 1e-4f ? P(0, -1) : P(v.X / l, v.Y / l); }
        internal static SKPoint Mid(SKPoint a, SKPoint b, float t) { return P(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t); }

        internal static void Limb(SKCanvas c, SKColor col, SKPoint a, SKPoint b, float wa, float wb)
        {
            SKPoint d = Norm(Sub(b, a)), n = P(-d.Y, d.X);
            SKPaint p = VaseArt.Fill(col);
            using (SKPath path = new SKPath())
            {
                path.MoveTo(Add(a, Mul(n, wa / 2))); path.LineTo(Add(b, Mul(n, wb / 2)));
                path.LineTo(Add(b, Mul(n, -wb / 2))); path.LineTo(Add(a, Mul(n, -wa / 2))); path.Close();
                c.DrawPath(path, p);
            }
            c.DrawCircle(a, wa / 2, p);
            c.DrawCircle(b, wb / 2, p);
        }
        // 輪郭（きざみ線）つきの手足: 少し太く地の色で塗ってから、本体の色で塗る
        internal static void OLimb(SKCanvas c, SKColor fill, SKColor line, SKPoint a, SKPoint b, float wa, float wb, float ow = 1.3f)
        { Limb(c, line, a, b, wa + ow * 2, wb + ow * 2); Limb(c, fill, a, b, wa, wb); }

        internal static SKPath PolyPath(SKPoint[] pts)
        {
            SKPath path = new SKPath();
            path.MoveTo(pts[0]);
            for (int i = 1; i < pts.Length; i++) path.LineTo(pts[i]);
            path.Close();
            return path;
        }
        internal static void OPoly(SKCanvas c, SKColor fill, SKColor line, float ow, params SKPoint[] pts)
        {
            using (SKPath path = PolyPath(pts))
            {
                c.DrawPath(path, VaseArt.Stroke(line, ow * 2));
                c.DrawPath(path, VaseArt.Fill(fill));
            }
        }
        internal static void Poly(SKCanvas c, SKColor fill, params SKPoint[] pts) { using (SKPath path = PolyPath(pts)) c.DrawPath(path, VaseArt.Fill(fill)); }
        internal static void Disc(SKCanvas c, SKColor col, SKPoint p, float r) { c.DrawCircle(p, r, VaseArt.Fill(col)); }
        internal static void ODisc(SKCanvas c, SKColor fill, SKColor line, SKPoint p, float r, float ow = 1.3f) { Disc(c, line, p, r + ow); Disc(c, fill, p, r); }
        internal static void Ring(SKCanvas c, SKColor col, float w, SKPoint p, float r) { c.DrawCircle(p, r, VaseArt.Stroke(col, w)); }
        internal static void Ln(SKCanvas c, SKColor col, float w, params SKPoint[] pts)
        {
            if (pts.Length == 2) { c.DrawLine(pts[0], pts[1], VaseArt.Stroke(col, w)); return; }
            using (SKPath path = new SKPath())
            {
                path.MoveTo(pts[0]);
                for (int i = 1; i < pts.Length; i++) path.LineTo(pts[i]);
                c.DrawPath(path, VaseArt.Stroke(col, w));
            }
        }
        internal static void Bez(SKCanvas c, SKColor col, float w, SKPoint a, SKPoint c1, SKPoint c2, SKPoint b)
        {
            using (SKPath path = new SKPath())
            {
                path.MoveTo(a); path.CubicTo(c1, c2, b);
                c.DrawPath(path, VaseArt.Stroke(col, w));
            }
        }

        // Siren の岩
        internal static void Rock(SKCanvas c)
        {
            OPoly(c, Ink, Clay, 1.2f, P(-28, 2), P(-24, -10), P(-10, -16), P(8, -15), P(22, -11), P(28, 2));
            Ln(c, Clay, 1f, P(-12, -12), P(-6, -4), P(-9, 1));
            Ln(c, Clay, 1f, P(12, -10), P(17, -2));
        }

        internal static void Draw(SKCanvas c, Humanoid h, Rig r, VaseLook o, Anim a)
        {
            float H = h.height;
            bool pig = a.pig;
            Entity e = h.entity;
            bool robe = o.robe, legs = h.HasLegs && !robe && !o.ghost;
            SKColor skin = o.white ? White : Ink, skinLn = o.white ? Ink : Clay;
            SKColor cloth = Ink, clothLn = Clay;
            Armor armor = (e != null && !pig && !robe) ? e.armor : null;

            SKPoint hip = V(r.hip), sh0 = V(r.shoulder), head = V(r.head);
            SKPoint u = Norm(Sub(sh0, hip)), n = P(-u.Y, u.X);
            SKPoint waist = Add(hip, Mul(u, 9 * H));
            SKPoint sh = Add(sh0, Mul(u, 1.5f * H));

            // 翼（奥）
            if (o.wings)
            {
                float f = (float)Math.Sin(a.time * 3) * 3 * H;
                float k = o.ghost ? 0.7f : 1f;
                SKPoint s = sh0;
                SKPoint[] wing = { s, P(s.X - 20 * H * k, s.Y - 22 * H * k + f), P(s.X - 36 * H * k, s.Y - 10 * H * k + f),
                                   P(s.X - 32 * H * k, s.Y + 6 * H * k), P(s.X - 24 * H * k, s.Y + 15 * H * k), P(s.X - 12 * H * k, s.Y + 16 * H * k) };
                OPoly(c, Ink, Clay, 1.2f, wing);
                for (int i = 2; i < wing.Length; i++) Ln(c, Clay, 1f, Mid(s, wing[i], 0.25f), Mid(s, wing[i], 0.92f));
                Ln(c, Red, 1.6f * H, Mid(s, wing[1], 0.3f), Mid(s, wing[5], 0.3f));
            }
            // 透明のクローク: 肩から背中へ流れる外套（奥）
            if (armor is Cloak)
            {
                float f = (float)Math.Sin(a.time * 4) * 2 * H;
                OPoly(c, Ink, Clay, 1.2f, Add(sh0, P(-2 * H, -3 * H)), Add(sh0, P(6 * H, 0)), P(hip.X - 4 * H, hip.Y + 6 * H),
                      P(hip.X - 22 * H + f, hip.Y + (a.sit ? 7 : 14) * H), P(sh0.X - 18 * H + f, sh0.Y + 10 * H));
                for (int i = 0; i < 5; i++) Disc(c, White, Mid(P(hip.X - 4 * H, hip.Y + 6 * H), P(hip.X - 22 * H + f, hip.Y + 14 * H), (i + 0.5f) / 5f), 1.1f * H);
            }

            // ヘルメースの短い外套（奥）
            if (o.herald)
            {
                float f = (float)Math.Sin(a.time * 4) * 2 * H;
                SKPoint c0 = P(hip.X - 3 * H, hip.Y + 3 * H), c1 = P(sh0.X - 20 * H + f, sh0.Y + 30 * H);
                OPoly(c, Ink, Clay, 1.2f, Add(sh0, P(5 * H, -3 * H)), Add(sh0, P(-5 * H, -2 * H)), c1, c0);
                Ln(c, Red, 2f * H, Mid(c0, c1, 0.1f), Mid(c0, c1, 0.92f));
                Ln(c, Clay, 0.9f, Add(sh0, P(-3 * H, 4 * H)), Mid(c0, c1, 0.6f));
            }

            // 馬のしっぽ（奥）
            if (o.tail)
            {
                float f = (float)Math.Sin(a.time * 3) * 2.5f * H;
                SKPoint t0 = Add(Add(hip, Mul(u, 4 * H)), Mul(n, -5 * H));
                using (SKPath path = new SKPath())
                {
                    path.MoveTo(Add(t0, P(0, -2.5f * H)));
                    path.CubicTo(Add(t0, P(-12 * H, -13 * H)), Add(t0, P(-24 * H + f, -4 * H)), Add(t0, P(-20 * H + f, 26 * H)));
                    path.CubicTo(Add(t0, P(-15 * H + f, 12 * H)), Add(t0, P(-11 * H, 2 * H)), Add(t0, P(0, 3 * H)));
                    path.Close();
                    c.DrawPath(path, VaseArt.Stroke(Clay, 2.4f));
                    c.DrawPath(path, VaseArt.Fill(Ink));
                }
                Bez(c, Clay, 0.8f, Add(t0, P(-6 * H, -3 * H)), Add(t0, P(-15 * H, -5 * H)), Add(t0, P(-18 * H + f, 2 * H)), Add(t0, P(-18.5f * H + f, 17 * H)));
            }

            // 奥の脚
            if (legs)
            {
                OLimb(c, skin, skinLn, hip, V(r.lKnee), 9.5f * H, 6.5f * H);
                OLimb(c, skin, skinLn, V(r.lKnee), V(r.lFoot), 6.5f * H, 4f * H);
                Foot(c, o, V(r.lFoot), skin, skinLn, H);
            }
            // 霊の尾
            if (o.ghost)
            {
                float t = a.time * 4;
                using (SKPath path = new SKPath())
                {
                    path.MoveTo(P(hip.X - 8 * H, hip.Y - 6 * H));
                    path.CubicTo(P(hip.X - 10 * H, hip.Y + 10 * H), P(hip.X + (float)Math.Sin(t) * 6 * H, hip.Y + 24 * H), P(hip.X + (float)Math.Sin(t + 1) * 7 * H, hip.Y + 36 * H));
                    path.CubicTo(P(hip.X + 6 * H, hip.Y + 22 * H), P(hip.X + 10 * H, hip.Y + 10 * H), P(hip.X + 9 * H, hip.Y - 6 * H));
                    path.Close();
                    c.DrawPath(path, VaseArt.Stroke(Clay, 2.4f));
                    c.DrawPath(path, VaseArt.Fill(Ink));
                }
            }
            // 奥の腕
            OLimb(c, skin, skinLn, sh0, V(r.lElbow), 6.5f * H, 5f * H);
            OLimb(c, skin, skinLn, V(r.lElbow), V(r.lHand), 5f * H, 3.8f * H);

            // 丸い盾（背中に負う。胴の鎧が隠れないように）
            if (o.shield && !pig && !a.hideWeapon && !a.rags)
            {
                SKPoint cc = Add(Mid(sh0, hip, 0.35f), Add(Mul(n, -9 * H), Mul(u, 0)));
                float R = 15 * H;
                ODisc(c, Ink, Clay, cc, R, 1.5f);
                Ring(c, Clay, 1.1f, cc, R - 3 * H);
                Disc(c, Red, cc, 5f * H);
                for (int i = 0; i < 8; i++) Disc(c, White, Add(cc, Dir(i * (float)Math.PI / 4, 9.2f * H)), 1.2f * H);
            }

            // 胴
            if (robe)
            {
                float sway = (float)Math.Sin(a.time * 2) * 2 * H;
                SKPoint bF = P(hip.X + 19 * H + sway, -2), bB = P(hip.X - 17 * H + sway, -2);
                OPoly(c, cloth, clothLn, 1.3f, Add(sh, Mul(n, -10 * H)), Add(sh, Mul(n, 10 * H)), Add(waist, Mul(n, 7.5f * H)), bF, bB, Add(waist, Mul(n, -7.5f * H)));
                for (int i = -1; i <= 1; i++) Ln(c, clothLn, 1.0f, Add(waist, Mul(n, i * 4 * H)), P(hip.X + i * 9 * H + sway, -9 * H));
                Ln(c, clothLn, 1.1f, P(bB.X + 2, -8 * H), P(bF.X - 2, -8 * H));
                for (int i = 0; i < 7; i++)
                    Disc(c, (i % 2 == 0) ? Red : White, P(bB.X + (bF.X - bB.X) * (i + 0.5f) / 7f, -4.5f * H), 1.4f * H);
                Ln(c, Red, 1.8f * H, Add(waist, Mul(n, -7 * H)), Add(waist, Mul(n, 7 * H)));   // 帯
            }
            else
            {
                SKPoint[] torso = { Add(sh, Mul(n, -11 * H)), Add(sh, Mul(n, 11 * H)), Add(waist, Mul(n, 5.5f * H)), Add(hip, Mul(n, 7 * H)), Add(hip, Mul(n, -7 * H)), Add(waist, Mul(n, -5.5f * H)) };
                bool cuirass = armor != null && !(armor is Cloak);
                OPoly(c, cuirass ? cloth : skin, cuirass ? clothLn : skinLn, 1.3f, torso);
                SKColor inc = cuirass ? clothLn : skinLn;
                SKPoint chest = Add(sh0, Mul(u, -8 * H));
                if (o.ribs)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        SKPoint p = Mid(waist, sh0, 0.2f + i * 0.25f);
                        Ln(c, White, 1.6f * H, Add(p, Mul(n, -6 * H)), Add(p, Mul(n, 6 * H)));
                    }
                }
                else
                {
                    Ln(c, inc, 1.0f, Add(chest, Mul(n, -7 * H)), Add(Add(chest, Mul(u, -3 * H)), Mul(n, -1 * H)), Add(chest, Mul(n, 6 * H)));
                    Ln(c, inc, 0.9f, Add(waist, Mul(n, -5 * H)), Add(waist, Mul(n, 5 * H)));
                }
                if (cuirass) Cuirass(c, armor, torso, waist, sh0, u, n, H);

                if (h.HasLegs && !o.ghost)
                {
                    if (o.hide)
                    {
                        SKPoint hem = Add(hip, Mul(u, -11 * H));
                        OPoly(c, cloth, clothLn, 1.2f, Add(waist, Mul(n, 6 * H)), Add(waist, Mul(n, -6 * H)), Add(hem, Mul(n, -10 * H)), Add(hem, Mul(n, 2 * H)), Add(hem, Mul(n, 11 * H)));
                        for (int i = 0; i < 6; i++) Disc(c, Clay, Add(Mid(waist, hem, 0.3f + (i % 2) * 0.35f), Mul(n, (-6 + i * 2.4f) * H)), 1.0f * H);
                    }
                    else
                    {
                        // 短い衣
                        SKPoint hem = Add(hip, Mul(u, (a.sit ? -5 : -12) * H));
                        OPoly(c, cloth, clothLn, 1.2f, Add(waist, Mul(n, 6.5f * H)), Add(waist, Mul(n, -6.5f * H)), Add(hem, Mul(n, -10.5f * H)), Add(hem, Mul(n, 11.5f * H)));
                        for (int i = -1; i <= 1; i++) Ln(c, clothLn, 0.9f, Add(waist, Mul(n, i * 3.5f * H)), Add(hem, Mul(n, i * 7 * H)));
                        for (int i = 0; i < 5; i++) Disc(c, o.trim == 2 ? White : Red, Add(Add(hem, Mul(u, 2.3f * H)), Mul(n, (-8 + i * 4) * H)), 1.2f * H);
                    }
                }
                if (o.apron) OPoly(c, Red, Ink, 0.8f, Add(Add(waist, Mul(u, 10 * H)), Mul(n, 2 * H)), Add(Add(waist, Mul(u, 10 * H)), Mul(n, 8 * H)), Add(Add(hip, Mul(u, -14 * H)), Mul(n, 12 * H)), Add(Add(hip, Mul(u, -14 * H)), Mul(n, 1 * H)));
            }

            // 手前の脚
            if (legs)
            {
                OLimb(c, skin, skinLn, hip, V(r.rKnee), 9.5f * H, 6.5f * H);
                OLimb(c, skin, skinLn, V(r.rKnee), V(r.rFoot), 6.5f * H, 4f * H);
                Foot(c, o, V(r.rFoot), skin, skinLn, H);
            }
            else if (robe)
            {
                Disc(c, Ink, Add(V(r.rFoot), P(3 * H, -1)), 3f * H);
            }

            if (o.mantle && armor == null && !robe)
            {
                SKPoint hem = Add(hip, Mul(u, -13 * H));
                OPoly(c, o.trim == 1 ? Red : Ink, o.trim == 1 ? Ink : Clay, 1.0f, Add(sh, Mul(n, -11 * H)), Add(sh, Mul(n, -3 * H)), Add(waist, Mul(n, 7 * H)), Add(hem, Mul(n, 12 * H)), Add(hem, Mul(n, -11 * H)), Add(waist, Mul(n, -8 * H)));
                SKColor fold = o.trim == 1 ? Ink : Clay;
                for (int i = 0; i < 3; i++) Ln(c, fold, 0.9f, Add(sh, Mul(n, (-9 + i * 2.5f) * H)), Add(hem, Mul(n, (-6 + i * 7) * H)));
                for (int i = 0; i < 6; i++) Disc(c, White, Mid(Add(hem, Mul(n, -10 * H)), Add(hem, Mul(n, 11 * H)), (i + 0.5f) / 6f), 1.1f * H);
            }
            if (o.athena)      // アイギス: うろこの胸当てと、ふちの小さな蛇
            {
                SKPoint[] ag = { Add(sh, Mul(n, -11 * H)), Add(sh, Mul(n, 11 * H)), Add(waist, Mul(n, 10 * H)), Add(waist, Mul(n, -10 * H)) };
                OPoly(c, VaseItems.Ochre, Ink, 1.0f, ag);
                for (int row = 0; row < 3; row++) for (int i = -2; i <= 2; i++) Disc(c, Ink, Add(Add(waist, Mul(u, (4 + row * 6) * H)), Mul(n, (i * 4 + row % 2 * 2) * H)), 0.9f * H);
                for (int i = 0; i < 6; i++) { SKPoint q = Mid(ag[2], ag[3], i / 5f); Bez(c, Ink, 1.5f * H, q, Add(q, P(4 * H, 3 * H)), Add(q, P(-3 * H, 5 * H)), Add(q, P(1 * H, 8 * H + (float)Math.Sin(a.time * 3 + i) * H))); }
                ODisc(c, White, Ink, Mid(sh0, waist, 0.4f), 3.6f * H, 0.9f);       // ゴルゴンの首の飾り
            }
            Head(c, h, r, o, a, skin, skinLn, H);
            if (o.veil)
            {
                SKPoint q = V(r.head); float R = r.headR;
                OPoly(c, Ink, skinLn == Ink ? Clay : skinLn, 1.0f, P(q.X + R * 0.35f, q.Y - R * 1.05f), P(q.X - R * 0.4f, q.Y - R * 1.3f), P(q.X - R * 1.35f, q.Y - R * 0.4f), Add(sh, P(-12 * H, 4 * H)), P(hip.X - 15 * H, hip.Y + 4 * H),
                      Add(sh, P(-3 * H, 8 * H)), P(q.X - R * 0.35f, q.Y + R * 0.6f), P(q.X - R * 0.2f, q.Y - R * 0.5f));
                Ln(c, o.trim == 2 ? White : Red, 1.6f * H, P(q.X + R * 0.25f, q.Y - R * 0.95f), P(q.X - R * 0.25f, q.Y - R * 0.4f), P(q.X - R * 0.4f, q.Y + R * 0.6f), Add(sh, P(-4 * H, 7 * H)));
            }
            if (o.wreath && !pig)
                for (int i = 0; i < 6; i++) Disc(c, o.trim == 1 ? VaseItems.Ochre : Red, Add(V(r.head), Dir(1.9f + i * 0.42f, r.headR * 1.03f)), r.headR * 0.26f);
            if (a.rags && !pig)
            {
                PointF[] rg = Humanoid.RagShape(r, H, a.time);
                SKPoint[] pts = new SKPoint[rg.Length];
                for (int i = 0; i < pts.Length; i++) pts[i] = V(rg[i]);
                OPoly(c, Ink, Clay, 1.2f, pts);
                SKPoint q = Mid(hip, sh0, 0.4f);        // つぎあて
                for (int i = 0; i < 4; i++) { Ln(c, Clay, 0.9f, Add(q, P((-10 + i * 3) * H, -4 * H)), Add(q, P((-10 + i * 3) * H, -1 * H))); Ln(c, Clay, 0.9f, Add(q, P((-10 + i * 3) * H, 6 * H)), Add(q, P((-10 + i * 3) * H, 9 * H))); }
                Ln(c, Clay, 0.9f, Add(sh0, P(-6 * H, 6 * H)), P(hip.X - 11 * H, hip.Y + 5 * H));
            }
            if (!a.hideWeapon && !pig) Weapon(c, h, r, a, H);
            if (o.herald && !a.hideWeapon && !pig) SnakesOfStaff(c, Add(V(r.rHand), Dir(r.weaponAngle, 34 * H)), Dir(r.weaponAngle, 1), H);

            // 手前の腕
            OLimb(c, skin, skinLn, sh0, V(r.rElbow), 6.8f * H, 5.2f * H);
            OLimb(c, skin, skinLn, V(r.rElbow), V(r.rHand), 5.2f * H, 4f * H);
            if (o.crown)
            {
                SKPoint q = V(r.head); float R = r.headR;
                OPoly(c, VaseItems.Ochre, Ink, 0.9f, P(q.X - R * 0.95f, q.Y - R * 0.5f), P(q.X - R * 1.05f, q.Y - R * 1.5f), P(q.X - R * 0.45f, q.Y - R * 1.05f), P(q.X, q.Y - R * 1.75f),
                      P(q.X + R * 0.45f, q.Y - R * 1.05f), P(q.X + R * 1.0f, q.Y - R * 1.5f), P(q.X + R * 0.85f, q.Y - R * 0.6f));
            }
            if (o.lyre && !a.hideWeapon && !pig)
            {
                c.Save();
                c.Translate(r.rHand.X + 1, r.rHand.Y + 13);
                VaseItems.Lyre(c, a);
                c.Restore();
            }
            if (o.discus && !a.hideWeapon && !pig)
            {
                SKPoint q = Add(V(r.rHand), P(0, 5 * H));
                ODisc(c, Ink, Clay, q, 7.5f * H, 1.1f);
                Ring(c, Clay, 0.9f, q, 4.5f * H);
            }
            if (o.talons || h.WeaponFor(a) == WeaponKind.Claw)
                for (int i = -1; i <= 1; i++) Ln(c, White, 1.1f * H, V(r.rHand), Add(V(r.rHand), Dir(r.weaponAngle + i * 0.4f, 5.5f * H)));
        }

        // 伝令の杖の先: 8の字にからみ、上が開いた2匹の蛇（top は棒の先、d は棒の向き）
        static void SnakesOfStaff(SKCanvas c, SKPoint top, SKPoint d, float H)
        {
            SKPoint n = P(-d.Y, d.X);
            for (int pass = 0; pass < 2; pass++)     // 地の色の縁 → 黒
            {
                SKColor col = pass == 0 ? Clay : Ink;
                float w = (pass == 0 ? 4.4f : 2.2f) * H;
                Ring(c, col, w, Add(top, Mul(d, 4 * H)), 4.2f * H);
                foreach (int side in new[] { -1, 1 })
                    Bez(c, col, w, Add(top, Mul(d, 8 * H)), Add(Add(top, Mul(d, 10 * H)), Mul(n, side * 7 * H)), Add(Add(top, Mul(d, 17 * H)), Mul(n, side * 6 * H)), Add(Add(top, Mul(d, 17 * H)), Mul(n, side * 1.6f * H)));
            }
        }

        static void Foot(SKCanvas c, VaseLook o, SKPoint f, SKColor skin, SKColor skinLn, float H)
        {
            if (o.talons)
            {
                for (int i = -1; i <= 1; i++) Ln(c, Ink, 1.6f * H, f, Add(f, P((4 + i * 3) * H, 2 * H)));
                return;
            }
            OLimb(c, skin, skinLn, f, Add(f, P(6 * H, 0)), 4f * H, 3f * H);
            if (o.herald)      // かかとの翼
            {
                OPoly(c, White, Ink, 0.8f, Add(f, P(0, -2 * H)), Add(f, P(-14 * H, -13 * H)), Add(f, P(-12 * H, -5 * H)), Add(f, P(-4 * H, 0)));
                Ln(c, Ink, 0.8f, Add(f, P(-3 * H, -2 * H)), Add(f, P(-11 * H, -8 * H)));
                Ln(c, Red, 1.4f * H, Add(f, P(-2 * H, -4 * H)), Add(f, P(3 * H, -4 * H)));
            }
        }

        // 鎧: 革は赤い帯、金属はうろこのきざみ、氷の鎧は白い菱形、錆びた鎧は赤い点
        static void Cuirass(SKCanvas c, Armor ar, SKPoint[] torso, SKPoint waist, SKPoint sh0, SKPoint u, SKPoint n, float H)
        {
            using (SKPath clip = PolyPath(torso))
            {
                c.Save();
                c.ClipPath(clip, SKClipOperation.Intersect, true);
                if (ar.name == "Leather Armor")
                {
                    Ln(c, Red, 3f * H, Add(Add(waist, Mul(u, 3 * H)), Mul(n, -9 * H)), Add(Add(waist, Mul(u, 3 * H)), Mul(n, 9 * H)));
                    Ln(c, Clay, 0.9f, Add(Add(sh0, Mul(u, -4 * H)), Mul(n, -9 * H)), Add(Add(sh0, Mul(u, -4 * H)), Mul(n, 9 * H)));
                }
                else if (ar is CrystalMail)
                {
                    for (int i = -3; i <= 3; i++)
                    {
                        SKPoint a0 = Add(Add(waist, Mul(n, i * 6 * H)), Mul(u, -4 * H));
                        Ln(c, White, 0.9f, a0, Add(a0, Add(Mul(u, 36 * H), Mul(n, 14 * H))));
                        Ln(c, White, 0.9f, a0, Add(a0, Add(Mul(u, 36 * H), Mul(n, -14 * H))));
                    }
                }
                else
                {
                    for (int row = 0; row < 5; row++)
                        for (int col = -3; col <= 3; col++)
                        {
                            SKPoint p = Add(Add(waist, Mul(u, (2 + row * 5.5f) * H)), Mul(n, (col * 4 + (row % 2) * 2) * H));
                            using (SKPath arc = new SKPath())
                            {
                                arc.AddArc(new SKRect(p.X - 2.2f * H, p.Y - 2.2f * H, p.X + 2.2f * H, p.Y + 2.2f * H), 10, 160);
                                c.DrawPath(arc, VaseArt.Stroke(Clay, 0.8f));
                            }
                        }
                }
                if (ar.isRust)
                    for (int i = 0; i < 9; i++)
                        Disc(c, Red, Add(Add(waist, Mul(u, (3 + (i * 7) % 22) * H)), Mul(n, ((i * 5) % 15 - 7) * H)), 1.3f * H);
                c.Restore();
            }
            // 肩当て
            ODisc(c, Ink, Clay, Add(sh0, Mul(n, 3 * H)), 4.2f * H, 1.0f);
        }

        static void Head(SKCanvas c, Humanoid hf, Rig r, VaseLook o, Anim a, SKColor skin, SKColor skinLn, float H)
        {
            SKPoint h = V(r.head); float R = r.headR;
            VaseHead kind = a.pig ? VaseHead.Pig : a.rags && o.head == VaseHead.Helmet ? VaseHead.Plain : o.head;     // 変装中は兜をぬいでいる
            bool squint = a.recoil > 0.3f || a.fall > 0;
            switch (kind)
            {
                case VaseHead.Helmet:
                    {
                        // コリント式の兜と、馬の毛の飾り
                        using (SKPath path = new SKPath())
                        {
                            path.MoveTo(h.X + R * 0.3f, h.Y - R);
                            path.CubicTo(h.X - R * 0.2f, h.Y - R * 2.4f, h.X - R * 1.6f, h.Y - R * 2.2f, h.X - R * 2.0f, h.Y - R * 0.8f + (float)Math.Sin(a.time * 6) * 1.2f);
                            path.LineTo(h.X - R * 2.3f, h.Y + R * 0.9f + (float)Math.Sin(a.time * 6 + 1) * 1.5f);
                            c.DrawPath(path, VaseArt.Stroke(Clay, 8f * H));
                            c.DrawPath(path, VaseArt.Stroke(Ink, 5.6f * H));
                        }
                        ODisc(c, Ink, Clay, h, R);
                        Ln(c, Red, 1.5f * H, P(h.X + R * 0.2f, h.Y - R * 1.45f), P(h.X - R * 1.3f, h.Y - R * 1.6f));
                        Ln(c, Clay, 1.1f, P(h.X + R * 0.95f, h.Y - R * 0.15f), P(h.X + R * 0.15f, h.Y - R * 0.15f), P(h.X - R * 0.2f, h.Y + R * 0.9f));
                        Disc(c, Clay, P(h.X + R * 0.55f, h.Y - R * 0.3f), 1.4f * H);
                        break;
                    }
                case VaseHead.Hood:
                    {
                        // とがった鼻の横顔
                        OPoly(c, skin, skinLn, 1f, P(h.X + R * 0.75f, h.Y - R * 0.25f), P(h.X + R * 1.38f, h.Y + R * 0.42f), P(h.X + R * 0.75f, h.Y + R * 0.55f));
                        ODisc(c, skin, skinLn, h, R);
                        Poly(c, skin, P(h.X + R * 0.6f, h.Y - R * 0.3f), P(h.X + R * 1.3f, h.Y + R * 0.4f), P(h.X + R * 0.6f, h.Y + R * 0.6f));   // 頭と鼻のつなぎ目の線を消す
                        FurCap(c, h, R, o.trim, H);
                        ManEye(c, h, R, skinLn, squint);
                        break;
                    }
                case VaseHead.Cyclops:
                case VaseHead.Giant:
                    {
                        for (int i = 0; i < 6; i++) Ln(c, Ink, 3f * H, h, Add(h, Dir(2.6f + i * 0.32f, R * 1.5f)));
                        ODisc(c, skin, skinLn, h, R);
                        OPoly(c, skin, skinLn, 1.1f, P(h.X - R * 0.4f, h.Y + R * 0.5f), P(h.X + R * 1.0f, h.Y + R * 0.4f), P(h.X + R * 0.3f, h.Y + R * 1.9f), P(h.X - R * 0.5f, h.Y + R * 1.3f));
                        if (kind == VaseHead.Cyclops)
                        {
                            SKPoint eye = P(h.X + R * 0.4f, h.Y - R * 0.3f);
                            if (squint) Ln(c, Clay, 1.6f, P(eye.X - R * 0.35f, eye.Y), P(eye.X + R * 0.35f, eye.Y));
                            else { ODisc(c, White, Clay, eye, R * 0.34f, 0.9f); Disc(c, Ink, P(eye.X + R * 0.1f, eye.Y), R * 0.15f); }
                        }
                        else
                        {
                            foreach (float ex in new[] { 0.05f, 0.55f })
                            {
                                SKPoint eye = P(h.X + R * ex, h.Y - R * 0.25f);
                                if (squint) Ln(c, Clay, 1.4f, P(eye.X - R * 0.16f, eye.Y), P(eye.X + R * 0.16f, eye.Y));
                                else Disc(c, Red, eye, R * 0.14f);
                            }
                            Poly(c, White, P(h.X + R * 0.2f, h.Y + R * 0.55f), P(h.X + R * 0.3f, h.Y + R * 0.15f), P(h.X + R * 0.4f, h.Y + R * 0.55f));
                            Poly(c, White, P(h.X + R * 0.62f, h.Y + R * 0.5f), P(h.X + R * 0.72f, h.Y + R * 0.1f), P(h.X + R * 0.82f, h.Y + R * 0.5f));
                        }
                        break;
                    }
                case VaseHead.Pig:
                    {
                        // 横に長い丸い頭、太く突き出した鼻と、その先の平たい赤い鼻の面（鼻の穴2つ）、
                        // ぴんと立った三角の耳、小さな目。猫や山犬に見えないよう、鼻の面をいちばん目立たせる
                        SKRect skull = new SKRect(h.X - R * 1.15f, h.Y - R * 1.0f, h.X + R * 0.95f, h.Y + R * 1.1f);
                        c.DrawOval(skull, VaseArt.Stroke(skinLn, 2.2f));
                        c.DrawOval(skull, VaseArt.Fill(skin));
                        // 立った耳（内側に赤い線）
                        OPoly(c, skin, skinLn, 1.1f, P(h.X - R * 0.6f, h.Y - R * 0.7f), P(h.X + R * 0.25f, h.Y - R * 1.7f), P(h.X + R * 0.3f, h.Y - R * 0.75f));
                        Ln(c, Red, 1.2f * H, P(h.X - R * 0.2f, h.Y - R * 0.85f), P(h.X + R * 0.15f, h.Y - R * 1.35f));
                        // 鼻づら（根元を太く）
                        OPoly(c, skin, skinLn, 1.1f, P(h.X + R * 0.45f, h.Y - R * 0.35f), P(h.X + R * 1.6f, h.Y - R * 0.1f),
                              P(h.X + R * 1.6f, h.Y + R * 0.85f), P(h.X + R * 0.45f, h.Y + R * 1.0f));
                        Disc(c, skin, P(h.X + R * 0.4f, h.Y + R * 0.3f), R * 0.62f);   // 頭と鼻づらのつなぎ目の線を消す
                        // 鼻の面
                        SKRect disc = new SKRect(h.X + R * 1.38f, h.Y - R * 0.18f, h.X + R * 1.85f, h.Y + R * 0.92f);
                        c.DrawOval(disc, VaseArt.Fill(Red));
                        c.DrawOval(disc, VaseArt.Stroke(skinLn, 1.0f));
                        Disc(c, Ink, P(h.X + R * 1.66f, h.Y + R * 0.18f), R * 0.11f);
                        Disc(c, Ink, P(h.X + R * 1.66f, h.Y + R * 0.58f), R * 0.11f);
                        // 小さな目と、口・ほおの線
                        if (squint) Ln(c, skinLn, 1.0f, P(h.X + R * 0.2f, h.Y - R * 0.3f), P(h.X + R * 0.6f, h.Y - R * 0.3f));
                        else Disc(c, skinLn, P(h.X + R * 0.4f, h.Y - R * 0.3f), R * 0.13f);
                        Ln(c, skinLn, 0.9f, P(h.X + R * 0.7f, h.Y + R * 0.95f), P(h.X + R * 1.35f, h.Y + R * 0.8f));
                        Bez(c, skinLn, 0.9f, P(h.X - R * 0.2f, h.Y + R * 0.1f), P(h.X - R * 0.35f, h.Y + R * 0.6f), P(h.X - R * 0.1f, h.Y + R * 0.95f), P(h.X + R * 0.3f, h.Y + R * 1.0f));
                        break;
                    }
                case VaseHead.Woman:
                    ODisc(c, Ink, Clay, P(h.X - R * 0.85f, h.Y - R * 0.15f), R * 0.65f);   // まとめ髪
                    if (o.wings)   // Siren の長い髪
                        for (int i = 0; i < 3; i++)
                            Bez(c, Ink, 2.2f * H, P(h.X - 2, h.Y - R), P(h.X - 14 - i * 3, h.Y - 4), P(h.X - 8 - i * 4, h.Y + 12 + (float)Math.Sin(a.time * 2 + i) * 3), P(h.X - 16 - i * 4, h.Y + 24));
                    ODisc(c, skin, skinLn, h, R);
                    using (SKPath hair = new SKPath())
                    {
                        hair.AddArc(new SKRect(h.X - R, h.Y - R, h.X + R, h.Y + R), 160, 170);
                        hair.Close();
                        c.DrawPath(hair, VaseArt.Fill(Ink));
                    }
                    Ln(c, Red, 1.5f * H, P(h.X - R * 0.95f, h.Y - R * 0.5f), P(h.X + R * 0.5f, h.Y - R * 0.9f));
                    if (o.athena)      // 額に上げた兜と、高い飾り
                    {
                        using (SKPath cap = new SKPath())
                        {
                            cap.AddArc(new SKRect(h.X - R * 1.15f, h.Y - R * 1.25f, h.X + R * 1.1f, h.Y + R * 0.9f), 175, 165);
                            cap.Close();
                            c.DrawPath(cap, VaseArt.Stroke(Clay, 2f));
                            c.DrawPath(cap, VaseArt.Fill(Ink));
                        }
                        Bez(c, Clay, 7.5f * H, P(h.X + R * 0.7f, h.Y - R * 1.8f), P(h.X - R * 0.2f, h.Y - R * 2.7f), P(h.X - R * 1.8f, h.Y - R * 1.9f), P(h.X - R * 2.0f, h.Y + R * 0.4f));
                        Bez(c, Red, 5.2f * H, P(h.X + R * 0.7f, h.Y - R * 1.8f), P(h.X - R * 0.2f, h.Y - R * 2.7f), P(h.X - R * 1.8f, h.Y - R * 1.9f), P(h.X - R * 2.0f, h.Y + R * 0.4f));
                    }
                    if (squint) Ln(c, Ink, 1.1f, P(h.X + R * 0.3f, h.Y - R * 0.05f), P(h.X + R * 0.75f, h.Y - R * 0.05f));
                    else Ln(c, Ink, 1.2f, P(h.X + R * 0.3f, h.Y - R * 0.1f), P(h.X + R * 0.75f, h.Y - R * 0.15f));
                    break;
                case VaseHead.Jackal:
                    {
                        OPoly(c, Ink, Clay, 1.1f, P(h.X - R * 0.2f, h.Y - R * 0.6f), P(h.X - R * 0.7f, h.Y - R * 2.0f), P(h.X - R * 0.9f, h.Y - R * 0.3f));
                        ODisc(c, Ink, Clay, h, R);
                        OPoly(c, Ink, Clay, 1.1f, P(h.X + R * 0.5f, h.Y - R * 0.55f), P(h.X + R * 2.1f, h.Y + R * 0.2f), P(h.X + R * 2.0f, h.Y + R * 0.45f), P(h.X + R * 0.5f, h.Y + R * 0.75f));
                        Disc(c, Ink, P(h.X + R * 0.5f, h.Y), R * 0.75f);
                        Disc(c, Red, P(h.X + R * 0.4f, h.Y - R * 0.25f), R * 0.17f);
                        break;
                    }
                case VaseHead.Boar:
                    {
                        using (SKPath p = new SKPath())
                        {
                            p.AddRoundRect(new SKRoundRect(new SKRect(h.X - R, h.Y - R * 0.95f, h.X + R * 1.15f, h.Y + R * 0.95f), R * 0.35f));
                            c.DrawPath(p, VaseArt.Stroke(Clay, 2.6f));
                            c.DrawPath(p, VaseArt.Fill(Ink));
                        }
                        Ln(c, Clay, 1.1f, P(h.X + R * 0.05f, h.Y - R * 0.45f), P(h.X + R * 1.05f, h.Y - R * 0.3f));
                        Disc(c, Red, P(h.X + R * 0.6f, h.Y - R * 0.05f), R * 0.16f);
                        Ln(c, White, 1.7f * H, P(h.X + R * 0.5f, h.Y + R * 0.85f), P(h.X + R * 0.6f, h.Y + R * 0.3f));
                        Ln(c, White, 1.7f * H, P(h.X + R * 0.95f, h.Y + R * 0.85f), P(h.X + R * 1.05f, h.Y + R * 0.35f));
                        break;
                    }
                case VaseHead.Dwarf:
                    {
                        ODisc(c, Ink, Clay, h, R);
                        // 長いひげ（帽子との間に目が入るだけ空ける）
                        OPoly(c, Ink, Clay, 1.0f, P(h.X - R * 0.3f, h.Y + R * 0.5f), P(h.X + R * 1.0f, h.Y + R * 0.5f), P(h.X + R * 0.3f, h.Y + R * 2.5f));
                        for (int i = 0; i < 3; i++) Ln(c, Clay, 0.8f, P(h.X + R * (0.0f + i * 0.35f), h.Y + R * 0.8f), P(h.X + R * (0.2f + i * 0.08f), h.Y + R * 2.0f));
                        // とんがり帽子
                        OPoly(c, Ink, Clay, 1.1f, P(h.X - R * 1.1f, h.Y - R * 0.45f), P(h.X - R * 0.3f, h.Y - R * 2.4f), P(h.X + R * 1.1f, h.Y - R * 0.5f));
                        Ln(c, Red, 1.5f * H, P(h.X - R * 1.0f, h.Y - R * 0.6f), P(h.X + R * 1.0f, h.Y - R * 0.65f));
                        ManEye(c, h, R, Clay, squint);
                        break;
                    }
                case VaseHead.Satyr:
                    {
                        // 立った馬の耳・うしろへ流れる髪・上を向いた低い鼻・長いひげ。Silenos はひげが白く、赤い葉の冠をかぶる
                        OPoly(c, Ink, Clay, 1.0f, P(h.X - R * 0.2f, h.Y - R * 0.8f), P(h.X - R * 1.3f, h.Y - R * 0.5f), P(h.X - R * 1.7f, h.Y + R * 0.6f), P(h.X - R * 1.45f, h.Y + R * 1.5f), P(h.X - R * 0.5f, h.Y + R * 0.9f));
                        for (int i = 0; i < 2; i++) Bez(c, Clay, 0.7f, P(h.X - R * (0.7f + i * 0.35f), h.Y - R * 0.2f), P(h.X - R * (1.0f + i * 0.35f), h.Y + R * 0.3f), P(h.X - R * (0.75f + i * 0.35f), h.Y + R * 0.7f), P(h.X - R * (0.95f + i * 0.3f), h.Y + R * 1.1f));
                        ODisc(c, skin, skinLn, h, R);
                        OPoly(c, skin, skinLn, 1.0f, P(h.X + R * 0.85f, h.Y - R * 0.25f), P(h.X + R * 1.4f, h.Y - R * 0.05f), P(h.X + R * 1.25f, h.Y + R * 0.3f), P(h.X + R * 0.85f, h.Y + R * 0.3f));
                        Disc(c, skin, P(h.X + R * 0.6f, h.Y), R * 0.42f);   // 頭と鼻のつなぎ目の線を消す
                        OPoly(c, o.elder ? White : Ink, o.elder ? Ink : Clay, 0.9f, P(h.X - R * 0.35f, h.Y + R * 0.35f), P(h.X + R * 1.1f, h.Y + R * 0.4f), P(h.X + R * 1.0f, h.Y + R * 1.5f), P(h.X + R * 0.5f, h.Y + R * 2.3f), P(h.X - R * 0.05f, h.Y + R * 1.4f));
                        for (int i = 0; i < 2; i++) Ln(c, o.elder ? Ink : Clay, 0.7f, P(h.X + R * (0.2f + i * 0.45f), h.Y + R * 0.8f), P(h.X + R * (0.4f + i * 0.2f), h.Y + R * 1.7f));
                        OPoly(c, Ink, Clay, 1.0f, P(h.X - R * 0.75f, h.Y - R * 0.55f), P(h.X - R * 0.75f, h.Y - R * 2.1f), P(h.X - R * 0.05f, h.Y - R * 0.85f));
                        Ln(c, Red, 1.1f * H, P(h.X - R * 0.5f, h.Y - R * 0.95f), P(h.X - R * 0.62f, h.Y - R * 1.6f));
                        if (o.elder)
                            for (int i = 0; i < 5; i++) Disc(c, Red, Add(h, Dir(1.75f + i * 0.42f, R * 1.02f)), R * 0.24f);
                        else Ln(c, Red, 1.3f * H, P(h.X - R * 0.5f, h.Y - R * 0.75f), P(h.X + R * 0.85f, h.Y - R * 0.5f));
                        ManEye(c, h, R, skinLn, squint);
                        break;
                    }
                case VaseHead.Skull:
                    {
                        float f = (float)Math.Sin(a.time * 8) * 2;
                        Ln(c, Red, 2.2f * H, P(h.X - R * 0.8f, h.Y - R * 0.4f), P(h.X - R * 1.8f, h.Y - R * 0.1f + f), P(h.X - R * 2.4f, h.Y + R * 0.3f - f));
                        ODisc(c, White, Ink, h, R, 1.1f);
                        using (SKPath p = new SKPath())
                        {
                            p.AddArc(new SKRect(h.X - R * 1.05f, h.Y - R * 1.1f, h.X + R * 1.05f, h.Y + R * 0.9f), 180, 180);
                            p.Close();
                            c.DrawPath(p, VaseArt.Fill(Red));
                        }
                        Disc(c, Ink, P(h.X + R * 0.45f, h.Y + R * 0.1f), R * 0.28f);
                        Disc(c, Ink, P(h.X - R * 0.05f, h.Y + R * 0.1f), R * 0.2f);
                        Ln(c, Ink, 1.0f, P(h.X + R * 0.1f, h.Y + R * 0.65f), P(h.X + R * 0.8f, h.Y + R * 0.6f));
                        break;
                    }
                case VaseHead.Elder:
                    for (int i = 0; i < 3; i++)
                        Bez(c, Ink, 1.8f * H, P(h.X - R * 0.5f, h.Y - R * 0.8f), P(h.X - R * 1.4f, h.Y), P(h.X - R * 1.2f - i * 2, h.Y + R), P(h.X - R * 1.5f - i * 2, h.Y + R * 1.8f));
                    ODisc(c, Ink, Clay, h, R);
                    OPoly(c, White, Ink, 0.8f, P(h.X - R * 0.2f, h.Y + R * 0.2f), P(h.X + R * 1.0f, h.Y + R * 0.3f), P(h.X + R * 0.2f, h.Y + R * 3.0f));
                    Ln(c, Red, 1.4f * H, P(h.X - R * 0.95f, h.Y - R * 0.45f), P(h.X + R * 0.6f, h.Y - R * 0.8f));
                    Ln(c, Clay, 1.1f, P(h.X + R * 0.25f, h.Y - R * 0.15f), P(h.X + R * 0.75f, h.Y - R * 0.1f));   // 閉じた目
                    break;
                case VaseHead.Traveller:
                    // つばの広い旅の帽子と、その翼
                    ODisc(c, skin, skinLn, h, R);
                    using (SKPath crown = new SKPath())
                    {
                        crown.AddArc(new SKRect(h.X - R * 0.95f, h.Y - R * 1.6f, h.X + R * 0.95f, h.Y + R * 0.5f), 180, 180);
                        crown.Close();
                        c.DrawPath(crown, VaseArt.Stroke(Clay, 2.2f));
                        c.DrawPath(crown, VaseArt.Fill(Ink));
                    }
                    OLimb(c, Ink, Clay, P(h.X - R * 1.7f, h.Y - R * 0.45f), P(h.X + R * 1.8f, h.Y - R * 0.65f), 2.6f * H, 2.6f * H, 1.0f);
                    Ln(c, Red, 1.3f * H, P(h.X - R * 0.85f, h.Y - R * 0.8f), P(h.X + R * 0.85f, h.Y - R * 0.9f));
                    OPoly(c, White, Ink, 0.8f, P(h.X + R * 0.15f, h.Y - R * 0.8f), P(h.X - R * 1.6f, h.Y - R * 2.2f), P(h.X - R * 1.3f, h.Y - R * 1.35f), P(h.X - R * 0.5f, h.Y - R * 0.7f));
                    Ln(c, Ink, 0.8f, P(h.X - R * 0.2f, h.Y - R * 0.95f), P(h.X - R * 1.2f, h.Y - R * 1.7f));
                    ManEye(c, h, R, skinLn, squint);
                    break;
                case VaseHead.Letter:
                    ODisc(c, Ink, Clay, h, R);
                    if (hf.entity != null)
                        using (SKFont font = new SKFont(VaseArt.LetterFace, R * 1.5f))
                            c.DrawText(hf.entity.graphOrig.ToString(), h.X, h.Y + R * 0.5f, SKTextAlign.Center, font, VaseArt.Fill(White));
                    break;
                default:
                    ODisc(c, skin, skinLn, h, R);
                    if (o.trim != 0) Ln(c, o.trim == 2 ? White : Red, 1.5f * H, P(h.X - R * 0.9f, h.Y - R * 0.4f), P(h.X + R * 0.6f, h.Y - R * 0.8f));
                    else Ln(c, skinLn, 1.1f, P(h.X - R * 0.95f, h.Y - R * 0.3f), P(h.X + R * 0.8f, h.Y - R * 0.6f));   // 鉢巻き・帽子のふち
                    ManEye(c, h, R, skinLn, squint);
                    break;
            }
            if (o.beard && kind != VaseHead.Pig)
                OPoly(c, skin, skinLn, 1.0f, P(h.X + R * 0.1f, h.Y + R * 0.6f), P(h.X + R * 0.9f, h.Y + R * 0.5f), P(h.X + R * 0.55f, h.Y + R * 1.55f));
        }

        // 毛皮の帽子（目と同じ壺の、牛飼いエウリュティオーンの帽子のまね）: 頭にぴったりした低い三角で、短い線を何段もきざむ。
        // ふちの線の色（trim。1＝赤、2＝白）で Companion を見分ける
        static void FurCap(SKCanvas c, SKPoint h, float R, int trim, float H)
        {
            Func<float, float, SKPoint> Q = (x, y) => P(h.X + R * x, h.Y + R * y);
            using (SKPath b = new SKPath())
            {
                b.MoveTo(Q(1.02f, -0.42f));
                b.QuadTo(Q(0.72f, -1.12f), Q(-0.08f, -1.55f));
                b.QuadTo(Q(-0.25f, -1.61f), Q(-0.4f, -1.47f));
                b.QuadTo(Q(-1.15f, -0.95f), Q(-1.3f, 0.35f));
                b.QuadTo(Q(-1.05f, 0.62f), Q(-0.75f, 0.55f));
                b.QuadTo(Q(-0.6f, -0.1f), Q(1.02f, -0.42f));
                b.Close();
                c.DrawPath(b, VaseArt.Stroke(Clay, 2.2f));
                c.DrawPath(b, VaseArt.Fill(Ink));
                c.Save();
                c.ClipPath(b, SKClipOperation.Intersect, true);
                for (int row = 0; row < 4; row++)
                    for (int k = 0; k < 9; k++)
                    {
                        float x = -1.3f + k * 0.29f + (row % 2) * 0.14f, y = -0.62f - row * 0.34f - x * 0.16f;
                        Ln(c, Clay, 0.75f, Q(x, y), Q(x + 0.1f, y - 0.17f));
                    }
                c.Restore();
            }
            if (trim == 0) return;
            using (SKPath rim = new SKPath())
            {
                rim.MoveTo(Q(1.0f, -0.42f));
                rim.QuadTo(Q(-0.55f, -0.18f), Q(-0.78f, 0.5f));
                c.DrawPath(rim, VaseArt.Stroke(trim == 2 ? White : Red, 1.6f * H));
            }
        }

        // 黒像式の男の目（ミュンヘンのヘーラクレースとゲーリュオーンの壺のまね）: 二重の丸と、両端のとがった目頭・目尻
        static void ManEye(SKCanvas c, SKPoint h, float R, SKColor line, bool squint)
        {
            SKPoint e = P(h.X + R * 0.36f, h.Y - R * 0.02f);
            float r = R * 0.3f;
            if (squint) { Ln(c, line, 1.1f, P(e.X - r * 1.7f, e.Y), P(e.X + r * 1.6f, e.Y + r * 0.2f)); return; }
            Poly(c, line, P(e.X - r * 1.95f, e.Y + r * 0.1f), P(e.X - r * 0.8f, e.Y - r * 0.6f), P(e.X - r * 0.8f, e.Y + r * 0.6f));
            Poly(c, line, P(e.X + r * 1.75f, e.Y + r * 0.35f), P(e.X + r * 0.75f, e.Y - r * 0.55f), P(e.X + r * 0.7f, e.Y + r * 0.7f));
            Disc(c, Ink, e, r);
            Ring(c, line, 0.85f, e, r);
            Disc(c, line, e, r * 0.42f);
        }

        //
        // 武器（黒く塗り、刃の線をきざむ。錆びた刃に赤い点、Kerkis は白い縁取り、ヴォーパルの刃は白）
        //
        static void Weapon(SKCanvas c, Humanoid hf, Rig r, Anim a, float H)
        {
            WeaponKind kind = hf.WeaponFor(a);
            Weapon w = hf.entity != null ? hf.entity.weapon : null;
            bool kerkis = w != null && w.engraveName == "Kerkis";
            bool rust = w != null && w.isRust;
            SKPoint hand = V(r.rHand);
            float ang = r.weaponAngle;
            SKPoint d = Dir(ang, 1), n = P(-d.Y, d.X);

            // 振り下ろしの軌跡
            if (a.strike > 0.55f && !a.cast && !Humanoid.IsThrust(kind) && kind != WeaponKind.Staff && kind != WeaponKind.Bow)
            {
                byte al = (byte)Math.Min(255, 150 * (a.strike - 0.55f) / 0.45f);
                float R = (17 + 15) * H + Humanoid.WeaponLength(kind) * H * 0.85f;
                using (SKPath arc = new SKPath())
                {
                    for (int i = 0; i <= 8; i++)
                    {
                        float t = 2.8f + (r.arcEnd - 2.8f) * i / 8f;
                        SKPoint p = Add(V(r.shoulder), Dir(t, R));
                        if (i == 0) arc.MoveTo(p); else arc.LineTo(p);
                    }
                    c.DrawPath(arc, VaseArt.Stroke(White.WithAlpha(al), 2.4f * H));
                }
            }

            if (kind == WeaponKind.Bow) BowAt(c, r.rHand, ang, r.lHand, Humanoid.BowPull(a), H);
            else WeaponAt(c, kind, hand, ang, H, kerkis, rust, hf.StaffOrb, a);
        }

        // 弓（形は WeaponArt.BowShape()）。引いていれば矢もつがえる
        static void BowAt(SKCanvas c, PointF hand, float ang, PointF draw, float pull, float H)
        {
            PointF d0, n0, ta0, tb0, nock0;
            WeaponArt.BowShape(hand, ang, draw, pull, H, out d0, out n0, out ta0, out tb0, out nock0);
            SKPoint h = V(hand), d = V(d0), n = V(n0), nock = V(nock0);
            Ln(c, White, 1.1f, V(ta0), nock, V(tb0));
            for (int pass = 0; pass < 2; pass++)     // 地の色の縁 → 黒
                foreach (int s in new[] { 1, -1 })
                {
                    SKColor col = pass == 0 ? Clay : Ink; float w = (pass == 0 ? 5.4f : 3.2f) * H;
                    SKPoint t = V(s > 0 ? ta0 : tb0);
                    Bez(c, col, w, h, Add(h, Add(Mul(n, s * 11 * H), Mul(d, 6 * H))), Add(h, Add(Mul(n, s * 21 * H), Mul(d, 3 * H))), t);
                    Ln(c, col, w, t, Add(t, Add(Mul(n, s * 2 * H), Mul(d, 4 * H))));
                }
            Ln(c, Red, 4f * H, Add(h, Mul(n, 2.6f * H)), Add(h, Mul(n, -2.6f * H)));
            if (pull <= 0.05f) return;
            Ln(c, Clay, 3.2f, nock, Add(nock, Mul(d, 38 * H)));
            Ln(c, Ink, 1.6f, nock, Add(nock, Mul(d, 38 * H)));
            OPoly(c, White, Ink, 0.8f, Add(nock, Mul(d, 45 * H)), Add(Add(nock, Mul(d, 37 * H)), Mul(n, 2.8f * H)), Add(Add(nock, Mul(d, 37 * H)), Mul(n, -2.8f * H)));
            foreach (int s in new[] { 1, -1 }) for (int i = 0; i < 2; i++) { SKPoint q = Add(nock, Mul(d, (3 + i * 3) * H)); Ln(c, White, 1.3f, q, Add(q, Dir(ang + s * 2.5f, 4.5f * H))); }
        }

        // 武器の絵（手に持つ武器と、地面に置かれた武器で共用する）。hand は握る所、ang は向き（真下=0）
        internal static void WeaponAt(SKCanvas c, WeaponKind kind, SKPoint hand, float ang, float H, bool kerkis, bool rust, Color staffOrb, Anim a)
        {
            SKPoint d = Dir(ang, 1), n = P(-d.Y, d.X);
            switch (kind)
            {
                case WeaponKind.None:
                    ODisc(c, Ink, Clay, hand, 2.6f * H, 1.0f);
                    return;
                case WeaponKind.Claw:
                    return;
                case WeaponKind.Dagger:
                case WeaponKind.Knife:
                case WeaponKind.ShortSword:
                case WeaponKind.LongSword:
                case WeaponKind.Vorpal:
                    {
                        float L = Humanoid.WeaponLength(kind) * H;
                        float wd = (kind == WeaponKind.Dagger || kind == WeaponKind.Knife ? 2.6f : 3.4f) * H;
                        SKPoint tip = Add(hand, Mul(d, L));
                        SKPoint[] blade = { Add(hand, Mul(n, wd * 0.7f)), Add(Add(hand, Mul(d, L * 0.72f)), Mul(n, wd)), tip, Add(Add(hand, Mul(d, L * 0.72f)), Mul(n, -wd)), Add(hand, Mul(n, -wd * 0.7f)) };
                        if (kerkis) OPoly(c, White, White, 1.6f, blade);
                        OPoly(c, Ink, Clay, 1.0f, blade);
                        Ln(c, kind == WeaponKind.Vorpal ? White : Clay, kind == WeaponKind.Vorpal ? 1.3f : 0.8f, Add(hand, Mul(d, 2 * H)), Add(hand, Mul(d, L * 0.8f)));
                        OLimb(c, Ink, Clay, Add(hand, Mul(n, 4.5f * H)), Add(hand, Mul(n, -4.5f * H)), 2.2f * H, 2.2f * H, 0.9f);   // 鍔
                        OLimb(c, Ink, Clay, hand, Add(hand, Mul(d, -4 * H)), 2.2f * H, 2.2f * H, 0.9f);
                        if (rust) for (int i = 1; i <= 3; i++) Disc(c, Red, Add(hand, Mul(d, L * (0.2f + i * 0.18f))), 1.2f * H);
                        break;
                    }
                case WeaponKind.Cutlass:
                    {
                        SKPoint p1 = Add(hand, Mul(d, 10 * H));
                        SKPoint p2 = Add(Add(hand, Mul(d, 20 * H)), Mul(n, 3 * H));
                        SKPoint p3 = Add(Add(hand, Mul(d, 27 * H)), Mul(n, 7 * H));
                        using (SKPath path = new SKPath())
                        {
                            path.MoveTo(hand); path.CubicTo(p1, p2, p3);
                            c.DrawPath(path, VaseArt.Stroke(Clay, 5.2f * H));
                            c.DrawPath(path, VaseArt.Stroke(Ink, 3.2f * H));
                        }
                        Ring(c, Ink, 1.6f * H, hand, 3.6f * H);
                        if (rust) Disc(c, Red, p2, 1.2f * H);
                        break;
                    }
                case WeaponKind.Mace:
                    {
                        SKPoint hd = Add(hand, Mul(d, 18 * H));
                        OLimb(c, Ink, Clay, Add(hand, Mul(d, -3 * H)), hd, 2.4f * H, 2.4f * H, 0.9f);
                        for (int i = 0; i < 6; i++) Ln(c, Ink, 1.8f * H, hd, Add(hd, Dir(ang + i * 1.047f, 6.5f * H)));
                        ODisc(c, rust ? Red : Ink, Clay, hd, 4.5f * H, 1.0f);
                        break;
                    }
                case WeaponKind.Club:
                    {
                        SKPoint a0 = Add(hand, Mul(d, -4 * H)), b0 = Add(hand, Mul(d, 27 * H));
                        OLimb(c, Ink, Clay, a0, b0, 3.2f * H, 7.5f * H, 1.1f);
                        for (int i = 1; i <= 3; i++) Ring(c, Clay, 0.8f, Add(Add(hand, Mul(d, 7 * i * H)), Mul(n, (i % 2 == 0 ? 1.2f : -1.2f) * H)), 1.1f * H);
                        break;
                    }
                case WeaponKind.Pick:
                    {
                        SKPoint hd = Add(hand, Mul(d, 22 * H));
                        OLimb(c, Ink, Clay, Add(hand, Mul(d, -3 * H)), hd, 2.4f * H, 2.4f * H, 0.9f);
                        SKPoint[] pick = { Add(hd, Dir(ang + 1.9f, 9 * H)), Add(hd, Dir(ang + 1.3f, 3 * H)), hd, Add(hd, Dir(ang - 1.3f, 3 * H)), Add(hd, Dir(ang - 1.9f, 9 * H)) };
                        using (SKPath path = new SKPath())
                        {
                            path.MoveTo(pick[0]);
                            for (int i = 1; i < pick.Length; i++) path.LineTo(pick[i]);
                            c.DrawPath(path, VaseArt.Stroke(Clay, 4.6f * H));
                            c.DrawPath(path, VaseArt.Stroke(rust ? Red : Ink, 2.8f * H));
                        }
                        break;
                    }
                case WeaponKind.Spear:
                    {
                        SKPoint neck = Add(hand, Mul(d, 37 * H));
                        OLimb(c, Ink, Clay, Add(hand, Mul(d, -24 * H)), neck, 2.2f * H, 2.2f * H, 0.9f);
                        OPoly(c, Ink, Clay, 1.0f, Add(hand, Mul(d, 53 * H)), Add(Add(hand, Mul(d, 42 * H)), Mul(n, 3.6f * H)), neck, Add(Add(hand, Mul(d, 42 * H)), Mul(n, -3.6f * H)));
                        Ln(c, Clay, 0.8f, Add(hand, Mul(d, 39 * H)), Add(hand, Mul(d, 50 * H)));
                        Ln(c, Red, 2.2f * H, Add(hand, Mul(d, 33 * H)), Add(hand, Mul(d, 36 * H)));
                        break;
                    }
                case WeaponKind.Bow: BowAt(c, new PointF(hand.X, hand.Y), ang, new PointF(hand.X, hand.Y), 0, H); break;
                case WeaponKind.Staff:
                    {
                        SKPoint top = Add(hand, Mul(d, 34 * H));
                        OLimb(c, Ink, Clay, Add(hand, Mul(d, -14 * H)), top, 2.4f * H, 2.4f * H, 0.9f);
                        if (staffOrb != Color.Empty)
                        {
                            float glow = 0.6f + 0.4f * (float)Math.Sin(a.time * 5);
                            Disc(c, White.WithAlpha((byte)(70 * glow)), top, 7f * H);
                            ODisc(c, staffOrb == Color.Cyan ? White : Red, Ink, top, 3.4f * H, 1.0f);
                        }
                        break;
                    }
            }
        }

    }
}
