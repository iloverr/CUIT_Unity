# CUIT_Unity · 常州信息职业技术大学 校园漫游

Unity 6 校园漫游项目源码：可自由航拍、落地步行，带步行碰撞、航拍碰撞、地标菜单与昼夜窗灯切换。

- 当前版本：**v0.1.1-r2**（与工程 `bundleVersion 0.1.1`、产品名 `cuit_v0.1.1` 一致）
- 引擎版本：Unity **6000.7.1f1**（内置渲染管线，传统 Input Manager）
- 成品下载：见本仓库 [Release v0.1.1-r2](https://github.com/iloverr/CUIT_Unity/releases/tag/v0.1.1-r2) → `cuit_v0.1.1_Fine.zip`（Windows 64 位独立版，解压后双击 `cuit_v0.1.1.exe`）

![校园航拍](Docs/screenshot.jpg)

## 操作

| 操作 | 说明 |
| --- | --- |
| 鼠标 | 转动视角 |
| W A S D | 前后左右移动 |
| Q / E | 航拍时下降 / 上升 |
| Shift / 左 Ctrl | 加速 / 航拍慢速 |
| F | 切换航拍 / 步行 |
| Home | 回到初始全景机位 |
| 1–9、0 | 切换预设机位 |
| Page Up / Page Down | 巡看地标 |
| Tab | 打开地标菜单 / 释放鼠标 |
| Esc | 释放鼠标并打开菜单，Windows 版可分别设置全屏分辨率和四档画质 |
| F10 | 在原生全屏极高画质和 1080p 高画质间切换（原生为 1080p 或更低时选下一档可用分辨率） |
| N | 白天 / 夜景切换 |
| L | 夜景窗灯：白光 / 暖黄光 |
| H | 显示或隐藏位置信息 |

## 功能

- **校园场景**：教学/实训楼群、图书馆、体育馆与球场、宿舍、食堂与商铺、道路、河道与桥梁、围墙与大门、广场、树木与地被绿化、艺术长廊、字母雕塑等（场景 `Assets/Scenes/Campus.unity`，模型与绿化数据均在 `Assets/Campus` 中）。
- **航拍模式**：自由飞行、125 个地标机位一键跳转、全景与巡看。
- **航拍碰撞**：`CampusFlight` 使用烘焙的体素场 `Assets/Campus/Navigation/Flight.bytes`（水平 0.5 su、竖直 0.3 m；1780×1412×180）：
  - 相机体积半径 0.25 m、半高 0.25 m；
  - 撞到实体停下，可沿墙/障碍滑动；路沿等矮台（≤0.42 m）自动抬升；下降停在障碍上方（广场测试位置离地约 0.45 m）；
  - 树叶/树冠已从碰撞烘焙中排除，低空沿林荫道路飞行不会被树冠挡住；
  - 按完整体素检测相机沿途的首次接触，保留沿墙移动和升降，切换机位时检查起点。
- **步行模式**：`CampusWalk` 使用 0.25 su 步行网格 `Assets/Campus/Navigation/Walk.bytes`（3421×2637，高度 mm，负值为不可通行）；支持上下台阶、斜坡、桥面，门口/建筑/水面等不可进入。
- **昼夜与灯光**：`CampusEvening`，白天/夜景热切换，窗灯白光/暖黄光切换，路灯、水岸倒影刷新等。
- **植被与细节**：铺设、树池、草丛等以实例数据保存在 `Assets/Campus/Planting`，由 `CampusInstances` 在编辑与运行时按距离分批渲染；`CampusWater`、`CampusSward`、`CampusPlanarFinish` 等负责水面、草地与地表效果。

## 目录结构

```
Assets/
  Campus/
    Meshes/        建筑、道路、围栏等网格（*.asset）
    Gardens/       新增/修订的园林与修补网格
    Materials/     材质（URP 无关的内置渲染管线着色器）
    Shaders/       自定义着色器
    Textures/      贴图
    Light/         灯光/阴影/夜景数据（CourtyardLight.asset 由 Git LFS 存储）
    Planting/      实例化种植数据
    Navigation/    Walk.bytes（步行）与 Flight.bytes（航拍体素场）
    *.cs           运行时脚本：CampusFly / CampusWalk / CampusFlight / CampusEvening / CampusViews …
  Editor/
    CampusBuild.cs       校园构建与生成工具
    CampusAudit.cs       场景/资源审计（Campus → Audit）
    FlightField.cs       航拍体素场烘焙与自测（FlightField.Build / FlightField.Test）
    CuitRelease.cs       Windows 成品构建（CuitRelease.Windows / FullHD）
    CampusPlayTest.cs    Play 模式自动化验证（CampusBuild.PlayTest）
    …                    各分项构建/检查脚本
  Scenes/Campus.unity    主场景
Packages/manifest.json   依赖（仅内置模块）
ProjectSettings/         工程设置（6000.7.1f1）
Tools/
  Survey/                实测/推算的校园平面数据（survey.json 等）
  *.py                   数据生成/转换脚本（布局、岸线、字母、种植等）
docs / README.md
```

## 打开与开发

1. 用 Unity Hub 添加本文件夹（`E:\Unity\Projects\Campus-Unity`），以 **Unity 6000.7.1f1** 打开；首次导入需几分钟。
2. 打开 `Assets/Scenes/Campus.unity`，点击 Play 开始漫游。
3. 常用菜单/命令：
   - 菜单 `Campus` → Open Campus / Check / Audit / Build…；
   - 航拍碰撞：编辑器菜单或 `FlightField.Build`（烘焙 `Flight.bytes`），`FlightField.Test`（墙/屋顶/降落/道路/预设机位自测）；
   - 步行网格由 `CampusNav`（见 `Assets/Editor/CampusNav.cs`）生成 `Walk.bytes`；
   - 成品构建：`CuitRelease.Fine` → `Builds/cuit_v0.1.1_Fine/`。可用环境变量 `CUIT_BUILD_DIR` 指定临时输出目录。Windows 版每次启动默认原生全屏、极高画质（8× MSAA）。

## 关于 Git LFS

`Assets/Campus/Light/CourtyardLight.asset`（约 144 MB）超过 GitHub 普通单文件 100 MB 限制，使用 **Git LFS** 保管。克隆后如该文件是指针文本，请安装 Git LFS 并执行 `git lfs pull`。

## 致谢与参考

- 模型布局参考校园实拍、校园平面图、czcit.online 与 © OpenStreetMap 贡献者（https://www.openstreetmap.org/copyright）。
- 仅用于校园可视化与学习交流。
