using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using SkiaSharp;

// SKPath を直接組み立てる書き方の警告を止める（VaseArt.cs と同じ理由）
#pragma warning disable CS0618

//
// ブラウザには GDI+（System.Drawing の Graphics など）がないので、戦闘ビューの描画コードが使っている分だけを
// 同じ名前・同じ引数で SkiaSharp の上に作ったもの。これで BattleView.cs などを Windows 版と共用できる。
// 描画コードがここにない機能を使うと、ブラウザ版のビルドがエラーになるので、ここへ足す。
//
namespace System.Drawing
{
    [Flags] public enum FontStyle { Regular = 0, Bold = 1 }

    static class Sk
    {
        // 日本語の文字を描くフォント。起動時に Program.cs が読み込む
        internal static SKTypeface Face;
        internal static SKColor Of(Color c) { return new SKColor(c.R, c.G, c.B, c.A); }
        internal static SKPoint Of(PointF p) { return new SKPoint(p.X, p.Y); }
        internal static SKRect Of(RectangleF r) { return new SKRect(r.X, r.Y, r.Right, r.Bottom); }
        internal static readonly SKSamplingOptions Smooth = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None);
    }

    public abstract class Brush : IDisposable
    {
        // 塗りの設定を paint に入れる
        internal abstract void Apply(SKPaint paint);
        public virtual void Dispose() { }
    }

    public sealed class SolidBrush : Brush
    {
        readonly Color color;
        public SolidBrush(Color c) { color = c; }
        internal override void Apply(SKPaint paint) { paint.Color = Sk.Of(color); }
    }

    public sealed class Pen : IDisposable
    {
        internal readonly Color color;
        public float Width;
        public LineCap StartCap, EndCap;
        public LineJoin LineJoin;
        public DashStyle DashStyle;
        public Pen(Color c, float w = 1) { color = c; Width = w; }
        public void Dispose() { }
    }

    public sealed class Font : IDisposable
    {
        internal readonly SKFont sk;
        internal readonly float px;         // 文字の大きさ（ピクセル）
        public Font(string family, float points, FontStyle style = FontStyle.Regular)
        {
            px = points * 96 / 72;
            sk = new SKFont(Sk.Face ?? SKTypeface.Default, px) { Subpixel = true, Edging = SKFontEdging.Antialias };
        }
        // 行の高さ・文字の上端からベースラインまで・左右の余白は、Windows 版（Meiryo UI と MeasureString）に近い値
        internal float LineHeight { get { return px * 1.28f; } }
        internal float Ascent { get { return px * 1.0f; } }
        internal float Pad { get { return px / 6; } }
        public void Dispose() { sk.Dispose(); }
    }

    public class Image : IDisposable
    {
        internal SKBitmap sk;
        public int Width { get { return sk.Width; } }
        public int Height { get { return sk.Height; } }
        public void Dispose() { sk.Dispose(); }
    }

    public sealed class Bitmap : Image
    {
        public Bitmap(int w, int h) : this(w, h, PixelFormat.Format32bppPArgb) { }
        public Bitmap(int w, int h, PixelFormat f) { sk = new SKBitmap(Info(w, h)); sk.Erase(SKColors.Transparent); }
        // 画素は渡された場所のものをそのまま使う（コピーしない）
        public Bitmap(int w, int h, int stride, PixelFormat f, IntPtr scan0) { sk = new SKBitmap(); sk.InstallPixels(Info(w, h), scan0, stride); }
        static SKImageInfo Info(int w, int h) { return new SKImageInfo(w, h, SKColorType.Bgra8888, SKAlphaType.Premul); }
        public BitmapData LockBits(Rectangle r, ImageLockMode m, PixelFormat f) { return new BitmapData { Scan0 = sk.GetPixels(), Stride = sk.RowBytes }; }
        public void UnlockBits(BitmapData d) { sk.NotifyPixelsChanged(); }
    }

    public sealed class Graphics : IDisposable
    {
        readonly SKCanvas c;
        readonly bool own;
        readonly SKMatrix origin;       // 画面の拡大率。ResetTransform() ではここへ戻す
        readonly SKPaint fill = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill };
        readonly SKPaint stroke = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke };

        public SmoothingMode SmoothingMode;             // いつもなめらかに描くので、値は使わない
        public InterpolationMode InterpolationMode;
        public Text.TextRenderingHint TextRenderingHint;

        internal Graphics(SKCanvas canvas, bool own = false) { c = canvas; this.own = own; origin = canvas.TotalMatrix; }
        public static Graphics FromImage(Image b) { return new Graphics(new SKCanvas(b.sk), true); }
        public void Dispose() { fill.Dispose(); stroke.Dispose(); if (own) c.Dispose(); }

        //
        // 座標と切り抜き
        //
        public GraphicsState Save() { return new GraphicsState { count = c.Save() }; }
        public void Restore(GraphicsState s) { c.RestoreToCount(s.count); }
        public void TranslateTransform(float x, float y) { c.Translate(x, y); }
        public void ScaleTransform(float x, float y) { c.Scale(x, y); }
        public void RotateTransform(float deg) { c.RotateDegrees(deg); }
        public void RotateTransform(float deg, MatrixOrder order) { c.RotateDegrees(deg); }
        public void ResetTransform() { c.SetMatrix(origin); }
        public Matrix Transform { get { return new Matrix(c.TotalMatrix); } }
        // SkiaSharp の切り抜きは狭めることしかできない（どの呼び出しも Save() と Restore() の間なので困らない）
        public void SetClip(RectangleF r) { c.ClipRect(Sk.Of(r), SKClipOperation.Intersect, true); }
        public void SetClip(GraphicsPath p, CombineMode m) { c.ClipPath(p.sk, SKClipOperation.Intersect, true); }

        //
        // 塗り
        //
        SKPaint F(Brush b) { fill.Shader = null; fill.Color = SKColors.Black; b.Apply(fill); return fill; }

        public void FillRectangle(Brush b, float x, float y, float w, float h) { c.DrawRect(x, y, w, h, F(b)); }
        public void FillRectangle(Brush b, RectangleF r) { c.DrawRect(Sk.Of(r), F(b)); }
        public void FillEllipse(Brush b, float x, float y, float w, float h) { c.DrawOval(new SKRect(x, y, x + w, y + h), F(b)); }
        public void FillEllipse(Brush b, RectangleF r) { c.DrawOval(Sk.Of(r), F(b)); }
        public void FillPath(Brush b, GraphicsPath p) { c.DrawPath(p.sk, F(b)); }
        public void FillPolygon(Brush b, PointF[] pts) { using (SKPath p = Poly(pts, true)) c.DrawPath(p, F(b)); }
        public void FillPie(Brush b, float x, float y, float w, float h, float start, float sweep)
        {
            using (SKPath p = new SKPath())
            {
                p.MoveTo(x + w / 2, y + h / 2);
                p.ArcTo(new SKRect(x, y, x + w, y + h), start, sweep, false);
                p.Close();
                c.DrawPath(p, F(b));
            }
        }
        public void FillClosedCurve(Brush b, PointF[] pts) { using (SKPath p = Curve(pts, true)) c.DrawPath(p, F(b)); }

        //
        // 線
        //
        SKPaint S(Pen p)
        {
            stroke.Color = Sk.Of(p.color);
            stroke.StrokeWidth = p.Width;
            stroke.StrokeCap = p.StartCap == LineCap.Round ? SKStrokeCap.Round : SKStrokeCap.Butt;
            stroke.StrokeJoin = p.LineJoin == LineJoin.Round ? SKStrokeJoin.Round : SKStrokeJoin.Miter;
            stroke.PathEffect = p.DashStyle == DashStyle.Dash ? SKPathEffect.CreateDash(new[] { p.Width * 3, p.Width }, 0) : null;
            return stroke;
        }

        public void DrawLine(Pen p, float x1, float y1, float x2, float y2) { c.DrawLine(x1, y1, x2, y2, S(p)); }
        public void DrawLine(Pen p, PointF a, PointF b) { c.DrawLine(a.X, a.Y, b.X, b.Y, S(p)); }
        public void DrawLines(Pen p, PointF[] pts) { using (SKPath k = Poly(pts, false)) c.DrawPath(k, S(p)); }
        public void DrawPolygon(Pen p, PointF[] pts) { using (SKPath k = Poly(pts, true)) c.DrawPath(k, S(p)); }
        public void DrawRectangle(Pen p, float x, float y, float w, float h) { c.DrawRect(x, y, w, h, S(p)); }
        public void DrawEllipse(Pen p, float x, float y, float w, float h) { c.DrawOval(new SKRect(x, y, x + w, y + h), S(p)); }
        public void DrawEllipse(Pen p, RectangleF r) { c.DrawOval(Sk.Of(r), S(p)); }
        public void DrawPath(Pen p, GraphicsPath path) { c.DrawPath(path.sk, S(p)); }
        public void DrawCurve(Pen p, PointF[] pts) { using (SKPath k = Curve(pts, false)) c.DrawPath(k, S(p)); }
        public void DrawArc(Pen p, float x, float y, float w, float h, float start, float sweep) { c.DrawArc(new SKRect(x, y, x + w, y + h), start, sweep, false, S(p)); }
        public void DrawBezier(Pen p, PointF a, PointF b, PointF d, PointF e)
        {
            using (SKPath k = new SKPath()) { k.MoveTo(Sk.Of(a)); k.CubicTo(Sk.Of(b), Sk.Of(d), Sk.Of(e)); c.DrawPath(k, S(p)); }
        }

        public void DrawBezier(Pen p, float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4)
        {
            DrawBezier(p, new PointF(x1, y1), new PointF(x2, y2), new PointF(x3, y3), new PointF(x4, y4));
        }

        internal static SKPath Poly(PointF[] pts, bool close)
        {
            SKPath p = new SKPath { FillType = SKPathFillType.EvenOdd };
            for (int i = 0; i < pts.Length; i++) if (i == 0) p.MoveTo(Sk.Of(pts[i])); else p.LineTo(Sk.Of(pts[i]));
            if (close) p.Close();
            return p;
        }

        // GDI+ の DrawCurve と同じ、すべての点を通る曲線（張り 0.5）
        static SKPath Curve(PointF[] pts, bool closed)
        {
            SKPath p = new SKPath { FillType = SKPathFillType.EvenOdd };
            int n = pts.Length;
            if (n == 0) return p;
            Func<int, PointF> at = i => closed ? pts[(i + n) % n] : pts[Math.Max(0, Math.Min(n - 1, i))];
            p.MoveTo(Sk.Of(pts[0]));
            const float k = 0.5f / 3;
            for (int i = 0; i < (closed ? n : n - 1); i++)
            {
                PointF a = at(i - 1), b = at(i), d = at(i + 1), e = at(i + 2);
                p.CubicTo(b.X + (d.X - a.X) * k, b.Y + (d.Y - a.Y) * k, d.X - (e.X - b.X) * k, d.Y - (e.Y - b.Y) * k, d.X, d.Y);
            }
            if (closed) p.Close();
            return p;
        }

        //
        // 画像
        //
        public void DrawImageUnscaled(Image b, int x, int y) { DrawImage(b, new RectangleF(x, y, b.Width, b.Height)); }
        public void DrawImage(Image b, RectangleF to)
        {
            using (SKImage img = SKImage.FromPixels(b.sk.Info, b.sk.GetPixels(), b.sk.RowBytes)) c.DrawImage(img, Sk.Of(to), Sk.Smooth);   // 画素はコピーしない
        }

        //
        // 文字
        //
        public SizeF MeasureString(string s, Font f, int maxWidth = int.MaxValue)
        {
            List<string> lines = Wrap(s, f, maxWidth - f.Pad * 2);
            return new SizeF(lines.Max(l => f.sk.MeasureText(l)) + f.Pad * 2, lines.Count * f.LineHeight);
        }
        public void DrawString(string s, Font f, Brush b, float x, float y) { Lines(Wrap(s, f, float.MaxValue), f, b, x, y); }
        public void DrawString(string s, Font f, Brush b, PointF p) { DrawString(s, f, b, p.X, p.Y); }
        public void DrawString(string s, Font f, Brush b, RectangleF box) { Lines(Wrap(s, f, box.Width - f.Pad * 2), f, b, box.X, box.Y); }

        void Lines(List<string> lines, Font f, Brush b, float x, float y)
        {
            for (int i = 0; i < lines.Count; i++) c.DrawText(lines[i], x + f.Pad, y + f.Ascent + i * f.LineHeight, SKTextAlign.Left, f.sk, F(b));
        }

        // 幅に入るように折り返す。英単語は途中で切らず、日本語はどこでも切る（句読点は行の頭に置かない）
        static List<string> Wrap(string s, Font f, float width)
        {
            List<string> lines = new List<string>();
            foreach (string para in s.Replace("\r", "").Split('\n'))
            {
                string rest = para;
                while (rest.Length > 1 && f.sk.MeasureText(rest) > width + 0.5f)
                {
                    int n = 1;
                    while (n < rest.Length && f.sk.MeasureText(rest.Substring(0, n + 1)) <= width + 0.5f) n++;
                    int cut = n;
                    if (cut < rest.Length && IsWord(rest[cut]))
                        while (cut > 0 && IsWord(rest[cut - 1])) cut--;
                    if (cut < rest.Length && "、。，．！？」』）ー".IndexOf(rest[cut]) >= 0) cut--;
                    if (cut <= 0) cut = n;
                    lines.Add(rest.Substring(0, cut).TrimEnd(' '));
                    rest = rest.Substring(cut).TrimStart(' ');
                }
                lines.Add(rest);
            }
            return lines;
        }
        static bool IsWord(char ch) { return ch > ' ' && ch < 0x7f; }
    }
}

