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
        // 音の装置を作るのに0.2秒ほどかかるので、開いたときに作っておく。
        // ブラウザは、キーかボタンを一度押すまで音を出させてくれないので、動かすのは最初に押したとき
        const Audio = window.AudioContext || window.webkitAudioContext;
        if (Audio) this.audio = new Audio();
        for (const type of ["keydown", "pointerdown", "pointerup"]) document.addEventListener(type, () => this.wakeSound(), true);
    },
    // セーブと設定の置き場所（このブラウザの中だけ）。使えない設定のブラウザでは null・false を返す
    read(name) { try { return localStorage.getItem("roguelike." + name); } catch { return null; } },
    write(name, text) { try { localStorage.setItem("roguelike." + name, text); return true; } catch { return false; } },

    // 効果音
    wakeSound() {
        if (this.audio && this.audio.state === "suspended") this.audio.resume();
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
    scrollLog() {
        const log = document.getElementById("log");
        if (log) log.scrollTop = log.scrollHeight;
    },
    reload() { location.reload(); }
};
