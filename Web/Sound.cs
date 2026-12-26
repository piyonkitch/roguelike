using System;
using System.IO;
using System.Runtime.InteropServices.JavaScript;

namespace Maze.Web
{
    // 効果音をブラウザで鳴らす。波形は Windows 版と同じ SoundFx が作り、game.js の playWav() が鳴らす
    static partial class Sound
    {
        [JSImport("globalThis.roguelike.playWav")]
        internal static partial void Play([JSMarshalAs<JSType.MemoryView>] Span<byte> wav);
        [JSImport("globalThis.roguelike.stopSound")]
        internal static partial void Stop();

        // 音は最初に使うときに合成するので、そこで絵が引っかからないよう、暇なときに1つずつ先に作っておく。
        // まだ残っていれば true
        static int warmed;
        internal static bool WarmOne()
        {
            Array all = Enum.GetValues(typeof(Sfx));
            if (warmed < all.Length) SoundFx.Get((Sfx)all.GetValue(warmed++));
            return warmed < all.Length;
        }
    }
}

namespace System.Media
{
    // SoundFx.cs が使う SoundPlayer の代わり
    class SoundPlayer
    {
        readonly byte[] wav;
        public SoundPlayer(MemoryStream s) { wav = s.ToArray(); }
        public void Play() { Maze.Web.Sound.Play(wav); }
        public void Stop() { Maze.Web.Sound.Stop(); }
    }
}