namespace System.Drawing.Text
{
    public enum TextRenderingHint { AntiAliasGridFit }
}

namespace System.Drawing.Imaging
{
    public enum PixelFormat { Format32bppPArgb }
    public enum ImageLockMode { WriteOnly }
    public sealed class BitmapData { public IntPtr Scan0; public int Stride; }
}

namespace System.Drawing.Drawing2D
{
    public enum SmoothingMode { None, AntiAlias }
    public enum InterpolationMode { Default, HighQualityBilinear }
    public enum LineCap { Flat, Round }
    public enum LineJoin { Miter, Round }
    public enum DashStyle { Solid, Dash }
    public enum MatrixOrder { Prepend }
    public enum CombineMode { Intersect }
    public sealed class GraphicsState { internal int count; }

    public sealed class Matrix : IDisposable
    {
        readonly SKMatrix m;
        internal Matrix(SKMatrix m) { this.m = m; }
        public float[] Elements { get { return new[] { m.ScaleX, m.SkewY, m.SkewX, m.ScaleY, m.TransX, m.TransY }; } }
        public void Dispose() { }
    }

    public sealed class GraphicsPath : IDisposable
    {
        internal readonly SKPath sk = new SKPath { FillType = SKPathFillType.EvenOdd };
        bool open;      // 今の図形の途中か（途中なら、次の線の始点まで直線でつなぐ。GDI+ と同じ）

