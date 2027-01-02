using UnityEngine;

// Survey coordinates use east and south. The Unity scene uses east, up and north in metres.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class CampusViews {
    public const float Scale = .8977594717861237f;
    public static Vector3 At(float x, float z, float height = 0) =>
        new Vector3((x-727)*Scale,height*Scale,(561-z)*Scale);
    public readonly struct View {
        public readonly string id,label;
        public readonly Vector3 eye, target;
        public readonly float fov;
        public View(string id,string label, Vector3 eye,Vector3 target,float fov=53) {
            this.id=id; this.label=label; this.eye=eye; this.target=target; this.fov=fov;
        }
        public Quaternion rotation => Quaternion.LookRotation(target-eye);
    }
    public const int ShortcutCount=10;
    public const int FirstUpdate=23;
    public static readonly View[] Points = {
        new View("axis","北门中轴",At(791,241,6),At(791,403,2),58),
        new View("avenue","文博楼前 · 林荫弧道",At(950,514,2.64f),At(927,488,3.91f),55),
        new View("motto","因为常信，所以自信",At(943.4f,482.25f,2.12f),At(924,493,1.38f),40),
        new View("exhibit","校园名人展板",At(938,553,2.18f),At(927,542,2.08f),49),
        new View("dorm","学生公寓绿化",At(630,754,2.05f),At(609,748,1.66f),58),
        new View("forecourt","公寓入口",At(977,804,4),At(976,817,2.4f),58),
        new View("library","图书馆湖岸",At(739.2f,681.8f,2.54f),At(784,617,10),51),
        new View("arcade","艺术长廊",At(920,542,2.1f),At(911,500,2.1f),56),
        new View("arena","天健楼及运动场",At(369,705,66),At(504,760,8),48),
        new View("garden","文博楼与音乐广场",At(992,518,95),At(910,495,0),56),
        new View("desk","9 幢 · 学生社区服务中心",At(714.5f,808.7f,2.28f),At(714.5f,796,2.47f),56),
        new View("letters","学服对面 · I ♥ 常信",At(702.84f,804.5f,1.91f),At(700.5f,812.22f,1.19f),44),
        new View("porch","学服门廊 · 镂空屏与服务台",At(710.32f,800.73f,1.824f),At(712.77f,794.61f,2.028f),53),
        new View("curbside","学服门前 · 隔街相望",At(703,807.6f,2.15f),At(719,805,1.7f),65),
        new View("trainingEast","文道楼 · A、B 座东侧方楼",At(725,515,60),At(676,523,2.19f),56),
        new View("trainingDoor","文道楼 · B 座东侧窗墙",At(700.8f,544.87f,2.22f),At(691f,545f,3.3f),52f),
        new View("backcourt","文博楼 · 五座后门",At(1236,472,103),At(969,475,1.3f),47),
        new View("notch","文博楼 · A 座内凹门廊",At(1063,313.59f,15),At(1041,322,2.17f),59),
        new View("rearEntry","文博楼 · C 座东门",At(1096,468.5f,2.28f),At(1077,468.5f,2.98f),51),
        new View("riverbank","文汇路 · 绿带与河岸",At(1153,537,59),At(1092,493,1),55),
        new View("wenhui","文汇路 · 行道树下",At(1109.8f,469,2.11f),At(1106,431,1.48f),62),
        new View("parterre","北广场 · 两翼绿化",At(791,282,72),At(791,503,1),38),
        new View("flagPath","北广场 · 旗台步道",At(791,416,2.12f),At(794,474,3.7f),65),
        new View("fieldNorth","锻炼区 · 围栏与草坪俯视",At(383,667,113),At(383,667.1f,0),45),
        new View("lawnArc","弯道 · 草坪与直网",At(345.13f,692.7f,13.03f),At(358.28f,671.5f,0),47),
        new View("courtPoint","球场 · 外围栏接头",At(308.79f,635.36f,2.03f),At(314.5f,639.35f,1.724f),38),
        new View("courtAxon","运动区 · 球场与田径场",At(256.3f,511.51f,77),At(364.25f,612.2f,1.43f),47),
        new View("courtAerial","篮球场与网球场 · 四面围网",At(406,601,154),At(406,601.1f,0),47),
        new View("courtWalk","篮球场 · 南侧网门",At(475,646,1.92f),At(475,638,1.56f),54),
        new View("fieldPlan","田径场 · 围栏总览",At(408,758,240),At(408,758.1f,0),53),
        new View("fitnessDoor","锻炼区 · 临路入口",At(384,647,2.4f),At(373,658,1.38f),56),
        new View("fieldGlass","田径场 · 弯道记分屏",At(423,836.7f,10.38f),At(402,858.31f,3.94f),48),
        new View("wildPitch","旧足球场 · 草地",At(366,833,12),At(341,846,1.87f),50),
        new View("newGuard","青教公寓 · 单通道门禁",At(478.27f,851.31f,2.66f),At(467.3f,846.56f,1.66f),50),
        new View("whiteWall","青教公寓 · 停车场侧白墙",At(486,805,4),At(491,817.25f,1.5f),55),
        new View("storeHero","一食堂 · 茶饮店与咖啡外摆",At(848.92f,712.58f,1.87f),At(861,711.6f,2.48f),47),
        new View("storeCounter","一食堂 · 取餐窗",At(857.15f,709.83f,1.78f),At(861.74f,709.28f,1.99f),54),
        new View("diningLed","一食堂 · 广场大屏",At(827f,742.17f,2.05f),At(822f,714f,5.54f),43f),
        new View("southArcade","艺术长廊 · 南端步道",At(889,585,3.1f),At(896,573,2.39f),53),
        new View("rearN","主席台 · 北梯网门",At(326.18f,716.65f,1.83f),At(329.15f,712.97f,1.53f),53),
        new View("rearS","主席台 · 南梯网门",At(326.18f,799.35f,1.83f),At(329.15f,803.03f,1.53f),53),
        new View("rearLine","主席台 · 后廊玻璃",At(322,766,2),At(334,758,2.1f),55),
        new View("carAccess","青教公寓 · 车辆道闸",At(514,877,3.6f),At(512,847,2.5f),50),
        new View("trackWords","操场 · 北侧绿网挂字",At(402.9f,680,2.13f),At(402.9f,657.82f,1.41f),37.5f),
        new View("rearDoor","二食堂后门与三级台阶",At(721.5f,765.2f,2.13f),At(730.2f,761.75f,1.82f),46f),
        new View("bent","天泽楼曲面",At(774f,723f,5f),At(749f,739f,9f),53),
        new View("club","教工餐厅",At(840f,725.3f,3f),At(858f,726.5f,3f),45f),
        new View("abc","文道楼五级踏步",At(676.5f,451.9f,2.13f),At(676.5f,461.9f,1.77f),46),
        new View("abcSide","文道楼 A 座东端窗墙",At(710.38f,481.2f,8.25f),At(692f,486f,11.29f),72f),
        new View("shed","体育部休息室",At(557.4f,814.6f,3.6f),At(553.5f,824.1f,2.1f),47),
        new View("stoneBridge","教学楼东桥",At(1032f,642f,2f),At(1032f,674f,1f),50),
        new View("rivers","湖畔",At(976f,656f,3f),At(996f,667f,0f),60),
        new View("westDorm","宿舍入口",At(626f,757f,3f),At(626f,771f,2f),52),
        new View("print","文印室",At(551f,794f,3f),At(573f,795f,3f),50),
        new View("hair","生活区商铺",At(599f,805f,2f),At(585f,803f,3f),49),
        new View("super","超市",At(1102f,804f,3f),At(1118f,803f,3f),54),
        new View("police","三幢北侧 · 警务室",At(1056f,688.26f,2.99f),At(1057f,710.45f,3.55f),54f),
        new View("canopy","行政楼天井",At(626f,382.1f,137f),At(626f,382f,0f),49f),
        new View("twist","行政楼东面",At(712f,388f,6f),At(641f,382f,6f),49f),
        new View("pillar","教学楼长廊南端",At(908f,636f,4f),At(934f,619f,8f),45),
        new View("greenSteps","图书馆北阶与绿篱",At(791f,542f,13f),At(791f,590f,2f),51f),
        new View("shopsSouth","南门外街 · 三层商铺",At(924f,873.14f,4.27f),At(935f,866.1f,5.86f),61f),
        new View("takeaway","东段围栏 · 双面取餐柜",At(945.8f,846.11f,1.62f),At(948f,851.15f,1.38f),39f),
        new View("northCafe","一食堂北侧",At(815f,704f,3.8f),At(835f,710.5f,2.1f),62f),
        new View("dorm1","一幢北门",At(1074f,808.1f,2.4f),At(1074f,819f,2.6f),55f),
        new View("abcB","文道楼 B 座主入口",At(683.5f,510.9f,2.93f),At(676.5f,519.9f,1.7f),51f),
        new View("abcC","文道楼 C 座主入口",At(660f,567.9f,2.13f),At(660f,577.9f,1.77f),51f),
        new View("atrium","文枢楼东阶与庭院",At(704f,381f,61f),At(634f,382f,4f),52f),
        new View("backTower","一食堂塔顶",At(805f,810f,31f),At(852f,762f,16f),54f),
        new View("yardHome","十二幢南门",At(632f,756f,2.35f),At(632f,745f,2f),52f),
        new View("adminGarden","文枢楼 · 中庭草坪",At(636f,383f,12f),At(617f,383f,1f),55f),
        new View("shopLine","南门东段 · 砖基围栏",At(922f,840f,4.74f),At(947f,853.1f,3.1f),51f),
        new View("abcSideB","文道楼 B 座东端窗墙",At(711f,543.25f,9.13f),At(692f,545f,11.78f),68f),
        new View("abcHall","文道楼 C 座玻璃门厅",At(657.5f,571.2f,3.6f),At(660,578.8f,1.64f),45f),
        new View("laneEast","南排宿舍 · 取餐柜前步道",At(932f,849.45f,1.96f),At(950f,849.67f,1.02f),61f),
        new View("laneWest","南排宿舍 · 西段步道",At(737f,845.8f,5.32f),At(715f,848.83f,1.45f),58f),
        new View("lanePlan","南门东段 · 步道与宿舍",At(951f,844.86f,38.6f),At(951f,845f,0f),49f),
        new View("screenShop","一食堂 · 广场与绿房",At(817f,738f,2.34f),At(826f,714f,5.19f),42f),
        new View("clubSteps","教工餐厅 · 内退门廊",At(849.6f,726.35f,1.96f),At(858.22f,729.45f,2.22f),49f),
        new View("waterline","水边土坡与矮栏",At(985f,666f,1.69f),At(987f,660f,0.2f),63f),
        new View("stoneBridgeHigh","文博楼 E 座 · 石栏桥",At(1048f,642f,15f),At(1030f,661f,1f),52f),
        new View("pillarClose","文博楼 · 圆形平台与通高柱",At(928.96f,627.34f,2.196f),At(937.94f,614.24f,9.516f),66f),
        new View("recycle","一食堂 · 大屏旁绿房",At(829.1f,723.6f,1.94f),At(834.78f,715.38f,1.823f),43f),
        new View("laneJoins","南门西侧 · 步道与广场",At(768f,848.25f,4.49f),At(755f,849.5f,0.95f),54f),
        new View("marketDoor","美宜佳 · 入口与货架",At(1112.71f,803.69f,1.98f),At(1121f,802.93f,1.765f),57f),
        new View("eastRail","南门东侧 · 围栏取餐处",At(961.5f,845.76f,2.74f),At(947f,851.15f,1.08f),48f),
        new View("curvedHall","天泽楼 · 正门弧形玻璃",At(774f,739f,30f),At(747f,740f,10f),62f),
        new View("parcelRow","三幢北侧 · 快递驿站",At(1096.91f,693f,2.69f),At(1094f,710f,2.41f),48f),
        new View("laneJoinE","南门东侧 · 步道与广场",At(811f,849.5f,4.49f),At(825f,849.5f,0.95f),52f),
        new View("laneEdge","南排宿舍 · 步道铺装",At(1031f,848.8f,1.92f),At(1033f,849.65f,0.01f),54f),
        new View("laneBend","一幢以南 · 林荫步道",At(1070f,845.5f,3f),At(1081f,850f,0.67f),56f),
        new View("laneSquare","南门广场 · 东西步道",At(788f,828f,37f),At(788f,850f,0f),55f),
        new View("rearLane","南排宿舍 · 栏内走道",At(928f,845.8f,14.4f),At(949f,851.6f,1.4f),55f)
    };

    // Group the new photo locations by district without changing existing shot IDs,
    // number keys, saved landmarks, or the views used by the editor.
    public static readonly int[] MenuOrder=OrderPoints();
    static int[] OrderPoints(){
        var ids=new[]{
            "laneEast","laneWest","rearLane","lanePlan","laneJoins","laneSquare","laneJoinE","laneBend","laneEdge","takeaway","eastRail","shopLine","shopsSouth",
            "rearDoor","bent","curvedHall","club","clubSteps","screenShop","recycle","northCafe","backTower",
            "dorm1","yardHome","westDorm","print","hair","super","marketDoor","police","parcelRow",
            "abc","abcB","abcC","abcHall","abcSide","abcSideB","pillar","pillarClose","stoneBridge","stoneBridgeHigh",
            "canopy","twist","atrium","adminGarden","greenSteps","rivers","waterline",
            "trackWords","shed"
        };
        var order=new System.Collections.Generic.List<int>(Points.Length);
        foreach(string id in ids){
            int i=System.Array.FindIndex(Points,v=>v.id==id);
            if(i>=0&&!order.Contains(i))order.Add(i);
        }
        for(int n=0;n<Points.Length;n++){
            int i=(FirstUpdate+n)%Points.Length;
            if(!order.Contains(i))order.Add(i);
        }
        return order.ToArray();
    }
}
