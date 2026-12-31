// 言語: このブラウザで選んだもの、なければアドレスの ?lang=en、なければブラウザの言語。C# の Lang.Set() と同じく、日本語でなければ英語
const pageLanguage = () => {
    let chosen = null;
    try { chosen = localStorage.getItem("roguelike.lang"); } catch { }
    return chosen || new URLSearchParams(location.search).get("lang") || navigator.language || "ja";
};
const isJapanese = /^ja\b/i.test(pageLanguage());
if (!isJapanese) {
    document.documentElement.lang = "en";
    document.title = "The Black-Figure Labyrinth";
    document.querySelector("#app .loading").textContent = "Loading…";
    document.getElementById("blazor-error-ui").innerHTML = 'Something went wrong and the game stopped. <a href="">Reload</a>';
}

// 読み込みの進み具合（「読み込み中… 45%」）。Blazor が出す数字はファイルの個数で数えるので、いちばん大きい1個を待つ間 95% ほどで止まって見える。
// ここでは届いた量で数える。返事の写しを読んで数えるだけで、中身には触らない
(() => {
    const TOTAL = 10.1e6;   // 公開版の全体の量（圧縮を解いた大きさ。だいたいでよい。超えても 99% で止める）
    const fetchFile = window.fetch;
    let got = 0;
    const count = async (copy, weight) => {
        for (const reader = copy.body.getReader(); ;) {
            const { done, value } = await reader.read(), line = document.querySelector("#app .loading");
            if (done || !line) return;
            got += value.length * weight;
            line.textContent = (isJapanese ? "読み込み中… " : "Loading… ") + Math.min(99, Math.floor(got / TOTAL * 100)) + "%";
        }
    };
    window.fetch = async (...args) => {
        // 中身の照合（integrity）を付けると、全部届くまで途中の量が見えない。大きい2個だけは照合を外す
        // （名前に中身から作った符号が入っているので、前の版と取り違えることはない）
        if (args[1] && args[1].integrity && /\/(dotnet\.native|System\.Private\.CoreLib)\.[^/]*\.wasm/.test(String(args[0].url || args[0])))
            args[1] = { ...args[1], integrity: "" };
        const answer = await fetchFile.apply(window, args);
        // フォントは圧縮があまり効かず、同じ大きさでも届くのに時間がかかるので、2倍に数える
        try { if (answer.ok && document.querySelector("#app .loading")) count(answer.clone(), answer.url.includes("/fonts/") ? 2 : 1).catch(() => { }); } catch { }
        return answer;
    };
})();

