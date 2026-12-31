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
using System.IO;
using System.Media;

namespace Maze
{
    // 効果音の種類
    enum Sfx
    {
        SwingLight, SwingHeavy,                                 // 武器を振る風切り音（軽い・重い）
        HitDagger, HitSword, HitLongSword, HitVorpal,           // 武器ごとの当たった音
        HitBlunt, HitPick, HitCutlass, HitFist, Scratch,
        MagicCast, MagicHit,                                    // Companion の魔法
        CritRing, Deflect, Barrier, PassWhoosh,                 // クリティカル・はじかれた・結界・すり抜け
        Bite, Breath, AcidSpit, IceFreeze, SirenSong, CirceWarp, GiantSmash, ShadeWhisper,   // 敵の攻撃
        Frostbite,                                              // 凍傷（凍結の音を小さめに）
        Wave, Petrify,                                          // ポセイドンの大波、ゴルゴンの首の石化
        Thunder,                                                // ゼウスの雷（太陽神の牛を倒した罰）
        Coin, Potion, Scroll,                                   // 拾う（金貨・ポーション・巻物）
        // 種が番号で決まる音があるので、新しい音は必ず後ろに足す
        PickWeapon, PickArmor, PickCloth, PickGem, Eat,         // 拾う（武器・鉄の鎧・布や革の物・宝石）、食べる
        Drink, GoodEffect, BadEffect,                           // ポーションを飲む、良い効果、悪い効果
        DigKnock, DigBreak, Fall, Vortex, StairsDown, StairsUp, Web,   // 壁掘り、落とし穴、カリュブディス、階段、大蜘蛛の糸
        SatyrPipe, SilenosPipe, Reward, Embed, EmbedFail, AllGems, Sage,   // 会話、お礼、祭壇、テイレシアス
        LevelUp, HeroDead,                                      // Hero の最大 HP が増えた、Hero が倒れた
        Song, LyreCharm,                                        // 9階の歌い手の歌、竪琴を奏でる
        BowSing, BowShot, Homecoming,                           // 10階の弓の弦を張る・矢を射る・妻との再会
    }

    //
    // 効果音。音源ファイルは使わず、すべてプログラムで波形を合成する（44100Hz・16bit・モノラル）。
    // 1ターン分の音を時刻付きで受け取り、1本の音に混ぜてから鳴らす（重なっても途切れず、絵とも揃う）。
    // 新しい場面の音が来たら前の音は止めて切り替える。常に ON。
    //
    static class SoundFx
    {
        public const int Rate = 44100;
        static readonly Dictionary<Sfx, float[]> cache = new Dictionary<Sfx, float[]>();
        static SoundPlayer player;
        static MemoryStream playing;    // 再生中の WAV（再生が終わるまで保持する）
        internal static bool silentForTest = false;   // 画面を使わないテスト用プログラムでスピーカーから鳴らさないため（ゲームでは常に false）

        internal static bool muted = false;           // 音を消す（ブラウザ版のメニューだけが使う。Windows 版は常に ON）

        // 1ターン分の音を鳴らす。cues は（音, 開始時刻ms）の並び
        public static void PlayScene(List<KeyValuePair<Sfx, float>> cues)
        {
            if (cues == null || cues.Count == 0 || silentForTest || muted) return;
            try
            {
                byte[] wav = ToWav(Mix(cues));
                if (player != null) player.Stop();
                playing = new MemoryStream(wav);
                player = new SoundPlayer(playing);
                player.Play();   // 非同期再生（入力はブロックしない）
            }
            catch (Exception)
            {
                // 音声デバイスがない等で鳴らせなくてもゲームは続ける
            }
        }

        public static float[] Get(Sfx s)
        {
            float[] w;
            if (!cache.TryGetValue(s, out w))
            {
                w = Synth(s);
                cache[s] = w;
            }
            return w;
        }

        // 時刻付きの音を1本に混ぜる（重なりは加算し、音割れしないよう柔らかく圧縮する）
        public static float[] Mix(List<KeyValuePair<Sfx, float>> cues)
        {
            int len = 0;
            foreach (var c in cues) len = Math.Max(len, (int)(c.Value * Rate / 1000f) + Get(c.Key).Length);
            float[] mix = new float[len];
            foreach (var c in cues)
            {
                float[] w = Get(c.Key);
                int off = (int)(c.Value * Rate / 1000f);
                for (int i = 0; i < w.Length; i++) mix[off + i] += w[i];
            }
            for (int i = 0; i < len; i++) if (mix[i] != 0f) mix[i] = (float)Math.Tanh(mix[i] * 1.1f) * 0.85f;
            return mix;
        }

        public static byte[] ToWav(float[] samples)
        {
            // 1つずつ BinaryWriter で書くと、ブラウザ版で1ターンごとに絵が引っかかるので、配列に直に書く
            int dataBytes = samples.Length * 2;
            byte[] b = new byte[44 + dataBytes];
            Put(b, 0, 0x46464952); Put(b, 4, 36 + dataBytes);       // "RIFF"
            Put(b, 8, 0x45564157); Put(b, 12, 0x20746d66);          // "WAVE" "fmt "
            Put(b, 16, 16); Put(b, 20, 1 | 1 << 16);                // PCM・モノラル
            Put(b, 24, Rate); Put(b, 28, Rate * 2);
            Put(b, 32, 2 | 16 << 16);                               // 1サンプル2バイト・16bit
            Put(b, 36, 0x61746164); Put(b, 40, dataBytes);          // "data"
            for (int i = 0, o = 44; i < samples.Length; i++, o += 2)
            {
                float s = samples[i];
                int v = (int)((s > 1f ? 1f : s < -1f ? -1f : s) * 32000);
                b[o] = (byte)v;
                b[o + 1] = (byte)(v >> 8);
            }
            return b;
        }

        static void Put(byte[] b, int at, int v)
        {
            for (int i = 0; i < 4; i++) b[at + i] = (byte)(v >> (8 * i));
        }

