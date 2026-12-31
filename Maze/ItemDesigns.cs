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

namespace Maze
{
    //
    // 戦闘ビューに出す「物」の絵（拾えるもの・祭壇・落とし穴・階段・岩の壁）
    // 座標系は Figure と同じ（足元中心が原点、右向き、Hero の身長が 100）
    // 新しいアイテムを追加したら Create() に絵を追加すること（未登録は null＝戦闘ビューに出ない）
    //
    static class ItemDesigns
    {
        public static Figure Create(Entity e)
        {
            Figure f = null;
            if (e is Offer offer) e = offer.thing;           // 王の贈り物・市の品は、中の物の絵
            if (e is MolyRoot) f = new MolyFig();
            else if (e is ArmsRack) f = new ArmsRackFig();
            else if (e is AxeRow) f = new AxeRowFig();
            else if (e is OliveBed) f = new OliveBedFig();
            else if (e is LotusFruit) f = new LotusFig();
            else if (e is InoVeil) f = new VeilFig();
            else if (e is Timber) f = new TimberFig();
            else if (e is SailCloth) f = new SailClothFig();
            else if (e is Ambrosia) f = new AmbrosiaFig();
            else if (e is Lyre) f = new LyreFig();
            else if (e is GuardDog dog) f = new DogFig(dog.silver, 0.5f);     // 門の前の像
            else if (e is Potion p) f = new PotionFig(PotionColor(p.appearance));
            else if (e is Scroll s) f = new ScrollFig(s.label);
            else if (e is Gem gm) f = new GemFig(gm.DisplayColor, gm.isLarge);
            else if (e is Gold gd) f = new GoldFig(gd.hit);
            else if (e is Weapon w) f = new WeaponItemFig(WeaponArt.KindOf(w), w.engraveName == "Kerkis", w.isRust);
            else if (e is Armor ar) f = new ArmorFig(ar.name, ar.isRust);
            else if (e is Altar al) f = new AltarFig(al);
            else if (IsCorpse(e)) f = new CorpseFig(e);
            if (f != null) f.entity = e;
            return f;
        }

        // 床に落ちていて拾えるもの（死体・モーリュの根を含む）
        public static bool IsPickable(Entity e)
        {
            return e is Offer || e is OliveBed || "$%!?)[*\"(".IndexOf(e.graph) >= 0;
        }

        // 生き物の死体（表示記号が % に変わった、HP 0 の生き物）
        public static bool IsCorpse(Entity e)
        {
            return e.hit <= 0 && !(e is Companion c && c.isHelper) && !(e is Lyre) && !(e is MolyRoot) && !(e is LotusFruit) && !(e is InoVeil) && !(e is RaftPart) && !(e is Ambrosia) && !(e is Gold) && !(e is Weapon) && !(e is Armor)
                && !(e is Potion) && !(e is Scroll) && !(e is Gem) && !(e is Altar);
        }

        // 戦闘ビューで物の下に出す名前（識別状態に従う今の名前）
        public static string LabelFor(Entity e)
        {
            if (e is Gold) return "$" + e.hit;
            if (e is Offer o) return o.isGift ? (o.thing is Lyre ? "竪琴" : o.name) : "$" + o.price;
            if (e is Altar) return "祭壇";
            if (IsCorpse(e)) return e.name + "の死体";
            return e.name;
        }

        // 未識別名（Green Potion など）の色。識別後も瓶の色は変わらない（見た目の性質なので）
        public static Color PotionColor(string appearance)
        {
            if (appearance == null) return Color.Gray;
            if (appearance.StartsWith("Green")) return Color.FromArgb(60, 200, 90);
            if (appearance.StartsWith("Red")) return Color.FromArgb(225, 40, 45);
            if (appearance.StartsWith("Gold")) return Color.FromArgb(245, 200, 40);
            if (appearance.StartsWith("Black")) return Color.FromArgb(25, 25, 30);
            if (appearance.StartsWith("Purple")) return Color.FromArgb(150, 60, 210);
            return Color.Gray;
        }

        public static Color Lighten(Color c, float k)
        {
            return Color.FromArgb(c.A, (int)(c.R + (255 - c.R) * k), (int)(c.G + (255 - c.G) * k), (int)(c.B + (255 - c.B) * k));
        }

        public static Color Blend(Color a, Color b, float k)
        {
            return Color.FromArgb(a.A, (int)(a.R + (b.R - a.R) * k), (int)(a.G + (b.G - a.G) * k), (int)(a.B + (b.B - a.B) * k));
        }
    }

    // ================================================================
    // 拾えるもの
    // ================================================================

    // ポーション: 丸いフラスコ。液体の色が未識別名の色
    class PotionFig : Figure
    {
        // 壺絵（黒像式）: VaseItems で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseItems.Potion(c, a, liquid); }
        readonly Color liquid;
        public PotionFig(Color liquid) { this.liquid = liquid; height = 0.3f; }
        public override float Top { get { return -30f; } }
        public override float CenterY { get { return -12f; } }
        public override float HalfWidth { get { return 11f; } }

        protected override void Draw(Graphics g, Anim a)
        {
            PointF c = new PointF(0, -10);
            float R = 9.5f;
            // 液体（揺れる）。瓶の丸い部分で切り抜く
            float level = c.Y - R * 0.3f + (float)Math.Sin(a.time * 3) * 1.2f;
            GraphicsState st = g.Save();
            using (GraphicsPath clip = new GraphicsPath())
            {
                clip.AddEllipse(c.X - R, c.Y - R, R * 2, R * 2);
                g.SetClip(clip, CombineMode.Intersect);
            }
            using (Brush b = new SolidBrush(Color.FromArgb(40, 230, 240, 255))) g.FillEllipse(b, c.X - R, c.Y - R, R * 2, R * 2);
            using (Brush b = new SolidBrush(Tone(liquid, a))) g.FillRectangle(b, -R, level, R * 2, R * 2);
            using (Pen p = MakePen(Tone(ItemDesigns.Lighten(liquid, 0.4f), a), 1f)) g.DrawLine(p, -R, level, R, level);
            g.Restore(st);

            Color glass = Tone(Color.FromArgb(220, 210, 230, 245), a);
            // 首とコルク栓
            using (Brush b = new SolidBrush(Tone(Color.FromArgb(60, 230, 240, 255), a))) g.FillRectangle(b, -3, -26, 6, 8);
            using (Pen p = MakePen(glass, 1.2f)) g.DrawRectangle(p, -3, -26, 6, 8);
            using (Brush b = new SolidBrush(Tone(Color.FromArgb(160, 110, 60), a))) g.FillRectangle(b, -3.5f, -30, 7, 4.5f);
            Ring(g, glass, 1.5f, c, R);
            // ハイライト
            using (Pen p = MakePen(Tone(Color.FromArgb(200, 255, 255, 255), a), 1.5f))
                g.DrawArc(p, c.X - R * 0.7f, c.Y - R * 0.7f, R * 1.4f, R * 1.4f, 200, 50);
        }
    }

