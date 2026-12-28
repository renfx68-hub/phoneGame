using System.Collections.Generic;
using UnityEngine;

namespace PhoneGame
{
    public enum ItemId
    {
        None, Wood, Stone, Berry, IronOre, Crystal, Gel, Pelt,
        WoodenSword, StonePickaxe, IronSword, IronPickaxe, CrystalSword, LeatherArmor, HealthPotion
    }

    public enum ItemKind { Material, Weapon, Tool, Armor, Consumable }

    public class ItemDef
    {
        public ItemId id;
        public string name;
        public string desc;
        public ItemKind kind;
        public Color color;
        public float damage;
        public int toolTier;
        public float heal;
    }

    public static class ItemDatabase
    {
        static readonly Dictionary<ItemId, ItemDef> defs = new Dictionary<ItemId, ItemDef>();

        static ItemDatabase()
        {
            Add(ItemId.Wood, "木材", "砍伐树木获得的基础材料。", ItemKind.Material, new Color(0.6f, 0.42f, 0.25f));
            Add(ItemId.Stone, "石头", "敲碎岩石获得。", ItemKind.Material, new Color(0.62f, 0.62f, 0.64f));
            Add(ItemId.Berry, "浆果", "食用可恢复 10 点生命。", ItemKind.Consumable, new Color(0.88f, 0.2f, 0.3f), heal: 10);
            Add(ItemId.IronOre, "铁矿", "带橙色斑点的矿石，需要石镐开采。", ItemKind.Material, new Color(0.8f, 0.5f, 0.3f));
            Add(ItemId.Crystal, "水晶", "雪山上的神秘水晶，需要铁镐开采。", ItemKind.Material, new Color(0.45f, 0.9f, 1f));
            Add(ItemId.Gel, "史莱姆凝胶", "史莱姆掉落的黏糊糊的凝胶。", ItemKind.Material, new Color(0.4f, 0.9f, 0.45f));
            Add(ItemId.Pelt, "狼皮", "野狼掉落的毛皮。", ItemKind.Material, new Color(0.5f, 0.5f, 0.56f));
            Add(ItemId.WoodenSword, "木剑", "攻击力 12。", ItemKind.Weapon, new Color(0.75f, 0.55f, 0.32f), damage: 12);
            Add(ItemId.StonePickaxe, "石镐", "可以开采铁矿，采集速度提升。", ItemKind.Tool, new Color(0.55f, 0.55f, 0.58f), tier: 1);
            Add(ItemId.IronSword, "铁剑", "攻击力 22。", ItemKind.Weapon, new Color(0.82f, 0.84f, 0.88f), damage: 22);
            Add(ItemId.IronPickaxe, "铁镐", "可以开采水晶，采集速度大幅提升。", ItemKind.Tool, new Color(0.75f, 0.75f, 0.8f), tier: 2);
            Add(ItemId.CrystalSword, "水晶剑", "攻击力 38，传说中的武器。", ItemKind.Weapon, new Color(0.45f, 0.92f, 1f), damage: 38);
            Add(ItemId.LeatherArmor, "皮甲", "受到的伤害降低 30%。", ItemKind.Armor, new Color(0.6f, 0.42f, 0.3f));
            Add(ItemId.HealthPotion, "生命药水", "恢复 60 点生命。", ItemKind.Consumable, new Color(0.95f, 0.3f, 0.45f), heal: 60);
        }

        static void Add(ItemId id, string name, string desc, ItemKind kind, Color color, float damage = 0, int tier = 0, float heal = 0)
        {
            defs[id] = new ItemDef { id = id, name = name, desc = desc, kind = kind, color = color, damage = damage, toolTier = tier, heal = heal };
        }

        public static ItemDef Get(ItemId id) =>
            defs.TryGetValue(id, out var d) ? d : new ItemDef { id = id, name = id.ToString(), desc = "", color = Color.white };

        public static string Name(ItemId id) => Get(id).name;
    }
}
