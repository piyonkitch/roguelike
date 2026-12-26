using System.IO;
using System.Text;

namespace Maze.Web
{
    // Console への出力をためて、画面のメッセージ欄に出す（Windows 版の TextBoxWriter と同じ役目）
    class MessageLog : TextWriter
    {
        const int MaxChars = 20000;     // 長く遊んでも重くならないよう、古いほうから捨てる
        readonly StringBuilder text = new StringBuilder();

        public override Encoding Encoding { get { return Encoding.UTF8; } }
        public override void Write(char value) { if (value != '\r') text.Append(value); }
        public override void Write(string value) { if (value != null) foreach (char c in value) Write(c); }

        public override string ToString()
        {
            if (text.Length > MaxChars)
            {
                int cut = text.ToString().IndexOf('\n', text.Length - MaxChars / 2);
                if (cut >= 0) text.Remove(0, cut + 1);
            }
            return text.ToString();
        }
    }
}
