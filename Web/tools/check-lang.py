# 画面に出す日本語の文のうち、翻訳の表（Maze/LangEn.cs など）にないものと、表にあるのに使われていないものを探す。
#   python Web/tools/check-lang.py
# 文をつないで作っている所（"金貨" + n + "枚" など）は、切れ端が「訳がない」と出る。Lang.F("金貨{0}枚", n) の形に直すこと
import glob, os, re, sys

os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
sys.stdout.reconfigure(encoding='utf-8')
JAPANESE = re.compile(r'[\u3000-\u30ff\u4e00-\u9fff\uff00-\uffef]')
STRING = re.compile(r'//[^\n]*|/\*.*?\*/|@\*.*?\*@|\'(?:\\.|[^\'\\])\'|@"((?:[^"]|"")*)"|"((?:\\.|[^"\\\n])*)"', re.S)
NOT_SHOWN = {'SaveCodec.cs', 'Gdi.cs', 'Form1.Designer.cs', 'Lang.cs'}     # 遊ぶ人には見せない文だけのファイル
# 訳さない文: 名前の部品（Lang.Composed が受け持つ）、絵の選び分けに使う名前の一部、セーブの見出しの形、文の中の文字の置き換え
PIECES = {'錆びた', '「', '」の', 'の死体', 'オデュッセウスの弓（矢', '）', '（あと', '青銅', '銀の柄', '弓', '渡った', '渡り',
          'M月d日 H:mm', '、地下', '階', '？', '\u3000', '言語 / Language'}
# コードの中で組み立てる鍵（方角・手柄の言い替え）
BUILT = {'北西', '北東', '南西', '南東', '筏で、荒れる海を渡り'}


def strings(path):
    text = open(path, encoding='utf-8-sig').read()
    if path.endswith('.razor'):     # 画面の部分は、属性の " の中に Lang.T("…") が入るので、呼び出しの形で拾う
        head, code = text.split('@code {', 1)
        yield from re.findall(r'Lang\.[TF]\("((?:\\.|[^"\\])*)"', head)
        yield from (s for l in re.findall(r'Lang\.T\([^"()]*\?[^()]*\)', head) for s in re.findall(r'"([^"]*)"', l))
        text = code
    for m in STRING.finditer(text):
        if m.group(1) is None and m.group(2) is not None: yield m.group(2)


used = {}
for path in sorted(glob.glob('Maze/*.cs')) + ['Web/Game.razor']:
    name = os.path.basename(path)
    if name in NOT_SHOWN or re.fullmatch(r'Lang[A-Z]\w*\.cs', name): continue
    for s in strings(path):
        if JAPANESE.search(s): used.setdefault(s, name)

bad = 0
for path in sorted(glob.glob('Maze/Lang?*.cs')):
    if path.endswith('Lang.cs'): continue
    rows = re.findall(r'^\s*\{ "((?:\\.|[^"\\])*)", "((?:\\.|[^"\\])*)" \},', open(path, encoding='utf-8-sig').read(), re.M)
    table = dict(rows)
    composed = {s for s in re.findall(r'"((?:\\.|[^"\\])*)"', re.search(r'Composed =\s*\{(.*?)\};', open('Maze/Lang.cs', encoding='utf-8-sig').read(), re.S).group(1))}
    missing = [(f, s) for s, f in used.items() if s not in table and s not in PIECES]
    unused = [s for s in table if s not in used and s not in composed and s not in BUILT]
    holes = [s for s, t in rows if set(re.findall(r'\{(\d)', s)) != set(re.findall(r'\{(\d)', t))]
    print(os.path.basename(path), '訳', len(table), '訳がない', len(missing), '使われていない', len(unused), '{0} が合わない', len(holes))
    for f, s in missing: print('  訳がない', f, s)
    for s in unused: print('  使われていない', s)
    for s in holes: print('  {0} が合わない', s)
    bad += len(missing) + len(unused) + len(holes)
sys.exit(1 if bad else 0)
