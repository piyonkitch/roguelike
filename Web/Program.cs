using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

namespace Maze.Web
{
    public static class Program
    {
        public static async System.Threading.Tasks.Task Main(string[] args)
        {
            var builder = WebAssemblyHostBuilder.CreateDefault(args);
            builder.RootComponents.Add<Game>("#app");
            await builder.Build().RunAsync();
        }
    }
}
