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
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

namespace Maze
{
    //
    // 画面左の戦闘ビュー。入力はブロックせず、Play() が呼ばれるたびに新しい場面へ即座に切り替える。
    //
    class BattleView
    {
        const float BaseScale = 1.05f;
        const float FallMs = 300f;          // 撃破されて倒れ込む時間
        const float FallSceneMs = 700f;     // 穴に落ちる場面の長さ
        const float BlowMs = 270f;          // Dwarf が壁をたたく間隔。「がんがんがん」で3回（音は Sfx.DigKnock が同じ間隔で3回分）
        const float TitleMs = 1600f;        // 階名タイトルを出している時間

        class Actor
        {
            public Entity e;            // Entity でないもの（穴・岩の壁・階段）は null
            public Figure fig;
            public float x;
            public int dir;
            public float phase;
            public string label;
            public bool hpBar = true;   // HP バーを出すか（物・穴・壁・階段は出さない）
            public bool labelTop;       // 名前を絵の上に出す（階段）
            public bool backdrop;       // 背景として一番奥に描く（階段）
            public bool frontRow;       // 手前の地面に置く（待機画面の拾えるもの・祭壇）
            public int labelRow;        // 手前の列の名前を上下にずらして重ならないようにする
            public float labelX;        // 手前の列の名前の中心（LayoutFrontLabels が決める）
            public float nameShift;     // 足元の名前・HP バーを横にずらす量（LayoutNameLabels が決める。近くの者の名前と重ならないように）
        }

        class Sched
        {
            public CombatEvent ev;
            public Actor atk, def;
            public float start, dur;
            public Figure itemFig;      // 手に持つ・飛んでいく物の絵（Use・Give・Embed）
        }

        class Lane
        {
            public float groundY, scale;
            public bool hero;           // Hero が関わる段（表示の優先度が高い）
            public List<Actor> actors = new List<Actor>();  // 奥から手前の順
            public List<Sched> evs = new List<Sched>();
        }

        // 1フレーム分の位置の動き（Anim は姿勢、Motion は位置・大きさ・回転）
        class Motion
        {
            public float off, yoff, rot;
            public float scale = 1f, alpha = 1f;
            public bool hidden;
            public float turn = 1f;     // 体の向き（横の縮み）。1 → -1 → 1 で、くるりと1回まわる
        }

        readonly PictureBox pic;
        readonly Logic logic;
        readonly Timer timer;
        readonly Stopwatch clock = Stopwatch.StartNew();
        long sceneStart;
        List<Lane> lanes = new List<Lane>();
        Bitmap bg;
        int bgFloor = -1, bgLaneCount = -1;
        bool bgVase;
        int lastFloor = -1;             // 前回の場面の階（変わったら階名タイトルを出す）
        long titleStart = -100000;
        // 8階で海の上にいる間は、島とは別の背景にする（階の番号のかわり。嵐の海は StormScene）
        const int SeaScene = 80, StormScene = 81;
        const int PalaceScene = 90;     // 9階の、王の宮殿の中
        const int VoyageScene = 82;     // 9階から10階への船旅（夜の海）
        const int HallScene = 100, BedScene = 101;      // 10階の、屋敷の大広間と、夫婦の寝室
        int SceneFloor
        {
            get
            {
                if (voyaging) return VoyageScene;
                if (washed) return StormScene;
                if (logic.isInPalace) return PalaceScene;
                if (logic.isInHall) return HallScene;
                if (logic.isInBedroom) return BedScene;
                if (logic.floor != 8 || !logic.maze.isSea(logic.hero.xpos, logic.hero.ypos)) return logic.floor;
                return logic.polyphemusQuest.poseidonWrath ? StormScene : SeaScene;
            }
        }
        bool washed;                    // 今の場面は、筏が大波に流されたところ（浜に打ち上げられて Hero がもう陸にいても、海の絵で見せる）
        bool voyaging;                  // 今の場面は船旅（Hero はもう10階の浜にいるが、海の絵で見せる）
        static bool IsSeaScene(int floor) { return floor == SeaScene || floor == StormScene || floor == VoyageScene; }
        List<CombatEvent> later;        // 大きな場面（船旅・弓の競技・再会）のあとに見せる、同じターンのほかの出来事
        long laterAt;
        int fallFloor = -1;             // Hero が穴に落ちた場面は、落ちる前の階の背景で描く

        public BattleView(PictureBox pic, Logic logic)
        {
            this.pic = pic;
            this.logic = logic;
            pic.Paint += OnPaint;
            timer = new Timer();
            timer.Interval = 33;
            timer.Tick += (s, e) => pic.Invalidate();
            timer.Start();
        }

        public void Play(List<CombatEvent> events)
        {
            List<Sfx> only = events.Where(ev => ev.kind == CombatKind.Sound).Select(ev => ev.sound).ToList();   // 絵のない音
            events = events.Where(ev => ev.kind != CombatKind.Sound && Visible(ev)).ToList();
            later = null;
            // 船旅・弓の競技・再会は、その場面だけを画面いっぱいに見せて、ほかの出来事はそのあとに続ける
            CombatEvent big = events.FirstOrDefault(ev => ev.kind == CombatKind.Voyage || ev.kind == CombatKind.AxeShot || ev.kind == CombatKind.Reunion);
            if (big != null)
            {
                later = events.Where(ev => ev != big && ev.kind != CombatKind.Voyage).ToList();
                laterAt = clock.ElapsedMilliseconds + (long)(SoloDuration(big) + (big.kind == CombatKind.Voyage ? TitleMs : big.kind == CombatKind.Reunion ? 1500 : 500));
                events = new List<CombatEvent> { big };
            }
            Show(events, only);
        }

        void Show(List<CombatEvent> events, List<Sfx> only)
        {
            long now = clock.ElapsedMilliseconds;
            CombatEvent heroFall = events.FirstOrDefault(ev => ev.kind == CombatKind.Fall && ev.attacker == logic.hero);
            fallFloor = heroFall != null ? heroFall.floor : -1;
            washed = events.Any(ev => ev.kind == CombatKind.Wave && ev.crew != null);
            voyaging = events.Any(ev => ev.kind == CombatKind.Voyage);
            foreach (Lane lane in lanes)
            {
                foreach (Actor a in lane.actors) if (a.fig != null) a.fig.ReleaseVase();
                foreach (Sched s in lane.evs) if (s.itemFig != null) s.itemFig.ReleaseVase();
            }
            lanes = events.Count > 0 ? Build(events) : BuildIdle();
            sceneStart = now;
            SoundFx.PlayScene(CollectSounds(only));   // 鳴らす音がなければ何もしない（前の音はそのまま）
            if (lastFloor != logic.floor)
            {
                // 階が変わった（階段・落下・ロード）。落下の場面のあとに階名を出す
                if (lastFloor != -1) titleStart = now + (long)(heroFall != null ? FallSceneMs : voyaging ? SoloDuration(events[0]) : 0);
                lastFloor = logic.floor;
            }
            pic.Invalidate();
        }

        //
        // 効果音: 表示する場面の各イベントから（音, 鳴らす時刻ms）を集める。時刻はアニメーションに合わせる
        //
        List<KeyValuePair<Sfx, float>> CollectSounds(List<Sfx> only)
        {
            List<KeyValuePair<Sfx, float>> cues = new List<KeyValuePair<Sfx, float>>();
            foreach (Lane lane in lanes)
                foreach (Sched s in lane.evs)
                {
                    float t0 = s.start, D = s.dur;
                    CombatEvent ev = s.ev;
                    switch (ev.kind)
                    {
                        case CombatKind.Pickup:
                        {
                            // 物が手元に届く頃に鳴らす
                            Sfx? pick = PickupSound(ev.item);
                            if (pick.HasValue) Cue(cues, pick.Value, t0 + 0.55f * D);
                            break;
                        }
                        case CombatKind.Use:
                            if (ev.effect == UseEffect.Lyre) { if (ev.success) Cue(cues, Sfx.LyreCharm, t0 + 0.15f * D); break; }
                            Cue(cues, ev.item is Scroll ? Sfx.Scroll : ev.item is LotusFruit || ev.item is Ambrosia ? Sfx.Eat : Sfx.Drink, t0 + 0.1f * D);
                            // 効果の音は、絵に効果が出る頃（55%）に続ける。効かなかったときは鳴らさない
                            if (!ev.success || ev.effect == UseEffect.None || ev.effect == UseEffect.Lotus) break;
                            Cue(cues, ev.effect == UseEffect.Poison || ev.effect == UseEffect.LoseStrength || ev.effect == UseEffect.Amnesia || ev.effect == UseEffect.Sleep
                                      ? Sfx.BadEffect : Sfx.GoodEffect, t0 + 0.58f * D);
                            break;
                        case CombatKind.Fall: Cue(cues, ev.charybdis ? Sfx.Vortex : Sfx.Fall, t0); break;
                        case CombatKind.Dig:
                            if (ev.dig == DigStage.Knock) Cue(cues, Sfx.DigKnock, t0 + 0.5f * BlowMs);      // 3回分で1つの音
                            else Cue(cues, ev.dig == DigStage.Break ? Sfx.DigBreak : Sfx.Coin, t0 + 0.5f * D);
                            break;
                        case CombatKind.Talk:
                            // 笛は Satyr だけ。ほかの者の台詞は無音
                            if (ev.attacker is Satyr sa) Cue(cues, sa.isQuestGiver ? Sfx.SilenosPipe : Sfx.SatyrPipe, t0);
                            else if (ev.attacker is Hermes) Cue(cues, Sfx.Sage, t0);
                            else if (ev.text != null && ev.text.StartsWith("♪") && s == lane.evs[0]) Cue(cues, Sfx.Song, t0);
                            if (ev.damage > 0) Cue(cues, Sfx.Coin, t0 + 0.8f * D);
                            break;
                        case CombatKind.Give:
                            // 鍛冶屋の仕事は、金属を2回打つ音。ほかはクエストのお礼
                            if (ev.attacker is DwarfSmith && !ev.success) { Cue(cues, Sfx.HitPick, t0 + 0.2f * D); Cue(cues, Sfx.HitPick, t0 + 0.45f * D); }
                            else Cue(cues, Sfx.Reward, t0 + 0.45f * D);
                            break;
                        case CombatKind.Embed: Cue(cues, ev.success ? Sfx.Embed : Sfx.EmbedFail, t0 + 0.5f * D); break;
                        case CombatKind.GemsComplete: Cue(cues, Sfx.AllGems, t0 + 0.75f * D); break;     // 最後の1つをはめる音のあと
                        case CombatKind.Meet: Cue(cues, Sfx.Sage, t0); break;
                        case CombatKind.Breath: Cue(cues, Sfx.Breath, t0 + 0.3f * D); break;
                        case CombatKind.Freeze: Cue(cues, Sfx.IceFreeze, t0 + 0.3f * D); break;
                        case CombatKind.Web: Cue(cues, Sfx.Web, t0 + 0.3f * D); break;
                        case CombatKind.AcidSpit: Cue(cues, Sfx.AcidSpit, t0 + 0.3f * D); break;
                        case CombatKind.Rock: Cue(cues, Sfx.SwingHeavy, t0 + 0.2f * D); if (ev.damage > 0) Cue(cues, Sfx.GiantSmash, t0 + 0.55f * D); break;
                        case CombatKind.Lightning: Cue(cues, Sfx.Thunder, t0 + 0.2f * D); break;
                        case CombatKind.Arrow: Cue(cues, Sfx.BowShot, t0 + 0.36f * D); Cue(cues, ev.damage > 0 ? Sfx.HitDagger : Sfx.Deflect, t0 + 0.5f * D); break;
                        case CombatKind.Stool: Cue(cues, Sfx.SwingHeavy, t0 + 0.2f * D); Cue(cues, Sfx.HitBlunt, t0 + 0.5f * D); break;
                        case CombatKind.Voyage: Cue(cues, Sfx.Wave, t0); if (ev.success) { Cue(cues, Sfx.Petrify, t0 + StoneAt * D); Cue(cues, Sfx.GiantSmash, t0 + StoneAt * D + 250); } break;
                        case CombatKind.AxeShot: Cue(cues, Sfx.BowShot, t0 + 0.34f * D); Cue(cues, Sfx.CritRing, t0 + 0.42f * D); Cue(cues, Sfx.Thunder, t0 + 0.52f * D); break;
                        case CombatKind.Reunion: Cue(cues, Sfx.Homecoming, t0 + 0.5f * D); break;
                        case CombatKind.Frostbite: Cue(cues, Sfx.Frostbite, t0 + 0.5f * D); break;
                        case CombatKind.Petrify: Cue(cues, Sfx.Petrify, t0 + 0.35f * D); break;
                        case CombatKind.Wave: Cue(cues, Sfx.Wave, t0 + 0.05f * D); if (ev.rock) Cue(cues, Sfx.GiantSmash, t0 + 0.6f * D); break;
                        case CombatKind.Raft: Cue(cues, Sfx.HitBlunt, t0 + 0.4f * D); if (ev.success) Cue(cues, Sfx.Reward, t0 + 0.6f * D); break;
                        case CombatKind.Feast: Cue(cues, Sfx.Reward, t0 + 0.5f * D); break;
                        case CombatKind.Discus: Cue(cues, Sfx.SwingHeavy, t0 + 0.15f * D); if (ev.far >= 0) Cue(cues, Sfx.HitBlunt, t0 + 0.72f * D); break;
                        case CombatKind.Charm: Cue(cues, Sfx.SirenSong, t0 + 0.15f * D); break;
                        case CombatKind.Polymorph: Cue(cues, Sfx.CirceWarp, t0 + 0.3f * D); break;
                        case CombatKind.Magic:
                            Cue(cues, Sfx.MagicCast, t0 + 0.25f * D);
                            if (ev.damage > 0) Cue(cues, Sfx.MagicHit, t0 + 0.5f * D);
                            break;
                        case CombatKind.Hit:
                        case CombatKind.Crit:
                        case CombatKind.Miss:
                        case CombatKind.Barrier:
                        case CombatKind.Pass:
                        {
                            Sfx? swing, hit;
                            AttackSounds(s.atk, out swing, out hit);
                            if (swing.HasValue) Cue(cues, swing.Value, t0 + 0.3f * D);
                            float impact = t0 + 0.5f * D;
                            if (ev.kind == CombatKind.Miss) Cue(cues, Sfx.Deflect, impact);
                            else if (ev.kind == CombatKind.Barrier) Cue(cues, Sfx.Barrier, impact);
                            else if (ev.kind == CombatKind.Pass) Cue(cues, Sfx.PassWhoosh, impact);
                            else
                            {
                                if (hit.HasValue && ev.damage > 0) Cue(cues, hit.Value, impact);
                                if (ev.kind == CombatKind.Crit) Cue(cues, Sfx.CritRing, impact + 20);
                            }
                            break;
                        }
                    }
                }
            // 絵のない音: 階段はすぐに、最大 HP が増えた音と Hero が倒れた音は、ほかの音が鳴り終わる頃に
            float last = cues.Count > 0 ? cues.Max(c => c.Value) + 250 : 0;
            foreach (Sfx s in only) Cue(cues, s, s == Sfx.LevelUp ? last : 0);
            if (logic.hero.hit <= 0) Cue(cues, Sfx.HeroDead, last);
            return cues;
        }

        // 拾った物の音（なければ null）
        static Sfx? PickupSound(Entity e)
        {
            if (e is Gold) return Sfx.Coin;
            if (e is Potion) return Sfx.Potion;
            if (e is Scroll) return Sfx.Scroll;
            if (e is Weapon) return Sfx.PickWeapon;
            if (e is Armor) return e is Cloak || e.name == "Leather Armor" ? Sfx.PickCloth : Sfx.PickArmor;
            if (e is Gem) return Sfx.PickGem;
            if (e is InoVeil || e is MolyRoot || e is SailCloth || e is Ambrosia) return Sfx.PickCloth;
            if (e is Timber) return Sfx.HitBlunt;
            if (e is Lyre) return Sfx.GoodEffect;
            if (e is LotusFruit || char.IsLetter(e.graphOrig) || e.graphOrig == '@') return Sfx.Eat;    // 死体は食べる
            return null;
        }

        static void Cue(List<KeyValuePair<Sfx, float>> cues, Sfx s, float ms)
        {
            cues.Add(new KeyValuePair<Sfx, float>(s, Math.Max(0, ms)));
        }

        // 攻撃する者の音: 武器を持つ人型は武器ごとの音、持たない敵はその敵の攻撃の音
        static void AttackSounds(Actor a, out Sfx? swing, out Sfx? hit)
        {
            swing = null; hit = null;
            Entity e = a.e;
            if (e is Cyclops) { swing = Sfx.SwingHeavy; hit = Sfx.GiantSmash; return; }   // Polyphemus も含む
            if (e is Shade) { hit = Sfx.ShadeWhisper; return; }
            if (e is Bat || e is Dragon || e is Scylla || e is CirceBeast || e is Spider || e is GuardDog) { hit = Sfx.Bite; return; }
            if (e is Acid) { hit = Sfx.AcidSpit; return; }
            if (e is Ice) { hit = Sfx.IceFreeze; return; }
            Humanoid h = a.fig as Humanoid;
            if (h == null) { hit = Sfx.HitFist; return; }
            switch (h.WeaponForSound)
            {
                case WeaponKind.Dagger:
                case WeaponKind.Knife: swing = Sfx.SwingLight; hit = Sfx.HitDagger; break;
                case WeaponKind.ShortSword: swing = Sfx.SwingHeavy; hit = Sfx.HitSword; break;
                case WeaponKind.LongSword: swing = Sfx.SwingHeavy; hit = Sfx.HitLongSword; break;
                case WeaponKind.Vorpal: swing = Sfx.SwingHeavy; hit = Sfx.HitVorpal; break;
                case WeaponKind.Spear: swing = Sfx.SwingLight; hit = Sfx.HitSword; break;
                case WeaponKind.Mace:
                case WeaponKind.Club:
                case WeaponKind.Bow:
                case WeaponKind.Staff: swing = Sfx.SwingHeavy; hit = Sfx.HitBlunt; break;
                case WeaponKind.Pick: swing = Sfx.SwingHeavy; hit = Sfx.HitPick; break;
                case WeaponKind.Cutlass: swing = Sfx.SwingLight; hit = Sfx.HitCutlass; break;
                case WeaponKind.Claw: swing = Sfx.SwingLight; hit = Sfx.Scratch; break;
                default: hit = Sfx.HitFist; break;   // 素手
            }
        }

        bool Visible(CombatEvent ev)
        {
            Entity h = logic.hero;
            if (ev.kind == CombatKind.Pickup || ev.kind == CombatKind.Fall)
                return ev.attacker.isPartyMember || logic.isEntitySeeable(ev.attacker);
            if (!CombatLog.IsCombat(ev.kind)) return true;   // 使う・掘る・話す等は記録時に絞り込み済み
            return ev.attacker == h || ev.defender == h || logic.isEntitySeeable(ev.attacker) || logic.isEntitySeeable(ev.defender);
        }

        //
        // 場面の組み立て
        //

        Entity FocusOf(CombatEvent ev)
        {
            bool ap = ev.attacker.isPartyMember, dp = ev.defender.isPartyMember;
            if (ap && !dp) return ev.defender;
            if (!ap && dp) return ev.attacker;
            return ev.defender;
        }

        Actor MakeActor(Entity e, float x, int dir, int index)
        {
            int ci = logic.companions != null ? logic.companions.IndexOf(e) : -1;
            Actor a = new Actor { e = e, x = x, dir = dir, phase = index * 0.7f };
            a.fig = EnemyDesigns.Create(e, Math.Max(0, ci));
            if (e == logic.hero) a.label = "Hero";
            else if (ci >= 0 && !IsHelper(e)) a.label = "COM" + (ci + 1);
            else a.label = Lang.T(e.name);
            if (e is Dragon) a.x -= 22;
            return a;
        }

        // 番犬・テーレマコスたち（COM1・COM2 とは別に加わった仲間）
        static bool IsHelper(Entity e) { return e is Companion c && c.isHelper; }

        // 物・穴・壁・階段など、HP バーのない登場物
        static Actor MakeObject(Figure fig, float x, int dir, string label, Entity e)
        {
            return new Actor { e = e, fig = fig, x = x, dir = dir, label = Lang.T(label), hpBar = false };
        }

        // 各段の地面の高さ（高さ 340 の画面での値。実際の画面の高さに比例させて使う → GroundY()）
        static readonly float[][] Grounds = { new[] { 285f }, new[] { 162f, 314f }, new[] { 120f, 220f, 320f } };
        static readonly float[] Scales = { 1f, 0.6f, 0.45f };
        static readonly float[] LeftX = { 112f, 70f, 30f };
        const float RightX = 255f;
        const float CrewGap = 44f;      // 同じ筏に並んで座る間隔

        float GroundY(int lanes, int i)
        {
            return Grounds[lanes - 1][i] * pic.Height / 340f;
        }

        List<Lane> Build(List<CombatEvent> events)
        {
            List<Lane> all = new List<Lane>();
            all.AddRange(BuildCombat(events.Where(ev => CombatLog.IsCombat(ev.kind)).ToList()));
            // 求婚者が話してすぐ襲ってきたときは、同じ2人が2つの段に出ないよう、話す場面を省く（台詞はメッセージ欄に出ている）
            all.AddRange(BuildSolo(events.Where(ev => !CombatLog.IsCombat(ev.kind) &&
                !(ev.kind == CombatKind.Talk && ev.attacker is Suitor && events.Any(c => CombatLog.IsCombat(c.kind) && (c.attacker == ev.attacker || c.defender == ev.attacker)))).ToList()));
            // Hero が関わる段を優先して最大3段
            List<Lane> shown = all.OrderBy(l => l.hero ? 0 : 1).Take(3).ToList();
            int n = shown.Count;
            for (int i = 0; i < n; i++)
            {
                shown[i].groundY = GroundY(n, i);
                shown[i].scale = Scales[n - 1];
            }
            return shown;
        }

