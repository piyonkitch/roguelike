# 黒絵の迷宮

| 遊び方 | 始め方 |
|---|---|
| **ブラウザ版** | **▶ [ブラウザで遊ぶ](https://piyonkitch.github.io/roguelike/) / [Play in English](https://piyonkitch.github.io/roguelike/?lang=en)**<br>インストール不要。PC（Chrome・Edge）と iPhone（Safari） |
| **Windows 版**（C# Windows Forms） | Visual Studio で `roguelike.sln` を開いてビルドする |

ゲームの中身は同じです。セーブは共通ではありません。日本語と英語で遊べます（ブラウザ版は右上の ☰、Windows 版は「表示」メニューで切り替え）。

ギリシャの壺絵で描いたローグライクゲーム。迷宮を下り、オデュッセウスの海を越えて、冥府の予言者テイレシアスに会いに行く。

A roguelike drawn in the style of Greek black-figure vase painting, written in C#.
Playable in the browser and as a Windows Forms app, in English and Japanese. Both share the same game code.

- `Maze/` : Windows version (Windows Forms, .NET Framework 4.8). Open `roguelike.sln` in Visual Studio.
- `Web/` : browser version (Blazor WebAssembly, .NET 10). Run `dotnet run --urls http://localhost:5199` in this folder.
