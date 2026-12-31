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
using System.Collections.Generic;

namespace Maze
{
    //
    // 戦闘ビューに出す場面の記録。ゲームの中身（Entity・Logic）から呼ばれるので、画面の部品には頼らない（ブラウザ版と共用）
    //
    enum CombatKind
    {
        Hit,        // 近接ヒット
        Crit,       // クリティカルヒット
        Miss,       // はじき返された
        Barrier,    // サファイアの結界に阻まれた
        Pass,       // すり抜けた（Shade）
        Magic,      // Companion の魔法
        Breath,     // Dragon の炎
        Freeze,     // Ice Jelly の凍結
        Charm,      // Siren の魅了
        Polymorph,  // Circe の豚化
        Frostbite,  // 凍傷（Ice Jelly に凍らされている間に HP が減る。attacker は凍らせた Ice Jelly）
        Petrify,    // ゴルゴンの首の視線。damage は石化の段階（1 は石になりかけ、3 で石になった）
        Web,        // 大蜘蛛の糸（2ターン動けなくなる）
        AcidSpit,   // Acid Blob の酸（damage 1 なら鎧が錆びた）
        Rock,       // ライストリュゴネスの投げた岩（damage 0 ならそれた・はね返った）
        Arrow,      // Hero の弓（damage 0 ならはね返された）
        Stool,      // アンティノオスが投げた足台
        Meet,       // Teiresias との対面（クエスト完了）
        // ここから下は戦闘以外の場面
        Pickup,     // 物を拾う（死体を食べる・金貨を拾うを含む）
        Use,        // Potion を飲む・Scroll を読む
        Fall,       // 落とし穴・カリュブディスに落ちる
        Dig,        // Dwarf の壁掘り
        Talk,       // Satyr のあいさつ・Silenos の依頼
        Give,       // Silenos に Kerkis を渡す
        Embed,      // 祭壇に宝石を嵌め込む
        GemsComplete, // 4つの祭壇に宝石が揃った
        Wave,       // ポセイドンの怒りの大波に押し流された（damage は押されたマス数。正なら右へ）
        Lightning,  // 太陽神の牛を倒した者に落ちたゼウスの雷（damage はダメージ）
        Raft,       // 筏の材料を浜に置く（damage は木材の数、sail は帆布があるか、success なら完成）
        Feast,      // 9階の宴（attacker は王妃。パーティーが全快する）
        Discus,     // 9階の円盤投げ（damage は体を回した回数、far は飛んだ距離で -1 なら回しただけ、success が false なら足が円から出た）
        Voyage,     // 9階から10階への船旅（success なら、帰りの船が石に変わる）
        AxeShot,    // 10階の弓の競技（12本の斧の穴を射通す）
        Reunion,    // 10階の再会（attacker は妻、text は台詞）
        Sound,      // 絵がなく、音だけ鳴らす（階段・Hero の最大 HP が増えた）
    }

    // Potion・Scroll の効果（戦闘ビューの演出の種類）
    enum UseEffect { None, Healing, Poison, GainStrength, LoseStrength, Amnesia, Identify, EnchantWeapon, EnchantArmor, ProtectWeapon, ProtectArmor, Sleep, Lotus, Ambrosia, Lyre }

    // Dwarf の壁掘りの段階
    enum DigStage { Knock, Break, Gold }

    class CombatEvent
    {
        public Entity attacker;     // 攻撃した者（戦闘以外の場面では、その場面の主役）
        public Entity defender;     // 攻撃された者（戦闘以外では相手。いなければ null）
        public CombatKind kind;
        public int damage;          // ダメージ（Pickup では金貨の額、Give では報酬の金貨）
        public bool killed;         // この攻撃で defender が倒れた（Drain 時に判定）
        public Entity item;         // Pickup・Use・Give・Embed の対象の物
        public UseEffect effect;    // Use の効果（各効果の関数が SetUseEffect で記録する）
        public bool success = true; // Use・Embed が効いたか
        public string text;         // Talk の台詞
        public List<Entity> crew;   // Wave: 同じ筏に乗っている者（8階。先頭は attacker）
        public int floor;           // Fall: 落ちる前の階
        public bool charybdis;      // Fall: カリュブディスの渦か
        public DigStage dig;        // Dig の段階
        public Sfx sound;           // Sound の音
        public int hurt;            // Wave: 受けたダメージ（8階の筏）
        public bool rock;           // Wave: 岩に叩きつけられたか
        public bool sail;           // Raft: 帆布があるか
        public int far;             // Discus: 飛んだ距離（-1 なら体を回しただけ）
    }

    //
    // 戦闘イベントの記録先。Entity から Logic を参照せずに記録できるよう静的にしている。
    // セーブ対象外（Form の afterAction() で毎回 Drain される）
    //
    static class CombatLog
    {
        static readonly List<CombatEvent> events = new List<CombatEvent>();

        static void Push(CombatEvent ev)
        {
            if (events.Count >= 64) events.RemoveAt(0);
            ev.text = Lang.T(ev.text);
            events.Add(ev);
        }

        // 戦闘（と Teiresias との対面）か。これ以外は戦闘以外の場面
        public static bool IsCombat(CombatKind k) { return k <= CombatKind.Meet; }