        List<Lane> BuildCombat(List<CombatEvent> events)
        {
            List<Entity> order = new List<Entity>();
            Dictionary<Entity, List<CombatEvent>> groups = new Dictionary<Entity, List<CombatEvent>>();
            foreach (CombatEvent ev in events)
            {
                Entity f = FocusOf(ev);
                if (!groups.ContainsKey(f)) { groups[f] = new List<CombatEvent>(); order.Add(f); }
                groups[f].Add(ev);
            }

            List<Lane> result = new List<Lane>();
            foreach (Entity focus in order)
            {
                List<CombatEvent> evs = groups[focus];
                if (evs.Count > 4) evs = evs.Skip(evs.Count - 4).ToList();

                Lane lane = new Lane { hero = evs.Any(ev => ev.attacker == logic.hero || ev.defender == logic.hero) };
                List<Entity> others = evs.Select(ev => ev.attacker == focus ? ev.defender : ev.attacker)
                                         .Distinct()
                                         .OrderBy(e => e == logic.hero ? 0 : (e.isCompanion ? 1 : 2))
                                         .Take(3).ToList();
                Dictionary<Entity, Actor> map = new Dictionary<Entity, Actor>();
                for (int i = others.Count - 1; i >= 0; i--)
                {
                    Actor a = MakeActor(others[i], LeftX[i], 1, i);
                    lane.actors.Add(a);
                    map[others[i]] = a;
                }
                Actor fa = MakeActor(focus, RightX, -1, 3);
                lane.actors.Add(fa);
                map[focus] = fa;

                float dur = evs.Any(ev => ev.kind == CombatKind.Stool) ? 700f : evs.Any(ev => ev.kind == CombatKind.Arrow) ? 560f : evs.Count > 1 ? 320f : 400f;
                Sched prev = null;
                foreach (CombatEvent ev in evs)
                {
                    if (!map.ContainsKey(ev.attacker) || !map.ContainsKey(ev.defender)) continue;
                    Sched s = new Sched { ev = ev, atk = map[ev.attacker], def = map[ev.defender], dur = dur };
                    if (prev == null) s.start = 0;
                    else if (ev.attacker == prev.ev.attacker && ev.attacker is Scylla) s.start = prev.start;   // スキュラは2つの頭で同時に噛む
                    else if (ev.attacker == prev.ev.attacker || ev.attacker == prev.ev.defender) s.start = prev.start + prev.dur;
                    else s.start = prev.start + prev.dur * 0.5f;
                    lane.evs.Add(s);
                    prev = s;
                }
                result.Add(lane);
            }
            return result;
        }

        // 戦闘以外の場面。同じ人の「拾う」、同じ Dwarf の「掘る」、同じ2人の「話す・渡す」は1つの段にまとめて順番に再生する
        List<Lane> BuildSolo(List<CombatEvent> events)
        {
            List<Lane> result = new List<Lane>();
            Dictionary<Tuple<CombatKind, Entity>, Lane> merge = new Dictionary<Tuple<CombatKind, Entity>, Lane>();
            foreach (CombatEvent ev in events)
            {
                bool mergeable = ev.kind == CombatKind.Pickup || ev.kind == CombatKind.Dig;
                Tuple<CombatKind, Entity> key = Tuple.Create(ev.kind, ev.attacker);
                Lane lane;
                if (IsChat(ev.kind))
                {
                    lane = result.FirstOrDefault(l => IsChat(l.evs[0].ev.kind) && l.actors.Any(a => a.e == ev.attacker) && l.actors.Any(a => a.e == ev.defender));
                    if (lane != null) { AppendChat(lane, ev); continue; }
                }
                if (mergeable && merge.TryGetValue(key, out lane))
                {
                    AppendSolo(lane, ev);
                    continue;
                }
                lane = NewSoloLane(ev);
                if (lane == null) continue;
                if (mergeable) merge[key] = lane;
                result.Add(lane);
            }
            return result;
        }

        // 2人で向かい合う場面か（話す・渡す）
        static bool IsChat(CombatKind k) { return k == CombatKind.Talk || k == CombatKind.Give; }

        // 同じ2人の続き: 立っている所は変えずに、前の台詞を読む間をおいてから始める
        static void AppendChat(Lane lane, CombatEvent ev)
        {
            Sched prev = lane.evs[lane.evs.Count - 1];
            lane.evs.Add(new Sched
            {
                ev = ev, start = prev.start + prev.dur + ChatGapMs, dur = SoloDuration(ev),
                atk = lane.actors.First(a => a.e == ev.attacker), def = lane.actors.First(a => a.e == ev.defender),
                itemFig = ev.kind == CombatKind.Give ? ItemDesigns.Create(ev.item) : null
            });
        }
        const float ChatGapMs = 500f;

        // 吹き出しを残す長さ: 続きがあれば、始まるまでに消す
        static float BubbleTail(Lane lane, Sched s) { return lane.evs[lane.evs.Count - 1] == s ? 800f : ChatGapMs; }

        static float SoloDuration(CombatEvent ev)
        {
            switch (ev.kind)
            {
                case CombatKind.Pickup: return 450f;
                case CombatKind.Use: return 1000f;
                case CombatKind.Fall: return FallSceneMs;
                case CombatKind.Dig: return ev.dig == DigStage.Knock ? 3 * BlowMs : 600f;
                case CombatKind.Talk: return 1200f;
                case CombatKind.Give: return 1000f;
                case CombatKind.Embed: return 1000f;
                case CombatKind.Wave: return 900f;
                case CombatKind.Lightning: return 900f;
                case CombatKind.Raft: return ev.success ? 1300f : 800f;
                case CombatKind.Feast: return 2400f;
                case CombatKind.Discus: return ev.far >= 0 ? 1400f : 800f;
                case CombatKind.Voyage: return ev.success ? 4200f : 2400f;
                case CombatKind.AxeShot: return 2200f;
                case CombatKind.Reunion: return 3600f;
                default: return 1500f;   // GemsComplete
            }
        }

        Lane NewSoloLane(CombatEvent ev)
        {
            Lane lane = new Lane { hero = ev.attacker == logic.hero || ev.defender == logic.hero };
            Sched s = new Sched { ev = ev, start = 0, dur = SoloDuration(ev) };
            switch (ev.kind)
            {
                case CombatKind.Pickup:
                {
                    s.atk = MakeActor(ev.attacker, 128, 1, 0);
                    lane.actors.Add(s.atk);
                    Figure f = ItemDesigns.Create(ev.item);
                    if (f != null)
                    {
                        s.def = MakeObject(f, 128 + 40, 1, null, ev.item);
                        lane.actors.Add(s.def);
                    }
                    break;
                }
                case CombatKind.Use:
                    s.atk = MakeActor(ev.attacker, 165, 1, 0);
                    s.itemFig = ItemDesigns.Create(ev.item);
                    if (IsSeaScene(SceneFloor) && ev.attacker == logic.hero)     // 同じ筏の仲間も描く
                    {
                        List<Entity> mates = logic.companions.Where(c => c is Companion k && k.onRaft).ToList();
                        for (int i = mates.Count; i >= 1; i--) lane.actors.Add(MakeActor(mates[i - 1], s.atk.x - i * CrewGap, 1, i));
                    }
                    lane.actors.Add(s.atk);
                    break;
                case CombatKind.Fall:
                {
                    Figure pit = ev.charybdis ? (Figure)new CharybdisFig() : new PitFig();
                    s.def = MakeObject(pit, 180, 1, ev.charybdis ? "カリュブディス" : "落とし穴", null);
                    s.atk = MakeActor(ev.attacker, 180, 1, 0);
                    s.atk.hpBar = false;
                    s.atk.label = null;
                    lane.actors.Add(s.def);
                    lane.actors.Add(s.atk);
                    break;
                }
                case CombatKind.Lightning:
                    s.atk = MakeActor(ev.attacker, 180, 1, 0);
                    lane.actors.Add(s.atk);
                    break;
                case CombatKind.Wave:
                    // 押される向きと反対側に立たせ、そこから押し流す
                {
                    int way = Math.Sign(ev.damage), mates = ev.crew != null ? Math.Min(2, ev.crew.Count - 1) : 0;
                    s.atk = MakeActor(ev.attacker, (way > 0 ? 130 : 230) - way * mates * 22, -way, 0);
                    // 同じ筏の仲間は、波と反対側（Hero の後ろ）に並ぶ
                    for (int i = mates; i >= 1; i--) lane.actors.Add(MakeActor(ev.crew[i], s.atk.x + way * i * CrewGap, -way, i));
                    lane.actors.Add(s.atk);
                    if (ev.rock)
                    {
                        // 流された先の岩（後ろに描く）
                        int moved = Math.Min(2, Math.Abs(ev.damage));
                        s.def = MakeObject(new WallFig(), s.atk.x + way * (mates * CrewGap + moved * 28 * BaseScale + 48), -way, null, null);
                        lane.actors.Insert(0, s.def);
                    }
                    break;
                }
                case CombatKind.Raft:
                    s.atk = MakeActor(ev.attacker, 100, 1, 0);
                    lane.actors.Add(s.atk);
                    break;
                case CombatKind.Feast:
                {
                    // 左にパーティー、右に王妃。間に宴の食卓（DrawSoloEffect）
                    s.atk = MakeActor(ev.attacker, 300, -1, 3);
                    List<Entity> guests = new List<Entity> { ev.defender };
                    guests.AddRange(logic.companions.Where(c => c.hit > 0 && !IsHelper(c) && !(c is Companion k && k.isInactive)).Take(2));
                    for (int i = guests.Count - 1; i >= 0; i--) lane.actors.Add(MakeActor(guests[i], LeftX[i], 1, i));
                    s.def = lane.actors.Last();
                    lane.actors.Add(s.atk);
                    break;
                }
                case CombatKind.Discus:
                    s.atk = MakeActor(ev.attacker, ev.far >= 0 ? DiscusX : 165, 1, 0);
                    lane.actors.Add(s.atk);
                    break;
                case CombatKind.Voyage:
                    s.atk = MakeObject(new ShipFig(), 110, 1, null, null);
                    lane.actors.Add(s.atk);
                    break;
                case CombatKind.AxeShot:
                    s.atk = MakeActor(ev.attacker, 48, 1, 0);
                    lane.actors.Add(s.atk);
                    break;
                case CombatKind.Reunion:
                    s.def = MakeActor(ev.defender, LeftX[0], 1, 0);
                    s.atk = MakeActor(ev.attacker, RightX - 10, -1, 3);
                    lane.actors.Add(s.def);
                    lane.actors.Add(s.atk);
                    break;
                case CombatKind.Dig:
                    s.atk = MakeActor(ev.attacker, 130, 1, 0);
                    s.def = MakeObject(new WallFig(), 212, -1, null, null);
                    lane.actors.Add(s.def);
                    lane.actors.Add(s.atk);
                    break;
                case CombatKind.Talk:
                case CombatKind.Give:
                {
                    // 左にパーティメンバー（いなければ聞き手・渡す者）、右に相手。話すときも渡すときも、同じ者は同じ側に立つ
                    if (ev.attacker == null || ev.defender == null) return null;
                    bool atkLeft = ev.attacker.isPartyMember != ev.defender.isPartyMember ? ev.attacker.isPartyMember : ev.kind == CombatKind.Give;
                    Actor pa = MakeActor(atkLeft ? ev.attacker : ev.defender, LeftX[0] + 18, 1, 0);
                    Actor ha = MakeActor(atkLeft ? ev.defender : ev.attacker, RightX - 20, -1, 3);
                    lane.actors.Add(pa);
                    lane.actors.Add(ha);
                    s.atk = atkLeft ? pa : ha;
                    s.def = atkLeft ? ha : pa;
                    if (ev.kind == CombatKind.Give) s.itemFig = ItemDesigns.Create(ev.item);
                    break;
                }
                case CombatKind.Embed:
                {
                    s.atk = MakeActor(ev.attacker, 120, 1, 0);
                    Figure altar = ItemDesigns.Create(ev.defender);
                    if (altar == null) return null;
                    s.def = MakeObject(altar, 195, -1, "祭壇", ev.defender);
                    s.itemFig = ItemDesigns.Create(ev.item);
                    lane.actors.Add(s.def);
                    lane.actors.Add(s.atk);
                    break;
                }
                default:   // GemsComplete
                    s.atk = MakeActor(ev.attacker, 180, 1, 0);
                    lane.actors.Add(s.atk);
                    break;
            }
            lane.evs.Add(s);
            return lane;
        }

        void AppendSolo(Lane lane, CombatEvent ev)
        {
            Sched prev = lane.evs[lane.evs.Count - 1];
            Sched s = new Sched { ev = ev, atk = prev.atk, dur = SoloDuration(ev) };
            if (ev.kind == CombatKind.Pickup)
            {
                // 続けて拾う物は少しずらして置き、前の物が手元に届く頃に拾い始める
                s.start = prev.start + 300f;
                Figure f = ItemDesigns.Create(ev.item);
                if (f != null)
                {
                    s.def = MakeObject(f, 168 + 12 * lane.evs.Count, 1, null, ev.item);
                    lane.actors.Add(s.def);
                }
            }
            else
            {
                s.start = prev.start + prev.dur;   // Dig: 叩く → 崩れる → 金貨
                s.def = prev.def;
            }
            lane.evs.Add(s);
        }

        List<Lane> BuildIdle()
        {
            Lane lane = new Lane { groundY = GroundY(1, 0), scale = Scales[0] };
            Entity hero = logic.hero;
            if (hero == null || logic.entitylist == null) return new List<Lane> { lane };

            // Hero が階段の上か隣にいれば、背景に階段を描く
            Entity stair = logic.entitylist.FirstOrDefault(e => (e is Stair || e is StairUp) &&
                Math.Abs(e.xpos - hero.xpos) + Math.Abs(e.ypos - hero.ypos) <= 1);
            if (stair != null)
            {
                bool down = stair is Stair;
                bool river = down && logic.floor == 8;      // 8階の > は、海の向こうの岸（川の口）
                bool ship = down && logic.floor == Logic.PhaeaciaFloor;     // 9階の > は、故郷への船
                Actor st = MakeObject(river ? (Figure)new ShoreFig() : ship ? (Figure)new ShipFig() : new StairFig(down), river ? 275 : ship ? 250 : 190, 1,
                                      river ? "川の口" : ship ? "故郷への船" : down ? "下り階段" : "上り階段", stair);
                st.backdrop = true;
                st.labelTop = true;
                lane.actors.Add(st);
            }

            // オリーブの木の寝台は大きいので、寝室にいるときだけ、階段と同じように奥に描く
            Entity bed = logic.isInBedroom ? logic.entitylist.FirstOrDefault(e => e is OliveBed) : null;
            if (bed != null)
            {
                Actor b = MakeObject(new OliveBedFig(), 188, 1, bed.name, bed);
                b.backdrop = b.labelTop = true;
                lane.actors.Add(b);
            }

            List<Entity> party = new List<Entity>(), dogs = new List<Entity>();     // 番犬・テーレマコスたちは、Hero の前の空いている所に描く
            if (hero.hit > 0) party.Add(hero);
            if (logic.companions != null)
                foreach (Entity c in logic.companions)
                    if (c.hit > 0 && !(c is Companion cc && cc.isInactive)) (IsHelper(c) ? dogs : party).Add(c);
            for (int i = Math.Min(party.Count, 3) - 1; i >= 0; i--) lane.actors.Add(MakeActor(party[i], LeftX[i], 1, i));

            // 向かい側: 視界内で一番近い生き物か、一番近い見えている穴
            Entity near = null;
            double best = double.MaxValue;
            foreach (Entity e in logic.entitylist)
            {
                if (e.isPartyMember || e.hit <= 0) continue;
                if (!Entity.IsCreature(e) && e.graph != '&' && !(e is Phaeacian) && !(e is Ithacan)) continue;     // & は Teiresias・Calypso・Athena
                if (e is Offer) continue;       // 番犬の像は、手前の物と一緒に並べる
                if (!logic.isEntitySeeable(e)) continue;
                double d = Dist2(e.xpos, e.ypos);
                if (d < best) { best = d; near = e; }
            }
            int pitX = -1, pitY = -1;
            double bestPit = double.MaxValue;
            for (int y = 0; y < Constant.NGRID; y++)
                for (int x = 0; x < Constant.NGRID; x++)
                {
                    if (!logic.maze.isPit(x, y)) continue;
                    double d = Dist2(x, y);
                    if (d > Constant.VISION_DISTANCE * Constant.VISION_DISTANCE || d >= bestPit) continue;
                    if (!logic.isSeeThru(hero.xpos, hero.ypos, x, y)) continue;
                    bestPit = d; pitX = x; pitY = y;
                }
            bool opponent = false;
            if (pitX >= 0 && bestPit < best)
            {
                bool charybdis = logic.floor == 6;
                lane.actors.Add(MakeObject(charybdis ? (Figure)new CharybdisFig() : new PitFig(), RightX, -1,
                                           charybdis ? "カリュブディス" : "落とし穴", null));
                opponent = true;
            }
            else if (near != null)
            {
                lane.actors.Add(MakeActor(near, RightX, -1, 3));
                opponent = true;
            }

            // 番犬・テーレマコスたち: 相手がいるときは Hero に近いほうだけ（相手との間に立つ）、いなければ2頭とも
            dogs = dogs.OrderBy(d => Dist2(d.xpos, d.ypos)).Take(opponent ? 1 : 2).ToList();
            for (int i = dogs.Count - 1; i >= 0; i--) lane.actors.Add(MakeActor(dogs[i], opponent ? 180 : 188 + i * 72, 1, 3 + i));

            // 手前の地面: 見えている拾えるものと祭壇を、Hero に近い順（足元を最優先）に並べる
            // （大広間は遠くまで見えるので、壁の武具と斧の列は、2マス以内で一番近い1つだけ）
            Entity prop = logic.entitylist.Where(e => (e is AxeRow || e is ArmsRack) && Dist2(e.xpos, e.ypos) <= 4 && logic.isEntitySeeable(e)).OrderBy(e => Dist2(e.xpos, e.ypos)).FirstOrDefault();
            List<Entity> things = logic.entitylist
                .Where(e => (ItemDesigns.IsPickable(e) || e is Altar) && logic.isEntitySeeable(e) && !(e is OliveBed) && (!(e is AxeRow || e is ArmsRack) || e == prop))
                .OrderBy(e => Dist2(e.xpos, e.ypos))
                .Take(dogs.Count > 0 ? 2 : opponent ? 3 : 4).ToList();       // 番犬がいれば、番犬や相手と重ならないよう右の端に2つだけ
            for (int i = 0; i < things.Count; i++)
            {
                Figure f = ItemDesigns.Create(things[i]);
                if (f == null) continue;
                Actor ia = MakeObject(f, (dogs.Count > 0 ? 304 : 150) + i * 36 + (dogs.Count > 0 ? 0 : i * 4), 1, ItemDesigns.LabelFor(things[i]), things[i]);
                ia.frontRow = true;
                ia.labelRow = i % 2;
                ia.phase = i * 0.9f;
                lane.actors.Add(ia);
            }
            return new List<Lane> { lane };
        }

        double Dist2(int x, int y)
        {
            return Math.Pow(x - logic.hero.xpos, 2) + Math.Pow(y - logic.hero.ypos, 2);
        }

        //
        // タイムライン
        //

        static float Ease(float t)
        {
            if (t <= 0) return 0;
            if (t >= 1) return 1;
            return 1 - (1 - t) * (1 - t);
        }

        static float Clamp01(float t) { return t < 0 ? 0 : (t > 1 ? 1 : t); }

        static void AttackCurve(float lt, float D, out float w, out float k)
        {
            w = k = 0;
            if (lt < 0 || lt >= D) return;
            float wEnd = 0.375f * D, sEnd = 0.55f * D;
            if (lt < wEnd) { w = Ease(lt / wEnd); }
            else if (lt < sEnd) { w = 1; k = Ease((lt - wEnd) / (sEnd - wEnd)); }
            else { w = k = 1 - Ease((lt - sEnd) / (D - sEnd)); }
        }

        // a〜b で 0→1、c〜d で 1→0 になる台形の曲線
        static float Hold(float lt, float a, float b, float c, float d)
        {
            if (lt < a || lt >= d) return 0;
            if (lt < b) return Ease((lt - a) / (b - a));
            if (lt < c) return 1;
            return 1 - Ease((lt - c) / (d - c));
        }

        static bool IsMelee(CombatKind k)
        {
            return k == CombatKind.Hit || k == CombatKind.Crit || k == CombatKind.Miss || k == CombatKind.Barrier || k == CombatKind.Pass;
        }

        static float Amplitude(CombatEvent ev)
        {
            switch (ev.kind)
            {
                case CombatKind.Crit: return 1.3f;
                case CombatKind.Hit:
                case CombatKind.Magic:
                case CombatKind.Breath: return ev.damage > 0 ? 1f : 0f;
                case CombatKind.Miss:
                case CombatKind.Barrier: return 0.35f;
                case CombatKind.Polymorph: return 0.3f;
                case CombatKind.Frostbite: return 0.6f;
                case CombatKind.Freeze: return 0.2f;
                case CombatKind.Web: return 0.2f;
                case CombatKind.AcidSpit: return 0.3f;
                case CombatKind.Arrow:
                case CombatKind.Rock: return ev.damage > 0 ? 1f : 0.2f;
                case CombatKind.Stool: return 0.7f;
                case CombatKind.Petrify: return 0.25f;
                default: return 0f;
            }
        }

        // 自分よりずっと小さい相手や、宙に浮いている相手（Bat）を叩くときの高さ（人型は頭から肩、それ以外は体のまん中）。
        // ほかは NaN（いつもの振り方）
        static float AimY(Sched s)
        {
            Figure d = s.def.fig;
            if (d is BatFig && s.atk.fig.height < 1.5f) return d.CenterY;
            if (-d.Top > 70f * s.atk.fig.height) return float.NaN;
            return d is Humanoid ? d.Top * 0.82f : d.CenterY;
        }

        // 相手の体の中心から、武器が当たる所までの距離（人型は体が大きくても脚は細いので、幅ほどには離さない）
        static float ContactDepth(Figure d) { return 5f + Math.Max(0, d.HalfWidth - 18f) * (d is Humanoid ? 0.1f : 0.8f); }

        // 近接攻撃の光の線を出す所。人型の攻撃は武器の当たった所、それ以外は相手の体のまん中（center）
        static PointF ImpactPoint(Sched s, Lane lane, PointF center)
        {
            PointF hit = s.atk.fig.StrikePoint(AimY(s));
            if (!IsMelee(s.ev.kind) || hit.X < 0) return center;
            float S = BaseScale * lane.scale;
            return new PointF(s.def.x - s.atk.dir * ContactDepth(s.def.fig) * S, lane.groundY + hit.Y * S);
        }

        float LungeDist(Sched s, Lane lane)
        {
            float S = BaseScale * lane.scale;
            // 相手との間合い。人型は、腕と武器の長さから「武器の先のほうが相手の体に当たる」距離にする
            // （体の大きい巨人が踏み込みすぎて、相手が棍棒の内側に入ってしまわないように）
            float reach = s.atk.fig.StrikePoint(AimY(s)).X;
            float stand = reach < 0 ? s.def.fig.HalfWidth + 22f : reach + ContactDepth(s.def.fig);
            float gap = Math.Abs(s.def.x - s.atk.x) - stand * S;
            return Math.Max(0, Math.Min(gap, s.atk.fig.MaxLunge * S));
        }