    // 巻物: 丸めた羊皮紙に封蝋。紙の上にラベル文字
    class ScrollFig : Figure
    {
        // 壺絵（黒像式）: VaseItems で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseItems.Scroll(c, a, label); }
        readonly string label;
        public ScrollFig(string label) { this.label = label; height = 0.2f; }
        public override float Top { get { return -18f; } }
        public override float CenterY { get { return -9f; } }
        public override float HalfWidth { get { return 15f; } }

        protected override void Draw(Graphics g, Anim a)
        {
            Color paper = Tone(Color.FromArgb(238, 225, 188), a);
            Color dark = Tone(Color.FromArgb(185, 160, 115), a);
            using (Brush b = new SolidBrush(paper)) g.FillRectangle(b, -13, -16, 26, 13);
            using (Pen p = MakePen(dark, 1f)) g.DrawRectangle(p, -13, -16, 26, 13);
            using (Brush b = new SolidBrush(dark))
            {
                g.FillEllipse(b, -16, -17, 6, 15);
                g.FillEllipse(b, 10, -17, 6, 15);
            }
            using (Pen p = MakePen(Tone(Color.FromArgb(150, 125, 85), a), 0.8f))
            {
                g.DrawEllipse(p, -16, -17, 6, 15);
                g.DrawEllipse(p, 10, -17, 6, 15);
            }
            if (!string.IsNullOrEmpty(label)) Text(g, label, 5.5f, Tone(Color.FromArgb(90, 45, 20), a), new PointF(-1, -9.5f), a);
            // 封蝋
            Circle(g, Tone(Color.FromArgb(185, 30, 35), a), new PointF(8, -4), 2.6f);
        }
    }

    // 宝石: カットした宝石。色は DisplayColor、大きな原石は大きく光る
    class GemFig : Figure
    {
        // 壺絵（黒像式）: VaseItems で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseItems.Gem(c, a, color, large); }
        readonly Color color;
        readonly bool large;
        public GemFig(Color color, bool large) { this.color = color; this.large = large; height = 0.25f; }
        float Size { get { return large ? 11f : 7f; } }
        public override float Top { get { return -2.2f * Size - 4; } }
        public override float CenterY { get { return -1.1f * Size; } }
        public override float HalfWidth { get { return Size + 2; } }

        protected override void Draw(Graphics g, Anim a)
        {
            float s = Size;
            Color baseC = Tone(color, a);
            Color light = Tone(ItemDesigns.Lighten(color, 0.45f), a);
            Color dark = Tone(Darken(color, 0.6f), a);
            if (large)
            {
                using (GraphicsPath halo = new GraphicsPath())
                {
                    halo.AddEllipse(-s * 2, -s * 2.6f, s * 4, s * 3.2f);
                    using (PathGradientBrush b = new PathGradientBrush(halo))
                    {
                        b.CenterColor = Color.FromArgb((int)(110 * a.alpha), color);
                        b.SurroundColors = new[] { Color.FromArgb(0, color) };
                        g.FillPath(b, halo);
                    }
                }
            }
            PointF tl = new PointF(-0.55f * s, -1.9f * s), tr = new PointF(0.55f * s, -1.9f * s);
            PointF gl = new PointF(-s, -1.4f * s), gr = new PointF(s, -1.4f * s), tip = new PointF(0, -0.1f * s);
            Poly(g, light, tl, tr, gr, gl);                 // 上面（クラウン）
            Poly(g, baseC, gl, gr, tip);                     // 下面（パビリオン）
            Poly(g, dark, new PointF(0, -1.4f * s), gr, tip);
            Color edge = Tone(Darken(color, 0.45f), a);
            using (Pen p = MakePen(edge, 0.9f))
            {
                g.DrawPolygon(p, new[] { tl, tr, gr, tip, gl });
                g.DrawLine(p, gl, gr);
                g.DrawLine(p, tl, new PointF(-0.3f * s, -1.4f * s));
                g.DrawLine(p, tr, new PointF(0.3f * s, -1.4f * s));
                g.DrawLine(p, new PointF(-0.3f * s, -1.4f * s), tip);
                g.DrawLine(p, new PointF(0.3f * s, -1.4f * s), tip);
            }
            // きらめき
            float tw = (float)Math.Abs(Math.Sin(a.time * 3 + s)) * 3.5f;
            PointF sp = new PointF(0.45f * s, -1.95f * s);
            Color wc = Color.FromArgb((int)(230 * a.alpha), 255, 255, 255);
            Line(g, wc, 1f, new PointF(sp.X - tw, sp.Y), new PointF(sp.X + tw, sp.Y));
            Line(g, wc, 1f, new PointF(sp.X, sp.Y - tw), new PointF(sp.X, sp.Y + tw));
        }
    }

    // 金貨の山。枚数（額）で山の高さが変わる
    class GoldFig : Figure
    {
        // 壺絵（黒像式）: VaseItems で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseItems.Gold(c, a, coins); }
        readonly int coins;
        public GoldFig(int amount) { coins = Math.Max(2, Math.Min(7, amount / 2)); height = 0.15f; }
        public override float Top { get { return -16f; } }
        public override float CenterY { get { return -6f; } }
        public override float HalfWidth { get { return 13f; } }

        static readonly PointF[] Pile = {
            new PointF(0, 0), new PointF(-7, 0), new PointF(7, 0), new PointF(-3.5f, -3), new PointF(3.5f, -3), new PointF(0, -6), new PointF(0, -9),
        };

