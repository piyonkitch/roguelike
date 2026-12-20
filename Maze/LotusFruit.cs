using System;
using System.Collections.Generic;

namespace Maze
{
    // ロートスの実（5階。原作『オデュッセイア』第9歌のロートパゴイの島）。記号は '%' で、食べ物と見分けがつかない。
    // 食べた者は故郷へ帰る気をなくし、その場に座り込む（原作では、仲間を泣く泣く引きずって船へ連れ戻し、縛りつけた）。
    //   Companion: 上を歩くと食べてしまい、LotusTurns ターン座り込む（Companion.lotusDazed）。Hero が隣に来ると連れ戻せる。
    //              座り込んだまま Hero が階を移ると、その階に置いていかれる（Logic.leaveDazedCompanions()）
    //   Hero: 拾うだけで食べない。u で食べると HP が全回復するが、その階で見た地図を忘れる
    //   ほかの者: 拾うと食べてなくなる（効き目はない）
    [Serializable]
    class LotusFruit : Entity
    {
        public const int LotusTurns = 15;

        public LotusFruit(MazeAlgo maze) : base(maze)
        {
            name = "ロートスの実";
            graph = graphOrig = '%';
            hit = hitmax = 1;
        }

        public override void pickup(Entity user)
        {
            if (user is Companion c)
            {
                c.lotusDazed = LotusTurns;
                Console.WriteLine("{0} は {1} を食べた。甘い…もう、帰らなくてもいい気がする…", user.name, name);
                Console.WriteLine("（{0} は座り込んでしまった。隣へ行けば連れ戻せる）", user.name);
                return;
            }
            if (user.isPartyMember)
            {
                user.itemlist.Add(new Item(this));
                if (!user.suppressConsole)
                {
                    Console.WriteLine("{0} は {1} を拾った", user.name, name);
                    Console.WriteLine("（甘い香りがする…食べると、帰りたくなくなりそうだ）");
                }
                return;
            }
            if (!user.suppressConsole) Console.WriteLine("{0} は {1} を食べた", user.name, name);
        }

        public override bool isUsable() { return true; }

        // Hero が食べる: HP は全回復するが、その階の地図を忘れる（Logic.newvision() が amnesia を見て消す）
        public override void use(Entity user)
        {
            CombatLog.SetUseEffect(user, UseEffect.Lotus, true);
            user.hit = user.hitmax;
            user.amnesia = true;
            Console.WriteLine("甘い…体の痛みが消えていく。…ここは、どこだったろう？");
        }
    }
}