        // 筏に乗って座っているか（海の上のパーティー全員）
        bool OnRaft(Actor a) { return !voyaging && a.e != null && a.hpBar && a.e.isPartyMember && IsSeaScene(SceneFloor); }
        const float SitDrop = 39f;      // 座ると頭や手が下がる量（身長 100 のとき）

        Anim ComputeAnim(Lane lane, Actor actor, float t, float time, Motion m)
        {
            Anim a = new Anim { time = time + actor.phase, dir = actor.dir, sit = OnRaft(actor) };
            bool pendFreeze = false, pendCharm = false, pendPig = false;
            bool hitFreeze = false, hitCharm = false, hitPig = false, hitStone = false, hitWeb = false;

            foreach (Sched s in lane.evs)
            {
                float lt = t - s.start, D = s.dur;
                CombatKind kind = s.ev.kind;
                if (!CombatLog.IsCombat(kind))
                {
                    ApplySolo(lane, actor, s, lt, a, m);
                    continue;
                }
                if (s.atk == actor && kind != CombatKind.Frostbite)   // 凍傷では凍らせた Ice Jelly は動かない
                {
                    float w, k;
                    AttackCurve(lt, D, out w, out k);
                    a.windup = Math.Max(a.windup, w);
                    a.strike = Math.Max(a.strike, k);
                    if (IsMelee(kind) && lt >= 0 && lt < D) a.aimY = AimY(s);
                    if (IsMelee(kind)) m.off += actor.dir * k * LungeDist(s, lane);
                    if (IsMelee(kind) && actor.fig is BeastFig beast)   // 狼・獅子・番犬は跳んで近づき、跳んで戻る
                        m.yoff -= beast.Leap(k, AimY(s)) * BaseScale * lane.scale;
                    if (kind == CombatKind.Stool && lt < D) a.hideWeapon = true;       // 剣ではなく、足台を投げる
                    if ((kind == CombatKind.Magic || kind == CombatKind.Polymorph || kind == CombatKind.Meet) && lt >= 0 && lt < D) a.cast = true;
                }
                if (s.def == actor)
                {
                    float it = lt - 0.5f * D;
                    bool pending = it < 0;
                    if (kind == CombatKind.Freeze) { if (pending) pendFreeze = true; else hitFreeze = true; }
                    if (kind == CombatKind.Web) { if (pending) pendFreeze = true; else { hitFreeze = true; hitWeb = true; } }
                    if (kind == CombatKind.Petrify && s.ev.damage >= 3) { if (pending) pendFreeze = true; else { hitFreeze = true; hitStone = true; } }
                    if (kind == CombatKind.Charm) { if (pending) pendCharm = true; else hitCharm = true; }
                    if (kind == CombatKind.Polymorph) { if (it < 0.2f * D) pendPig = true; else hitPig = true; }
                    if (pending) continue;

                    float amp = Amplitude(s.ev);
                    float r = 0;
                    if (it < 0.15f * D) r = Ease(it / (0.15f * D));
                    else if (it < 0.5f * D) r = 1 - Ease((it - 0.15f * D) / (0.35f * D));
                    if (s.ev.killed && it >= 0.15f * D) r = 1;
                    a.recoil = Math.Max(a.recoil, r * amp);
                    m.off -= actor.dir * r * amp * 10f * lane.scale;

                    if (s.ev.damage > 0 && it < 0.3f * D && kind != CombatKind.Petrify)   // 石化の damage は段階なので光らせない
                    {
                        float fade = 1 - it / (0.3f * D);
                        a.flash = Math.Max(a.flash, fade);
                        m.off += (float)Math.Sin(it * 0.8f) * 3f * fade;
                    }
                    if (kind == CombatKind.Pass && it < 0.45f * D)
                        a.alpha = Math.Min(a.alpha, 0.3f + 0.4f * (float)Math.Abs(Math.Sin(it * 0.05f)));
                    if (s.ev.killed)
                    {
                        float f = (lt - D) / FallMs;
                        if (f > 0) a.fall = Math.Max(a.fall, Ease(f));
                    }
                }
            }

            // 状態異常の表示は生きている間だけ。死んだ Entity は move() で frozen 等が減らないため、
            // 凍結中に倒された敵は frozen > 0 のまま残る（死体に氷のブロックが出てしまう）
            Entity e = actor.e;
            if (e != null && actor.hpBar)
            {
                bool alive = e.hit > 0;
                a.frozen = alive && ((e.frozen > 0 && !pendFreeze) || hitFreeze);
                a.stone = a.frozen && (e.frozenBy is GorgonHead || hitStone);   // ゴルゴンの首に石にされた（氷のかわりに石で描く）
                a.cower = a.frozen && !a.stone && e.frozenBy is Ithacan;        // アテーナーの盾や、弓の腕前におびえている（10階の求婚者）
                a.rags = alive && logic.isDisguised && e.isPartyMember && !IsHelper(e);     // 物乞いに変装している。武器はかくす（弓の競技の弓だけは持つ）
                if (a.rags && !(e.weapon is Bow)) a.hideWeapon = true;
                a.listen = a.frozen && e.frozenBy is Hero;                      // 竪琴に聞き入っている（氷のかわりに音符を描く）
                a.web = a.frozen && !a.stone && (e.frozenBy is Spider || hitWeb);   // 蜘蛛の糸にからまれた（氷のかわりに糸で描く）
                a.charmed = alive && ((e.charmed > 0 && !pendCharm) || hitCharm);
                a.pig = (e.polymorphed > 0 && !pendPig) || hitPig;
                if (e.isInvisible) a.alpha = Math.Min(a.alpha, 0.4f);   // 透明のクロークを着ている者は半透明で描く
            }
            return a;
        }

        // 戦闘以外の場面の動き
        void ApplySolo(Lane lane, Actor actor, Sched s, float lt, Anim a, Motion m)
        {
            float D = s.dur, S = BaseScale * lane.scale;
            CombatEvent ev = s.ev;
            switch (ev.kind)
            {
                case CombatKind.Pickup:
                    if (s.atk == actor)
                        a.crouch = Math.Max(a.crouch, Hold(lt, 0, 0.3f * D, 0.6f * D, 0.9f * D));
                    if (s.def == actor && lt >= 0.25f * D)
                    {
                        // 足元から弧を描いて手元へ跳ね上がり、小さくなって消える
                        float u = Clamp01((lt - 0.25f * D) / (0.35f * D));
                        float handX = s.atk.x + s.atk.dir * 10 * S;
                        float handY = -50 * S * s.atk.fig.height;
                        m.off = (handX - actor.x) * Ease(u);
                        m.yoff = handY * Ease(u) - (float)Math.Sin(u * Math.PI) * 18 * S;
                        m.scale = 1 - Clamp01((lt - 0.6f * D) / (0.25f * D));
                        if (lt >= 0.85f * D) m.hidden = true;
                    }
                    break;

                case CombatKind.Use:
                    if (s.atk != actor || lt < 0) break;
                    if (lt < D) a.hideWeapon = true;
                    bool potion = ev.item is Potion;
                    float hold = Hold(lt, 0.05f * D, 0.3f * D, 0.55f * D, 0.75f * D);
                    if (potion) a.drink = Math.Max(a.drink, hold); else a.read = Math.Max(a.read, hold);
                    float after = lt - 0.55f * D;
                    if (after >= 0)
                    {
                        switch (ev.effect)
                        {
                            case UseEffect.Sleep: a.crouch = Math.Max(a.crouch, Ease(after / 250f)); break;          // 座り込む
                            case UseEffect.LoseStrength: a.crouch = Math.Max(a.crouch, 0.35f * Ease(after / 250f)); break;
                            case UseEffect.GainStrength: a.cheer = Math.Max(a.cheer, Hold(after, 0, 150, 350, 550)); break;
                            case UseEffect.Poison: a.recoil = Math.Max(a.recoil, 0.4f * Hold(after, 0, 80, 150, 300)); break;
                        }
                    }
                    break;

                case CombatKind.Fall:
                    if (s.atk != actor || lt < 0) break;
                    if (lt < 0.2f * D)
                    {
                        m.rot = (float)Math.Sin(lt * 0.06f) * 8;   // 縁でよろける
                    }
                    else
                    {
                        float u = Clamp01((lt - 0.2f * D) / (0.7f * D));
                        m.scale = 1 - 0.9f * Ease(u);
                        m.yoff = 10 * S * u;
                        m.alpha = 1 - u;
                        if (ev.charybdis) m.rot = u * 540;          // 渦に巻かれて回る
                        if (u >= 1) m.hidden = true;
                    }
                    break;

                case CombatKind.Dig:
                    if (s.atk == actor)
                    {
                        float w, k;
                        if (ev.dig != DigStage.Knock) AttackCurve(lt, D, out w, out k);
                        else AttackCurve(lt < 0 || lt >= D ? -1 : lt % BlowMs, BlowMs, out w, out k);     // 3回振る
                        a.windup = Math.Max(a.windup, w);
                        a.strike = Math.Max(a.strike, k);
                    }
                    int blows = Math.Max(0, Math.Min(3, (int)Math.Floor(lt / BlowMs + 0.5f)));             // これまでに当たった回数（Knock）
                    if (s.def == actor && (ev.dig == DigStage.Knock ? blows > 0 : lt >= 0.5f * D))
                    {
                        float it = ev.dig == DigStage.Knock ? lt - (blows - 0.5f) * BlowMs : lt - 0.5f * D;
                        if (ev.dig == DigStage.Knock) a.strike = Math.Min(1f, a.strike + 0.12f * blows);   // WallFig: ひびが増える
                        else a.fall = Math.Max(a.fall, Ease(it / (0.4f * D)));                        // WallFig: 崩れる
                        if (it < 120) m.off += (float)Math.Sin(it * 0.9f) * 2f * (1 - it / 120f);
                    }
                    if (s.def == actor) a.strike = Math.Max(a.strike, 0.3f);   // 前から叩かれていた跡
                    break;

                case CombatKind.Talk:
                    if (s.atk == actor && lt >= 0 && actor.e is Satyr)   // 手を振るのは Satyr だけ（乗組員・霊・キルケーは振らない）
                        a.wave = Math.Max(a.wave, Hold(lt, 0, 0.1f * D, D, D + 250));
                    if (s.atk == actor && actor.e is Hermes)     // 空から舞い降りる
                        m.yoff = -(1 - Ease(lt / (0.35f * D))) * 230 * S;
                    break;

                case CombatKind.Give:
                    if (s.atk == actor && lt >= 0 && lt < D) a.hideWeapon = true;
                    if (s.atk == actor) a.read = Math.Max(a.read, Hold(lt, 0, 0.12f * D, 0.25f * D, 0.4f * D));
                    if (s.def == actor) a.cheer = Math.Max(a.cheer, Hold(lt, 0.45f * D, 0.6f * D, D, D + 300));
                    break;

                case CombatKind.Embed:
                    if (s.atk == actor)
                    {
                        if (lt >= 0 && lt < D) a.hideWeapon = true;
                        a.read = Math.Max(a.read, Hold(lt, 0.02f * D, 0.2f * D, 0.5f * D, 0.7f * D));
                    }
                    if (s.def == actor) a.before = !(ev.success && lt >= 0.5f * D);
                    break;

                case CombatKind.Wave:
                    if ((s.atk != actor && (ev.crew == null || !ev.crew.Contains(actor.e))) || lt < 0) break;
                    {
                        // 波が届いたら（0.25D〜0.75D）よろけながら押し流される
                        float u = Clamp01((lt - 0.25f * D) / (0.5f * D));
                        m.off += Math.Sign(ev.damage) * Math.Min(2, Math.Abs(ev.damage)) * 28 * S * Ease(u);
                        a.recoil = Math.Max(a.recoil, 0.6f * Hold(lt, 0.2f * D, 0.3f * D, 0.6f * D, 0.9f * D));
                        if (u > 0 && u < 1) m.rot += (float)Math.Sin(u * Math.PI) * (a.sit ? 5 : 10) * Math.Sign(ev.damage);
                        if (ev.crew != null && actor.e.hit <= 0) a.fall = Math.Max(a.fall, Ease((lt - 0.8f * D) / FallMs));   // 岩にぶつかって倒れた
                    }
                    break;

                case CombatKind.Lightning:
                    if (s.atk != actor || lt < 0) break;
                    a.recoil = Math.Max(a.recoil, Hold(lt, 0.2f * D, 0.25f * D, 0.5f * D, 0.8f * D));
                    if (lt >= 0.2f * D && lt < 0.45f * D) a.flash = Math.Max(a.flash, 1 - (lt - 0.2f * D) / (0.25f * D));
                    break;

                case CombatKind.Raft:
                    if (s.atk != actor) break;
                    if (lt >= 0 && lt < D) a.hideWeapon = true;
                    if (ev.success) a.cheer = Math.Max(a.cheer, Hold(lt, 0.45f * D, 0.6f * D, D, D + 300));
                    else a.read = Math.Max(a.read, Hold(lt, 0.02f * D, 0.2f * D, 0.5f * D, 0.7f * D));
                    break;

                case CombatKind.Feast:
                    if (s.atk != actor && actor.e.isPartyMember)
                    {
                        a.hideWeapon = lt < D;
                        a.drink = Math.Max(a.drink, Hold(lt, 0.5f * D, 0.58f * D, 0.7f * D, 0.78f * D));
                        a.cheer = Math.Max(a.cheer, Hold(lt, 0.78f * D, 0.84f * D, D, D + 300));
                    }
                    break;

                case CombatKind.Discus:
                    if (s.atk != actor || lt < 0) break;
                    if (lt < D) a.hideWeapon = true;
                    if (ev.far < 0)
                    {
                        // 円盤を持って、くるりと1回まわる
                        float u = Clamp01((lt - 0.1f * D) / (0.6f * D));
                        m.turn = (float)Math.Cos(u * 2 * Math.PI);
                        if (Math.Abs(m.turn) < 0.15f) m.turn = m.turn < 0 ? -0.15f : 0.15f;
                        a.windup = Math.Max(a.windup, 0.5f * Hold(lt, 0, 0.2f * D, 0.7f * D, D));
                        if (!ev.success) a.recoil = Math.Max(a.recoil, Hold(lt, 0.7f * D, 0.75f * D, D, D + 300));
                    }
                    else
                    {
                        a.windup = Math.Max(a.windup, Hold(lt, 0, 0.15f * D, 0.18f * D, 0.26f * D));
                        a.strike = Math.Max(a.strike, Hold(lt, 0.18f * D, 0.24f * D, 0.4f * D, 0.55f * D));
                        if (ev.far >= PhaeaciaQuest.WinDistance) a.cheer = Math.Max(a.cheer, Hold(lt, 0.75f * D, 0.82f * D, D, D + 500));
                    }
                    break;

                case CombatKind.Voyage:
                    if (s.atk != actor) break;
                    {
                        float half = ev.success ? 0.45f : 1f, u = Clamp01(lt / (half * D));
                        m.off = 120 * S * u;
                        if (!ev.success || u < 1) break;
                        // Hero をおろした船は、向きを変えて帰っていくところで石になる
                        float back = Clamp01((lt - half * D) / ((StoneAt - half) * D));
                        m.turn = (float)Math.Cos(Clamp01(back * 3) * Math.PI);
                        if (Math.Abs(m.turn) < 0.1f) m.turn = m.turn < 0 ? -0.1f : 0.1f;
                        m.off -= 70 * S * back;
                        a.stone = lt >= StoneAt * D;
                        if (a.stone) m.yoff = 5 * S * Ease((lt - StoneAt * D) / 500f);     // 重くなって、少し沈む
                    }
                    break;

                case CombatKind.AxeShot:
                    if (s.atk != actor) break;
                    a.windup = Math.Max(a.windup, Hold(lt, 0.05f * D, 0.24f * D, 0.45f * D, 0.6f * D));
                    a.strike = Math.Max(a.strike, Hold(lt, 0.34f * D, 0.36f * D, 0.5f * D, 0.62f * D));
                    break;

                case CombatKind.Reunion:
                    a.hideWeapon = true;
                    m.off += actor.dir * 46 * S * Ease((lt - 0.52f * D) / (0.2f * D));      // 歩み寄る
                    a.read = Math.Max(a.read, Hold(lt, 0.62f * D, 0.75f * D, 100 * D, 101 * D));   // 手を取り合う
                    break;

                case CombatKind.GemsComplete:
                    if (s.atk == actor) a.cheer = Math.Max(a.cheer, Hold(lt, 0.1f * D, 0.25f * D, 0.8f * D, D));
                    break;
            }
        }

        //
        // 描画
        //

        void OnPaint(object sender, PaintEventArgs pe)
        {
            Graphics g = pe.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            long now = clock.ElapsedMilliseconds;
            if (later != null && now >= laterAt)
            {
                List<CombatEvent> rest = later;
                later = null;
                Show(rest, new List<Sfx>());
            }
            float t = now - sceneStart;
            float time = now / 1000f;

            int floorShown = (fallFloor > 0 && t < FallSceneMs) ? fallFloor : SceneFloor;
            EnsureBackground(floorShown);
            g.DrawImageUnscaled(bg, 0, 0);
            DrawAnimatedBackground(g, floorShown, time);

            PointF shake = ComputeShake(t);
            g.TranslateTransform(shake.X, shake.Y);
            foreach (Lane lane in lanes) DrawLane(g, lane, t, time);
            g.ResetTransform();
            if (VaseArt.Enabled) g.DrawImageUnscaled(VaseArt.Gloss(pic.Width, pic.Height), 0, 0);   // 壺の丸みとつや

            DrawOutlined(g, (floorShown == VoyageScene ? "" : Lang.F("地下{0}階", IsSeaScene(floorShown) ? 8 : floorShown == PalaceScene ? 9 : floorShown >= HallScene ? 10 : floorShown) + "  ") + Lang.T(FloorTitle(floorShown)), 9f, Color.FromArgb(220, 230, 220, 200), new PointF(6, 4), false);
            DrawFloorTitle(g, now - titleStart);
        }

        static string FloorTitle(int floor)
        {
            switch (floor)
            {
                case 5: return "一つ目の巨人の洞窟";
                case 6: return "スキュラとカリュブディスの海峡";
                case 7: return "キルケーの島と冥府";
                case 8: return "カリュプソーの島";
                case 9: return "パイエーケス人の国";
                case PalaceScene: return "アルキノオスの宮殿";
                case 10: return "イタケー";
                case HallScene: return "屋敷の大広間";
                case BedScene: return "夫婦の寝室";
                case VoyageScene: return "故郷への船旅";
                case SeaScene: return "静かな海";
                case StormScene: return "ポセイドンの嵐の海";
                default: return "迷宮";
            }
        }

        // 階が変わったときの階名タイトル（ふわっと出て消える）
        void DrawFloorTitle(Graphics g, float k)
        {
            if (k < 0 || k > TitleMs) return;
            float al = k < 300 ? k / 300f : (k < TitleMs - 400 ? 1f : 1 - (k - (TitleMs - 400)) / 400f);
            float W = pic.Width;
            using (Brush b = new SolidBrush(Color.FromArgb((int)(150 * al), 0, 0, 0))) g.FillRectangle(b, 0, 70, W, 70);
            using (Pen p = new Pen(Color.FromArgb((int)(160 * al), 220, 190, 120), 1))
            {
                g.DrawLine(p, 20, 74, W - 20, 74);
                g.DrawLine(p, 20, 136, W - 20, 136);
            }
            DrawOutlined(g, Lang.F("地下{0}階", logic.floor), 18f, Color.FromArgb((int)(255 * al), 255, 240, 200), new PointF(W / 2, 80), true);
            DrawOutlined(g, FloorTitle(logic.floor), 11f, Color.FromArgb((int)(255 * al), 230, 210, 170), new PointF(W / 2, 112), true);
        }

        float GroundOf(Lane lane, Actor a)
        {
            return lane.groundY + (a.frontRow ? 18f * lane.scale : 0f);
        }

        void DrawLane(Graphics g, Lane lane, float t, float time)
        {
            float S = BaseScale * lane.scale;
            Dictionary<Actor, Anim> anims = new Dictionary<Actor, Anim>();
            Dictionary<Actor, Motion> motions = new Dictionary<Actor, Motion>();
            Dictionary<Actor, float> offs = new Dictionary<Actor, float>();
            foreach (Actor a in lane.actors)
            {
                Motion m = new Motion();
                anims[a] = ComputeAnim(lane, a, t, time, m);
                motions[a] = m;
                offs[a] = m.off;
            }

            // 背景（階段）
            foreach (Actor a in lane.actors.Where(x => x.backdrop)) DrawActor(g, lane, a, anims[a], motions[a], S);

            // 海の上（8階）: パーティーの足元に筏を描く
            Action rock = null;
            if (IsSeaScene(SceneFloor))
            {
                // 足を前に投げ出して座るので、向いている側を長くする
                List<Actor> crew = lane.actors.Where(a => OnRaft(a) && !motions[a].hidden).ToList();
                if (crew.Count > 0)
                {
                    // 筏と乗っている者は、海面のうねり（波と同じ VaseScenery.Swell()）に乗って上下し、少し傾く
                    bool storm = SceneFloor == StormScene;
                    float cx = crew.Average(a => a.x + offs[a]), cy = lane.groundY + 7 * S;
                    float bob = VaseScenery.Swell(cx, time) * VaseScenery.SwellHeight(lane.scale, storm);
                    float tilt = (VaseScenery.Swell(cx + 50, time) - VaseScenery.Swell(cx - 50, time)) * (storm ? 2.3f : 1.3f);
                    rock = () => { g.TranslateTransform(cx, cy + bob); g.RotateTransform(tilt); g.TranslateTransform(-cx, -cy); };
                    GraphicsState st = g.Save();
                    rock();
                    DrawRaft(g, crew.Min(a => a.x + offs[a] - (a.dir > 0 ? 24 : 38) * S), crew.Max(a => a.x + offs[a] + (a.dir > 0 ? 38 : 24) * S), lane.groundY + 7 * S, S, -1, true, time);
                    g.Restore(st);
                }
            }

            // 影（壺絵には影を描かない）
            using (Brush b = new SolidBrush(Color.FromArgb(80, 0, 0, 0)))
                foreach (Actor a in lane.actors)
                {
                    if (VaseArt.Enabled) break;
                    if (a.backdrop || motions[a].hidden || a.e == null) continue;
                    float hw = a.fig.HalfWidth * S * (1 + anims[a].fall * 0.8f) * motions[a].scale;
                    g.FillEllipse(b, a.x + offs[a] - hw, GroundOf(lane, a) - 3 * lane.scale - 1, hw * 2, 6 * lane.scale + 2);
                }

            // テイレシアスの金色の光・宝石が揃ったときの光（キャラより奥）
            foreach (Sched s in lane.evs)
            {
                if (s.ev.kind == CombatKind.Meet) DrawGlow(g, lane, s, t, Color.FromArgb(255, 215, 100), 70, s.dur);
                if (s.ev.kind == CombatKind.GemsComplete) DrawGlow(g, lane, s, t, Color.FromArgb(255, 220, 120), 90, s.dur * 0.3f);
            }

            // キャラ（奥から手前へ。攻撃中のキャラを最前面に）→ 手前の地面の物
            List<Actor> drawOrder = lane.actors.Where(a => !a.backdrop && !a.frontRow)
                                               .OrderBy(a => anims[a].strike > 0 ? 1 : 0).ToList();
            drawOrder.AddRange(lane.actors.Where(a => a.frontRow));
            foreach (Actor a in drawOrder)
            {
                GraphicsState st = g.Save();
                if (rock != null && OnRaft(a)) rock();
                DrawActor(g, lane, a, anims[a], motions[a], S);
                g.Restore(st);
            }

            foreach (Sched s in lane.evs)
            {
                if (CombatLog.IsCombat(s.ev.kind)) DrawEffect(g, lane, s, t, offs);
                else DrawSoloEffect(g, lane, s, t, time, anims, motions);
            }
            LayoutFrontLabels(g, lane);
            LayoutNameLabels(g, lane, offs, motions);
            foreach (Actor a in lane.actors)
                if (!motions[a].hidden) DrawLabel(g, lane, a, t, offs[a], anims[a]);
            DrawTexts(g, lane, t);
        }