        protected override void Draw(Graphics g, Anim a)
        {
            Color gold = Tone(Color.FromArgb(255, 210, 40), a);
            Color rim = Tone(Color.FromArgb(170, 120, 10), a);
            Color shine = Tone(Color.FromArgb(255, 245, 170), a);
            for (int i = 0; i < coins; i++)
            {
                PointF p = Pile[i];
                using (Brush b = new SolidBrush(gold)) g.FillEllipse(b, p.X - 4.5f, p.Y - 4.5f, 9, 4);
                using (Pen pen = MakePen(rim, 0.9f)) g.DrawEllipse(pen, p.X - 4.5f, p.Y - 4.5f, 9, 4);
                Line(g, shine, 0.8f, new PointF(p.X - 2, p.Y - 3.4f), new PointF(p.X + 1, p.Y - 3.8f));
            }
        }
    }

    // 地面に置かれた武器（手に持つ武器と同じ描き分け。錆びは赤茶色、Kerkis は青白い縁取り）
    class WeaponItemFig : Figure
    {
        // 壺絵（黒像式）: VaseItems で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseItems.Weapon(c, a, kind, kerkis, rust); }
        readonly WeaponKind kind;
        readonly bool kerkis, rust;
        public WeaponItemFig(WeaponKind kind, bool kerkis, bool rust) { this.kind = kind; this.kerkis = kerkis; this.rust = rust; height = 0.15f; }
        float Len { get { return Humanoid.WeaponLength(kind) * 1.15f; } }
        public override float Top { get { return -14f; } }
        public override float CenterY { get { return -5f; } }
        public override float HalfWidth { get { return Len * 0.5f + 4; } }

        protected override void Draw(Graphics g, Anim a)
        {
            PointF h; float ang;
            Lying(kind, out h, out ang);
            WeaponArt.Draw(g, kind, h, ang, 1.15f, a, kerkis, rust, Color.Empty);
        }

        // 地面に置いた武器の、握りの位置と向き（壺絵と共用）。つるはしは頭が大きいので少し上げる。槍は石突きの分だけ右へ。弓は寝かせる
        internal static void Lying(WeaponKind kind, out PointF h, out float ang)
        {
            float len = Humanoid.WeaponLength(kind) * 1.15f;
            h = kind == WeaponKind.Bow ? new PointF(0, -3) : new PointF(-len * (kind == WeaponKind.Spear ? 0.2f : 0.45f), kind == WeaponKind.Pick ? -9 : -3);
            ang = kind == WeaponKind.Bow ? 0f : 1.45f;
        }
    }

    // 防具: 胸当て。種類で模様を描き分け、錆びは赤茶色
    class ArmorFig : Figure
    {
        // 壺絵（黒像式）: VaseItems で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseItems.Armor(c, a, kindName, rust); }
        readonly string kindName;
        readonly bool rust;
        public ArmorFig(string name, bool rust) { kindName = name ?? ""; this.rust = rust; height = 0.3f; }
        public override float Top { get { return -30f; } }
        public override float CenterY { get { return -15f; } }
        public override float HalfWidth { get { return 13f; } }

        protected override void Draw(Graphics g, Anim a)
        {
            PointF[] shape = {
                new PointF(-12, -26), new PointF(-6, -28), new PointF(6, -28), new PointF(12, -26),
                new PointF(13, -17), new PointF(10, -3), new PointF(-10, -3), new PointF(-13, -17),
            };
            Color baseC;
            if (kindName.Contains("Cloak")) baseC = Color.FromArgb(75, 85, 100);               // 透明のクローク
            else if (kindName.Contains("Crystal")) baseC = Color.FromArgb(165, 220, 240);      // 氷のクリスタルのチェインメール
            else if (kindName.Contains("青銅")) baseC = Color.FromArgb(205, 140, 65);          // 9階の贈り物
            else if (kindName.Contains("Leather")) baseC = Color.FromArgb(139, 90, 43);
            else if (kindName.Contains("Ring")) baseC = Color.FromArgb(150, 150, 160);
            else if (kindName.Contains("Scale")) baseC = Color.FromArgb(125, 135, 145);
            else if (kindName.Contains("Chain")) baseC = Color.FromArgb(170, 170, 180);
            else if (kindName.Contains("Banded")) baseC = Color.FromArgb(180, 185, 195);
            else baseC = Color.FromArgb(205, 210, 220);   // Plate Mail
            if (rust) baseC = ItemDesigns.Blend(baseC, Color.FromArgb(150, 80, 50), 0.55f);
            Color fill = Tone(baseC, a);
            Color line = Tone(Darken(baseC, 0.55f), a);
            Color hi = Tone(ItemDesigns.Lighten(baseC, 0.35f), a);

            Poly(g, fill, shape);
            GraphicsState st = g.Save();
            using (GraphicsPath clip = new GraphicsPath())
            {
                clip.AddPolygon(shape);
                g.SetClip(clip, CombineMode.Intersect);
            }
            using (Pen p = MakePen(line, 0.8f))
            {
                if (kindName.Contains("Leather"))
                {
                    p.DashStyle = DashStyle.Dash;
                    g.DrawLine(p, -6, -26, -6, -4);
                    g.DrawLine(p, 6, -26, 6, -4);
                }
                else if (kindName.Contains("Ring"))
                {
                    for (float y = -24; y < -3; y += 4)
                        for (float x = -12 + (((int)(y / 4)) % 2 == 0 ? 0 : 2); x < 13; x += 4)
                            g.DrawEllipse(p, x - 1.4f, y - 1.4f, 2.8f, 2.8f);
                }
                else if (kindName.Contains("Scale"))
                {
                    for (float y = -26; y < -3; y += 3.5f)
                        for (float x = -13 + (((int)(y / 3.5f)) % 2 == 0 ? 0 : 2); x < 13; x += 4)
                            g.DrawArc(p, x - 2, y - 1, 4, 4, 0, 180);
                }
                else if (kindName.Contains("Chain"))
                {
                    for (float k = -40; k < 40; k += 3)
                    {
                        g.DrawLine(p, k, -30, k + 30, 0);
                        g.DrawLine(p, k, -30, k - 30, 0);
                    }
                }
                else if (kindName.Contains("Banded"))
                {
                    using (Brush b = new SolidBrush(line))
                        for (float y = -23; y < -4; y += 6) g.FillRectangle(b, -14, y, 28, 2.2f);
                }
                else
                {
                    Line(g, hi, 2.2f, new PointF(0, -27), new PointF(0, -4));   // 板金の稜線
                    Line(g, hi, 1.2f, new PointF(-8, -24), new PointF(-7, -8));
                }
            }
            g.Restore(st);
            using (Pen p = MakePen(line, 1.2f)) g.DrawPolygon(p, shape);
            using (Pen p = MakePen(line, 1.4f)) g.DrawArc(p, -6, -31, 12, 7, 0, 180);   // 首まわり
        }
    }

