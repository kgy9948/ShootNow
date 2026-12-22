# (개발용) 여러 화면을 한 장으로: python sheet.py 나올.png 폴더 이름,이름 [너비] [열]
import sys
from PIL import Image
o,d,n=sys.argv[1:4]; w=int(sys.argv[4]) if len(sys.argv)>4 else 960; c=int(sys.argv[5]) if len(sys.argv)>5 else 2
im=[Image.open(f'{d}/{x}.png').convert('RGB') for x in n.split(',')]; im=[i.resize((w,i.height*w//i.width),1) for i in im]; h=max(i.height for i in im)
s=Image.new('RGB',(w*c,h*((len(im)+c-1)//c)))
for k,i in enumerate(im): s.paste(i,(k%c*w,k//c*h))
s.save(o)
