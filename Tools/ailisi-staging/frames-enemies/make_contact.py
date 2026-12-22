from PIL import Image, ImageDraw
import os
ROOT=os.path.expanduser("~/workspace/projects/luoxiang2-remake")
STAGE=f"{ROOT}/Tools/ailisi-staging/frames-enemies"
forms={"Guard":"guard","GuardBroken":"guardbroken","GuardGrandpa":"guardgrandpa","WuShurui":"wushurui"}
# 每形态: 上排原帧 idle/run0/atk1_0/atk1_1/atk2_0/atk2_1/hurt0, 下排新帧6张+原hurt1对照
for folder,prefix in forms.items():
    old=["idle","run0","atk1_0","atk1_1","atk2_0","atk2_1","hurt0"]
    new=["idle1","run_mid_a","run_mid_b","atk1_mid","atk2_mid","hurt_mid","hurt1(old)"]
    cell=300; cols=7
    sheet=Image.new("RGB",(cols*cell,2*(cell+24)),(38,38,46))
    d=ImageDraw.Draw(sheet)
    def paste(path,x,y,label):
        im=Image.open(path).convert("RGBA").resize((cell,cell),Image.LANCZOS)
        bg=Image.new("RGBA",(cell,cell),(255,255,255,255)); bg.alpha_composite(im)
        sheet.paste(bg.convert("RGB"),(x,y))
        d.line([(x,y+cell*496//512),(x+cell,y+cell*496//512)],fill=(255,80,80))
        d.text((x+6,y+cell+5),label,fill=(255,255,120))
    for i,n in enumerate(old):
        paste(f"{ROOT}/Assets/_Game/Art/Characters/{folder}/{prefix}_{n}.png",i*cell,0,f"old {n}")
    for i,n in enumerate(new):
        if n.endswith("(old)"):
            paste(f"{ROOT}/Assets/_Game/Art/Characters/{folder}/{prefix}_hurt1.png",i*cell,cell+24,n)
        else:
            paste(f"{STAGE}/{folder}/{prefix}_{n}.png",i*cell,cell+24,f"NEW {n}")
    out=f"{STAGE}/{folder}_contact.png"; sheet.save(out); print(out,sheet.size)
