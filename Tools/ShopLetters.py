"""Produce real raised lettering for the two west-facing shop fronts and the planter.
Usage from project root: python Tools/ShopLetters.py .
Uses the same outline and bevel triangulation as Letterforms.py.
"""
from pathlib import Path
from fontTools.ttLib import TTFont
import Letterforms as model
import sys
root=Path(sys.argv[1])
out=root/'Assets/Editor/SiteData/ShopLetters.bytes'
model.fonts.extend([TTFont('C:/Windows/Fonts/seguisb.ttf'),TTFont('C:/Windows/Fonts/simkai.ttf')])
def rounded_wordmark():
    """Centre lines measured from the supplied storefront. Work in a flat
    baseline so the slant of the photographed fascia does not distort the sign."""
    from shapely.geometry import LineString,Point
    import shapely as sh
    paths=[]
    def path(x,y,*points,r=6.5):
        p=[(x,-y)]
        for seg in points:
            if len(seg)==2:
                p.append((seg[0],-seg[1]))
            else:
                a,b=p[-1];c,d,e,f=seg
                for i in range(1,13):
                    t=i/12
                    p.append(((1-t)**2*a+2*(1-t)*t*c+t*t*e,
                             (1-t)**2*b-2*(1-t)*t*d-t*t*f))
        paths.append(LineString(p).buffer(r,quad_segs=6))
    def dot(x,y,r=8.9):
        paths.append(Point(x,-y).buffer(r,quad_segs=9))
    # 蜜
    path(195,87,(195,75,208,75),(301,75),(314,75,314,87))
    dot(255,70)
    dot(196,113);dot(313,113);dot(255,93)
    path(211,100,(298,126),r=5.8)
    path(211,126,(298,100),r=5.8)
    path(254,134,(254,182),r=7)
    path(254,142,(296,142),(308,142,308,153),(308,164,296,164),(213,164),(201,164,201,153),
         (201,142,213,142),(254,142),r=6.1)
    path(193,183,(301,183),(310,183,315,177))
    # 雪
    path(352,74,(453,74));path(402,74,(402,132),r=7)
    path(349,132,(349,97,364,97),(441,97),(455,97,455,113),(455,132))
    path(371,113,(383,124),(371,134),r=4.85);path(433,113,(421,124),(433,134),r=4.85)
    path(348,148,(440,148),(454,148,454,157),(454,176),(454,186,442,186),(348,186),r=6)
    path(348,167,(454,167),r=5.7)
    # 冰
    dot(491,72)
    path(491,99,(491,185))
    path(509,92,(523,92),(535,92,533,109),(531,145,509,184))
    path(554,73,(554,170),(554,187,535,187),r=6.9)
    path(598,92,(585,92),(572,92,574,109),(579,151,598,184))
    # 城
    path(636,74,(636,174));path(623,96,(648,96));path(623,182,(651,172))
    path(655,187,(661,145,661,116),(661,97,681,97),(728,97))
    path(662,121,(675,121),(687,121,687,135),(687,164),(687,175,677,175))
    path(698,73,(699,138,729,187));path(727,121,(721,160,693,184))
    dot(723,77,8.6)
    return sh.union_all(paths).simplify(.19)
brand=rounded_wordmark()
with out.open('wb') as writer:
    model.stream=writer
    for label,style,w,h,d,r in [
      ('蜜雪冰城',1,7.68,1.37,.068,.0062),
      ('Cotti Coffee',2,4.792,.532,.091,.0054),
      ('库迪咖啡',0,2.445,.41,.062,.0044),
      ('常州信息职业技术学院',3,1.807,.153,.005,0),
      ('蜜雪冰城',1,.914,.214,.017,0),
      ('蜜雪冰城  欢迎您',1,1.823,.209,.009,0),
      ('蜜雪冰城',1,1.95,.358,.018,.0016),
      ('Cotti Coffee',2,2.08,.221,.015,.001),
      ('取餐',1,.523,.217,.012,.001),
    ]:
        outline=model.fit(brand if label=='蜜雪冰城' else model.text(label,style),w,h)
        print(label,model.piece(outline,d,r))
    model.piece(model.fit(model.pathHeart(),.685,.605),.076,.013)