        //
        // 合成
        //
        static float[] Synth(Sfx s)
        {
            Random r = new Random((int)s * 7919 + 13);   // 毎回同じ音になるよう種を固定
            switch (s)
            {
                case Sfx.SwingLight: return Whoosh(r, 0.12f, 2500, 5500, 0.30f);
                case Sfx.SwingHeavy: return Whoosh(r, 0.18f, 600, 1900, 0.40f);
                case Sfx.HitDagger: return Add(Metal(0.18f, new[] { 2900f, 4100f, 5300f }, 0.06f, 0.5f), Click(r, 0.18f, 0.005f, 0.5f));
                case Sfx.HitSword:
                    return Add(Metal(0.40f, new[] { 1800f, 2700f, 3950f, 5100f }, 0.12f, 0.45f),
                               Thump(0.40f, 150, 150, 0.04f, 0.35f), Click(r, 0.40f, 0.006f, 0.45f));
                case Sfx.HitLongSword:
                    return Add(Metal(0.55f, new[] { 1300f, 2050f, 3000f, 4200f }, 0.20f, 0.45f),
                               Thump(0.55f, 110, 110, 0.05f, 0.45f), Click(r, 0.55f, 0.006f, 0.45f));
                case Sfx.HitVorpal:
                {
                    float[] m = Metal(0.75f, new[] { 1500f, 2250f, 3380f }, 0.35f, 0.45f);
                    for (int i = 0; i < m.Length; i++) m[i] *= 0.75f + 0.25f * (float)Math.Sin(2 * Math.PI * 18 * i / Rate);   // きらめく余韻
                    return Add(m, Chirp(0.75f, 2000, 5000, 0.25f, 0.4f, 0.12f), Click(r, 0.75f, 0.006f, 0.4f));
                }
                case Sfx.HitBlunt: return Add(Thump(0.28f, 140, 55, 0.12f, 0.8f), NoiseBurst(r, 0.28f, 0.05f, 900, 0.5f));
                case Sfx.HitPick: return Add(Metal(0.22f, new[] { 1200f, 3300f }, 0.08f, 0.55f), Click(r, 0.22f, 0.005f, 0.5f));
                case Sfx.HitCutlass: return Add(Metal(0.2f, new[] { 2200f, 3300f, 4400f }, 0.08f, 0.45f), Whoosh(r, 0.2f, 3000, 4500, 0.15f));
                case Sfx.HitFist: return Add(Thump(0.14f, 220, 110, 0.06f, 0.7f), NoiseBurst(r, 0.14f, 0.02f, 1200, 0.3f));
                case Sfx.Scratch: return Scratchy(r, 0.18f);
                // 魔法は頻繁に鳴るので、大きすぎるとの指摘を受けて約半分（約 −6dB）にしている
                case Sfx.MagicCast: return Gain(Add(Chirp(0.35f, 600, 1800, 0.25f, 0.35f, 0.1f), Sparkle(r, 0.35f, 6, 3000, 6000, 0.18f)), 0.5f);
                case Sfx.MagicHit: return Gain(Add(Sparkle(r, 0.3f, 8, 2500, 5500, 0.25f), Thump(0.3f, 300, 200, 0.05f, 0.3f)), 0.5f);
                case Sfx.CritRing: return Metal(0.45f, new[] { 3500f, 5250f, 7000f }, 0.25f, 0.35f);
                case Sfx.Deflect:
                    return Add(Metal(0.2f, new[] { 2500f, 3800f }, 0.05f, 0.45f),
                               Delay(Metal(0.16f, new[] { 2700f, 4000f }, 0.04f, 0.3f), 0.04f, 0.2f));
                case Sfx.Barrier: return Hum(0.32f);
                case Sfx.PassWhoosh: return Whoosh(r, 0.35f, 900, 300, 0.25f);
                case Sfx.Bite:
                    return Add(Click(r, 0.14f, 0.008f, 0.6f), Thump(0.14f, 320, 200, 0.03f, 0.5f),
                               Delay(Add(Click(r, 0.09f, 0.008f, 0.6f), Thump(0.09f, 300, 180, 0.03f, 0.5f)), 0.05f, 0.14f));
                case Sfx.Breath: return Roar(r, 0.65f);
                case Sfx.AcidSpit: return Bubbles(r, 0.32f);
                case Sfx.IceFreeze: return Add(Sparkle(r, 0.45f, 9, 3000, 6500, 0.3f), NoiseBurst(r, 0.45f, 0.2f, 6000, 0.08f));
                case Sfx.Frostbite: return Gain(Get(Sfx.IceFreeze), 0.5f);
                // 大波: うねりが近づいて（低いノイズが大きくなる）、砕ける（ざばーん）
                case Sfx.Wave:
                    return Add(Whoosh(r, 0.9f, 250, 900, 0.45f),
                               Delay(Add(NoiseBurst(r, 0.65f, 0.25f, 2500, 0.55f), Thump(0.65f, 80, 45, 0.2f, 0.5f)), 0.3f, 0.95f));
                // 石化: 石がきしんで、ぴしっとひびが入る
                case Sfx.Petrify:
                    return Add(NoiseBurst(r, 0.55f, 0.25f, 350, 0.45f), Thump(0.55f, 130, 70, 0.12f, 0.35f),
                               Delay(Click(r, 0.12f, 0.004f, 0.5f), 0.32f, 0.55f));
                // 雷: ばりっと裂ける高い音のあと、低い轟きが尾を引く
                case Sfx.Thunder:
                    return Add(NoiseBurst(r, 0.25f, 0.04f, 7000, 0.7f), Click(r, 0.1f, 0.01f, 0.8f),
                               Delay(Add(NoiseBurst(r, 1.0f, 0.5f, 300, 0.7f), Thump(1.0f, 60, 35, 0.6f, 0.5f)), 0.08f, 1.08f));
                case Sfx.SirenSong: return Melody(new[] { 659.3f, 784f, 987.8f, 1318.5f }, 0.11f);
                case Sfx.CirceWarp: return Warp(0.45f);
                case Sfx.GiantSmash: return Add(Thump(0.6f, 90, 35, 0.35f, 0.95f), NoiseBurst(r, 0.6f, 0.15f, 500, 0.6f), Thump(0.6f, 50, 45, 0.3f, 0.4f));
                case Sfx.ShadeWhisper: return Whisper(r, 0.4f);
                case Sfx.Coin: return Coins(r);
                case Sfx.Potion: return WaterSplash(r);
                case Sfx.Scroll: return Rustle(r, 0.36f);
                // ---- 2026-12-27 に足した音。見本を聞き比べて決めたので、種（R の番号）も変えないこと ----
                case Sfx.PickWeapon: r = R(5000);   // 刃がすれる「シャキン」
                    return Gain(Add(Whoosh(r, 0.16f, 2500, 6500, 0.35f), Delay(Metal(0.4f, new[] { 2350f, 3520f, 5230f }, 0.12f, 0.32f), 0.09f, 0)), 0.62f);
                case Sfx.PickArmor: r = R(6000);    // 鎖の輪がたくさん触れ合う「ジャラッ」
                    return Add(Chain(r, 0.75f, 46, 0.17f), Thump(0.2f, 170, 80, 0.045f, 0.35f));
                case Sfx.PickCloth: r = R(5002);    // 布や革の「バサッ」
                    return Add(Whoosh(r, 0.16f, 500, 1500, 0.45f), Delay(Whoosh(r, 0.17f, 1300, 450, 0.3f), 0.11f, 0));
                case Sfx.PickGem: r = R(6002);      // 鉄琴の高い音を3つ
                    return Bars(r, 1.3f, 0.30f, 0.16f, 0, 2637.0f, 0.085f, 3136.0f, 0.17f, 4186.0f);
                case Sfx.Eat: return Chew(R(6005), 0.34f, 0.55f);
                case Sfx.Drink: return Gulp(R(6020), 1.6f, 0.55f, 0.35f, 0.32f);
                case Sfx.GoodEffect: return Lyre(R(5006), 0.42f, 0.45f, 0, 587.33f, 0.09f, 783.99f, 0.18f, 880f);
                case Sfx.BadEffect: r = R(6008);    // 「ド→シ」と半音下がる。竪琴だけでは高さがあいまいなので、その高さの音も足す
                    return Add(Lyre(r, 0.34f, 0.5f, 0, 261.63f, 0.19f, 246.94f), Tone(261.63f, 0.2f, 0.26f), Delay(Tone(246.94f, 0.55f, 0.30f), 0.19f, 0));
                case Sfx.DigKnock: r = R(5008);     // 「がんがんがん」と3回。絵のつるはしと同じ間隔（BattleView.BlowMs）。何度も鳴るので小さめ、3回目だけ少し強い
                {
                    float[] o = new float[1], k = { 0.6f, 0.55f, 0.75f };
                    for (int i = 0; i < 3; i++)
                        o = Add(o, Delay(Gain(Add(Grit(r, 0.08f, 950, 2.2f, 0.018f, 0.7f), Thump(0.12f, 260, 150, 0.025f, 0.5f), Metal(0.1f, new[] { 1900f, 3100f }, 0.02f, 0.15f)), k[i]), 0.27f * i, 0));
                    return o;
                }
                case Sfx.DigBreak: return Rocks(R(5009), 0.7f, 14, 0.55f);
                case Sfx.Fall: r = R(5011);         // 風の音のあと「ドサッ」
                {
                    float[] wind = Whoosh(r, 0.85f, 1500, 300, 0.45f);
                    return Add(wind, Delay(Add(Thump(0.35f, 130, 55, 0.09f, 0.5f), NoiseBurst(r, 0.3f, 0.05f, 1100, 0.4f)), 0.78f, 0));
                }
                case Sfx.Vortex: return Swirl(R(5012));
                case Sfx.Embed: r = R(5013);        // 石にはまって、澄んだ音が残る
                {
                    float[] stone = Add(Grit(r, 0.08f, 700, 1.5f, 0.02f, 0.6f), Thump(0.15f, 180, 100, 0.035f, 0.5f));
                    return Add(stone, Delay(Lyre(r, 0.38f, 0.6f, 0, 440f, 0, 659.26f), 0.10f, 0), Delay(Metal(0.6f, new[] { 2637f, 5274f }, 0.2f, 0.15f), 0.12f, 0));
                }
                case Sfx.EmbedFail: r = R(5014);
                {
                    float[] first = Add(Grit(r, 0.08f, 850, 1.5f, 0.02f, 0.9f), Thump(0.15f, 150, 80, 0.04f, 0.6f));
                    return Add(first, Delay(Gain(Add(Grit(r, 0.08f, 700, 1.5f, 0.02f, 0.9f), Thump(0.15f, 130, 75, 0.04f, 0.5f)), 0.55f), 0.13f, 0));
                }
                case Sfx.AllGems: r = R(5015);
                    return Add(Lyre(r, 0.36f, 1.0f, 0, 293.66f, 0.13f, 392f, 0.26f, 440f, 0.39f, 587.33f, 0.60f, 293.66f, 0.60f, 440f, 0.60f, 587.33f, 0.62f, 783.99f, 0.64f, 1174.66f),
                               Delay(Gain(Sparkle(r, 0.8f, 10, 3000, 6000, 0.2f), 0.5f), 0.6f, 0));
                case Sfx.SatyrPipe: r = R(5016);    // 葦笛をひと吹き
                    return Add(Pipe(r, 783.99f, 783.99f, 0.12f, 0.2f), Delay(Pipe(r, 880f, 1174.66f, 0.22f, 0.2f), 0.13f, 0));
                case Sfx.SilenosPipe: r = R(5018);  // 年寄りなので、低くゆっくり
                    return Add(Pipe(r, 587.33f, 587.33f, 0.16f, 0.27f), Delay(Pipe(r, 523.25f, 440f, 0.30f, 0.27f), 0.17f, 0));
                case Sfx.Reward:
                    return Add(Lyre(R(5019), 0.42f, 0.6f, 0, 392f, 0.10f, 493.88f, 0.20f, 587.33f, 0.32f, 783.99f, 0.32f, 587.33f, 0.32f, 392f), Delay(Gain(Get(Sfx.Coin), 0.7f), 0.40f, 0));
                case Sfx.Sage: r = R(5020);         // テイレシアス。低い竪琴がゆっくり上がる
                    return Add(Lyre(r, 0.40f, 1.3f, 0, 146.83f, 0.10f, 220f, 0.20f, 293.66f, 0.32f, 349.23f, 0.46f, 440f, 0.62f, 587.33f), Gain(Whisper(r, 1.3f), 0.25f));
                case Sfx.StairsDown: return Steps(R(5021), true);
                case Sfx.StairsUp: return Steps(R(5022), false);
                case Sfx.LevelUp: return Lyre(R(5023), 0.40f, 0.6f, 0, 293.66f, 0.07f, 392f, 0.14f, 493.88f, 0.21f, 587.33f, 0.28f, 783.99f, 0.40f, 587.33f, 0.40f, 783.99f, 0.40f, 493.88f);
                case Sfx.HeroDead: r = R(5024);     // 倒れる音のあと、竪琴がゆっくり下がる
                {
                    float[] drop = Add(Thump(0.5f, 120, 55, 0.12f, 0.45f), NoiseBurst(r, 0.4f, 0.06f, 900, 0.35f));
                    return Add(drop, Delay(Lyre(r, 0.45f, 1.0f, 0, 440f, 0.22f, 349.23f, 0.44f, 293.66f, 0.72f, 146.83f, 0.72f, 174.61f, 0.72f, 220f), 0.25f, 0));
                }
                case Sfx.Song:                      // 歌い手デーモドコス。ゆっくりした古い調べ
                    return Lyre(R(5026), 0.36f, 1.1f, 0, 293.66f, 0f, 440f, 0.28f, 523.25f, 0.46f, 587.33f, 0.74f, 523.25f, 0.92f, 440f, 1.20f, 392f, 1.38f, 440f, 1.66f, 293.66f, 1.66f, 587.33f);
                case Sfx.LyreCharm:                 // 竪琴をかき鳴らす: 低い弦から高い弦へ、そして静かに2音
                    return Lyre(R(5027), 0.34f, 1.2f, 0, 293.66f, 0.05f, 349.23f, 0.10f, 440f, 0.15f, 523.25f, 0.20f, 698.46f, 0.25f, 880f, 0.62f, 698.46f, 0.86f, 880f);
                case Sfx.BowSing: r = R(5028);      // 弦をはじくと、つばめの声のように鳴く（原作第21歌）
                    return Add(Pluck(r, 587.33f, 0.9f, 0.5f),
                               Delay(Chirp(0.10f, 3100, 4600, 0.06f, 0.16f, 0.02f), 0.16f, 0), Delay(Chirp(0.10f, 4400, 3300, 0.06f, 0.16f, 0.02f), 0.27f, 0),
                               Delay(Chirp(0.09f, 3400, 4900, 0.05f, 0.14f, 0.02f), 0.37f, 0), Delay(Chirp(0.24f, 4700, 2900, 0.18f, 0.14f, 0.04f), 0.47f, 0));
                case Sfx.BowShot: r = R(5029);      // 弦の「ビン」と、矢の飛ぶ「ヒュッ」
                    return Add(Pluck(r, 146.83f, 0.25f, 0.8f), Click(r, 0.05f, 0.004f, 0.4f), Delay(Whoosh(r, 0.16f, 3800, 1800, 0.35f), 0.02f, 0));
                case Sfx.Homecoming:                // 再会。歌い手の調べが、明るい和音で終わる
                    return Lyre(R(5030), 0.34f, 1.4f, 0, 293.66f, 0f, 440f, 0.30f, 523.25f, 0.50f, 587.33f, 0.85f, 659.26f, 1.05f, 698.46f, 1.40f, 659.26f, 1.60f, 587.33f, 1.95f, 293.66f, 1.95f, 440f, 2.0f, 587.33f, 2.05f, 739.99f, 2.1f, 880f);
                case Sfx.Web: r = R(5025);          // 大蜘蛛の糸「シュッ、ペタ」
                {
                    float[] shot = Whoosh(r, 0.13f, 1500, 6000, 0.35f);
                    return Add(shot, Delay(Add(Grit(r, 0.12f, 2200, 1.0f, 0.03f, 0.35f), Glide(900, 350, 0.1f, 0.18f)), 0.12f, 0));
                }
            }
            return new float[1];
        }

