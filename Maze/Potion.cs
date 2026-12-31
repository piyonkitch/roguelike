/*
Copyright(c) 2015, piyonkitch<kazuo.horikawa.ko@gmail.com>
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
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Diagnostics;

using System.Runtime.Serialization;
using System.Xml;

namespace Maze
{
//    delegate void Use(Entity e); // XXX Scroll で定義済み

    [Serializable]
    class Potion : Entity
    {
        public override string name             // name property ... potiondef で identified かどうか見て、nickname or realnameを返す 
        {
            get
            {
                bool identified = false;
                for (int i = 0; i < potiondef.Count(); i++)
                {
                    if (potiondef[i].realname == this.realname)
                    {
                        identified = potiondef[i].identified;
                        break;
                    }
                }
                return ((identified) ? realname : nickname);
            }
            // set は、なし
        }

        // 識別されていない時の名前（Green Potion など）。戦闘ビューで瓶の液体の色に使う
        public string appearance { get { return nickname; } }

        private Use myuse;                      // インスタンスごとの use() の実体をしまうところ
        private string nickname;                // 識別されていない時の名前
        private string realname;                // 識別済みの時の名前
        private Random rnd = Rng.Create();

        //
        // ポーションの諸元
        //
        private struct PotionDefine
        {
            public string nickname;
            public string realname;
            public Use myuse;
            public bool identified;
            public bool harmful;

            public PotionDefine (string nickname, Use myuse, string realname, bool harmful) {
                this.nickname = nickname;
                this.myuse     = myuse;
                this.realname  = realname;
                this.identified = false;
                this.harmful   = harmful;
            }
        };
        static PotionDefine[] potiondef = new PotionDefine[] {
                                       new PotionDefine("Green Potion",  useHealing,      "Healing Potion",       false),
                                       new PotionDefine("Red Potion",    usePoison,       "Poison Potion",        true),
                                       new PotionDefine("Gold Potion",   useGainStrength, "Gain Strength Potion", false),
                                       new PotionDefine("Black Potion",  useLoseStrength, "Lose Strength Potion", true),
                                       new PotionDefine("Purple Potion", useAmnesia,      "Amnesia Potion",       true),
                                   };

        // スタティックコンストラクタで、nickname をシャッフルしておく
        static Potion()
        {
            Random rnd = Rng.Create();
            for (int i = 0; i < potiondef.Count() * 3; i++)
            {
                int j = rnd.Next(potiondef.Count());
                int k = rnd.Next(potiondef.Count());
                if (j != k)
                {
                    string tmp = potiondef[j].nickname;
                    potiondef[j].nickname = potiondef[k].nickname;
                    potiondef[k].nickname = tmp;
                }
            } 
        }

        // Healing Potion を1つ作る（捕らわれた Satyr のお礼など）
        public static Potion CreateHealing(MazeAlgo maze) { return Create(maze, "Healing Potion"); }

        // 本当の名前を指定して1つ作る（9階の市の品など）
        public static Potion Create(MazeAlgo maze, string real)
        {
            PotionDefine d = potiondef.First(x => x.realname == real);
            return new Potion(maze, 1) { nickname = d.nickname, myuse = d.myuse, realname = d.realname };
        }

        public Potion(MazeAlgo maze, int floor)
            : base(maze)
        {
            graph = graphOrig = '!';

            int i;                      // potiondef の番号
            int r = rnd.Next(100);
            if (r < 40) i = 0;
            else if (r < 50) i = 1;
            else if (r < 70) i = 2;
            else if (r < 80) i = 3;
            else i = 4;

            nickname = potiondef[i].nickname;
            myuse    = potiondef[i].myuse;
            realname = potiondef[i].realname;
        }

        //
        // ここから薬の実装
        //
        static private void useHealing(Entity user)
        {
            CombatLog.SetUseEffect(user, UseEffect.Healing, true);
            Console.WriteLine("おいしい");
            user.hit = user.hitmax;
        }

        static private void usePoison(Entity user)
        {
            CombatLog.SetUseEffect(user, UseEffect.Poison, true);
            Console.WriteLine("おなかがいたい");
            user.hit--;
        }

        static private void useGainStrength(Entity user)
        {
            CombatLog.SetUseEffect(user, UseEffect.GainStrength, true);
            Console.WriteLine("力がみなぎる");
            if (user.strength < user.strengthmax)
            {
                user.strength = user.strengthmax;
            }
            else
            {
                user.strength = ++user.strengthmax;
            }
        }

        static private void useLoseStrength(Entity user)
        {
            CombatLog.SetUseEffect(user, UseEffect.LoseStrength, true);
            Console.WriteLine("脱力している");
            if (user.strength > 0) user.strength--;
        }

        static private void useAmnesia(Entity user)
        {
            CombatLog.SetUseEffect(user, UseEffect.Amnesia, true);
            Console.WriteLine("あれ？");
            user.amnesia = true;
            if (user is Companion companion)
                companion.clearFailedAltars();
        }

        //
        // Entity としての性質
        //
        public override bool isUsable()
        {
            return true;
        }

        public override void use(Entity e)
        {
            myuse(e);
            if (!isIdentified())
            {
                identify(e);        // 飲めば効果がわかる（Scroll と同じ。パーティーみんなに伝わる）
                Console.WriteLine("（{0} だとわかった）", realname);
            }
        }

        // 回復の Potion だとわかっているか（Companion は、HP が減るまで取っておく）
        internal bool isKnownHealing { get { return realname == "Healing Potion" && isIdentified(); } }

        public override void pickup(Entity user)
        {
            bool found = false;
            foreach (Item i in user.itemlist)
            {
                if (i.name == this.name)
                {
                    i.add();
                    found = true;
                    break;
                }
            }
            if (!found) user.itemlist.Add(new Item(this));

            if (!user.suppressConsole)
                Console.WriteLine("{0} は {1} を拾った", user.name, this.name);
        }

        //
        // セーブ・ロード: ラベル（nickname）と効果（realname）の対応、識別済みかどうかは static なのでセーブに入らない。
        // 起動のたびに並べ直されるため、ロード後に新しくできた物とセーブにあった物でラベルの意味が食い違わないよう、
        // SaveData に書き出して戻す（Logic.ctrlSave()・ctrlLoad()）。1つ1つの物は自分のラベルと本当の名前を持っている
        //
        internal string realName { get { return realname; } }
        internal string nickName { get { return nickname; } }

        // 本当の名前ごとに { 本当の名前, ラベル, 識別済みなら "1" } を返す
        internal static List<string[]> ExportDefs()
        {
            var list = new List<string[]>();
            foreach (var d in potiondef) list.Add(new[] { d.realname, d.nickname, d.identified ? "1" : "0" });
            return list;
        }

        internal static void ImportDefs(List<string[]> defs)
        {
            for (int i = 0; i < potiondef.Length; i++)
                foreach (string[] d in defs)
                    if (d.Length >= 3 && d[0] == potiondef[i].realname)
                    {
                        potiondef[i].nickname = d[1];
                        potiondef[i].identified = d[2] == "1";
                    }
        }

        // 古いセーブ（対応表がない）を読んだとき: セーブの中にある物から「このラベルはこの本当の名前」を拾い直して対応表を合わせる。
        // 物が1つもない種類には、余っているラベルを重ならないように割り当てる。識別済みかどうかは記録がないので未識別にする
        internal static void RebuildFrom(IEnumerable<Potion> items)
        {
            var known = new Dictionary<string, string>();
            foreach (Potion it in items)
                if (!known.ContainsKey(it.realname) && !known.ContainsValue(it.nickname)) known[it.realname] = it.nickname;
            var spare = new List<string>();
            foreach (var d in potiondef) if (!known.ContainsValue(d.nickname)) spare.Add(d.nickname);
            for (int i = 0; i < potiondef.Length; i++)
            {
                string nick;
                if (known.TryGetValue(potiondef[i].realname, out nick)) potiondef[i].nickname = nick;
                else { potiondef[i].nickname = spare[0]; spare.RemoveAt(0); }
                potiondef[i].identified = false;
            }
        }

        public override bool isIdentified()
        {
            for (int i = 0; i < potiondef.Count(); i++)
            {
                if (potiondef[i].realname == this.realname)
                {
                    return potiondef[i].identified;
                }
            }
            Debug.Assert(false, "should return before here");
            return false;
        }

        public override bool isHarmful()
        {
            if (!isIdentified()) return false;  // 未識別なら害か不明
            for (int i = 0; i < potiondef.Count(); i++)
            {
                if (potiondef[i].realname == this.realname)
                    return potiondef[i].harmful;
            }
            return false;
        }

        public override void identify(Entity user)              // potiondef[].identified = true にすることで、name プロパティが realname を返すようになる
        {
            for (int i = 0; i < potiondef.Count(); i++)
            {
                if (potiondef[i].realname == this.realname)
                {
                    potiondef[i].identified = true;
                    return;
                }
            }
            Debug.Assert(false, "should return before here"); ;
        }

    }
}
