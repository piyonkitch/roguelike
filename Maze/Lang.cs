using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Maze
{
    //
    // 画面に出す文の言語。日本語の文をそのまま鍵にして、翻訳の表（LangEn.cs など）から引く。
    // 訳がない文は日本語のまま出る。詳しい決まりは .claude/rules/lang.md
    //
    static class Lang
    {
        public sealed class Language
        {
            public string code, title;                  // code: 設定に書く名前（"ja"・"en"）、title: 選ぶところに出す名前
            public Dictionary<string, string> table;    // 日本語は null
        }

        public static readonly Language[] All =
        {
            new Language { code = "ja", title = "日本語" },
            new Language { code = "en", title = "English", table = LangEn.Table },
        };

        public static Language current = All[0];
        public static Action<string> onMissing = null;         // テスト用: 訳がない日本語の文が出たら呼ぶ

        // code の言語にする。知らない言語なら、日本語の環境（"ja-JP" など）以外は英語
        public static void Set(string code)
        {
            string head = (code ?? "").Split('-', '_')[0].ToLowerInvariant();
            current = All.FirstOrDefault(l => l.code == head) ?? All[1];
        }

        // 名前の組み立て方のうち、前後に言葉が付くもの。中の名前も訳す
        // （ゲームの中の名前は日本語のまま。絵の選び分けやセーブが名前を使うため、画面に出すときだけ訳す）
        static readonly string[] Composed =
        {
            "錆びた{0}", "「{0}」の{1}", "{0}の死体", "オデュッセウスの弓（矢{0}）", "デーモドコスの竪琴（あと{0}）",
        };

        // 文か名前を、今の言語にする。すでに訳した文を渡しても、そのまま返る
        public static string T(string s)
        {
            if (current.table == null || string.IsNullOrEmpty(s)) return s;
            string found;
            if (current.table.TryGetValue(s, out found)) return found;
            if (!s.Any(IsJapanese)) return s;
            foreach (string form in Composed)
            {
                string[] parts = Match(form, s);
                if (parts != null && current.table.TryGetValue(form, out found)) return string.Format(found, parts.Select(T).ToArray());
            }
            if (onMissing != null) onMissing(s);
            return s;
        }

        // {0} などの入った文を、今の言語にしてから値を入れる。値のうち、文字列（名前など）も訳す。
        // 英語などの訳では {0?turn|turns} と書くと、{0} が1かどうかで言葉を選ぶ
        public static string F(string format, params object[] args)
        {
            string f = T(format);
            if (args.Length == 0) return f;
            if (current.table != null)
                f = Plural.Replace(f, m => Convert.ToInt32(args[int.Parse(m.Groups[1].Value)]) == 1 ? m.Groups[2].Value : m.Groups[3].Value);
            return string.Format(f, args.Select(a => a is string ? T((string)a) : a).ToArray());
        }
        static readonly Regex Plural = new Regex(@"\{(\d+)\?([^|{}]*)\|([^{}]*)\}");

        // メッセージ欄に1行出す（Console.WriteLine の代わりに使う）
        public static void WriteLine(string format, params object[] args) { Console.WriteLine("{0}", F(format, args)); }

        static bool IsJapanese(char c) { return (c >= '\u3000' && c <= '\u30ff') || (c >= '\u4e00' && c <= '\u9fff') || (c >= '\uff00' && c <= '\uffef'); }

        // s が form（{0}・{1} を1つずつ含む）の形なら、そこに入っている言葉を返す
        static string[] Match(string form, string s)
        {
            string[] fix = form.Split(new[] { "{0}", "{1}" }, StringSplitOptions.None);
            if (!s.StartsWith(fix[0], StringComparison.Ordinal) || !s.EndsWith(fix[fix.Length - 1], StringComparison.Ordinal)) return null;
            int from = fix[0].Length, to = s.Length - fix[fix.Length - 1].Length;
            if (to <= from) return null;
            if (fix.Length == 2) return new[] { s.Substring(from, to - from) };
            int mid = s.IndexOf(fix[1], from, StringComparison.Ordinal);
            return mid < 0 ? null : new[] { s.Substring(from, mid - from), s.Substring(mid + fix[1].Length, to - mid - fix[1].Length) };
        }
    }
}