// キー入力とスクロールだけを受け持つ。ゲームの処理はすべて C# 側
window.roguelike = {
    listen(game) {
        const keys = new Set(["ArrowUp", "ArrowDown", "ArrowLeft", "ArrowRight", "Enter", "Escape", " ",
            ..."hjkl<>iudwWtT"]);
        document.addEventListener("keydown", e => {
            // Ctrl+R などブラウザの操作はそのまま通す
            if (e.ctrlKey || e.altKey || e.metaKey || e.isComposing || !keys.has(e.key)) return;
            // 確認の窓やメニューが出ているときの Enter・Space は、選んでいるボタンを押す
            if (e.target.closest && e.target.closest(".dialog button, .dialog a, .menu button") && (e.key === "Enter" || e.key === " ")) return;
            // 矢印でページが動いたり、Enter で最後に押したボタンがもう一度押されたりしないように止める
            e.preventDefault();
            game.invokeMethodAsync("OnKey", e.key);
        });
        this.holdKeys(game);
        // ブラウザは、キーかボタンを一度押すまで音を出させてくれないので、押すたびに wakeSound() で動かす。
        // 音の装置を作るのに0.2秒ほどかかるので、ふつうは開いたときに作っておく。Safari（iPhone のブラウザはすべて中身が Safari）
        // では、タップが済んだ合図（touchend・click）の中で作って動かさないと鳴らないことがあるので、最初のタップで作る
        if (!this.safari) this.makeSound();
        for (const type of this.safari ? ["touchend", "click", "keydown"] : ["keydown", "pointerdown", "pointerup", "click"])
            document.addEventListener(type, () => this.wakeSound(), true);
    },
    language() { return pageLanguage(); },
    setTitle(code, title) { document.documentElement.lang = code; document.title = title; },
    // セーブと設定の置き場所（このブラウザの中だけ）。使えない設定のブラウザでは null・false を返す
    read(name) { try { return localStorage.getItem("roguelike." + name); } catch { return null; } },
    write(name, text) { try { localStorage.setItem("roguelike." + name, text); return true; } catch { return false; } },

    // 効果音
    safari: "GestureEvent" in window,
    makeSound() {
        const Audio = window.AudioContext || window.webkitAudioContext;
        if (Audio) this.audio = new Audio();
    },
    // 音が止まっていれば動かす。Safari は画面のロックなどで "interrupted" にもするので、"running" 以外はすべて動かし直す
    wakeSound() {
        if (this.audio && this.audio.state === "running") { this.wokeAt = 0; return; }
        const now = performance.now();
        if (this.safari && (!this.audio || (this.wokeAt && now - this.wokeAt > 1000))) {
            // 前に動かそうとしてから1秒たっても動いていなければ、作り直す
            if (this.audio) this.audio.close().catch(() => { });
            this.playing = null;
            this.makeSound();
            this.wokeAt = 0;
        }
        if (!this.audio) return;
        if (!this.wokeAt) this.wokeAt = now;
        this.audio.resume().catch(() => { });
        if (this.safari) {      // 無音を1つ鳴らして、音を出す許しを確実にもらう
            const none = this.audio.createBufferSource();
            none.buffer = this.audio.createBuffer(1, 1, 22050);
            none.connect(this.audio.destination);
            none.start();
        }
    },
    // C# から: WAV（16bit・モノラル）を鳴らす。前の音は止める
    playWav(wav) {
        if (!this.audio) return;
        const bytes = wav.slice(), view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
        const n = (bytes.byteLength - 44) >> 1;
        if (n <= 0) return;
        const sound = this.audio.createBuffer(1, n, view.getUint32(24, true)), data = sound.getChannelData(0);
        for (let i = 0; i < n; i++) data[i] = view.getInt16(44 + i * 2, true) / 32768;
        this.stopSound();
        this.playing = this.audio.createBufferSource();
        this.playing.buffer = sound;
        this.playing.connect(this.audio.destination);
        this.playing.start();
    },
    stopSound() {
        if (this.playing) this.playing.stop();
        this.playing = null;
    },
    // data-alt のあるキー（w・t）: 長押しか、押したまま上へずらすと大文字が浮き出る。そこで離すと大文字、
    // 上へずらさずに離すと何もしない（押し間違いで1ターン使わないため）。短く押したときは普通のクリック
    holdKeys(game) {
        let key = null, timer = 0, blockUntil = 0;
        const hold = () => key.classList.add("held");
        const end = () => { clearTimeout(timer); key.classList.remove("held", "on"); key = null; };
        document.addEventListener("pointerdown", e => {
            const k = e.target.closest && e.target.closest(".keys [data-alt]");
            blockUntil = 0;
            if (!k || key || e.button !== 0) return;
            key = k;
            key.setPointerCapture(e.pointerId);
            timer = setTimeout(hold, 350);
        });
        document.addEventListener("pointermove", e => {
            if (!key) return;
            const r = key.getBoundingClientRect();
            const above = e.clientY < r.top && Math.abs(e.clientX - (r.left + r.right) / 2) < 40;
            if (above) { clearTimeout(timer); hold(); }
            key.classList.toggle("on", above);
        });
        document.addEventListener("pointerup", () => {
            if (!key) return;
            const alt = key.classList.contains("on") ? key.dataset.alt : null;
            if (key.classList.contains("held")) blockUntil = performance.now() + 400;   // このあとに来るクリックは捨てる
            end();
            if (alt) game.invokeMethodAsync("OnKey", alt);
        });
        document.addEventListener("pointercancel", () => { if (key) end(); });
        document.addEventListener("contextmenu", e => { if (e.target.closest && e.target.closest(".keys [data-alt]")) e.preventDefault(); });
        window.addEventListener("click", e => {
            if (performance.now() < blockUntil) { blockUntil = 0; e.stopImmediatePropagation(); e.preventDefault(); }
        }, true);
    },
    // 戦闘ビュー: 約33ミリ秒ごとに C# に1コマ描かせる。裏のタブでは requestAnimationFrame が止まるので描かない
    startBattle(game) {
        let last = 0;
        const warm = () => { if (game.invokeMethod("WarmSound")) setTimeout(warm, 250); };
        setTimeout(warm, 1000);
        const step = now => {
            requestAnimationFrame(step);
            if (now - last < 30) return;
            last = now;
            game.invokeMethod("DrawBattle", window.devicePixelRatio || 1);
        };
        requestAnimationFrame(step);
    },
    // C# から: 描いた画素を canvas に出す
    showFrame(pixels, w, h) {
        const canvas = document.getElementById("battle");
        if (!canvas) return;
        if (canvas.width !== w || canvas.height !== h) { canvas.width = w; canvas.height = h; }
        canvas.getContext("2d").putImageData(new ImageData(new Uint8ClampedArray(pixels.slice().buffer), w, h), 0, 0);
    },
    // showSelected: 持ち物の一覧で、選んだ物が見える所まで一覧だけを送る（scrollIntoView はページまで動かすことがある）
    scrollLog(showSelected) {
        const log = document.getElementById("log");
        if (log) log.scrollTop = log.scrollHeight;
        const item = showSelected && document.querySelector(".bag .on");
        if (!item) return;
        const bag = item.parentElement, top = item.offsetTop, bottom = top + item.offsetHeight;
        if (top < bag.scrollTop) bag.scrollTop = item.previousElementSibling ? top : 0;
        else if (bottom > bag.scrollTop + bag.clientHeight) bag.scrollTop = bottom - bag.clientHeight;
    },
    reload() { location.reload(); }
};
