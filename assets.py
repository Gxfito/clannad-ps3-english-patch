from PIL import Image,ImageDraw
from pathlib import Path
import sys
w=Path(__file__).resolve().parent
p=Path(sys.argv[1])
for name in ['PIC1','ICON0']:
 i=Image.open(p/(name+'.PNG')).convert('RGBA')
 if name=='PIC1':
  i=i.crop((0,170,1920,705))
  i.thumbnail((1680,510),Image.Resampling.LANCZOS)
 else:i=i.crop(i.getbbox())
 i.save(w/(name+'.png'))
icon=Image.new('RGBA',(768,768))
draw=ImageDraw.Draw(icon)
draw.ellipse((40,160,728,684),fill='#743a54')
draw.ellipse((69,186,699,654),fill='#eca5be')
draw.ellipse((72,186,689,602),fill='#ffdbe3')
draw.ellipse((164,250,300,310),fill='#fff7fa')
for x in (310,455):
 draw.rounded_rectangle((x-16,359,x+16,479),15,fill='#52374b')
for x in (217,552):
 draw.ellipse((x-47,455,x+47,497),fill='#f3a6b6')
icon.save(w/'Dango.ico',sizes=[(i,i) for i in [16,24,32,48,64,128,256]])
