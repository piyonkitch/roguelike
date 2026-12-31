/*
Copyright(c) 2015, 2026, piyonkitch<kazuo.horikawa.ko@gmail.com>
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
using static Maze.VaseMan;

namespace Maze
{
    //
    // 戦闘ビューの、10階（イタケー）の絵: 女神と屋敷の人たち、求婚者、仲間になる2人、老犬アルゴス、武具・斧・寝台。
    // 人物は棒人間と壺絵（Humanoid.Vase）の両方。物は1つの描き方で、壺絵のときは色だけを変える（ShipFig と同じ）
    //
    static class IthacaDesigns
    {
        public static Figure Create(Ithacan p)
        {
            switch (p.role)
            {
                case Ithacan.Role.Argos: return new ArgosFig(p);
                case Ithacan.Role.Eumaeus: return new HerdsmanFig();
                case Ithacan.Role.Telemachus: return new PrinceFig();
                default: return new IthacaWomanFig(p.role);
            }
        }
    }

    // 女神アテーナー（兜・槍・アイギス）、ペーネロペー（白いふちのベール）、乳母エウリュクレイア（白髪、杖）
    class IthacaWomanFig : RobedFig
    {
        internal override VaseLook Vase
        {
            get
            {
                VaseLook v = new VaseLook { head = VaseHead.Woman, white = true, robe = true, fall = VaseFall.Squash };
                if (role == Ithacan.Role.Athena) v.athena = true;
                else { v.veil = true; v.trim = role == Ithacan.Role.Penelope ? 2 : 1; }
                return v;
            }
        }
        readonly Ithacan.Role role;

        public IthacaWomanFig(Ithacan.Role role)
        {
            this.role = role;
            defaultWeapon = role == Ithacan.Role.Athena ? WeaponKind.Spear : role == Ithacan.Role.Eurycleia ? WeaponKind.Staff : WeaponKind.None;
            if (role == Ithacan.Role.Athena) { height = 1.08f; robe = Color.FromArgb(225, 225, 210); hair = Color.FromArgb(150, 105, 50); }
            else if (role == Ithacan.Role.Penelope) { robe = Color.FromArgb(110, 70, 150); hair = Color.FromArgb(95, 60, 35); }
            else { height = 0.88f; robe = Color.FromArgb(105, 100, 95); hair = Color.Gainsboro; leanBias = 0.16f; }
            color = skin;
        }

        protected override void DrawBehind(Graphics g, Rig r, Anim a)
        {
            if (role == Ithacan.Role.Athena) return;
            // 頭からかぶって背に流した布
            PointF h = r.head; float R = r.headR;
            Poly(g, Tone(role == Ithacan.Role.Penelope ? Color.FromArgb(235, 230, 240) : Color.FromArgb(150, 145, 138), a),
                new PointF(h.X + R * 0.4f, h.Y - R * 1.15f), new PointF(h.X - R * 0.6f, h.Y - R * 1.3f), new PointF(h.X - R * 1.4f, h.Y),
                new PointF(r.shoulder.X - 13 * height, r.shoulder.Y + 6), new PointF(r.hip.X - 17 * height, r.hip.Y + 6), new PointF(r.hip.X, r.hip.Y), new PointF(r.shoulder.X + 4, r.shoulder.Y));
        }

        protected override void DrawHead(Graphics g, Rig r, Anim a, Color c, float w)
        {
            PointF h = r.head; float R = r.headR;
            Circle(g, Tone(skin, a), h, R);
            using (Brush b = new SolidBrush(Tone(hair, a))) g.FillPie(b, h.X - R * 1.05f, h.Y - R * 1.1f, R * 2.1f, R * 1.9f, 170, 200);
            Circle(g, Tone(Color.FromArgb(60, 45, 40), a), new PointF(h.X + R * 0.5f, h.Y - R * 0.05f), R * 0.14f);
            Line(g, Tone(Color.FromArgb(200, 80, 90), a), 1.3f, new PointF(h.X + R * 0.5f, h.Y + R * 0.5f), new PointF(h.X + R * 0.85f, h.Y + R * 0.45f));
            if (role != Ithacan.Role.Athena) return;
            // 額に上げた青銅の兜と、赤い飾り
            using (Pen p = MakePen(Tone(Color.FromArgb(190, 50, 50), a), 5f)) g.DrawBezier(p, h.X + R * 0.6f, h.Y - R * 1.7f, h.X - R * 0.3f, h.Y - R * 2.6f, h.X - R * 1.8f, h.Y - R * 1.9f, h.X - R * 2.0f, h.Y + R * 0.4f);
            using (Brush b = new SolidBrush(Tone(Color.FromArgb(220, 180, 80), a))) g.FillPie(b, h.X - R * 1.15f, h.Y - R * 1.3f, R * 2.3f, R * 2.1f, 175, 180);
        }

        protected override void DrawFront(Graphics g, Rig r, Anim a, Color c, float w)
        {
            if (role != Ithacan.Role.Athena) return;
            // アイギス: 金のうろこの胸当て
            Color gold = Tone(Color.FromArgb(214, 172, 70), a), dark = Tone(Color.FromArgb(120, 88, 30), a);
            PointF s = r.shoulder, m = Mid(r.shoulder, r.hip, 0.6f);
            Poly(g, gold, new PointF(s.X - 9, s.Y), new PointF(s.X + 9, s.Y), new PointF(m.X + 9, m.Y), new PointF(m.X, m.Y + 5), new PointF(m.X - 9, m.Y));
            for (int i = 0; i < 6; i++) Circle(g, dark, new PointF(m.X - 6 + i % 3 * 6, m.Y - 4 - i / 3 * 7), 1.2f);
            Lines(g, c, w, r.shoulder, r.rElbow, r.rHand);
        }
    }

    // 息子テーレマコス: 若者。赤いふちの白い布
    class PrinceFig : Humanoid
    {
        internal override VaseLook Vase { get { return new VaseLook { trim = 1, mantle = true }; } }
        public PrinceFig() { height = 0.96f; color = Color.FromArgb(225, 170, 120); defaultWeapon = WeaponKind.LongSword; }

        protected override void DrawTorso(Graphics g, Rig r, Anim a, Color c, float w)
        {
            base.DrawTorso(g, r, a, c, w);
            SuitorFig.Tunic(g, r, a, height, Color.FromArgb(235, 228, 210), Color.FromArgb(170, 50, 45));
        }

        protected override void DrawHead(Graphics g, Rig r, Anim a, Color c, float w)
        {
            SuitorFig.Face(g, r, a, c, Color.FromArgb(120, 75, 35), false);
            Line(g, Tone(Color.FromArgb(190, 50, 50), a), 2.2f, new PointF(r.head.X - r.headR, r.head.Y - r.headR * 0.4f), new PointF(r.head.X + r.headR * 0.9f, r.head.Y - r.headR * 0.5f));
        }
    }

    // 豚飼いエウマイオス: ひげと、毛皮の腰巻き
    class HerdsmanFig : Humanoid
    {
        internal override VaseLook Vase { get { return new VaseLook { beard = true, hide = true, trim = 0 }; } }
        public HerdsmanFig() { height = 0.94f; color = Color.FromArgb(205, 150, 105); defaultWeapon = WeaponKind.Staff; }

        protected override void DrawTorso(Graphics g, Rig r, Anim a, Color c, float w)
        {
            base.DrawTorso(g, r, a, c, w);
            SuitorFig.Tunic(g, r, a, height, Color.FromArgb(125, 92, 58), Color.FromArgb(85, 60, 38));
        }

        protected override void DrawHead(Graphics g, Rig r, Anim a, Color c, float w)
        {
            SuitorFig.Face(g, r, a, c, Color.FromArgb(130, 120, 110), true);
            PointF h = r.head; float R = r.headR;      // 羊の毛の帽子
            Poly(g, Tone(Color.FromArgb(150, 125, 90), a), new PointF(h.X - R * 1.1f, h.Y - R * 0.35f), new PointF(h.X - R * 0.5f, h.Y - R * 1.5f), new PointF(h.X + R * 0.4f, h.Y - R * 1.45f), new PointF(h.X + R * 1.05f, h.Y - R * 0.45f));
        }
    }

    // 求婚者: 宴の葉の冠をかぶり、上等な布をまとう。頭の2人はひげがあり、冠は金
    class SuitorFig : Humanoid
    {
        internal override VaseLook Vase { get { return new VaseLook { mantle = true, wreath = true, beard = leader, trim = leader ? 1 : 2 }; } }
        readonly bool leader, first;
        public SuitorFig(bool leader, bool first)
        {
            this.leader = leader; this.first = first;
            height = leader ? 1.04f : 0.98f;
            color = Color.FromArgb(222, 172, 128);
            defaultWeapon = WeaponKind.ShortSword;
        }

        // 膝までの衣（すその色の帯つき）
        internal static void Tunic(Graphics g, Rig r, Anim a, float H, Color cloth, Color rim)
        {
            PointF s = r.shoulder, h = r.hip;
            Poly(g, Tone(cloth, a), new PointF(s.X - 7 * H, s.Y + 1), new PointF(s.X + 7 * H, s.Y + 1), new PointF(h.X + 5 * H, h.Y - 4 * H), new PointF(h.X + 11 * H, h.Y + 12 * H), new PointF(h.X - 11 * H, h.Y + 12 * H), new PointF(h.X - 5 * H, h.Y - 4 * H));
            Line(g, Tone(rim, a), 2.4f * H, new PointF(h.X - 10 * H, h.Y + 11 * H), new PointF(h.X + 10 * H, h.Y + 11 * H));
        }

        internal static void Face(Graphics g, Rig r, Anim a, Color skin, Color hair, bool beard)
        {
            PointF h = r.head; float R = r.headR;
            Circle(g, skin, h, R);
            using (Brush b = new SolidBrush(Tone(hair, a))) g.FillPie(b, h.X - R * 1.05f, h.Y - R * 1.1f, R * 2.1f, R * 1.9f, 165, 200);
            Circle(g, Tone(Color.FromArgb(50, 35, 30), a), new PointF(h.X + R * 0.5f, h.Y - R * 0.05f), R * 0.15f);
            if (beard) Poly(g, Tone(hair, a), new PointF(h.X - R * 0.1f, h.Y + R * 0.4f), new PointF(h.X + R * 1.0f, h.Y + R * 0.35f), new PointF(h.X + R * 0.5f, h.Y + R * 1.6f));
        }

        protected override void DrawTorso(Graphics g, Rig r, Anim a, Color c, float w)
        {
            base.DrawTorso(g, r, a, c, w);
            Tunic(g, r, a, height, !leader ? Color.FromArgb(214, 122, 50) : first ? Color.FromArgb(150, 40, 60) : Color.FromArgb(90, 60, 140), leader ? Color.FromArgb(230, 190, 80) : Color.FromArgb(150, 75, 25));
        }

        protected override void DrawHead(Graphics g, Rig r, Anim a, Color c, float w)
        {
            Face(g, r, a, c, Color.FromArgb(70, 45, 30), leader);
            for (int i = 0; i < 6; i++) Circle(g, Tone(leader ? Color.FromArgb(235, 195, 70) : Color.FromArgb(90, 150, 70), a), Add(r.head, Dir(1.9f + i * 0.42f, r.headR)), r.headR * 0.26f);
        }
    }

    // 老いた犬アルゴス: 地面に伏せている。主人に会うとしっぽを振り、やがて目を閉じる（resting）
    class ArgosFig : Figure
    {
        internal override bool HasVase { get { return true; } }
        readonly Ithacan dog;
        public ArgosFig(Ithacan dog) { this.dog = dog; height = 0.4f; }
        public override float Top { get { return -30f; } }
        public override float CenterY { get { return -12f; } }
        public override float HalfWidth { get { return 38f; } }

        float Wag(Anim a) { return dog.resting ? 0 : (float)Math.Sin(a.time * 2.4f) * 4; }

        protected override void Draw(Graphics g, Anim a)
        {
            Color fur = Tone(Color.FromArgb(150, 140, 125), a), dark = Tone(Color.FromArgb(95, 86, 76), a);
            float br = (float)Math.Sin(a.time * 1.2f) * 0.7f, wag = Wag(a);
            using (Pen p = MakePen(fur, 5f)) g.DrawBezier(p, -26, -9, -38, -8, -44, -10 - wag * 0.5f, -48, -14 - wag);
            using (Brush b = new SolidBrush(fur)) g.FillEllipse(b, -32, -21 - br, 54, 21 + br);
            Lines(g, dark, 5f, new PointF(-22, -7), new PointF(-14, -3), new PointF(-4, -3));
            Lines(g, dark, 5f, new PointF(14, -8), new PointF(24, -3), new PointF(38, -3));
            using (Brush b = new SolidBrush(fur)) g.FillEllipse(b, 16, -23, 20, 15);
            Poly(g, fur, new PointF(30, -20), new PointF(46, -12), new PointF(45, -8), new PointF(30, -8));
            Poly(g, dark, new PointF(20, -22), new PointF(14, -10), new PointF(24, -13));        // 垂れた耳
            Circle(g, dark, new PointF(45, -11), 1.8f);
            if (dog.resting) Line(g, dark, 1.3f, new PointF(29, -15), new PointF(34, -14)); else Circle(g, dark, new PointF(31, -16), 1.5f);
        }

        internal override void PaintVase(SKCanvas c, Anim a)
        {
            SKColor Ink = VaseArt.Ink, Clay = VaseArt.Clay;
            float br = (float)Math.Sin(a.time * 1.2f) * 0.7f, wag = Wag(a);
            Bez(c, Clay, 7f, P(-26, -9), P(-38, -8), P(-44, -10 - wag * 0.5f), P(-48, -14 - wag));
            Bez(c, Ink, 4.6f, P(-26, -9), P(-38, -8), P(-44, -10 - wag * 0.5f), P(-48, -14 - wag));
            SKRect body = new SKRect(-32, -21 - br, 22, 0);
            c.DrawOval(body, VaseArt.Stroke(Clay, 2.4f)); c.DrawOval(body, VaseArt.Fill(Ink));
            for (int i = 0; i < 4; i++) Ln(c, Clay, 0.9f, P(-8 + i * 6, -17), P(-10 + i * 6, -8));       // やせたあばら
            OLimb(c, Ink, Clay, P(-22, -7), P(-6, -3), 7, 4.5f, 1f);
            OLimb(c, Ink, Clay, P(12, -8), P(38, -3), 6, 4.5f, 1f);
            SKRect head = new SKRect(16, -23, 36, -8);
            c.DrawOval(head, VaseArt.Stroke(Clay, 2.2f));
            OPoly(c, Ink, Clay, 1f, P(30, -20), P(46, -12), P(45, -8), P(30, -8));
            c.DrawOval(head, VaseArt.Fill(Ink));
            OPoly(c, Ink, Clay, 0.9f, P(21, -22), P(14, -9), P(25, -13));
            Ln(c, VaseArt.White, 1.1f, P(38, -9), P(45, -9.5f));                                          // 白くなった口もと
            if (dog.resting) Ln(c, Clay, 1.2f, P(29, -15.5f), P(34, -14.5f)); else Disc(c, Clay, P(31, -16), 1.6f);
        }
    }

    // 壁の武具: 横木に掛けた2本の槍と、丸い盾、うろこの鎧
    class ArmsRackFig : Figure
    {
        public ArmsRackFig() { height = 0.5f; }
        public override float Top { get { return -52f; } }
        public override float CenterY { get { return -26f; } }
        public override float HalfWidth { get { return 20f; } }

        protected override void Draw(Graphics g, Anim a)
        {
            bool vz = VaseArt.Enabled;
            Color wood = Tone(vz ? VaseArt.InkG : Color.FromArgb(120, 80, 45), a), steel = Tone(vz ? VaseArt.InkG : Color.FromArgb(200, 205, 215), a), line = Tone(vz ? VaseArt.ClayG : Color.FromArgb(110, 70, 40), a);
            Color disc = Tone(vz ? VaseArt.RedG : Color.FromArgb(175, 130, 60), a), mail = Tone(vz ? VaseArt.InkG : Color.FromArgb(150, 155, 165), a);
            foreach (int d in new[] { -1, 1 })
            {
                Line(g, wood, 2f, new PointF(-d * 15, 0), new PointF(d * 12, -44));
                Poly(g, steel, new PointF(d * 15.5f, -53), new PointF(d * 9.5f, -46), new PointF(d * 13.5f, -42));
            }
            // うろこの鎧
            Poly(g, mail, new PointF(-9, -32), new PointF(9, -32), new PointF(7, -12), new PointF(-7, -12));
            for (int row = 0; row < 3; row++) for (int i = -1; i <= 1; i++) using (Pen p = MakePen(line, 0.9f)) g.DrawArc(p, i * 5 - 2.5f, -30 + row * 6, 5, 5, 10, 160);
            // 盾
            Circle(g, line, new PointF(0, -8), 9.5f); Circle(g, disc, new PointF(0, -8), 8.4f); Ring(g, line, 1f, new PointF(0, -8), 4.5f);
        }
    }

    // 弓の競技の的の斧: 柄を地面に立て、頭のまん中に穴がある
    class AxeRowFig : Figure
    {
        public AxeRowFig() { height = 0.5f; }
        public override float Top { get { return -46f; } }
        public override float CenterY { get { return -22f; } }
        public override float HalfWidth { get { return 16f; } }

        protected override void Draw(Graphics g, Anim a)
        {
            GraphicsState st = g.Save();
            g.ScaleTransform(0.7f, 0.7f);
            Paint(g, a, -9); Paint(g, a, 9);
            g.Restore(st);
        }

        internal const float HoleY = -62f;      // 穴の高さ（矢が通る）
        internal static void Paint(Graphics g, Anim a, float x)
        {
            bool vz = VaseArt.Enabled;
            Color wood = Tone(vz ? VaseArt.InkG : Color.FromArgb(125, 82, 45), a), steel = Tone(vz ? VaseArt.InkG : Color.FromArgb(190, 195, 205), a), edge = Tone(vz ? VaseArt.ClayG : Color.FromArgb(100, 100, 110), a);
            Line(g, edge, 4.6f, new PointF(x, 0), new PointF(x, -54));
            Line(g, wood, 3f, new PointF(x, 0), new PointF(x, -54));
            foreach (int d in new[] { -1, 1 })       // 上下に開いた両刃
            {
                PointF[] b = { new PointF(x, HoleY + d * 3), new PointF(x - 7, HoleY + d * 15), new PointF(x, HoleY + d * 17), new PointF(x + 7, HoleY + d * 15) };
                Poly(g, steel, b);
                using (Pen p = MakePen(edge, 1f)) g.DrawPolygon(p, b);
            }
            Ring(g, edge, 5f, new PointF(x, HoleY), 4.4f);
            Ring(g, steel, 2.8f, new PointF(x, HoleY), 4.4f);
        }
    }

    // 生きたオリーブの木を柱にした寝台
    class OliveBedFig : Figure
    {
        public OliveBedFig() { height = 0.6f; }
        public override float Top { get { return -66f; } }
        public override float CenterY { get { return -24f; } }
        public override float HalfWidth { get { return 34f; } }

        protected override void Draw(Graphics g, Anim a)
        {
            bool vz = VaseArt.Enabled;
            Color wood = Tone(vz ? VaseArt.InkG : Color.FromArgb(120, 84, 50), a), leaf = Tone(vz ? VaseArt.InkG : Color.FromArgb(110, 140, 80), a), fruit = Tone(vz ? VaseArt.RedG : Color.FromArgb(70, 60, 90), a);
            Color cloth = Tone(vz ? VaseArt.WhiteG : Color.FromArgb(225, 215, 200), a), stripe = Tone(vz ? VaseArt.RedG : Color.FromArgb(150, 60, 70), a), line = Tone(vz ? VaseArt.ClayG : Color.FromArgb(80, 55, 32), a);
            // 根を張った幹と枝
            using (Pen p = MakePen(wood, 6.5f)) g.DrawBezier(p, -24, 0, -27, -20, -20, -36, -24, -54);
            Lines(g, wood, 3f, new PointF(-33, 1), new PointF(-25, -6), new PointF(-17, 1));
            Line(g, line, 1f, new PointF(-24, -8), new PointF(-23, -36));
            foreach (PointF t in new[] { new PointF(-40, -58), new PointF(-30, -66), new PointF(-14, -65), new PointF(-4, -56) })
            {
                Line(g, wood, 1.8f, new PointF(-24, -50), t);
                for (int i = 0; i < 4; i++)
                {
                    PointF q = Mid(new PointF(-24, -50), t, 0.35f + i * 0.22f); float d = i % 2 == 0 ? 1 : -1;
                    Poly(g, leaf, q, new PointF(q.X + 2.6f, q.Y - 4 * d), new PointF(q.X + 7, q.Y - 5.5f * d), new PointF(q.X + 4.4f, q.Y - 1.2f * d));
                }
                Circle(g, fruit, new PointF(t.X + 1, t.Y + 3), 1.9f);
            }
            // 寝台
            using (Brush b = new SolidBrush(cloth)) g.FillRectangle(b, -22, -21, 54, 8);
            for (int i = 0; i < 4; i++) Line(g, stripe, 2f, new PointF(-14 + i * 13, -20), new PointF(-14 + i * 13, -14));
            using (Brush b = new SolidBrush(wood)) { g.FillRectangle(b, -24, -13, 58, 4.5f); g.FillRectangle(b, 29, -26, 4.5f, 26); g.FillEllipse(b, -20, -27, 15, 8); }
        }
    }
}