    // 生き物の死体: その生き物が倒れた姿を小さく描く
    class CorpseFig : Figure
    {
        readonly Figure inner;
        public CorpseFig(Entity creature) { inner = EnemyDesigns.Create(creature, 0); height = 0.3f; }
        public override float Top { get { return -20f; } }
        public override float CenterY { get { return -6f; } }
        public override float HalfWidth { get { return 28f; } }

        protected override void Draw(Graphics g, Anim a)
        {
            GraphicsState st = g.Save();
            g.ScaleTransform(0.55f, 0.55f);
            inner.Render(g, new Anim { time = a.time, dir = a.dir, fall = 1, recoil = 1, alpha = a.alpha });
            g.Restore(st);
        }
    }

    // モーリュの根: 黒い根に乳白色の花（『オデュッセイア』第10歌）
    // イーノーのヴェール: ゆるやかに波打つ、白く透ける布
    class VeilFig : Figure
    {
        // 壺絵（黒像式）: VaseItems で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseItems.Veil(c, a); }
        public VeilFig() { height = 0.3f; }
        public override float Top { get { return -26f; } }
        public override float CenterY { get { return -12f; } }
        public override float HalfWidth { get { return 14f; } }

        protected override void Draw(Graphics g, Anim a)
        {
            float t = a.time * 2.2f;
            PointF[] top = new PointF[7], bottom = new PointF[7];
            for (int i = 0; i < 7; i++)
            {
                float x = -13 + i * 26f / 6f;
                top[i] = new PointF(x, -22 + (float)Math.Sin(t + i * 0.9f) * 2.5f);
                bottom[i] = new PointF(x, -2 + (float)Math.Sin(t + i * 0.9f + 1.2f) * 1.5f);
            }
            PointF[] cloth = new PointF[14];
            for (int i = 0; i < 7; i++) { cloth[i] = top[i]; cloth[13 - i] = bottom[i]; }
            using (Brush b = new SolidBrush(Color.FromArgb((int)(150 * a.alpha), 235, 245, 255))) g.FillPolygon(b, cloth);
            Color edge = Tone(Color.FromArgb(150, 200, 235), a);
            for (int i = 0; i < 6; i++) Line(g, edge, 1.2f, top[i], top[i + 1]);
            // 布のひだ
            for (int i = 1; i < 6; i += 2) Line(g, Tone(Color.FromArgb(200, 225, 245), a), 0.8f, top[i], bottom[i]);
        }
    }

    // 木材（筏の材料）: 枝を払った丸太
    class TimberFig : Figure
    {
        // 壺絵（黒像式）: VaseItems で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseItems.Timber(c, a); }
        public TimberFig() { height = 0.2f; }
        public override float Top { get { return -15f; } }
        public override float CenterY { get { return -7f; } }
        public override float HalfWidth { get { return 21f; } }

        protected override void Draw(Graphics g, Anim a)
        {
            Color bark = Tone(Color.FromArgb(140, 95, 55), a), dark = Tone(Color.FromArgb(90, 58, 32), a), cut = Tone(Color.FromArgb(220, 185, 130), a);
            Line(g, dark, 13f, new PointF(-13, -7), new PointF(13, -7));
            Line(g, bark, 11f, new PointF(-13, -7), new PointF(13, -7));
            Line(g, dark, 1f, new PointF(-12, -9), new PointF(6, -9));
            Line(g, dark, 1f, new PointF(-6, -5), new PointF(9, -5));
            Line(g, bark, 3f, new PointF(-5, -12), new PointF(-8, -16));
            using (Brush b = new SolidBrush(cut)) g.FillEllipse(b, 11, -13, 8, 12);
            using (Pen p = MakePen(dark, 0.9f)) { g.DrawEllipse(p, 11, -13, 8, 12); g.DrawEllipse(p, 13, -10, 4, 6); }
        }
    }

    // 帆布（筏の材料）: たたんで縄をかけた白い布
    class SailClothFig : Figure
    {
        // 壺絵（黒像式）: VaseItems で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseItems.SailCloth(c, a); }
        public SailClothFig() { height = 0.25f; }
        public override float Top { get { return -20f; } }
        public override float CenterY { get { return -9f; } }
        public override float HalfWidth { get { return 17f; } }

        protected override void Draw(Graphics g, Anim a)
        {
            Color cloth = Tone(Color.FromArgb(238, 233, 218), a), fold = Tone(Color.FromArgb(180, 172, 150), a), rope = Tone(Color.FromArgb(150, 110, 60), a);
            Poly(g, cloth, new PointF(-15, 0), new PointF(-16, -13), new PointF(-9, -18), new PointF(10, -18), new PointF(16, -12), new PointF(15, 0));
            for (int i = 1; i <= 3; i++) Line(g, fold, 1f, new PointF(-15, -i * 4), new PointF(15, -i * 4));
            Line(g, rope, 2f, new PointF(-5, -18), new PointF(-5, 0));
            Line(g, rope, 2f, new PointF(6, -18), new PointF(6, 0));
        }
    }

    // アンブロシア（神々の食べ物）: 金の杯に盛った、光る実
    class AmbrosiaFig : Figure
    {
        // 壺絵（黒像式）: VaseItems で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseItems.Ambrosia(c, a); }
        public AmbrosiaFig() { height = 0.3f; }
        public override float Top { get { return -26f; } }
        public override float CenterY { get { return -13f; } }
        public override float HalfWidth { get { return 12f; } }

