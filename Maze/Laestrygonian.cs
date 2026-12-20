using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Maze
{
    // ライストリュゴネス（人食いの巨人族。原作『オデュッセイア』第10歌。崖の上から港の船へ岩を投げつけ、船団をほとんど沈めた）。
    // 6階の海峡の手前（Hero の側）に2体。地図の記号は 'H'（灰緑）。
    // 巨人なので、装備しないこと・巨人の追いかけ方（giantStep()）・戦闘ビューの重い攻撃音と倒れ方はキュクロプスから受け継ぐ。
    //   岩: 8方向・RockRange マス先まで（壁で止まる。Spider.RayCells()）のパーティーメンバーへ投げる。当たる確率 RockChance%、
    //       ダメージは「RockDamage〜+1 − 鎧の固さの半分 − サファイアの結界」。投げたら次のターンは投げない（岩を拾い直す）
    //   隣のパーティーメンバーは殴る。群れ（仲間が攻撃されると集まってくる。原作で港に押し寄せた場面）
    [Serializable]
    class Laestrygonian : Cyclops
    {
        public const int RockRange = 3;
        public const int RockChance = 35;
        public const int RockDamage = 3;
        int reload;

        public Laestrygonian(MazeAlgo maze) : base(maze)
        {
            name = "Laestrygonian";
            graph = graphOrig = 'H';
            hit = hitmax = 10;
            strength = strengthmax = 5;
            toughness = 2;
        }

        public override Color mapColor { get { return Color.DarkSeaGreen; } }
        public override bool isPeaceful { get { return false; } }   // キュクロプスと違い、最初から襲ってくる
        public override bool isPackAnimal { get { return true; } }

        static bool Targetable(Entity e)
        {
            return e.isPartyMember && e.hit > 0 && !e.isInvisible && !(e is Companion c && c.isInactive);
        }

        protected override void doMove(MazeAlgo maze, List<Entity> entitylist, Entity target)
        {
            if (reload > 0) reload--;

            // 隣のパーティーメンバーは殴る
            foreach (Entity e in entitylist)
            {
                if (!Targetable(e) || Math.Abs(e.xpos - xpos) + Math.Abs(e.ypos - ypos) != 1) continue;
                manualmove(e.xpos > xpos ? "→" : e.xpos < xpos ? "←" : e.ypos > ypos ? "↓" : "↑", maze, entitylist);
                return;
            }

            // 岩を投げる: 届くところの一番近いパーティーメンバーへ
            if (reload <= 0)
            {
                var cells = new HashSet<int>(Spider.RayCells(maze, xpos, ypos, RockRange).Select(c => c[0] * Constant.NGRID + c[1]));
                Entity victim = entitylist.Where(e => Targetable(e) && cells.Contains(e.xpos * Constant.NGRID + e.ypos))
                                          .OrderBy(e => Math.Max(Math.Abs(e.xpos - xpos), Math.Abs(e.ypos - ypos)))
                                          .FirstOrDefault();
                if (victim != null)
                {
                    reload = 2;   // 次のターンの最初に1減るので、2 にしておくと次のターンは投げない
                    throwRock(victim);
                    return;
                }
            }

            // 追いかける（仲間を攻撃した相手がいればそちらへ）
            Entity chase = target;
            if (rallyTurns > 0)
            {
                rallyTurns--;
                if (rallyTarget != null && rallyTarget.hit > 0 && entitylist.Contains(rallyTarget) && !rallyTarget.isInvisible) chase = rallyTarget;
            }
            giantStep(maze, entitylist, chase);
        }

        void throwRock(Entity victim)
        {
            if (Rnd.Next(100) >= RockChance)
            {
                Console.WriteLine("{0} の投げた岩は {1} をそれた", name, victim.name);
                CombatLog.Add(this, victim, CombatKind.Rock, 0);
                return;
            }
            int damage = RockDamage + Rnd.Next(2) - victim.getToughness() / 2 - victim.getGemBarrier();
            if (damage <= 0)
            {
                Console.WriteLine("{0} の投げた岩が {1} に当たったが、はね返った", name, victim.name);
                CombatLog.Add(this, victim, CombatKind.Rock, 0);
                return;
            }
            victim.hit -= damage;
            Console.WriteLine("{0} の投げた岩が {1} に当たった！（{2} のダメージ）", name, victim.name, damage);
            CombatLog.Add(this, victim, CombatKind.Rock, damage);
            if (victim.hit <= 0)
            {
                Console.WriteLine("{0} は岩の下敷きになった", victim.name);
                victim.becomeCorpse();
            }
        }
    }
}
