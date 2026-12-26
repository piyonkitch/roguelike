using System;
using System.Net.Http;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

namespace Maze.Web
{
    public static class Program
    {
        public static async System.Threading.Tasks.Task Main(string[] args)
        {
            var builder = WebAssemblyHostBuilder.CreateDefault(args);
            builder.RootComponents.Add<Game>("#app");
            // 戦闘ビューの文字のフォント。ブラウザの中では PC のフォントを使えないので、一緒に配る
            using (var http = new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) })
            using (var data = SkiaSharp.SKData.CreateCopy(await http.GetByteArrayAsync("fonts/NotoSansJP-Bold-subset.ttf")))
                System.Drawing.Sk.Face = VaseArt.LetterFace = SkiaSharp.SKTypeface.FromData(data);
            SoundFx.silentForTest = true;       // 効果音は次の段階で作る
            await builder.Build().RunAsync();
        }
    }
}