        protected override void Draw(Graphics g, Anim a)
        {
            Color gold = Tone(Color.FromArgb(230, 185, 70), a), food = Tone(Color.FromArgb(255, 240, 190), a);
            float glow = (float)Math.Sin(a.time * 2.5f) * 0.6f;
            for (int i = 0; i < 6; i++) { PointF d = Dir(i * 1.047f + a.time * 0.4f, 1); Line(g, Tone(Color.FromArgb(255, 245, 200), a), 1f, new PointF(d.X * 9, -17 + d.Y * 8), new PointF(d.X * (12 + glow), -17 + d.Y * (11 + glow))); }
            Circle(g, food, new PointF(-4, -16), 3.8f); Circle(g, food, new PointF(4, -16), 3.8f); Circle(g, food, new PointF(0, -20), 3.8f);
            Poly(g, gold, new PointF(-11, -15), new PointF(11, -15), new PointF(6, -7), new PointF(-6, -7));
            Line(g, gold, 2.4f, new PointF(0, -8), new PointF(0, -2));
            Line(g, gold, 2.6f, new PointF(-6, -1), new PointF(6, -1));
        }
    }

    // デーモドコスの竪琴: 亀の甲羅の胴に、曲がった2本の腕と横木、5本の弦
    class LyreFig : Figure
    {
        // 壺絵（黒像式）: VaseItems で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseItems.Lyre(c, a); }
        public LyreFig() { height = 0.35f; }
        public override float Top { get { return -31f; } }
        public override float CenterY { get { return -15f; } }
        public override float HalfWidth { get { return 13f; } }
        protected override void Draw(Graphics g, Anim a) { Paint(g, a); }

        internal static void Paint(Graphics g, Anim a)
        {
            Color wood = Tone(Color.FromArgb(215, 170, 70), a), shell = Tone(Color.FromArgb(120, 80, 45), a), str = Tone(Color.FromArgb(250, 245, 225), a);
            using (Pen p = MakePen(wood, 3f))
                foreach (int d in new[] { -1, 1 }) g.DrawBezier(p, d * 6, -9, d * 14, -16, d * 12, -24, d * 7, -30);
            Line(g, wood, 3f, new PointF(-11, -27), new PointF(11, -27));
            using (Brush b = new SolidBrush(shell)) g.FillEllipse(b, -9, -13, 18, 13);
            for (int i = -2; i <= 2; i++) Line(g, str, 0.9f, new PointF(i * 2.2f, -5), new PointF(i * 2.6f + (float)Math.Sin(a.time * 14 + i) * 0.3f, -27));
        }
    }

    // パイエーケス人の船（9階の >）: 目を描いた黒い船、反り返った船尾、縞の帆、櫂。壺絵のときは色だけを変えて、同じ形を描く
    class ShipFig : Figure
    {
        public ShipFig() { height = 1.2f; }
        public override float Top { get { return -112f; } }
        public override float CenterY { get { return -50f; } }
        public override float HalfWidth { get { return 78f; } }

