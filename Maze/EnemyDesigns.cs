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
    // 戦闘ビューのキャラクターデザイン
    // 新しい敵を追加したら Create() に分岐とデザインを追加すること（未登録は GenericFig で表示される）
    //
    static class EnemyDesigns
    {
        public static Figure Create(Entity e, int companionIndex)
        {
            Figure f;
            if (e is Offer offer) e = offer.thing;
            if (e is Hero) f = new HeroFig();
            else if (e is GuardDog dog) f = new DogFig(dog.silver, 0.8f);
            else if (e is Ally ally) f = ally.son ? (Figure)new PrinceFig() : new HerdsmanFig();
            else if (e is Suitor man) f = new SuitorFig(man.leader != null, man.leader == "Antinous");
            else if (e is Ithacan it) f = IthacaDesigns.Create(it);
            else if (e is Companion) f = new CompanionFig(companionIndex);
            else if (e is Kobold) f = new KoboldFig();
            else if (e is Orc) f = new OrcFig();
            else if (e is Bat) f = new BatFig();
            else if (e is Acid) f = new AcidFig();
            else if (e is Ice) f = new IceFig();
            else if (e is Dwarf) f = new DwarfFig();
            else if (e is DwarfSmith) f = new SmithFig();
            else if (e is Spider) f = new SpiderFig();
            else if (e is Satyr satyr) f = new SatyrFig(satyr.isQuestGiver);
            else if (e is Dragon) f = new DragonFig();
            else if (e is Siren) f = new SirenFig();
            else if (e is Laestrygonian) f = new LaestrygonianFig();
            else if (e is HeliosCattle) f = new CattleFig();
            else if (e is Polyphemus) f = new PolyphemusFig();
            else if (e is Cyclops) f = new CyclopsFig();
            else if (e is CursedSailor) f = new CursedSailorFig();
            else if (e is Scylla) f = new ScyllaFig();
            else if (e is Circe) f = new CirceFig();
            else if (e is Lion) f = new BeastFig(true);
            else if (e is Wolf) f = new BeastFig(false);
            else if (e is Elpenor) f = new ElpenorFig();
            else if (e is Shade) f = new ShadeFig();
            else if (e is Teiresias) f = new TeiresiasFig();
            else if (e is Calypso) f = new CalypsoFig();
            else if (e is Hermes) f = new HermesFig();
            else if (e is GorgonHead) f = new GorgonHeadFig();
            else if (e is Phaeacian ph) f = ph.role == Phaeacian.Role.Euryalus ? (Figure)new YouthFig() : new PhaeacianFig(ph.role);
            else f = new GenericFig();
            f.entity = e;
            return f;
        }
    }

    // ================================================================
    // パーティ
    // ================================================================

    class PartyFig : Humanoid
    {
        public override PointF Mouth { get { return new PointF(34f * height, -74f * height); } }

        // 鎧は Humanoid.DrawArmor()（敵と共通）で描く
    }

    class HeroFig : PartyFig
    {
        // 壺絵（黒像式）での見た目
        internal override VaseLook Vase { get { return new VaseLook { head = VaseHead.Helmet, beard = true, shield = true }; } }

        public HeroFig() { color = Color.FromArgb(230, 40, 60); }

        protected override void DrawHead(Graphics g, Rig r, Anim a, Color c, float w)
        {
            base.DrawHead(g, r, a, c, w);
            // 鉢巻き
            Line(g, c, w * 0.7f, new PointF(r.head.X - r.headR, r.head.Y - r.headR * 0.35f), new PointF(r.head.X - r.headR * 2.0f, r.head.Y + r.headR * 0.1f + (float)Math.Sin(a.time * 7) * 1.5f));
        }
    }

    class CompanionFig : PartyFig
    {
        // 壺絵（黒像式）での見た目
        internal override VaseLook Vase { get { return new VaseLook { head = VaseHead.Hood, trim = color.B == 235 ? 1 : 2 }; } }

        public CompanionFig(int index)
        {
            color = index == 0 ? Color.FromArgb(70, 110, 235) : Color.FromArgb(40, 160, 255);
            height = 0.95f;
            defaultWeapon = WeaponKind.Staff;
            staffOrb = Color.Cyan;
        }

        protected override void DrawHead(Graphics g, Rig r, Anim a, Color c, float w)
        {
            // フード
            PointF h = r.head; float R = r.headR;
            Poly(g, Tone(Darken(color, 0.75f), a),
                new PointF(h.X + R * 0.9f, h.Y - R * 0.6f), new PointF(h.X - R * 0.3f, h.Y - R * 2.0f),
                new PointF(h.X - R * 1.5f, h.Y + R * 0.2f), new PointF(h.X - R * 0.6f, h.Y + R * 1.0f));
            base.DrawHead(g, r, a, c, w);
        }
    }

    // ================================================================
    // 1〜4階
    // ================================================================

    class KoboldFig : Humanoid
    {
        // 壺絵（黒像式）での見た目
        internal override VaseLook Vase { get { return new VaseLook { head = VaseHead.Jackal }; } }

        public KoboldFig()
        {
            height = 0.7f; color = Color.FromArgb(200, 150, 30); leanBias = 0.3f; defaultWeapon = WeaponKind.Knife;
        }

        protected override void DrawHead(Graphics g, Rig r, Anim a, Color c, float w)
        {
            PointF h = r.head; float R = r.headR;
            Poly(g, c, new PointF(h.X - R * 0.2f, h.Y - R * 0.7f), new PointF(h.X - R * 0.8f, h.Y - R * 1.9f), new PointF(h.X - R * 0.9f, h.Y - R * 0.4f));
            Circle(g, c, h, R);
            Poly(g, c, new PointF(h.X + R * 0.6f, h.Y - R * 0.5f), new PointF(h.X + R * 2.1f, h.Y + R * 0.25f), new PointF(h.X + R * 0.6f, h.Y + R * 0.7f));
            Circle(g, Tone(Color.FromArgb(40, 20, 10), a), new PointF(h.X + R * 2.0f, h.Y + R * 0.2f), R * 0.2f);
            Circle(g, Tone(Color.Red, a), new PointF(h.X + R * 0.45f, h.Y - R * 0.25f), R * 0.18f);
        }
    }

    class OrcFig : Humanoid
    {
        // 壺絵（黒像式）での見た目
        internal override VaseLook Vase { get { return new VaseLook { head = VaseHead.Boar }; } }

        public OrcFig()
        {
            height = 1.15f; color = Color.FromArgb(110, 150, 40); thick = 5f; defaultWeapon = WeaponKind.Club;
        }

        protected override void DrawHead(Graphics g, Rig r, Anim a, Color c, float w)
        {
            PointF h = r.head; float R = r.headR;
            using (Brush b = new SolidBrush(c)) g.FillRectangle(b, h.X - R, h.Y - R * 0.95f, R * 2, R * 1.9f);
            using (Pen p = new Pen(Tone(Darken(color, 0.5f), a), 1.5f)) g.DrawRectangle(p, h.X - R, h.Y - R * 0.95f, R * 2, R * 1.9f);
            Line(g, Tone(Darken(color, 0.4f), a), 2.5f, new PointF(h.X + R * 0.1f, h.Y - R * 0.45f), new PointF(h.X + R * 1.05f, h.Y - R * 0.25f));
            Circle(g, Tone(Color.OrangeRed, a), new PointF(h.X + R * 0.6f, h.Y - R * 0.05f), R * 0.16f);
            Color tusk = Tone(Color.Ivory, a);
            Line(g, tusk, 2f, new PointF(h.X + R * 0.5f, h.Y + R * 0.85f), new PointF(h.X + R * 0.6f, h.Y + R * 0.3f));
            Line(g, tusk, 2f, new PointF(h.X + R * 0.95f, h.Y + R * 0.85f), new PointF(h.X + R * 1.05f, h.Y + R * 0.35f));
        }
    }

    class BatFig : Figure
    {
        // 壺絵（黒像式）: VaseBeasts で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseBeasts.Bat(c, a); }
        public BatFig() { height = 0.4f; }
        public override float Top { get { return -104f; } }
        public override float CenterY { get { return -78f; } }
        public override float HalfWidth { get { return 30f; } }
        public override PointF Mouth { get { return new PointF(8f, -78f); } }
        protected override bool CustomDeath { get { return true; } }

        protected override void Draw(Graphics g, Anim a)
        {
            float alt = -78f + (float)Math.Sin(a.time * 4) * 4f - a.windup * 12f + a.strike * 52f;
            alt = Lerp(alt, -5f, a.fall);
            float flap = a.fall > 0 ? -0.3f * a.fall : (float)Math.Sin(a.time * 22);
            PointF b = new PointF(0, alt);

            Color wing = Tone(Color.FromArgb(80, 35, 115), a);
            Color rim = Tone(Color.FromArgb(170, 130, 210), a);
            for (int s = -1; s <= 1; s += 2)
            {
                PointF[] pts = {
                    new PointF(b.X + s * 4, b.Y - 2),
                    new PointF(b.X + s * 14, b.Y - 9 - 10 * flap),
                    new PointF(b.X + s * 27, b.Y - 5 - 13 * flap),
                    new PointF(b.X + s * 32, b.Y + 4 - 9 * flap),
                    new PointF(b.X + s * 24, b.Y + 1 - 5 * flap),
                    new PointF(b.X + s * 18, b.Y + 6 - 3 * flap),
                    new PointF(b.X + s * 11, b.Y + 2),
                    new PointF(b.X + s * 4, b.Y + 4),
                };
                Poly(g, wing, pts);
                using (Pen p = MakePen(rim, 1.2f)) g.DrawPolygon(p, pts);
            }
            Color body = Tone(Color.FromArgb(65, 28, 90), a);
            using (Brush br = new SolidBrush(body)) g.FillEllipse(br, b.X - 7, b.Y - 6, 14, 12);
            Poly(g, body, new PointF(b.X - 4, b.Y - 4), new PointF(b.X - 2, b.Y - 12), new PointF(b.X + 1, b.Y - 5));
            Poly(g, body, new PointF(b.X + 1, b.Y - 5), new PointF(b.X + 4, b.Y - 12), new PointF(b.X + 5, b.Y - 3));
            if (a.fall < 0.5f)
            {
                Circle(g, Tone(Color.Red, a), new PointF(b.X + 2, b.Y - 2), 1.6f);
                Circle(g, Tone(Color.Red, a), new PointF(b.X + 5.5f, b.Y - 2), 1.6f);
            }
            Line(g, Tone(Color.White, a), 1f, new PointF(b.X + 3, b.Y + 3), new PointF(b.X + 3.5f, b.Y + 6));
            Line(g, Tone(Color.White, a), 1f, new PointF(b.X + 5.5f, b.Y + 3), new PointF(b.X + 6f, b.Y + 6));
        }
    }

    class AcidFig : Figure
    {
        // 壺絵（黒像式）: VaseBeasts で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseBeasts.Acid(c, a); }
        public AcidFig() { height = 0.5f; }
        public override float Top { get { return -36f; } }
        public override float HalfWidth { get { return 26f; } }
        public override PointF Mouth { get { return new PointF(22f, -18f); } }
        protected override bool CustomDeath { get { return true; } }

        protected override void Draw(Graphics g, Anim a)
        {
            float wob = (float)Math.Sin(a.time * 5);
            float w = 24f * (1 + 0.15f * a.windup - 0.05f * a.strike + 0.03f * wob) * (1 + 0.8f * a.fall);
            float h = 30f * (1 - 0.2f * a.windup + 0.15f * a.strike - 0.03f * wob) * (1 - 0.85f * a.fall);
            float lean = a.strike * 10f - a.recoil * 6f;

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddBezier(-w, 0, -w, -h * 0.7f, -w * 0.3f + lean, -h, lean, -h);
                path.AddBezier(lean, -h, w * 0.3f + lean, -h, w, -h * 0.7f, w, 0);
                path.CloseFigure();
                using (Brush b = new SolidBrush(Tone(Color.FromArgb(170, 154, 205, 50), a))) g.FillPath(b, path);
                using (Pen p = MakePen(Tone(Color.FromArgb(90, 130, 20), a), 2f)) g.DrawPath(p, path);
            }
            for (int i = 0; i < 3; i++)
            {
                float ph = (a.time * 0.6f + i / 3f) % 1f;
                Circle(g, Tone(Color.FromArgb((int)(160 * (1 - ph)), 230, 255, 180), a), new PointF(-8 + i * 8, -3 - ph * h * 0.8f), 2.5f);
            }
            if (a.fall < 0.3f)
            {
                Circle(g, Tone(Color.FromArgb(40, 60, 10), a), new PointF(lean + w * 0.15f, -h * 0.6f), 2f);
                Circle(g, Tone(Color.FromArgb(40, 60, 10), a), new PointF(lean + w * 0.45f, -h * 0.6f), 2f);
            }
            if (a.strike > 0.35f && a.fall == 0)
            {
                for (int i = 0; i < 3; i++)
                    Circle(g, Tone(Color.FromArgb(200, 180, 240, 60), a), new PointF(w + 6 + a.strike * 30 + i * 7, -h * 0.5f - i * 4 + a.strike * 8), 3f - i * 0.5f);
            }
        }
    }

    // ゴルゴンの首: 宙に浮かぶ青白い首。髪は蛇、目は黄色く光る（石化の視線）
    class GorgonHeadFig : Figure
    {
        // 壺絵（黒像式）: VaseBeasts で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseBeasts.GorgonHead(c, a); }
        public GorgonHeadFig() { height = 0.7f; }
        public override float Top { get { return -86f; } }
        public override float CenterY { get { return -52f; } }
        public override float HalfWidth { get { return 30f; } }
        public override PointF Mouth { get { return new PointF(10f, -56f); } }   // 視線の出どころ（目）
        protected override bool CustomDeath { get { return true; } }

        protected override void Draw(Graphics g, Anim a)
        {
            float bob = (float)Math.Sin(a.time * 2.2f) * 4f;
            PointF h = new PointF(0, -50 + bob);
            float R = 17f;
            // 下に落ちる影の霧
            using (Brush b = new SolidBrush(Tone(Color.FromArgb(70, 90, 110, 90), a))) g.FillEllipse(b, -20, -6, 40, 8);
            // 蛇の髪（頭の周りでうねる）
            for (int i = 0; i < 9; i++)
            {
                double baseAng = Math.PI * (0.95 + i * 0.13);
                PointF root = new PointF(h.X + (float)Math.Cos(baseAng) * R * 0.9f, h.Y + (float)Math.Sin(baseAng) * R * 0.9f);
                PointF[] pts = new PointF[6];
                for (int k = 0; k < pts.Length; k++)
                {
                    float d = 4 + k * 4.2f;
                    float wv = (float)Math.Sin(a.time * 5 + i * 1.3f + k * 0.9f) * 3.5f;
                    pts[k] = new PointF(root.X + (float)Math.Cos(baseAng) * d + (float)-Math.Sin(baseAng) * wv,
                                        root.Y + (float)Math.Sin(baseAng) * d + (float)Math.Cos(baseAng) * wv);
                }
                using (Pen p = MakePen(Tone(Color.FromArgb(60, 120, 60), a), 3f)) g.DrawCurve(p, pts);
                Circle(g, Tone(Color.FromArgb(80, 150, 70), a), pts[pts.Length - 1], 2.6f);
                Circle(g, Tone(Color.FromArgb(220, 40, 40), a), pts[pts.Length - 1], 0.9f);
            }
            // 顔
            Circle(g, Tone(Color.FromArgb(170, 200, 170), a), h, R);
            using (Pen p = MakePen(Tone(Color.FromArgb(70, 100, 70), a), 1.8f)) g.DrawEllipse(p, h.X - R, h.Y - R, R * 2, R * 2);
            // 光る目（にらむとき強く光る）
            float glow = 0.5f + 0.5f * Math.Max(a.windup, a.strike);
            for (int k = -1; k <= 1; k += 2)
            {
                PointF eye = new PointF(h.X + 6 + k * 5.5f, h.Y - 3);
                using (Brush b = new SolidBrush(Tone(Color.FromArgb((int)(120 * glow), 255, 240, 120), a))) g.FillEllipse(b, eye.X - 5, eye.Y - 4, 10, 8);
                Circle(g, Tone(Color.FromArgb(255, 230, 60), a), eye, 2.4f);
                Circle(g, Tone(Color.Black, a), eye, 0.9f);
            }
            // 口（牙）
            Line(g, Tone(Color.FromArgb(60, 40, 40), a), 1.8f, new PointF(h.X + 1, h.Y + 8), new PointF(h.X + 11, h.Y + 8));
            Line(g, Tone(Color.WhiteSmoke, a), 1.4f, new PointF(h.X + 3, h.Y + 8), new PointF(h.X + 4, h.Y + 11));
            Line(g, Tone(Color.WhiteSmoke, a), 1.4f, new PointF(h.X + 9, h.Y + 8), new PointF(h.X + 8, h.Y + 11));
        }
    }

    class IceFig : Figure
    {
        // 壺絵（黒像式）: VaseBeasts で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseBeasts.Ice(c, a); }
        public IceFig() { height = 0.6f; }
        public override float Top { get { return -40f; } }
        public override float HalfWidth { get { return 28f; } }
        public override PointF Mouth { get { return new PointF(24f, -22f); } }
        protected override bool CustomDeath { get { return true; } }

        protected override void Draw(Graphics g, Anim a)
        {
            Color fill = Tone(Color.FromArgb(200, 224, 255, 255), a);
            Color edge = Tone(Color.SteelBlue, a);
            float wob = (float)Math.Sin(a.time * 6);
            float w = 26f * (1 + 0.04f * wob + 0.1f * a.windup), h = 36f * (1 - 0.04f * wob - 0.1f * a.windup + 0.08f * a.strike);

            if (a.fall > 0)
            {
                // 砕けて破片が散る
                for (int i = 0; i < 8; i++)
                {
                    float ang = i * 0.8f;
                    PointF c0 = new PointF((float)Math.Cos(ang) * 10, -h / 2 + (float)Math.Sin(ang) * 10);
                    PointF c = new PointF(c0.X + (float)Math.Cos(ang) * a.fall * 40, Lerp(c0.Y, -3, a.fall));
                    float s = 7f, rot = ang + a.fall * 4;
                    Poly(g, Tone(Color.FromArgb((int)(220 * (1 - a.fall * 0.5f)), 224, 255, 255), a),
                        Add(c, Dir(rot, s)), Add(c, Dir(rot + 2.2f, s * 0.7f)), Add(c, Dir(rot + 4.1f, s * 0.9f)));
                }
                return;
            }

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddBezier(-w, 0, -w, -h * 1.1f, w, -h * 1.1f, w, 0);
                for (int i = 0; i < 4; i++)
                {
                    float x0 = w - i * w / 2, x1 = w - (i + 1) * w / 2;
                    path.AddBezier(x0, 0, x0 - w / 8, 5, x1 + w / 8, 5, x1, 0);
                }
                path.CloseFigure();
                using (Brush b = new SolidBrush(fill)) g.FillPath(b, path);
                using (Pen p = MakePen(edge, 2f)) g.DrawPath(p, path);
            }
            Color crystal = Tone(Color.FromArgb(230, 255, 255, 255), a);
            DrawCrystal(g, crystal, new PointF(-9, -16), 5);
            DrawCrystal(g, crystal, new PointF(3, -28), 4);
            Circle(g, Tone(Color.MidnightBlue, a), new PointF(9, -19), 2f);
            Circle(g, Tone(Color.MidnightBlue, a), new PointF(16, -19), 2f);

            if (a.strike > 0.1f)
            {
                for (int i = 0; i < 6; i++)
                {
                    float d = a.strike * 45 * (i + 1) / 6f;
                    Circle(g, Color.FromArgb((int)(200 * a.strike), 245, 250, 255), new PointF(w + d, -h * 0.5f + (float)Math.Sin(i * 2.1f) * 6), 2.2f);
                }
            }
        }

        static void DrawCrystal(Graphics g, Color c, PointF p, float s)
        {
            for (int i = 0; i < 3; i++)
                Line(g, c, 1.2f, Add(p, Dir(i * 1.047f, s)), Add(p, Dir(i * 1.047f + 3.14f, s)));
        }
    }

    // Dwarf の鍛冶屋: Dwarf の色違い（革の前掛けの茶色）で、金槌を持つ
    class SmithFig : DwarfFig
    {
        // 壺絵（黒像式）での見た目
        internal override VaseLook Vase { get { return new VaseLook { head = VaseHead.Dwarf, apron = true }; } }

        public SmithFig() { color = Color.FromArgb(120, 80, 45); defaultWeapon = WeaponKind.Mace; }
    }

    // 大蜘蛛: 黒い胴に8本の脚。噛みつくときに体を前へ突き出す
    class SpiderFig : Figure
    {
        // 壺絵（黒像式）: VaseBeasts で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseBeasts.Spider(c, a); }
        public SpiderFig() { height = 0.7f; }
        public override float Top { get { return -40f; } }
        public override float CenterY { get { return -20f; } }
        public override float HalfWidth { get { return 34f; } }
        public override PointF Mouth { get { return new PointF(26f, -18f); } }
        public override float MaxLunge { get { return 12f; } }
        protected override bool CustomDeath { get { return true; } }

        protected override void Draw(Graphics g, Anim a)
        {
            GraphicsState st = g.Save();
            g.TranslateTransform(0, 6f * a.fall);
            Color body = Tone(Color.FromArgb(45, 40, 45), a);
            Color leg = Tone(Color.FromArgb(70, 60, 65), a);
            float bob = (float)Math.Sin(a.time * 5) * 1.5f * (1 - a.fall);
            float lunge = a.strike * 6 - a.windup * 4;
            for (int i = 0; i < 4; i++)
            {
                float k = (float)Math.Sin(a.time * 8 + i) * 3 * (1 - a.fall);
                float bx = -6 + i * 8 + lunge * 0.5f;
                Lines(g, leg, 2.5f, new PointF(bx, -20 + bob), new PointF(bx - 14 + k, -30 + bob), new PointF(bx - 20 + k, 0));
                Lines(g, leg, 2.5f, new PointF(bx, -20 + bob), new PointF(bx + 10 - k, -30 + bob), new PointF(bx + 16 - k, 0));
            }
            using (Brush b = new SolidBrush(body)) g.FillEllipse(b, -26 + lunge * 0.3f, -32 + bob, 28, 24);   // 腹
            using (Brush b = new SolidBrush(body)) g.FillEllipse(b, 0 + lunge, -28 + bob, 18, 16);          // 頭胸部
            Circle(g, Tone(Color.FromArgb(200, 40, 40), a), new PointF(12 + lunge, -23 + bob), 1.8f);         // 目
            Circle(g, Tone(Color.FromArgb(200, 40, 40), a), new PointF(15 + lunge, -21 + bob), 1.4f);
            g.Restore(st);
        }
    }

    class DwarfFig : Humanoid
    {
        // 壺絵（黒像式）での見た目
        internal override VaseLook Vase { get { return new VaseLook { head = VaseHead.Dwarf }; } }

        public DwarfFig()
        {
            height = 0.75f; color = Color.FromArgb(170, 95, 50); thick = 5.5f; defaultWeapon = WeaponKind.Pick;
        }

        protected override void DrawHead(Graphics g, Rig r, Anim a, Color c, float w)
        {
            PointF h = r.head; float R = r.headR;
            Circle(g, Tone(Color.FromArgb(230, 190, 150), a), h, R);
            // ひげ
            Poly(g, Tone(Color.FromArgb(200, 200, 200), a),
                new PointF(h.X - R * 0.3f, h.Y + R * 0.1f), new PointF(h.X + R * 1.05f, h.Y + R * 0.2f), new PointF(h.X + R * 0.3f, h.Y + R * 2.4f));
            // 兜
            using (Brush b = new SolidBrush(Tone(Color.FromArgb(150, 150, 160), a)))
                g.FillPie(b, h.X - R * 1.1f, h.Y - R * 1.2f, R * 2.2f, R * 2.2f, 180, 180);
            Line(g, Tone(Color.FromArgb(120, 120, 130), a), 2f, new PointF(h.X + R * 0.7f, h.Y - R * 0.1f), new PointF(h.X + R * 0.75f, h.Y + R * 0.4f));
            Circle(g, Tone(Color.Black, a), new PointF(h.X + R * 0.4f, h.Y - R * 0.05f), R * 0.13f);
        }
    }

    // サテュロス: 馬の耳としっぽ、長いひげ。長老の Silenos はひげが白く、赤い葉の冠をかぶる
    class SatyrFig : Humanoid
    {
        // 壺絵（黒像式）での見た目
        internal override VaseLook Vase { get { return new VaseLook { head = VaseHead.Satyr, tail = true, hide = true, elder = elder }; } }

        readonly bool elder;
        static readonly Color Hair = Color.FromArgb(120, 70, 30);
        public SatyrFig(bool elder)
        {
            this.elder = elder;
            height = 0.65f; color = Color.FromArgb(222, 184, 135); defaultWeapon = WeaponKind.Knife;
        }

        protected override void DrawTorso(Graphics g, Rig r, Anim a, Color c, float w)
        {
            float f = (float)Math.Sin(a.time * 3) * 2;
            using (Pen p = new Pen(Tone(Hair, a), w * 1.3f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawBezier(p, r.hip, new PointF(r.hip.X - 9, r.hip.Y - 8), new PointF(r.hip.X - 16 + f, r.hip.Y), new PointF(r.hip.X - 13 + f, r.hip.Y + 14));
            Line(g, c, w * 1.6f, r.hip, r.neckTop);
            Line(g, Tone(Hair, a), w * 2.3f, r.hip, Mid(r.hip, r.neckTop, 0.25f));     // 毛皮の腰巻き
        }

        protected override void DrawHead(Graphics g, Rig r, Anim a, Color c, float w)
        {
            PointF h = r.head; float R = r.headR;
            using (Brush b = new SolidBrush(Tone(Hair, a)))
                g.FillPolygon(b, new[] { new PointF(h.X - R * 0.9f, h.Y - R * 0.3f), new PointF(h.X - R * 0.8f, h.Y - R * 2.1f), new PointF(h.X, h.Y - R * 0.8f) });
            Circle(g, c, h, R);
            using (Brush b = new SolidBrush(Tone(elder ? Color.WhiteSmoke : Hair, a)))
                g.FillPolygon(b, new[] { new PointF(h.X - R * 0.4f, h.Y + R * 0.35f), new PointF(h.X + R * 1.05f, h.Y + R * 0.35f), new PointF(h.X + R * 0.5f, h.Y + R * 2.1f) });
            if (elder)
                for (int i = 0; i < 5; i++) Circle(g, Tone(Color.FromArgb(200, 40, 40), a), Add(h, Dir(1.75f + i * 0.42f, R)), R * 0.26f);
            Circle(g, Tone(Color.Black, a), new PointF(h.X + R * 0.45f, h.Y - R * 0.1f), R * 0.14f);
        }
    }

    class DragonFig : Figure
    {
        // 壺絵（黒像式）: VaseBeasts で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseBeasts.Dragon(c, a); }
        const float S = 0.85f;  // 横幅が大きいので縮小して描く
        public DragonFig() { height = 1.6f; }
        public override float Top { get { return -122f * S; } }
        public override float CenterY { get { return -55f * S; } }
        public override float HalfWidth { get { return 60f * S; } }
        public override PointF Mouth { get { return new PointF(78f * S, -97f * S); } }
        public override float MaxLunge { get { return 16f; } }
        protected override bool CustomDeath { get { return true; } }

        protected override void Draw(Graphics g, Anim a)
        {
            GraphicsState st = g.Save();
            g.ScaleTransform(S, S);
            g.TranslateTransform(0, 14f * a.fall);

            Color body = Tone(Color.FromArgb(185, 35, 35), a);
            Color dark = Tone(Color.FromArgb(110, 15, 15), a);
            Color belly = Tone(Color.FromArgb(230, 150, 90), a);
            float flap = (float)Math.Sin(a.time * 3) * 6 * (1 - a.fall);
            float breath = (float)Math.Sin(a.time * 2) * 1.5f;

            // 奥の翼
            DrawWing(g, new PointF(-12, -60 + breath), flap * 0.7f - 6, Tone(Color.FromArgb(200, 90, 10, 10), a), dark);
            // 奥の脚
            Lines(g, dark, 7, new PointF(4, -34), new PointF(8, -14), new PointF(14, 0));
            Lines(g, dark, 7, new PointF(-44, -34), new PointF(-50, -14), new PointF(-42, 0));
            // 尾
            PointF[] tail = { new PointF(-52, -46), new PointF(-82, -40), new PointF(-96, -14), new PointF(-122, -20) };
            using (Pen p = MakePen(body, 9)) g.DrawCurve(p, tail);
            Poly(g, dark, new PointF(-122, -26), new PointF(-134, -18), new PointF(-120, -14));
            // 胴
            using (Brush b = new SolidBrush(body)) g.FillEllipse(b, -58, -60 + breath, 84, 36);
            using (Pen p = MakePen(belly, 4)) g.DrawArc(p, -52, -58 + breath, 72, 32, 20, 120);
            for (int i = 0; i < 5; i++)
                Poly(g, dark, new PointF(-40 + i * 12, -58 + breath), new PointF(-35 + i * 12, -68 + breath), new PointF(-30 + i * 12, -58 + breath));
            // 手前の脚
            Lines(g, body, 8, new PointF(12, -34), new PointF(18, -14), new PointF(24, 0));
            Lines(g, body, 8, new PointF(-36, -34), new PointF(-40, -14), new PointF(-32, 0));

            // 首と頭（振りかぶりで後ろへ、噛みつきで前へ、死亡で垂れる）
            float hx = 48 - a.windup * 8 + a.strike * 20 - a.recoil * 8;
            float hy = -100 - a.windup * 10 + a.strike * 10 + breath;
            hx = Lerp(hx, 70, a.fall); hy = Lerp(hy, -10, a.fall);
            PointF[] neck = { new PointF(18, -52 + breath), new PointF(36, -66), new PointF(hx - 14, (hy - 66) / 2 - 20), new PointF(hx, hy) };
            using (Pen p = MakePen(body, 10)) g.DrawCurve(p, neck);
            float jaw = Math.Max(a.strike, a.windup * 0.5f) * 0.5f;
            PointF[] upper = {
                new PointF(hx - 6, hy - 8), new PointF(hx + 14, hy - 7), new PointF(hx + 30, hy - 2),
                new PointF(hx + 30, hy + 2), new PointF(hx + 12, hy + 1), new PointF(hx - 4, hy + 4),
            };
            Poly(g, body, upper);
            PointF jb = new PointF(hx - 2, hy + 3);
            Poly(g, dark, jb, Add(jb, Dir(1.57f + jaw, 30)), Add(jb, Dir(1.2f + jaw, 12)));
            Lines(g, dark, 3, new PointF(hx - 4, hy - 7), new PointF(hx - 16, hy - 18));
            Lines(g, dark, 3, new PointF(hx + 2, hy - 8), new PointF(hx - 8, hy - 20));
            if (a.fall < 0.5f) Circle(g, Tone(Color.Gold, a), new PointF(hx + 8, hy - 3), 2.2f);
            else Line(g, dark, 1.5f, new PointF(hx + 5, hy - 3), new PointF(hx + 11, hy - 3));

            // 手前の翼
            DrawWing(g, new PointF(-6, -58 + breath), flap, Tone(Color.FromArgb(210, 150, 25, 25), a), dark);
            g.Restore(st);
        }

        static void DrawWing(Graphics g, PointF s, float f, Color fill, Color rib)
        {
            PointF[] pts = {
                s, new PointF(s.X + 4, s.Y - 52 + f), new PointF(s.X - 14, s.Y - 74 + f), new PointF(s.X - 34, s.Y - 64 + f),
                new PointF(s.X - 54, s.Y - 42 + f * 0.5f), new PointF(s.X - 44, s.Y - 22), new PointF(s.X - 32, s.Y - 28),
                new PointF(s.X - 24, s.Y - 10), new PointF(s.X - 12, s.Y - 18),
            };
            Poly(g, fill, pts);
            using (Pen p = MakePen(rib, 2)) { g.DrawLine(p, s, pts[1]); g.DrawLine(p, pts[1], pts[2]); g.DrawLine(p, pts[1], pts[3]); g.DrawLine(p, pts[1], pts[4]); }
        }
    }

    // ================================================================
    // 9階 パイエーケス人の国
    // ================================================================

    // 長い衣の人たち: ナウシカアー（若い王女）、王妃アレーテー（冠と糸巻き）、王アルキノオス（冠と杖）、盲目の歌い手デーモドコス（竪琴）
    class PhaeacianFig : RobedFig
    {
        // 壺絵（黒像式）での見た目
        internal override VaseLook Vase
        {
            get
            {
                VaseLook v = new VaseLook { robe = true, fall = VaseFall.Squash };
                if (role == Phaeacian.Role.Demodocus) { v.head = VaseHead.Elder; v.lyre = true; }
                else if (role == Phaeacian.Role.Alcinous) { v.beard = true; v.crown = true; v.trim = 1; }
                else { v.head = VaseHead.Woman; v.white = true; v.crown = role == Phaeacian.Role.Arete; }
                return v;
            }
        }
        readonly Phaeacian.Role role;

        public PhaeacianFig(Phaeacian.Role role)
        {
            this.role = role;
            defaultWeapon = role == Phaeacian.Role.Alcinous ? WeaponKind.Staff : WeaponKind.None;
            switch (role)
            {
                case Phaeacian.Role.Nausicaa: height = 0.93f; robe = Color.FromArgb(235, 215, 225); hair = Color.FromArgb(120, 70, 35); break;
                case Phaeacian.Role.Arete: robe = Color.FromArgb(120, 60, 140); hair = Color.FromArgb(70, 45, 35); break;
                case Phaeacian.Role.Alcinous: robe = Color.FromArgb(150, 45, 50); hair = Color.FromArgb(110, 90, 75); staffOrb = Color.Gold; break;
                default: height = 0.95f; robe = Color.FromArgb(205, 200, 185); hair = Color.WhiteSmoke; leanBias = 0.1f; break;
            }
            color = role == Phaeacian.Role.Nausicaa ? Color.FromArgb(225, 190, 165) : robe;
        }

        protected override void DrawBehind(Graphics g, Rig r, Anim a)
        {
            if (role != Phaeacian.Role.Nausicaa && role != Phaeacian.Role.Arete) return;
            PointF h = r.head;
            using (Pen p = MakePen(Tone(hair, a), 3f))
                for (int i = 0; i < 3; i++)
                    g.DrawBezier(p, h.X, h.Y - r.headR, h.X - 13 - i * 2, h.Y - 4, h.X - 7 - i * 3, h.Y + 12, h.X - 10 - i * 3, h.Y + 26 + (float)Math.Sin(a.time * 1.5 + i) * 2);
        }

        protected override void DrawHead(Graphics g, Rig r, Anim a, Color c, float w)
        {
            PointF h = r.head; float R = r.headR;
            Circle(g, Tone(skin, a), h, R);
            using (Brush b = new SolidBrush(Tone(hair, a))) g.FillPie(b, h.X - R * 1.05f, h.Y - R * 1.1f, R * 2.1f, R * 1.9f, 170, 200);
            Color eye = Tone(Color.FromArgb(60, 45, 40), a);
            if (role == Phaeacian.Role.Demodocus) Line(g, eye, 1.4f, new PointF(h.X + R * 0.25f, h.Y - R * 0.1f), new PointF(h.X + R * 0.75f, h.Y - R * 0.05f));     // 閉じた目
            else Circle(g, eye, new PointF(h.X + R * 0.5f, h.Y - R * 0.05f), R * 0.14f);
            if (role == Phaeacian.Role.Demodocus || role == Phaeacian.Role.Alcinous)
                Poly(g, Tone(hair, a), new PointF(h.X - R * 0.2f, h.Y + R * 0.3f), new PointF(h.X + R * 0.95f, h.Y + R * 0.3f), new PointF(h.X + R * 0.3f, h.Y + R * (role == Phaeacian.Role.Demodocus ? 2.6f : 1.7f)));
            else Line(g, Tone(Color.FromArgb(200, 80, 90), a), 1.3f, new PointF(h.X + R * 0.5f, h.Y + R * 0.5f), new PointF(h.X + R * 0.85f, h.Y + R * 0.45f));
            if (role == Phaeacian.Role.Arete || role == Phaeacian.Role.Alcinous)
                Poly(g, Tone(Color.FromArgb(235, 195, 60), a), new PointF(h.X - R * 0.9f, h.Y - R * 0.55f), new PointF(h.X - R * 1.0f, h.Y - R * 1.5f), new PointF(h.X - R * 0.4f, h.Y - R * 1.05f),
                     new PointF(h.X, h.Y - R * 1.7f), new PointF(h.X + R * 0.4f, h.Y - R * 1.05f), new PointF(h.X + R * 1.0f, h.Y - R * 1.5f), new PointF(h.X + R * 0.9f, h.Y - R * 0.55f));
        }

        protected override void DrawFront(Graphics g, Rig r, Anim a, Color c, float w)
        {
            if (role != Phaeacian.Role.Demodocus) return;
            GraphicsState st = g.Save();
            g.TranslateTransform(r.rHand.X + 1, r.rHand.Y + 13);
            LyreFig.Paint(g, a);
            g.Restore(st);
        }
    }

    // 若者エウリュアロス: 短い衣に鉢巻き、円盤を持つ
    class YouthFig : Humanoid
    {
        // 壺絵（黒像式）での見た目
        internal override VaseLook Vase { get { return new VaseLook { trim = 1, discus = true }; } }

        public YouthFig() { color = Color.FromArgb(225, 170, 120); }

        protected override void DrawTorso(Graphics g, Rig r, Anim a, Color c, float w)
        {
            base.DrawTorso(g, r, a, c, w);
            Poly(g, Tone(Color.FromArgb(90, 130, 190), a), new PointF(r.shoulder.X - 6, r.shoulder.Y + 2), new PointF(r.shoulder.X + 6, r.shoulder.Y + 2), new PointF(r.hip.X + 10, r.hip.Y + 10), new PointF(r.hip.X - 10, r.hip.Y + 10));
        }

        protected override void DrawHead(Graphics g, Rig r, Anim a, Color c, float w)
        {
            base.DrawHead(g, r, a, c, w);
            Line(g, Tone(Color.FromArgb(190, 50, 50), a), 2.2f, new PointF(r.head.X - r.headR, r.head.Y - r.headR * 0.4f), new PointF(r.head.X + r.headR * 0.9f, r.head.Y - r.headR * 0.5f));
        }

        protected override void DrawFront(Graphics g, Rig r, Anim a, Color c, float w)
        {
            if (a.hideWeapon || a.pig) return;
            Circle(g, Tone(Color.FromArgb(110, 75, 40), a), Add(r.rHand, new PointF(0, 5)), 8f);
            Circle(g, Tone(Color.FromArgb(200, 150, 80), a), Add(r.rHand, new PointF(0, 5)), 6.5f);
        }
    }

    // 金銀の番犬: 狼と同じ骨組みで、磨いた金と銀。size は大きさ（門の前の像は小さく描く）。
    // 背の照りと腹の映り込みを塗り、約3秒に1度、光がしっぽから鼻先へ走って、背・肩・頭で星形にきらめく。
    // 光の時刻と場所（Glint・Twinkles）は、壺絵（VaseBeasts.MetalDog）と棒人間で同じものを使う
    class DogFig : BeastFig
    {
        internal override void PaintVase(SKCanvas c, Anim a)
        {
            c.Save();
            c.Scale(size / 0.95f);
            VaseBeasts.MetalDog(c, a, silver);
            c.Restore();
        }
        readonly bool silver;
        readonly float size;
        public DogFig(bool silver, float size) : base(false) { this.silver = silver; this.size = size; }
        public override float Top { get { return base.Top * size / 0.95f; } }
        public override float CenterY { get { return base.CenterY * size / 0.95f; } }
        public override float HalfWidth { get { return base.HalfWidth * size / 0.95f; } }
        public override PointF Mouth { get { return new PointF(base.Mouth.X * size / 0.95f, base.Mouth.Y * size / 0.95f); } }
        protected override PointF Bite { get { return new PointF(base.Bite.X * size / 0.95f, base.Bite.Y * size / 0.95f); } }
        protected override Color Coat { get { return silver ? Color.FromArgb(205, 212, 222) : Color.FromArgb(232, 186, 70); } }
        protected override Color Shade { get { return silver ? Color.FromArgb(120, 130, 148) : Color.FromArgb(150, 105, 30); } }

        const float GlintCycle = 3.2f;      // 光が走る間隔（秒）
        // 今の光の進み（0〜1）。金と銀で時をずらす。倒れている間と、凍った・石になった間は光らない（-1）
        static float GlintPhase(Anim a, bool silver)
        {
            return a.fall > 0 || a.frozen ? -1 : (a.time + (silver ? 1.3f : 0f)) % GlintCycle / GlintCycle;
        }
        // 光の帯のまん中の x（体の外にある間は、体から遠い値）
        internal static float GlintX(Anim a, bool silver)
        {
            float t = GlintPhase(a, silver);
            return t < 0 ? -1000 : -110 + 420 * t;
        }
        // 光が通るときの星形: 場所と、今の大きさ（X・Y・半径）。跳びかかる・のけぞる間は体がずれるので消す
        static readonly float[][] stars = { new[] { -20f, -38f, 9f, 0.22f }, new[] { 16f, -37f, 11f, 0.31f }, new[] { 30f, -46f, 13f, 0.36f } };
        internal static System.Collections.Generic.IEnumerable<float[]> Twinkles(Anim a, bool silver)
        {
            float t = GlintPhase(a, silver), still = 1 - Math.Min(1f, a.windup + a.strike + a.recoil);
            if (t < 0) yield break;
            foreach (float[] s in stars)
            {
                float r = s[2] * still * (1 - Math.Abs(t - s[3]) / 0.07f);
                if (r > 0.5f) yield return new[] { s[0], s[1] + (float)Math.Sin(a.time * 3), r };
            }
        }

        protected override void Draw(Graphics g, Anim a)
        {
            GraphicsState st = g.Save();
            g.ScaleTransform(size / 0.95f, size / 0.95f);
            base.Draw(g, a);
            Color white = Color.FromArgb(Clamp((int)(255 * a.alpha)), 255, 255, 255);
            foreach (float[] s in Twinkles(a, silver))
            {
                PointF[] p = new PointF[8];
                for (int i = 0; i < 8; i++) p[i] = Add(new PointF(s[0], s[1]), Dir(i * (float)Math.PI / 4, i % 2 == 0 ? s[2] : s[2] * 0.16f));
                Poly(g, white, p);
            }
            g.Restore(st);
        }

        static Color Blend(Color c, Color to, float k)
        {
            return Color.FromArgb(c.A, (int)Lerp(c.R, to.R, k), (int)Lerp(c.G, to.G, k), (int)Lerp(c.B, to.B, k));
        }
        Color Light { get { return silver ? Color.White : Color.FromArgb(255, 246, 192); } }
        Color Deep { get { return silver ? Color.FromArgb(84, 94, 110) : Color.FromArgb(135, 85, 18); } }

        // 胴と頭（だ円）を金属に塗る。横の線を重ねて上から下へ濃淡をつけ、光の帯を縦に重ねる
        static readonly float[] toneAt = { 0f, 0.22f, 0.34f, 0.48f, 0.56f, 0.72f, 1f };
        static readonly float[] toneOf = { 0.35f, 0.85f, 0.35f, -0.65f, -0.75f, -0.1f, 0.3f };       // 正は明るい色へ、負は暗い色へ
        protected override void Polish(Graphics g, Anim a, RectangleF r)
        {
            float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, rx = r.Width / 2 - 0.6f, ry = r.Height / 2 - 0.6f;
            const float step = 1f;
            for (float y = -ry + step / 2; y < ry; y += step)
            {
                float k = (y + ry) / (2 * ry), w = rx * (float)Math.Sqrt(Math.Max(0, 1 - y * y / (ry * ry)));
                int i = 0;
                while (i < toneAt.Length - 2 && k > toneAt[i + 1]) i++;
                float v = Lerp(toneOf[i], toneOf[i + 1], (k - toneAt[i]) / (toneAt[i + 1] - toneAt[i]));
                using (Pen p = new Pen(Tone(Blend(Coat, v > 0 ? Light : Deep, Math.Abs(v)), a), step * 1.4f)) g.DrawLine(p, cx - w, cy + y, cx + w, cy + y);
            }
            float gx = GlintX(a, silver) / BodyScale;
            for (float half = 12; half >= 3; half -= 3)     // 幅の違う帯を重ねて、まん中ほど明るくする
            {
                float x0 = Math.Max(gx - half, cx - rx), x1 = Math.Min(gx + half, cx + rx);
                if (x1 - x0 < 0.5f) continue;
                PointF[] p = new PointF[14];
                for (int i = 0; i < 7; i++)
                {
                    float x = Lerp(x0, x1, i / 6f), h = ry * (float)Math.Sqrt(Math.Max(0, 1 - (x - cx) * (x - cx) / (rx * rx)));
                    p[i] = new PointF(x, cy - h); p[13 - i] = new PointF(x, cy + h);
                }
                Poly(g, Color.FromArgb(Clamp((int)(85 * a.alpha)), 255, 255, 255), p);
            }
        }
        // 脚・尾・鼻先・耳: 光の帯が通るときだけ明るくなる
        protected override Color Gleam(Color c, float x, Anim a)
        {
            float k = 1 - Math.Abs(GlintX(a, silver) / BodyScale - x) / 14f;
            return k > 0 ? Blend(c, Color.FromArgb(c.A, 255, 255, 255), k * 0.85f) : c;
        }
        // 脚の前側の細い照り
        protected override void LegShine(Graphics g, Anim a, PointF top, PointF foot)
        {
            Line(g, Tone(Blend(Coat, Light, 0.75f), a), 1.6f, new PointF(top.X + 1.4f, top.Y + 7), new PointF(foot.X + 1.4f, foot.Y - 1));
        }
    }

    // ================================================================
    // 5〜7階（オデュッセイア）
    // ================================================================

    // キルケーの館の狼（灰色）と獅子（黄土色、たてがみ）。四つ足で、噛みつくときに頭を突き出す
    class BeastFig : Figure
    {
        // 壺絵（黒像式）: VaseBeasts で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseBeasts.Beast(c, a, lion); }
        readonly bool lion;
        protected virtual Color Coat { get { return lion ? Color.FromArgb(200, 160, 80) : Color.FromArgb(125, 125, 130); } }
        protected virtual Color Shade { get { return lion ? Color.FromArgb(140, 95, 40) : Color.FromArgb(75, 75, 82); } }
        public BeastFig(bool lion) { this.lion = lion; height = lion ? 1.2f : 0.95f; }
        float S { get { return lion ? 1.0f : 0.85f; } }
        // 金銀の番犬が、金属の照りを足すところ（狼と獅子は何もしない）
        protected float BodyScale { get { return S; } }
        protected virtual void Polish(Graphics g, Anim a, RectangleF oval) { }
        protected virtual Color Gleam(Color c, float x, Anim a) { return c; }
        protected virtual void LegShine(Graphics g, Anim a, PointF top, PointF foot) { }
        public override float Top { get { return -70f * S; } }
        public override float CenterY { get { return -32f * S; } }
        public override float HalfWidth { get { return 44f * S; } }
        public override PointF Mouth { get { return new PointF(46f * S, -44f * S); } }
        // 相手に届く所まで跳びかかる（BattleView.LungeDist()）。当たる所は、噛みつく鼻先。壺絵の獅子は立ち上がるので、前足の爪
        protected virtual PointF Bite { get { return !lion ? new PointF(58, -42) : VaseArt.Enabled ? new PointF(44, -55) : new PointF(68, -44); } }
        // 宙に浮いている相手（Bat）には、その高さまで跳び上がる
        public override PointF StrikePoint(float aimY) { return new PointF(Bite.X, aimY < -60f ? aimY : Bite.Y); }
        // 跳んで近づき、跳んで戻るときの高さ（k = 0〜1。1 で相手に届く）
        public float Leap(float k, float aimY) { return (float)Math.Sin(Math.PI * k) * 9f + k * (Bite.Y - StrikePoint(aimY).Y); }
        protected override bool CustomDeath { get { return true; } }

        protected override void Draw(Graphics g, Anim a)
        {
            GraphicsState st = g.Save();
            g.ScaleTransform(S, S);
            g.TranslateTransform(0, 10f * a.fall);
            Color body = Tone(Coat, a), dark = Tone(Shade, a);
            float breath = (float)Math.Sin(a.time * 3) * 1.2f;
            float sway = (float)Math.Sin(a.time * 2.1f) * (1 - a.fall);       // しっぽ。立っている間、足は動かさない（その場で足踏みして見えるため）
            float L = a.fall > 0 ? 0 : a.strike;                              // 跳びかかる間は、足を前後に開く

            // 奥の脚
            Lines(g, Gleam(dark, 15, a), 6, new PointF(16, -26), new PointF(14 + 20 * L, -12 * L));
            Lines(g, Gleam(dark, -26, a), 6, new PointF(-24, -26), new PointF(-27 - 5 * L, 0));
            // 尾
            PointF[] tail = lion
                ? new[] { new PointF(-34, -36), new PointF(-50 + 1.5f * sway, -30), new PointF(-56 + 4 * sway, -14) }
                : new[] { new PointF(-34, -36), new PointF(-52, -40 + 2 * sway), new PointF(-60, -30 + 5 * sway) };
            using (Pen p = MakePen(Gleam(body, -50, a), lion ? 4 : 7)) g.DrawCurve(p, tail);
            if (lion) Circle(g, dark, new PointF(-56 + 4 * sway, -12), 4);
            // 胴
            using (Brush b = new SolidBrush(body)) g.FillEllipse(b, -38, -46 + breath, 70, 26);
            Polish(g, a, new RectangleF(-38, -46 + breath, 70, 26));
            // 手前の脚
            PointF fore = new PointF(22 + 22 * L, -15 * L), hind = new PointF(-18 - 14 * L, 0);
            Lines(g, Gleam(body, 21, a), 7, new PointF(20, -26), fore);
            Lines(g, Gleam(body, -19, a), 7, new PointF(-20, -26), hind);
            LegShine(g, a, new PointF(20, -26), fore);
            LegShine(g, a, new PointF(-20, -26), hind);
            // 頭（振りかぶりで引き、噛みつきで前へ、倒れると下がる）
            float hx = 36 - a.windup * 6 + a.strike * 14 - a.recoil * 6;
            float hy = -46 - a.windup * 4 + a.strike * 4 + breath;
            hx = Lerp(hx, 44, a.fall); hy = Lerp(hy, -10, a.fall);
            if (lion) using (Brush b = new SolidBrush(dark)) g.FillEllipse(b, hx - 16, hy - 16, 30, 30);   // たてがみ
            using (Brush b = new SolidBrush(body)) g.FillEllipse(b, hx - 10, hy - 10, 20, 18);
            Polish(g, a, new RectangleF(hx - 10, hy - 10, 20, 18));
            float jaw = Math.Max(a.strike, a.windup * 0.4f) * 0.6f;
            Poly(g, Gleam(body, hx + 14, a), new PointF(hx + 6, hy - 6), new PointF(hx + 22, hy - 2), new PointF(hx + 8, hy + 2));
            Poly(g, dark, new PointF(hx + 6, hy + 2), Add(new PointF(hx + 6, hy + 2), Dir(0.3f + jaw, 14)), new PointF(hx + 4, hy + 6));
            if (!lion) Poly(g, dark, new PointF(hx - 6, hy - 8), new PointF(hx - 2, hy - 20), new PointF(hx + 2, hy - 8));   // 狼の耳
            if (a.fall < 0.5f) Circle(g, Tone(lion ? Color.Gold : Color.FromArgb(230, 200, 60), a), new PointF(hx + 4, hy - 3), 1.8f);
            else Line(g, dark, 1.5f, new PointF(hx + 1, hy - 3), new PointF(hx + 7, hy - 3));
            g.Restore(st);
        }
    }

    class SirenFig : Humanoid
    {
        // 壺絵（黒像式）での見た目
        internal override VaseLook Vase { get { return new VaseLook { head = VaseHead.Woman, white = true, wings = true, talons = true, rock = true }; } }

        public SirenFig()
        {
            height = 0.9f; color = Color.FromArgb(221, 160, 221); lift = 12f; defaultWeapon = WeaponKind.Claw;
        }
        public override float Top { get { return -100f * height - lift; } }
        public override float MaxLunge { get { return 6f; } }
        public override PointF Mouth { get { return new PointF(12f, -86f); } }
        protected override bool CustomDeath { get { return true; } }

        protected override void Draw(Graphics g, Anim a)
        {
            // 岩は動かさず、本体だけが岩から落ちる
            Anim rockAnim = new Anim { time = a.time, dir = a.dir, alpha = a.alpha };
            using (Brush b = new SolidBrush(Tone(Color.FromArgb(105, 105, 115), rockAnim))) g.FillEllipse(b, -26, -15, 52, 20);
            using (Pen p = new Pen(Tone(Color.FromArgb(70, 70, 80), rockAnim), 1.5f)) g.DrawArc(p, -26, -15, 52, 20, 180, 180);

            GraphicsState st = g.Save();
            if (a.fall > 0)
            {
                g.TranslateTransform(5f * a.fall, lift * a.fall);
                g.RotateTransform(-86f * a.fall, MatrixOrder.Prepend);
                g.TranslateTransform(40f * a.fall, 0);
            }
            base.Draw(g, a);
            g.Restore(st);
        }

        protected override void DrawBehind(Graphics g, Rig r, Anim a)
        {
            // 羽根の翼
            PointF s = r.shoulder;
            float f = (float)Math.Sin(a.time * 3) * 3;
            PointF[] wing = {
                s, new PointF(s.X - 20, s.Y - 20 + f), new PointF(s.X - 34, s.Y - 8 + f), new PointF(s.X - 30, s.Y + 6),
                new PointF(s.X - 24, s.Y + 14), new PointF(s.X - 14, s.Y + 16),
            };
            Poly(g, Tone(Color.FromArgb(215, 195, 225), a), wing);
            using (Pen p = MakePen(Tone(Color.FromArgb(160, 130, 175), a), 1.2f))
                for (int i = 2; i < wing.Length; i++) g.DrawLine(p, s, wing[i]);
            // 長い髪
            PointF h = r.head;
            using (Pen p = MakePen(Tone(Color.FromArgb(130, 60, 150), a), 2.2f))
                for (int i = 0; i < 3; i++)
                    g.DrawBezier(p, h.X - 2, h.Y - r.headR, h.X - 14 - i * 3, h.Y - 4, h.X - 8 - i * 4, h.Y + 12 + (float)Math.Sin(a.time * 2 + i) * 3, h.X - 16 - i * 4, h.Y + 26);
        }

        protected override void DrawFeet(Graphics g, Rig r, Anim a, Color c, float w)
        {
            Color talon = Tone(Color.FromArgb(230, 200, 120), a);
            foreach (PointF f in new[] { r.lFoot, r.rFoot })
                for (int i = -1; i <= 1; i++) Line(g, talon, 1.2f, f, new PointF(f.X + 3 + i * 3, f.Y + 1));
        }
    }

    // ライストリュゴネス: 灰緑の肌の巨人。目は2つで、牙をむく
    class LaestrygonianFig : PolyphemusFig
    {
        // 壺絵（黒像式）での見た目
        internal override VaseLook Vase { get { return new VaseLook { head = VaseHead.Giant, hide = true }; } }

        public LaestrygonianFig() { height = 1.85f; color = Color.FromArgb(115, 135, 105); }

        protected override void DrawHead(Graphics g, Rig r, Anim a, Color c, float w)
        {
            PointF h = r.head; float R = r.headR;
            Circle(g, c, h, R);
            using (Pen p = MakePen(Tone(Darken(color, 0.55f), a), 2f)) g.DrawEllipse(p, h.X - R, h.Y - R, R * 2, R * 2);
            bool squint = a.recoil > 0.3f || a.fall > 0;
            foreach (float ex in new[] { 0.05f, 0.55f })
            {
                PointF eye = new PointF(h.X + R * ex, h.Y - R * 0.2f);
                if (squint) Line(g, Tone(Color.FromArgb(40, 30, 20), a), 2.5f, new PointF(eye.X - R * 0.18f, eye.Y), new PointF(eye.X + R * 0.18f, eye.Y));
                else Circle(g, Tone(Color.FromArgb(200, 40, 30), a), eye, R * 0.14f);
            }
            Line(g, Tone(Darken(color, 0.4f), a), 2.5f, new PointF(h.X + R * 0.05f, h.Y + R * 0.5f), new PointF(h.X + R * 0.8f, h.Y + R * 0.45f));
            Color tusk = Tone(Color.FromArgb(240, 235, 210), a);
            Poly(g, tusk, new PointF(h.X + R * 0.2f, h.Y + R * 0.45f), new PointF(h.X + R * 0.28f, h.Y + R * 0.2f), new PointF(h.X + R * 0.36f, h.Y + R * 0.45f));
            Poly(g, tusk, new PointF(h.X + R * 0.6f, h.Y + R * 0.43f), new PointF(h.X + R * 0.68f, h.Y + R * 0.18f), new PointF(h.X + R * 0.76f, h.Y + R * 0.43f));
        }
    }

    // 太陽神ヘリオスの牛: 金色の毛並みと、日輪のような角の牛
    class CattleFig : Figure
    {
        // 壺絵（黒像式）: VaseBeasts で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseBeasts.Cattle(c, a); }
        public CattleFig() { height = 1.0f; }
        public override float Top { get { return -66f; } }
        public override float CenterY { get { return -32f; } }
        public override float HalfWidth { get { return 42f; } }
        public override PointF Mouth { get { return new PointF(46f, -40f); } }
        public override float MaxLunge { get { return 6f; } }
        protected override bool CustomDeath { get { return true; } }

        protected override void Draw(Graphics g, Anim a)
        {
            GraphicsState st = g.Save();
            g.TranslateTransform(0, 10f * a.fall);
            Color body = Tone(Color.FromArgb(225, 180, 70), a);
            Color dark = Tone(Color.FromArgb(160, 115, 40), a);
            float breath = (float)Math.Sin(a.time * 2) * 1f;
            float sway = (float)Math.Sin(a.time * 2.1f) * (1 - a.fall);       // しっぽ。足は動かさない
            Lines(g, dark, 6, new PointF(16, -26), new PointF(13, 0));
            Lines(g, dark, 6, new PointF(-22, -26), new PointF(-25, 0));
            using (Pen p = MakePen(body, 3)) g.DrawCurve(p, new[] { new PointF(-36, -40), new PointF(-44 + sway, -30), new PointF(-42 + 4 * sway, -16) });
            using (Brush b = new SolidBrush(body)) g.FillEllipse(b, -38, -50 + breath, 72, 30);
            Lines(g, body, 7, new PointF(20, -26), new PointF(21, 0));
            Lines(g, body, 7, new PointF(-18, -26), new PointF(-17, 0));
            float hx = Lerp(38 - a.recoil * 6, 44, a.fall), hy = Lerp(-44 + breath, -10, a.fall);
            using (Brush b = new SolidBrush(body)) g.FillEllipse(b, hx - 11, hy - 10, 22, 20);
            using (Brush b = new SolidBrush(Tone(Color.FromArgb(240, 205, 160), a))) g.FillEllipse(b, hx + 3, hy - 2, 12, 9);   // 鼻先
            Color horn = Tone(Color.FromArgb(255, 235, 150), a);
            using (Pen p = MakePen(horn, 2.5f))
            {
                g.DrawArc(p, hx - 14, hy - 20, 14, 14, 180, 120);
                g.DrawArc(p, hx - 2, hy - 20, 14, 14, 240, 120);
            }
            if (a.fall < 0.5f) Circle(g, Tone(Color.FromArgb(60, 40, 20), a), new PointF(hx + 2, hy - 3), 1.8f);
            else Line(g, dark, 1.5f, new PointF(hx - 1, hy - 3), new PointF(hx + 5, hy - 3));
            g.Restore(st);
        }
    }

    // ほかのキュクロプス: ポリュペモスの色違い（灰色がかった青緑の肌）で、少し小柄
    class CyclopsFig : PolyphemusFig
    {
        public CyclopsFig() { height = 1.8f; color = Color.FromArgb(120, 150, 140); }
    }

    class PolyphemusFig : Humanoid
    {
        // 壺絵（黒像式）での見た目
        internal override VaseLook Vase { get { return new VaseLook { head = VaseHead.Cyclops, hide = true }; } }

        public PolyphemusFig()
        {
            height = 2.0f; color = Color.FromArgb(205, 133, 63); thick = 4.5f; headScale = 1.25f; defaultWeapon = WeaponKind.Club;
        }
        public override PointF Mouth { get { return new PointF(20f, -180f); } }

        protected override void DrawHead(Graphics g, Rig r, Anim a, Color c, float w)
        {
            PointF h = r.head; float R = r.headR;
            Circle(g, c, h, R);
            using (Pen p = MakePen(Tone(Darken(color, 0.55f), a), 2f)) g.DrawEllipse(p, h.X - R, h.Y - R, R * 2, R * 2);
            PointF eye = new PointF(h.X + R * 0.3f, h.Y - R * 0.15f);
            bool squint = a.recoil > 0.3f || a.fall > 0;
            Line(g, Tone(Darken(color, 0.4f), a), 4f, new PointF(eye.X - R * 0.6f, eye.Y - R * 0.55f), new PointF(eye.X + R * 0.6f, eye.Y - R * 0.45f));
            if (squint)
            {
                Line(g, Tone(Color.FromArgb(60, 20, 10), a), 3f, new PointF(eye.X - R * 0.45f, eye.Y), new PointF(eye.X + R * 0.45f, eye.Y));
            }
            else
            {
                using (Brush b = new SolidBrush(Tone(Color.WhiteSmoke, a))) g.FillEllipse(b, eye.X - R * 0.48f, eye.Y - R * 0.36f, R * 0.96f, R * 0.72f);
                Circle(g, Tone(Color.Black, a), new PointF(eye.X + R * 0.12f, eye.Y), R * 0.2f);
            }
            Line(g, Tone(Darken(color, 0.4f), a), 2.5f, new PointF(h.X + R * 0.1f, h.Y + R * 0.55f), new PointF(h.X + R * 0.75f, h.Y + R * 0.5f));
        }
    }

    class CursedSailorFig : Humanoid
    {
        // 壺絵（黒像式）での見た目
        internal override VaseLook Vase { get { return new VaseLook { head = VaseHead.Skull, ribs = true, fall = VaseFall.Scatter }; } }

        public CursedSailorFig() { color = Color.FromArgb(150, 195, 150); defaultWeapon = WeaponKind.Cutlass; }
        protected override bool CustomDeath { get { return true; } }

        protected override void Draw(Graphics g, Anim a)
        {
            if (a.fall <= 0) { base.Draw(g, a); return; }

            // バラバラに崩れる: 骨を1本ずつ地面へ散らばらせる
            Anim still = new Anim { time = 0, recoil = 1, fall = a.fall, alpha = a.alpha, dir = a.dir };
            Rig r = BuildRig(still);
            PointF[][] bones = {
                new[] { r.hip, r.lKnee }, new[] { r.lKnee, r.lFoot }, new[] { r.hip, r.rKnee }, new[] { r.rKnee, r.rFoot },
                new[] { r.hip, r.neckTop }, new[] { r.shoulder, r.lElbow }, new[] { r.lElbow, r.lHand },
                new[] { r.shoulder, r.rElbow }, new[] { r.rElbow, r.rHand },
            };
            Color c = Tone(color, a);
            for (int i = 0; i < bones.Length; i++)
            {
                float sx = -34 + i * 8;
                float len = 12 + (i % 3) * 4;
                PointF t1 = new PointF(sx, -2), t2 = new PointF(sx + len * (float)Math.Cos(i * 1.3f), -2 - Math.Abs(len * (float)Math.Sin(i * 1.3f)) * 0.2f);
                Line(g, c, 3f, Mid(bones[i][0], t1, a.fall), Mid(bones[i][1], t2, a.fall));
            }
            PointF skull = Mid(r.head, new PointF(28, -r.headR), a.fall);
            Circle(g, Tone(Color.FromArgb(225, 225, 205), a), skull, r.headR);
            Circle(g, Tone(Color.FromArgb(30, 30, 30), a), new PointF(skull.X + r.headR * 0.3f, skull.Y - r.headR * 0.1f), r.headR * 0.25f);
        }

        protected override void DrawTorso(Graphics g, Rig r, Anim a, Color c, float w)
        {
            Line(g, c, w, r.hip, r.neckTop);
            float cs = (float)Math.Cos(r.lean), sn = (float)Math.Sin(r.lean);
            for (int i = 0; i < 3; i++)
            {
                PointF p = Mid(r.hip, r.shoulder, 0.45f + i * 0.18f);
                Line(g, c, 2f, new PointF(p.X - 7 * cs, p.Y - 7 * sn), new PointF(p.X + 7 * cs, p.Y + 7 * sn));
            }
        }

        protected override void DrawHead(Graphics g, Rig r, Anim a, Color c, float w)
        {
            PointF h = r.head; float R = r.headR;
            // バンダナの端（はためく）
            float f = (float)Math.Sin(a.time * 8) * 2;
            Color red = Tone(Color.FromArgb(170, 30, 30), a);
            Lines(g, red, 2.2f, new PointF(h.X - R * 0.8f, h.Y - R * 0.4f), new PointF(h.X - R * 1.8f, h.Y - R * 0.1f + f), new PointF(h.X - R * 2.4f, h.Y + R * 0.3f - f));
            Circle(g, Tone(Color.FromArgb(225, 225, 205), a), h, R);
            using (Brush b = new SolidBrush(red)) g.FillPie(b, h.X - R * 1.05f, h.Y - R * 1.1f, R * 2.1f, R * 2.0f, 180, 180);
            Circle(g, Tone(Color.FromArgb(30, 30, 30), a), new PointF(h.X + R * 0.45f, h.Y + R * 0.1f), R * 0.28f);
            Circle(g, Tone(Color.FromArgb(30, 30, 30), a), new PointF(h.X - R * 0.05f, h.Y + R * 0.1f), R * 0.2f);
            Line(g, Tone(Color.FromArgb(60, 60, 60), a), 1.2f, new PointF(h.X + R * 0.1f, h.Y + R * 0.7f), new PointF(h.X + R * 0.8f, h.Y + R * 0.6f));
        }
    }

    class ScyllaFig : Figure
    {
        // 壺絵（黒像式）: VaseBeasts で描く
        internal override bool HasVase { get { return true; } }
        internal override void PaintVase(SKCanvas c, Anim a) { VaseBeasts.Scylla(c, a); }
        internal override SKRect VaseBox { get { return new SKRect(-175, -185, 205, 30); } }
        public ScyllaFig() { height = 1.4f; }
        public override float Top { get { return -140f; } }
        public override float CenterY { get { return -70f; } }
        public override float HalfWidth { get { return 48f; } }
        public override float MaxLunge { get { return 0f; } }
        public override PointF Mouth { get { return new PointF(50f, -78f); } }
        protected override bool CustomDeath { get { return true; } }

        // 犬の首の根本からの先端位置（0と4が手前のパーティへ噛みつく）
        static readonly PointF[] HeadBase = {
            new PointF(48, -80), new PointF(34, -112), new PointF(-38, -104), new PointF(-54, -74), new PointF(58, -50), new PointF(-60, -40),
        };

        protected override void Draw(Graphics g, Anim a)
        {
            GraphicsState st = g.Save();
            if (a.fall > 0)
            {
                g.SetClip(new RectangleF(-200, -300, 400, 300));   // 水面より下は見えない
                g.TranslateTransform(0, 150 * a.fall);
            }
            Color skin = Tone(Color.FromArgb(60, 179, 113), a);
            Color dog = Tone(Color.FromArgb(50, 125, 85), a);
            Color dogDark = Tone(Color.FromArgb(30, 80, 55), a);
            PointF waist = new PointF(0, -52);

            // 触手
            for (int i = 0; i < 6; i++)
            {
                float ex = -40 + i * 16, sw = (float)Math.Sin(a.time * 2 + i) * 6;
                PointF[] t = { new PointF(waist.X - 8 + i * 3, waist.Y + 4), new PointF(ex * 0.5f + sw, -28), new PointF(ex + sw, -8), new PointF(ex + 6 - sw, -1) };
                using (Pen p = MakePen(dogDark, 6)) g.DrawCurve(p, t);
            }
            // 犬の首と頭
            for (int i = 0; i < 6; i++)
            {
                PointF tip = HeadBase[i];
                float sw = (float)Math.Sin(a.time * 2.5f + i * 1.3f) * 4;
                tip = new PointF(tip.X + sw, tip.Y + (float)Math.Cos(a.time * 2 + i) * 3);
                if (i == 0) tip = new PointF(tip.X + a.strike * 55 - a.windup * 10, tip.Y + a.strike * 25 - a.windup * 12);
                if (i == 4) tip = new PointF(tip.X + a.strike * 85 - a.windup * 8, tip.Y + a.strike * 20 - a.windup * 10);
                PointF ctrl = new PointF(tip.X * 0.4f, (waist.Y + tip.Y) / 2 - 18);
                using (Pen p = MakePen(dog, 4.5f)) g.DrawCurve(p, new[] { new PointF(waist.X, waist.Y - 2), ctrl, tip });
                DrawDogHead(g, tip, tip.X >= 0 ? 1 : -1, (i == 0 || i == 4) ? a.strike : 0.15f, dog, dogDark, a);
            }
            // 上半身（女性）
            PointF neck = new PointF(0, -96), head = new PointF(1, -108);
            using (Pen p = MakePen(Tone(Color.FromArgb(40, 90, 60), a), 2.2f))
                for (int i = 0; i < 3; i++)
                    g.DrawBezier(p, head.X - 3, head.Y - 9, head.X - 16 - i * 3, head.Y - 2, head.X - 10 - i * 3, head.Y + 14, head.X - 18 - i * 4, head.Y + 28 + (float)Math.Sin(a.time * 2 + i) * 3);
            // 女性の胴（横向き）: くびれた腰から胸がふくらみ、肩へ細くなる。胸には海藻の帯
            float breath = (float)Math.Sin(a.time * 2.5f) * 0.6f;
            using (GraphicsPath torso = new GraphicsPath())
            {
                torso.AddLine(-6, -52, -5, -70);                                            // 背中側
                torso.AddBezier(-5, -70, -7, -80, -6, -90, -3, -95);                        // 背中〜肩
                torso.AddLine(-3, -95, 3, -95);                                             // 肩
                torso.AddBezier(3, -95, 5, -91, 12 + breath, -87, 11 + breath, -81);        // 胸の上側
                torso.AddBezier(11 + breath, -81, 10 + breath, -76, 5, -75, 4, -71);        // 胸の下側
                torso.AddBezier(4, -71, 2, -64, 3, -58, 6, -52);                            // くびれ〜腰
                torso.CloseFigure();
                using (Brush b = new SolidBrush(skin)) g.FillPath(b, torso);
                using (Pen p = MakePen(Tone(Color.FromArgb(40, 120, 80), a), 1.2f)) g.DrawPath(p, torso);
            }
            Poly(g, Tone(Color.FromArgb(35, 100, 60), a),
                new PointF(-6, -86), new PointF(8 + breath, -88), new PointF(12 + breath, -82),
                new PointF(9 + breath, -77), new PointF(-5, -78));
            Line(g, skin, 3.5f, new PointF(0, -95), neck);
            float arm = (float)Math.Sin(a.time * 3) * 0.3f;
            Lines(g, skin, 3.5f, new PointF(0, -90), Add(new PointF(0, -90), Dir(2.3f + arm, 16)), Add(Add(new PointF(0, -90), Dir(2.3f + arm, 16)), Dir(2.9f + arm, 13)));
            Lines(g, skin, 3.5f, new PointF(0, -90), Add(new PointF(0, -90), Dir(-2.1f - arm, 16)), Add(Add(new PointF(0, -90), Dir(-2.1f - arm, 16)), Dir(-2.7f, 13)));
            Circle(g, skin, head, 10);
            Circle(g, Tone(Color.Black, a), new PointF(head.X + 5, head.Y - 2), 1.4f);
            // 波
            using (Pen p = MakePen(Color.FromArgb((int)(200 * a.alpha), 120, 170, 220), 2))
            {
                PointF[] wave = new PointF[12];
                for (int i = 0; i < wave.Length; i++) wave[i] = new PointF(-60 + i * 11, -2 + (float)Math.Sin(a.time * 3 + i) * 2.5f);
                g.DrawCurve(p, wave);
            }
            g.Restore(st);
        }

        static void DrawDogHead(Graphics g, PointF p, int side, float open, Color c, Color dark, Anim a)
        {
            float jaw = 0.25f + open * 0.5f;
            Poly(g, c, new PointF(p.X - side * 4, p.Y - 5), new PointF(p.X + side * 13, p.Y - 2 - jaw * 4), new PointF(p.X + side * 2, p.Y + 3));
            Poly(g, dark, new PointF(p.X - side * 2, p.Y + 2), new PointF(p.X + side * 11, p.Y + 2 + jaw * 8), new PointF(p.X + side * 1, p.Y + 6));
            Poly(g, dark, new PointF(p.X - side * 4, p.Y - 5), new PointF(p.X - side * 7, p.Y - 12), new PointF(p.X - side * 1, p.Y - 6));
            Circle(g, Tone(Color.Yellow, a), new PointF(p.X + side * 3, p.Y - 3), 1.3f);
        }
    }

    // ローブを着た人型（キルケー・テイレシアス）
    class RobedFig : Humanoid
    {
        // 壺絵（黒像式）での見た目
        internal override VaseLook Vase { get { return new VaseLook { robe = true, fall = VaseFall.Squash }; } }

        protected Color robe, hair, skin = Color.FromArgb(240, 210, 180);
        public RobedFig() { drawLegs = false; defaultWeapon = WeaponKind.Staff; }
        protected override bool CustomDeath { get { return true; } }
        public override PointF Mouth { get { return new PointF(40f * height, -78f * height); } }

        protected override void Draw(Graphics g, Anim a)
        {
            GraphicsState st = g.Save();
            if (a.fall > 0) g.ScaleTransform(1, 1 - 0.8f * a.fall);   // ローブが崩れ落ちる
            base.Draw(g, a);
            g.Restore(st);
        }

        protected override void DrawTorso(Graphics g, Rig r, Anim a, Color c, float w)
        {
            float sway = (float)Math.Sin(a.time * 2) * 2;
            float cs = (float)Math.Cos(r.lean), sn = (float)Math.Sin(r.lean);
            PointF[] pts = {
                new PointF(r.shoulder.X - 7 * cs, r.shoulder.Y - 7 * sn), new PointF(r.shoulder.X + 7 * cs, r.shoulder.Y + 7 * sn),
                new PointF(r.hip.X + 12, r.hip.Y), new PointF(22 + sway, 0), new PointF(-20 + sway, 0), new PointF(r.hip.X - 11, r.hip.Y),
            };
            Poly(g, Tone(robe, a), pts);
            using (Pen p = MakePen(Tone(Darken(robe, 0.6f), a), 1.5f)) g.DrawPolygon(p, pts);
            Line(g, Tone(Color.FromArgb(212, 175, 55), a), 2f, new PointF(r.hip.X - 11, r.hip.Y), new PointF(r.hip.X + 12, r.hip.Y));
        }
    }

    class CirceFig : RobedFig
    {
        // 壺絵（黒像式）での見た目
        internal override VaseLook Vase { get { return new VaseLook { head = VaseHead.Woman, white = true, robe = true, fall = VaseFall.Squash }; } }

        public CirceFig()
        {
            color = Color.FromArgb(170, 60, 220); robe = Color.FromArgb(148, 0, 211); hair = Color.FromArgb(40, 15, 50);
            staffOrb = Color.Magenta;
        }

        protected override void DrawBehind(Graphics g, Rig r, Anim a)
        {
            PointF h = r.head;
            using (Pen p = MakePen(Tone(hair, a), 2.5f))
                for (int i = 0; i < 4; i++)
                    g.DrawBezier(p, h.X, h.Y - r.headR, h.X - 14 - i * 2, h.Y - 6, h.X - 8 - i * 3, h.Y + 14, h.X - 12 - i * 3, h.Y + 34 + (float)Math.Sin(a.time * 2 + i) * 3);
        }

        protected override void DrawHead(Graphics g, Rig r, Anim a, Color c, float w)
        {
            PointF h = r.head; float R = r.headR;
            Circle(g, Tone(skin, a), h, R);
            using (Brush b = new SolidBrush(Tone(hair, a))) g.FillPie(b, h.X - R * 1.05f, h.Y - R * 1.1f, R * 2.1f, R * 1.9f, 170, 200);
            Circle(g, Tone(Color.FromArgb(120, 0, 160), a), new PointF(h.X + R * 0.5f, h.Y - R * 0.05f), R * 0.15f);
            Line(g, Tone(Color.FromArgb(200, 50, 90), a), 1.4f, new PointF(h.X + R * 0.5f, h.Y + R * 0.5f), new PointF(h.X + R * 0.85f, h.Y + R * 0.45f));
        }
    }

    // カリュプソー: 編んだ長い金の髪に、緑の衣と花の冠。杖は持たない
    class CalypsoFig : RobedFig
    {
        // 壺絵（黒像式）での見た目
        internal override VaseLook Vase { get { return new VaseLook { head = VaseHead.Woman, white = true, robe = true, trim = 2, fall = VaseFall.Squash }; } }

        public CalypsoFig()
        {
            color = Color.FromArgb(70, 160, 110); robe = Color.FromArgb(60, 140, 95); hair = Color.FromArgb(200, 160, 80);
            defaultWeapon = WeaponKind.None;
        }

        protected override void DrawBehind(Graphics g, Rig r, Anim a)
        {
            PointF h = r.head;
            using (Pen p = MakePen(Tone(hair, a), 3f))
                for (int i = 0; i < 3; i++)
                    g.DrawBezier(p, h.X, h.Y - r.headR, h.X - 13 - i * 2, h.Y - 4, h.X - 7 - i * 3, h.Y + 16, h.X - 11 - i * 3, h.Y + 40 + (float)Math.Sin(a.time * 1.5 + i) * 2);
        }

        protected override void DrawHead(Graphics g, Rig r, Anim a, Color c, float w)
        {
            PointF h = r.head; float R = r.headR;
            Circle(g, Tone(skin, a), h, R);
            using (Brush b = new SolidBrush(Tone(hair, a))) g.FillPie(b, h.X - R * 1.05f, h.Y - R * 1.1f, R * 2.1f, R * 1.9f, 170, 200);
            for (int i = 0; i < 4; i++) Circle(g, Tone(Color.FromArgb(250, 235, 240), a), new PointF(h.X - R * 0.8f + i * R * 0.5f, h.Y - R * 0.75f - (i % 3 == 0 ? 0 : R * 0.2f)), R * 0.2f);
            Circle(g, Tone(Color.FromArgb(40, 90, 70), a), new PointF(h.X + R * 0.5f, h.Y - R * 0.05f), R * 0.14f);
            Line(g, Tone(Color.FromArgb(200, 80, 90), a), 1.3f, new PointF(h.X + R * 0.5f, h.Y + R * 0.5f), new PointF(h.X + R * 0.85f, h.Y + R * 0.45f));
        }
    }

    // ヘルメース: つばの広い旅の帽子と、翼のあるサンダル、2匹の蛇がからむ伝令の杖
    class HermesFig : Humanoid
    {
        // 壺絵（黒像式）での見た目
        internal override VaseLook Vase { get { return new VaseLook { head = VaseHead.Traveller, beard = true, herald = true, trim = 2, fall = VaseFall.Fade }; } }

        public HermesFig() { color = Color.FromArgb(235, 195, 90); defaultWeapon = WeaponKind.Staff; }

        static readonly Color Feather = Color.FromArgb(250, 250, 245);

        protected override void DrawBehind(Graphics g, Rig r, Anim a)
        {
            // 肩から背中へ流れる短い外套
            float f = (float)Math.Sin(a.time * 4) * 2;
            Poly(g, Tone(Color.FromArgb(170, 60, 60), a), new PointF(r.shoulder.X + 4, r.shoulder.Y - 1), new PointF(r.shoulder.X - 4, r.shoulder.Y - 1),
                 new PointF(r.shoulder.X - 18 + f, r.shoulder.Y + 28), new PointF(r.hip.X - 4, r.hip.Y + 4));
        }

        protected override void DrawFeet(Graphics g, Rig r, Anim a, Color c, float w)
        {
            float flap = (float)Math.Sin(a.time * 9) * 2;
            foreach (PointF p in new[] { r.lFoot, r.rFoot })
            {
                Line(g, c, w, p, new PointF(p.X + 5, p.Y));
                Poly(g, Tone(Feather, a), new PointF(p.X, p.Y - 2), new PointF(p.X - 13, p.Y - 13 + flap), new PointF(p.X - 11, p.Y - 5 + flap * 0.5f), new PointF(p.X - 4, p.Y - 1));
            }
        }

        protected override void DrawHead(Graphics g, Rig r, Anim a, Color c, float w)
        {
            base.DrawHead(g, r, a, c, w);
            PointF h = r.head; float R = r.headR;
            Color hat = Tone(Color.FromArgb(150, 110, 60), a);
            using (Brush b = new SolidBrush(hat)) g.FillPie(b, h.X - R * 0.95f, h.Y - R * 1.55f, R * 1.9f, R * 1.9f, 180, 180);
            Line(g, hat, 2.6f, new PointF(h.X - R * 1.7f, h.Y - R * 0.45f), new PointF(h.X + R * 1.8f, h.Y - R * 0.65f));
            Poly(g, Tone(Feather, a), new PointF(h.X + R * 0.1f, h.Y - R * 0.8f), new PointF(h.X - R * 1.5f, h.Y - R * 2.1f), new PointF(h.X - R * 1.2f, h.Y - R * 1.3f), new PointF(h.X - R * 0.5f, h.Y - R * 0.65f));
        }

        protected override void DrawFront(Graphics g, Rig r, Anim a, Color c, float w)
        {
            if (a.hideWeapon || a.pig) return;
            // 杖の先: 8の字にからみ、上が開いた2匹の蛇
            PointF top = Add(r.rHand, Dir(r.weaponAngle, WeaponLength(WeaponKind.Staff))), up = Dir(r.weaponAngle, 1);
            Color gold = Tone(Color.FromArgb(235, 200, 70), a);
            Ring(g, gold, 1.8f, new PointF(top.X + up.X * 4, top.Y + up.Y * 4), 4f);
            foreach (int side in new[] { -1, 1 })
            {
                PointF n = new PointF(-up.Y * side, up.X * side);
                Lines(g, gold, 1.8f, new PointF(top.X + up.X * 8, top.Y + up.Y * 8), new PointF(top.X + up.X * 11 + n.X * 4, top.Y + up.Y * 11 + n.Y * 4),
                      new PointF(top.X + up.X * 15 + n.X * 3.5f, top.Y + up.Y * 15 + n.Y * 3.5f), new PointF(top.X + up.X * 17 + n.X * 0.8f, top.Y + up.Y * 17 + n.Y * 0.8f));
            }
        }
    }

    class TeiresiasFig : RobedFig
    {
        // 壺絵（黒像式）での見た目
        internal override VaseLook Vase { get { return new VaseLook { head = VaseHead.Elder, robe = true, fall = VaseFall.Squash }; } }

        public TeiresiasFig()
        {
            height = 0.95f; color = Color.FromArgb(230, 230, 220); robe = Color.FromArgb(220, 220, 210); hair = Color.WhiteSmoke;
            leanBias = 0.12f;
        }

        protected override void DrawHead(Graphics g, Rig r, Anim a, Color c, float w)
        {
            PointF h = r.head; float R = r.headR;
            using (Pen p = MakePen(Tone(hair, a), 2f))
                for (int i = 0; i < 3; i++) g.DrawBezier(p, h.X - R * 0.5f, h.Y - R * 0.8f, h.X - R * 1.4f, h.Y, h.X - R * 1.2f - i * 2, h.Y + R, h.X - R * 1.5f - i * 2, h.Y + R * 1.8f);
            Circle(g, Tone(skin, a), h, R);
            // 長い白ひげ
            Poly(g, Tone(Color.White, a), new PointF(h.X - R * 0.2f, h.Y + R * 0.2f), new PointF(h.X + R * 1.0f, h.Y + R * 0.3f), new PointF(h.X + R * 0.2f, h.Y + R * 3.0f));
            // 閉じた目
            Line(g, Tone(Color.FromArgb(90, 70, 60), a), 1.5f, new PointF(h.X + R * 0.25f, h.Y - R * 0.15f), new PointF(h.X + R * 0.75f, h.Y - R * 0.1f));
        }
    }

    // エルペーノールの霊: Shade と同じ姿で、少し青い
    class ElpenorFig : ShadeFig
    {
        // 壺絵（黒像式）での見た目
        internal override VaseLook Vase { get { return new VaseLook { ghost = true, wings = true, trim = 2, fall = VaseFall.Fade }; } }

        public ElpenorFig() { color = Color.FromArgb(185, 210, 245); }
    }

    class ShadeFig : Humanoid
    {
        // 壺絵（黒像式）での見た目
        internal override VaseLook Vase { get { return new VaseLook { ghost = true, wings = true, fall = VaseFall.Fade }; } }

        public ShadeFig() { color = Color.FromArgb(225, 230, 245); drawLegs = false; defaultWeapon = WeaponKind.None; }
        protected override bool CustomDeath { get { return true; } }

        protected override void Draw(Graphics g, Anim a)
        {
            float saved = a.alpha;
            a.alpha *= 0.45f * (1 - a.fall);
            lift = 8 + (float)Math.Sin(a.time * 2.2f) * 5 + a.fall * 30;   // 死亡時は霧散しながら昇る
            base.Draw(g, a);
            a.alpha = saved;
        }

        protected override void DrawBehind(Graphics g, Rig r, Anim a)
        {
            // 足の代わりの揺らめく尾
            float t = a.time * 4;
            PointF[] tail = {
                new PointF(r.hip.X - 8, r.hip.Y - 4), new PointF(r.hip.X + 9, r.hip.Y - 4),
                new PointF(r.hip.X + 6 + (float)Math.Sin(t) * 4, r.hip.Y + 18),
                new PointF(r.hip.X + (float)Math.Sin(t + 1) * 6, r.hip.Y + 34),
                new PointF(r.hip.X - 6 + (float)Math.Sin(t + 2) * 4, r.hip.Y + 16),
            };
            using (Brush b = new SolidBrush(Tone(color, a))) g.FillClosedCurve(b, tail);
        }

        protected override void DrawHead(Graphics g, Rig r, Anim a, Color c, float w)
        {
            Circle(g, c, r.head, r.headR);
            Circle(g, Tone(Color.FromArgb(30, 30, 50), a), new PointF(r.head.X + r.headR * 0.2f, r.head.Y - r.headR * 0.1f), r.headR * 0.22f);
            Circle(g, Tone(Color.FromArgb(30, 30, 50), a), new PointF(r.head.X + r.headR * 0.65f, r.head.Y - r.headR * 0.1f), r.headR * 0.18f);
        }
    }

    // 未登録の敵: 頭に表示グラフの文字を描いた灰色のスティックマン
    class GenericFig : Humanoid
    {
        // 壺絵（黒像式）での見た目
        internal override VaseLook Vase { get { return new VaseLook { head = VaseHead.Letter }; } }

        public GenericFig() { color = Color.Silver; }

        protected override void DrawHead(Graphics g, Rig r, Anim a, Color c, float w)
        {
            Circle(g, Tone(Color.FromArgb(70, 70, 70), a), r.head, r.headR);
            Ring(g, c, w * 0.8f, r.head, r.headR);
            if (entity != null) Text(g, entity.graphOrig.ToString(), 9f, c, r.head, a);
        }
    }
}
