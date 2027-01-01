"""Extract the surveyed road, pond axis and nearby trees used by CampusBuild.SurveyDetails.
No external packages or paths required. Regenerate only when the base survey changes."""
from pathlib import Path
import json
root=Path(__file__).resolve().parent.parent
data=json.loads((root/"Tools/Survey/survey.json").read_text(encoding="utf-8"))
def record(x,z,size=0):
    return dict(x=round(x,4),y=round(size,3),z=round(z,4))
route=data["streets"][0]
river,surface=data["ponds"][0]
assert route['w']==7.6 and surface==20 and route["pts"][84]==[1049,637]
east=[record(x,z) for x,z in route['pts'][25:86]]
locations=[record(x,z,r) for x,z,r,_,_ in data['trees']
           if (x>989 and 217<z<677) or (690<x<897 and 248<z<598)]
payload=dict(east=east,pond=[record(x,z) for x,z in river[7:]],trees=locations)
(root/'Assets/Editor/SiteData/Photographs.json').write_text(
    json.dumps(payload,ensure_ascii=False,separators=(',',':'))+'\n',encoding='utf-8')
print(len(east),'survey vertices,',len(locations),'existing stems')