        void DrawActor(Graphics g, Lane lane, Actor a, Anim anim, Motion m, float S)
        {
            if (m.hidden || m.scale <= 0.01f) return;
            GraphicsState st = g.Save();
            g.TranslateTransform(a.x + m.off, GroundOf(lane, a) + m.yoff);
            g.ScaleTransform(a.dir * S * m.scale * m.turn, S * m.scale);
            if (m.rot != 0)
            {
                // 体の中心を軸に回す
                g.TranslateTransform(0, a.fig.CenterY);
                g.RotateTransform(m.rot);
                g.TranslateTransform(0, -a.fig.CenterY);
            }
            anim.alpha *= m.alpha;
            a.fig.Render(g, anim);
            g.Restore(st);
        }

        // 絵（物）を指定の位置に描く。p は足元の位置
        static void DrawFigureAt(Graphics g, Figure f, PointF p, float scale, int dir, float rot, float alpha, float time)
        {
            if (f == null || alpha <= 0.01f) return;
            GraphicsState st = g.Save();
            g.TranslateTransform(p.X, p.Y);
            g.ScaleTransform(dir * scale, scale);
            if (rot != 0)
            {
                g.TranslateTransform(0, f.CenterY);
                g.RotateTransform(rot);
                g.TranslateTransform(0, -f.CenterY);
            }
            f.Render(g, new Anim { time = time, dir = dir, alpha = alpha });
            g.Restore(st);
        }

        PointF MouthOf(Actor a, Lane lane, float off)
        {
            float S = BaseScale * lane.scale;
            PointF m = a.fig.Mouth;
            return new PointF(a.x + off + a.dir * m.X * S, lane.groundY + m.Y * S);
        }

        PointF CenterOf(Actor a, Lane lane, float off)
        {
            return new PointF(a.x + off, GroundOf(lane, a) + a.fig.CenterY * BaseScale * lane.scale);
        }

        PointF HeadOf(Actor a, Lane lane, float off)
        {
            return new PointF(a.x + off, GroundOf(lane, a) + (a.fig.Top + (OnRaft(a) ? SitDrop * a.fig.height : 0)) * BaseScale * lane.scale);
        }

        // 手前に構えた手のおおよその位置
        PointF HandOf(Actor a, Lane lane, float forward, float up)
        {
            float S = BaseScale * lane.scale, h = a.fig.height;
            if (OnRaft(a)) up -= SitDrop;
            return new PointF(a.x + a.dir * forward * S * h, lane.groundY - up * S * h);
        }

        static PointF LerpP(PointF a, PointF b, float t) { return new PointF(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t); }

        // 壺絵のときの演出の色（黒・赤・白・黄土だけで描く）
        static bool Vz { get { return VaseArt.Enabled; } }
        static Color Va(float al, Color c) { return Color.FromArgb(Math.Max(0, Math.Min(255, (int)al)), c); }
        static readonly Color VInk = VaseArt.InkG, VRed = VaseArt.RedG, VWhite = VaseArt.WhiteG, VClay = VaseArt.ClayG, VOchre = VaseArt.OchreG;

        // 黒の縁取りをした丸（壺絵の白い点・泡など）
        static void InkDot(Graphics g, Color fill, float al, float x, float y, float r)
        {
            using (Brush b = new SolidBrush(Va(al, VInk))) g.FillEllipse(b, x - r - 1.2f, y - r - 1.2f, r * 2 + 2.4f, r * 2 + 2.4f);
            using (Brush b = new SolidBrush(Va(al, fill))) g.FillEllipse(b, x - r, y - r, r * 2, r * 2);
        }

        void DrawEffect(Graphics g, Lane lane, Sched s, float t, Dictionary<Actor, float> offs)
        {
            float lt = t - s.start, D = s.dur, it = lt - 0.5f * D;
            if (lt < 0 || lt > D * 2.5f) return;
            float S = BaseScale * lane.scale;
            PointF from = MouthOf(s.atk, lane, offs[s.atk]);
            PointF to = CenterOf(s.def, lane, offs[s.def]);
            float dx = to.X - from.X, dy = to.Y - from.Y, len = (float)Math.Sqrt(dx * dx + dy * dy) + 0.001f;
            PointF perp = new PointF(-dy / len, dx / len);

            switch (s.ev.kind)
            {
                case CombatKind.Hit:
                case CombatKind.Crit:
                case CombatKind.Magic:
                    if (s.ev.kind == CombatKind.Magic)
                    {
                        float u = (lt - 0.3f * D) / (0.2f * D);
                        for (int i = 4; i >= 0; i--)
                        {
                            float ui = u - i * 0.08f;
                            if (ui < 0 || ui > 1) continue;
                            int al = 230 - i * 45;
                            float r = (5f - i * 0.8f) * S + 1;
                            if (Vz) InkDot(g, i == 0 ? VWhite : VRed, al, from.X + dx * ui, from.Y + dy * ui, r);
                            else
                                using (Brush b = new SolidBrush(Color.FromArgb(al, 120, 255, 255)))
                                    g.FillEllipse(b, from.X + dx * ui - r, from.Y + dy * ui - r, r * 2, r * 2);
                        }
                        if (it >= 0 && it < 0.3f * D)
                        {
                            float r = (6 + it * 0.25f) * S;
                            float al = 220 * (1 - it / (0.3f * D));
                            if (Vz)
                                using (Pen pi = new Pen(Va(al, VInk), 4.5f)) g.DrawEllipse(pi, to.X - r, to.Y - r, r * 2, r * 2);
                            using (Pen p = new Pen(Vz ? Va(al, VWhite) : Color.FromArgb((int)al, 0, 255, 255), 2.5f))
                                g.DrawEllipse(p, to.X - r, to.Y - r, r * 2, r * 2);
                        }
                    }
                    if (it >= 0 && it < 0.18f * D && s.ev.damage > 0)
                    {
                        bool crit = s.ev.kind == CombatKind.Crit;
                        to = ImpactPoint(s, lane, to);
                        float k = it / (0.18f * D);
                        float r0 = 5 * S, r1 = (crit ? 26 : 16) * S * (0.5f + k);
                        Color c = crit ? Color.FromArgb((int)(255 * (1 - k)), 255, 220, 60) : Color.FromArgb((int)(255 * (1 - k)), 255, 255, 230);
                        if (Vz) c = Va(255 * (1 - k), crit ? VRed : VWhite);
                        // 壺絵: 黒の縁取りの上に白（クリティカルは赤の太い線に白の芯）
                        using (Pen pi = new Pen(Va(255 * (1 - k), VInk), crit ? 5.5f : 4f))
                        using (Pen p = new Pen(c, crit ? 3f : 2f))
                        using (Pen pw = new Pen(Va(255 * (1 - k), VWhite), 1.2f))
                            for (int i = 0; i < 8; i++)
                            {
                                double ang = i * Math.PI / 4 + 0.3;
                                PointF a0 = new PointF(to.X + (float)Math.Cos(ang) * r0, to.Y + (float)Math.Sin(ang) * r0);
                                PointF a1 = new PointF(to.X + (float)Math.Cos(ang) * r1, to.Y + (float)Math.Sin(ang) * r1);
                                if (Vz) g.DrawLine(pi, a0, a1);
                                g.DrawLine(p, a0, a1);
                                if (Vz && crit) g.DrawLine(pw, a0, a1);
                            }
                    }
                    break;

                case CombatKind.Barrier:
                    if (it > -0.05f * D && it < 0.4f * D)
                    {
                        float k = Clamp01((it + 0.05f * D) / (0.45f * D));
                        PointF c = new PointF(s.def.x + offs[s.def] + s.def.dir * (s.def.fig.HalfWidth + 8) * S, to.Y);
                        float r = 22 * S;
                        PointF[] hex = new PointF[6];
                        for (int i = 0; i < 6; i++) hex[i] = new PointF(c.X + (float)Math.Cos(i * Math.PI / 3) * r * 0.55f, c.Y + (float)Math.Sin(i * Math.PI / 3) * r);
                        int al = (int)(200 * (1 - k));
                        if (Vz)
                        {
                            // 壺絵: 白い盾の形（黒の縁取り）
                            using (Brush b = new SolidBrush(Va(al / 3, VWhite))) g.FillPolygon(b, hex);
                            using (Pen p = new Pen(Va(al, VInk), 4.5f)) g.DrawPolygon(p, hex);
                            using (Pen p = new Pen(Va(al, VWhite), 2.2f)) g.DrawPolygon(p, hex);
                            break;
                        }
                        using (Brush b = new SolidBrush(Color.FromArgb(al / 3, 80, 140, 255))) g.FillPolygon(b, hex);
                        using (Pen p = new Pen(Color.FromArgb(al, 140, 190, 255), 2.5f)) g.DrawPolygon(p, hex);
                    }
                    break;

                case CombatKind.Breath:
                    if (lt > 0.3f * D && lt < 0.9f * D)
                    {
                        float grow = Clamp01((lt - 0.3f * D) / (0.15f * D));
                        float fade = lt > 0.7f * D ? 1 - (lt - 0.7f * D) / (0.2f * D) : 1;
                        float spread = 18 * S * grow + 4;
                        PointF tip = new PointF(from.X + dx * grow * 1.15f, from.Y + dy * grow * 1.15f);
                        PointF[] cone = {
                            from,
                            new PointF(tip.X + perp.X * spread, tip.Y + perp.Y * spread),
                            new PointF(tip.X + dx / len * 10 * S, tip.Y + dy / len * 10 * S),
                            new PointF(tip.X - perp.X * spread, tip.Y - perp.Y * spread),
                        };
                        if (Vz)
                        {
                            // 壺絵: 先が分かれた赤い炎の舌（黒の縁取り）。芯は黄土色と白
                            FlameTongues(g, from, tip, spread, lt, VRed, fade, true);
                            FlameTongues(g, from, LerpP(from, tip, 0.74f), spread * 0.55f, lt + 40, VOchre, fade, false);
                            FlameTongues(g, from, LerpP(from, tip, 0.45f), spread * 0.26f, lt + 80, VWhite, fade, false);
                            break;
                        }
                        if (grow > 0.05f)
                            using (LinearGradientBrush b = new LinearGradientBrush(from, tip,
                                       Color.FromArgb((int)(240 * fade), 255, 240, 120), Color.FromArgb((int)(170 * fade), 255, 70, 0)))
                                g.FillPolygon(b, cone);
                        for (int i = 0; i < 6; i++)
                        {
                            float u = ((lt * 0.004f + i / 6f) % 1f) * grow;
                            float wob = (float)Math.Sin(lt * 0.05f + i * 2) * spread * 0.6f * u;
                            float r = (3 + 5 * u) * S;
                            using (Brush b = new SolidBrush(Color.FromArgb((int)(200 * fade), 255, 200, 50)))
                                g.FillEllipse(b, from.X + dx * u + perp.X * wob - r, from.Y + dy * u + perp.Y * wob - r, r * 2, r * 2);
                        }
                    }
                    break;

                case CombatKind.Petrify:
                {
                    // 首の目から、灰緑色の視線が相手へ伸びる。石になるときは灰色の破片が舞う
                    float u = Clamp01((lt - 0.1f * D) / (0.35f * D));
                    float al = 1 - Clamp01((lt - 0.7f * D) / (0.3f * D));
                    if (u > 0 && al > 0)
                        for (int k = -1; k <= 1; k += 2)
                        {
                            PointF eye = new PointF(from.X + perp.X * 4 * k * S, from.Y + perp.Y * 4 * k * S);
                            PointF end = new PointF(eye.X + dx * u, eye.Y + dy * u);
                            if (Vz)
                                using (Pen pi = new Pen(Va(200 * al, VInk), 4f)) g.DrawLine(pi, eye, end);
                            using (Pen p = new Pen(Vz ? Va(220 * al, VWhite) : Color.FromArgb((int)(200 * al), 190, 230, 150), 2.2f))
                                g.DrawLine(p, eye, end);
                        }
                    if (s.ev.damage >= 3 && it >= 0 && it < 0.6f * D)
                    {
                        float k = it / (0.6f * D);
                        for (int i = 0; i < 8; i++)
                        {
                            double ang = i * 0.785 + k * 2;
                            float r = (10 + 22 * k) * S, sz = 3 * S + 1;
                            using (Brush b = new SolidBrush(Vz ? Va(230 * (1 - k), VInk) : Color.FromArgb((int)(220 * (1 - k)), 150, 150, 145)))
                                g.FillRectangle(b, to.X + (float)Math.Cos(ang) * r - sz, to.Y + (float)Math.Sin(ang) * r - sz, sz * 2, sz * 2);
                        }
                    }
                    break;
                }

                case CombatKind.Rock:
                {
                    // 大きな岩が弧を描いて飛び、当たれば砕ける
                    float u = (lt - 0.2f * D) / (0.35f * D);
                    if (u >= 0 && u <= 1)
                    {
                        float arc = (float)Math.Sin(u * Math.PI) * 50 * S;
                        float rr = 9 * S + 2;
                        PointF p = new PointF(from.X + dx * u, from.Y + dy * u - arc);
                        if (Vz)
                        {
                            // 壺絵: 黒い岩に、素焼きの色で刻んだひび
                            using (Brush b = new SolidBrush(VInk)) g.FillEllipse(b, p.X - rr, p.Y - rr, rr * 2, rr * 1.7f);
                            using (Pen pn = new Pen(VClay, 1.2f))
                            {
                                g.DrawArc(pn, p.X - rr * 0.6f, p.Y - rr * 0.6f, rr * 1.2f, rr * 1.0f, 200, 110);
                                g.DrawLine(pn, p.X - rr * 0.1f, p.Y + rr * 0.1f, p.X + rr * 0.5f, p.Y + rr * 0.45f);
                            }
                        }
                        else
                        {
                            using (Brush b = new SolidBrush(Color.FromArgb(235, 120, 112, 100))) g.FillEllipse(b, p.X - rr, p.Y - rr, rr * 2, rr * 1.7f);
                            using (Pen pn = new Pen(Color.FromArgb(235, 70, 64, 58), 1.5f)) g.DrawEllipse(pn, p.X - rr, p.Y - rr, rr * 2, rr * 1.7f);
                        }
                    }
                    if (s.ev.damage > 0 && lt >= 0.55f * D && lt < 0.85f * D)
                    {
                        float k = (lt - 0.55f * D) / (0.3f * D);
                        for (int i = 0; i < 7; i++)
                        {
                            double ang = -0.3 - i * 0.4;
                            float r = (6 + 26 * k) * S, sz = 2.5f * S + 1;
                            using (Brush b = new SolidBrush(Vz ? Va(230 * (1 - k), VInk) : Color.FromArgb((int)(220 * (1 - k)), 120, 112, 100)))
                                g.FillRectangle(b, to.X + (float)Math.Cos(ang) * r - sz, to.Y + (float)Math.Sin(ang) * r + k * 10 * S - sz, sz * 2, sz * 2);
                        }
                    }
                    break;
                }

                case CombatKind.Arrow:
                {
                    // 矢がまっすぐ飛び、当たれば刺さったまま残る。はね返されると、くるくる落ちる
                    PointF bow = HandOf(s.atk, lane, 40, 68);
                    float dir = s.atk.dir, slope = (float)(Math.Atan2(to.Y - bow.Y, Math.Abs(to.X - bow.X)) * 180 / Math.PI);
                    PointF end = new PointF(to.X + dir * 5 * S, to.Y);
                    if (lt >= 0.38f * D && lt < 0.5f * D) DrawArrow(g, LerpP(bow, end, (lt - 0.38f * D) / (0.12f * D)), dir, slope, S, 1);
                    else if (lt >= 0.5f * D && s.ev.damage > 0) { if (!s.ev.killed || lt < D) DrawArrow(g, end, dir, slope, S, 1 - Clamp01((lt - 1.5f * D) / (0.4f * D))); }
                    else if (lt >= 0.5f * D)
                    {
                        float k = (lt - 0.5f * D) / (0.7f * D);
                        if (k < 1) DrawArrow(g, new PointF(end.X - dir * (18 + 40 * k) * S, to.Y + (-50 * k + 110 * k * k) * S), dir, slope + 420 * k, S, 1 - k * k);
                    }
                    break;
                }

                case CombatKind.Stool:
                {
                    DrawBubble(g, s.ev.text, HeadOf(s.atk, lane, offs[s.atk]), Hold(lt, 0, 0.1f * D, 1.9f * D, 2.4f * D), lane.scale);
                    PointF hand = HandOf(s.atk, lane, 10, 84);
                    float u = (lt - 0.22f * D) / (0.28f * D);
                    if (u < 0) DrawStool(g, hand, 0, S, 1);
                    else if (u < 1) DrawStool(g, new PointF(hand.X + (to.X - hand.X) * u, hand.Y + (to.Y - hand.Y) * u - (float)Math.Sin(u * Math.PI) * 26 * S), -s.atk.dir * u * 300, S, 1);
                    else
                    {
                        // 当たってはね返り、床にころがる
                        float k = Clamp01((lt - 0.5f * D) / (0.5f * D)), y0 = to.Y, y1 = lane.groundY - 9 * S;
                        DrawStool(g, new PointF(to.X - s.atk.dir * 44 * S * k, y0 + (y1 - y0) * k * k - (float)Math.Sin(k * Math.PI) * 14 * S), -s.atk.dir * (300 - 210 * k), S, 1 - Clamp01((lt - 1.9f * D) / (0.5f * D)));
                    }
                    break;
                }

                case CombatKind.Web:
                    DrawWebShot(g, from, to, lt, D, S);
                    break;

                case CombatKind.AcidSpit:
                {
                    Color dot = Color.FromArgb(220, 150, 220, 60);
                    for (int i = 0; i < 8; i++)
                    {
                        float u = (lt - 0.25f * D) / (0.3f * D) - i * 0.06f;
                        if (u < 0 || u > 1) continue;
                        float j = (float)Math.Sin(i * 2.3f) * 5 * S;
                        if (Vz)
                        {
                            // 壺絵: 酸は白いしずく（黒の縁）に赤の芯
                            float px = from.X + dx * u + perp.X * j, py = from.Y + dy * u + perp.Y * j;
                            InkDot(g, VWhite, 230, px, py, 2.4f);
                            using (Brush b = new SolidBrush(VRed)) g.FillEllipse(b, px - 0.9f, py - 0.9f, 1.8f, 1.8f);
                            continue;
                        }
                        using (Brush b = new SolidBrush(dot))
                            g.FillEllipse(b, from.X + dx * u + perp.X * j - 2f, from.Y + dy * u + perp.Y * j - 2f, 4, 4);
                    }
                    break;
                }

                case CombatKind.Freeze:
                    for (int i = 0; i < 10; i++)
                    {
                        float u = (lt - 0.25f * D) / (0.3f * D) - i * 0.06f;
                        if (u < 0 || u > 1) continue;
                        float j = (float)Math.Sin(i * 1.7f) * 8 * S;
                        if (Vz) { InkDot(g, VWhite, 230, from.X + dx * u + perp.X * j, from.Y + dy * u + perp.Y * j, 2.4f); continue; }
                        using (Brush b = new SolidBrush(Color.FromArgb(220, 220, 250, 255)))
                            g.FillEllipse(b, from.X + dx * u + perp.X * j - 2.5f, from.Y + dy * u + perp.Y * j - 2.5f, 5, 5);
                    }
                    break;

                case CombatKind.Charm:
                    using (Font f = new Font("Meiryo UI", 10 + 6 * lane.scale, FontStyle.Bold))
                        for (int i = 0; i < 3; i++)
                        {
                            float u = (lt - 0.15f * D) / (0.4f * D) - i * 0.15f;
                            if (u < 0 || u > 1) continue;
                            float wv = (float)Math.Sin(u * 10 + i) * 10 * S;
                            float nx = from.X + dx * u + perp.X * wv - 6, ny = from.Y + dy * u + perp.Y * wv - 10;
                            if (Vz)
                            {
                                // 壺絵: 赤い音符に黒の縁
                                using (Brush b = new SolidBrush(VInk))
                                    for (int ox = -1; ox <= 1; ox++) for (int oy = -1; oy <= 1; oy++)
                                            if (ox != 0 || oy != 0) g.DrawString("♪", f, b, nx + ox, ny + oy);
                                using (Brush b = new SolidBrush(VRed)) g.DrawString("♪", f, b, nx, ny);
                                continue;
                            }
                            using (Brush b = new SolidBrush(Color.FromArgb(230, 255, 130, 200)))
                                g.DrawString("♪", f, b, nx, ny);
                        }
                    break;

                case CombatKind.Polymorph:
                    if (lt > 0.3f * D && lt < 0.8f * D)
                    {
                        float head = Clamp01((lt - 0.3f * D) / (0.2f * D));
                        float fade = lt > 0.6f * D ? 1 - (lt - 0.6f * D) / (0.2f * D) : 1;
                        PointF[] pts = new PointF[20];
                        for (int i = 0; i < pts.Length; i++)
                        {
                            float u = head * i / (pts.Length - 1);
                            float wv = (float)Math.Sin(i * 1.2f - lt * 0.03f) * 6 * S;
                            pts[i] = new PointF(from.X + dx * u + perp.X * wv, from.Y + dy * u + perp.Y * wv);
                        }
                        if (Vz)
                            using (Pen pi = new Pen(Va(230 * fade, VInk), 4.5f)) g.DrawCurve(pi, pts);
                        using (Pen p = new Pen(Vz ? Va(240 * fade, VRed) : Color.FromArgb((int)(230 * fade), 220, 80, 255), 2.5f)) g.DrawCurve(p, pts);
                    }
                    if (it >= 0 && it < 0.5f * D)
                    {
                        float k = it / (0.5f * D);
                        for (int i = 0; i < 6; i++)
                        {
                            float r = (8 + k * 14) * S;
                            double ang = i * Math.PI / 3 + k;
                            float cx = to.X + (float)Math.Cos(ang) * r * 0.8f, cy = to.Y + (float)Math.Sin(ang) * r * 0.8f;
                            if (Vz) { InkDot(g, VWhite, 200 * (1 - k), cx, cy, r * 0.5f); continue; }
                            using (Brush b = new SolidBrush(Color.FromArgb((int)(180 * (1 - k)), 200, 200, 210)))
                                g.FillEllipse(b, cx - r * 0.6f, cy - r * 0.6f, r * 1.2f, r * 1.2f);
                        }
                    }
                    break;
            }
        }

