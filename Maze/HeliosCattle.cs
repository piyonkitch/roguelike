using System;
using System.Collections.Generic;
using System.Drawing;

namespace Maze
{
    // 太陽神ヘリオスの牛（原作『オデュッセイア』第12歌。トリナキエの島で、食べるなと言われた牛を、
    // オデュッセウスが眠っている間に飢えた仲間が食べ、ゼウスの雷で船ごと沈められた）。
    // 6階の海峡の向こう（下り階段の側）に3頭。地図の記号は 'q'（金色）。
    //   戦わず、生き物のいるマスに入らずにぶらぶら歩く。Companion はふだん攻撃しない（isPeaceful）。敵も攻撃しない
    //   Hero が初めてぶつかったときは手を止めて知らせる（warned。Logic.heroStep()）。もう一度ぶつかると攻撃する
    //   倒すと、肉（死体）は食べると HP +MeatHeal。かわりに、倒した者に数ターン後ゼウスの雷が落ちる（Logic.updateHeliosWrath()）
    //   HP が 1/3 以下で Potion を持たない Companion は、Hero が離れていると隣の牛を狩ってしまう（Companion.doMove()）
    [Serializable]
    class HeliosCattle : Entity
    {
        public const int MeatHeal = 3;
        public bool warned;         // Hero に一度ぶつかられて、知らせた
        public Entity killer;       // 最後に攻撃した者（倒れたとき、この者に雷が落ちる）
        public bool wrathCounted;   // 倒されたことを Logic が数えた
        Random rnd = Rng.Create();

        public HeliosCattle(MazeAlgo maze) : base(maze)
        {
            name = "Cattle of Helios";
            graph = graphOrig = 'q';
            hit = hitmax = 6;
            strength = strengthmax = 0;
            toughness = 1;
            levitation = true;      // 物は拾わない
        }

        public override Color mapColor { get { return Color.Gold; } }
        public override bool isPeaceful { get { return hit > 0; } }

        public override void beat(Entity attacker)
        {
            killer = attacker;
        }

        // 肉: ふつうの死体（HP +1）より栄養がある
        public override void pickup(Entity user)
        {
            if (graph != '%') return;
            user.hit = Math.Min(user.hitmax, user.hit + MeatHeal);
            if (!user.suppressConsole) Console.WriteLine("{0} は太陽神の牛の肉を食べた（HP +{1}）", user.name, MeatHeal);
        }

        protected override void doMove(MazeAlgo maze, List<Entity> entitylist, Entity target)
        {
            if (rnd.Next(2) != 0) return;   // のんびり歩く
            string dir = "←→↑↓"[rnd.Next(4)].ToString();
            int nx = xpos + (dir == "→" ? 1 : dir == "←" ? -1 : 0), ny = ypos + (dir == "↓" ? 1 : dir == "↑" ? -1 : 0);
            if (nx < 0 || ny < 0 || nx >= Constant.NGRID || ny >= Constant.NGRID || maze.isWall(nx, ny) || maze.isPit(nx, ny)) return;
            foreach (Entity e in entitylist)
                if (e.xpos == nx && e.ypos == ny && e.hit > 0 && (char.IsLetter(e.graph) || e.graph == '@' || e.graph == '&')) return;
            manualmove(dir, maze, entitylist);
        }
    }
}
