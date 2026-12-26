# 戦闘ビューの文字に使うフォント（Noto Sans JP の太字。SIL Open Font License）を、使う文字だけに減らして作り直す。
# 入る文字: 英数字・かな・記号・JIS 第1水準の漢字と、ゲームのソースに出てくるすべての文字。
# 第2水準の漢字を新しく使ったときだけ動かし直す:  pip install fonttools  →  python Web/tools/make-font.py
import glob, os
from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer

os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
chars = {chr(c) for r in ((0x20, 0x7f), (0x3000, 0x3100), (0xff01, 0xff5f)) for c in range(*r)}
for path in glob.glob('Maze/*.cs') + glob.glob('Web/*.razor'):
    chars |= {c for c in open(path, encoding='utf-8-sig').read() if ord(c) >= 32}
for hi in range(0x88, 0x99):
    for lo in range(0x40, 0xfd):
        try: chars.add(bytes([hi, lo]).decode('cp932'))
        except UnicodeDecodeError: pass
font = instancer.instantiateVariableFont(TTFont('C:/Windows/Fonts/NotoSansJP-VF.ttf'), {'wght': 700})
opt = subset.Options()
opt.layout_features = []
opt.hinting = False
opt.notdef_outline = True
opt.name_IDs = [0, 1, 2, 3, 4, 5, 6, 13, 14]    # 著作権とライセンスの表示は残す
s = subset.Subsetter(opt)
s.populate(unicodes=[ord(c) for c in chars if len(c) == 1])
s.subset(font)
font.save('Web/wwwroot/fonts/NotoSansJP-Bold-subset.ttf')