        static Random R(int n) { return new Random(n * 7919 + 13); }

        static int N(float sec) { return Math.Max(1, (int)(sec * Rate)); }

        static float[] Gain(float[] w, float g)
        {
            float[] o = new float[w.Length];
            for (int i = 0; i < w.Length; i++) o[i] = w[i] * g;
            return o;
        }

        // 金貨の「チャリンチャリン」: 硬貨を落としたときの音（ユーザー提示の参考音を解析して写した）。
        // 最初の約0.2秒に強い打音が密集し、そのあと跳ねるように間隔を空けて弱まりながら約1秒で消える。
        // 1打ごとに 8300Hz・10400Hz を中心とする非常に高い金属音を鳴らす
        static float[] Coins(Random r)
        {
            // 参考音で強かった周波数（4940・6280・7620・8320・10420Hz）を、ユーザーの希望で約15%高くしたもの
            float[] freqs = { 5680f, 7220f, 8760f, 9570f, 11980f };
            float[] amps  = { 0.35f, 0.40f, 0.55f, 0.90f, 1.00f };
            // （打つ時刻 秒, 強さ, 響きの長さ 秒）
            float[,] strikes = {
                { 0.000f, 0.85f, 0.30f }, { 0.025f, 0.80f, 0.30f }, { 0.050f, 0.60f, 0.20f }, { 0.095f, 1.00f, 0.32f },
                { 0.125f, 0.60f, 0.18f }, { 0.165f, 0.55f, 0.22f }, { 0.230f, 0.30f, 0.25f }, { 0.260f, 0.25f, 0.35f },
                { 0.300f, 0.60f, 0.20f }, { 0.375f, 0.30f, 0.20f }, { 0.460f, 0.20f, 0.30f }, { 0.520f, 0.15f, 0.20f },
                { 0.560f, 0.22f, 0.20f }, { 0.600f, 0.12f, 0.20f }, { 0.650f, 0.12f, 0.18f }, { 0.705f, 0.08f, 0.15f },
                { 0.760f, 0.06f, 0.15f }, { 0.850f, 0.06f, 0.18f },
            };
            float[] o = new float[N(1.15f)];
            for (int k = 0; k < strikes.GetLength(0); k++)
            {
                float at = strikes[k, 0], amp = strikes[k, 1] * 0.13f, decay = strikes[k, 2] / 2.3f;   // −20dB で指定の長さ
                float detune = 1 + ((float)r.NextDouble() - 0.5f) * 0.03f;                              // 1打ごとに少し音程を変える
                int off = N(at);
                int len = Math.Min(o.Length - off, N(strikes[k, 2] * 1.6f));
                for (int i = 0; i < len; i++)
                {
                    float t = (float)i / Rate;
                    float env = (float)Math.Exp(-t / decay);
                    float v = 0;
                    for (int p = 0; p < freqs.Length; p++)
                        v += amps[p] * (float)Math.Sin(2 * Math.PI * Math.Min(freqs[p] * detune, Rate * 0.47f) * t) * (p < 3 ? env * env : env);   // 低い方の倍音は早く消える
                    o[off + i] += amp * env * v;
                }
                // 打った瞬間のごく短い「チッ」
                for (int i = 0; i < N(0.0015f) && off + i < o.Length; i++)
                    o[off + i] += amp * 1.5f * (float)(r.NextDouble() * 2 - 1);
            }
            return o;
        }