        // 矢。tip は矢じりの先、deg は下向きの傾き（度）
        static void DrawArrow(Graphics g, PointF tip, float dir, float deg, float S, float al)
        {
            if (al <= 0.01f) return;
            GraphicsState st = g.Save();
            g.TranslateTransform(tip.X, tip.Y);
            g.ScaleTransform(dir * S, S);
            g.RotateTransform(deg);
            Color shaft = Va(255 * al, Vz ? VInk : Color.FromArgb(205, 176, 126)), head = Va(255 * al, Vz ? VInk : Color.FromArgb(222, 228, 236)), feather = Va(255 * al, Vz ? VRed : Color.FromArgb(205, 60, 60));
            if (Vz) using (Pen p = new Pen(Va(255 * al, VClay), 4f)) g.DrawLine(p, -44, 0, -4, 0);
            using (Pen p = new Pen(shaft, 1.8f)) g.DrawLine(p, -44, 0, -6, 0);
            using (Brush b = new SolidBrush(head)) g.FillPolygon(b, new[] { new PointF(0, 0), new PointF(-9, -3.2f), new PointF(-7, 0), new PointF(-9, 3.2f) });
            using (Pen p = new Pen(feather, 1.6f))
                for (int i = 0; i < 3; i++) { g.DrawLine(p, -42 + i * 4, 0, -47 + i * 4, -4); g.DrawLine(p, -42 + i * 4, 0, -47 + i * 4, 4); }
            g.Restore(st);
        }

        // 足台（3本足の低い腰掛け）。p はまん中
        static void DrawStool(Graphics g, PointF p, float rot, float S, float al)
        {
            if (al <= 0.01f) return;
            GraphicsState st = g.Save();
            g.TranslateTransform(p.X, p.Y);
            g.ScaleTransform(S, S);
            g.RotateTransform(rot);
            Color wood = Va(255 * al, Vz ? VInk : Color.FromArgb(150, 100, 56)), edge = Va(255 * al, Vz ? VClay : Color.FromArgb(84, 54, 30)), cushion = Va(255 * al, Vz ? VRed : Color.FromArgb(165, 55, 50));
            foreach (float x in new[] { -10f, 0f, 10f })
            {
                using (Pen q = new Pen(edge, 5f)) g.DrawLine(q, x * 0.7f, -3, x, 9);
                using (Pen q = new Pen(wood, 3.4f)) g.DrawLine(q, x * 0.7f, -3, x, 9);
            }
            using (Brush b = new SolidBrush(edge)) g.FillRectangle(b, -14, -9, 28, 8);
            using (Brush b = new SolidBrush(wood)) g.FillRectangle(b, -13, -6, 26, 4);
            using (Brush b = new SolidBrush(cushion)) g.FillRectangle(b, -13, -8, 26, 2.4f);
            g.Restore(st);
        }