        protected override void Draw(Graphics g, Anim a)
        {
            bool vz = VaseArt.Enabled;
            Color hull = Tone(vz ? VaseArt.InkG : Color.FromArgb(66, 46, 38), a), line = Tone(vz ? VaseArt.ClayG : Color.FromArgb(190, 150, 90), a);
            Color sail = Tone(vz ? VaseArt.WhiteG : Color.FromArgb(238, 230, 210), a), stripe = Tone(vz ? VaseArt.RedG : Color.FromArgb(150, 60, 120), a);
            if (a.stone)        // ポセイドンの怒りで石に変わった（船旅の場面）。揺れも止まる
            {
                a = new Anim { alpha = a.alpha };
                hull = Tone(vz ? Color.FromArgb(96, 84, 74) : Color.FromArgb(120, 122, 122), a); sail = Tone(vz ? Color.FromArgb(160, 146, 130) : Color.FromArgb(158, 160, 158), a); line = stripe = Tone(vz ? Color.FromArgb(70, 60, 52) : Color.FromArgb(92, 94, 95), a);
            }
            Color sea = Tone(vz ? VaseArt.InkG : Color.FromArgb(120, 175, 215), a);
            float bob = (float)Math.Sin(a.time * 1.3f) * 1.6f, puff = (float)Math.Sin(a.time * 1.1f) * 2f;
            GraphicsState st = g.Save();
            g.TranslateTransform(0, bob);
            // 帆柱と綱
            Line(g, hull, 3.4f, new PointF(2, -20), new PointF(2, -108));
            Line(g, hull, 2.6f, new PointF(-34, -98), new PointF(38, -98));
            Line(g, hull, 1.1f, new PointF(2, -107), new PointF(-62, -36));
            Line(g, hull, 1.1f, new PointF(2, -107), new PointF(64, -30));
            // 帆（少しふくらむ）
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddLine(-32, -97, 36, -97);
                p.AddBezier(36, -97, 44 + puff, -80, 44 + puff, -60, 34, -44);
                p.AddBezier(34, -44, 10, -38 + puff, -14, -38 + puff, -30, -44);
                p.AddBezier(-30, -44, -22 + puff, -60, -22 + puff, -80, -32, -97);
                p.CloseFigure();
                using (Brush b = new SolidBrush(sail)) g.FillPath(b, p);
                using (Pen pen = MakePen(hull, 1.6f)) g.DrawPath(pen, p);
            }
            for (int i = 0; i < 3; i++) Line(g, stripe, 3f, new PointF(-14 + i * 18, -94), new PointF(-9 + i * 18 + puff * 0.5f, -46));
            // 櫂
            for (int i = 0; i < 6; i++) Line(g, hull, 2f, new PointF(-36 + i * 13, -14), new PointF(-46 + i * 13 + (float)Math.Sin(a.time * 1.3f) * 2, 6));
            // 船体: 左が船尾（高く巻く）、右がへさき
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddBezier(-58, -58, -80, -52, -74, -22, -52, -4);
                p.AddLine(-52, -4, 56, -4);
                p.AddBezier(56, -4, 70, -10, 74, -24, 72, -44);
                p.AddBezier(72, -44, 64, -28, 52, -22, 38, -22);
                p.AddLine(38, -22, -42, -22);
                p.AddBezier(-42, -22, -62, -26, -66, -44, -58, -58);
                p.CloseFigure();
                using (Pen pen = MakePen(vz ? VaseArt.ClayG : Darken(hull, 0.6f), 2f)) g.DrawPath(pen, p);
                using (Brush b = new SolidBrush(hull)) g.FillPath(b, p);
            }
            Line(g, line, 1.4f, new PointF(-54, -14), new PointF(58, -14));
            Circle(g, sail, new PointF(56, -19), 4.4f); Circle(g, hull, new PointF(57, -19), 2.1f);     // へさきの目
            g.Restore(st);
            // 足元の波
            using (Pen p = MakePen(sea, vz ? 2.4f : 2f))
                for (int i = -5; i < 6; i++) g.DrawArc(p, i * 15 - 7.5f + (float)Math.Sin(a.time + i) * 1.5f, 0, 15, 8, 190, 160);
        }
    }

    // 川の口（8階の海の向こう）: 岸に横たえた水がめから、水が海へ流れ出る（古代ギリシャの絵で、川の神が持つ水がめ）
    class ShoreFig : Figure
    {
        // 壺絵（黒像式）: VaseItems で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseItems.Shore(c, a); }
        public ShoreFig() { height = 0.8f; }
        public override float Top { get { return -70f; } }
        public override float CenterY { get { return -30f; } }
        public override float HalfWidth { get { return 80f; } }

        // 流れ落ちる水の中の位置（どちらの絵でも使う）。s: 0＝沖の側の縁、1＝岸の側の縁。t: 0＝水がめの口、1＝海
        internal static PointF Water(float s, float t)
        {
            float u = 1 - t, a = u * u * u, b = 3 * u * u * t, c = 3 * u * t * t, d = t * t * t;
            float x0 = 2 * a - 22 * b - 26 * c - 44 * d, y0 = -44 * a - 42 * b - 20 * c + 5 * d;
            float x1 = 4 * a - 4 * b - 6 * c - 4 * d, y1 = -32 * a - 26 * b - 14 * c + 5 * d;
            return new PointF(x0 + (x1 - x0) * s, y0 + (y1 - y0) * s);
        }

        // 水の線 i が、今どこまで流れ落ちたか（0〜1）と、どの筋を流れるか
        internal static float Flow(int i, Anim a) { return (a.time * 0.7f + i * 0.375f) % 1f; }
        internal static float Lane(int i) { return 0.14f + i % 4 * 0.24f; }

        protected override void Draw(Graphics g, Anim a)
        {
            Color hill = Tone(Color.FromArgb(86, 128, 70), a), reed = Tone(Color.FromArgb(180, 180, 90), a), leaf = Tone(Color.FromArgb(60, 104, 56), a);
            Color water = Tone(Color.FromArgb(120, 180, 225), a), foam = Tone(Color.FromArgb(225, 240, 250), a);
            Color jar = Tone(Color.FromArgb(190, 110, 62), a), band = Tone(Color.FromArgb(120, 56, 36), a), dark = Tone(Color.FromArgb(70, 36, 26), a);
            Poly(g, hill, new PointF(-26, 5), new PointF(-16, -14), new PointF(4, -24), new PointF(40, -28), new PointF(80, -26), new PointF(80, 5));
            Line(g, Tone(Color.FromArgb(110, 78, 48), a), 3f, new PointF(68, -26), new PointF(68, -42));
            foreach (PointF q in new[] { new PointF(60, -45), new PointF(75, -45), new PointF(67, -51) }) Circle(g, leaf, q, 8f);
            PointF[] fall = new PointF[26];
            for (int i = 0; i <= 12; i++) { fall[i] = Water(0, i / 12f); fall[25 - i] = Water(1, i / 12f); }
            Poly(g, water, fall);
            for (int i = 0; i < 8; i++)
            {
                float t = Flow(i, a), s = Lane(i);
                Line(g, foam, 1.4f, Water(s, t), Water(s, Math.Min(1, t + 0.09f)));
                Line(g, foam, 1.4f, Water(s, Math.Min(1, t + 0.09f)), Water(s, Math.Min(1, t + 0.18f)));
            }
            for (int i = 0; i < 5; i++) Circle(g, foam, new PointF(-46 + i * 10, 2 - (float)Math.Abs(Math.Sin(a.time * 4 + i * 1.7f)) * 5), 2.8f);
            // 水がめ（少し口を下げて横たえる）
            GraphicsState st = g.Save();
            g.TranslateTransform(4, -38);
            g.RotateTransform(-8);
            Poly(g, jar, new PointF(37, -6), new PointF(45, -9), new PointF(45, 9), new PointF(37, 6));
            Poly(g, jar, new PointF(8, -7), new PointF(-2, -9), new PointF(-2, 9), new PointF(8, 7));
            using (Brush b = new SolidBrush(jar)) g.FillEllipse(b, 4, -14, 36, 28);
            using (Brush b = new SolidBrush(dark)) g.FillEllipse(b, -5, -10, 6, 20);
            using (Brush b = new SolidBrush(water)) g.FillEllipse(b, -4, -6, 4, 15);
            Line(g, band, 2.4f, new PointF(14, -11), new PointF(14, 11));
            Line(g, band, 2.4f, new PointF(31, -10), new PointF(31, 10));
            g.Restore(st);
            for (int i = 0; i < 5; i++)
            {
                float x = 22 + i * 6, sway = (float)Math.Sin(a.time * 1.5f + i) * 2;
                Line(g, reed, 1.8f, new PointF(x, 4), new PointF(x + sway, -20 - i % 3 * 5));
            }
        }
    }

    class MolyFig : Figure
    {
        // 壺絵（黒像式）: VaseItems で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseItems.Moly(c, a); }
        public MolyFig() { height = 0.3f; }
        public override float Top { get { return -30f; } }
        public override float CenterY { get { return -14f; } }
        public override float HalfWidth { get { return 10f; } }

        protected override void Draw(Graphics g, Anim a)
        {
            Color root = Tone(Color.FromArgb(35, 30, 30), a);
            using (Brush b = new SolidBrush(root)) g.FillEllipse(b, -5, -7, 10, 6);
            Line(g, root, 1.2f, new PointF(-3, -3), new PointF(-9, 0));
            Line(g, root, 1.2f, new PointF(2, -3), new PointF(8, 1));
            Line(g, root, 1f, new PointF(0, -2), new PointF(1, 1));
            Color stem = Tone(Color.FromArgb(80, 135, 70), a);
            Line(g, stem, 1.5f, new PointF(0, -6), new PointF(1, -22));
            Poly(g, stem, new PointF(0, -12), new PointF(-8, -16), new PointF(-1, -15));
            Poly(g, stem, new PointF(1, -16), new PointF(8, -20), new PointF(1, -19));
            PointF fc = new PointF(1, -24);
            float sway = (float)Math.Sin(a.time * 2) * 0.8f;
            fc = new PointF(fc.X + sway, fc.Y);
            Color petal = Tone(Color.FromArgb(250, 248, 235), a);
            for (int i = 0; i < 5; i++) Circle(g, petal, Add(fc, Dir(i * 1.2566f, 3f)), 2.6f);
            Circle(g, Tone(Color.FromArgb(240, 210, 90), a), fc, 1.6f);
        }
    }

    // ロートスの実: 地図では食べ物と同じ % だが、絵では本来の姿（蜜色の実のついた枝）で描く
    class LotusFig : Figure
    {
        // 壺絵（黒像式）: VaseItems で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseItems.Lotus(c, a); }
        public LotusFig() { height = 0.3f; }
        public override float Top { get { return -26f; } }
        public override float CenterY { get { return -12f; } }
        public override float HalfWidth { get { return 11f; } }

        protected override void Draw(Graphics g, Anim a)
        {
            Color twig = Tone(Color.FromArgb(110, 80, 50), a);
            Line(g, twig, 1.8f, new PointF(-9, -1), new PointF(8, -18));
            Color leaf = Tone(Color.FromArgb(90, 150, 70), a);
            Poly(g, leaf, new PointF(-2, -8), new PointF(-10, -14), new PointF(-3, -12));
            Poly(g, leaf, new PointF(4, -14), new PointF(4, -24), new PointF(7, -16));
            Color fruit = Tone(Color.FromArgb(235, 165, 60), a);
            float glow = (float)Math.Sin(a.time * 2) * 0.4f;
            Circle(g, fruit, new PointF(-4, -4), 3.6f + glow);
            Circle(g, fruit, new PointF(3, -9), 3.4f + glow);
            Circle(g, fruit, new PointF(8, -17), 3f + glow);
            Circle(g, Tone(Color.FromArgb(255, 230, 170), a), new PointF(-5, -5), 1.1f);
        }
    }

    // ================================================================
    // 祭壇・落とし穴・階段・岩の壁（Entity ではないものも含む）
    // ================================================================

    // 祭壇: 石の台座。空なら灰色のくぼみ、嵌め込み済みなら宝石の色に光る
    class AltarFig : Figure
    {
        // 壺絵（黒像式）: VaseItems で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseItems.Altar(c, a, altar); }
        readonly Altar altar;
        public AltarFig(Altar altar) { this.altar = altar; height = 0.36f; }
        public override float Top { get { return -36f; } }
        public override float CenterY { get { return -20f; } }
        public override float HalfWidth { get { return 19f; } }

        protected override void Draw(Graphics g, Anim a)
        {
            using (Brush b = new SolidBrush(Tone(Color.FromArgb(115, 110, 105), a))) g.FillRectangle(b, -17, -6, 34, 6);
            using (Brush b = new SolidBrush(Tone(Color.FromArgb(140, 135, 128), a))) g.FillRectangle(b, -10, -28, 20, 22);
            using (Pen p = MakePen(Tone(Color.FromArgb(110, 105, 100), a), 0.8f))
            {
                g.DrawLine(p, -5, -27, -5, -7);
                g.DrawLine(p, 5, -27, 5, -7);
            }
            using (Brush b = new SolidBrush(Tone(Color.FromArgb(165, 160, 152), a))) g.FillRectangle(b, -19, -34, 38, 6);

            PointF sock = new PointF(0, -18);
            bool embedded = altar != null && altar.embeddedGem != null && !a.before;
            if (embedded)
            {
                Color gc = altar.embeddedGem.DisplayColor;
                float pulse = 0.7f + 0.3f * (float)Math.Sin(a.time * 3);
                Circle(g, Color.FromArgb((int)(120 * pulse * a.alpha), gc), sock, 8f);
                Circle(g, Tone(gc, a), sock, 4.5f);
                Circle(g, Color.FromArgb((int)(200 * a.alpha), 255, 255, 255), new PointF(sock.X - 1.5f, sock.Y - 1.5f), 1.2f);
            }
            else
            {
                Circle(g, Tone(Color.FromArgb(55, 52, 50), a), sock, 4.5f);
            }
        }
    }

    // 落とし穴: 地面に開いた黒い穴
    class PitFig : Figure
    {
        // 壺絵（黒像式）: VaseItems で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseItems.Pit(c, a); }
        public PitFig() { height = 0.15f; }
        public override float Top { get { return -12f; } }
        public override float CenterY { get { return -3f; } }
        public override float HalfWidth { get { return 30f; } }

        protected override void Draw(Graphics g, Anim a)
        {
            using (Brush b = new SolidBrush(Tone(Color.FromArgb(62, 54, 46), a))) g.FillEllipse(b, -30, -8, 60, 14);
            using (GraphicsPath hole = new GraphicsPath())
            {
                hole.AddEllipse(-25, -6.5f, 50, 11);
                using (PathGradientBrush b = new PathGradientBrush(hole))
                {
                    b.CenterColor = Color.FromArgb((int)(255 * a.alpha), 0, 0, 0);
                    b.SurroundColors = new[] { Tone(Color.FromArgb(35, 30, 26), a) };
                    g.FillPath(b, hole);
                }
            }
            Color stone = Tone(Color.FromArgb(120, 115, 108), a);
            float[] xs = { -27, -18, -6, 8, 19, 27 };
            for (int i = 0; i < xs.Length; i++)
                using (Brush b = new SolidBrush(stone)) g.FillEllipse(b, xs[i] - 3, (i % 2 == 0 ? -8 : 3) - 1.5f, 6, 3.5f);
        }
    }

    // カリュブディス: 海面で回転する渦
    class CharybdisFig : Figure
    {
        // 壺絵（黒像式）: VaseItems で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseItems.Charybdis(c, a); }
        public CharybdisFig() { height = 0.2f; }
        public override float Top { get { return -14f; } }
        public override float CenterY { get { return -3f; } }
        public override float HalfWidth { get { return 38f; } }

        protected override void Draw(Graphics g, Anim a)
        {
            using (Brush b = new SolidBrush(Tone(Color.FromArgb(20, 62, 105), a))) g.FillEllipse(b, -38, -10, 76, 18);
            for (int arm = 0; arm < 3; arm++)
            {
                PointF[] pts = new PointF[16];
                for (int i = 0; i < pts.Length; i++)
                {
                    float r = 34 - i * 2.1f;
                    double th = arm * 2 * Math.PI / 3 + r * 0.18 + a.time * 3;
                    pts[i] = new PointF((float)Math.Cos(th) * r, -1 + (float)Math.Sin(th) * r * 0.24f);
                }
                using (Pen p = MakePen(Tone(Color.FromArgb(190, 170, 215, 245), a), 1.5f)) g.DrawCurve(p, pts);
            }
            using (Brush b = new SolidBrush(Tone(Color.FromArgb(5, 10, 20), a))) g.FillEllipse(b, -7, -3.5f, 14, 5);
            for (int i = 0; i < 8; i++)
            {
                double th = i * 0.785 - a.time * 2;
                Circle(g, Tone(Color.FromArgb(200, 240, 250, 255), a), new PointF((float)Math.Cos(th) * 36, -1 + (float)Math.Sin(th) * 8.5f), 1.3f);
            }
        }
    }

    // 階段（待機画面の背景）。下り階段は暗い入口へ続く段、上り階段は明るい出口へ登る段
    class StairFig : Figure
    {
        // 壺絵（黒像式）: VaseItems で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseItems.Stair(c, a, down); }
        readonly bool down;
        public StairFig(bool down) { this.down = down; height = 0.8f; }
        public override float Top { get { return -80f; } }
        public override float CenterY { get { return -40f; } }
        public override float HalfWidth { get { return 30f; } }

        protected override void Draw(Graphics g, Anim a)
        {
            Color stone = Tone(Color.FromArgb(100, 95, 100), a);
            Color stoneHi = Tone(Color.FromArgb(150, 145, 150), a);
            if (down)
            {
                using (Brush b = new SolidBrush(stone)) g.FillRectangle(b, -28, -70, 56, 70);
                using (Brush b = new SolidBrush(stone)) g.FillPie(b, -28, -92, 56, 44, 180, 180);
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(-20, -80, 40, 80),
                           Tone(Color.FromArgb(40, 38, 45), a), Tone(Color.FromArgb(0, 0, 0), a), 90f))
                {
                    g.FillRectangle(b, -20, -64, 40, 64);
                    g.FillPie(b, -20, -80, 40, 32, 180, 180);
                }
                for (int i = 0; i < 6; i++)
                {
                    float y = -4 - i * 7, w = 19 - i * 2.2f;
                    Line(g, Color.FromArgb((int)((170 - i * 25) * a.alpha), 150, 145, 150), 1.5f, new PointF(-w, y), new PointF(w, y));
                }
            }
            else
            {
                PointF[] steps = new PointF[16];
                int k = 0;
                steps[k++] = new PointF(-30, 0);
                for (int i = 0; i < 7; i++)
                {
                    steps[k++] = new PointF(-30 + i * 8, -(i + 1) * 10);
                    steps[k++] = new PointF(-22 + i * 8, -(i + 1) * 10);
                }
                steps[k++] = new PointF(30, 0);
                Poly(g, stone, steps);
                for (int i = 0; i < 7; i++)
                    Line(g, stoneHi, 1.5f, new PointF(-30 + i * 8, -(i + 1) * 10), new PointF(-22 + i * 8, -(i + 1) * 10));
                using (Brush b = new SolidBrush(Tone(Color.FromArgb(230, 222, 185), a))) g.FillRectangle(b, 22, -92, 12, 22);
            }
        }
    }

    // 岩の壁（Dwarf の壁掘り）。Anim.strike をひびの量、Anim.fall を崩れる量として使う
    class WallFig : Figure
    {
        // 壺絵（黒像式）: VaseItems で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseItems.Wall(c, a); }
        internal override bool VaseTintOnFall { get { return false; } }
        public WallFig() { height = 0.95f; }
        public override float Top { get { return -95f; } }
        public override float CenterY { get { return -45f; } }
        public override float HalfWidth { get { return 24f; } }
        protected override bool CustomDeath { get { return true; } }

        protected override void Draw(Graphics g, Anim a)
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
                    int v = (k * 37) % 25;
                    Color c = Tone(Color.FromArgb(100 + v, 92 + v, 84 + v), a);
                    GraphicsState st = g.Save();
                    if (crumble > 0)
                    {
                        // 崩れた石は地面へ落ちて散らばる
                        float ty = Lerp(0, -y - 6 - (k % 3) * 3, crumble);
                        float tx = ((k % 5) - 2) * 7 * crumble;
                        g.TranslateTransform(bx + bw / 2 + tx, y + 6 + ty);
                        g.RotateTransform(((k % 7) - 3) * 15 * crumble);
                        g.TranslateTransform(-(bx + bw / 2), -(y + 6));
                    }
                    using (Brush b = new SolidBrush(c)) g.FillRectangle(b, bx, y, bw, 12);
                    using (Pen p = MakePen(Tone(Color.FromArgb(60, 55, 50), a), 0.8f)) g.DrawRectangle(p, bx, y, bw, 12);
                    g.Restore(st);
                }
            }
            // ひび（叩かれた側＝前面から広がる）
            if (a.strike > 0 && crumble < 0.3f)
            {
                Color crack = Tone(Color.FromArgb(30, 25, 20), a);
                int n = (int)Math.Ceiling(a.strike * 4);
                for (int i = 0; i < n; i++)
                {
                    float cy = -30 - i * 13;
                    Lines(g, crack, 1.2f, new PointF(24, cy), new PointF(16, cy - 5), new PointF(10, cy + 3), new PointF(3, cy - 4));
                }
            }
        }
    }
}