        // ポーションを拾う音: 水の「ちゃぷん」（ユーザー提示の参考音を解析して写した）。
        // 最初に水がはねる柔らかいノイズ（「ちゃ」）、続いて小さな泡の「ぽ」「ぷ」がいくつか鳴り、
        // いちばん大きな「ぷん」が2回続いて消える。泡の音は鳴り始めてから音程が上がるのが水らしさ
        static float[] WaterSplash(Random r)
        {
            float[] o = new float[N(0.45f)];
            Splash(o, r, 0.000f, 0.07f, 0.35f);                   // はねる「ちゃ」
            // （時刻 秒, 鳴り始めの高さ Hz, 強さ, 響き −20dB まで 秒）。強さは参考音の比（いちばん大きな「ぷん」を 1.0）
            Bubble(o, 0.000f, 620f, 0.38f, 0.06f);
            Bubble(o, 0.020f, 560f, 0.54f, 0.06f);
            Bubble(o, 0.090f, 2400f, 0.20f, 0.04f);
            Bubble(o, 0.125f, 2800f, 0.38f, 0.04f);
            Bubble(o, 0.145f, 2780f, 0.45f, 0.04f);
            Bubble(o, 0.185f, 1040f, 1.00f, 0.06f);               // 「ぷん」は2回続けて鳴る
            Bubble(o, 0.205f, 1080f, 0.80f, 0.05f);
            Bubble(o, 0.235f, 1060f, 0.34f, 0.05f);
            Bubble(o, 0.280f, 680f, 0.11f, 0.06f);
            Bubble(o, 0.300f, 680f, 0.09f, 0.05f);
            return o;
        }

        // 水中の泡が鳴る音: f0 から約1.6倍まで音程がすっと上がりながら、ring 秒で −20dB まで消える
        static void Bubble(float[] o, float at, float f0, float amp, float ring)
        {
            int off = N(at);
            float decay = ring / 2.3f, a = amp * 0.45f;
            int len = Math.Min(o.Length - off, N(ring * 1.6f));
            double ph = 0;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / Rate;
                double f = f0 * (1 + 0.6 * (1 - Math.Exp(-t / (ring * 0.4f))));   // 音程が上がる
                ph += 2 * Math.PI * f / Rate;
                float env = Math.Min(1f, t / 0.0015f) * (float)Math.Exp(-t / decay);
                o[off + i] += a * env * (float)Math.Sin(ph);
            }
        }

