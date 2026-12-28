using System.Collections.Generic;

namespace PhoneGame
{
    public class Recipe
    {
        public ItemId result;
        public int amount = 1;
        public (ItemId item, int count)[] cost;
    }

    public static class Crafting
    {
        public static readonly List<Recipe> Recipes = new List<Recipe>
        {
            new Recipe { result = ItemId.WoodenSword, cost = new[] { (ItemId.Wood, 6) } },
            new Recipe { result = ItemId.StonePickaxe, cost = new[] { (ItemId.Wood, 4), (ItemId.Stone, 6) } },
            new Recipe { result = ItemId.HealthPotion, cost = new[] { (ItemId.Berry, 3), (ItemId.Gel, 1) } },
            new Recipe { result = ItemId.LeatherArmor, cost = new[] { (ItemId.Pelt, 4), (ItemId.Wood, 2) } },
            new Recipe { result = ItemId.IronSword, cost = new[] { (ItemId.Wood, 2), (ItemId.IronOre, 6) } },
            new Recipe { result = ItemId.IronPickaxe, cost = new[] { (ItemId.Wood, 3), (ItemId.IronOre, 5) } },
            new Recipe { result = ItemId.CrystalSword, cost = new[] { (ItemId.IronOre, 4), (ItemId.Crystal, 5) } },
        };

        public static bool CanCraft(Recipe r, Inventory inv)
        {
            foreach (var c in r.cost)
                if (inv.Count(c.item) < c.count) return false;
            return true;
        }

        public static bool Craft(Recipe r, Inventory inv)
        {
            if (!CanCraft(r, inv)) return false;
            foreach (var c in r.cost) inv.Remove(c.item, c.count);
            inv.Add(r.result, r.amount, false);
            GameEvents.RaiseToast($"制作成功：{ItemDatabase.Name(r.result)}");
            GameEvents.RaiseItemCrafted(r.result, r.amount);
            return true;
        }
    }
}