        // 壺絵の炎: from から tip へ広がり、先が3つの舌に分かれてゆらめく
        static void FlameTongues(Graphics g, PointF from, PointF tip, float spread, float lt, Color col, float al, bool outline)
        {
            float dx = tip.X - from.X, dy = tip.Y - from.Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 4) return;
            // u: 口から先へ（1で tip）、v: 横（±1 で広がりの端）
            PointF At(float u, float v) { return new PointF(from.X + dx * u - dy / len * spread * v, from.Y + dy * u + dx / len * spread * v); }
            float w = (float)Math.Sin(lt * 0.035f) * 0.07f, w2 = (float)Math.Sin(lt * 0.05f + 2) * 0.07f;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddBezier(from, At(0.3f, -0.1f), At(0.55f, -0.75f + w), At(0.98f + w, -1.05f));        // 片側の縁から1つ目の舌の先
                path.AddBezier(At(0.98f + w, -1.05f), At(0.85f, -0.75f), At(0.72f, -0.55f), At(0.74f, -0.3f));  // 切れこみ
                path.AddBezier(At(0.74f, -0.3f), At(0.9f, -0.4f), At(1.0f, -0.1f), At(1.14f + w2, 0.05f));      // まん中の舌
                path.AddBezier(At(1.14f + w2, 0.05f), At(0.98f, 0.2f), At(0.84f, 0.15f), At(0.72f, 0.38f));
                path.AddBezier(At(0.72f, 0.38f), At(0.82f, 0.5f), At(0.88f, 0.8f), At(0.93f - w, 1.1f));        // 3つ目の舌
                path.AddBezier(At(0.93f - w, 1.1f), At(0.6f, 0.95f + w2), At(0.3f, 0.2f), from);
                path.CloseFigure();
                if (outline)
                    using (Pen p = new Pen(Va(240 * al, VInk), 3f) { LineJoin = LineJoin.Round }) g.DrawPath(p, path);
                using (Brush b = new SolidBrush(Va(245 * al, col))) g.FillPath(b, path);
            }
        }

        // 白い線（壺絵では黒の縁取りをつける）
        static void SilkLine(Graphics g, PointF[] pts, float w, float al)
        {
            if (al <= 0.01f || pts.Length < 2) return;
            if (Vz)
                using (Pen pi = new Pen(Va(230 * al, VInk), w + 2.2f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawLines(pi, pts);
            using (Pen p = new Pen(Va(240 * al, Vz ? VWhite : Color.FromArgb(245, 245, 245)), w) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLines(p, pts);
        }

        // 大蜘蛛の糸: 口もとから少したわんだ1本の糸が伸び、届くとぴんと張る（からまった姿は DrawWebCoat()）
        void DrawWebShot(Graphics g, PointF from, PointF to, float lt, float D, float S)
        {
            float u = Clamp01((lt - 0.2f * D) / (0.3f * D));
            if (lt < 0.2f * D) return;
            float strandAl = 1 - Clamp01((lt - 0.9f * D) / (0.4f * D));
            // 糸（伸びるあいだは大きくたわみ、届くとぴんと張る）
            float sag = (14 - 9 * u) * S;
            int n = 14;
            var pts = new List<PointF>();
            for (int i = 0; i <= n; i++)
            {
                float k = u * i / n;
                float bow = (float)Math.Sin(Math.PI * (i / (float)n)) * sag;
                pts.Add(new PointF(from.X + (to.X - from.X) * k, from.Y + (to.Y - from.Y) * k + bow));
            }
            SilkLine(g, pts.ToArray(), 1.3f, strandAl);
            if (u < 1)
            {
                // 先端の糸の玉
                PointF tip = pts[pts.Count - 1];
                if (Vz) InkDot(g, VWhite, 240, tip.X, tip.Y, 2.6f * S + 0.8f);
                else using (Brush b = new SolidBrush(Color.FromArgb(240, 245, 245, 245))) g.FillEllipse(b, tip.X - 3 * S, tip.Y - 3 * S, 6 * S, 6 * S);
            }
        }

        //
        // 戦闘以外の場面の演出（手に持つ物・飛ぶ物・光・吹き出し・文字）
        //
        // 大波: 画面の端から端へ、泡立つ波の山が横切る（dir: +1 なら左から右へ）
        void DrawWave(Graphics g, Lane lane, int dir, float lt, float D, float S, float time)
        {
            float u = lt / (0.8f * D);
            if (u < 0 || u > 1.2f) return;
            float W = pic.Width, gy = lane.groundY;
            float crest = dir > 0 ? -80 + u * (W + 160) : W + 80 - u * (W + 160);
            float h = 95 * S, back = 140 * S;
            float fade = u > 1 ? 1 - (u - 1) / 0.2f : 1;
            using (GraphicsPath path = new GraphicsPath())
            {
                // 波の山（進む側が切り立ち、後ろへなだらかに）
                float x0 = crest - dir * back, x1 = crest + dir * 18 * S;
                path.AddLine(x0, gy, x0, gy - h * 0.25f);
                path.AddBezier(x0, gy - h * 0.25f, crest - dir * back * 0.5f, gy - h * 0.6f, crest - dir * 20 * S, gy - h * 1.05f, crest, gy - h);
                path.AddBezier(crest, gy - h, crest + dir * 22 * S, gy - h * 0.95f, crest + dir * 10 * S, gy - h * 0.45f, x1, gy);
                path.CloseFigure();
                if (Vz)
                {
                    // 壺絵: 黒い波に、素焼きの色で刻んだ巻き波の線。縁は白
                    using (Brush b = new SolidBrush(Va(225 * fade, VInk))) g.FillPath(b, path);
                    using (Pen p = new Pen(Va(230 * fade, VClay), 1.6f))
                        for (int i = 1; i <= 3; i++)
                        {
                            float cx = crest - dir * back * 0.22f * i, cy = gy - h * (0.78f - 0.17f * i);
                            float rr = h * (0.16f - 0.025f * i);
                            if (dir > 0) g.DrawArc(p, cx - rr, cy - rr, rr * 2, rr * 2, 150, 250);
                            else g.DrawArc(p, cx - rr, cy - rr, rr * 2, rr * 2, 140, -250);
                        }
                    using (Pen p = new Pen(Va(240 * fade, VWhite), 2.5f)) g.DrawPath(p, path);
                }
                else
                {
                    using (Brush b = new SolidBrush(Color.FromArgb((int)(170 * fade), 40, 110, 175))) g.FillPath(b, path);
                    using (Pen p = new Pen(Color.FromArgb((int)(230 * fade), 220, 240, 255), 2.5f)) g.DrawPath(p, path);
                }
            }
            // しぶき
            Random r = new Random(7);
            for (int i = 0; i < 14; i++)
            {
                float k = (float)r.NextDouble();
                float x = crest - dir * k * back * 0.8f + (float)Math.Sin(time * 9 + i) * 4;
                float y = gy - h * (0.7f + 0.5f * (float)r.NextDouble()) * (1 - k * 0.6f);
                float rr = (2 + 3 * (float)r.NextDouble()) * S + 1;
                if (Vz) { InkDot(g, VWhite, 230 * fade, x, y, rr * 0.8f); continue; }
                using (Brush b = new SolidBrush(Color.FromArgb((int)(220 * fade), 235, 245, 255))) g.FillEllipse(b, x - rr, y - rr, rr * 2, rr * 2);
            }
        }

        // ゼウスの雷: 空が白く光り、頭上からジグザグの稲妻が落ちる
        void DrawLightning(Graphics g, Lane lane, PointF head, float lt, float D, float S)
        {
            if (lt < 0.1f * D || lt > 0.55f * D) return;
            float k = (lt - 0.1f * D) / (0.45f * D);
            int al = (int)(255 * (1 - k));
            using (Brush b = new SolidBrush(Vz ? Va(90 * (1 - k), VWhite) : Color.FromArgb((int)(120 * (1 - k)), 255, 255, 235)))
                g.FillRectangle(b, 0, 0, pic.Width, lane.groundY);
            Random r = new Random(11);
            var pts = new List<PointF>();
            float x = head.X + 30 * S, y = 0;
            pts.Add(new PointF(x, y));
            while (y < head.Y - 6)
            {
                y = Math.Min(head.Y - 6, y + (14 + 10 * (float)r.NextDouble()) * S);
                x = head.X + ((float)r.NextDouble() - 0.5f) * 36 * S * (1 - y / Math.Max(1, head.Y));
                pts.Add(new PointF(x, y));
            }
            // 壺絵: 黒の縁取りの白い稲妻（光のにじみは描かない）
            using (Pen glow = new Pen(Vz ? Va(al, VInk) : Color.FromArgb(al / 2, 255, 240, 120), Vz ? 5.5f : 7f))
            using (Pen core = new Pen(Vz ? Va(al, VWhite) : Color.FromArgb(al, 255, 255, 230), 2.5f))
            {
                g.DrawLines(glow, pts.ToArray());
                g.DrawLines(core, pts.ToArray());
            }
        }

        void DrawSoloEffect(Graphics g, Lane lane, Sched s, float t, float time, Dictionary<Actor, Anim> anims, Dictionary<Actor, Motion> motions)
        {
            float lt = t - s.start, D = s.dur;
            if (lt < 0) return;
            float S = BaseScale * lane.scale;
            float fs = 9f + 4f * lane.scale;
            CombatEvent ev = s.ev;
            Actor who = s.atk;
            PointF head = HeadOf(who, lane, motions[who].off);

            switch (ev.kind)
            {
                case CombatKind.Pickup:
                {
                    string text; Color c;
                    if (ev.item is Gold) { text = "+$" + ev.damage; c = Color.Gold; }
                    else if (ItemDesigns.IsCorpse(ev.item)) { text = "食べた"; c = Color.LightGreen; }
                    else { text = ev.item.name; c = Color.White; }
                    DrawRising(g, text, c, head, lt - 0.5f * D, fs - 1);
                    break;
                }

                case CombatKind.Use:
                    DrawUse(g, lane, s, lt, time, head, fs);
                    break;

                case CombatKind.Fall:
                {
                    PointF pit = CenterOf(s.def, lane, 0);
                    DrawRising(g, "落ちた！", Color.FromArgb(255, 120, 90), new PointF(pit.X, pit.Y - 70 * S), lt - 0.3f * D, fs);
                    if (ev.charybdis && lt > 0.7f * D && lt < 0.7f * D + 400)
                    {
                        float k = (lt - 0.7f * D) / 400f;
                        float r = (10 + 30 * k) * S;
                        using (Pen p = new Pen(Vz ? Va(230 * (1 - k), VWhite) : Color.FromArgb((int)(220 * (1 - k)), 230, 245, 255), 2))
                            g.DrawEllipse(p, pit.X - r, pit.Y - r * 0.25f, r * 2, r * 0.5f);
                    }
                    break;
                }

                case CombatKind.Dig:
                    DrawDig(g, lane, s, lt, fs);
                    break;

                case CombatKind.Wave:
                    DrawWave(g, lane, Math.Sign(ev.damage), lt, D, S, time);
                    DrawRising(g, Lang.T(ev.rock ? "岩に激突！" : "大波！") + (ev.hurt > 0 ? " -" + ev.hurt : ""), Color.FromArgb(150, 210, 255), head, lt - (ev.rock ? 0.6f : 0.3f) * D, fs);
                    break;

                case CombatKind.Raft:
                {
                    // 浜に並べた木材（置いた分だけ）。帆布があれば帆も立てる
                    bool placed = lt >= 0.4f * D;
                    int logs = Math.Min(CalypsoQuest.TimberNeeded, ev.damage);
                    float left = 218 - logs * 9 * S;
                    if (placed && (logs > 0 || ev.sail)) DrawRaft(g, left, left + logs * 18 * S, lane.groundY - 9 * S, S, logs, ev.sail, time);
                    DrawRising(g, ev.success ? "筏ができた！" : Lang.F("木材 {0}/{1}", logs, CalypsoQuest.TimberNeeded) + (ev.sail ? Lang.T("・帆布") : ""), Color.Gold, head, lt - 0.4f * D, fs, 1200);
                    break;
                }

                case CombatKind.Lightning:
                    DrawLightning(g, lane, head, lt, D, S);
                    DrawRising(g, Lang.T("雷！") + " -" + ev.damage, Color.FromArgb(255, 245, 140), head, lt - 0.3f * D, fs);
                    break;

                case CombatKind.Talk:
                    {
                    float at = ev.attacker is Hermes ? 0.35f : 0.05f;      // ヘルメースは降り立ってから話す
                    DrawBubble(g, ev.text, head, Hold(lt, at * D, (at + 0.1f) * D, D, D + BubbleTail(lane, s)), lane.scale);
                    if (ev.damage > 0) DrawRising(g, "+" + ev.damage + " Gold", Color.Gold, HeadOf(s.def, lane, 0), lt - 0.8f * D, fs);      // 歌を聞いた王がくれた金貨
                    }
                    break;

                case CombatKind.Give:
                {
                    Actor rc = s.def;
                    PointF hand = HandOf(who, lane, 28, 62), rhand = HandOf(rc, lane, 26, 60);
                    if (lt >= 0.1f * D && lt < 0.55f * D)
                    {
                        // Kerkis が弧を描いて Silenos の手へ
                        float u = Clamp01((lt - 0.1f * D) / (0.4f * D));
                        PointF p = LerpP(hand, rhand, u);
                        p.Y -= (float)Math.Sin(u * Math.PI) * 30 * S;
                        DrawFigureAt(g, s.itemFig, p, S * 1.4f, 1, u * 360, 1, time);
                    }
                    if (lt >= 0.6f * D && lt < 0.95f * D && !ev.success)      // success = お礼の品（金貨は動かない）
                    {
                        // お礼の金貨が返ってくる
                        float u = Clamp01((lt - 0.6f * D) / (0.3f * D));
                        for (int i = 0; i < 3; i++)
                        {
                            float ui = Clamp01(u * 1.3f - i * 0.15f);
                            PointF p = LerpP(rhand, hand, ui);
                            p.Y -= (float)Math.Sin(ui * Math.PI) * (20 + i * 6) * S;
                            DrawCoin(g, p, S);
                        }
                    }
                    DrawBubble(g, "ありがとう！", HeadOf(rc, lane, 0), Hold(lt, 0.5f * D, 0.6f * D, D, D + BubbleTail(lane, s)), lane.scale);
                    if (ev.damage > 0) DrawRising(g, "+" + ev.damage + " Gold", Color.Gold, head, lt - 0.9f * D, fs);
                    break;
                }

                case CombatKind.Feast:
                    DrawTable(g, 206, lane.groundY, S, Clamp01((lt - 0.3f * D) / (0.12f * D)));
                    DrawBubble(g, ev.text, head, Hold(lt, 0.03f * D, 0.08f * D, 0.42f * D, 0.48f * D), lane.scale);
                    DrawRising(g, "HP・MP が満タンになった！", Color.LightGreen, HeadOf(s.def, lane, 0), lt - 0.78f * D, fs, 1500);
                    break;

                case CombatKind.Discus:
                    DrawDiscus(g, lane, s, lt, head, fs);
                    break;

                case CombatKind.Voyage:
                    DrawVoyage(g, lane, s, lt, time, motions[who], fs);
                    break;

                case CombatKind.AxeShot:
                    DrawAxeShot(g, lane, s, lt, anims[who], fs);
                    break;

                case CombatKind.Reunion:
                {
                    DrawBubble(g, ev.text, head, Hold(lt, 0.03f * D, 0.07f * D, 0.5f * D, 0.55f * D), lane.scale);
                    float mid = (who.x + motions[who].off + s.def.x + motions[s.def].off) / 2, after = lt - 0.72f * D;
                    // 手を取り合った2人の上に、ハートが浮かぶ
                    for (int i = 0; i < 3 && after > i * 260; i++)
                    {
                        float k = (after - i * 260) / 1500f % 1f;
                        Figure.DrawHeart(g, new PointF(mid + (i - 1) * 24 * S + (float)Math.Sin(k * 7 + i) * 4 * S, head.Y - (6 + 34 * k) * S), (7 - 2 * k) * S, new Anim { time = time, alpha = 1 - k });
                    }
                    DrawRising(g, "おかえりなさい", Color.Gold, new PointF(mid, head.Y - 34 * S), after, fs + 2, 2200);
                    break;
                }

                case CombatKind.Embed:
                    DrawEmbed(g, lane, s, lt, time, head, fs);
                    break;

                case CombatKind.GemsComplete:
                {
                    // 4つの宝石が Hero の頭上をまわる
                    Color[] gems = { Color.FromArgb(255, 183, 197), Color.FromArgb(15, 82, 186), Color.FromArgb(255, 191, 0), Color.FromArgb(127, 255, 212) };
                    float al = Hold(lt, 0, 0.15f * D, D, D + 600);
                    PointF c = new PointF(head.X, head.Y - 12 * S);
                    for (int i = 0; i < 4; i++)
                    {
                        double th = time * 2.5 + i * Math.PI / 2;
                        PointF p = new PointF(c.X + (float)Math.Cos(th) * 26 * S, c.Y + (float)Math.Sin(th) * 8 * S);
                        {
                            GemFig gem = new GemFig(gems[i], false);
                            DrawFigureAt(g, gem, new PointF(p.X, p.Y + 8 * S), S, 1, 0, al, time);
                            gem.ReleaseVase();
                        }
                    }
                    DrawRising(g, "伝説の宝石が揃った！", Color.Gold, new PointF(head.X, head.Y - 20 * S), lt - 0.2f * D, fs + 2, 1600);
                    break;
                }
            }
        }

        // 宴の食卓: 肉・パン・葡萄酒の壺。al で現れる
        static void DrawTable(Graphics g, float x, float gy, float S, float al)
        {
            if (al <= 0) return;
            Color wood = Va(255 * al, Vz ? VInk : Color.FromArgb(120, 80, 48)), jar = Va(255 * al, Vz ? VInk : Color.FromArgb(186, 104, 58)), rim = Va(255 * al, Vz ? VClay : Color.FromArgb(90, 44, 26));
            Color meat = Va(255 * al, Vz ? VRed : Color.FromArgb(150, 66, 40)), bread = Va(255 * al, Vz ? VOchre : Color.FromArgb(222, 176, 104)), bone = Va(255 * al, Vz ? VWhite : Color.FromArgb(240, 232, 214));
            Func<float, float, PointF> P = (px, py) => new PointF(x + px * S, gy + py * S);
            using (Brush b = new SolidBrush(wood)) g.FillRectangle(b, x - 42 * S, gy - 32 * S, 84 * S, 5 * S);
            using (Pen p = new Pen(wood, 4 * S)) { g.DrawLine(p, P(-34, -28), P(-38, 0)); g.DrawLine(p, P(34, -28), P(38, 0)); }
            // 骨つきの肉
            using (Pen p = new Pen(bone, 3.4f * S)) g.DrawLine(p, P(-37, -40), P(-18, -36));
            using (Brush b = new SolidBrush(meat)) g.FillEllipse(b, x - 32 * S, gy - 45 * S, 22 * S, 14 * S);
            // パン
            using (Brush b = new SolidBrush(bread)) { g.FillEllipse(b, x - 7 * S, gy - 41 * S, 15 * S, 9 * S); g.FillEllipse(b, x + 1 * S, gy - 45 * S, 14 * S, 9 * S); }
            // 葡萄酒の壺（取っ手が2つ）
            using (Pen p = new Pen(jar, 2.4f * S)) { g.DrawArc(p, x + 14 * S, gy - 60 * S, 10 * S, 14 * S, 90, 200); g.DrawArc(p, x + 30 * S, gy - 60 * S, 10 * S, 14 * S, 250, 200); }
            using (Brush b = new SolidBrush(jar)) { g.FillEllipse(b, x + 17 * S, gy - 56 * S, 20 * S, 25 * S); g.FillRectangle(b, x + 22 * S, gy - 64 * S, 10 * S, 12 * S); g.FillRectangle(b, x + 19 * S, gy - 66 * S, 16 * S, 3.4f * S); }
            using (Pen p = new Pen(rim, 1.3f * S)) { g.DrawLine(p, P(18.5f, -47), P(35.5f, -47)); g.DrawLine(p, P(18.5f, -43), P(35.5f, -43)); }
        }

        const float DiscusX = 56f, DiscusCell = 17f;    // 円盤を投げる場面: Hero の立つ所と、1マスの幅

        static void DrawDisc(Graphics g, PointF p, float rx, float ry)
        {
            using (Brush b = new SolidBrush(Vz ? VClay : Color.FromArgb(90, 60, 32))) g.FillEllipse(b, p.X - rx - 1.3f, p.Y - ry - 1.3f, rx * 2 + 2.6f, ry * 2 + 2.6f);
            using (Brush b = new SolidBrush(Vz ? VInk : Color.FromArgb(205, 155, 85))) g.FillEllipse(b, p.X - rx, p.Y - ry, rx * 2, ry * 2);
            using (Pen q = new Pen(Vz ? VClay : Color.FromArgb(140, 95, 50), 1f)) g.DrawEllipse(q, p.X - rx * 0.6f, p.Y - ry * 0.6f, rx * 1.2f, ry * 1.2f);
        }

        // 円盤投げ: 回っている間は手に持ち、投げると弧を描いて落ちる。若者たちの記録の所に、しるしの旗
        void DrawDiscus(Graphics g, Lane lane, Sched s, float lt, PointF head, float fs)
        {
            float D = s.dur, S = BaseScale * lane.scale;
            CombatEvent ev = s.ev;
            if (ev.far < 0)
            {
                float u = Clamp01((lt - 0.1f * D) / (0.6f * D)), side = (float)Math.Cos(u * 2 * Math.PI);
                if (ev.success || lt < 0.7f * D) DrawDisc(g, new PointF(s.atk.x + side * 26 * S, lane.groundY - 62 * S), Math.Max(2.5f, 8 * S * Math.Abs(side)), 8 * S);
                DrawRising(g, ev.success ? Lang.F("ぐるり！ {0}回", ev.damage) : "足が円から出た！", ev.success ? Color.White : Color.FromArgb(255, 120, 90), head, lt - 0.55f * D, fs, 1100);
                return;
            }
            // 記録の旗と、1マスごとの目盛り
            float best = DiscusX + PhaeaciaQuest.WinDistance * DiscusCell, gy = lane.groundY;
            using (Pen p = new Pen(Vz ? VInk : Color.FromArgb(200, 200, 190), 1.2f))
                for (int i = 1; i <= 16; i++) g.DrawLine(p, DiscusX + i * DiscusCell, gy, DiscusX + i * DiscusCell, gy - (i % 5 == 0 ? 7 : 4));
            using (Pen p = new Pen(Vz ? VInk : Color.FromArgb(120, 80, 48), 2.4f)) g.DrawLine(p, best, gy, best, gy - 44 * S);
            using (Brush b = new SolidBrush(Vz ? VRed : Color.FromArgb(150, 60, 170))) g.FillPolygon(b, new[] { new PointF(best, gy - 44 * S), new PointF(best + 20 * S, gy - 37 * S), new PointF(best, gy - 29 * S) });
            if (Vz) DrawInscribed(g, "記録", 8f, new PointF(best, gy + 4)); else DrawOutlined(g, "記録", 8f, Color.White, new PointF(best, gy + 3), true);
            float land = DiscusX + ev.far * DiscusCell, v = Clamp01((lt - 0.24f * D) / (0.48f * D));
            if (lt < 0.24f * D) DrawDisc(g, HandOf(s.atk, lane, -16, 74), 8 * S, 8 * S);
            else
            {
                float x0 = DiscusX + 30 * S, y0 = gy - 70 * S;
                PointF p = new PointF(x0 + (land - x0) * v, y0 + (gy - 3 - y0) * v - (float)Math.Sin(v * Math.PI) * 90 * S);
                DrawDisc(g, p, 9 * S, (v < 1 ? 3.5f : 2.5f) * S);
            }
            DrawRising(g, Lang.F("{0} マス！", ev.far), ev.far >= PhaeaciaQuest.WinDistance ? Color.Gold : Color.White, new PointF(Math.Min(land, pic.Width - 40), gy - 46 * S), lt - 0.72f * D, fs + 1, 1300);
        }

        const float StoneAt = 0.72f;    // 船旅: 帰りの船が石になる時刻（場面の長さに対する割合）

        // 船旅: Hero は船の甲板で、毛布にくるまって眠っている。怒りをまねいていれば、帰りの船が石に変わる
        void DrawVoyage(Graphics g, Lane lane, Sched s, float lt, float time, Motion m, float fs)
        {
            float D = s.dur, S = BaseScale * lane.scale, x = s.atk.x + m.off, gy = lane.groundY;
            bool aboard = !s.ev.success || lt < 0.42f * D;
            if (aboard)
            {
                float y = gy + (-22 + (float)Math.Sin((time + s.atk.phase) * 1.3f) * 1.6f) * S, hx = x - 30 * S;
                Color skin = Vz ? VInk : Color.FromArgb(222, 172, 128), rug = Vz ? VRed : Color.FromArgb(150, 60, 70), edge = Vz ? VClay : Color.FromArgb(70, 40, 40);
                using (Brush b = new SolidBrush(edge)) { g.FillEllipse(b, hx - 6.5f * S, y - 12.5f * S, 13 * S, 13 * S); g.FillEllipse(b, hx + 2 * S, y - 12.5f * S, 44 * S, 15 * S); }
                using (Brush b = new SolidBrush(rug)) g.FillEllipse(b, hx + 3.2f * S, y - 11.3f * S, 41.6f * S, 12.6f * S);
                using (Brush b = new SolidBrush(skin)) g.FillEllipse(b, hx - 5.4f * S, y - 11.4f * S, 10.8f * S, 10.8f * S);
                if (Vz) using (Pen p = new Pen(VClay, 1.1f)) g.DrawLine(p, hx - 1.5f * S, y - 7 * S, hx + 2 * S, y - 6.4f * S);
                using (Font f = new Font("Meiryo UI", 11, FontStyle.Bold))
                    for (int i = 0; i < 3; i++)
                    {
                        float k = (lt / 1500f + i / 3f) % 1f;
                        using (Brush b = new SolidBrush(Va(235 * (1 - k), Vz ? VWhite : Color.FromArgb(220, 230, 255)))) g.DrawString("Z", f, b, hx - (4 + k * 20) * S, y - (30 + k * 34) * S);
                    }
            }
            float top = gy - 124 * S;
            DrawRising(g, "Hero は深く眠っている…", Color.White, new PointF(Math.Max(100, x), top), lt - 0.06f * D, fs, s.ev.success ? 1500 : 2100);
            if (s.ev.success)
            {
                DrawRising(g, "船は国へ帰っていく", Color.White, new PointF(x, top), lt - 0.47f * D, fs, 1000);
                DrawRising(g, "ポセイドンの怒り！ 船が石に…", Color.FromArgb(255, 120, 90), new PointF(x, top), lt - StoneAt * D, fs, 2200);
            }
        }

        // 弓の競技: 12本の斧の穴を1本の矢が射通し、ゼウスの雷がとどろく
        void DrawAxeShot(Graphics g, Lane lane, Sched s, float lt, Anim hero, float fs)
        {
            float D = s.dur, S = BaseScale * lane.scale, gy = lane.groundY, W = pic.Width;
            PointF bow = HandOf(s.atk, lane, 40, 68);
            float axe = (gy - bow.Y) / -AxeRowFig.HoleY, x0 = 122, step = (W - 16 - x0) / 11;
            float tip = bow.X + (W + 90 - bow.X) * Clamp01((lt - 0.35f * D) / (0.15f * D));
            Anim still = new Anim { alpha = 1 };
            // 矢は斧の穴を通るので、奥の半分・矢・手前の半分の順に描く
            Action<bool> row = front =>
            {
                for (int i = 0; i < 12; i++)
                {
                    GraphicsState st = g.Save();
                    float x = x0 + step * i;
                    if (front) g.SetClip(new RectangleF(x, 0, step, gy + 10));
                    g.TranslateTransform(x, gy);
                    g.ScaleTransform(axe, axe);
                    AxeRowFig.Paint(g, still, 0);
                    g.Restore(st);
                }
            };
            row(false);
            if (lt >= 0.35f * D && lt < 0.5f * D) { DrawArrow(g, new PointF(tip, bow.Y), 1, 0, S, 1); row(true); }
            DrawLightning(g, lane, new PointF(W * 0.62f, gy - 100 * S), lt - 0.46f * D, 0.9f * D * 0.5f, S);
            DrawRising(g, "12本の斧を射通した！", Color.Gold, new PointF(W * 0.55f, gy - 116 * S), lt - 0.5f * D, fs + 2, 1700);
        }

        // 帆の縁（高さ 0→20→38→56 の3次曲線）の、上から 14 の高さでの横の位置
        static float SailEdge(float x0, float x1, float x2, float x3)
        {
            float lo = 0, hi = 1;
            for (int i = 0; i < 12; i++)
            {
                float m = (lo + hi) / 2, n = 1 - m;
                if (3 * n * n * m * 20 + 3 * n * m * m * 38 + m * m * m * 56 < 14) lo = m; else hi = m;
            }
            float u = lo, v = 1 - lo;
            return v * v * v * x0 + 3 * v * v * u * x1 + 3 * v * u * u * x2 + u * u * u * x3;
        }

        // 筏: 丸太の切り口を横に並べ、帆柱と帆を立てる。logs が -1 なら x0〜x1 を丸太で埋める
        static void DrawRaft(Graphics g, float x0, float x1, float cy, float S, int logs, bool sail, float time)
        {
            float r = 9 * S, mid = (x0 + x1) / 2;
            Color wood = Vz ? VInk : Color.FromArgb(140, 95, 55), line = Vz ? VClay : Color.FromArgb(80, 50, 28);
            if (sail)
            {
                // 帆は人物の後ろ。風でゆるくふくらむ
                float top = cy - 128 * S, sway = (float)Math.Sin(time * 1.7f) * 3 * S;
                using (Pen p = new Pen(wood, 3.4f * S + 0.6f)) g.DrawLine(p, mid, cy, mid, top - 6 * S);
                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddLine(mid - 38 * S, top, mid + 38 * S, top);
                    path.AddBezier(mid + 38 * S, top, mid + 48 * S + sway, top + 20 * S, mid + 46 * S + sway, top + 38 * S, mid + 34 * S, top + 56 * S);
                    path.AddBezier(mid + 34 * S, top + 56 * S, mid + 12 * S, top + 48 * S, mid - 12 * S, top + 48 * S, mid - 34 * S, top + 56 * S);
                    path.AddBezier(mid - 34 * S, top + 56 * S, mid - 28 * S + sway, top + 38 * S, mid - 30 * S + sway, top + 20 * S, mid - 38 * S, top);
                    path.CloseFigure();
                    using (Brush b = new SolidBrush(Vz ? VWhite : Color.FromArgb(235, 230, 215))) g.FillPath(b, path);
                    using (Pen p = new Pen(wood, 1.6f)) g.DrawPath(p, path);
                }
                // 赤い横縞。帆の縁はふくらみに合わせて動くので、その高さの縁の位置から位置まで引く（はみ出さないように）
                float xl = SailEdge(-38 * S, -30 * S + sway, -28 * S + sway, -34 * S), xr = SailEdge(38 * S, 48 * S + sway, 46 * S + sway, 34 * S);
                using (Pen p = new Pen(Vz ? VRed : Color.FromArgb(170, 60, 50), 2.4f * S + 0.4f)) g.DrawLine(p, mid + xl + 1.5f * S, top + 14 * S, mid + xr - 1.5f * S, top + 14 * S);
                using (Pen p = new Pen(wood, 3f * S + 0.6f)) g.DrawLine(p, mid - 42 * S, top, mid + 42 * S, top);
            }
            int n = logs >= 0 ? logs : Math.Max(4, (int)Math.Round((x1 - x0) / (r * 2)));
            float step = n > 0 ? (x1 - x0) / n : 0;
            for (int i = 0; i < n; i++)
            {
                float cx = x0 + step * (i + 0.5f);
                using (Brush b = new SolidBrush(wood)) g.FillEllipse(b, cx - r, cy - r, r * 2, r * 2);
                using (Pen p = new Pen(line, 1.1f))
                {
                    g.DrawEllipse(p, cx - r, cy - r, r * 2, r * 2);
                    g.DrawEllipse(p, cx - r * 0.55f, cy - r * 0.55f, r * 1.1f, r * 1.1f);
                }
            }
            // 丸太をしばる縄
            if (n >= CalypsoQuest.TimberNeeded)
                using (Pen p = new Pen(Vz ? VWhite : Color.FromArgb(215, 195, 140), 1.8f * S + 0.4f)) g.DrawLine(p, x0 + 2 * S, cy - r * 0.8f, x1 - 2 * S, cy - r * 0.8f);
        }

        // 飛ぶ金貨（壺絵では黄土色に黒の縁）
        static void DrawCoin(Graphics g, PointF p, float S)
        {
            if (Vz)
                using (Pen pn = new Pen(VInk, 1.2f)) g.DrawEllipse(pn, p.X - 3 * S, p.Y - 1.5f * S, 6 * S, 3 * S);
            using (Brush b = new SolidBrush(Vz ? VOchre : Color.Gold)) g.FillEllipse(b, p.X - 3 * S, p.Y - 1.5f * S, 6 * S, 3 * S);
        }

        // 壺絵のときは、光の色を4色（白・赤・黒・黄土）のどれかに寄せる
        static Color VaseTone(Color c)
        {
            if (!Vz) return c;
            float br = c.GetBrightness(), sat = c.GetSaturation(), hue = c.GetHue();
            if (br < 0.45f && sat < 0.3f) return VInk;
            if (sat > 0.35f && (hue < 25 || hue > 320)) return VRed;
            if (sat > 0.35f && hue >= 25 && hue < 65) return VOchre;
            return VWhite;
        }

        void DrawUse(Graphics g, Lane lane, Sched s, float lt, float time, PointF head, float fs)
        {
            float D = s.dur, S = BaseScale * lane.scale;
            CombatEvent ev = s.ev;
            Actor who = s.atk;
            bool potion = ev.item is Potion;
            float hold = Hold(lt, 0.05f * D, 0.3f * D, 0.55f * D, 0.75f * D);

            // 手に持った瓶・巻物
            if (hold > 0.02f && s.itemFig != null)
            {
                if (potion)
                {
                    PointF low = HandOf(who, lane, 20, 55), mouth = HandOf(who, lane, 10, 82);
                    PointF p = LerpP(low, mouth, hold);
                    DrawFigureAt(g, s.itemFig, new PointF(p.X, p.Y + 10 * S), S * 0.9f, who.dir, -who.dir * 70 * hold, 1, time);
                }
                else
                {
                    PointF p = HandOf(who, lane, 24, 58);
                    DrawFigureAt(g, s.itemFig, new PointF(p.X, p.Y + 6 * S), S * 1.3f * hold, who.dir, 0, hold, time);
                }
            }

            float after = lt - 0.55f * D;
            if (after < 0) return;
            PointF body = CenterOf(who, lane, 0);
            float glowAl = Hold(after, 0, 150, 500, 900);
            string text; Color tc;
            if (!ev.success)
            {
                // 効かなかった: 紙（瓶）が煙になって消える
                PointF hand = HandOf(who, lane, 24, 58);
                for (int i = 0; i < 5; i++)
                {
                    float k = Clamp01(after / 500f);
                    float r = (4 + k * 10) * S;
                    PointF c = new PointF(hand.X + (float)Math.Cos(i * 1.3) * r, hand.Y - k * 14 * S + (float)Math.Sin(i * 1.3) * r * 0.5f);
                    using (Brush b = new SolidBrush(Va(150 * (1 - k), Vz ? VWhite : Color.FromArgb(190, 190, 195)))) g.FillEllipse(b, c.X - r * 0.5f, c.Y - r * 0.5f, r, r);
                }
                DrawRising(g, "損した気がする", Color.Silver, head, after, fs - 1);
                return;
            }
            switch (ev.effect)
            {
                case UseEffect.Healing:
                    DrawAura(g, body, 34 * S, Color.FromArgb(90, 255, 120), glowAl);
                    DrawSparkles(g, body, 30 * S, Color.FromArgb(160, 255, 160), after, "+");
                    text = "HP 全回復"; tc = Color.LightGreen; break;
                case UseEffect.Poison:
                    for (int i = 0; i < 6; i++)
                    {
                        float k = ((after / 700f) + i / 6f) % 1f;
                        float r = (2 + 3 * k) * S;
                        PointF c = new PointF(head.X + (float)Math.Sin(i * 2.1) * 12 * S, head.Y - k * 26 * S);
                        using (Pen p = new Pen(Va(220 * (1 - k) * glowAl, Vz ? VWhite : Color.FromArgb(190, 110, 240)), 1.5f)) g.DrawEllipse(p, c.X - r, c.Y - r, r * 2, r * 2);
                    }
                    text = "-1"; tc = Color.FromArgb(210, 140, 255); break;
                case UseEffect.GainStrength:
                    DrawAura(g, body, 36 * S * (1 + 0.1f * (float)Math.Sin(after * 0.03f)), Color.FromArgb(255, 80, 50), glowAl);
                    text = "力がみなぎる！"; tc = Color.OrangeRed; break;
                case UseEffect.LoseStrength:
                    DrawAura(g, body, 32 * S, Color.FromArgb(90, 90, 110), glowAl);
                    text = "力が抜けた…"; tc = Color.Silver; break;
                case UseEffect.Lotus:
                    DrawAura(g, body, 34 * S, Color.FromArgb(255, 170, 210), glowAl);
                    DrawSparkles(g, body, 30 * S, Color.FromArgb(255, 200, 230), after, "+");
                    text = "甘い…ここはどこ？"; tc = Color.Pink; break;
                case UseEffect.Ambrosia:
                    DrawAura(g, body, 38 * S * (1 + 0.1f * (float)Math.Sin(after * 0.02f)), Color.FromArgb(255, 225, 120), glowAl);
                    DrawSparkles(g, body, 32 * S, Color.FromArgb(255, 245, 190), after, "+");
                    text = Lang.F("最大 HP +{0}", Ambrosia.HitUp); tc = Color.Gold; break;
                case UseEffect.Amnesia:
                    using (Font f = new Font("Meiryo UI", 8 + 4 * lane.scale, FontStyle.Bold))
                        for (int i = 0; i < 3; i++)
                        {
                            double th = after * 0.006 + i * 2.1;
                            PointF p = new PointF(head.X + (float)Math.Cos(th) * 16 * S, head.Y - 4 * S + (float)Math.Sin(th) * 5 * S);
                            using (Brush b = new SolidBrush(Va(255 * glowAl, Vz ? VWhite : Color.FromArgb(220, 190, 255)))) g.DrawString("？", f, b, p.X - 6, p.Y - 8);
                        }
                    text = "あれ？"; tc = Color.Plum; break;
                case UseEffect.Identify:
                    DrawSparkles(g, HandOf(who, lane, 24, 58), 18 * S, Color.FromArgb(255, 245, 170), after, null);
                    text = "何かがわかった"; tc = Color.Khaki; break;
                case UseEffect.EnchantWeapon:
                    DrawAura(g, HandOf(who, lane, 26, 52), 18 * S, Color.FromArgb(140, 200, 255), glowAl);
                    text = "武器が青白く輝いた"; tc = Color.LightSkyBlue; break;
                case UseEffect.EnchantArmor:
                    DrawAura(g, body, 26 * S, Color.FromArgb(140, 200, 255), glowAl);
                    text = "鎧が青白く輝いた"; tc = Color.LightSkyBlue; break;
                case UseEffect.ProtectWeapon:
                    DrawAura(g, HandOf(who, lane, 26, 52), 18 * S, Color.FromArgb(255, 210, 90), glowAl);
                    text = "武器が金色に輝いた"; tc = Color.Gold; break;
                case UseEffect.ProtectArmor:
                    DrawAura(g, body, 26 * S, Color.FromArgb(255, 210, 90), glowAl);
                    text = "鎧が金色に輝いた"; tc = Color.Gold; break;
                case UseEffect.Lyre:
                    Figure.DrawNotes(g, new Anim { time = time }, HandOf(who, lane, 24, 58).X, HandOf(who, lane, 24, 70).Y, 30 * S, glowAl);
                    text = "竪琴の音が響きわたる"; tc = Color.Khaki; break;
                case UseEffect.Sleep:
                    using (Font f = new Font("Meiryo UI", 7 + 4 * lane.scale, FontStyle.Bold))
                        for (int i = 0; i < 3; i++)
                        {
                            float k = ((after / 900f) + i / 3f) % 1f;
                            PointF p = new PointF(head.X + (6 + k * 18) * S, head.Y + 14 * S - k * 26 * S);
                            using (Brush b = new SolidBrush(Va(230 * (1 - k), Vz ? VWhite : Color.FromArgb(220, 230, 255)))) g.DrawString("Z", f, b, p);
                        }
                    text = "眠ってしまった"; tc = Color.LightSteelBlue; break;
                default:
                    text = null; tc = Color.White; break;
            }
            if (text != null) DrawRising(g, text, tc, head, after, fs - 1);
        }

        void DrawDig(Graphics g, Lane lane, Sched s, float lt, float fs)
        {
            float D = s.dur, S = BaseScale * lane.scale, it = lt - 0.5f * (s.ev.dig == DigStage.Knock ? BlowMs : D);
            if (it < 0) return;
            Actor wall = s.def;
            float face = wall.x + wall.dir * wall.fig.HalfWidth * S;     // 叩かれる面
            PointF hit = new PointF(face, lane.groundY - 45 * S);
            PointF top = HeadOf(wall, lane, 0);
            switch (s.ev.dig)
            {
                case DigStage.Knock:
                    // 当たるたびに、岩の破片が掘る者の側へ飛び、「がん」が左から順に出る
                    for (int n = 0; n < 3; n++)
                    {
                        float bt = it - n * BlowMs;
                        if (bt < 0) break;
                        DrawRising(g, "がん", Color.FromArgb(230, 210, 170), new PointF(top.X + (n - 1) * fs * 2.7f, top.Y - 6), bt, fs - 1, 700);
                        for (int i = n; i < 6 && bt < 450; i++)
                        {
                            float k = bt / 450f;
                            float vx = -(20 + i * 7) * S, vy = -(25 + (i % 3) * 12) * S;
                            PointF p = new PointF(hit.X + vx * k, hit.Y + vy * k + 60 * S * k * k);
                            using (Brush b = new SolidBrush(Va(230 * (1 - k), Vz ? VInk : Color.FromArgb(130, 120, 110)))) g.FillRectangle(b, p.X - 1.5f * S, p.Y - 1.5f * S, 3 * S, 3 * S);
                        }
                    }
                    break;
                case DigStage.Break:
                    for (int i = 0; i < 7; i++)
                    {
                        float k = Clamp01(it / 700f);
                        float r = (8 + k * 22) * S;
                        PointF c = new PointF(wall.x + (float)Math.Cos(i * 0.9) * r, lane.groundY - 12 * S - (float)Math.Abs(Math.Sin(i * 0.9)) * r * 0.6f);
                        using (Brush b = new SolidBrush(Va(130 * (1 - k), Vz ? VWhite : Color.FromArgb(170, 160, 150)))) g.FillEllipse(b, c.X - r * 0.5f, c.Y - r * 0.5f, r, r);
                    }
                    DrawRising(g, "壁が崩れた！", Color.FromArgb(230, 210, 170), new PointF(top.X, top.Y + 20), it, fs);
                    break;
                case DigStage.Gold:
                    for (int i = 0; i < 7; i++)
                    {
                        float k = Clamp01(it / 500f);
                        float vx = ((i % 4) - 1.5f) * 16 * S, vy = -(30 + (i % 3) * 10) * S;
                        PointF p = new PointF(wall.x + vx * k, lane.groundY - 10 * S + vy * k + 70 * S * k * k);
                        if (p.Y > lane.groundY - 2) p.Y = lane.groundY - 2;
                        DrawCoin(g, p, S);
                    }
                    DrawRising(g, "金貨が出た！", Color.Gold, new PointF(top.X, top.Y + 40), it, fs);
                    break;
            }
        }

        void DrawEmbed(Graphics g, Lane lane, Sched s, float lt, float time, PointF head, float fs)
        {
            float D = s.dur, S = BaseScale * lane.scale;
            Actor altar = s.def;
            PointF hand = HandOf(s.atk, lane, 24, 58);
            PointF sock = new PointF(altar.x, lane.groundY - 18 * S * 1.0f);
            Color gc = (s.ev.item is Gem gem) ? gem.DisplayColor : Color.White;
            if (lt < 0.5f * D)
            {
                // 宝石が浮かんで台座のくぼみへ
                float u = Clamp01((lt - 0.12f * D) / (0.38f * D));
                PointF p = LerpP(hand, sock, Ease(u));
                p.Y -= (float)Math.Sin(u * Math.PI) * 26 * S;
                DrawFigureAt(g, s.itemFig, new PointF(p.X, p.Y + 8 * S), S * 0.9f, 1, 0, 1, time);
            }
            else if (s.ev.success)
            {
                // 宝石の色の光の柱
                float al = Hold(lt - 0.5f * D, 0, 150, 600, 1100);
                RectangleF col = new RectangleF(sock.X - 9 * S, lane.groundY - 150 * S, 18 * S, 150 * S - 18 * S);
                if (al > 0 && col.Height > 1)
                    using (LinearGradientBrush b = new LinearGradientBrush(col, Color.FromArgb(0, gc), Color.FromArgb((int)(170 * al), gc), 90f))
                        g.FillRectangle(b, col);
                DrawRising(g, "嵌め込んだ！", ItemDesigns.Lighten(gc, 0.3f), new PointF(sock.X, sock.Y - 50 * S), lt - 0.5f * D, fs);
            }
            else
            {
                // 季節が合わない: 跳ね返されて手元へ戻る
                float u = Clamp01((lt - 0.5f * D) / (0.3f * D));
                if (u < 1)
                {
                    PointF p = LerpP(sock, hand, Ease(u));
                    p.Y -= (float)Math.Sin(u * Math.PI) * 20 * S;
                    DrawFigureAt(g, s.itemFig, new PointF(p.X, p.Y + 8 * S), S * 0.9f, 1, 0, 1, time);
                }
                DrawRising(g, "何も起きなかった", Color.Silver, new PointF(sock.X, sock.Y - 50 * S), lt - 0.5f * D, fs - 1);
            }
        }

        // 下から上へ浮かんで消える文字。it は表示を始めてからの経過（負なら出さない）
        void DrawRising(Graphics g, string text, Color c, PointF p, float it, float size, float life = 1100)
        {
            if (text == null || it < 0 || it > life) return;
            float al = it < life - 350 ? 1 : 1 - (it - (life - 350)) / 350f;
            DrawOutlined(g, text, size, Color.FromArgb((int)(255 * al), c), new PointF(p.X, p.Y - 16 - it * 0.02f), true);
        }

        static void DrawAura(Graphics g, PointF c, float r, Color col, float al)
        {
            if (al <= 0.01f) return;
            col = VaseTone(col);
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(c.X - r, c.Y - r * 1.3f, r * 2, r * 2.6f);
                using (PathGradientBrush b = new PathGradientBrush(path))
                {
                    b.CenterColor = Color.FromArgb((int)(150 * al), col);
                    b.SurroundColors = new[] { Color.FromArgb(0, col) };
                    g.FillPath(b, path);
                }
            }
        }

        static void DrawSparkles(Graphics g, PointF c, float r, Color col, float after, string mark)
        {
            col = VaseTone(col);
            for (int i = 0; i < 6; i++)
            {
                float k = ((after / 800f) + i / 6f) % 1f;
                PointF p = new PointF(c.X + (float)Math.Sin(i * 2.4) * r, c.Y + r * 0.6f - k * r * 1.8f);
                int al = (int)(230 * (1 - k));
                if (mark != null)
                {
                    using (Font f = new Font("Meiryo UI", 8, FontStyle.Bold))
                    using (Brush b = new SolidBrush(Color.FromArgb(al, col))) g.DrawString(mark, f, b, p.X - 4, p.Y - 6);
                }
                else
                {
                    using (Pen pen = new Pen(Color.FromArgb(al, col), 1.2f))
                    {
                        g.DrawLine(pen, p.X - 3, p.Y, p.X + 3, p.Y);
                        g.DrawLine(pen, p.X, p.Y - 3, p.X, p.Y + 3);
                    }
                }
            }
        }

        // 吹き出し（Satyr の台詞など）。anchor は話す人の頭上
        void DrawBubble(Graphics g, string text, PointF anchor, float al, float scale)
        {
            text = Lang.T(text);
            if (string.IsNullOrEmpty(text) || al <= 0.01f) return;
            using (Font f = new Font("Meiryo UI", scale >= 0.9f ? 8.5f : 7f, FontStyle.Bold))
            {
                float maxW = 150;
                SizeF sz = g.MeasureString(text, f, (int)maxW);
                // 長い文（英語など）で上へはみ出すときは、幅を広げて行を減らす
                while (anchor.Y - sz.Height - 22 < 18 && maxW < pic.Width - 30) sz = g.MeasureString(text, f, (int)(maxW += 30));
                float x = Math.Max(4, Math.Min(pic.Width - sz.Width - 12, anchor.X - sz.Width / 2 - 5));
                RectangleF box = new RectangleF(x, anchor.Y - sz.Height - 22, sz.Width + 10, sz.Height + 8);
                using (GraphicsPath path = new GraphicsPath())
                {
                    float r = 6;
                    path.AddArc(box.X, box.Y, r * 2, r * 2, 180, 90);
                    path.AddArc(box.Right - r * 2, box.Y, r * 2, r * 2, 270, 90);
                    path.AddArc(box.Right - r * 2, box.Bottom - r * 2, r * 2, r * 2, 0, 90);
                    path.AddArc(box.X, box.Bottom - r * 2, r * 2, r * 2, 90, 90);
                    path.CloseFigure();
                    using (Brush b = new SolidBrush(Vz ? Va(245 * al, VWhite) : Color.FromArgb((int)(235 * al), 255, 252, 240))) g.FillPath(b, path);
                    using (Pen p = new Pen(Vz ? Va(255 * al, VInk) : Color.FromArgb((int)(255 * al), 90, 80, 60), Vz ? 1.8f : 1.2f)) g.DrawPath(p, path);
                }
                PointF[] tail = { new PointF(anchor.X - 5, box.Bottom - 1), new PointF(anchor.X + 5, box.Bottom - 1), new PointF(anchor.X, box.Bottom + 9) };
                if (Vz)
                    using (Pen p = new Pen(Va(255 * al, VInk), 1.8f)) g.DrawLines(p, new[] { tail[0], tail[2], tail[1] });
                using (Brush b = new SolidBrush(Vz ? Va(245 * al, VWhite) : Color.FromArgb((int)(235 * al), 255, 252, 240))) g.FillPolygon(b, tail);
                using (Brush b = new SolidBrush(Color.FromArgb((int)(255 * al), 50, 40, 30)))
                    g.DrawString(text, f, b, new RectangleF(box.X + 5, box.Y + 4, sz.Width + 2, sz.Height + 2));
            }
        }

        void DrawGlow(Graphics g, Lane lane, Sched s, float t, Color col, float radius, float rampMs)
        {
            float lt = t - s.start;
            if (lt < 0) return;
            col = VaseTone(col);
            float k = Clamp01(lt / rampMs);
            float S = BaseScale * lane.scale;
            PointF c = CenterOf(s.atk, lane, 0);
            float r = radius * S * (0.9f + 0.1f * (float)Math.Sin(lt * 0.004f));
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(c.X - r, c.Y - r, r * 2, r * 2);
                using (PathGradientBrush b = new PathGradientBrush(path))
                {
                    b.CenterColor = Color.FromArgb((int)(150 * k), col);
                    b.SurroundColors = new[] { Color.FromArgb(0, col) };
                    g.FillPath(b, path);
                }
            }
        }

        const float FrontLabelSize = 9f;   // 手前の地面の物の名前（左上の階名タイトルと同じ大きさ）

        // 手前の地面の物の名前を、隣と重ならないよう上下2段に振り分け、必要なら右へずらす（パネルからははみ出さない）
        void LayoutFrontLabels(Graphics g, Lane lane)
        {
            List<Actor> items = lane.actors.Where(a => a.frontRow && a.label != null).OrderBy(a => a.x).ToList();
            if (items.Count == 0) return;
            const float gap = 6f;
            float W = pic.Width;
            float[] rowRight = { float.MinValue, float.MinValue };
            using (Font f = new Font("Meiryo UI", FrontLabelSize, FontStyle.Bold))
                foreach (Actor a in items)
                {
                    float half = g.MeasureString(a.label, f).Width / 2 + 2;
                    int bestRow = 0;
                    float bestX = a.x, bestCost = float.MaxValue;
                    for (int row = 0; row < 2; row++)
                    {
                        float cx = Math.Max(half, Math.Max(a.x, rowRight[row] + gap + half));
                        float over = Math.Max(0, cx + half - W);                   // 右端からはみ出す量
                        float cost = Math.Abs(cx - a.x) + over * 10 + row * 0.5f;   // ずれが少ない段を選ぶ（同じなら上の段）
                        if (cost < bestCost) { bestCost = cost; bestRow = row; bestX = Math.Min(cx, W - half); }
                    }
                    rowRight[bestRow] = bestX + half;
                    a.labelRow = bestRow;
                    a.labelX = bestX;
                }
        }

        // 足元の名前（と HP バー）が隣の者の名前と重ならないよう、左右に押し広げる。
        // 毎フレーム、今の位置（攻撃で踏み込んだ分も含む）で並べ直すので、近づいたときだけ離れる
        void LayoutNameLabels(Graphics g, Lane lane, Dictionary<Actor, float> offs, Dictionary<Actor, Motion> motions)
        {
            List<Actor> items = lane.actors.Where(a => a.label != null && !a.frontRow && !a.labelTop && !motions[a].hidden)
                                           .OrderBy(a => a.x + offs[a]).ToList();
            foreach (Actor a in lane.actors) a.nameShift = 0;
            if (items.Count < 2) return;
            const float gap = 4f;
            float W = pic.Width;
            int n = items.Count;
            float[] cx = new float[n], half = new float[n];
            for (int i = 0; i < n; i++)
            {
                Actor a = items[i];
                float fs = a.hpBar ? (lane.scale >= 0.9f ? 8.5f : 7f) : (lane.scale >= 0.9f ? 8f : 7f);
                using (Font f = new Font("Meiryo UI", fs, FontStyle.Bold))
                    half[i] = g.MeasureString(a.label, f).Width / 2 - 2;     // MeasureString は左右に余白を含む
                if (a.hpBar) half[i] = Math.Max(half[i], 19 * Math.Max(0.6f, lane.scale) + 1);
                cx[i] = a.x + offs[a];
            }
            // 重なっている隣どうしを、重なった分の半分ずつ左右へ押す（片方だけが大きくずれないように）。
            // 画面の端からははみ出させない。何度か繰り返すと、3人以上が近いときも落ち着く
            for (int iter = 0; iter < 24; iter++)
            {
                bool moved = false;
                for (int i = 0; i < n - 1; i++)
                {
                    float over = cx[i] + half[i] + gap + half[i + 1] - cx[i + 1];
                    if (over <= 0.01f) continue;
                    cx[i] -= over / 2; cx[i + 1] += over / 2;
                    moved = true;
                }
                for (int i = 0; i < n; i++) cx[i] = Math.Max(half[i], Math.Min(W - half[i], cx[i]));
                if (!moved) break;
            }
            for (int i = 0; i < n; i++) items[i].nameShift = cx[i] - (items[i].x + offs[items[i]]);
        }

        void DrawLabel(Graphics g, Lane lane, Actor a, float t, float off, Anim anim)
        {
            if (a.label == null) return;
            float x = a.x + off + (a.frontRow || a.labelTop ? 0 : a.nameShift);
            if (!a.hpBar)
            {
                // 物・穴・階段: 名前だけ（手前の列は小さく、上下にずらす）
                float S = BaseScale * lane.scale;
                if (a.labelTop)
                    DrawOutlined(g, a.label, 7.5f, Color.FromArgb(220, 230, 225, 210), new PointF(x, lane.groundY + a.fig.Top * S - 16), true);
                else if (a.frontRow)
                    DrawOutlined(g, a.label, FrontLabelSize, Color.FromArgb(230, 240, 235, 215), new PointF(a.labelX, GroundOf(lane, a) + 2 + a.labelRow * 13), true);
                else if (VaseArt.Enabled)
                    DrawInscribed(g, a.label, lane.scale >= 0.9f ? 8f : 7f, new PointF(x, lane.groundY + 4 * lane.scale + 4));
                else
                    DrawOutlined(g, a.label, lane.scale >= 0.9f ? 8f : 7f, Color.FromArgb(225, 230, 225, 210), new PointF(x, lane.groundY + 4 * lane.scale + 1), true);
                return;
            }

            // 着弾前のダメージは HP に反映しない
            int hp = a.e.hit;
            foreach (Sched s in lane.evs)
                if (s.def == a && CombatLog.IsCombat(s.ev.kind) && t - s.start < 0.5f * s.dur) hp += s.ev.damage;
            hp = Math.Max(0, Math.Min(hp, a.e.hitmax));

            float y = lane.groundY + 4 * lane.scale + 1 + (VaseArt.Enabled ? 3 : 0);
            if (IsSeaScene(SceneFloor)) y += 9 * lane.scale;   // 筏の丸太の下に書く
            float fs = lane.scale >= 0.9f ? 8.5f : 7f;
            if (VaseArt.Enabled) DrawInscribed(g, a.label, fs, new PointF(x, y));
            else DrawOutlined(g, a.label, fs, Color.FromArgb(235, 235, 235), new PointF(x, y), true);
            float bw = 38 * Math.Max(0.6f, lane.scale), bh = 3.5f, by = y + fs * 1.6f + 1;
            float ratio = a.e.hitmax > 0 ? (float)hp / a.e.hitmax : 0;
            Color hc = ratio > 0.5f ? Color.LimeGreen : (ratio > 0.25f ? Color.Gold : Color.Red);
            if (VaseArt.Enabled) hc = ratio > 0.5f ? Color.FromArgb(95, 120, 40) : (ratio > 0.25f ? Color.FromArgb(215, 170, 50) : Color.FromArgb(150, 30, 20));
            using (Brush b = new SolidBrush(VaseArt.Enabled ? VaseArt.InkG : Color.FromArgb(160, 0, 0, 0))) g.FillRectangle(b, x - bw / 2 - 1, by - 1, bw + 2, bh + 2);
            using (Brush b = new SolidBrush(hc)) g.FillRectangle(b, x - bw / 2, by, bw * ratio, bh);
        }

        void DrawTexts(Graphics g, Lane lane, float t)
        {
            float fs = 10f + 4f * lane.scale;
            for (int si = 0; si < lane.evs.Count; si++)
            {
                Sched s = lane.evs[si];
                if (!CombatLog.IsCombat(s.ev.kind)) continue;
                float lt = t - s.start, it = lt - 0.5f * s.dur;
                // 同じ相手への直前のテキストと重ならないよう段をずらす
                int stack = 0;
                for (int pj = 0; pj < si; pj++)
                    if (lane.evs[pj].def == s.def && s.start - lane.evs[pj].start < 700) stack++;

                string text; Color c;
                TextFor(s.ev, out text, out c);
                Actor at = s.ev.kind == CombatKind.Meet ? s.atk : s.def;
                if (it >= 0 && it < 900 && text != null)
                {
                    float al = it < 600 ? 1 : 1 - (it - 600) / 300f;
                    PointF h = HeadOf(at, lane, 0);
                    DrawOutlined(g, text, s.ev.kind == CombatKind.Crit ? fs + 2 : fs,
                                 Color.FromArgb((int)(255 * al), c), new PointF(h.X, h.Y - 14 - it * 0.03f - stack * 15), true);
                }
                float kt = lt - s.dur - FallMs;
                if (s.ev.killed && kt >= 0 && kt < 900)
                {
                    float al = kt < 600 ? 1 : 1 - (kt - 600) / 300f;
                    PointF h = CenterOf(s.def, lane, 0);
                    string msg = s.def.e.isPartyMember ? "倒れた…" : "撃破！";
                    DrawOutlined(g, msg, fs, Color.FromArgb((int)(255 * al), 255, 90, 70), new PointF(h.X, h.Y - kt * 0.02f), true);
                }
            }
        }

        static void TextFor(CombatEvent ev, out string text, out Color c)
        {
            switch (ev.kind)
            {
                case CombatKind.Hit: text = "-" + ev.damage; c = Color.White; break;
                case CombatKind.Crit: text = "CRITICAL -" + ev.damage; c = Color.Gold; break;
                case CombatKind.Miss: text = "はじかれた"; c = Color.Silver; break;
                case CombatKind.Barrier: text = "結界！"; c = Color.LightSkyBlue; break;
                case CombatKind.Pass: text = "すり抜けた"; c = Color.Lavender; break;
                case CombatKind.Magic: text = ev.damage > 0 ? "-" + ev.damage : "効かない"; c = Color.Cyan; break;
                case CombatKind.Breath:
                    if (ev.damage > 0) { text = "-" + ev.damage; c = Color.Orange; }
                    else { text = "かわした"; c = Color.Silver; }
                    break;
                case CombatKind.Freeze: text = "凍結！"; c = Color.PaleTurquoise; break;
                case CombatKind.Web: text = "糸！"; c = Color.WhiteSmoke; break;
                case CombatKind.Arrow: text = ev.damage > 0 ? "-" + ev.damage : "はね返された"; c = ev.damage > 0 ? Color.White : Color.Silver; break;
                case CombatKind.Stool: text = Lang.T("足台！") + " -" + ev.damage; c = Color.FromArgb(255, 150, 110); break;
                case CombatKind.Rock: text = ev.damage > 0 ? "-" + ev.damage : "それた"; c = ev.damage > 0 ? Color.FromArgb(255, 90, 70) : Color.Silver; break;
                case CombatKind.AcidSpit: text = ev.damage > 0 ? "錆びた！" : "酸"; c = Color.YellowGreen; break;
                case CombatKind.Charm: text = "魅了！"; c = Color.HotPink; break;
                case CombatKind.Polymorph: text = "豚化！"; c = Color.Pink; break;
                case CombatKind.Frostbite: text = Lang.T("凍傷") + " -" + ev.damage; c = Color.LightSkyBlue; break;
                case CombatKind.Petrify:
                    text = ev.damage >= 3 ? "石になった！" : Lang.T("石化") + " " + ev.damage + "/2";
                    c = ev.damage >= 3 ? Color.Silver : Color.FromArgb(200, 230, 170);
                    break;
                case CombatKind.Meet: text = "予言者テイレシアス"; c = Color.Gold; break;
                default: text = null; c = Color.White; break;
            }
        }

        // 壺絵の名前: 壺に書き入れた文字のように黒で書く（読みやすいよう地の色で薄く縁取る）
        static void DrawInscribed(Graphics g, string s, float size, PointF p)
        {
            s = Lang.T(s);
            using (Font f = new Font("Meiryo UI", size, FontStyle.Bold))
            {
                SizeF sz = g.MeasureString(s, f);
                float x = p.X - sz.Width / 2, y = p.Y;
                using (Brush sh = new SolidBrush(Color.FromArgb(150, 0xE0, 0x8A, 0x55)))
                {
                    g.DrawString(s, f, sh, x - 1, y); g.DrawString(s, f, sh, x + 1, y);
                    g.DrawString(s, f, sh, x, y - 1); g.DrawString(s, f, sh, x, y + 1);
                }
                using (Brush b = new SolidBrush(VaseArt.InkG)) g.DrawString(s, f, b, x, y);
            }
        }

        // center のときは p.X を中心に書く。画面の端にかかるときは、中に収まるようにずらす（画面より長い文は小さくする）
        void DrawOutlined(Graphics g, string s, float size, Color c, PointF p, bool center)
        {
            s = Lang.T(s);
            if (center)
                using (Font f = new Font("Meiryo UI", size, FontStyle.Bold))
                {
                    float w = g.MeasureString(s, f).Width;
                    if (w > pic.Width) size *= pic.Width / w;
                }
            using (Font f = new Font("Meiryo UI", size, FontStyle.Bold))
            {
                SizeF sz = g.MeasureString(s, f);
                float x = center ? Math.Max(0, Math.Min(pic.Width - sz.Width, p.X - sz.Width / 2)) : p.X, y = p.Y;
                using (Brush sh = new SolidBrush(Color.FromArgb(c.A * 3 / 4, 0, 0, 0)))
                {
                    g.DrawString(s, f, sh, x - 1, y); g.DrawString(s, f, sh, x + 1, y);
                    g.DrawString(s, f, sh, x, y - 1); g.DrawString(s, f, sh, x, y + 1);
                }
                using (Brush b = new SolidBrush(c)) g.DrawString(s, f, b, x, y);
            }
        }

        PointF ComputeShake(float t)
        {
            float y = 0;
            foreach (Lane lane in lanes)
                foreach (Sched s in lane.evs)
                {
                    if (!CombatLog.IsCombat(s.ev.kind)) continue;
                    float lt = t - s.start, it = lt - 0.5f * s.dur;
                    bool heavy = s.atk.e is Cyclops || (s.atk.e is Dragon && s.ev.kind == CombatKind.Breath);
                    if (heavy && s.ev.damage > 0 && it >= 0 && it < 0.4f * s.dur)
                        y += (float)Math.Sin(it * 0.9f) * 5f * (1 - it / (0.4f * s.dur)) * lane.scale;
                    // 巨体が倒れた地響き
                    float kt = lt - s.dur - FallMs;
                    if (s.ev.killed && (s.def.e is Cyclops || s.def.e is Dragon) && kt >= 0 && kt < 200)
                        y += (float)Math.Sin(kt * 0.9f) * 4f * (1 - kt / 200f);
                }
            return new PointF(0, y);
        }

        //
        // 背景（フロアと場面の段数ごとにキャッシュ）
        //
        void EnsureBackground(int floor)
        {
            if (bg != null && bgFloor == floor && bgLaneCount == lanes.Count && bgVase == VaseArt.Enabled) return;
            bgFloor = floor;
            bgLaneCount = lanes.Count;
            bgVase = VaseArt.Enabled;
            if (bg != null) bg.Dispose();
            int W = Math.Max(1, pic.Width), H = Math.Max(1, pic.Height);
            if (VaseArt.Enabled)
            {
                int ln = Math.Max(1, lanes.Count);
                float[] gys = new float[ln];
                for (int i = 0; i < ln; i++) gys[i] = GroundY(ln, i);
                bg = VaseArt.Background(floor, W, H, gys, Scales[ln - 1]);
                return;
            }
            bg = new Bitmap(W, H);
            using (Graphics g = Graphics.FromImage(bg))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Color top, bottom, ground;
                if (floor == 5) { top = Color.FromArgb(62, 46, 32); bottom = Color.FromArgb(28, 20, 14); ground = Color.FromArgb(78, 60, 42); }
                else if (floor == 6) { top = Color.FromArgb(24, 44, 76); bottom = Color.FromArgb(10, 20, 38); ground = Color.FromArgb(46, 52, 62); }
                else if (floor == 8) { top = Color.FromArgb(96, 140, 150); bottom = Color.FromArgb(40, 66, 52); ground = Color.FromArgb(92, 104, 58); }
                else if (IsSeaScene(floor)) { top = floor == VoyageScene ? Color.FromArgb(22, 26, 58) : floor == StormScene ? Color.FromArgb(44, 48, 62) : Color.FromArgb(110, 160, 190); bottom = Color.FromArgb(14, 30, 52); ground = Color.FromArgb(24, 50, 80); }
                else if (floor == 9) { top = Color.FromArgb(120, 166, 200); bottom = Color.FromArgb(150, 128, 92); ground = Color.FromArgb(178, 152, 106); }
                else if (floor == PalaceScene) { top = Color.FromArgb(104, 70, 48); bottom = Color.FromArgb(58, 36, 30); ground = Color.FromArgb(126, 92, 62); }
                else if (floor == 10) { top = Color.FromArgb(214, 168, 120); bottom = Color.FromArgb(120, 116, 80); ground = Color.FromArgb(134, 122, 78); }
                else if (floor == HallScene) { top = Color.FromArgb(82, 50, 36); bottom = Color.FromArgb(46, 28, 24); ground = Color.FromArgb(104, 74, 52); }
                else if (floor == BedScene) { top = Color.FromArgb(66, 58, 74); bottom = Color.FromArgb(40, 32, 38); ground = Color.FromArgb(96, 72, 56); }
                else if (floor == 7) { top = Color.FromArgb(40, 18, 52); bottom = Color.FromArgb(10, 5, 16); ground = Color.FromArgb(44, 32, 50); }
                else { top = Color.FromArgb(62, 60, 70); bottom = Color.FromArgb(28, 27, 32); ground = Color.FromArgb(70, 62, 55); }

                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, W, H), top, bottom, 90f))
                    g.FillRectangle(b, 0, 0, W, H);

                Random rnd = new Random(floor * 7919);
                if (floor >= 1 && floor <= 4)
                {
                    using (Pen p = new Pen(Color.FromArgb(22, 255, 255, 255), 1))
                        for (int y = 20, row = 0; y < H; y += 22, row++)
                        {
                            g.DrawLine(p, 0, y, W, y);
                            for (int x = (row % 2) * 24; x < W; x += 48) g.DrawLine(p, x, y, x, y + 22);
                        }
                    foreach (int tx in new[] { 40, W - 40 }) DrawTorch(g, tx, 58);
                }
                else if (floor == 5)
                {
                    using (Brush b = new SolidBrush(Color.FromArgb(96, 74, 52)))
                        for (int i = 0; i < 14; i++)
                        {
                            float x = rnd.Next(W), w = 8 + rnd.Next(14), h = 20 + rnd.Next(50);
                            g.FillPolygon(b, new[] { new PointF(x - w / 2, 0), new PointF(x + w / 2, 0), new PointF(x, h) });
                        }
                }
                else if (floor == 6)
                {
                    float hz = H * 0.3f;
                    using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, hz, W, H - hz), Color.FromArgb(30, 70, 115), Color.FromArgb(12, 30, 55), 90f))
                        g.FillRectangle(b, 0, hz, W, H - hz);
                    // 波の線は動かすので、ここでは描かず DrawAnimatedBackground() で毎フレーム描く
                    using (Brush b = new SolidBrush(Color.FromArgb(20, 24, 32)))
                    {
                        g.FillPolygon(b, new[] { new PointF(0, 20), new PointF(40, 60), new PointF(28, H * 0.5f), new PointF(0, H * 0.6f) });
                        g.FillPolygon(b, new[] { new PointF(W, 10), new PointF(W - 50, 70), new PointF(W - 30, H * 0.5f), new PointF(W, H * 0.55f) });
                    }
                }
                else if (floor == 8)
                {
                    // 島の木立
                    for (int i = 0; i < 9; i++)
                    {
                        float x = i * W / 8f + rnd.Next(-10, 11), r = 26 + rnd.Next(16), y = 60 + rnd.Next(40);
                        using (Pen p = new Pen(Color.FromArgb(70, 56, 40), 6)) g.DrawLine(p, x, y, x, H);
                        using (Brush b = new SolidBrush(Color.FromArgb(120, 44, 92, 50))) g.FillEllipse(b, x - r, y - r, r * 2, r * 2);
                    }
                }
                else if (floor == 9)
                {
                    // 港町: 遠くの海と舟の帆柱、白い家
                    float hz = H * 0.42f;
                    using (Brush b = new SolidBrush(Color.FromArgb(74, 128, 172))) g.FillRectangle(b, 0, hz, W, H * 0.2f);
                    using (Pen p = new Pen(Color.FromArgb(92, 66, 48), 3))
                        foreach (int mx in new[] { W - 22, W - 58, W - 96 }) { g.DrawLine(p, mx, hz - 74, mx, hz + 40); g.DrawLine(p, mx - 15, hz - 60, mx + 15, hz - 60); }
                    using (Brush b = new SolidBrush(Color.FromArgb(92, 66, 48)))       // つながれた舟の胴
                        g.FillPolygon(b, new[] { new PointF(W - 128, hz + 34), new PointF(W - 112, hz + 40), new PointF(W + 4, hz + 40), new PointF(W + 4, hz + 60), new PointF(W - 104, hz + 60), new PointF(W - 120, hz + 50) });
                    using (Brush b = new SolidBrush(Color.FromArgb(214, 200, 176)))
                    using (Brush roof = new SolidBrush(Color.FromArgb(168, 90, 62)))
                    using (Brush door = new SolidBrush(Color.FromArgb(96, 70, 52)))
                        for (int i = 0; i < 3; i++)
                        {
                            float x = -14 + i * 62, y = hz - 6 + i * 12, foot = hz + H * 0.24f + i * 6;
                            g.FillRectangle(b, x, y, 54, foot - y);
                            g.FillPolygon(roof, new[] { new PointF(x - 5, y), new PointF(x + 27, y - 20), new PointF(x + 59, y) });
                            g.FillRectangle(door, x + 20, foot - 34, 14, 34);
                            g.FillRectangle(door, x + 9, y + 14, 9, 10); g.FillRectangle(door, x + 36, y + 14, 9, 10);
                        }
                }
                else if (floor == PalaceScene)
                {
                    // 宮殿: 柱と青い梁、松明
                    float foot = lanes.Count <= 1 ? GroundY(1, 0) : H;
                    using (Brush b = new SolidBrush(Color.FromArgb(52, 84, 128))) g.FillRectangle(b, 0, 26, W, 18);
                    using (Brush b = new SolidBrush(Color.FromArgb(176, 142, 100)))
                    using (Pen p = new Pen(Color.FromArgb(132, 100, 68), 1.5f))
                        foreach (int px in new[] { 18, 122, W - 146, W - 42 })
                        {
                            g.FillRectangle(b, px, 52, 24, foot - 52); g.FillRectangle(b, px - 5, 44, 34, 9);
                            for (int k = 1; k < 4; k++) g.DrawLine(p, px + k * 6, 54, px + k * 6, foot);
                        }
                    foreach (int tx in new[] { 82, W - 82 }) DrawTorch(g, tx, 78);
                }
                else if (floor == 10) Ithaca(g, W, H);
                else if (floor == HallScene) Hall(g, W, lanes.Count <= 1 ? GroundY(1, 0) : H);
                else if (floor == BedScene) Bedroom(g, W, lanes.Count <= 1 ? GroundY(1, 0) : H);
                else if (IsSeaScene(floor))
                {
                    float hz = H * 0.3f;
                    if (floor == VoyageScene)
                    {
                        using (Brush b = new SolidBrush(Color.FromArgb(230, 240, 238, 215)))
                        {
                            for (int i = 0; i < 26; i++) { float r = 0.8f + (float)rnd.NextDouble(); g.FillEllipse(b, rnd.Next(W), 24 + rnd.Next((int)hz - 30), r * 2, r * 2); }
                            using (GraphicsPath moon = new GraphicsPath())
                            {
                                moon.AddArc(W - 84, 34, 34, 34, 60, 240);
                                moon.AddArc(W - 74, 34, 28, 30, 285, -210);
                                moon.CloseFigure();
                                g.FillPath(b, moon);
                            }
                        }
                    }
                    using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, hz, W, H - hz), Color.FromArgb(40, 88, 130), Color.FromArgb(12, 30, 55), 90f))
                        g.FillRectangle(b, 0, hz, W, H - hz);
                    if (floor == StormScene)
                        for (int i = 0; i < 10; i++)
                            using (Brush b = new SolidBrush(Color.FromArgb(90, 20, 22, 32))) g.FillEllipse(b, rnd.Next(W) - 60, rnd.Next(50) - 20, 130, 46);
                }
                else if (floor == 7)
                {
                    for (int i = 0; i < 12; i++)
                        using (Brush b = new SolidBrush(Color.FromArgb(22, 150, 90, 190)))
                            g.FillEllipse(b, rnd.Next(W) - 60, rnd.Next(H) - 20, 120 + rnd.Next(80), 30 + rnd.Next(30));
                    using (Brush b = new SolidBrush(Color.FromArgb(40, 0, 0, 0)))
                        foreach (int px in new[] { 30, W - 50 }) g.FillRectangle(b, px, 20, 20, H);
                }

                // 各段の地面とスポットライト
                int n = Math.Max(1, lanes.Count);
                for (int i = 0; i < n; i++)
                {
                    float gy = GroundY(n, i), sc = Scales[n - 1];
                    float lh = 150 * sc;
                    using (GraphicsPath path = new GraphicsPath())
                    {
                        path.AddEllipse(20, gy - lh, W - 40, lh * 1.3f);
                        using (PathGradientBrush b = new PathGradientBrush(path))
                        {
                            b.CenterColor = Color.FromArgb(50, 255, 235, 200);
                            b.SurroundColors = new[] { Color.FromArgb(0, 255, 235, 200) };
                            g.FillPath(b, path);
                        }
                    }
                    float gh = (i == n - 1) ? H - gy : 24 * sc;
                    using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, gy - 1, W, gh + 2), ground, Color.FromArgb(0, ground), 90f))
                        g.FillRectangle(b, 0, gy, W, gh);
                    using (Pen p = new Pen(Color.FromArgb(90, 255, 255, 255), 1)) g.DrawLine(p, 0, gy, W, gy);
                }
            }
        }

        // 棒人間の絵の、イタケーの背景: 丘とオリーブの木、屋敷の門
        static void Ithaca(Graphics g, int W, int H)
        {
            using (Brush far = new SolidBrush(Color.FromArgb(150, 132, 110))) g.FillClosedCurve(far, new[] { new PointF(-60, H), new PointF(W * 0.2f, H * 0.34f), new PointF(W * 0.55f, H * 0.5f), new PointF(W * 0.85f, H * 0.3f), new PointF(W + 80, H) });
            using (Brush near = new SolidBrush(Color.FromArgb(118, 116, 76))) g.FillClosedCurve(near, new[] { new PointF(-60, H), new PointF(W * 0.3f, H * 0.56f), new PointF(W * 0.7f, H * 0.6f), new PointF(W + 80, H * 0.54f), new PointF(W + 80, H) });
            float foot = H * 0.8f, x = W - 122;     // 屋敷の門
            using (Brush wall = new SolidBrush(Color.FromArgb(206, 184, 150)))
            using (Brush roof = new SolidBrush(Color.FromArgb(150, 78, 54)))
            using (Brush door = new SolidBrush(Color.FromArgb(84, 58, 42)))
            {
                g.FillRectangle(wall, x, foot - 104, 130, 104);
                g.FillPolygon(roof, new[] { new PointF(x - 10, foot - 104), new PointF(x + 60, foot - 138), new PointF(x + 130, foot - 104) });
                g.FillRectangle(door, x + 44, foot - 62, 32, 62);
                foreach (int px in new[] { 10, 92 }) { g.FillRectangle(door, x + px, foot - 104, 2, 104); g.FillRectangle(door, x + px + 14, foot - 104, 2, 104); }
            }
            OliveTree(g, 52, foot, 128);
        }

        static void OliveTree(Graphics g, float x, float foot, float h)
        {
            using (Pen p = new Pen(Color.FromArgb(92, 72, 52), 9)) { g.DrawBezier(p, x, foot, x - 10, foot - h * 0.2f, x + 10, foot - h * 0.4f, x - 4, foot - h * 0.6f); }
            using (Pen p = new Pen(Color.FromArgb(92, 72, 52), 4)) { g.DrawLine(p, x - 2, foot - h * 0.5f, x - 26, foot - h * 0.78f); g.DrawLine(p, x, foot - h * 0.5f, x + 26, foot - h * 0.8f); }
            using (Brush b = new SolidBrush(Color.FromArgb(200, 112, 132, 84)))
                foreach (PointF q in new[] { new PointF(-32, 0.8f), new PointF(-8, 0.98f), new PointF(22, 0.92f), new PointF(36, 0.72f), new PointF(4, 0.72f) }) g.FillEllipse(b, x + q.X - 24, foot - h * q.Y - 15, 48, 32);
        }

        // 大広間: 太い柱と梁、松明、葡萄酒をまぜる大きな器
        static void Hall(Graphics g, int W, float foot)
        {
            using (Brush b = new SolidBrush(Color.FromArgb(120, 44, 40))) g.FillRectangle(b, 0, 26, W, 18);
            using (Brush b = new SolidBrush(Color.FromArgb(210, 170, 90))) for (int x = 6; x < W; x += 22) g.FillRectangle(b, x, 31, 12, 8);
            using (Brush b = new SolidBrush(Color.FromArgb(140, 92, 58)))
            using (Pen p = new Pen(Color.FromArgb(100, 62, 40), 1.5f))
                foreach (int px in new[] { 14, 128, W - 152, W - 38 })
                {
                    g.FillRectangle(b, px, 52, 24, foot - 52); g.FillRectangle(b, px - 5, 44, 34, 9);
                    for (int k = 1; k < 4; k++) g.DrawLine(p, px + k * 6, 54, px + k * 6, foot);
                }
            foreach (int tx in new[] { 84, W - 84 }) DrawTorch(g, tx, 80);
            float cx = W / 2f, top = 104;        // 奥の台の上。人物と重ならない高さ
            using (Brush b = new SolidBrush(Color.FromArgb(112, 66, 46)))
            {
                g.FillPolygon(b, new[] { new PointF(cx - 30, top), new PointF(cx + 30, top), new PointF(cx + 20, top + 36), new PointF(cx + 7, top + 46), new PointF(cx + 7, top + 56), new PointF(cx + 17, top + 64), new PointF(cx - 17, top + 64), new PointF(cx - 7, top + 56), new PointF(cx - 7, top + 46), new PointF(cx - 20, top + 36) });
                g.FillRectangle(b, cx - 34, top - 5, 68, 6);
            }
            using (Brush b = new SolidBrush(Color.FromArgb(200, 160, 96))) for (int i = -3; i <= 3; i++) g.FillRectangle(b, cx + i * 8 - 2.5f, top + 10, 5, 5);
        }

        // 寝室: 部屋の中まで枝を広げた生きたオリーブの木と、織りかけの布が掛かった織機
        static void Bedroom(Graphics g, int W, float foot)
        {
            using (Pen p = new Pen(Color.FromArgb(104, 80, 58), 5)) g.DrawRectangle(p, W - 108, foot - 158, 82, 158);
            using (Pen p = new Pen(Color.FromArgb(150, 205, 195, 175), 1)) for (int i = 0; i < 12; i++) g.DrawLine(p, W - 102 + i * 6.4f, foot - 154, W - 102 + i * 6.4f, foot - 26);
            using (Brush b = new SolidBrush(Color.FromArgb(196, 180, 160))) g.FillRectangle(b, W - 104, foot - 154, 74, 56);
            using (Brush b = new SolidBrush(Color.FromArgb(142, 62, 84))) for (int i = 0; i < 5; i++) { g.FillRectangle(b, W - 104, foot - 146 + i * 11, 74, 4); }
            OliveTree(g, 40, foot, 210);
        }

        //
        // 背景のうち動くもの（キャッシュした背景の上に毎フレーム描く）。ほかの階の動きもここに足す
        //
        PointF[] waves;     // 6階の波の線の元の位置（背景と同じ乱数で決める）
        int wavesW, wavesH;

        void DrawAnimatedBackground(Graphics g, int floor, float time)
        {
            if (floor != 6 && !IsSeaScene(floor)) return;     // 船旅（VoyageScene）も、静かな海と同じ波
            if (VaseArt.Enabled)
            {
                int ln = Math.Max(1, lanes.Count);
                for (int i = 0; i < ln; i++) VaseScenery.DrawWaves(g, pic.Width, GroundY(ln, i), Scales[ln - 1], time, floor == StormScene);
                return;
            }
            int W = pic.Width, H = pic.Height;
            float hz = H * 0.3f;   // 水平線（EnsureBackground と同じ）
            if (waves == null || wavesW != W || wavesH != H)
            {
                Random rnd = new Random(6 * 7919);
                waves = new PointF[40];
                for (int i = 0; i < waves.Length; i++)
                    waves[i] = new PointF(rnd.Next(W), hz + 6 + rnd.Next((int)(H - hz)));
                wavesW = W; wavesH = H;
            }
            // ゆっくり左へ流し（手前＝画面の下ほど速い）、海面のうねりに乗せて上下させる（手前ほど大きく。壺絵の波と同じうねり）
            using (Pen p = new Pen(Color.FromArgb(50, 170, 210, 255), 1))
                for (int i = 0; i < waves.Length; i++)
                {
                    float depth = (waves[i].Y - hz) / (H - hz);          // 0=奥 1=手前
                    float speed = 4 + 6 * depth;                          // 毎秒 4〜10px
                    float span = W + 28;
                    float x = ((waves[i].X - VaseScenery.Drift(speed * (floor == StormScene ? 1.5f : 1), time, 3)) % span + span) % span - 14;
                    float y = waves[i].Y + VaseScenery.Swell(x, time) * VaseScenery.SwellHeight(1, floor == StormScene) * (0.4f + 0.6f * depth);
                    g.DrawArc(p, x, y, 14, 5, 200, 140);
                }
        }

        static void DrawTorch(Graphics g, float x, float y)
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(x - 45, y - 45, 90, 90);
                using (PathGradientBrush b = new PathGradientBrush(path))
                {
                    b.CenterColor = Color.FromArgb(70, 255, 160, 60);
                    b.SurroundColors = new[] { Color.FromArgb(0, 255, 160, 60) };
                    g.FillPath(b, path);
                }
            }
            using (Pen p = new Pen(Color.FromArgb(90, 70, 50), 3)) g.DrawLine(p, x, y + 4, x, y + 18);
            using (Brush b = new SolidBrush(Color.FromArgb(255, 140, 30))) g.FillEllipse(b, x - 4, y - 8, 8, 12);
            using (Brush b = new SolidBrush(Color.FromArgb(255, 230, 120))) g.FillEllipse(b, x - 2, y - 3, 4, 6);
        }
    }
}