        // 水がはねる柔らかいノイズ（800〜2500Hz 付近）
        static void Splash(float[] o, Random r, float at, float dur, float amp)
        {
            int off = N(at), len = Math.Min(o.Length - off, N(dur));
            Biquad bp = new Biquad();
            bp.SetBandpass(1500, 0.7f);
            for (int i = 0; i < len; i++)
            {
                float u = (float)i / len;
                float env = Math.Min(1f, u * 12) * (1 - u) * (1 - u);
                o[off + i] += amp * env * bp.Process((float)(r.NextDouble() * 2 - 1));
            }
        }

        static float[] Add(params float[][] parts)
        {
            int len = 0;
            foreach (float[] p in parts) len = Math.Max(len, p.Length);
            float[] o = new float[len];
            foreach (float[] p in parts)
                for (int i = 0; i < p.Length; i++) o[i] += p[i];
            return o;
        }

        // at 秒だけ遅らせる（全体の長さは total 秒）
        static float[] Delay(float[] w, float at, float total)
        {
            float[] o = new float[Math.Max(N(total), N(at) + w.Length)];
            int off = N(at);
            for (int i = 0; i < w.Length; i++) o[off + i] += w[i];
            return o;
        }

        // 倍音がずれた金属音（剣・クリティカルなど）。partials の各周波数が decay 秒で減衰する
        static float[] Metal(float dur, float[] partials, float decay, float amp)
        {
            float[] o = new float[N(dur)];
            for (int k = 0; k < partials.Length; k++)
            {
                float a = amp / (1 + k * 0.6f);
                float d = decay * (1 - k * 0.12f);
                for (int i = 0; i < o.Length; i++)
                {
                    float t = (float)i / Rate;
                    o[i] += a * (float)Math.Exp(-t / d) * (float)Math.Sin(2 * Math.PI * partials[k] * t);
                }
            }
            return o;
        }