        public static void Add(Entity attacker, Entity defender, CombatKind kind, int damage)
        {
            if (attacker == null || defender == null) return;
            Push(new CombatEvent { attacker = attacker, defender = defender, kind = kind, damage = damage });
        }

        public static void AddPickup(Entity who, Entity item)
        {
            Push(new CombatEvent { attacker = who, defender = item, item = item, kind = CombatKind.Pickup, damage = (item is Gold) ? item.hit : 0 });
        }

        public static void AddUse(Entity user, Entity item)
        {
            Push(new CombatEvent { attacker = user, item = item, kind = CombatKind.Use });
        }

        // Potion・Scroll の効果の関数から呼ぶ。直前の AddUse に効果の種類と成否を書き込む
        public static void SetUseEffect(Entity user, UseEffect effect, bool success)
        {
            for (int i = events.Count - 1; i >= 0; i--)
            {
                CombatEvent ev = events[i];
                if (ev.kind != CombatKind.Use || ev.attacker != user || ev.effect != UseEffect.None) continue;
                ev.effect = effect;
                ev.success = success;
                return;
            }
        }

        public static void AddFall(Entity who, int floor, bool charybdis)
        {
            Push(new CombatEvent { attacker = who, kind = CombatKind.Fall, floor = floor, charybdis = charybdis });
        }

        public static void AddWave(Entity who, int dx, int hurt = 0, bool rock = false, List<Entity> crew = null)
        {
            Push(new CombatEvent { attacker = who, kind = CombatKind.Wave, damage = dx, hurt = hurt, rock = rock, crew = crew });
        }

        public static void AddRaft(Entity who, int timber, bool sail, bool done)
        {
            Push(new CombatEvent { attacker = who, kind = CombatKind.Raft, damage = timber, sail = sail, success = done });
        }

        public static void AddLightning(Entity who, int damage)
        {
            Push(new CombatEvent { attacker = who, kind = CombatKind.Lightning, damage = damage });
        }

        public static void AddDig(Entity dwarf, DigStage stage)
        {
            Push(new CombatEvent { attacker = dwarf, kind = CombatKind.Dig, dig = stage });
        }

        // gold は、話を聞いて手に入った金貨（9階の歌い手の歌）
        public static void AddTalk(Entity speaker, Entity listener, string text, int gold = 0)
        {
            Push(new CombatEvent { attacker = speaker, defender = listener, kind = CombatKind.Talk, text = text, damage = gold });
        }

        public static void AddFeast(Entity host, Entity guest, string text)
        {
            Push(new CombatEvent { attacker = host, defender = guest, kind = CombatKind.Feast, text = text });
        }

        public static void AddDiscus(Entity who, int windups, int far, bool foul)
        {
            Push(new CombatEvent { attacker = who, kind = CombatKind.Discus, damage = windups, far = far, success = !foul });
        }

        public static void AddGive(Entity giver, Entity receiver, Entity item, int gold, bool thanks = false)
        {
            // thanks: 鍛冶屋の仕事（金属を打つ音）ではなく、お礼の品
            Push(new CombatEvent { attacker = giver, defender = receiver, item = item, damage = gold, success = thanks, kind = CombatKind.Give });
        }

        public static void AddEmbed(Entity who, Entity gem, Entity altar, bool success)
        {
            Push(new CombatEvent { attacker = who, defender = altar, item = gem, success = success, kind = CombatKind.Embed });
        }

        public static void AddGemsComplete(Entity hero)
        {
            Push(new CombatEvent { attacker = hero, kind = CombatKind.GemsComplete });
        }

        // wrath: ポセイドンの怒りで、帰りの船が石に変わる
        public static void AddVoyage(Entity hero, bool wrath)
        {
            Push(new CombatEvent { attacker = hero, kind = CombatKind.Voyage, success = wrath });
        }

        public static void AddAxeShot(Entity hero)
        {
            Push(new CombatEvent { attacker = hero, kind = CombatKind.AxeShot });
        }

        public static void AddStool(Entity who, Entity hero, string text)
        {
            Push(new CombatEvent { attacker = who, defender = hero, kind = CombatKind.Stool, damage = 1, text = text });
        }

        public static void AddReunion(Entity wife, Entity hero, string text)
        {
            Push(new CombatEvent { attacker = wife, defender = hero, kind = CombatKind.Reunion, text = text });
        }

        public static void AddSound(Sfx sound)
        {
            Push(new CombatEvent { kind = CombatKind.Sound, sound = sound });
        }

        public static List<CombatEvent> Drain()
        {
            List<CombatEvent> list = new List<CombatEvent>(events);
            events.Clear();
            // 各 defender の最後の戦闘イベントに撃破フラグを付ける
            HashSet<Entity> seen = new HashSet<Entity>();
            for (int i = list.Count - 1; i >= 0; i--)
            {
                CombatEvent ev = list[i];
                if (!IsCombat(ev.kind) || ev.kind == CombatKind.Meet || ev.defender == null) continue;
                if (seen.Contains(ev.defender)) continue;
                seen.Add(ev.defender);
                if (ev.defender.hit <= 0) ev.killed = true;
            }
            return list;
        }
    }
}
