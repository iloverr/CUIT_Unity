using UnityEngine;
using static UnityEngine.Mathf;

public static partial class CampusBuild {
    const int TrackOrange=0xff8514;
    sealed partial class SportsYard {
        void NorthLetters(Vector2 corner){
            // On the straight north return between the apron and the exercise yard.
            // The photographer looks north, so the readable faces point towards -Z.
            var row=Spot("操场北网 · 更快 更高 更强 更团结",zone,P(ReturnX,ExerciseLine));
            float span=corner.x-ReturnX;
            float bay=span/CeilToInt(span/2.925f);
            string[] words={"更快","更高","更强","更团结"};
            int[] paints={0x194bc8,0xe2273b,TrackOrange,0x00a669};
            float[] centers={2,4,6,8.5f};
            int order=0;
            for(int group=0;group<words.Length;group++){
                var word=words[group];
                var pair=Spot(word,row,X*(centers[group]*bay));
                for(int j=0;j<word.Length;j++,order++){
                    float x=(j-(word.Length-1)*.5f)*1.988f;
                    var t=Spot(word[j].ToString(),pair,V(x,.675f,-.055f));
                    TrackGlyph(word[j],paints[group]).Place(t,"Track_Letter_"+order);
                }
            }
        }
    }
    static GardenMesh TrackGlyph(char glyph,int paint){
        int id="更快高强团结".IndexOf(glyph)*2;
        var g=new GardenMesh();
        ImportWord(g,id,0xf4f6ec,Vector3.zero,source:"TrackLetters.bytes");
        ImportWord(g,id+1,paint,-Z*.048f,source:"TrackLetters.bytes");
        foreach(float y in new[]{.194f,.728f}){
            g.Box("paintedSteel",0x294938,V(0,y,.018f),V(.814f,.032f,.038f));
            foreach(int s in new[]{-1,1}){
                var bracket=V(s*.306f,y,.05f);
                g.Box("alloy",0x78837c,bracket,V(.043f,.089f,.056f));
                g.Stem("alloy",0x909d95,bracket,bracket+Z*.042f,.012f,.012f,8,true);
            }
        }
        return g;
    }
}