        // 周波数が from→to へ下がる低い打撃音
        static float[] Thump(float dur, float from, float to, float decay, float amp)
        {
            float[] o = new float[N(dur)];
            double ph = 0;
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate;
                float f = to + (from - to) * (float)Math.Exp(-t / (decay * 0.6f));
                ph += 2 * Math.PI * f / Rate;
                o[i] = amp * (float)Math.Exp(-t / decay) * (float)Math.Sin(ph);
            }
            return o;
        }

        // ごく短いノイズの「カチッ」
        static float[] Click(Random r, float dur, float len, float amp)
        {
            float[] o = new float[N(dur)];
            for (int i = 0; i < N(len) && i < o.Length; i++)
                o[i] = amp * (float)(r.NextDouble() * 2 - 1) * (1 - (float)i / N(len));
            return o;
        }

        // 低域通過したノイズの破裂（cutoff Hz）
        static float[] NoiseBurst(Random r, float dur, float decay, float cutoff, float amp)
        {
            float[] o = new float[N(dur)];
            float k = (float)(1 - Math.Exp(-2 * Math.PI * cutoff / Rate)), y = 0;
            for (int i = 0; i < o.Length; i++)
            {
                y += k * ((float)(r.NextDouble() * 2 - 1) - y);
                o[i] = amp * 2.5f * y * (float)Math.Exp(-(float)i / Rate / decay);
            }
            return o;
        }

        // 帯域を from→to Hz へ動かしたノイズ（風切り音）
        static float[] Whoosh(Random r, float dur, float from, float to, float amp)
        {
            float[] o = new float[N(dur)];
            Biquad bp = new Biquad();
            for (int i = 0; i < o.Length; i++)
            {
                float u = (float)i / o.Length;
                if (i % 32 == 0) bp.SetBandpass(from + (to - from) * u, 1.2f);
                float env = (float)Math.Sin(Math.PI * u);
                o[i] = amp * 2.2f * env * env * bp.Process((float)(r.NextDouble() * 2 - 1));
            }
            return o;
        }

        // 上昇（下降）するきらめき音
        static float[] Chirp(float dur, float from, float to, float sweep, float amp, float decay)
        {
            float[] o = new float[N(dur)];
            double ph = 0;
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate;
                float u = Math.Min(1f, t / sweep);
                ph += 2 * Math.PI * (from + (to - from) * u) / Rate;
                float env = Math.Min(1f, t / 0.02f) * (float)Math.Exp(-Math.Max(0, t - sweep) / decay);
                o[i] = amp * env * (float)(Math.Sin(ph) + 0.3 * Math.Sin(2 * ph));
            }
            return o;
        }

        // 高い澄んだ粒（氷・魔法のきらめき）を count 個ばらまく
        static float[] Sparkle(Random r, float dur, int count, float lo, float hi, float amp)
        {
            float[] o = new float[N(dur)];
            for (int c = 0; c < count; c++)
            {
                float f = lo + (float)r.NextDouble() * (hi - lo);
                int start = (int)(r.NextDouble() * o.Length * 0.7);
                for (int i = start; i < o.Length; i++)
                {
                    float t = (float)(i - start) / Rate;
                    o[i] += amp * (float)Math.Exp(-t / 0.04f) * (float)Math.Sin(2 * Math.PI * f * t);
                }
            }
            return o;
        }

        // 結界の「ヴン」: 低い奇数倍音のうなり＋高い音
        static float[] Hum(float dur)
        {
            float[] o = new float[N(dur)];
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate;
                float env = Math.Min(1f, t / 0.02f) * (float)Math.Exp(-t / 0.12f);
                double b = 0;
                for (int h = 1; h <= 7; h += 2) b += Math.Sin(2 * Math.PI * 110 * h * t) / h;
                o[i] = env * (float)(0.4 * b * (0.7 + 0.3 * Math.Sin(2 * Math.PI * 30 * t)) + 0.15 * Math.Sin(2 * Math.PI * 880 * t));
            }
            return o;
        }

        // 爪の引っかき: 高域のノイズを3本の筋で
        static float[] Scratchy(Random r, float dur)
        {
            float[] o = new float[N(dur)];
            Biquad bp = new Biquad();
            bp.SetBandpass(4000, 2f);
            for (int i = 0; i < o.Length; i++)
            {
                float u = (float)i / o.Length;
                float env = (float)Math.Max(0, Math.Sin(3 * Math.PI * u)) * (1 - u);
                o[i] = 0.9f * env * bp.Process((float)(r.NextDouble() * 2 - 1));
            }
            return o;
        }

        // Dragon の炎: 低いノイズの轟音＋パチパチ
        static float[] Roar(Random r, float dur)
        {
            float[] o = new float[N(dur)];
            float k = (float)(1 - Math.Exp(-2 * Math.PI * 700 / Rate)), y = 0;
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate, u = (float)i / o.Length;
                y += k * ((float)(r.NextDouble() * 2 - 1) - y);
                float env = Math.Min(1f, t / 0.08f) * (1 - u * u);
                o[i] = env * (2.2f * y + 0.25f * (float)Math.Sin(2 * Math.PI * 60 * t));
                if (r.NextDouble() < 0.004) o[i] += 0.5f * (float)(r.NextDouble() * 2 - 1);   // パチパチ
            }
            return o;
        }

        // Acid の酸: 音程が上がる泡を6つ
        static float[] Bubbles(Random r, float dur)
        {
            float[] o = new float[N(dur)];
            for (int b = 0; b < 6; b++)
            {
                int start = N(0.04f * b + (float)r.NextDouble() * 0.02f);
                float f0 = 300 + (float)r.NextDouble() * 400;
                double ph = 0;
                for (int i = start; i < Math.Min(o.Length, start + N(0.06f)); i++)
                {
                    float t = (float)(i - start) / Rate;
                    ph += 2 * Math.PI * f0 * (1 + t * 12) / Rate;
                    o[i] += 0.4f * (float)Math.Exp(-t / 0.02f) * (float)Math.Sin(ph);
                }
            }
            return o;
        }

        // Siren の歌: 短いメロディ（ビブラート付き）
        static float[] Melody(float[] notes, float noteDur)
        {
            float[] o = new float[N(noteDur * notes.Length + 0.15f)];
            for (int n = 0; n < notes.Length; n++)
            {
                int start = N(noteDur * n);
                for (int i = start; i < Math.Min(o.Length, start + N(noteDur + 0.15f)); i++)
                {
                    float t = (float)(i - start) / Rate;
                    double f = notes[n] * (1 + 0.006 * Math.Sin(2 * Math.PI * 6 * t));
                    float env = Math.Min(1f, t / 0.015f) * (float)Math.Exp(-t / 0.12f);
                    o[i] += 0.3f * env * (float)(Math.Sin(2 * Math.PI * f * t) + 0.25 * Math.Sin(4 * Math.PI * f * t));
                }
            }
            return o;
        }

        // Circe の豚化: 音程が下がりながらうねる魔法音
        static float[] Warp(float dur)
        {
            float[] o = new float[N(dur)];
            double ph = 0;
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate, u = (float)i / o.Length;
                double f = (700 - 400 * u) * (1 + 0.15 * u * Math.Sin(2 * Math.PI * 14 * t));
                ph += 2 * Math.PI * f / Rate;
                float env = Math.Min(1f, t / 0.03f) * (1 - u);
                o[i] = 0.4f * env * (float)(Math.Sin(ph) + 0.4 * Math.Sin(3 * ph));
            }
            return o;
        }

        // Shade: ささやくような息の音（ゆっくり強弱）
        static float[] Whisper(Random r, float dur)
        {
            float[] o = new float[N(dur)];
            Biquad bp = new Biquad();
            bp.SetBandpass(1500, 0.8f);
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate, u = (float)i / o.Length;
                float env = (float)Math.Sin(Math.PI * u) * (0.6f + 0.4f * (float)Math.Sin(2 * Math.PI * 9 * t));
                o[i] = 0.8f * env * bp.Process((float)(r.NextDouble() * 2 - 1));
            }
            return o;
        }

        // 巻物の紙がこすれる「カサカサ」: 帯域を絞ったノイズを細かい粒で強弱
        static float[] Rustle(Random r, float dur)
        {
            float[] o = new float[N(dur)];
            Biquad bp = new Biquad();
            bp.SetBandpass(2800, 0.9f);
            float grain = 0;
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate;
                if (i % 180 == 0) grain = 0.3f + (float)r.NextDouble() * 0.9f;   // 約8ms ごとの粒
                float env = Bump(t, 0.08f, 0.07f) + 0.8f * Bump(t, 0.24f, 0.08f);
                o[i] = 0.9f * env * grain * bp.Process((float)(r.NextDouble() * 2 - 1));
            }
            return o;
        }

        // 竪琴の弦をはじく音（Karplus-Strong）。freq Hz、ring 秒で −20dB ほどまで消える
        static float[] Pluck(Random r, float freq, float ring, float amp, float bright = 0.5f)
        {
            float[] o = new float[N(ring * 1.6f)];
            double period = Rate / (double)freq - 0.5;             // 平均を取るフィルターの遅れ 0.5 を引く
            int n = (int)period; float frac = (float)(period - n);
            float[] line = new float[n + 2];
            float lp = 0;
            for (int i = 0; i <= n; i++) { lp += bright * ((float)(r.NextDouble() * 2 - 1) - lp); line[i] = lp; }
            float mean = 0; for (int i = 0; i <= n; i++) mean += line[i]; mean /= n + 1;
            float peak = 0; for (int i = 0; i <= n; i++) { line[i] -= mean; peak = Math.Max(peak, Math.Abs(line[i])); }
            float loss = (float)Math.Pow(0.1, 1 / (freq * ring));
            float[] y = new float[o.Length];
            for (int i = 0; i < o.Length; i++)
            {
                if (i <= n) y[i] = line[i] / peak;
                else
                {
                    float a = y[i - n - 1 >= 0 ? i - n - 1 : 0], b = i - n >= 0 ? y[i - n] : 0, c = i - n - 2 >= 0 ? y[i - n - 2] : 0;
                    float now = b * (1 - frac) + a * frac, before = a * (1 - frac) + c * frac;
                    y[i] = loss * 0.5f * (now + before);
                }
                float t = (float)i / Rate, left = (float)(o.Length - i) / Rate;
                o[i] = amp * y[i] * Math.Min(1, t / 0.002f) * Math.Min(1, left / 0.03f);
            }
            return o;
        }

        // 竪琴の節: 高さと時刻を順に
        static float[] Lyre(Random r, float amp, float ring, params float[] atAndFreq)
        {
            var parts = new List<float[]>();
            for (int i = 0; i < atAndFreq.Length; i += 2) parts.Add(Delay(Pluck(r, atAndFreq[i + 1], ring, amp), atAndFreq[i], 0));
            return Add(parts.ToArray());
        }

        static float[] Tone(float f, float ring, float amp)
        {
            float[] o = new float[N(ring * 2.5f)];
            for (int i = 0; i < o.Length; i++) { float t = (float)i / Rate; o[i] = amp * Math.Min(1, t / 0.003f) * (float)(Math.Exp(-t / (ring * 0.45f)) * (Math.Sin(2 * Math.PI * f * t) + 0.35 * Math.Sin(4 * Math.PI * f * t))); }
            return FadeOut(o, 0.05f);
        }

        // 葦笛（パンの笛）: 息の音が混ざった丸い音。to へ向かって音程が動く
        static float[] Pipe(Random r, float from, float to, float dur, float amp)
        {
            float[] o = new float[N(dur)];
            Biquad bp = new Biquad(); bp.SetBandpass(from * 2, 1.5f);
            double ph = 0;
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate, u = (float)i / o.Length;
                double f = from + (to - from) * u;
                f *= 1 + 0.008 * Math.Sin(2 * Math.PI * 5.5 * t) - 0.03 * Math.Exp(-t / 0.015);
                ph += 2 * Math.PI * f / Rate;
                float env = Math.Min(1, t / 0.025f) * Math.Min(1, (dur - t) / 0.05f);
                float breath = bp.Process((float)(r.NextDouble() * 2 - 1)) * (0.25f + 0.9f * (float)Math.Exp(-t / 0.02f));
                o[i] = amp * env * ((float)(Math.Sin(ph) + 0.12 * Math.Sin(3 * ph)) + breath);
            }
            return o;
        }

        // 音程が動く口笛のような音（落ちる音に使う）
        static float[] Glide(float from, float to, float dur, float amp)
        {
            float[] o = new float[N(dur)];
            double ph = 0;
            for (int i = 0; i < o.Length; i++)
            {
                float u = (float)i / o.Length, t = (float)i / Rate;
                ph += 2 * Math.PI * from * Math.Pow(to / from, u) / Rate;
                o[i] = amp * Math.Min(1, t / 0.03f) * Math.Min(1, (dur - t) / 0.06f) * (float)Math.Sin(ph);
            }
            return o;
        }

        // 帯を絞った短いノイズの粒（かじる・小石・足音）
        static float[] Grit(Random r, float dur, float freq, float q, float decay, float amp)
        {
            float[] o = new float[N(dur)];
            Biquad bp = new Biquad(); bp.SetBandpass(freq, q);
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate;
                o[i] = amp * 2.5f * Math.Min(1, t / 0.002f) * (float)Math.Exp(-t / decay) * bp.Process((float)(r.NextDouble() * 2 - 1));
            }
            return o;
        }

        static float[] Rocks(Random r, float dur, int count, float amp)   // がらがら
        {
            var parts = new List<float[]> { NoiseBurst(r, dur, dur * 0.35f, 500, amp * 0.7f) };
            for (int i = 0; i < count; i++)
            {
                float u = (float)i / count, at = dur * 0.75f * u * (0.8f + 0.4f * (float)r.NextDouble());
                parts.Add(Delay(Grit(r, 0.07f, 500 + 1500 * (float)r.NextDouble(), 2.5f, 0.014f, amp * (1 - 0.6f * u) * (0.6f + 0.6f * (float)r.NextDouble())), at, dur));
                if (i % 3 == 0) parts.Add(Delay(Thump(0.09f, 190, 90, 0.03f, amp * 0.5f * (1 - 0.5f * u)), at, dur));
            }
            return Add(parts.ToArray());
        }

        static float[] Steps(Random r, bool down)
        {
            var parts = new List<float[]>();
            for (int i = 0; i < 4; i++)
            {
                float k = down ? 1 - 0.12f * i : 0.72f + 0.12f * i, a = down ? 1 - 0.16f * i : 0.55f + 0.15f * i;
                parts.Add(Delay(Add(Thump(0.12f, 170 * k, 85 * k, 0.03f, 0.55f * a), Grit(r, 0.07f, 1500 * k, 1.0f, 0.014f, 0.6f * a)), 0.15f * i, 0));
            }
            return Add(parts.ToArray());
        }

        // decay 秒で消えていく1つの高さの響き。1つずつ Sin・Exp を計算すると、鎖のように数百本重ねる音でブラウザ版が引っかかるので、
        // 前の値を少し回して縮める計算にしている
        static void Ringing(float[] o, int off, int len, double freq, double phase, double decay, float amp, float attack)
        {
            double w = 2 * Math.PI * freq / Rate, shrink = Math.Exp(-1 / (decay * Rate));
            double c = Math.Cos(w) * shrink, q = Math.Sin(w) * shrink, x = Math.Cos(phase), y = Math.Sin(phase);
            int rise = (int)(attack * Rate) + 1;
            for (int i = 0; i < len; i++)
            {
                o[off + i] += amp * (float)y * (i < rise ? Math.Min(1f, i / (attack * Rate)) : 1f);
                double nx = x * c - y * q;
                y = y * c + x * q;
                x = nx;
            }
        }

        // 割り切れない倍音をたくさん持つ金属の打音。高い倍音ほど早く消える
        static void Strike(float[] o, Random r, float at, float f0, float[] ratio, float ring, float amp)
        {
            int off = N(at);
            for (int k = 0; k < ratio.Length; k++)
            {
                double f = f0 * ratio[k] * (1 + (r.NextDouble() - 0.5) * 0.02); if (f > 17000) continue;
                double ph = r.NextDouble() * 6.28; float a = amp * (0.5f + 0.5f * (float)r.NextDouble()) / (float)Math.Pow(k + 1, 0.55), d = ring / (1 + 0.45f * k);
                Ringing(o, off, Math.Min(o.Length - off, N(d * 6)), f, ph, d, a, 0.0006f);
            }
        }

        static readonly float[] RingModes = { 1f, 1.59f, 2.14f, 2.65f, 3.41f, 4.2f, 5.13f };          // 鎖の小さな輪の倍音

        static float[] FadeOut(float[] w, float sec) { int n = Math.Min(w.Length, N(sec)); for (int i = 0; i < n; i++) w[w.Length - 1 - i] *= (float)i / n; return w; }

        // 鎖の輪がたくさん触れ合う「ジャラッ」
        static float[] Chain(Random r, float dur, int count, float amp)
        {
            float[] o = new float[N(dur)];
            for (int i = 0; i < count; i++)
            {
                float u = (float)i / count, at = dur * 0.62f * u * u + 0.012f * (float)r.NextDouble();     // はじめに集まり、だんだんまばら
                Strike(o, r, at, 1300 + 2300 * (float)r.NextDouble(), RingModes, 0.03f + 0.07f * (float)r.NextDouble(), amp * (1 - 0.75f * u) * (0.4f + 0.6f * (float)r.NextDouble()));
            }
            Biquad bp = new Biquad(); bp.SetBandpass(5200, 0.8f);                                        // 輪どうしがこすれる音
            for (int i = 0; i < o.Length; i++) { float t = (float)i / Rate; o[i] += amp * 0.9f * (float)Math.Exp(-t / 0.09f) * bp.Process((float)(r.NextDouble() * 2 - 1)); }
            return FadeOut(o, 0.05f);
        }

        // 鉄琴: 板の倍音は 1 : 2.76 : 5.40。撥の当たる「コッ」をほんの少し
        static void Bar(float[] o, Random r, float at, float f, float ring, float amp)
        {
            int off = N(at); float[] ra = { 1f, 2.756f, 5.404f }, am = { 1f, 0.32f, 0.14f }, de = { 1f, 0.28f, 0.1f };
            for (int k = 0; k < 3; k++)
            {
                if (f * ra[k] > 19000) continue;
                Ringing(o, off, o.Length - off, f * ra[k], 0, ring * de[k], amp * am[k], 0.0008f);
            }
            for (int i = 0; i < N(0.003f) && off + i < o.Length; i++) o[off + i] += amp * 0.25f * (float)(r.NextDouble() * 2 - 1);
        }

        static float[] Bars(Random r, float dur, float ring, float amp, params float[] atAndFreq)
        {
            float[] o = new float[N(dur)];
            for (int i = 0; i < atAndFreq.Length; i += 2) Bar(o, r, atAndFreq[i], atAndFreq[i + 1], ring, amp);
            return FadeOut(o, 0.15f);
        }

        // 口を閉じてかむ「モグ」。こもった音が「モ」で開きかけ、「グ」で閉じる。voice は鼻に抜ける声の量
        static float[] Mogu(Random r, float dur, float f0, float amp, float voice)
        {
            float[] o = new float[N(dur)]; Biquad lo = new Biquad(), hi = new Biquad(), v = new Biquad(); double ph = 0; float grain = 1, g = 1;
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate, u = t / dur;
                float mo = Bump(u, 0.24f, 0.24f), gu = Bump(u, 0.68f, 0.17f), env = mo + 0.8f * gu;
                if (i % 64 == 0) { lo.SetBandpass(300 + 260 * mo + 60 * gu, 1.6f); hi.SetBandpass(620 + 500 * mo, 2.2f); v.SetBandpass(260 + 330 * mo, 2.5f); }
                if (i % 420 == 0) grain = 0.45f + 1.1f * (float)r.NextDouble();       // かみつぶす、むらのある感じ
                g += 0.01f * (grain - g);
                float n = (float)(r.NextDouble() * 2 - 1);
                ph += f0 * (1 + 0.10 * mo - 0.12 * gu) / Rate; float saw = (float)(2 * (ph - Math.Floor(ph)) - 1);
                o[i] = amp * env * (g * (4.2f * lo.Process(n) + 1.5f * hi.Process(n)) + voice * 2.2f * v.Process(saw)) * Math.Min(1, u * 20) * Math.Min(1, (1 - u) * 12);
            }
            return o;
        }

        static float[] Chew(Random r, float amp, float voice)
        {
            var p = new List<float[]>(); float[] at = { 0, 0.27f, 0.55f, 0.84f }, k = { 1f, 0.92f, 0.96f, 0.8f };
            for (int i = 0; i < 4; i++) { p.Add(Delay(Add(Mogu(r, 0.25f, 118 * k[i], amp * (1 - 0.1f * i), voice), Delay(Thump(0.09f, 170 * k[i], 95, 0.025f, amp * 0.35f), 0.15f, 0)), at[i], 0)); }
            return Muffle(Add(p.ToArray()), 750, 1.7f);     // 口を閉じているので、高い音はこもって聞こえない
        }

        static float[] Muffle(float[] w, float cutoff, float gain)
        {
            float k = (float)(1 - Math.Exp(-2 * Math.PI * cutoff / Rate)), a = 0, b = 0, c = 0;
            for (int i = 0; i < w.Length; i++) { a += k * (w[i] - a); b += k * (a - b); c += k * (b - c); w[i] = c * gain; }
            return w;
        }

        // ポーションを飲む「ゴクッ」: のどが鳴る低い「ゴ」 → 少し間 → のどが閉じて跳ねる「ク」→ 小さな水の音。st は全体を何倍にのばすか
        static float[] Gulp(Random r, float st, float amp, float throat, float water)
        {
            float[] o = new float[N(0.27f * st)];
            // ゴ: 低い声の成分を「オ」の響き（450・850Hz）に通し、音程を下げる
            Biquad f1 = new Biquad(), f2 = new Biquad(); f1.SetBandpass(430, 3f); f2.SetBandpass(830, 4f); double ph = 0, pb = 0;
            int go = N(0.095f * st);
            for (int i = 0; i < go; i++)
            {
                float t = (float)i / Rate, u = (float)i / go;
                ph += (165 - 60 * u) / Rate; pb += 2 * Math.PI * (210 - 95 * u) / Rate;
                float saw = (float)(2 * (ph - Math.Floor(ph)) - 1), env = Math.Min(1, t / 0.005f) * (float)Math.Pow(1 - u, 0.8);
                o[i] += amp * env * (0.62f * (float)Math.Sin(pb) + throat * (2.4f * f1.Process(saw) + 1.2f * f2.Process(saw)));
            }
            // ク: 短い破裂（1100Hz 付近）と、すばやく上がって切れる音
            Biquad bk = new Biquad(); bk.SetBandpass(1150, 2f); int at = N(0.118f * st); double pk = 0;
            for (int i = 0; i < N(0.075f); i++)
            {
                float t = (float)i / Rate;
                pk += 2 * Math.PI * (270 + 330 * (1 - Math.Exp(-t / 0.018))) / Rate;
                o[at + i] += amp * (1.9f * (float)Math.Exp(-t / 0.007f) * bk.Process((float)(r.NextDouble() * 2 - 1))
                           + 0.75f * Math.Min(1, t / 0.002f) * Math.Min(1, (0.075f - t) / 0.015f) * (float)(Math.Exp(-t / 0.022) * (Math.Sin(pk) + 0.3 * Math.Sin(2 * pk))));
            }
            if (water > 0) for (int b = 0; b < 4; b++) Bubble(o, 0.118f * st + 0.012f + 0.028f * st * b + 0.01f * (float)r.NextDouble(), (620 + 420 * (float)r.NextDouble()), water * (1 - 0.18f * b), 0.035f);
            return o;
        }

        // カリュブディスの渦: 水が速さを増しながら回り、泡が沈んでいく
        static float[] Swirl(Random r)
        {
            float[] w = Add(Whoosh(r, 1.1f, 350, 1100, 0.5f), Whoosh(r, 1.1f, 900, 300, 0.35f));
            for (int i = 0; i < w.Length; i++)
            {
                float t = (float)i / Rate;
                w[i] *= 0.6f + 0.4f * (float)Math.Sin(2 * Math.PI * (3 + 5 * t) * t);
            }
            float[] b = new float[N(1.2f)];
            for (int k = 0; k < 6; k++) Bubble(b, 0.55f + 0.09f * k, 520 - 55 * k, 0.5f, 0.09f);
            return Add(w, b);
        }

        // center 秒を頂点、幅 width 秒のなだらかな山
        static float Bump(float t, float center, float width)
        {
            float x = (t - center) / width;
            return (float)Math.Exp(-x * x * 2);
        }

        // 2次の帯域通過フィルタ（RBJ）
        class Biquad
        {
            float b0, b1, b2, a1, a2, x1, x2, y1, y2;

            public void SetBandpass(float freq, float q)
            {
                double w = 2 * Math.PI * Math.Min(freq, Rate * 0.45) / Rate;
                double alpha = Math.Sin(w) / (2 * q), a0 = 1 + alpha;
                b0 = (float)(alpha / a0); b1 = 0; b2 = (float)(-alpha / a0);
                a1 = (float)(-2 * Math.Cos(w) / a0); a2 = (float)((1 - alpha) / a0);
            }

            public float Process(float x)
            {
                float y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                return y;
            }
        }
    }
}
