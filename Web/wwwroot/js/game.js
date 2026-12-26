// キー入力とスクロールだけを受け持つ。ゲームの処理はすべて C# 側
window.roguelike = {
    listen(game) {
        const keys = new Set(["ArrowUp", "ArrowDown", "ArrowLeft", "ArrowRight", "Enter", "Escape", " ",
            ..."hjkl<>iudwWtT"]);
        document.addEventListener("keydown", e => {
            // Ctrl+R などブラウザの操作はそのまま通す
            if (e.ctrlKey || e.altKey || e.metaKey || e.isComposing || !keys.has(e.key)) return;
            // 確認の窓やメニューが出ているときの Enter・Space は、選んでいるボタンを押す
            if (e.target.closest && e.target.closest(".dialog button, .menu button") && (e.key === "Enter" || e.key === " ")) return;
            // 矢印でページが動いたり、Enter で最後に押したボタンがもう一度押されたりしないように止める
            e.preventDefault();
            game.invokeMethodAsync("OnKey", e.key);
        });
        this.holdKeys(game);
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
