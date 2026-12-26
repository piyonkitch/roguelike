using System;
using System.Collections.Generic;
using System.Runtime.InteropServices.JavaScript;
using System.Windows.Forms;
using SkiaSharp;

namespace Maze.Web
{
    // 戦闘ビュー（BattleView。Windows 版と共用）を画像に描いて、ブラウザの canvas へ渡す
    partial class BattleScreen : IDisposable
    {
        public const int W = 360, H = 401;
        readonly PictureBox pic = new PictureBox { Width = W, Height = H };
        readonly BattleView view;
        SKBitmap frame;

        public BattleScreen(Logic logic) { view = new BattleView(pic, logic); }

        public void Play(List<CombatEvent> events) { view.Play(events); }

        // 1コマ描く。ratio は画面の拡大率（画面の細かさに合わせて描くので、拡大表示でも線がぼやけない）
        public void Draw(double ratio)
        {
            float k = (float)Math.Max(1, Math.Min(2, ratio));
            int w = (int)Math.Round(W * k), h = (int)Math.Round(H * k);
            if (frame == null || frame.Width != w || frame.Height != h)
            {
                frame?.Dispose();
                frame = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Premul));
            }
            using (SKCanvas c = new SKCanvas(frame))
            {
                c.Clear(SKColors.Black);
                c.Scale((float)w / W, (float)h / H);
                using (System.Drawing.Graphics g = new System.Drawing.Graphics(c)) pic.Draw(g);
            }
            Show(frame.GetPixelSpan(), w, h);
        }

        [JSImport("globalThis.roguelike.showFrame")]
        static partial void Show([JSMarshalAs<JSType.MemoryView>] Span<byte> pixels, int w, int h);

        public void Dispose() { frame?.Dispose(); }
    }
}