        void Start(float x, float y) { if (open) sk.LineTo(x, y); else sk.MoveTo(x, y); open = true; }
        public void CloseFigure() { sk.Close(); open = false; }
        public void AddLine(float x1, float y1, float x2, float y2) { Start(x1, y1); sk.LineTo(x2, y2); }
        public void AddLine(PointF a, PointF b) { AddLine(a.X, a.Y, b.X, b.Y); }
        public void AddBezier(float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4) { Start(x1, y1); sk.CubicTo(x2, y2, x3, y3, x4, y4); }
        public void AddBezier(PointF a, PointF b, PointF c, PointF d) { AddBezier(a.X, a.Y, b.X, b.Y, c.X, c.Y, d.X, d.Y); }
        public void AddArc(float x, float y, float w, float h, float start, float sweep) { sk.ArcTo(new SKRect(x, y, x + w, y + h), start, sweep, !open); open = true; }
        public void AddEllipse(float x, float y, float w, float h) { sk.AddOval(new SKRect(x, y, x + w, y + h)); open = false; }
        public void AddEllipse(RectangleF r) { AddEllipse(r.X, r.Y, r.Width, r.Height); }
        public void AddPolygon(PointF[] pts) { using (SKPath p = Graphics.Poly(pts, true)) sk.AddPath(p); open = false; }
        public void Dispose() { sk.Dispose(); }
    }

