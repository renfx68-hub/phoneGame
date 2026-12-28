using System.Collections.Generic;

namespace PhoneGame
{
    public enum QuestType { Collect, Kill, Craft }
    public enum QuestState { NotStarted, Active, Completed }

    public class QuestDef
    {
        public string id, title, giver, prereq;
        public string offerText, completeText;
        public QuestType type;
        public ItemId item;
        public EnemyType enemy;
        public int amount;
        public int rewardXp;
        public (ItemId item, int count)[] rewards = new (ItemId, int)[0];
    }

    public static class QuestDatabase
    {
        public static string GiverName(string npcId)
        {
            switch (npcId)
            {
                case "elder": return "村长 · 老林";
                case "smith": return "铁匠 · 阿铁";
                case "herbalist": return "草药师 · 小禾";
                default: return npcId;
            }
        }

        public static readonly List<QuestDef> All = new List<QuestDef>
        {
            // ---- Main story: village elder ----
            new QuestDef {
                id = "elder_1", giver = "elder", title = "初来乍到", type = QuestType.Collect, item = ItemId.Wood, amount = 8,
                offerText = "年轻人，你终于醒了！我们的村子刚在这片新大陆落脚，一切都要从头开始。\n先去村外砍些木头吧——走到树旁按「攻击」就能砍伐。",
                completeText = "干得好！这些木头够修好村口的栅栏了。",
                rewardXp = 25, rewards = new[] { (ItemId.Berry, 5) } },
            new QuestDef {
                id = "elder_2", giver = "elder", prereq = "elder_1", title = "工欲善其事", type = QuestType.Craft, item = ItemId.StonePickaxe, amount = 1,
                offerText = "光靠双手可开不了矿。用木材和石头做一把「石镐」吧，打开「合成」面板就能制作。",
                completeText = "不错的镐子！以后你就能开采铁矿了。",
                rewardXp = 30, rewards = new[] { (ItemId.Wood, 5) } },
            new QuestDef {
                id = "elder_3", giver = "elder", prereq = "elder_2", title = "史莱姆之患", type = QuestType.Kill, enemy = EnemyType.Slime, amount = 5,
                offerText = "村外的史莱姆越来越多，它们会啃坏庄稼。去消灭 5 只吧！\n小心，夜晚怪物会更多、更凶。",
                completeText = "庄稼保住了！这几瓶药水你拿着。",
                rewardXp = 50, rewards = new[] { (ItemId.HealthPotion, 2) } },
            new QuestDef {
                id = "elder_4", giver = "elder", prereq = "elder_3", title = "铁器时代", type = QuestType.Collect, item = ItemId.IronOre, amount = 6,
                offerText = "山地的岩石里有铁矿——就是带橙色斑点的石头。有了石镐，你就能开采它们。带 6 块回来。",
                completeText = "有了铁，村子就能打造更好的工具了！",
                rewardXp = 60, rewards = new[] { (ItemId.HealthPotion, 1), (ItemId.Stone, 8) } },
            new QuestDef {
                id = "elder_5", giver = "elder", prereq = "elder_4", title = "狼嚎之夜", type = QuestType.Kill, enemy = EnemyType.Wolf, amount = 4,
                offerText = "森林里的野狼最近总在夜里出没，袭击我们的羊圈。替村子解决 4 只野狼吧！",
                completeText = "今晚大家终于能睡个好觉了。",
                rewardXp = 80, rewards = new[] { (ItemId.IronOre, 4) } },
            new QuestDef {
                id = "elder_6", giver = "elder", prereq = "elder_5", title = "山中巨像", type = QuestType.Kill, enemy = EnemyType.Golem, amount = 1,
                offerText = "传说高山上沉睡着石巨像，最近它们苏醒了……\n击败一只，证明你是这片大陆真正的勇者！",
                completeText = "你做到了！从今天起，你就是我们村子的英雄！",
                rewardXp = 200, rewards = new[] { (ItemId.Crystal, 3) } },

            // ---- Blacksmith ----
            new QuestDef {
                id = "smith_1", giver = "smith", title = "第一把剑", type = QuestType.Craft, item = ItemId.WoodenSword, amount = 1,
                offerText = "空手打架？太危险了！拿 6 块木材做把「木剑」先凑合用吧。",
                completeText = "嗯，有模有样！以后会有更好的。",
                rewardXp = 20, rewards = new[] { (ItemId.Stone, 5) } },
            new QuestDef {
                id = "smith_2", giver = "smith", prereq = "smith_1", title = "锻造之心", type = QuestType.Craft, item = ItemId.IronSword, amount = 1,
                offerText = "木剑终究是木剑。收集铁矿，打造一把真正的「铁剑」吧！",
                completeText = "好剑！挥起来虎虎生风。",
                rewardXp = 80, rewards = new[] { (ItemId.IronOre, 3) } },
            new QuestDef {
                id = "smith_3", giver = "smith", prereq = "smith_2", title = "水晶之光", type = QuestType.Collect, item = ItemId.Crystal, amount = 5,
                offerText = "雪山上的水晶蕴含着神秘的力量，需要「铁镐」才能开采。带 5 块给我研究研究！",
                completeText = "太美了……有了这些，我就能研究水晶剑的锻造方法。",
                rewardXp = 150, rewards = new[] { (ItemId.HealthPotion, 3) } },

            // ---- Herbalist ----
            new QuestDef {
                id = "herb_1", giver = "herbalist", title = "浆果采集", type = QuestType.Collect, item = ItemId.Berry, amount = 10,
                offerText = "灌木丛上的红色浆果能做药水。帮我采 10 颗来好吗？",
                completeText = "谢谢你！这些药水送给你，冒险时用得上。",
                rewardXp = 30, rewards = new[] { (ItemId.HealthPotion, 2) } },
            new QuestDef {
                id = "herb_2", giver = "herbalist", prereq = "herb_1", title = "凝胶研究", type = QuestType.Collect, item = ItemId.Gel, amount = 5,
                offerText = "史莱姆凝胶是制作药水的关键材料。能帮我收集 5 份吗？",
                completeText = "完美！现在你也可以自己用浆果和凝胶合成药水了。",
                rewardXp = 50, rewards = new[] { (ItemId.HealthPotion, 3) } },
            new QuestDef {
                id = "herb_3", giver = "herbalist", prereq = "herb_2", title = "御寒皮甲", type = QuestType.Craft, item = ItemId.LeatherArmor, amount = 1,
                offerText = "夜里很冷，野狼又凶。收集狼皮做件「皮甲」吧，能减少受到的伤害。",
                completeText = "穿上它，晚上出门就安心多了。",
                rewardXp = 60, rewards = new[] { (ItemId.Berry, 10) } },
        };
    }
}
