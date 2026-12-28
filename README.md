# PhoneGame — Unity 3D Low-Poly 开放世界手游（MVP）

基于 Unity（C#）开发的 3D 低多边形（Low-Poly）程序化开放世界手游原型。所有地形、树木、矿石、建筑、角色、怪物、Shader 与移动端触控 UI 均由代码程序化生成，**零外部美术资源依赖**，同时兼容 Built-in RP 与 URP，打开即玩。

## 核心功能

- **程序化无限大地图 + 昼夜循环**
  - 按种子确定性生成的分块地形（`WorldStreamer` / `TerrainSampler`），包含海滩、草地、森林、山地、雪山 5 种生态群系与水面
  - 动态昼夜循环（`DayNightCycle`），驱动太阳/月亮方向、天空色、环境光与距离雾，夜晚怪物更强更活跃
  - 出生点新手村（安全区），包含房屋、篝火、路灯、新手资源与 3 位 NPC
- **移动端虚拟摇杆 + 触控镜头**
  - 左侧浮动虚拟摇杆移动，右侧单指拖拽旋转镜头、双指捏合缩放
  - 右下角攻击/采集（支持按住连击与自动索敌）、跳跃、靠近 NPC 弹出对话、快捷喝药/吃浆果
  - 自动适配刘海屏安全区（`SafeArea`），同时支持电脑端键盘调试（WASD / 空格 / J / E / 滚轮）
- **采集资源 + 背包 + 合成**
  - 砍树（木材）、敲石（石头）、采浆果、挖铁矿（需石镐）、采水晶（需铁镐），资源节点采集后会在 2 个游戏日后再生
  - 背包自动装备最高级武器/工具与皮甲，消耗品一键使用
  - 合成系统：木剑、石镐、生命药水、皮甲、铁剑、铁镐、水晶剑
- **敌人与战斗系统**
  - 按生态与昼夜动态刷怪：史莱姆（掉落凝胶）、野狼（掉落狼皮）、山地石巨像（掉落铁矿/水晶）
  - 敌人巡逻、追击、击退、受击闪烁、头顶血条；玩家升级、经验值、脱战回血、村庄复活（不丢背包）
- **NPC 与任务链**
  - 村长·老林（6 个主线任务）、铁匠·阿铁（3 个锻造任务）、草药师·小禾（3 个采集/生存任务）
  - 头顶状态标记（黄=可接取，绿=可提交，灰=进行中）与左上角实时任务追踪
- **本地存档**
  - JSON 持久化保存到 `Application.persistentDataPath/phonegame_save.json`
  - 保存世界种子、玩家位置/等级/经验/血量、昼夜天数、背包、任务进度、已采集资源记录
  - 每 30 秒自动保存，切后台/退出自动保存，菜单支持手动保存与重置新世界

## 在 Unity 中运行

1. 使用 **Unity Hub** 打开本项目目录（推荐 Unity 2022.3 LTS 或 Unity 6）。
2. 打开后，点击顶部菜单栏：**`PhoneGame -> 1. Create Main Scene & Configure Mobile`**（自动创建空场景、加入 Build Settings 并配置横屏）。
   - 或者在任意空场景中直接点击 **Play**，`GameManager` 会通过 `[RuntimeInitializeOnLoadMethod]` 自动引导并生成整个世界。
3. **打包到手机（Android / iOS）**：
   - `File -> Build Settings` 切换到 Android 或 iOS，确保 `Assets/PhoneGame/Scenes/Main.unity` 已勾选，直接 `Build`。

## 项目结构

```text
Assets/PhoneGame/
├── Resources/Shaders/
│   └── PGVertexColor.shader       # 管线无关的低多边形顶点色光照+雾 Shader
└── Scripts/
    ├── Core/
    │   ├── GameEvents.cs          # 全局事件总线与 IHittable 接口
    │   ├── GameManager.cs         # 自动启动入口、世界组装、自动存档
    │   └── InputShim.cs           # 兼容新旧 Input System 的键鼠调试层
    ├── Rendering/
    │   ├── MaterialLibrary.cs     # 共享材质库（不透明/自发光/水体）
    │   ├── MeshBuilder.cs         # 平直着色低多边形网格构建器
    │   └── MeshFactory.cs         # 树/石/矿/水晶/房屋/角色/怪物模型工厂
    ├── World/
    │   ├── TerrainSampler.cs      # 分形噪声高度与生态群系采样
    │   ├── WorldStreamer.cs       # 无限分块地形加载/卸载与植被分布
    │   ├── ResourceNode.cs        # 可采集资源节点
    │   ├── VillageBuilder.cs      # 新手村建筑、篝火、NPC 与初始资源
    │   ├── DayNightCycle.cs       # 昼夜光照、天空与雾效
    │   └── WorldState.cs          # 资源采集记录与定时再生
    ├── Player/
    │   ├── CharacterVisual.cs     # 程序化方块人形与行走/挥砍动画
    │   ├── PlayerController.cs    # 移动、游泳、跳跃、自动索敌攻击
    │   ├── PlayerStats.cs         # 血量、等级、经验、减伤、回血与复活
    │   └── CameraController.cs    # 第三人称轨道镜头与防穿地
    ├── Combat/
    │   ├── Enemy.cs               # 史莱姆/野狼/石巨像 AI、受击与掉落
    │   └── EnemySpawner.cs        # 按生态与昼夜动态刷怪与回收
    ├── Items/
    │   ├── ItemDatabase.cs        # 物品属性表
    │   ├── Inventory.cs           # 背包与装备判定
    │   └── Crafting.cs            # 合成配方与制作逻辑
    ├── NPC/
    │   └── NPC.cs                 # 村民漫步、面向玩家与任务标记
    ├── Quests/
    │   ├── QuestDatabase.cs       # 12 个主线/支线任务配置
    │   └── QuestSystem.cs         # 任务状态机、追踪与奖励发放
    ├── Save/
    │   └── SaveSystem.cs          # 本地 JSON 原子写入存档
    ├── UI/
    │   ├── UIFactory.cs           # 纯代码 uGUI 构建与安全区适配
    │   ├── TouchControls.cs       # 浮动摇杆、触控镜头与按住攻击按钮
    │   └── UIManager.cs           # HUD、背包/合成/任务/对话/菜单面板
    └── Editor/
        └── PhoneGameSetup.cs      # Unity 编辑器一键初始化菜单
```
