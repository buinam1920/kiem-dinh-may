import sys
from PIL import Image
d=sys.argv[1]; S={'a':'home scanning scan stress running stopped screen keys touch','b':'audio cam ports body done rescan lap0 lap1 lap2','c':'lapscan pcswell swscan swport batt unsure desk ups two'}
for k,v in S.items():
    im=[Image.open(f'{d}/{n}.png').convert('RGB') for n in v.split()]
    im=[i.resize((760,i.height*760//i.width)) for i in im]; rows=[im[i:i+3] for i in range(0,len(im),3)]
    hs=[max(i.height for i in r) for r in rows]; o=Image.new('RGB',(2280,sum(hs)),'white'); y=0
    for r,h in zip(rows,hs):
        for j,i in enumerate(r): o.paste(i,(760*j,y))
        y+=h
    o.save(f'sheet_{k}.png'); print(k,o.size)
