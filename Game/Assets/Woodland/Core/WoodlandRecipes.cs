using System;
using UnityEngine;

public sealed class WoodlandRecipes : ScriptableObject
{
    [Serializable]
    public struct Ingredient
    {
        public Item Kind;
        [Min(1)] public int Amount;
    }

    [Serializable]
    public sealed class Recipe
    {
        public Item Output;
        public Item RequiredTool;
        [Min(.1f)] public float Seconds;
        public int Amount;
        public Ingredient[] Costs;
        public int Yield => Amount > 0 ? Amount : 1;
    }

    public Recipe[] Hand;
    public Recipe[] Bench;

    public Recipe Find(int output) => Find(Hand,output);
    public Recipe FindBench(int output) => Find(Bench,output);
    public Recipe FindAny(int output) => Find(output) ?? FindBench(output);

    static Recipe Find(Recipe[] list, int output)
    {
        if (list == null) return null;
        foreach (var recipe in list)
            if ((int)recipe.Output == output) return recipe;
        return null;
    }

    public static WoodlandRecipes Load() => Resources.Load<WoodlandRecipes>("WoodlandRecipes");
}

// Jobs belong to a player, independent of inventory visibility and movement.
public sealed class WoodlandCraft
{
    public WoodlandRecipes.Recipe Current { get; private set; }
    public double Finish { get; private set; }

    public BagResult Start(WoodlandInventory bag, WoodlandRecipes.Recipe recipe, double now)
    {
        if (Current != null) return BagResult.Busy;
        if (recipe == null) return BagResult.Gone;
        var result = bag.Craft(recipe,false);
        if (result != BagResult.Ok) return result;
        Current = recipe;
        Finish = now+recipe.Seconds;
        return BagResult.Ok;
    }

    public void Cancel() => Current = null;

    public void Restore(WoodlandRecipes.Recipe recipe, double remaining, double now)
    {
        Current = recipe;
        Finish = recipe == null ? 0 : now+Math.Max(0,remaining);
    }

    public bool Complete(WoodlandInventory bag, double now, out BagResult result, out ItemStack made)
    {
        result = BagResult.Ok;
        made = default;
        if (Current == null || now < Finish) return false;
        result = bag.Craft(Current,true);
        if (result == BagResult.Ok) made = new ItemStack(Current.Output,Current.Yield);
        Cancel();
        return true;
    }
}