    public sealed class LinearGradientBrush : Brush
    {
        readonly SKShader shader;
        public LinearGradientBrush(PointF a, PointF b, Color c1, Color c2)
        {
            shader = SKShader.CreateLinearGradient(Sk.Of(a), Sk.Of(b), new[] { Sk.Of(c1), Sk.Of(c2) }, null, SKShaderTileMode.Clamp);
        }
        // 角度は 0（左から右）と 90（上から下）だけを使っている
        public LinearGradientBrush(RectangleF r, Color c1, Color c2, float angle)
            : this(r.Location, angle == 90f ? new PointF(r.X, r.Bottom) : new PointF(r.Right, r.Y), c1, c2) { }
        internal override void Apply(SKPaint paint) { paint.Shader = shader; }
        public override void Dispose() { shader.Dispose(); }
    }

    // 中心から縁へのぼかし。形はすべて楕円として扱う（描画コードはだ円の光にしか使っていない）
    public sealed class PathGradientBrush : Brush
    {
        readonly SKRect box;
        SKShader shader;
        public Color CenterColor;
        public Color[] SurroundColors;
        public PathGradientBrush(GraphicsPath p) { box = p.sk.Bounds; }
        internal override void Apply(SKPaint paint)
        {
            if (box.Width <= 0 || box.Height <= 0) { paint.Color = SKColors.Transparent; return; }
            SKMatrix m = SKMatrix.CreateScaleTranslation(box.Width / 2, box.Height / 2, box.MidX, box.MidY);
            shader = SKShader.CreateRadialGradient(new SKPoint(0, 0), 1, new[] { Sk.Of(CenterColor), Sk.Of(SurroundColors[0]) }, null, SKShaderTileMode.Clamp, m);
            paint.Shader = shader;
        }
        public override void Dispose() { if (shader != null) shader.Dispose(); }
    }
}

namespace System.Windows.Forms
{
    public class PaintEventArgs : EventArgs { public System.Drawing.Graphics Graphics; }

    // 戦闘ビューを描く場所。大きさと描く処理だけを持つ
    public class PictureBox
    {
        public int Width, Height;
        public event EventHandler<PaintEventArgs> Paint;
        public void Invalidate() { }        // ブラウザ版は決まった間隔でいつも描き直す（BattleScreen）
        internal void Draw(System.Drawing.Graphics g) { if (Paint != null) Paint(this, new PaintEventArgs { Graphics = g }); }
    }

    // BattleView の描き直しの間隔。ブラウザ版では game.js が受け持つので、何もしない
    public class Timer
    {
        public int Interval;
        public event EventHandler Tick { add { } remove { } }
        public void Start() { }
    }
}

namespace System.Media
{
    // 効果音は次の段階で作る（Program.cs で SoundFx.silentForTest を true にしているので、まだ呼ばれない）
    class SoundPlayer
    {
        public SoundPlayer(System.IO.Stream wav) { }
        public void Play() { }
        public void Stop() { }
    }
}
