using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

public sealed class WoodlandTests
{
    [Test]
    public void EquipmentToolMotionLoadsAcceleratesAndReturnsToCarry()
    {
        foreach (bool pick in new[]{false,true})
        {
            var carry=WoodlandEquipmentMotion.Tool(pick,0f);
            var end=WoodlandEquipmentMotion.Tool(pick,1f);
            var wind=WoodlandEquipmentMotion.Tool(pick,WoodlandToolSwing.WindupPhase);
            var hit=WoodlandEquipmentMotion.Tool(pick,WoodlandToolSwing.ImpactPhase);
            Assert.AreEqual(carry.Palm,end.Palm);
            Assert.AreEqual(carry.Shaft,end.Shaft);
            Assert.Greater(wind.Palm.y,carry.Palm.y+.6f);
            Assert.Greater(hit.Palm.z,wind.Palm.z+.5f);
            Assert.Greater(wind.Yaw,hit.Yaw+20f);
            Assert.Greater(carry.Shaft.x,.65f);
            Assert.Greater(wind.Shaft.x,.3f);
            Assert.Less(hit.Shaft.x,-.25f);
            var follow=WoodlandEquipmentMotion.Tool(pick,WoodlandToolSwing.FollowThroughPhase);
            Assert.Less(follow.Shaft.x,-.6f);
            // Approximate lateral tool-head position relative to the shoulders.
            Assert.Greater(carry.Palm.x*.36f+carry.Shaft.x*.60f,.2f);
            Assert.Greater(wind.Palm.x*.36f+wind.Shaft.x*.60f,.2f);
            Assert.Less(hit.Palm.x*.36f+hit.Shaft.x*.60f,-.12f);
            Assert.Less(follow.Palm.x*.36f+follow.Shaft.x*.60f,-.12f);
            Assert.AreEqual(1f,wind.Wind,.0001f);
            Assert.AreEqual(0f,hit.Wind,.0001f);
            float span=WoodlandToolSwing.ImpactPhase-WoodlandToolSwing.WindupPhase;
            var early=WoodlandEquipmentMotion.Tool(pick,WoodlandToolSwing.WindupPhase+span*.1f);
            var late=WoodlandEquipmentMotion.Tool(pick,WoodlandToolSwing.ImpactPhase-span*.1f);
            Assert.Greater((hit.Palm-late.Palm).magnitude,(early.Palm-wind.Palm).magnitude*5f);
            for(int i=0;i<=100;i++)
            {
                var frame=WoodlandEquipmentMotion.Tool(pick,i/100f);
                if (i/100f<=WoodlandToolSwing.WindupPhase)
                    Assert.Greater(frame.Shaft.x,0f);
                Assert.AreEqual(1f,frame.Shaft.magnitude,.001f);
                Assert.AreEqual(1f,frame.Edge.magnitude,.001f);
                Assert.Less(Mathf.Abs(Vector3.Dot(frame.Shaft,frame.Edge)),.999f);
            }
        }
        Assert.Greater(WoodlandEquipmentMotion.Tool(true,WoodlandToolSwing.WindupPhase).Palm.y,
            WoodlandEquipmentMotion.Tool(false,WoodlandToolSwing.WindupPhase).Palm.y);
    }

    [Test]
    public void WeaponMuzzleUsesActualFrontCrossSection()
    {
        var bounds=new Bounds(Vector3.zero,new Vector3(2f,.6f,.4f));
        var points=new[]{new Vector3(-1,-.3f,-.2f),new Vector3(-1,.3f,.2f),
            new Vector3(1,.15f,.03f),new Vector3(1,.21f,.09f),new Vector3(.6f,0f,-.2f)};
        var pos=WoodlandEquipmentMotion.MuzzlePoint(bounds,Vector3.right,points,.68f,false);
        Assert.AreEqual(1f,pos.x,.0001f);
        Assert.AreEqual(.18f,pos.y,.0001f);
        Assert.AreEqual(.06f,pos.z,.0001f);
        pos=WoodlandEquipmentMotion.MuzzlePoint(bounds,Vector3.left,points,.68f,false);
        Assert.AreEqual(-1f,pos.x,.0001f);
        Assert.AreEqual(0f,pos.y,.0001f);
        // The muzzle may sit on either axis and either sign.
        var zBounds=new Bounds(Vector3.zero,new Vector3(.4f,.6f,2f));
        var zPoints=new[]{new Vector3(.02f,.14f,-1), new Vector3(.08f,.18f,-1),
            new Vector3(-.2f,-.3f,1),new Vector3(.2f,.3f,1)};
        pos=WoodlandEquipmentMotion.MuzzlePoint(zBounds,Vector3.back,zPoints,.68f,false);
        Assert.AreEqual(-1f,pos.z,.0001f);
        Assert.AreEqual(.05f,pos.x,.0001f);
        Assert.AreEqual(.16f,pos.y,.0001f);
        // Prefer the barrel over a tube below it on a shotgun.
        var shotgun=new[]{new Vector3(-1,-.3f,0),new Vector3(1,-.13f,-.03f),
            new Vector3(1,-.07f,.03f),new Vector3(1,.15f,-.03f),new Vector3(1,.21f,.03f)};
        pos=WoodlandEquipmentMotion.MuzzlePoint(bounds,Vector3.right,shotgun,.68f,true);
        Assert.AreEqual(.18f,pos.y,.0001f);
        pos=WoodlandEquipmentMotion.MuzzlePoint(zBounds,Vector3.forward,null,.75f,false);
        Assert.AreEqual(1f,pos.z,.0001f);
        Assert.AreEqual(.15f,pos.y,.0001f);
    }

    [Test]
    public void EquipmentCarryRaisesWithAimAndKeepsSprintClearance()
    {
        foreach(bool pistol in new[]{false,true})
        {
            var idle=WoodlandEquipmentMotion.Gun(pistol,false,0,0,0,20,0);
            var aim=WoodlandEquipmentMotion.Gun(pistol,false,1,0,0,20,0);
            var sprint=WoodlandEquipmentMotion.Gun(pistol,false,0,1,1,20,0);
            Assert.Less(aim.Down,idle.Down);
            Assert.AreEqual(20f,aim.Elevation,.0001f);
            Assert.AreEqual(0f,aim.Yaw,.0001f);
            Assert.Greater(sprint.Ahead,idle.Ahead);
            Assert.Less(sprint.Elevation,idle.Elevation);
        }
        var shoulder=Vector3.zero;
        var wrist=new Vector3(0,0,.8f);
        var shift=WoodlandEquipmentMotion.ReachCorrection(shoulder,wrist,.6f);
        Assert.AreEqual(.6f*.94f,(wrist+shift).magnitude,.0001f);
        Assert.AreEqual(Vector3.zero,WoodlandEquipmentMotion.ReachCorrection(shoulder,new Vector3(0,0,.3f),.6f));
        wrist=new Vector3(0,0,.02f);
        shift=WoodlandEquipmentMotion.ReachCorrection(shoulder,wrist,.6f);
        Assert.AreEqual(.6f*.25f,(wrist+shift).magnitude,.0001f);
        float stepped=0;
        for(int i=0;i<60;i++) stepped=WoodlandEquipmentMotion.Damp(stepped,1,8,1f/60f);
        Assert.AreEqual(WoodlandEquipmentMotion.Damp(0,1,8,1),stepped,.0001f);
    }

    [Test]
    public void AutomaticFireDoesNotDependOnMapAndUsesRackCooldown()
    {
        Assert.IsTrue(WoodlandArms.ContinuousFire(Item.Hmg,true));
        Assert.IsTrue(WoodlandArms.ContinuousFire(Item.Lmg,true));
        Assert.IsTrue(WoodlandArms.ContinuousFire(Item.ArmySmg,true));
        foreach (var weapon in WoodlandArms.RangeWeapons)
        {
            Assert.IsFalse(WoodlandArms.ContinuousFire(weapon,false));
            if (!WoodlandArms.Try(weapon,out var spec) || !spec.Automatic)
            {
                Assert.IsFalse(WoodlandArms.ContinuousFire(weapon,true));
                continue;
            }
            Assert.IsTrue(WoodlandArms.ContinuousFire(weapon,true));
            var bag = new WoodlandInventory();
            bag.Receive(new ItemStack(weapon,1));
            bag.Edit(BagAction.Swap,Slot(bag,weapon),0);
            var rack = new WoodlandRack();
            rack.Restore(weapon,3);
            Assert.AreEqual(BagResult.Ok,rack.Fire(bag,false,10));
            Assert.AreEqual(2,rack.Loaded(weapon));
            Assert.AreEqual(BagResult.Busy,rack.Fire(bag,false,10.001));
            Assert.AreEqual(BagResult.Busy,rack.Fire(bag,true,10+spec.Interval+.001));
            Assert.AreEqual(BagResult.Ok,rack.Fire(bag,false,10+spec.Interval+.001));
            Assert.AreEqual(1,rack.Loaded(weapon));
        }
        Assert.IsFalse(WoodlandArms.ContinuousFire(Item.Bow,true));
        Assert.IsFalse(WoodlandArms.ContinuousFire(Item.None,true));
    }

    [Test]
    public void AutomaticHeavyMgReloadConsumesAmmoOnlyOnce()
    {
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Hmg,1));
        Assert.IsTrue(WoodlandArms.Try(Item.Hmg,out var spec));
        bag.Receive(new ItemStack(spec.Ammo,12));
        bag.Edit(BagAction.Swap,Slot(bag,Item.Hmg),0);
        var rack = new WoodlandRack();
        Assert.AreEqual(BagResult.Ok,rack.Fire(bag,false,10));
        Assert.AreEqual(12,rack.Loaded(Item.Hmg));
        Assert.AreEqual(0,bag.Count(spec.Ammo));
        Assert.Greater(rack.ReloadUntil,10);
        Assert.AreEqual(BagResult.Busy,rack.Fire(bag,false,10.01));
        Assert.AreEqual(12,rack.Loaded(Item.Hmg));
        double finish = rack.ReloadUntil;
        Assert.AreEqual(BagResult.Ok,rack.Fire(bag,false,finish+.01));
        Assert.AreEqual(11,rack.Loaded(Item.Hmg));
        Assert.AreEqual(0,bag.Count(spec.Ammo));
        Assert.AreEqual(finish,rack.ReloadUntil);
    }

    [Test]
    public void ReloadIndicatorUsesActualServerIntervalAndExpires()
    {
        var empty = default(WoodlandReloadState);
        Assert.IsFalse(empty.Active());
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Pistol,1));
        bag.Receive(WoodlandArms.Packed(Item.MagPistol,4));
        bag.Edit(BagAction.Swap,Slot(bag,Item.Pistol),0);
        var gun = new WoodlandPistol();
        Assert.AreEqual(BagResult.Ok,gun.Reload(bag,10));
        var state = new WoodlandReloadState(10,gun.ReloadUntil,WoodlandGun.ReloadSeconds);
        Assert.IsTrue(state.Active());
        Assert.AreEqual(0,state.Progress(),.0001f);
        Assert.AreEqual(.5f,state.Progress(WoodlandGun.ReloadSeconds*.5f),.0001f);
        Assert.IsFalse(state.Active(WoodlandGun.ReloadSeconds));
        Assert.AreEqual(1,state.Progress(WoodlandGun.ReloadSeconds),.0001f);
        var later = new WoodlandReloadState(10+WoodlandGun.ReloadSeconds*.75,gun.ReloadUntil,WoodlandGun.ReloadSeconds);
        Assert.AreEqual(.75f,later.Progress(),.0001f);
        Assert.IsFalse(new WoodlandReloadState(20,gun.ReloadUntil,WoodlandGun.ReloadSeconds).Active());
    }

    [Test]
    public void ReloadIndicatorFollowsRackWeaponAndMagazineTiming()
    {
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.ArmySmg,1));
        bag.Receive(WoodlandArms.Packed(Item.MagArmySmg,4));
        bag.Edit(BagAction.Swap,Slot(bag,Item.ArmySmg),0);
        var rack = new WoodlandRack();
        Assert.AreEqual(BagResult.Ok,rack.Reload(bag,5));
        Assert.IsTrue(WoodlandArms.Try(Item.ArmySmg,out var spec));
        var state = rack.ReloadState(Item.ArmySmg,5);
        Assert.AreEqual(spec.Reload,state.Duration,.0001f);
        Assert.IsTrue(state.Active());
        Assert.IsFalse(rack.ReloadState(Item.Rifle,5).Active());
        Assert.IsFalse(rack.ReloadState(Item.ArmySmg,5+spec.Reload+.01f).Active());

        var mags = new WoodlandInventory();
        mags.Receive(WoodlandArms.Packed(Item.MagPistol,0));
        mags.Receive(new ItemStack(Item.Bullet,3));
        mags.Edit(BagAction.Swap,Slot(mags,Item.MagPistol),0);
        Assert.AreEqual(BagResult.Ok,rack.Reload(mags,20));
        var refill = rack.ReloadState(Item.MagPistol,20);
        Assert.AreEqual(WoodlandRack.MagazineFillSeconds,refill.Duration,.0001f);
        Assert.AreEqual(.5f,refill.Progress(WoodlandRack.MagazineFillSeconds*.5f),.0001f);
        Assert.IsFalse(refill.Active(WoodlandRack.MagazineFillSeconds));
    }

    [Test]
    public void FarmingSeedGrowthFertilizerAndHarvest()
    {
        foreach (var seed in new[] {Item.BerrySeed,Item.CornSeed,Item.CoffeeSeed})
        {
            var bag = new WoodlandInventory();
            var slots = new ItemStack[WoodlandInventory.Size+1];
            slots[WoodlandInventory.Bar] = new ItemStack(seed,1);
            slots[WoodlandInventory.Bar+1] = new ItemStack(Item.Fertilizer,2);
            bag.Load(slots,WoodlandInventory.Bar);
            SiteData bed = new() {Kind=SiteKind.Planter,Other=1};
            Assert.IsTrue(bed.Complete);
            Assert.AreEqual(Item.Planter,bed.Material);
            Assert.AreEqual(SiteResult.Planted,WoodlandFarming.Use(ref bed,bag));
            Assert.AreEqual(0,bag.Count(seed));
            Assert.AreEqual(seed,bed.CropSeed);
            Assert.AreEqual(SiteResult.NeedFertilizer,WoodlandFarming.Use(ref bed,bag));
            bag.Edit(BagAction.Select,0,1);
            Assert.AreEqual(SiteResult.Fertilized,WoodlandFarming.Use(ref bed,bag));
            Assert.AreEqual(1,bag.Count(Item.Fertilizer));
            Assert.AreEqual(SiteResult.CropGrowing,WoodlandFarming.Use(ref bed,bag));
            Assert.AreEqual(1,bag.Count(Item.Fertilizer));
            float quarter=WoodlandFarming.Seconds(seed)/4f;
            Assert.AreEqual(.25f,WoodlandFarming.Grow(seed,0,quarter,false),.0001f);
            Assert.AreEqual(.5f,WoodlandFarming.Grow(seed,0,quarter,true),.0001f);
            bed.Id=1;
            var sites = new WoodlandSites(null);
            sites.RestoreSite(1,bed,1,null,null);
            sites.TickPlants(quarter);
            bed=sites.Get(1).Data;
            Assert.AreEqual(.5f,bed.CropProgress,.0001f);
            // Restore a saved growing bed and continue rather than restarting growth.
            var restored = new WoodlandSites(null);
            restored.RestoreSite(1,bed,2,null,null);
            restored.TickPlants(quarter);
            bed=restored.Get(1).Data;
            Assert.AreEqual(1f,bed.CropProgress,.0001f);
            Assert.AreEqual(SiteResult.Harvested,WoodlandFarming.Use(ref bed,bag));
            Assert.AreEqual(WoodlandFarming.Yield(seed),bag.Count(WoodlandFarming.Crop(seed)));
            Assert.AreEqual(1,bag.Count(seed));
            Assert.AreEqual(Item.None,bed.CropSeed);
            Assert.AreEqual(0,bed.Fertilized);
        }
    }

    [Test]
    public void FarmingFullInventoryKeepsRipeCropAndBerrySeedChanceIsTenPercent()
    {
        var bag = new WoodlandInventory();
        var slots = new ItemStack[WoodlandInventory.Size+1];
        for(int i=0;i<WoodlandInventory.Size;i++) slots[i]=new ItemStack(Item.Wood,ItemStack.Limit(Item.Wood));
        bag.Load(slots,WoodlandInventory.Bar);
        var bed = new SiteData {Kind=SiteKind.Planter,Other=1,CropSeed=Item.CornSeed,CropProgress=1};
        Assert.AreEqual(SiteResult.CropFull,WoodlandFarming.Use(ref bed,bag));
        Assert.AreEqual(Item.CornSeed,bed.CropSeed);
        Assert.AreEqual(1f,bed.CropProgress);
        Assert.AreEqual(0,bag.Count(Item.Corn));
        int hits=0;
        for(int i=0;i<1000;i++) if(WoodlandFarming.BerrySeedRoll(i/1000.0)) hits++;
        Assert.AreEqual(100,hits);
        Assert.IsFalse(WoodlandFarming.BerrySeedRoll(.1));
    }

    [Test]
    public void FarmingDebugKitDoesNotChangeNormalLootOrStartingArmory()
    {
        var bag = new WoodlandInventory();
        Assert.AreEqual(BagResult.Ok,bag.Armory());
        Assert.AreEqual(0,bag.Count(Item.CornSeed));
        Assert.AreEqual(0,bag.Count(Item.CoffeeSeed));
        Assert.AreEqual(BagResult.Ok,bag.GardenKit());
        Assert.AreEqual(3,bag.Count(Item.CornSeed));
        Assert.AreEqual(3,bag.Count(Item.CoffeeSeed));
        Assert.AreEqual(0,bag.Count(Item.BerrySeed));
        Assert.AreEqual(BagResult.Ok,bag.GardenKit());
        Assert.AreEqual(3,bag.Count(Item.CornSeed));
        foreach (var loot in WoodlandPoi.LootPool)
            Assert.IsFalse(WoodlandFarming.Seed(loot.Kind));
    }

    [Test]
    public void PoiLootTiersAndCrateCountsAreCumulative()
    {
        int low=0, high=0;
        foreach(var entry in WoodlandPoi.LootPool) if(entry.Tier==0) low+=entry.Weight; else if(entry.Tier==1) high+=entry.Weight;
        Assert.AreEqual(70,low); Assert.AreEqual(30,high);
        Assert.AreEqual(1,WoodlandPoi.MaxCrates(0)); Assert.AreEqual(5,WoodlandPoi.MaxCrates(5));
        for(int i=1;i<=4;i++) Assert.AreEqual(3,WoodlandPoi.MaxCrates(i));
        var rng=new System.Random(843);
        var counts=new int[4]; int pistols=0;
        for(int i=0;i<10000;i++)
        {
            counts[WoodlandPoi.RollCrates(1,rng)]++;
            var tier0=WoodlandPoi.RollLoot(0,rng);
            Assert.IsFalse(tier0.Kind is Item.Pistol or Item.Charcoal or Item.Bullet);
            if(WoodlandPoi.RollLoot(1,rng).Kind==Item.Pistol) pistols++;
        }
        Assert.That(counts[1],Is.InRange(3700,4300)); Assert.That(counts[2],Is.InRange(3700,4300));
        Assert.That(counts[3],Is.InRange(1750,2250)); Assert.That(pistols,Is.InRange(500,700));
        var hut=WoodlandPoi.FillLoot(0,rng);
        Assert.AreEqual(Item.Bow,hut[0].Kind); Assert.AreEqual(10,hut[1].Count);
        for(int i=0;i<1000;i++)
        {
            var loot=WoodlandPoi.FillLoot(1,rng);
            int weapons=0, mags=0;
            foreach(var stack in loot) { if(stack.Kind==Item.Pistol) weapons++; if(stack.Kind==Item.MagPistol) mags++; }
            Assert.AreEqual(weapons,mags); Assert.AreEqual(2+mags,loot.Length);
        }
    }

    [Test]
    public void PoiCyclesUseResourceTimeAndWaitForBlockedRespawn()
    {
        var hut=new SavedPoi { Id=WoodlandPoi.HutId,Tier=0 };
        Assert.IsFalse(hut.Advance(10,false)); hut.Begin();
        Assert.AreEqual(WoodlandRegrowth.LooseSeconds,hut.Left);
        Assert.IsFalse(hut.Advance(hut.Left-1,false)); hut.Begin(); Assert.AreEqual(1,hut.Left);
        Assert.IsFalse(hut.Advance(1,true)); Assert.AreEqual(0,hut.Left);
        Assert.IsTrue(hut.Advance(1,false));
        var camp=new SavedPoi { Id=WoodlandPoi.CampId,Tier=1 }; camp.Begin();
        Assert.AreEqual(WoodlandRegrowth.FaunaSeconds,camp.Left);
        var special=new SavedPoi { Tier=5,RespawnOverride=99 }; special.Begin(); Assert.AreEqual(99,special.Left);
        var never=new SavedPoi { Tier=2,NoRespawn=true }; never.Begin(); Assert.AreEqual(-1,never.Left);
        Assert.IsFalse(never.Advance(5000,false));
    }

    [Test]
    public void WrecksArePublicNonBuildableSitesAndGuardsAreNotWildRestocks()
    {
        var sites=new WoodlandSites(null);
        var wreck=sites.PlantWreck(Vector3.zero,0,new[]{new ItemStack(Item.Axe,1)});
        Assert.IsTrue(wreck.Data.Complete && wreck.Data.Storage); Assert.AreEqual(0,wreck.Owner);
        Assert.IsFalse(wreck.Data.Demolishable); Assert.IsFalse(WoodlandBuildCatalog.Known(SiteKind.RobotWreck));
        sites.RemoveWreck(wreck.Data.Id); Assert.IsNull(sites.Get(wreck.Data.Id));
        var sounder=new WoodlandSounder(new WoodlandLayout(17,1000));
        int guard=sounder.PlantGuard(Vector3.zero,0,Vector3.zero);
        var boar=sounder.Get(guard); Assert.IsTrue(boar.PoiGuard);
        boar.Health=0; boar.Harvested=true; boar.RestockLeft=0;
        sounder.Restock(1000,_=>false);
        Assert.IsTrue(sounder.Boars.ContainsKey(guard));
    }

    [Test]
    public void TakeAllKeepsOverflowAndReturnsOnlyWhatFits()
    {
        var bag=new WoodlandInventory(); var slots=new ItemStack[WoodlandInventory.Size+1];
        for(int i=0;i<WoodlandInventory.Size;i++) slots[i]=new ItemStack(Item.Wood,50);
        slots[0]=new ItemStack(Item.Wood,47); bag.Load(slots,0);
        var chest=new WoodlandChest(); chest.Load(new[]{new ItemStack(Item.Wood,10),new ItemStack(Item.Berries,3)});
        Assert.AreEqual(BagResult.Partial,bag.TakeAll(chest)); Assert.AreEqual(7,chest[0].Count); Assert.AreEqual(3,chest[1].Count);
        Assert.AreEqual(50,bag[0].Count); Assert.AreEqual(BagResult.Full,bag.TakeAll(chest));
        bag=new WoodlandInventory(); Assert.AreEqual(BagResult.Looted,bag.TakeAll(chest));
        Assert.AreEqual(7,bag.Count(Item.Wood)); Assert.AreEqual(3,bag.Count(Item.Berries)); Assert.IsTrue(chest.Empty);
        var hearth=new WoodlandHearth(); hearth.Restore(new[]{new ItemStack(Item.Berries,4),new ItemStack(Item.Wood,5)},0,0,false);
        Assert.AreEqual(BagResult.Looted,bag.TakeAll(hearth)); Assert.AreEqual(7,bag.Count(Item.Berries)); Assert.AreEqual(12,bag.Count(Item.Wood));
        var furnace=new WoodlandFurnace(); var kiln=new ItemStack[WoodlandFurnace.Size]; kiln[WoodlandFurnace.Output]=new ItemStack(Item.Charcoal,3); furnace.Restore(kiln);
        Assert.AreEqual(BagResult.Looted,bag.TakeAll(furnace)); Assert.AreEqual(3,bag.Count(Item.Charcoal));
    }

    [Test]
    public void TakeAllCastChargesOnlyOccupiedSlotsAndLeavesNewSlots()
    {
        var chest = new WoodlandChest();
        var initial = new ItemStack[WoodlandChest.Size];
        initial[0] = new ItemStack(Item.Wood,50);
        initial[5] = new ItemStack(Item.Berries,3);
        initial[19] = new ItemStack(Item.Axe,1);
        chest.Load(initial);
        uint mask = WoodlandLootCast.Occupied(chest,null,null);
        Assert.AreEqual((1u<<0)|(1u<<5)|(1u<<19),mask);
        var cast = new WoodlandLootCast(); var bag = new WoodlandInventory();
        Assert.IsTrue(cast.Begin(4,mask,false,10));
        Assert.AreEqual(3,cast.Duration); Assert.AreEqual(4,cast.Container);
        Assert.IsFalse(cast.Ready(12.99)); Assert.IsTrue(cast.Ready(13));
        Assert.AreEqual(1.5f,cast.Remaining(11.5));
        Assert.IsFalse(cast.Begin(4,mask,false,11));
        Assert.AreEqual(0,bag.Count(Item.Wood));
        // Another player fills a previously empty slot while the cast runs.
        initial[7] = new ItemStack(Item.Stone,20); chest.Load(initial);
        Assert.AreEqual(BagResult.Partial,bag.TakeAll(chest,cast.Mask));
        Assert.AreEqual(50,bag.Count(Item.Wood)); Assert.AreEqual(3,bag.Count(Item.Berries));
        Assert.AreEqual(1,bag.Count(Item.Axe)); Assert.AreEqual(0,bag.Count(Item.Stone));
        Assert.AreEqual(20,chest[7].Count);
        cast.Cancel(); Assert.IsFalse(cast.Active); Assert.IsFalse(cast.Ready(100));
        Assert.IsFalse(cast.Begin(4,0,false,10));
        Assert.IsFalse(cast.Begin(4,mask,true,10));
    }

    [Test]
    public void TakeAllCastExemptsOnlyOwnCompletedClaimAndSupportsAllContainers()
    {
        var sites = new WoodlandSites(null);
        var flag = new SiteData { Id=1, Kind=SiteKind.Flag, Point=Vector3.zero, Rotation=1 };
        sites.RestoreSite(1,flag,1,null,null);
        Assert.IsFalse(sites.OwnClaim(1,Vector3.zero,Vector3.zero));
        flag.Wood=(byte)flag.WoodCost; flag.Other=(byte)flag.OtherCost;
        sites.RestoreSite(1,flag,2,null,null);
        Assert.IsTrue(sites.OwnClaim(1,new Vector3(35,0,0),new Vector3(3,0,5)));
        Assert.IsFalse(sites.OwnClaim(2,Vector3.zero,Vector3.zero));
        Assert.IsFalse(sites.OwnClaim(1,Vector3.zero,new Vector3(30,0,30)));
        Assert.IsFalse(sites.OwnClaim(1,new Vector3(43,0,0),Vector3.zero));
        Assert.IsFalse(sites.OwnClaim(0,Vector3.zero,Vector3.zero));
        var hearth=new WoodlandHearth(); hearth.Restore(new[]{new ItemStack(Item.Berries,4),new ItemStack(Item.Wood,5)},0,0,false);
        var furnace=new WoodlandFurnace(); var kiln=new ItemStack[WoodlandFurnace.Size];
        kiln[WoodlandFurnace.Output]=new ItemStack(Item.Charcoal,3); furnace.Restore(kiln);
        var cast=new WoodlandLootCast();
        Assert.IsTrue(cast.Begin(2,WoodlandLootCast.Occupied(null,hearth,null),false,0));
        Assert.AreEqual(2,cast.Duration); cast.Cancel();
        Assert.IsTrue(cast.Begin(3,WoodlandLootCast.Occupied(null,null,furnace),false,0));
        Assert.AreEqual(1,cast.Duration); cast.Cancel();
        Assert.IsFalse(cast.Begin(3,WoodlandLootCast.Occupied(null,null,furnace),true,0));
        Assert.AreEqual(BagResult.Looted,new WoodlandInventory().TakeAll(furnace));
    }

    [Test]
    public void SalvageUsesRecipeAndNeverLosesItemsWhenBagIsFull()
    {
        var recipe=new WoodlandRecipes.Recipe { Output=Item.Axe, Costs=new[]{
            new WoodlandRecipes.Ingredient { Kind=Item.Stone,Amount=3 },
            new WoodlandRecipes.Ingredient { Kind=Item.Fibre,Amount=2 },
            new WoodlandRecipes.Ingredient { Kind=Item.Handle,Amount=1 } } };
        var bag=new WoodlandInventory(); var slots=new ItemStack[WoodlandInventory.Size+1];
        for(int i=0;i<WoodlandInventory.Size;i++) slots[i]=new ItemStack(Item.Wood,50);
        var axe=new ItemStack(Item.Axe,1); slots[0]=axe; bag.Load(slots,0);
        Assert.AreEqual(BagResult.Full,bag.Salvage(0,axe,recipe)); Assert.AreEqual(Item.Axe,bag[0].Kind);
        slots[1]=default; bag.Load(slots,0);
        Assert.AreEqual(BagResult.Gone,bag.Salvage(0,new ItemStack(Item.Pick,1),recipe));
        Assert.AreEqual(BagResult.Ok,bag.Salvage(0,axe,recipe));
        Assert.AreEqual(0,bag.Count(Item.Axe)); Assert.AreEqual(1,bag.Count(Item.Stone)); Assert.AreEqual(1,bag.Count(Item.Fibre));
        Assert.AreEqual(0,bag.Count(Item.Handle)); Assert.AreEqual(BagResult.Gone,bag.Salvage(0,axe,recipe));
        var batch=new WoodlandRecipes.Recipe { Output=Item.Arrow,Amount=3,Costs=new[]{new WoodlandRecipes.Ingredient{Kind=Item.Wood,Amount=1}} };
        Assert.AreEqual(0,WoodlandInventory.SalvageYield(new ItemStack(Item.Arrow,3),batch).Count);
        Assert.AreEqual(1,WoodlandInventory.SalvageYield(new ItemStack(Item.Arrow,6),batch)[0].Count);
    }

    [Test]
    public void FoundationWithStairCanUpgradeWithoutReplacingTheStair()
    {
        var sites = new WoodlandSites(null);
        var foundation = new SiteData { Id=1, Grid=10, Kind=SiteKind.Floor, Point=Vector3.zero };
        foundation.Wood = (byte)foundation.WoodCost;
        var stair = new SiteData { Id=2, Grid=10, Kind=SiteKind.StraightStair, Point=Vector3.zero };
        stair.Wood = (byte)stair.WoodCost;
        sites.RestoreSite(1,foundation,1,null,null);
        sites.RestoreSite(1,stair,1,null,null);
        Assert.IsTrue(WoodlandSites.HostsStair(foundation,stair));
        Assert.AreSame(sites.Get(1),WoodlandSites.FoundationUnder(sites.All,sites.Get(2)));
        var differentStorey = stair;
        differentStorey.Level++;
        Assert.IsFalse(WoodlandSites.HostsStair(foundation,differentStorey));
        var walkwayStair = stair;
        walkwayStair.Lane = 2;
        Assert.IsFalse(WoodlandSites.HostsStair(foundation,walkwayStair));
        bool charged = WoodlandBuildCatalog.ChargeMaterials;
        try
        {
            WoodlandBuildCatalog.ChargeMaterials = true;
            var bag = new WoodlandInventory();
            bag.Receive(new ItemStack(Item.Stone,WoodlandBuildCatalog.FloorUpgradeStone));
            Assert.AreEqual(SiteResult.NotOwner,sites.Interact(2,Vector3.zero,1,SiteAction.Upgrade,bag));
            Assert.AreEqual(SiteResult.Upgraded,sites.Interact(1,Vector3.zero,1,SiteAction.Upgrade,bag));
            Assert.AreEqual(0,bag.Count(Item.Stone));
            Assert.AreEqual(1,sites.Get(1).Data.Grade);
            Assert.AreEqual(0,sites.Get(2).Data.Grade);
            Assert.AreEqual(stair,sites.Get(2).Data);
        }
        finally { WoodlandBuildCatalog.ChargeMaterials = charged; }
    }

    [Test]
    public void WeaponAccessoriesAreEmptyUntilRegisteredAndBowHasNoSlot()
    {
        Assert.IsTrue(WoodlandAccessories.HasSlot(Item.Pistol));
        Assert.IsTrue(WoodlandAccessories.HasSlot(Item.Rifle));
        Assert.IsTrue(WoodlandAccessories.HasSlot(Item.Spear));
        Assert.IsTrue(WoodlandAccessories.HasSlot(Item.CombatKnife));
        Assert.IsFalse(WoodlandAccessories.HasSlot(Item.Bow));
        Assert.IsFalse(WoodlandAccessories.HasSlot(Item.Arrow));
        Assert.IsFalse(WoodlandAccessories.HasSlot(Item.MagRifle));
        Assert.IsFalse(WoodlandAccessories.HasSlot(Item.Pick));
        var bag = new WoodlandInventory();
        var slots = new ItemStack[WoodlandInventory.Size+1];
        slots[0] = new ItemStack(Item.Rifle,1);
        slots[1] = new ItemStack(Item.Handle,2);
        bag.Load(slots,WoodlandInventory.Bar);
        bag.Edit(BagAction.Click,1);
        Assert.AreEqual(BagResult.InvalidAccessory,bag.EditAccessory(0,bag[0]));
        Assert.AreEqual(Item.None,bag[0].Accessory);
        Assert.AreEqual(2,bag[WoodlandInventory.Cursor].Count);
        Assert.AreEqual(Item.None,new SavedStack { Kind=(byte)Item.Rifle,Count=1 }.ToStack().Accessory);
    }

    [Test]
    public void AccessoryBelongsToOneWeaponThroughInventoryChestDropAndSave()
    {
        // Test-only compatibility rule. Handle stands in for another accessory.
        var field = typeof(WoodlandAccessories).GetField("compatible",
            System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
        var rules = (Dictionary<Item,Item[]>)field.GetValue(null);
        rules.Add(Item.Handle,new[] {Item.Pistol});
        try
        {
            var bag = new WoodlandInventory();
            var slots = new ItemStack[WoodlandInventory.Size+1];
            slots[0] = slots[1] = new ItemStack(Item.Pistol,1);
            slots[2] = new ItemStack(Item.Handle,2);
            bag.Load(slots,WoodlandInventory.Bar);
            bag.Edit(BagAction.Click,2);
            Assert.AreEqual(BagResult.Ok,bag.EditAccessory(0,bag[0]));
            Assert.AreEqual(Item.Handle,bag[0].Accessory);
            Assert.AreEqual(Item.None,bag[1].Accessory);
            Assert.AreEqual(1,bag[WoodlandInventory.Cursor].Count);
            Assert.AreEqual(BagResult.AccessoryOccupied,bag.EditAccessory(0,bag[0]));
            bag.Edit(BagAction.Close);
            bag.Edit(BagAction.Swap,0,0);
            Assert.AreEqual(Item.Handle,bag[WoodlandInventory.Bar].Accessory);
            var chest = new WoodlandChest();
            Assert.AreEqual(BagResult.Ok,bag.Exchange(chest,BagAction.Transfer,WoodlandInventory.Bar,default));
            Assert.AreEqual(Item.Handle,chest[0].Accessory);
            Assert.AreEqual(BagResult.Gone,bag.Exchange(chest,BagAction.Transfer,WoodlandChest.Start,new ItemStack(Item.Pistol,1)));
            Assert.AreEqual(BagResult.Ok,bag.Exchange(chest,BagAction.Transfer,WoodlandChest.Start,chest[0]));
            Assert.AreEqual(Item.Handle,bag[0].Accessory);
            var dropped = bag.Drop(0,true);
            Assert.AreEqual(Item.Handle,dropped.Accessory);
            var restored = SavedStack.From(dropped).ToStack();
            Assert.IsTrue(restored.Same(dropped));
            Assert.AreEqual(BagResult.Ok,bag.Receive(restored));
            Assert.AreEqual(BagResult.Ok,bag.EditAccessory(0,bag[0]));
            Assert.AreEqual(Item.None,bag[0].Accessory);
            Assert.AreEqual(Item.Handle,bag[WoodlandInventory.Cursor].Kind);
            Assert.AreEqual(Item.None,bag[1].Accessory);
        }
        finally { rules.Remove(Item.Handle); }
    }

    [Test]
    public void LaserAttachmentHalvesAimedSpreadOnly()
    {
        Assert.IsTrue(WoodlandAccessories.Fits(Item.Pistol,Item.Laser));
        Assert.IsTrue(WoodlandAccessories.Fits(Item.Rifle,Item.Laser));
        Assert.IsTrue(WoodlandAccessories.Fits(Item.ArmyShotgun,Item.Laser));
        Assert.IsFalse(WoodlandAccessories.Fits(Item.Bow,Item.Laser));
        Assert.IsFalse(WoodlandAccessories.Fits(Item.Spear,Item.Laser));
        Assert.IsFalse(WoodlandAccessories.Fits(Item.CombatKnife,Item.Laser));
        Assert.AreEqual(1,ItemStack.Limit(Item.Laser));
        var bag = new WoodlandInventory();
        var slots = new ItemStack[WoodlandInventory.Size+1];
        slots[0] = new ItemStack(Item.Pistol,1);
        slots[1] = new ItemStack(Item.Laser,1);
        bag.Load(slots,WoodlandInventory.Bar);
        var plain = bag[0];
        bag.Edit(BagAction.Click,1);
        Assert.AreEqual(BagResult.Ok,bag.EditAccessory(0,plain));
        var fitted = bag[0];
        Assert.AreEqual(Item.Laser,fitted.Accessory);
        Assert.IsTrue(SavedStack.From(fitted).ToStack().Same(fitted));
        Assert.AreEqual(WoodlandArms.SpreadCone(.2f,true,plain)*.5f,
            WoodlandArms.SpreadCone(.2f,true,fitted),.00001f);
        Assert.AreEqual(WoodlandArms.SpreadCone(.2f,false,plain),
            WoodlandArms.SpreadCone(.2f,false,fitted),.00001f);
        Assert.AreEqual(BagResult.Ok,bag.EditAccessory(0,fitted));
        Assert.AreEqual(Item.Laser,bag[WoodlandInventory.Cursor].Kind);
        Assert.AreEqual(WoodlandArms.SpreadCone(.2f,true,plain),
            WoodlandArms.SpreadCone(.2f,true,bag[0]),.00001f);
    }

    [Test]
    public void RangePoiStationsAreOutsideFiringLanes()
    {
        var hut = WoodlandPoi.RangeHutCentre;
        var camp = WoodlandPoi.RangeCampCentre;
        Assert.Greater(hut.x-WoodlandPoi.ReserveX,9f);
        Assert.Greater(camp.x-WoodlandPoi.CampReserve,9f);
        Assert.Greater(camp.x-WoodlandPoi.CampReserve,hut.x+WoodlandPoi.ReserveX);
    }

    [Test]
    public void ToolSwingResolvesOnceAtContactAndKeepsOriginalCadence()
    {
        foreach (var kind in new[] { Item.Axe, Item.Pick })
        {
            double now = 10;
            var swing = new WoodlandToolSwing();
            var bag = new WoodlandInventory();
            Assert.IsTrue(swing.Begin(kind,now,bag.NextStrike));
            Assert.IsFalse(swing.Begin(kind,now+.1,bag.NextStrike));
            Assert.AreEqual(1f,swing.Remaining(kind,now),.001f);
            double contact = now+WoodlandInventory.StrikeInterval*WoodlandToolSwing.ImpactPhase;
            Assert.IsFalse(swing.TakeImpact(kind,contact-.001));
            Assert.IsTrue(swing.TakeImpact(kind,contact));
            Assert.IsFalse(swing.TakeImpact(kind,contact+.01));
            Assert.IsTrue(swing.Active(contact));
            Assert.AreEqual(1f-WoodlandToolSwing.ImpactPhase,swing.Remaining(kind,contact),.001f);
            bag.CompleteToolSwing(swing.End);
            Assert.IsFalse(swing.Begin(kind,swing.End-.001,bag.NextStrike));
            Assert.IsTrue(swing.Begin(kind,swing.End,bag.NextStrike));
            Assert.IsFalse(swing.TakeImpact(Item.Bow,swing.End));
            Assert.IsFalse(swing.Pending);
            Assert.AreEqual(0f,swing.Remaining(kind,swing.End));
        }
    }

    [Test]
    public void HutChestHasBowAndTenArrowsAndIsNotRefilledAfterRestore()
    {
        var sites = new WoodlandSites(null);
        var point = WoodlandPoi.LootSlot(0);
        var site = sites.EnsureHutChest(point,out bool created);
        Assert.IsTrue(created);
        Assert.AreEqual(0,site.Owner);
        Assert.IsTrue(site.Data.Complete && site.Data.Storage);
        Assert.AreEqual(Item.Bow,site.Chest[0].Kind);
        Assert.AreEqual(1,site.Chest[0].Count);
        Assert.AreEqual(Item.Arrow,site.Chest[1].Kind);
        Assert.AreEqual(10,site.Chest[1].Count);
        for (int i=2;i<WoodlandChest.Size;i++) Assert.AreEqual(0,site.Chest[i].Count);
        Assert.AreSame(site,sites.EnsureHutChest(point,out created));
        Assert.IsFalse(created);
        site.Chest.Load(null);
        var restored = new WoodlandSites(null);
        var chest = new WoodlandChest();
        chest.Load(site.Chest.Dump());
        restored.RestoreSite(site.Owner,site.Data,site.Revision,chest,null);
        var after = restored.EnsureHutChest(point,out created);
        Assert.IsFalse(created);
        Assert.AreEqual(site.Data.Id,after.Data.Id);
        Assert.IsTrue(after.Chest.Empty);
    }

    [Test]
    public void InfiniteStaminaAllowsSprintWithoutStoppingHungerOrNormalDrain()
    {
        var life = new WoodlandSurvival();
        life.Tick(4.5,true,true);
        Assert.IsTrue(life.Exhausted);
        double before = life.Food;
        life.Tick(20,true,true,false,true);
        Assert.IsTrue(life.Sprinting);
        Assert.IsFalse(life.Exhausted);
        Assert.AreEqual(1d,life.Stamina);
        Assert.AreEqual(before-20,life.Food);
        life.Tick(1,true,true);
        Assert.Less(life.Stamina,1d);
    }

    [Test]
    public void WoodlandHutHasAReservedWalkableInteriorAndThreeLootSlots()
    {
        foreach (int size in new[] {1000,2000,4000})
        {
            var layout = new WoodlandLayout(2031,size);
            var centre = WoodlandPoi.HutCentre(layout);
            Assert.Greater(layout.EdgeDistance(centre.x,centre.y),WoodlandPoi.ReserveZ);
            Assert.IsTrue(WoodlandPoi.Reserved(layout,centre.x,centre.y));
            Assert.IsFalse(WoodlandPoi.Reserved(layout,0,layout.ClearingZ));
        }
        var parts = new List<WoodlandPoi.Part>(WoodlandPoi.Solids());
        // A 62 cm wide standing character can walk straight through the doorway.
        for (float z=-3.3f;z<1.6f;z+=.15f)
        {
            var player = new Bounds(new Vector3(0,WoodlandPoi.Floor+.925f,z),new Vector3(.62f,1.85f,.62f));
            foreach (var part in parts)
                if (part.Sight) Assert.IsFalse(player.Intersects(new Bounds(part.Centre,part.Size)),"entrance blocked at "+z);
        }
        Assert.AreEqual(3,WoodlandPoi.LootSlotCount);
        for(int i=0;i<WoodlandPoi.LootSlotCount;i++)
        {
            var slot = WoodlandPoi.LootSlot(i);
            Assert.IsTrue(WoodlandPoi.Interior(slot));
            var crate = new Bounds(slot+Vector3.up*.4f,new Vector3(.8f,.8f,.8f));
            foreach (var part in parts)
                if (part.Sight) Assert.IsFalse(crate.Intersects(new Bounds(part.Centre,part.Size)));
        }
    }

    static int Construct(WoodlandSites sites, SiteKind kind, Vector3 point, byte rotation=0)
    {
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Wood,7));
        bag.Receive(new ItemStack(Item.Fibre,6));
        bag.Receive(new ItemStack(Item.Stone,12));
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,point,kind,point,rotation));
        int id = 0;
        foreach (var site in sites.All) id = Mathf.Max(id,site.Data.Id);
        Assert.AreEqual(SiteResult.Completed,sites.Interact(1,point,id,SiteAction.Pay,bag));
        return id;
    }

    static Vector3 Tile(int x, int z, float y = 0) =>
        new(x*WoodlandGrid.Size,y,z*WoodlandGrid.Size);

    static bool FloorAt(WoodlandSites sites, Vector3 point)
    {
        foreach (var site in sites.All)
            if (site.Data.Floor && site.Data.Complete && (site.Data.Point-point).sqrMagnitude < .001f)
                return true;
        return false;
    }

    static bool WallAt(WoodlandSites sites, Vector3 point)
    {
        foreach (var site in sites.All)
            if (site.Data.Edge && site.Data.Complete && (site.Data.Point-point).sqrMagnitude < .04f)
                return true;
        return false;
    }

    static void Wall(WoodlandSites sites, Vector3 point, byte rotation = 0)
    {
        if (!WallAt(sites,point)) Construct(sites,SiteKind.Wall,point,rotation);
    }

    static void Enclose(WoodlandSites sites, Vector3 tile)
    {
        foreach (var side in new[] { Vector3.left,Vector3.right,Vector3.forward,Vector3.back })
            Construct(sites,SiteKind.Wall,tile+side*WoodlandGrid.Half);
    }

    static void Pad(WoodlandSites sites, Vector3 origin, int minX, int maxX, int minZ, int maxZ, byte rotation = 0)
    {
        var basis = Quaternion.Euler(0,rotation*45,0);
        for (int x=minX; x<=maxX; x++)
        for (int z=minZ; z<=maxZ; z++)
        {
            var point = origin+basis*new Vector3(x*WoodlandGrid.Size,0,z*WoodlandGrid.Size);
            if (FloorAt(sites,point)) continue;
            bool deck = false;
            foreach (var site in sites.All)
                if (site.Data.Kind == SiteKind.Deck && (site.Data.Point-point).sqrMagnitude < .001f)
                { deck = true; break; }
            if (!deck) Construct(sites,SiteKind.Floor,point,rotation);
        }
    }

    static void EncloseRect(WoodlandSites sites, Vector3 origin, int minX, int maxX, int minZ, int maxZ, byte rotation = 0)
    {
        Pad(sites,origin,minX,maxX,minZ,maxZ,rotation);
        var basis = Quaternion.Euler(0,rotation*45,0);
        for (int x=minX; x<=maxX; x++)
        {
            Wall(sites,origin+basis*new Vector3(x*WoodlandGrid.Size,0,minZ*WoodlandGrid.Size-WoodlandGrid.Half),rotation);
            Wall(sites,origin+basis*new Vector3(x*WoodlandGrid.Size,0,maxZ*WoodlandGrid.Size+WoodlandGrid.Half),rotation);
        }
        for (int z=minZ; z<=maxZ; z++)
        {
            Wall(sites,origin+basis*new Vector3(minX*WoodlandGrid.Size-WoodlandGrid.Half,0,z*WoodlandGrid.Size),rotation);
            Wall(sites,origin+basis*new Vector3(maxX*WoodlandGrid.Size+WoodlandGrid.Half,0,z*WoodlandGrid.Size),rotation);
        }
    }

    static void EncloseTurn(WoodlandSites sites, Vector3 origin, byte rotation = 0) =>
        EncloseRect(sites,origin,-1,1,-1,1,rotation);

    static void StraightRun(WoodlandSites sites, Vector3 origin, byte rotation = 0)
    {
        Pad(sites,origin,0,0,-1,3,rotation);
        EncloseRect(sites,origin,0,0,-1,3,rotation);
    }

    static WoodlandInventory Materials()
    {
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Wood,20));
        bag.Receive(new ItemStack(Item.Fibre,10));
        bag.Receive(new ItemStack(Item.Stone,10));
        return bag;
    }

    [TestCase(SiteKind.TurnStair)]
    [TestCase(SiteKind.StraightStair)]
    public void StairwellRetainsWallSeatsWithoutCoveringFlights(SiteKind kind)
    {
        bool Covered(float x, float z)
        {
            int dx = Mathf.RoundToInt(x/WoodlandGrid.Size), dz = Mathf.RoundToInt(z/WoodlandGrid.Size);
            foreach (var panel in WoodlandStairs.TilePanels(kind,0,dx,dz))
                if (panel.Contains(new Vector2(x-dx*WoodlandGrid.Size,z-dz*WoodlandGrid.Size))) return true;
            return false;
        }
        float rim = WoodlandGrid.LegacySize/2-.04f;
        for (int i=0; i<80; i++)
        {
            float p = -rim+i*(2*rim/79);
            Assert.IsTrue(Covered(-rim,p));
            if (kind == SiteKind.TurnStair) Assert.IsTrue(Covered(p,rim));
            else Assert.IsTrue(Covered(rim,p));
        }
        if (kind == SiteKind.TurnStair)
        {
            Assert.IsFalse(Covered(-1.85f,0));
            Assert.IsFalse(Covered(-1.3f,1.3f));
            Assert.IsFalse(Covered(0,1.85f));
        }
        else
        {
            Assert.IsFalse(Covered(0,0));
            Assert.IsFalse(Covered(0,1.98f));
            Assert.IsTrue(Covered(-WoodlandGrid.Half+.01f,0));
            bool hole = false, rimmed = false;
            foreach (var panel in WoodlandStairs.TilePanels(kind,0,0,0))
                if (panel.Contains(new Vector2(0,0))) hole = true;
            foreach (var panel in WoodlandStairs.TilePanels(kind,0,0,-1))
                if (panel.Contains(new Vector2(-WoodlandGrid.Half+.04f,0))) rimmed = true;
            Assert.IsFalse(hole);
            Assert.IsTrue(rimmed);
        }
    }

    [Test]
    public void TurnStairFlightTilesStayOpenWhileTheCentreRemainsDeck()
    {
        float Area(SiteKind kind, int dx, int dz)
        {
            float area = 0;
            foreach (var panel in WoodlandStairs.TilePanels(kind,0,dx,dz))
                area += panel.width*panel.height;
            return area;
        }
        float tile = WoodlandGrid.Size*WoodlandGrid.Size;
        Assert.Less(Area(SiteKind.TurnStair,-1,0),tile*.2f);
        Assert.Less(Area(SiteKind.TurnStair,0,1),tile*.2f);
        Assert.AreEqual(tile,Area(SiteKind.TurnStair,0,0),.001f);
        Assert.Less(Area(SiteKind.StraightStair,0,0),tile*.2f);
        Assert.Less(Area(SiteKind.StraightStair,0,1),tile*.2f);
        var deck = new SiteData { Kind = SiteKind.Deck, Grid = 4, Level = 1, Point = new Vector3(-WoodlandGrid.Size,3,0) };
        var stair = new WoodlandSites.Site { Data = new SiteData {
            Id = 8, Kind = SiteKind.TurnStair, Grid = 4, Level = 0, Point = Vector3.zero, Wood = 5
        }};
        Assert.AreEqual(0,WoodlandStairs.FindStair(System.Array.Empty<WoodlandSites.Site>(),deck).Id);
        Assert.AreEqual(8,WoodlandStairs.FindStair(new[] { stair },deck).Id);
        Assert.AreEqual(new Vector2Int(-1,0),WoodlandStairs.DeckOffset(deck,stair.Data));
    }

    [Test]
    public void ExteriorStairDoesNotRevealTheHouseBeforeEntry()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        int flag = Construct(sites,SiteKind.Flag,Vector3.zero);
        Enclose(sites,Vector3.zero);
        Pad(sites,Vector3.zero,0,0,-4,-1);
        int porch = 0;
        foreach (var site in sites.All)
            if (site.Data.Kind == SiteKind.Floor && (site.Data.Point-Vector3.back*WoodlandGrid.LegacySize).sqrMagnitude < .001f)
                porch = site.Data.Id;
        Construct(sites,SiteKind.StraightStair,Vector3.back*WoodlandGrid.LegacySize);
        int door = Construct(sites,SiteKind.Wall,Vector3.back*WoodlandGrid.Half+Vector3.up*3);
        var cut = new WoodlandCutaway();
        cut.Begin(sites.Get(porch).Data);
        foreach (var site in sites.All) cut.Include(site.Data);
        Assert.IsFalse(cut.Overhead(sites.Get(-1).Data));
        Assert.IsFalse(cut.Overhead(sites.Get(door).Data));
        int south = 0;
        foreach (var site in sites.All)
            if (site.Data.Edge && site.Data.Level == 0 && site.Data.Cell == Vector2Int.down) south = site.Data.Id;
        Assert.IsFalse(cut.LowerWall(sites.Get(south).Data,Vector3.back*WoodlandGrid.LegacySize,Vector3.forward*6));
        cut.Begin(sites.Get(flag).Data);
        foreach (var site in sites.All) cut.Include(site.Data);
        Assert.IsTrue(cut.Overhead(sites.Get(-1).Data));
        Assert.IsTrue(cut.LowerWall(sites.Get(south).Data,Vector3.zero,Vector3.back*6));
    }

    [Test]
    public void CutawayFollowsRoomFootprintAndProtectsNeighbouringRooms()
    {
        var cut = new WoodlandCutaway();
        var floor = new SiteData { Kind=SiteKind.Floor, Wood=5, Grid=1, Room=1, Rotation=1 };
        var next = floor;
        next.Cell = Vector2Int.right*2;
        var neighbour = floor;
        neighbour.Cell = Vector2Int.left*2;
        neighbour.Room = 2;
        var roof = new SiteData { Kind=SiteKind.Deck, Grid=1, Level=1, Cell=next.Cell };
        var partition = new SiteData { Kind=SiteKind.Wall, Grid=1, Cell=Vector2Int.left,
            Rotation=7, Point=floor.Basis*Vector3.left*WoodlandGrid.Half };
        partition.Wood = 3;
        cut.Begin(floor);
        cut.Include(neighbour);
        cut.Include(next);
        cut.Include(floor);
        cut.Include(partition);
        Assert.IsTrue(cut.Overhead(roof));
        roof.Cell = neighbour.Cell;
        Assert.IsFalse(cut.Overhead(roof));
        Assert.IsFalse(cut.Hidden(roof));
        Assert.IsTrue(cut.SolidRoof(roof));
        Assert.IsFalse(cut.LowerWall(partition,Vector3.zero,partition.Point*3));
        var bed = new SiteData { Kind=SiteKind.Bed, Grid=1, Level=1, Point=floor.Basis*Vector3.left*WoodlandGrid.Size };
        Assert.IsFalse(cut.Overhead(bed));
        Assert.IsTrue(cut.Hidden(bed));
        bed.Point = -bed.Point;
        Assert.IsTrue(cut.Overhead(bed));
        Assert.IsTrue(cut.Hidden(bed));
        bed.Grid = 2;
        Assert.IsFalse(cut.Overhead(bed));
        Assert.IsFalse(cut.Hidden(bed));
        var upstairs = new SiteData { Kind=SiteKind.Wall, Grid=1, Level=1, Cell=Vector2Int.left };
        Assert.IsTrue(cut.Hidden(upstairs));
        var cap = new SiteData { Kind=SiteKind.Deck, Grid=1, Level=2, Cell=neighbour.Cell };
        Assert.IsTrue(cut.Hidden(cap));
    }

    [Test]
    public void ClosedNeighbourRoomsKeepTheirRoofAndHideTheStoreyAbove()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        int flag = Construct(sites,SiteKind.Flag,Vector3.zero);
        EncloseTurn(sites,Vector3.zero);
        var wingAt = Tile(3,0);
        EncloseTurn(sites,wingAt);
        int wing = 0;
        foreach (var site in sites.All)
            if (site.Data.Floor && (site.Data.Point-wingAt).sqrMagnitude < .001f) wing = site.Data.Id;
        int stair = Construct(sites,SiteKind.TurnStair,wingAt);
        int upper = Construct(sites,SiteKind.Wall,wingAt+Vector3.right*(WoodlandGrid.Size+WoodlandGrid.Half)+Vector3.up*3);
        SiteData DeckAt(Vector2Int cell, int level)
        {
            foreach (var site in sites.All)
                if (site.Data.Kind == SiteKind.Deck && site.Data.Cell == cell && site.Data.Level == level)
                    return site.Data;
            Assert.Fail();
            return default;
        }
        var cut = new WoodlandCutaway();
        void LookFrom(int id)
        {
            cut.Begin(sites.Get(id).Data);
            foreach (var site in sites.All) cut.Include(site.Data);
        }
        LookFrom(flag);
        var roof = DeckAt(sites.Get(wing).Data.Cell,1);
        Assert.AreEqual(SiteKind.TurnStair,roof.Opening);
        Assert.IsFalse(cut.Hidden(roof));
        Assert.IsTrue(cut.SolidRoof(roof));
        Assert.IsTrue(cut.Hidden(sites.Get(stair).Data));
        Assert.IsTrue(cut.Hidden(sites.Get(upper).Data));
        Assert.IsTrue(cut.Hidden(sites.Get(-1).Data));
        var bag = new WoodlandInventory();
        int door = 0;
        foreach (var site in sites.All)
            if (site.Data.Edge && site.Data.Cell == new Vector2Int(3,0)) door = site.Data.Id;
        Assert.AreEqual(SiteResult.WallChanged,sites.Interact(1,sites.Get(door).Data.Point,door,SiteAction.CutWindow,bag));
        LookFrom(flag);
        Assert.IsFalse(cut.Hidden(sites.Get(stair).Data));
        Assert.IsFalse(cut.SolidRoof(roof));
        Assert.IsTrue(cut.Hidden(sites.Get(upper).Data));
        LookFrom(wing);
        Assert.IsFalse(cut.Hidden(sites.Get(stair).Data));
        Assert.IsTrue(cut.Hidden(roof));
        Assert.IsFalse(cut.SolidRoof(roof));
    }

    [Test]
    public void FrontRoomLeavesTheCameraWithoutOpeningItsInterior()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        int flag = Construct(sites,SiteKind.Flag,Vector3.zero);
        EncloseTurn(sites,Vector3.zero);
        EncloseTurn(sites,Tile(0,-3));
        EncloseTurn(sites,Tile(3,0));
        int front = 0, crate = Construct(sites,SiteKind.WoodCrate,Tile(0,-3));
        foreach (var site in sites.All)
            if (site.Data.Floor && (site.Data.Point-Tile(0,-3)).sqrMagnitude < .001f) front = site.Data.Id;
        SiteData WallAt(Vector2Int cell)
        {
            foreach (var site in sites.All)
                if (site.Data.Edge && site.Data.Level == 0 && site.Data.Cell == cell) return site.Data;
            Assert.Fail();
            return default;
        }
        SiteData DeckAt(Vector2Int cell)
        {
            foreach (var site in sites.All)
                if (site.Data.Kind == SiteKind.Deck && site.Data.Level == 1 && site.Data.Cell == cell)
                    return site.Data;
            Assert.Fail();
            return default;
        }
        var cut = new WoodlandCutaway();
        cut.Begin(sites.Get(flag).Data);
        foreach (var site in sites.All) cut.Include(site.Data);
        var partition = WallAt(new Vector2Int(0,-3));
        var outer = WallAt(new Vector2Int(0,-9));
        var roof = DeckAt(sites.Get(front).Data.Cell);
        int wing = 0;
        foreach (var site in sites.All)
            if (site.Data.Floor && (site.Data.Point-Tile(3,0)).sqrMagnitude < .001f) wing = site.Data.Id;
        var sideRoof = DeckAt(sites.Get(wing).Data.Cell);
        cut.Aim(Vector3.zero,Vector3.back*8);
        Assert.IsFalse(cut.Occluded(sites.Get(front).Data));
        Assert.IsFalse(cut.Occluded(outer));
        Assert.IsTrue(cut.LowerWall(outer,Vector3.zero,Vector3.back*8));
        Assert.IsTrue(cut.Occluded(roof));
        Assert.IsTrue(cut.Occluded(sites.Get(crate).Data));
        Assert.IsTrue(cut.Hidden(sites.Get(crate).Data));
        Assert.IsFalse(cut.Occluded(partition));
        Assert.IsTrue(cut.LowerWall(partition,Vector3.zero,Vector3.back*8));
        Assert.IsFalse(cut.Occluded(sites.Get(flag).Data));
        Assert.IsFalse(cut.Occluded(sites.Get(wing).Data));
        Assert.IsFalse(cut.Occluded(sideRoof));
        Assert.IsFalse(cut.Hidden(roof));
        Assert.IsTrue(cut.SolidRoof(roof));
        cut.Aim(Vector3.zero,Vector3.right*8);
        Assert.IsFalse(cut.Occluded(sites.Get(front).Data));
        Assert.IsFalse(cut.Occluded(outer));
        Assert.IsFalse(cut.Occluded(roof));
        Assert.IsFalse(cut.LowerWall(partition,Vector3.zero,Vector3.right*8));
        Assert.IsFalse(cut.Occluded(sites.Get(wing).Data));
        Assert.IsTrue(cut.Occluded(sideRoof));
    }

    [Test]
    public void FourIndependentStoriesUseFreeCeilingsAndSharedStairOpenings()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        int support = Construct(sites,SiteKind.Flag,Vector3.zero);
        var p = Vector3.zero;
        Pad(sites,p,-1,1,-1,1);
        Assert.AreEqual(SiteResult.NeedRoom,sites.Place(1,p,SiteKind.TurnStair,p,0));
        for (int i=0; i<4; i++)
        {
            Assert.AreEqual(0,sites.Get(support).Data.Room);
            EncloseTurn(sites,p);
            Assert.AreNotEqual(0,sites.Get(support).Data.Room);
            support = 0;
            foreach (var site in sites.All)
                if (site.Data.Kind == SiteKind.Deck && site.Data.Cell == Vector2Int.zero && site.Data.Level == i+1)
                    support = site.Data.Id;
            var roof = sites.Get(support);
            Assert.IsTrue(roof.Data.Complete);
            Assert.AreEqual(i+1,roof.Data.Level);
            Assert.AreEqual(0,roof.Data.WoodCost);
            if (i == 3)
                Assert.AreEqual(SiteResult.HeightLimit,sites.Place(1,p,SiteKind.TurnStair,p,0));
            else
            {
                int id = Construct(sites,SiteKind.TurnStair,p);
                Assert.AreEqual(5,sites.Get(id).Data.Wood);
                Assert.AreEqual(SiteKind.TurnStair,roof.Data.Opening);
                int covered = 0;
                foreach (var site in sites.All)
                {
                    if (site.Data.Kind != SiteKind.Deck || site.Data.Level != i+1) continue;
                    bool over = WoodlandStairs.Covers(sites.Get(id).Data,site.Data.Point);
                    Assert.AreEqual(over ? SiteKind.TurnStair : SiteKind.None,site.Data.Opening);
                    if (over) covered++;
                }
                Assert.AreEqual(9,covered);
                Assert.AreEqual(SiteResult.Blocked,sites.Place(1,p,SiteKind.TurnStair,p,2));
            }
            p += Vector3.up*3;
        }
        Assert.AreEqual(SiteResult.HeightLimit,sites.Place(1,p,SiteKind.Wall,p+Vector3.right*WoodlandGrid.Half,0));
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,p,SiteKind.Deck,p,0));
    }

    [Test]
    public void ExteriorStairNeedsOpenSupportFacingARoomAndAllowsAnUpperDoor()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        Enclose(sites,Vector3.zero);
        var outside = Vector3.back*WoodlandGrid.LegacySize;
        Pad(sites,Vector3.zero,0,0,-4,-1);
        Pad(sites,outside,-1,2,-1,1);
        Assert.AreEqual(SiteResult.NeedLanding,sites.Place(1,outside,SiteKind.StraightStair,outside,2));
        Assert.AreEqual(SiteResult.NeedFloor,sites.Place(2,outside,SiteKind.StraightStair,outside,0));
        int stair = Construct(sites,SiteKind.StraightStair,outside);
        Assert.AreEqual(0,sites.Get(stair).Data.Room);
        var entry = Vector3.back*WoodlandGrid.Half+Vector3.up*3;
        int wall = Construct(sites,SiteKind.Wall,entry);
        var bag = new WoodlandInventory();
        Assert.AreEqual(SiteResult.Blocked,sites.Interact(1,entry,wall,SiteAction.CutWindow,bag));
        Assert.AreEqual(SiteResult.WallChanged,sites.Interact(1,entry,wall,SiteAction.CutDoor,bag));
        Assert.AreEqual(SiteResult.WallChanged,sites.Interact(1,entry,wall,SiteAction.FitDoor,bag));
        Assert.AreEqual(SiteKind.None,sites.Get(-1).Data.Opening);
    }

    [Test]
    public void StraightStairsReserveBothEndsButNotOtherFloors()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        var p = Vector3.zero;
        Construct(sites,SiteKind.Flag,p);
        Pad(sites,p,-1,1,-3,3);
        EncloseRect(sites,p,0,0,-1,3);
        Assert.AreEqual(SiteResult.NeedLanding,sites.Place(1,p,SiteKind.StraightStair,p,4));
        int stair = Construct(sites,SiteKind.StraightStair,p);
        Assert.AreNotEqual(0,sites.Get(stair).Data.Room);
        foreach (int y in new[] { 0,3 })
        {
            var middle = new Vector3(0,y,WoodlandGrid.Size);
            Assert.AreEqual(SiteResult.Blocked,sites.Place(1,middle,SiteKind.Wall,middle,0));
            var flight = new Vector3(0,y,0);
            Assert.AreEqual(SiteResult.Blocked,sites.Place(1,flight,SiteKind.Bed,flight,0));
            Assert.AreEqual(SiteResult.Blocked,sites.Place(1,new Vector3(.4f,y,0),SiteKind.WoodBarrel,new Vector3(.4f,y,0),0));
        }
        Construct(sites,SiteKind.WoodBarrel,new Vector3(.4f,0,WoodlandGrid.LegacySize));
    }

    [Test]
    public void StraightStairSnapsToTheAimedTileAndDropsItsRailInside()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        var p = Vector3.zero;
        Construct(sites,SiteKind.Flag,p);
        StraightRun(sites,p);
        var aim = p+Vector3.right*.2f;
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,aim,SiteKind.StraightStair,aim,0));
        SiteData plan = default;
        foreach (var site in sites.All) if (site.Data.Stair) plan = site.Data;
        Assert.AreEqual(0,plan.Lane);
        Assert.Less(Vector3.Distance(plan.Point,p),.001f);
        var bag = Materials();
        Assert.AreEqual(SiteResult.Completed,sites.Interact(1,aim,plan.Id,SiteAction.Pay,bag));
        Assert.AreNotEqual(0,sites.Get(plan.Id).Data.Room);
        Assert.AreEqual(SiteKind.StraightStair,sites.Get(-1).Data.Opening);
        Assert.AreEqual(0,sites.Get(-1).Data.Lane);
        int covered = 0;
        foreach (var site in sites.All)
        {
            if (site.Data.Kind != SiteKind.Deck || site.Data.Level != 1) continue;
            bool over = WoodlandStairs.Covers(plan,site.Data.Point);
            Assert.AreEqual(over ? SiteKind.StraightStair : SiteKind.None,site.Data.Opening);
            if (over) covered++;
        }
        Assert.AreEqual(4,covered);

        var outside = Vector3.back*(WoodlandGrid.LegacySize+WoodlandGrid.Size);
        Pad(sites,Vector3.zero,0,0,-5,-2);
        int porch = Construct(sites,SiteKind.StraightStair,outside+Vector3.left*.2f);
        Assert.AreEqual(0,sites.Get(porch).Data.Lane);
        Assert.AreEqual(0,sites.Get(porch).Data.Room);
        EncloseRect(sites,outside,0,0,-1,2);
        Assert.AreNotEqual(0,sites.Get(porch).Data.Room);
    }

    [Test]
    public void RotatedStairBlueprintDoesNotCutTheRoofUntilPaid()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        var p = Vector3.zero;
        Construct(sites,SiteKind.Flag,p,1);
        EncloseTurn(sites,p,1);
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,p,SiteKind.TurnStair,p,1));
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,p,SiteKind.TurnStair,p,6));
        var bag = Materials();
        Assert.AreEqual(SiteKind.None,sites.Get(-1).Data.Opening);
        int stair = 0;
        foreach (var site in sites.All) if (site.Data.Stair) stair = site.Data.Id;
        Assert.AreEqual(SiteResult.Completed,sites.Interact(1,p,stair,SiteAction.Pay,bag));
        Assert.AreEqual(7,sites.Get(-1).Data.OpeningRotation);
    }

    [TestCase(SiteKind.BonfireA)]
    [TestCase(SiteKind.BonfireC)]
    public void CampfiresSnapToTheMetreGridOnOneRotatedFoundation(SiteKind kind)
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        var origin = new Vector3(17,2,-42);
        var basis = Quaternion.Euler(0,45,0);
        Construct(sites,SiteKind.Flag,origin,1);
        var floor = origin+basis*Tile(3,0);
        Pad(sites,floor,-1,1,-1,1,1);
        EncloseRect(sites,floor,-1,1,-1,1,1);
        var aim = floor+basis*new Vector3(.1f,.2f,-.1f);
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,kind,aim,1,out var preview));
        int id = Construct(sites,kind,aim,1);
        var site = sites.Get(id).Data;
        Assert.Less(Vector3.Distance(preview.Point,site.Point),.001f);
        Assert.Less(Vector3.Distance(floor,site.Point),1f);
        Assert.AreEqual(1,site.Rotation);
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,aim,SiteKind.LampA,site.Point,2));
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,floor,kind,floor,0));
        var upstairs = floor+Vector3.up*WoodlandStairs.Rise;
        int box = Construct(sites,SiteKind.WoodBarrel,upstairs);
        Assert.AreEqual(1,sites.Get(box).Data.Level);
        Assert.Less(Vector3.Distance(upstairs,sites.Get(box).Data.Point),.001f);
    }

    [Test]
    public void StorageSnapsInsideAClosedFlagHut()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        var flag = new Vector3(0,1,-20);
        Construct(sites,SiteKind.Flag,flag);
        Construct(sites,SiteKind.BonfireA,flag+new Vector3(3.8f,0,-3.6f));
        EncloseTurn(sites,flag);
        int doorId = 0;
        var doorPoint = flag+Vector3.forward*(WoodlandGrid.Size+WoodlandGrid.Half);
        foreach (var site in sites.All)
            if (site.Data.Edge && (site.Data.Point-doorPoint).sqrMagnitude < .04f) doorId = site.Data.Id;
        var door = sites.Get(doorId).Data;
        Assert.AreEqual(SiteResult.WallChanged,WoodlandSites.EditWall(sites.All,door,SiteAction.CutDoor,out door));
        Assert.AreEqual(SiteResult.WallChanged,WoodlandSites.EditWall(sites.All,door,SiteAction.FitDoor,out door));
        sites.Get(doorId).Data = door;
        var aim = flag+new Vector3(1.22f,0,1.05f);
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.WoodBarrel,aim,0,out var plan));
        Assert.Less(Vector3.Distance(flag+new Vector3(1f,0,1f),plan.Point),.001f);
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,flag+Vector3.forward,SiteKind.WoodBarrel,aim,0));
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,flag+Vector3.forward,SiteKind.WoodBarrel,aim,0));
    }

    [Test]
    public void HeldBackStorageCrateStaysOutOfTheBuildList()
    {
        Assert.IsFalse(WoodlandBuildCatalog.Known(SiteKind.BoxA));
        Assert.IsTrue(WoodlandBuildCatalog.Storage(SiteKind.BoxA));
        Assert.AreEqual("Lagerkiste",WoodlandBuildCatalog.Get(SiteKind.BoxA).Title);
        Assert.AreEqual("SM_Box_01",WoodlandBuildCatalog.Get(SiteKind.BoxA).Mesh);
        Assert.IsTrue(new SiteData { Kind = SiteKind.BoxA }.Furniture);
        Assert.IsTrue(new SiteData { Kind = SiteKind.BoxA }.Storage);
        Assert.IsFalse(WoodlandBuildCatalog.Known(SiteKind.BarrelA));
        Assert.IsTrue(WoodlandBuildCatalog.Storage(SiteKind.BarrelA));
        Assert.AreEqual("Lagerfass",WoodlandBuildCatalog.Get(SiteKind.BarrelA).Title);
        Assert.AreEqual("SM_Barrel",WoodlandBuildCatalog.Get(SiteKind.BarrelA).Mesh);
        Assert.IsTrue(new SiteData { Kind = SiteKind.BarrelA }.Furniture);
        Assert.IsTrue(new SiteData { Kind = SiteKind.BarrelA }.Storage);
        Assert.IsFalse(WoodlandBuildCatalog.Known(SiteKind.FoodShelfB));
        Assert.IsTrue(WoodlandBuildCatalog.Storage(SiteKind.FoodShelfB));
        Assert.AreEqual("Vorratsregal",WoodlandBuildCatalog.Get(SiteKind.FoodShelfB).Title);
        Assert.AreEqual("SM_Food_Shelf_02",WoodlandBuildCatalog.Get(SiteKind.FoodShelfB).Mesh);
        Assert.IsTrue(new SiteData { Kind = SiteKind.FoodShelfB }.Furniture);
        Assert.IsTrue(new SiteData { Kind = SiteKind.FoodShelfB }.Storage);
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,Vector3.right*6,SiteKind.BoxA,Vector3.right*6,0));
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,Vector3.right*6,SiteKind.BarrelA,Vector3.right*6,0));
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,Vector3.left*6,SiteKind.FoodShelfB,Vector3.left*6,0));
    }

    [Test]
    public void LongStorageCrateIsTwoMetresWideAndSpansFoundations()
    {
        var crate = WoodlandBuildCatalog.Get(SiteKind.WoodCrate);
        Assert.AreEqual(new Vector2Int(4,2),crate.Cells);
        Assert.Greater(crate.Footprint.x*2,1.9f);
        Assert.Less(crate.Footprint.x*2,2.1f);
        Assert.Less(crate.Footprint.y*2,1.2f);
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        var floor = Vector3.right*WoodlandGrid.LegacySize;
        Construct(sites,SiteKind.Floor,floor);
        var aim = floor+new Vector3(.4f,0,.3f);
        Assert.AreEqual(SiteResult.NeedFloor,WoodlandSites.Layout(sites.All,1,SiteKind.WoodCrate,aim,0,out _));
        Pad(sites,floor,-1,1,-1,1);
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.WoodCrate,aim,0,out var plan));
        Assert.Less(Vector3.Distance(floor,plan.Point),.001f);
        EncloseRect(sites,floor,-1,1,-1,1);
        var wallAim = floor+new Vector3(0,0,1.2f);
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.WoodCrate,wallAim,0,out var wallPlan));
        Assert.Greater(wallPlan.Point.z,.2f);
        int id = Construct(sites,SiteKind.WoodCrate,wallAim);
        Assert.Less(Vector3.Distance(wallPlan.Point,sites.Get(id).Data.Point),.001f);
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,Vector3.zero,SiteKind.WoodBarrel,wallAim,0));
    }

    [Test]
    public void RotatedFurnitureReservesItsCellsAndFencesJoinAcrossTiles()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        var center = Vector3.right*WoodlandGrid.LegacySize;
        Pad(sites,center,-1,1,-1,1);
        Pad(sites,center+Vector3.right*WoodlandGrid.LegacySize,-1,1,-1,1);
        var corner = center+new Vector3(.4f,0,.4f);
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,corner,SiteKind.WorkbenchA,corner,2));
        SiteData bench = default;
        foreach (var site in sites.All) if (site.Data.Kind == SiteKind.WorkbenchA) bench = site.Data;
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,center,SiteKind.WoodBarrel,bench.Point,0));
        Construct(sites,SiteKind.WoodBarrel,center+Vector3.left);
        var fence = sites.Get(Construct(sites,SiteKind.WoodFenceA,center+Vector3.back)).Data;
        var next = sites.Get(Construct(sites,SiteKind.WoodFenceA,center+Vector3.right*WoodlandGrid.LegacySize+Vector3.back)).Data;
        Assert.Less(Vector3.Distance(fence.Point+Vector3.right*fence.Footprint.x,
            next.Point-Vector3.right*next.Footprint.x),.001f);
    }

    [Test]
    public void FencesAndPalisadesCloseAtCorners()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.WoodFenceA,
            new Vector3(.2f,0,-1.7f),0,out var south));
        Assert.Less(Vector3.Distance(south.Point,new Vector3(0,0,-2)),.001f);
        Construct(sites,SiteKind.WoodFenceA,south.Point);
        Construct(sites,SiteKind.WoodFenceA,new Vector3(2,0,0),2);
        Construct(sites,SiteKind.WoodFenceA,new Vector3(0,0,2));
        Construct(sites,SiteKind.WoodFenceA,new Vector3(-2,0,0),2);
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,Vector3.zero,SiteKind.WoodFenceA,Vector3.zero,2));

        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Wood,WoodlandBuildCatalog.FenceUpgradeWood*4));
        foreach (var site in sites.All)
            if (site.Data.Kind == SiteKind.WoodFenceA)
                Assert.AreEqual(SiteResult.Upgraded,sites.Interact(1,site.Data.Point,site.Data.Id,SiteAction.Upgrade,bag));
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,Vector3.zero,SiteKind.WoodFenceA,Vector3.zero,2));
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,Vector3.zero,SiteKind.WoodFence,new Vector3(-1,0,-2),0));
    }

    static List<WoodlandSites.FenceMark> Stroke(WoodlandSites sites, SiteKind kind, Vector3 from, Vector3 to,
        byte rotation = 0, byte flip = 0, Vector3? player = null)
    {
        var marks = new List<WoodlandSites.FenceMark>();
        WoodlandSites.FenceStroke(sites.All,1,kind,from,to,rotation,flip,player ?? from,
            new List<WoodlandSites.Site>(),marks);
        return marks;
    }

    [Test]
    public void DraggingFencesAndPalisadesLaysAFlushRun()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        var fence = Stroke(sites,SiteKind.WoodFenceA,new Vector3(0,0,-2),new Vector3(8,0,-2));
        Assert.AreEqual(3,fence.Count);
        for (int i=0; i<fence.Count; i++)
        {
            Assert.AreEqual(SiteResult.Planned,fence[i].Result);
            Assert.AreEqual(0,fence[i].Plan.Rotation);
            if (i == 0) continue;
            float end = fence[i-1].Plan.Footprint.x;
            Assert.Less(Vector3.Distance(fence[i-1].Plan.Point+Vector3.right*end,
                fence[i].Plan.Point-Vector3.right*end),.001f);
        }

        var tap = Stroke(sites,SiteKind.WoodFenceA,new Vector3(0,0,-2),new Vector3(.2f,0,-1.8f));
        Assert.AreEqual(1,tap.Count);
        Assert.Less(Vector3.Distance(new Vector3(0,0,-2),tap[0].Plan.Point),.001f);

        var turned = Stroke(sites,SiteKind.WoodFenceA,new Vector3(-2,0,-2),new Vector3(-2,0,6));
        Assert.GreaterOrEqual(turned.Count,2);
        Assert.AreEqual(2,turned[0].Plan.Rotation);
        Assert.AreEqual(turned[0].Plan.Point.x,turned[1].Plan.Point.x,.001f);
        Assert.AreEqual(4f,turned[1].Plan.Point.z-turned[0].Plan.Point.z,.001f);
        var flipped = Stroke(sites,SiteKind.WoodFenceA,new Vector3(-2,0,-2),new Vector3(-2,0,6),flip:4);
        Assert.AreEqual(6,flipped[0].Plan.Rotation);

        var reach = Stroke(sites,SiteKind.WoodFenceA,new Vector3(0,0,-2),new Vector3(40,0,-2),
            player:new Vector3(0,0,-2));
        Assert.AreEqual(SiteResult.TooFar,reach[reach.Count-1].Result);
        Assert.AreEqual(SiteResult.Planned,reach[reach.Count-2].Result);
        Assert.LessOrEqual(reach[reach.Count-2].Plan.DistanceSquared(new Vector3(0,0,-2)),
            WoodlandSites.PlaceReach*WoodlandSites.PlaceReach);

        Construct(sites,SiteKind.WoodFenceA,new Vector3(4,0,-2));
        var blocked = Stroke(sites,SiteKind.WoodFenceA,new Vector3(0,0,-2),new Vector3(8,0,-2));
        Assert.AreEqual(2,blocked.Count);
        Assert.AreEqual(SiteResult.Planned,blocked[0].Result);
        Assert.AreEqual(SiteResult.Blocked,blocked[1].Result);
    }

    static List<WoodlandSites.FenceMark> WallStroke(WoodlandSites sites, SiteKind kind, Vector3 from, Vector3 to,
        Vector3? player = null)
    {
        var marks = new List<WoodlandSites.FenceMark>();
        WoodlandSites.WallStroke(sites.All,1,kind,from,to,0,player ?? from,
            new List<WoodlandSites.Site>(),marks);
        return marks;
    }

    static List<WoodlandSites.FenceMark> FloorStroke(WoodlandSites sites, Vector3 from, Vector3 to,
        Vector3? player = null)
    {
        var marks = new List<WoodlandSites.FenceMark>();
        WoodlandSites.FloorStroke(sites.All,1,from,to,player ?? from,
            new List<WoodlandSites.Site>(),marks);
        return marks;
    }

    [Test]
    public void DraggingWallsLaysAFlushRunOnFoundationEdges()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        float tile = WoodlandGrid.Size, half = WoodlandGrid.Half;
        Construct(sites,SiteKind.Floor,new Vector3(tile,0,0));
        Construct(sites,SiteKind.Floor,new Vector3(2*tile,0,0));
        var wall = WallStroke(sites,SiteKind.Wall,new Vector3(0,0,-half),new Vector3(2*tile,0,-half));
        Assert.AreEqual(3,wall.Count);
        for (int i=0; i<wall.Count; i++)
        {
            Assert.AreEqual(SiteResult.Planned,wall[i].Result);
            Assert.AreEqual(4,wall[i].Plan.Rotation);
            Assert.AreEqual(i*tile,wall[i].Plan.Point.x,.001f);
            Assert.AreEqual(-half,wall[i].Plan.Point.z,.001f);
        }

        var tap = WallStroke(sites,SiteKind.Wall,new Vector3(0,0,-half),new Vector3(.1f,0,-half-.1f));
        Assert.AreEqual(1,tap.Count);
        Assert.AreEqual(SiteResult.Planned,tap[0].Result);

        var missing = WallStroke(sites,SiteKind.Wall,new Vector3(0,0,-half),new Vector3(6,0,-half));
        Assert.GreaterOrEqual(missing.Count,4);
        Assert.AreEqual(SiteResult.Planned,missing[0].Result);
        Assert.AreEqual(SiteResult.Planned,missing[2].Result);
        Assert.AreNotEqual(SiteResult.Planned,missing[missing.Count-1].Result);
        Assert.IsTrue(missing[missing.Count-1].Result is SiteResult.NeedFloor or SiteResult.Blocked);

        var reach = WallStroke(sites,SiteKind.Wall,new Vector3(0,0,-half),new Vector3(2*tile,0,-half),
            player:new Vector3(0,0,-half));
        Assert.AreEqual(SiteResult.Planned,reach[reach.Count-1].Result);
        var far = WallStroke(sites,SiteKind.Wall,new Vector3(0,0,-half),new Vector3(40,0,-half),
            player:new Vector3(0,0,-half));
        Assert.AreEqual(SiteResult.NeedFloor,far[far.Count-1].Result);

        Construct(sites,SiteKind.Wall,new Vector3(tile,0,-half));
        var blocked = WallStroke(sites,SiteKind.Wall,new Vector3(0,0,-half),new Vector3(2*tile,0,-half));
        Assert.AreEqual(2,blocked.Count);
        Assert.AreEqual(SiteResult.Planned,blocked[0].Result);
        Assert.AreEqual(SiteResult.Blocked,blocked[1].Result);

        var doors = WallStroke(sites,SiteKind.WallDoor,new Vector3(tile,0,-half),new Vector3(2*tile,0,-half));
        Assert.AreEqual(2,doors.Count);
        Assert.AreEqual(SiteResult.Planned,doors[0].Result);
        Assert.AreEqual(SiteResult.Planned,doors[1].Result);
    }

    [Test]
    public void DraggingFoundationsLaysALineOrAFilledArea()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        float tile = WoodlandGrid.Size;
        var line = FloorStroke(sites,new Vector3(tile,0,0),new Vector3(3*tile,0,0));
        Assert.AreEqual(3,line.Count);
        for (int i=0; i<line.Count; i++)
        {
            Assert.AreEqual(SiteResult.Planned,line[i].Result);
            Assert.AreEqual((i+1)*tile,line[i].Plan.Point.x,.001f);
            Assert.AreEqual(0,line[i].Plan.Point.z,.001f);
        }

        var tap = FloorStroke(sites,new Vector3(tile,0,0),new Vector3(tile+.1f,0,.1f));
        Assert.AreEqual(1,tap.Count);
        Assert.Less(Vector3.Distance(new Vector3(tile,0,0),tap[0].Plan.Point),.001f);

        var area = FloorStroke(sites,new Vector3(tile,0,0),new Vector3(2*tile,0,tile));
        Assert.AreEqual(4,area.Count);
        foreach (var mark in area) Assert.AreEqual(SiteResult.Planned,mark.Result);
        Assert.AreEqual(tile,area[0].Plan.Point.x,.001f);
        Assert.AreEqual(0,area[0].Plan.Point.z,.001f);
        Assert.AreEqual(2*tile,area[3].Plan.Point.x,.001f);
        Assert.AreEqual(tile,area[3].Plan.Point.z,.001f);

        var around = FloorStroke(sites,new Vector3(-tile,0,0),new Vector3(tile,0,0));
        Assert.AreEqual(2,around.Count);
        Assert.AreEqual(SiteResult.Planned,around[0].Result);
        Assert.AreEqual(SiteResult.Planned,around[1].Result);
        Assert.AreEqual(-tile,around[0].Plan.Point.x,.001f);
        Assert.AreEqual(tile,around[1].Plan.Point.x,.001f);

        var reach = FloorStroke(sites,new Vector3(tile,0,0),new Vector3(20*tile,0,0),
            player:new Vector3(tile,0,0));
        Assert.AreEqual(SiteResult.TooFar,reach[reach.Count-1].Result);
        Assert.AreEqual(SiteResult.Planned,reach[0].Result);

        Construct(sites,SiteKind.Floor,new Vector3(tile,0,0));
        var skip = FloorStroke(sites,new Vector3(2*tile,0,0),new Vector3(tile,0,0));
        Assert.AreEqual(1,skip.Count);
        Assert.AreEqual(SiteResult.Planned,skip[0].Result);
        Assert.AreEqual(2*tile,skip[0].Plan.Point.x,.001f);
        var gap = FloorStroke(sites,new Vector3(tile,0,0),new Vector3(3*tile,0,0));
        Assert.AreEqual(1,gap.Count);
        Assert.AreEqual(SiteResult.Blocked,gap[0].Result);
        Assert.IsTrue(WoodlandBuildCatalog.DragPlace(SiteKind.Floor));
        Assert.IsTrue(WoodlandBuildCatalog.DragPlace(SiteKind.Wall));
        Assert.IsTrue(WoodlandBuildCatalog.DragPlace(SiteKind.WallDoor));
        Assert.IsFalse(WoodlandBuildCatalog.DragPlace(SiteKind.Flag));
    }

    [Test]
    public void BareGroundUsesFlagGridAndSamplesHeightAfterSnapping()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero,1);
        var axis = Quaternion.Euler(0,45,0)*Vector3.right;
        var aim = axis*4.2f+Quaternion.Euler(0,45,0)*Vector3.forward*.2f;
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.WoodBarrel,aim,2,
            out var box,(x,z) => x-z));
        var snapped = axis*4f;
        Assert.Less(Vector3.Distance(snapped+Vector3.up*(snapped.x-snapped.z),box.Point),.001f);
        Assert.AreEqual(3,box.Rotation);
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.SandbagsA,aim,1,out var bags));
        Assert.AreEqual(aim,bags.Point);
    }

    [Test]
    public void LampsPlaceFreelyOffTheMetreGrid()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero,1);
        var axis = Quaternion.Euler(0,45,0);
        var aim = axis*new Vector3(4.23f,0,.37f);
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.LampA,aim,2,out var lamp));
        Assert.Less(Vector3.Distance(aim,lamp.Point),.001f);
        Assert.AreEqual(2,lamp.Rotation);
        Assert.AreEqual(0,WoodlandBuildCatalog.Get(SiteKind.LampA).Cells.x);
        var onFloor = new Vector3(.22f,0,.71f);
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.LampA,onFloor,1,out var indoor));
        Assert.Less(Vector3.Distance(onFloor,indoor.Point),.001f);
        Assert.AreEqual(1,indoor.Rotation);
        Assert.AreEqual(SiteResult.Outside,WoodlandSites.Layout(sites.All,1,SiteKind.LampA,axis*Vector3.right*31,0,out _));
    }

    [Test]
    public void FurnitureNeedsClearGroundOrAWholeFinishedTile()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        var center = Vector3.up*.5f;
        var right = Quaternion.Euler(0,45,0)*Vector3.right;
        Construct(sites,SiteKind.Flag,center,1);
        SiteResult Try(Vector3 p, SiteKind kind=SiteKind.WoodBarrel, int owner=1) =>
            WoodlandSites.Layout(sites.All,owner,kind,p,1,out _);
        Assert.AreEqual(SiteResult.Blocked,Try(center));
        Assert.AreEqual(SiteResult.Planned,Try(center+right*1.6f));
        Assert.AreEqual(SiteResult.Blocked,Try(center+right*.3f,SiteKind.Bed,2));
        Assert.AreEqual(SiteResult.Outside,Try(right*31));
        Assert.AreEqual(SiteResult.Planned,Try(right*6,SiteKind.Bed));
        Pad(sites,center,-1,2,-1,1,1);
        int id = Construct(sites,SiteKind.WoodBarrel,center+right*1.5f,1);
        Assert.AreEqual(center.y,sites.Get(id).Data.Point.y);
        Assert.AreEqual(SiteResult.Blocked,Try(center+right*1.5f));
        Assert.AreEqual(SiteResult.Blocked,Try(center+right*1.5f,SiteKind.Bed));
        Assert.AreEqual(SiteResult.Planned,Try(center-right,SiteKind.Bed));
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,right*4,SiteKind.Floor,right*4,1));
        Assert.AreEqual(SiteResult.Blocked,Try(right*4));
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Wood,5));
        Assert.AreEqual(SiteResult.Completed,sites.Interact(1,right*4,id+1,SiteAction.Pay,bag));
        Assert.AreEqual(SiteResult.Planned,Try(right*4));
    }

    [Test]
    public void OnlyCompletedChestsArePublicAndOnlyInReach()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        var p = Vector3.right*6;
        var bag = Materials();
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,p,SiteKind.WoodBarrel,p,0));
        Assert.IsNull(sites.Get(2).Chest);
        Assert.AreEqual(SiteResult.NotOwner,sites.Interact(2,p,2,SiteAction.Use,bag));
        Assert.AreEqual(SiteResult.Completed,sites.Interact(1,p,2,SiteAction.Pay,bag));
        Assert.NotNull(sites.Get(2).Chest);
        Assert.AreEqual(SiteResult.ChestOpened,sites.Interact(2,p,2,SiteAction.Use,bag));
        Assert.AreEqual(SiteResult.TooFar,sites.Interact(2,Vector3.zero,2,SiteAction.Use,bag));
    }

    [Test]
    public void SharedChestRejectsStaleClicksAndReturnsSplitOnClose()
    {
        var chest = new WoodlandChest();
        var first = new WoodlandInventory();
        var second = new WoodlandInventory();
        var wood = new ItemStack(Item.Wood,9);
        first.Receive(wood);
        Assert.AreEqual(BagResult.Ok,first.Exchange(chest,BagAction.Transfer,0,default));
        Assert.AreEqual(BagResult.Ok,second.Exchange(chest,BagAction.Split,WoodlandChest.Start,wood));
        Assert.AreEqual(BagResult.Gone,first.Exchange(chest,BagAction.Transfer,WoodlandChest.Start,wood));
        second.Edit(BagAction.Close);
        Assert.AreEqual(5,Total(second,Item.Wood));
        Assert.AreEqual(4,chest[0].Count);
        Assert.AreEqual(BagResult.Ok,first.Exchange(chest,BagAction.Transfer,WoodlandChest.Start,chest[0]));
        Assert.AreEqual(4,Total(first,Item.Wood));
        Assert.AreEqual(0,chest[0].Count);
    }

    [Test]
    public void FullChestAndFullBagPreserveBothSides()
    {
        var chest = new WoodlandChest();
        var bag = new WoodlandInventory();
        for (int i=0; i<20; i++)
        {
            bag.Receive(new ItemStack(Item.Axe,1));
            Assert.AreEqual(BagResult.Ok,bag.Exchange(chest,BagAction.Transfer,0,default));
        }
        for (int i=0; i<WoodlandInventory.Size; i++) bag.Receive(new ItemStack(Item.Pick,1));
        Assert.AreEqual(BagResult.ChestFull,bag.Exchange(chest,BagAction.Transfer,0,default));
        Assert.AreEqual(BagResult.Full,bag.Exchange(chest,BagAction.Click,WoodlandChest.Start,chest[0]));
        Assert.AreEqual(BagResult.Full,bag.Exchange(chest,BagAction.Transfer,WoodlandChest.Start,chest[0]));
        Assert.AreEqual(Item.Axe,chest[0].Kind);
        Assert.AreEqual(WoodlandInventory.Size,Total(bag,Item.Pick));
    }

    [Test]
    public void NewestFinishedBedWinsUntilOwnerSwitchesAndBlockedSpawnFallsBack()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        var p = Vector3.left*3;
        int first = Construct(sites,SiteKind.Bed,p);
        var outside = Vector3.right*5;
        var bag = Materials();
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,outside,SiteKind.Bed,outside,0));
        Assert.AreEqual(first,sites.ActiveBed(1));
        Assert.AreEqual(SiteResult.Completed,sites.Interact(1,outside,3,SiteAction.Pay,bag));
        Assert.AreEqual(3,sites.ActiveBed(1));
        Assert.AreEqual(SiteResult.NotOwner,sites.Interact(2,p,first,SiteAction.Use,bag));
        Assert.IsFalse(sites.TryBedSpawn(2,_ => true,out _));
        Assert.AreEqual(SiteResult.TooFar,sites.Interact(1,outside,first,SiteAction.Use,bag));
        Assert.AreEqual(SiteResult.BedSet,sites.Interact(1,p,first,SiteAction.Use,bag));
        Assert.IsFalse(sites.TryBedSpawn(1,_ => false,out _));
        Assert.IsTrue(sites.TryBedSpawn(1,_ => true,out var spawn));
        Assert.AreEqual(sites.Get(first).Data.Point.x,spawn.x,.001f);
        Assert.AreEqual(sites.Get(first).Data.Point.z,spawn.z);
    }

    [Test]
    public void FlagSetsRotatedGridIncludingFreestandingTiles()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Vector3 center = new(2,3,-100);
        Vector3 axis = Quaternion.Euler(0,45,0)*Vector3.right;
        Assert.AreEqual(SiteResult.Outside,sites.Place(1,center,SiteKind.Floor,center,0));
        int flag = Construct(sites,SiteKind.Flag,center,1);
        Assert.AreEqual(7,sites.Get(flag).Data.Wood);
        Assert.AreEqual(3,sites.Get(flag).Data.Other);
        Assert.AreEqual(SiteResult.Outside,sites.Place(2,center,SiteKind.Floor,center,0));
        Assert.AreEqual(SiteResult.NeedFloor,sites.Place(2,center,SiteKind.Wall,center+axis*2,0));
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,center,SiteKind.Floor,center,0));
        int tile = Construct(sites,SiteKind.Floor,center+axis*11.4f);
        Assert.Less(Vector3.Distance(center+axis*12,sites.Get(tile).Data.Point),.001f);
        Assert.AreEqual(1,sites.Get(tile).Data.Rotation);
        Assert.AreEqual(5,sites.Get(tile).Data.Wood);
        var far = center+axis*32;
        Assert.AreEqual(SiteResult.Outside,sites.Place(1,far,SiteKind.Floor,far,0));
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,center,SiteKind.Floor,center+axis*4,1));
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,center,SiteKind.Floor,center-axis*4,1));
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,center,SiteKind.Wall,center+axis*2,1));
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,center,SiteKind.Wall,center-axis*2,1));
    }

    [Test]
    public void FourthWallFinishesRoofBeforeCutAndOnlyOwnerCanFitAndToggleDoor()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        var p = Vector3.zero;
        int flag = Construct(sites,SiteKind.Flag,p);
        foreach (var side in new[] { Vector3.left,Vector3.right,Vector3.forward })
            Construct(sites,SiteKind.Wall,side*2);
        var entry = Vector3.back*2;
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,entry,SiteKind.Wall,entry,0));
        var bag = Materials();
        Assert.AreEqual(0,sites.Get(flag).Data.Room);
        Assert.AreEqual(SiteResult.Gone,sites.Interact(1,entry,5,SiteAction.CutDoor,bag));
        Assert.AreEqual(SiteResult.Completed,sites.Interact(1,entry,5,SiteAction.Pay,bag));
        Assert.AreEqual(flag,sites.Get(flag).Data.Room);
        Assert.AreEqual(SiteResult.NeedDoorway,sites.Interact(1,entry,5,SiteAction.FitDoor,bag));
        Assert.AreEqual(SiteResult.NotOwner,sites.Interact(2,entry,5,SiteAction.CutDoor,bag));
        Assert.AreEqual(SiteResult.TooFar,sites.Interact(1,entry*4,5,SiteAction.CutDoor,bag));
        Assert.AreEqual(SiteResult.WallChanged,sites.Interact(1,entry,5,SiteAction.CutDoor,bag));
        Assert.AreEqual(WallState.Doorway,sites.Get(5).Data.Wall);
        Assert.AreEqual(SiteResult.NeedWindow,sites.Interact(1,entry,5,SiteAction.FitGlass,bag));
        Assert.AreEqual(SiteResult.Gone,sites.Interact(1,entry,5,SiteAction.Toggle,bag));
        Assert.AreEqual(SiteResult.NotOwner,sites.Interact(2,entry,5,SiteAction.FitDoor,bag));
        Assert.AreEqual(SiteResult.WallChanged,sites.Interact(1,entry,5,SiteAction.FitDoor,bag));
        Assert.AreEqual(SiteResult.NotOwner,sites.Interact(2,entry,5,SiteAction.Toggle,bag));
        Assert.AreEqual(SiteResult.TooFar,sites.Interact(1,entry*4,5,SiteAction.Toggle,bag));
        Assert.AreEqual(SiteResult.Opened,sites.Interact(1,entry,5,SiteAction.Toggle,bag));
        Assert.AreEqual(flag,sites.Get(flag).Data.Room);
        Assert.AreEqual(SiteResult.Closed,sites.Interact(1,entry,5,SiteAction.Toggle,bag));
        Assert.AreEqual(SiteResult.Opened,sites.Interact(1,entry,5,SiteAction.Toggle,bag));
        Assert.AreEqual(SiteResult.WallChanged,sites.Interact(1,entry,5,SiteAction.RemoveInsert,bag));
        Assert.AreEqual(0,sites.Get(5).Data.Open);
        Assert.AreEqual(WallState.Doorway,sites.Get(5).Data.Wall);
    }

    [Test]
    public void WindowInsertsSwapForFreeAndOnlyAnEmptyOpeningCanBeRepaired()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        Enclose(sites,Vector3.zero);
        var roof = sites.Get(-1);
        int id = Construct(sites,SiteKind.Wall,Vector3.up*3+Vector3.left*2);
        var wall = sites.Get(id);
        var bag = new WoodlandInventory();
        SiteResult Edit(SiteAction action) => sites.Interact(1,wall.Data.Point,id,action,bag);
        Assert.AreEqual(SiteResult.WallChanged,Edit(SiteAction.CutWindow));
        Assert.AreEqual(SiteResult.NeedSolid,Edit(SiteAction.CutDoor));
        Assert.AreEqual(SiteResult.NeedDoorway,Edit(SiteAction.FitDoor));
        Assert.AreEqual(SiteResult.WallChanged,Edit(SiteAction.FitGlass));
        Assert.AreEqual(WallState.Glass,wall.Data.Wall);
        Assert.AreEqual(SiteResult.NeedWindow,Edit(SiteAction.FitBars));
        Assert.AreEqual(SiteResult.NeedEmpty,Edit(SiteAction.Repair));
        Assert.AreEqual(SiteResult.WallChanged,Edit(SiteAction.RemoveInsert));
        Assert.AreEqual(SiteResult.WallChanged,Edit(SiteAction.FitBars));
        Assert.AreEqual(WallState.Bars,wall.Data.Wall);
        Assert.AreEqual(SiteResult.WallChanged,Edit(SiteAction.RemoveInsert));
        bag.Receive(new ItemStack(Item.Wood,1));
        Assert.AreEqual(SiteResult.Repaired,Edit(SiteAction.Repair));
        Assert.AreEqual(SiteResult.NeedEmpty,Edit(SiteAction.Repair));
        Assert.AreEqual(WallState.Solid,wall.Data.Wall);
        Assert.AreEqual(1,wall.Data.Level);
        Assert.AreSame(roof,sites.Get(-1));
    }

    [Test]
    public void OpeningWallsPlaceAloneOrReplaceFinishedWalls()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        var bag = Materials();
        var door = Vector3.back*2;
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,door,SiteKind.WallDoor,door,0));
        int doorId = 0;
        foreach (var site in sites.All) doorId = Mathf.Max(doorId,site.Data.Id);
        Assert.AreEqual(SiteKind.WallDoor,sites.Get(doorId).Data.Kind);
        Assert.AreEqual(WallState.Doorway,sites.Get(doorId).Data.Wall);
        Assert.AreEqual(SiteResult.Completed,sites.Interact(1,door,doorId,SiteAction.Pay,bag));
        Assert.AreEqual(SiteResult.WallChanged,sites.Interact(1,door,doorId,SiteAction.FitDoor,bag));
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,door,SiteKind.WallDoor,door,0));
        Assert.AreEqual(SiteResult.NeedFloor,sites.Place(2,door,SiteKind.Wall,door,0));

        var window = Vector3.left*2;
        int solid = Construct(sites,SiteKind.Wall,window);
        Assert.AreEqual(SiteResult.WallChanged,sites.Place(1,window,SiteKind.WallWindow,window,0));
        Assert.AreEqual(solid,sites.Get(solid).Data.Id);
        Assert.AreEqual(SiteKind.WallWindow,sites.Get(solid).Data.Kind);
        Assert.AreEqual(WallState.Window,sites.Get(solid).Data.Wall);
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,window,SiteKind.WallWindow,window,0));
        Assert.AreEqual(SiteResult.WallChanged,sites.Place(1,window,SiteKind.Wall,window,0));
        Assert.AreEqual(SiteKind.Wall,sites.Get(solid).Data.Kind);
        Assert.AreEqual(WallState.Solid,sites.Get(solid).Data.Wall);
        Assert.AreEqual(SiteResult.WallChanged,sites.Place(1,window,SiteKind.WallDoor,window,0));
        Assert.AreEqual(WallState.Doorway,sites.Get(solid).Data.Wall);

        var pending = Vector3.right*2;
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,pending,SiteKind.Wall,pending,0));
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,pending,SiteKind.WallWindow,pending,0));
        int open = Construct(sites,SiteKind.WallWindow,Vector3.forward*2);
        Assert.AreEqual(WallState.Window,sites.Get(open).Data.Wall);
        Assert.AreEqual(SiteResult.WallChanged,sites.Place(1,Vector3.forward*2,SiteKind.Wall,Vector3.forward*2,0));
        Assert.AreEqual(WallState.Solid,sites.Get(open).Data.Wall);
    }

    [Test]
    public void TwoTilesShareOneRoofUntilSeparatedByASingleEdge()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        int first = Construct(sites,SiteKind.Flag,Vector3.zero);
        int second = Construct(sites,SiteKind.Floor,Tile(1,0));
        foreach (int x in new[] { 0,1 })
        foreach (int z in new[] { -1,1 })
            Construct(sites,SiteKind.Wall,Tile(x,0)+Vector3.forward*(z*WoodlandGrid.Half));
        Construct(sites,SiteKind.Wall,Vector3.left*WoodlandGrid.Half);
        Assert.AreEqual(0,sites.Get(first).Data.Room);
        Construct(sites,SiteKind.Wall,Tile(1,0)+Vector3.right*WoodlandGrid.Half);
        Assert.AreEqual(first,sites.Get(first).Data.Room);
        Assert.AreEqual(first,sites.Get(second).Data.Room);
        Construct(sites,SiteKind.Wall,Vector3.right*WoodlandGrid.Half);
        Assert.AreEqual(second,sites.Get(second).Data.Room);
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,Tile(1,0),SiteKind.Wall,Vector3.right*WoodlandGrid.Half,0));
    }

    [Test]
    public void FlagsRequirePaymentAndOnlyGrantTheirOwnerBuildRights()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail("Unexpected refund"));
        var bag = Materials();
        var pos = Vector3.zero;
        var edge = Vector3.right*30;
        Assert.AreEqual(SiteResult.Planned,sites.Place(7,pos,SiteKind.Flag,pos,0));
        Assert.IsFalse(sites.Get(1).Data.Complete);
        Assert.AreEqual(SiteResult.Outside,sites.Place(7,edge,SiteKind.BonfireA,edge,0));
        Assert.AreEqual(SiteResult.NotOwner,sites.Interact(8,pos,1,SiteAction.Pay,bag));
        Assert.AreEqual(SiteResult.NotOwner,sites.Interact(8,pos,1,SiteAction.Cancel,bag));
        Assert.AreEqual(SiteResult.TooFar,sites.Interact(7,edge,1,SiteAction.Pay,bag));
        Assert.AreEqual(SiteResult.Completed,sites.Interact(7,pos,1,SiteAction.Pay,bag));
        Assert.AreEqual(SiteResult.Gone,sites.Interact(7,pos,1,SiteAction.Cancel,bag));
        Assert.AreEqual(SiteResult.Outside,sites.Place(8,edge,SiteKind.BonfireA,edge,0));
        Assert.AreEqual(SiteResult.Outside,sites.Place(7,edge,SiteKind.BonfireA,edge+Vector3.right*.1f,0));
        Assert.AreEqual(SiteResult.Planned,sites.Place(7,edge,SiteKind.BonfireA,edge,3));
        Assert.AreEqual(SiteResult.Completed,sites.Interact(7,edge,2,SiteAction.Pay,bag));
        Assert.AreEqual(SiteResult.Gone,sites.Interact(7,edge,2,SiteAction.Pay,bag));
    }

    [Test]
    public void FirstCompletedFlagRefundsCompetingPlansExactlyOnceAtTheirSites()
    {
        var refunds = new System.Collections.Generic.List<ItemStack>();
        var a = Vector3.zero;
        var b = Vector3.right*59;
        var sites = new WoodlandSites((point,stack) => {
            Assert.Less((point-b).magnitude,.5f);
            refunds.Add(stack);
        });
        int notified = 0;
        sites.LostClaim += owner => notified = owner;
        var bag = Materials();
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,a,SiteKind.Flag,a,0));
        Assert.AreEqual(SiteResult.Planned,sites.Place(2,b,SiteKind.Flag,b,0));
        Assert.AreEqual(SiteResult.Completed,sites.Interact(1,a,1,SiteAction.Pay,bag));
        Assert.IsNull(sites.Get(2));
        Assert.AreEqual(2,notified);
        Assert.AreEqual(SiteResult.Gone,sites.Interact(2,b,2,SiteAction.Cancel,bag));
        Assert.AreEqual(0,refunds.Count);
        Assert.AreEqual(SiteResult.Conflict,sites.Place(2,b,SiteKind.Flag,b,0));
        Assert.AreEqual(SiteResult.Conflict,sites.Place(2,Vector3.right*69,SiteKind.Flag,Vector3.right*69,0));
        Assert.AreEqual(SiteResult.Planned,sites.Place(2,Vector3.right*70,SiteKind.Flag,Vector3.right*70,0));
        Assert.AreEqual(SiteResult.HasFlag,sites.Place(1,a+Vector3.left*5,SiteKind.Flag,a+Vector3.left*5,0));
        Assert.AreEqual(SiteResult.HasFlag,sites.Place(1,a+Vector3.left*80,SiteKind.Flag,a+Vector3.left*80,0));
        Assert.IsTrue(sites.Get(1).Data.Complete);
    }

    [Test]
    public void SquareClaimFollowsFlagGridAndKeepsSimilarReach()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        var corner = new Vector3(25,0,25);
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,corner,SiteKind.BonfireA,corner,0));
        Assert.AreEqual(SiteResult.Outside,sites.Place(1,new Vector3(30.1f,0,30.1f),SiteKind.BonfireA,new Vector3(30.1f,0,30.1f),0));
        Assert.AreEqual(SiteResult.HasFlag,sites.Place(1,Vector3.right*80,SiteKind.Flag,Vector3.right*80,0));
        Assert.AreEqual(SiteResult.Conflict,sites.Place(2,Vector3.right*6,SiteKind.Flag,Vector3.right*6,0));
        Assert.AreEqual(SiteResult.Conflict,sites.Place(2,Vector3.right*69,SiteKind.Flag,Vector3.right*69,0));
        Assert.AreEqual(SiteResult.Planned,sites.Place(2,Vector3.right*70,SiteKind.Flag,Vector3.right*70,0));
        var rotated = new WoodlandSites((_,_) => Assert.Fail());
        Vector3 axis = Quaternion.Euler(0,45,0)*Vector3.right;
        Construct(rotated,SiteKind.Flag,Vector3.zero,1);
        Assert.AreEqual(SiteResult.Outside,rotated.Place(1,axis*30.1f,SiteKind.BonfireA,axis*30.1f,1));
        Assert.AreEqual(SiteResult.Outside,rotated.Place(1,Vector3.right*43,SiteKind.BonfireA,Vector3.right*43,0));
        Assert.AreEqual(SiteResult.Planned,rotated.Place(1,axis*30,SiteKind.BonfireA,axis*30,1));
        Assert.AreEqual(SiteResult.Conflict,rotated.Place(2,Vector3.right*35,SiteKind.Flag,Vector3.right*35,1));
        Assert.AreEqual(SiteResult.Conflict,rotated.Place(2,Vector3.right*98,SiteKind.Flag,Vector3.right*98,1));
        Assert.AreEqual(SiteResult.Planned,rotated.Place(2,Vector3.right*99,SiteKind.Flag,Vector3.right*99,1));
        var mixed = new WoodlandSites((_,_) => Assert.Fail());
        Construct(mixed,SiteKind.Flag,Vector3.zero);
        Assert.AreEqual(SiteResult.Conflict,mixed.Place(2,Vector3.right*35,SiteKind.Flag,Vector3.right*35,1));
        Assert.AreEqual(SiteResult.Conflict,mixed.Place(2,Vector3.right*82,SiteKind.Flag,Vector3.right*82,1));
        Assert.AreEqual(SiteResult.Planned,mixed.Place(2,Vector3.right*83,SiteKind.Flag,Vector3.right*83,1));
    }

    [Test]
    public void PlayerHoldsOnlyOneFlagFoundationAtATime()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail("Unexpected refund"));
        var bag = Materials();
        var a = Vector3.zero;
        var far = Vector3.right*80;
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,a,SiteKind.Flag,a,0));
        Assert.AreEqual(SiteResult.HasFlag,sites.Place(1,far,SiteKind.Flag,far,0));
        Assert.AreEqual(SiteResult.Cancelled,sites.Interact(1,a,1,SiteAction.Cancel,bag));
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,far,SiteKind.Flag,far,0));
        Assert.AreEqual(SiteResult.Completed,sites.Interact(1,far,2,SiteAction.Pay,bag));
        Assert.AreEqual(SiteResult.HasFlag,sites.Place(1,a,SiteKind.Flag,a,0));
        Assert.AreEqual(SiteResult.HasFlag,WoodlandSites.Layout(sites.All,1,SiteKind.Flag,a,0,out _));
        Assert.AreEqual(SiteResult.Marked,sites.Interact(1,far,2,SiteAction.Mark,bag));
        Assert.AreEqual(SiteResult.Demolished,sites.Interact(1,far,2,SiteAction.Demolish,bag));
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,a,SiteKind.Flag,a,0));
    }

    [Test]
    public void FinishedFlagClearsOwnPlansInsideItsClaim()
    {
        var refunds = new System.Collections.Generic.List<ItemStack>();
        var a = Vector3.zero;
        var b = Vector3.right*8;
        var sites = new WoodlandSites((point,stack) => {
            Assert.Less((point-b).magnitude,.5f);
            refunds.Add(stack);
        });
        int notified = 0;
        sites.LostClaim += owner => notified = owner;
        var bag = Materials();
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,a,SiteKind.Flag,a,0));
        sites.RestoreSite(1,new SiteData { Id = 2, Kind = SiteKind.Flag, Point = b, Grid = 2 },1,null,null);
        Assert.AreEqual(SiteResult.Completed,sites.Interact(1,a,1,SiteAction.Pay,bag));
        Assert.IsNull(sites.Get(2));
        Assert.AreEqual(1,notified);
        Assert.AreEqual(0,refunds.Count);
        Assert.AreEqual(SiteResult.HasFlag,sites.Place(1,b,SiteKind.Flag,b,0));
        Assert.AreEqual(SiteResult.Gone,sites.Interact(1,b,2,SiteAction.Pay,bag));
    }

    [Test]
    public void CancelDropsPaidMaterialsAndCannotRepeat()
    {
        int drops = 0;
        var sites = new WoodlandSites((_,stack) => drops += stack.Count);
        var p = Vector3.zero;
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Fibre,2));
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,p,SiteKind.None,p,0));
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,p,SiteKind.Flag,p,8));
        Assert.AreEqual(SiteResult.Planned,new WoodlandSites((_,_) => Assert.Fail()).Place(1,p,SiteKind.Flag,p+Vector3.right*8,0));
        Assert.AreEqual(SiteResult.TooFar,sites.Place(1,p,SiteKind.Flag,p+Vector3.right*18,0));
        Assert.AreEqual(SiteResult.TooFar,sites.Place(1,p,SiteKind.Flag,new Vector3(float.NaN,0,0),0));
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,p,SiteKind.Flag,p,0));
        Assert.AreEqual(SiteResult.HasFlag,sites.Place(1,p,SiteKind.Flag,p,0));
        Assert.AreEqual(SiteResult.Blocked,sites.Place(2,p,SiteKind.Flag,p,0));
        Assert.AreEqual(SiteResult.Cancelled,sites.Interact(1,p,1,SiteAction.Cancel,bag));
        Assert.AreEqual(SiteResult.Gone,sites.Interact(1,p,1,SiteAction.Cancel,bag));
        Assert.AreEqual(0,drops);
        Assert.AreEqual(2,Total(bag,Item.Fibre));
    }

    static int Total(WoodlandInventory bag, Item kind)
    {
        int total = 0;
        for (int i=0; i<=WoodlandInventory.Cursor; i++)
            if (bag[i].Kind == kind) total += bag[i].Count;
        return total;
    }

    static int Slot(WoodlandInventory bag, Item kind)
    {
        for (int i=0; i<WoodlandInventory.Size; i++)
            if (bag[i].Kind == kind) return i;
        Assert.Fail("Missing "+kind);
        return -1;
    }

    [Test]
    public void ArmoryFillsMissingHuntWeaponsWithoutDuplicatingOwnedOnes()
    {
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Bow,1));
        bag.Receive(new ItemStack(Item.Arrow,5));
        Assert.AreEqual(BagResult.Ok,bag.Armory());
        Assert.AreEqual(1,bag.Count(Item.Axe));
        Assert.AreEqual(1,bag.Count(Item.StoneTool));
        Assert.AreEqual(1,bag.Count(Item.Spear));
        Assert.AreEqual(1,bag.Count(Item.Bow));
        Assert.AreEqual(ItemStack.Limit(Item.Arrow),bag.Count(Item.Arrow));
        Assert.AreEqual(1,bag.Count(Item.Pistol));
        Assert.AreEqual(2,bag.Holds(Item.MagPistol));
        Assert.AreEqual(ItemStack.Limit(Item.Bullet),bag.Count(Item.Bullet));
        Assert.AreEqual(1,bag.Count(Item.Rifle));
        Assert.AreEqual(2,bag.Holds(Item.MagRifle));
        Assert.AreEqual(ItemStack.Limit(Item.RifleRound),bag.Count(Item.RifleRound));
        Assert.AreEqual(BagResult.Ok,bag.Armory());
        Assert.AreEqual(1,bag.Count(Item.Bow));
        Assert.AreEqual(ItemStack.Limit(Item.Arrow),bag.Count(Item.Arrow));
        Assert.AreEqual(1,bag.Count(Item.Pistol));
        Assert.AreEqual(2,bag.Holds(Item.MagPistol));
        Assert.AreEqual(ItemStack.Limit(Item.Bullet),bag.Count(Item.Bullet));
        Assert.AreEqual(1,bag.Count(Item.Rifle));
        Assert.AreEqual(2,bag.Holds(Item.MagRifle));
        Assert.AreEqual(ItemStack.Limit(Item.RifleRound),bag.Count(Item.RifleRound));
        bag.Edit(BagAction.Click,0);
        Assert.AreEqual(BagResult.PutAway,bag.Armory());
    }

    [Test]
    public void CraftFromLooseSuppliesThroughStoneAndTimber()
    {
        var recipes = WoodlandRecipes.Load();
        var bag = new WoodlandInventory();
        var craft = new WoodlandCraft();
        void Make(Item output)
        {
            var recipe = recipes.Find((int)output);
            Assert.AreEqual(BagResult.Ok,craft.Start(bag,recipe,10));
            Assert.AreEqual(BagResult.Busy,craft.Start(bag,recipe,10));
            bag.Edit(BagAction.Close);
            Assert.IsFalse(craft.Complete(bag,10+recipe.Seconds-.01,out _,out _));
            Assert.IsTrue(craft.Complete(bag,10+recipe.Seconds,out var result,out var made));
            Assert.AreEqual(BagResult.Ok,result);
            Assert.AreEqual(output,made.Kind);
            Assert.IsFalse(craft.Complete(bag,30,out _,out _));
        }
        void Harvest(Item tool, Item resource, int hits, double time)
        {
            int index = 0;
            while (index < WoodlandInventory.Size && bag[index].Kind != tool) index++;
            Assert.Less(index,WoodlandInventory.Size);
            bag.Edit(BagAction.Swap,index,0);
            var remaining = new ItemStack(resource,hits);
            for (int i=0; i<hits; i++)
            {
                Assert.AreEqual(BagResult.Ok,bag.Strike(tool,ref remaining,time+i));
                Assert.AreEqual(BagResult.Busy,bag.Strike(tool,ref remaining,time+i+.1));
                Assert.AreEqual(hits-i-1,remaining.Count);
                Assert.AreEqual(i+1,Total(bag,resource));
            }
            Assert.AreEqual(BagResult.Gone,bag.Strike(tool,ref remaining,time+hits));
            Assert.AreEqual(tool,bag.Equipped);
        }
        bag.Receive(new ItemStack(Item.Stone,4));
        bag.Receive(new ItemStack(Item.Branch,2));
        bag.Receive(new ItemStack(Item.Fibre,3));
        bag.Edit(BagAction.Split,0);
        bag.Edit(BagAction.Click,WoodlandInventory.Bar+1);
        Assert.AreEqual(BagResult.Missing,craft.Start(bag,recipes.Find((int)Item.Handle),0));
        Assert.AreEqual(BagResult.Missing,craft.Start(bag,recipes.Find((int)Item.Pick),0));
        Make(Item.StoneTool);
        Make(Item.Handle);
        Make(Item.Pick);
        Harvest(Item.Pick,Item.Stone,4,20);
        Make(Item.Handle);
        Make(Item.Axe);
        Harvest(Item.Axe,Item.Wood,5,30);
        foreach (var item in new[] { Item.StoneTool,Item.Pick,Item.Axe,Item.Stone })
            Assert.AreEqual(1,Total(bag,item));
        foreach (var item in new[] { Item.Handle,Item.Branch,Item.Fibre })
            Assert.AreEqual(0,Total(bag,item));
    }

    [Test]
    public void CancelAndRevalidateCraftWithoutChargingTwice()
    {
        var recipes = WoodlandRecipes.Load();
        var bag = new WoodlandInventory();
        var craft = new WoodlandCraft();
        var recipe = recipes.Find((int)Item.StoneTool);
        Assert.AreEqual(BagResult.Gone,craft.Start(bag,recipes.Find(265),0));
        bag.Receive(new ItemStack(Item.Stone,2));
        Assert.AreEqual(BagResult.Ok,craft.Start(bag,recipe,0));
        craft.Cancel();
        Assert.IsFalse(craft.Complete(bag,8,out _,out _));
        Assert.AreEqual(2,Total(bag,Item.Stone));
        Assert.AreEqual(BagResult.Ok,craft.Start(bag,recipe,10));
        bag.Drop(0,false);
        Assert.IsTrue(craft.Complete(bag,20,out var result,out _));
        Assert.AreEqual(BagResult.Missing,result);
        Assert.AreEqual(1,Total(bag,Item.Stone));
        Assert.AreEqual(0,Total(bag,Item.StoneTool));
    }

    [Test]
    public void FullBagPreservesIngredientsAndOnlyUsesFreedSpace()
    {
        var bag = new WoodlandInventory();
        var craft = new WoodlandCraft();
        var recipe = WoodlandRecipes.Load().Find((int)Item.StoneTool);
        bag.Receive(new ItemStack(Item.Stone,3));
        for (int i=1; i<WoodlandInventory.Size; i++) bag.Receive(new ItemStack(Item.Axe,1));
        Assert.AreEqual(BagResult.Full,craft.Start(bag,recipe,0));
        Assert.AreEqual(3,bag[0].Count);
        bag.Drop(0,false);
        Assert.AreEqual(BagResult.Ok,craft.Start(bag,recipe,1));
        Assert.IsTrue(craft.Complete(bag,5,out var result,out _));
        Assert.AreEqual(BagResult.Ok,result);
        Assert.AreEqual(Item.StoneTool,bag[0].Kind);
    }

    [Test]
    public void TwoGatherersShareDepletionButNotTheirCooldowns()
    {
        var first = new WoodlandInventory();
        var second = new WoodlandInventory();
        var wood = new ItemStack(Item.Wood,2);
        Assert.AreEqual(BagResult.NeedAxe,first.Strike(Item.Axe,ref wood,0));
        foreach (var bag in new[] { first,second })
        {
            bag.Receive(new ItemStack(Item.Axe,1));
            bag.Edit(BagAction.Transfer,0);
            Assert.AreEqual(BagResult.Ok,bag.Strike(Item.Axe,ref wood,1));
            Assert.AreEqual(1,Total(bag,Item.Wood));
        }
        Assert.AreEqual(BagResult.Gone,first.Strike(Item.Axe,ref wood,2));
    }

    [Test]
    public void ThirtyMinutesThenOnlyUnfedTimeDamagesHealth()
    {
        var life = new WoodlandSurvival();
        life.Tick(1799,true,false);
        Assert.AreEqual(1,life.Food);
        Assert.AreEqual(1,life.Health);
        life.Tick(61,true,false);
        Assert.AreEqual(0,life.Food);
        Assert.AreEqual(.5,life.Health);
        Assert.IsFalse(life.Respawn());
        life.Tick(60,true,false);
        Assert.IsFalse(life.Alive);
        Assert.IsTrue(life.Respawn());
        Assert.AreEqual(450,life.Food);
        Assert.AreEqual(1,life.Health);
        Assert.AreEqual(1,life.Stamina);
        Assert.IsFalse(life.Respawn());
    }

    [Test]
    public void OnlyActivatedHotbarBerriesFeedAndNeverHeal()
    {
        var life = new WoodlandSurvival();
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Berries,3));
        bag.Edit(BagAction.Swap,0,9);
        Assert.AreEqual(BagResult.Sated,life.Activate(bag,9));
        life.Tick(1860,true,false);
        Assert.AreEqual(BagResult.Gone,life.Activate(bag,10));
        Assert.AreEqual(BagResult.Ok,life.Activate(bag,0));
        Assert.AreEqual(0,life.Food);
        Assert.AreEqual(BagResult.Ate,life.Activate(bag,9));
        Assert.AreEqual(180,life.Food);
        Assert.AreEqual(.5,life.Health);
        Assert.AreEqual(2,bag[bag.Selected].Count);
        life.Tick(240,true,false);
        Assert.AreEqual(BagResult.Gone,life.Activate(bag,9));
        Assert.AreEqual(2,bag[bag.Selected].Count);
    }

    [Test]
    public void SprintRequiresRecoveryAfterExhaustion()
    {
        var life = new WoodlandSurvival();
        life.Tick(4.5,true,true);
        Assert.AreEqual(0,life.Stamina);
        life.Tick(.1,true,true);
        Assert.IsFalse(life.Sprinting);
        life.Tick(.8,true,true);
        life.Tick(.1,true,true);
        Assert.IsTrue(life.Sprinting);
        life.Tick(4,false,false);
        Assert.AreEqual(1,life.Stamina);
    }

    [Test]
    public void StandingStillKeepsFoodAndHealth()
    {
        var life = new WoodlandSurvival();
        life.Tick(1800,false,false);
        Assert.AreEqual(WoodlandSurvival.FullSeconds,life.Food);
        Assert.AreEqual(1,life.Health);
        life.Tick(1800,true,false);
        Assert.AreEqual(0,life.Food);
        Assert.AreEqual(1,life.Health);
        life.Tick(60,false,false);
        Assert.AreEqual(0,life.Food);
        Assert.AreEqual(1,life.Health);
        life.Tick(60,true,false);
        Assert.AreEqual(.5,life.Health);
    }

    [Test]
    public void LootTransfersBackpackHandAndCursorOnceAndKeepsOverflow()
    {
        var dead = new WoodlandInventory();
        dead.Receive(new ItemStack(Item.Berries,4));
        dead.Receive(new ItemStack(Item.Axe,1));
        dead.Edit(BagAction.Transfer,1);
        dead.Edit(BagAction.Split,0);
        var loot = new WoodlandLoot(dead,10);
        for (int i=0; i<=WoodlandInventory.Cursor; i++) Assert.AreEqual(0,dead[i].Count);
        var first = new WoodlandInventory();
        for (int i=1; i<WoodlandInventory.Size; i++) first.Receive(new ItemStack(Item.Stone,50));
        first.Receive(new ItemStack(Item.Berries,18));
        Assert.AreEqual(BagResult.Partial,loot.Take(first,11));
        Assert.AreEqual(20,first[WoodlandInventory.Size-1].Count);
        Assert.AreEqual(Item.Berries,first[WoodlandInventory.Size-1].Kind);
        var second = new WoodlandInventory();
        Assert.AreEqual(BagResult.Looted,loot.Take(second,12));
        Assert.AreEqual(Item.Axe,second[0].Kind);
        Assert.AreEqual(2,second[1].Count);
        Assert.AreEqual(BagResult.Gone,loot.Take(first,13));
        Assert.IsTrue(loot.Empty);
    }

    [Test]
    public void LootExpiresAtTenMinutesEvenWithoutAnObserver()
    {
        var dead = new WoodlandInventory();
        dead.Receive(new ItemStack(Item.Branch,1));
        var loot = new WoodlandLoot(dead,12);
        Assert.IsFalse(loot.Expired(611.99));
        Assert.AreEqual(BagResult.Gone,loot.Take(dead,612));
        Assert.AreEqual(0,dead[0].Count);
    }

    [TestCase(16f/9)]
    [TestCase(21f/9)]
    [TestCase(32f/9)]
    public void ItemStreamingCoversAllVisibleCornersOnZoomAndRotation(float aspect)
    {
        float radius = WoodlandSight.ItemRadius(aspect);
        foreach (float zoom in new[] { WoodlandSight.MinZoom,31f,WoodlandSight.MaxZoom })
        foreach (float yaw in new[] { 0f,45f,154f,270f })
        foreach (float depth in new[] { .1f,zoom+WoodlandSight.FogBeyondTarget })
        foreach (int x in new[] { -1,1 })
        foreach (int y in new[] { -1,1 })
        {
            float half = depth*Mathf.Tan(WoodlandSight.VerticalFov*Mathf.Deg2Rad*.5f);
            var corner = Quaternion.Euler(WoodlandSight.Pitch,yaw,0) *
                new Vector3(x*aspect*half,y*half,depth-zoom);
            corner.y = 0;
            Assert.Greater(radius,corner.magnitude+5);
        }
    }

    [Test]
    public void SplitPlaceMergeAndReturnPreserveCounts()
    {
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Berries,11));
        bag.Edit(BagAction.Split,0);
        Assert.AreEqual(6,bag[WoodlandInventory.Cursor].Count);
        bag.Edit(BagAction.Split,1);
        bag.Edit(BagAction.Close);
        Assert.AreEqual(10,bag[0].Count);
        Assert.AreEqual(1,bag[1].Count);
        bag.Edit(BagAction.Click,1);
        bag.Edit(BagAction.Gather,1);
        bag.Edit(BagAction.Click,WoodlandInventory.Bar);
        Assert.AreEqual(11,bag[WoodlandInventory.Bar].Count);
        Assert.AreEqual(0,bag[0].Count);
        Assert.AreEqual(0,bag[1].Count);
        Assert.AreEqual(0,bag[WoodlandInventory.Cursor].Count);
    }

    [Test]
    public void FullInventoryRejectsEntirePickupAndUnreturnableSwap()
    {
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Berries,19));
        for (int i=1; i<WoodlandInventory.Size; i++) bag.Receive(new ItemStack(Item.Stone,50));
        Assert.AreEqual(BagResult.Full,bag.Receive(new ItemStack(Item.Berries,2)));
        Assert.AreEqual(19,bag[0].Count);
        bag.Edit(BagAction.Split,0);
        Assert.AreEqual(BagResult.Full,bag.Edit(BagAction.Click,1));
        bag.Edit(BagAction.Close);
        Assert.AreEqual(19,bag[0].Count);
        Assert.AreEqual(50,bag[1].Count);
        Assert.AreEqual(0,bag[WoodlandInventory.Cursor].Count);
    }

    [TestCase(Item.Pick,Item.Stone,BagResult.NeedPick)]
    [TestCase(Item.Axe,Item.Wood,BagResult.NeedAxe)]
    public void HarvestRequiresEquippedTool(Item tool, Item kind, BagResult error)
    {
        var bag = new WoodlandInventory();
        var stack = new ItemStack(kind,5);
        bag.Receive(new ItemStack(tool,1));
        bag.Edit(BagAction.Swap,0,9);
        Assert.AreEqual(error,bag.Receive(stack,tool));
        bag.Edit(BagAction.Select,0,9);
        Assert.AreEqual(BagResult.Ok,bag.Receive(stack,tool));
        Assert.AreEqual(1,bag.Drop(0,false).Count);
        Assert.AreEqual(4,bag.Drop(0,true).Count);
        Assert.AreEqual(0,bag.Drop(0,true).Count);
        Assert.AreEqual(0,bag.Drop(-1,true).Count);
        Assert.AreEqual(tool,bag.Equipped);
    }

    [Test]
    public void TransferAndGatherRespectStackLimit()
    {
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Berries,15));
        bag.Edit(BagAction.Transfer,0);
        bag.Receive(new ItemStack(Item.Berries,9));
        Assert.AreEqual(4,bag[0].Count);
        Assert.AreEqual(20,bag[WoodlandInventory.Bar].Count);
        bag.Edit(BagAction.Click,0);
        bag.Edit(BagAction.Gather,0);
        Assert.AreEqual(20,bag[WoodlandInventory.Cursor].Count);
        Assert.AreEqual(4,bag[WoodlandInventory.Bar].Count);
        Assert.AreEqual(BagResult.PutAway,bag.Receive(new ItemStack(Item.Stone,1)));
        bag.Edit(BagAction.Close);
        Assert.AreEqual(20,bag[0].Count);
    }

    [TestCase(2031,1000)]
    [TestCase(2031,2000)]
    [TestCase(4062,4000)]
    public void CanopyLeavesWideClearingsBetweenDenseStands(int seed, int size)
    {
        var layout = new WoodlandLayout(seed,size);
        Assert.Greater(layout.EdgeDistance(0,layout.ClearingZ), layout.size*.09f);
        Assert.Greater(layout.ClearingZ-46f, -layout.size*.5f);
        for (int depth=-18; depth<=18; depth+=3)
        for (int x=-16; x<=16; x+=2)
            Assert.AreEqual(0f,layout.CanopyAt(x,layout.ClearingZ+depth));

        int samples = 0, forest = 0, open = 0, wide = 0;
        for (int z=-400; z<400; z+=4)
        for (int x=-400; x<400; x+=4)
        {
            float cover = layout.CanopyAt(x,z);
            samples++;
            if (cover == 1) forest++;
            if (cover != 0) continue;
            open++;
            if (layout.CanopyAt(x-12,z)==0 && layout.CanopyAt(x+12,z)==0 &&
                layout.CanopyAt(x,z-12)==0 && layout.CanopyAt(x,z+12)==0) wide++;
        }
        Assert.Greater(forest,samples*.60f);
        Assert.Greater(open,samples*.08f);
        Assert.Greater(wide,samples*.01f);
        Assert.AreEqual(1f,layout.CanopyAt(size*.5f,0));
    }

    [Test]
    public void RootsRepeatBySeedYieldOnceAndStayOffTreeIds()
    {
        var layout = new WoodlandLayout(2031,2000);
        var reload = new WoodlandLayout(2031,2000);
        var other = new WoodlandLayout(2077,2000);
        var first = new System.Collections.Generic.List<(int id, float x, float z)>();
        var again = new System.Collections.Generic.List<(int id, float x, float z)>();
        var changed = new System.Collections.Generic.List<(int id, float x, float z)>();
        void Collect(WoodlandLayout map, System.Collections.Generic.List<(int id, float x, float z)> into)
        {
            for (int z=-2; z<=2; z++)
            for (int x=-2; x<=2; x++)
                WoodlandRoots.Each(map,x,z,32,(_,_) => false,(id,px,pz,_,_) => into.Add((id,px,pz)));
        }
        Collect(layout,first);
        Collect(reload,again);
        Collect(other,changed);
        Assert.Greater(first.Count,0);
        Assert.AreEqual(first.Count,again.Count);
        for (int i=0; i<first.Count; i++)
        {
            Assert.AreEqual(first[i],again[i]);
            Assert.IsTrue(WoodlandRoots.IsRoot(first[i].id));
        }
        bool same = first.Count == changed.Count;
        for (int i=0; same && i<first.Count; i++)
            same = first[i] == changed[i];
        Assert.IsFalse(same);

        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Axe,1));
        bag.Edit(BagAction.Transfer,0);
        var root = new ItemStack(Item.Wood,1);
        Assert.AreEqual(BagResult.Ok,bag.Strike(Item.Axe,ref root,0));
        Assert.AreEqual(0,root.Count);
        Assert.AreEqual(1,bag[0].Count);
        Assert.AreEqual(BagResult.Gone,bag.Strike(Item.Axe,ref root,1));
    }

    [Test]
    public void MushroomsRepeatBySeedAndStayOffOpenGround()
    {
        var layout = new WoodlandLayout(2031,2000);
        var reload = new WoodlandLayout(2031,2000);
        var other = new WoodlandLayout(2077,2000);
        var first = new System.Collections.Generic.List<(float x, float z)>();
        var again = new System.Collections.Generic.List<(float x, float z)>();
        var changed = new System.Collections.Generic.List<(float x, float z)>();
        void Collect(WoodlandLayout map, System.Collections.Generic.List<(float x, float z)> into)
        {
            for (int z=-2; z<=2; z++)
            for (int x=-2; x<=2; x++)
                WoodlandMushrooms.Each(map,x,z,32,(_,_) => false,(px,pz,_,_) => into.Add((px,pz)));
        }
        Collect(layout,first);
        Collect(reload,again);
        Collect(other,changed);
        Assert.Greater(first.Count,0);
        Assert.Less(first.Count,30);
        Assert.AreEqual(first.Count,again.Count);
        for (int i=0; i<first.Count; i++)
        {
            Assert.AreEqual(first[i],again[i]);
            Assert.GreaterOrEqual(layout.CanopyAt(first[i].x,first[i].z),WoodlandMushrooms.Woods);
        }
        bool same = first.Count == changed.Count;
        for (int i=0; same && i<first.Count; i++)
            same = first[i] == changed[i];
        Assert.IsFalse(same);
        int cellZ = Mathf.FloorToInt(layout.ClearingZ/32);
        for (int z=cellZ-1; z<=cellZ+1; z++)
        for (int x=-1; x<=1; x++)
            WoodlandMushrooms.Each(layout,x,z,32,(_,_) => false,(px,pz,_,_) =>
                Assert.GreaterOrEqual(layout.CanopyAt(px,pz),WoodlandMushrooms.Woods));
        for (int depth=-18; depth<=18; depth+=3)
        for (int x=-16; x<=16; x+=2)
            Assert.AreEqual(0f,layout.CanopyAt(x,layout.ClearingZ+depth));
        Assert.AreEqual(2,WoodlandMushrooms.Yield);
        Assert.AreEqual(20,ItemStack.Limit(Item.Mushrooms));
        Assert.AreEqual(20,ItemStack.Limit(Item.CookedMushrooms));
        Assert.IsFalse(WoodlandMushrooms.IsPatch(0,1,.531f));
        Assert.IsTrue(WoodlandMushrooms.IsPatch(3,.5f,.531f));
        Assert.IsFalse(WoodlandMushrooms.IsPatch(3,.5f,.56f));
        Assert.IsFalse(WoodlandMushrooms.Fits(layout,0,layout.ClearingZ));
    }

    [Test]
    public void SavedPebblesBecomeStoneAndHandRecipesUseStone()
    {
        var recipes = WoodlandRecipes.Load();
        var tool = recipes.Find((int)Item.StoneTool);
        var pick = recipes.Find((int)Item.Pick);
        Assert.AreEqual(Item.Stone,tool.Costs[0].Kind);
        Assert.AreEqual(2,tool.Costs[0].Amount);
        Assert.AreEqual(Item.Stone,pick.Costs[1].Kind);
        Assert.AreEqual(2,pick.Costs[1].Amount);
        var saved = new SavedStack { Kind = (byte)Item.Pebble, Count = 3 }.ToStack();
        Assert.AreEqual(Item.Stone,saved.Kind);
        Assert.AreEqual(3,saved.Count);
    }

    [Test]
    public void MediumRocksRepeatBySeedAndYieldStein()
    {
        var layout = new WoodlandLayout(2031,2000);
        var reload = new WoodlandLayout(2031,2000);
        var other = new WoodlandLayout(2077,2000);
        var first = new System.Collections.Generic.List<(float x, float z)>();
        var again = new System.Collections.Generic.List<(float x, float z)>();
        var changed = new System.Collections.Generic.List<(float x, float z)>();
        void Collect(WoodlandLayout map, System.Collections.Generic.List<(float x, float z)> into)
        {
            for (int z=-2; z<=2; z++)
            for (int x=-2; x<=2; x++)
                WoodlandStones.Each(map,x,z,32,(_,_) => false,(px,pz,_,_) => into.Add((px,pz)));
        }
        Collect(layout,first);
        Collect(reload,again);
        Collect(other,changed);
        Assert.Greater(first.Count,8);
        Assert.AreEqual(first.Count,again.Count);
        for (int i=0; i<first.Count; i++)
            Assert.AreEqual(first[i],again[i]);
        bool same = first.Count == changed.Count;
        for (int i=0; same && i<first.Count; i++)
            same = first[i] == changed[i];
        Assert.IsFalse(same);
        Assert.IsTrue(WoodlandStones.IsMediumRock(3,.5f,.62f));
        Assert.IsFalse(WoodlandStones.IsMediumRock(3,.5f,.58f));
        Assert.IsFalse(WoodlandStones.IsMediumRock(3,.5f,.70f));
        Assert.IsFalse(WoodlandStones.IsMediumRock(.9f,.5f,.62f));
        Assert.AreEqual(50,ItemStack.Limit(Item.Stone));
        var bag = new WoodlandInventory();
        Assert.AreEqual(BagResult.Ok,bag.Receive(new ItemStack(Item.Stone,1)));
        Assert.AreEqual(1,bag.Count(Item.Stone));
    }

    [Test]
    public void SaplingsRepeatBySeedYieldFibreAndBranchTwice()
    {
        var layout = new WoodlandLayout(2031,2000);
        var reload = new WoodlandLayout(2031,2000);
        var other = new WoodlandLayout(2077,2000);
        var first = new System.Collections.Generic.List<(int id, float x, float z)>();
        var again = new System.Collections.Generic.List<(int id, float x, float z)>();
        var changed = new System.Collections.Generic.List<(int id, float x, float z)>();
        void Collect(WoodlandLayout map, System.Collections.Generic.List<(int id, float x, float z)> into)
        {
            for (int z=-2; z<=2; z++)
            for (int x=-2; x<=2; x++)
                WoodlandSaplings.Each(map,x,z,32,(_,_) => false,(id,px,pz) => into.Add((id,px,pz)));
        }
        Collect(layout,first);
        Collect(reload,again);
        Collect(other,changed);
        Assert.Greater(first.Count,0);
        Assert.AreEqual(first.Count,again.Count);
        var roots = new System.Collections.Generic.HashSet<int>();
        for (int z=-2; z<=2; z++)
        for (int x=-2; x<=2; x++)
            WoodlandRoots.Each(layout,x,z,32,(_,_) => false,(id,_,_,_,_) => roots.Add(id));
        for (int i=0; i<first.Count; i++)
        {
            Assert.AreEqual(first[i],again[i]);
            Assert.IsTrue(WoodlandSaplings.IsSapling(first[i].id));
            Assert.IsFalse(WoodlandRoots.IsRoot(first[i].id));
            Assert.IsFalse(roots.Contains(first[i].id));
        }
        bool same = first.Count == changed.Count;
        for (int i=0; same && i<first.Count; i++)
            same = first[i] == changed[i];
        Assert.IsFalse(same);

        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Axe,1));
        bag.Edit(BagAction.Transfer,0);
        var tree = new ItemStack(Item.Fibre,WoodlandSaplings.Hits);
        Assert.AreEqual(BagResult.Ok,bag.Strike(Item.Axe,ref tree,Item.Branch,0));
        Assert.AreEqual(1,tree.Count);
        Assert.AreEqual(1,Total(bag,Item.Fibre));
        Assert.AreEqual(1,Total(bag,Item.Branch));
        Assert.AreEqual(BagResult.Ok,bag.Strike(Item.Axe,ref tree,Item.Branch,1));
        Assert.AreEqual(0,tree.Count);
        Assert.AreEqual(2,Total(bag,Item.Fibre));
        Assert.AreEqual(2,Total(bag,Item.Branch));
        Assert.AreEqual(BagResult.Gone,bag.Strike(Item.Axe,ref tree,Item.Branch,2));

        var packed = new WoodlandInventory();
        packed.Receive(new ItemStack(Item.Axe,1));
        packed.Edit(BagAction.Transfer,0);
        for (int i=0; i<WoodlandInventory.Size; i++)
            if (packed[i].Kind == Item.None) packed.Receive(new ItemStack(Item.Fibre,50));
        int packedFibre = Total(packed,Item.Fibre);
        var leftover = new ItemStack(Item.Fibre,WoodlandSaplings.Hits);
        Assert.AreEqual(BagResult.Full,packed.Strike(Item.Axe,ref leftover,Item.Branch,0));
        Assert.AreEqual(WoodlandSaplings.Hits,leftover.Count);
        Assert.AreEqual(packedFibre,Total(packed,Item.Fibre));
        Assert.AreEqual(0,Total(packed,Item.Branch));
    }

    [Test]
    public void StandsGroupNeighboursAcrossStreamingSeamsAndRepeatBySeed()
    {
        var layout = new WoodlandLayout(2031,2000);
        var reload = new WoodlandLayout(2031,2000);
        var other = new WoodlandLayout(2077,2000);
        var stands = new System.Collections.Generic.HashSet<WoodlandStand>();
        int samples = 0, matching = 0, changed = 0;
        for (int x=-320; x<=320; x+=32)
        for (int z=-320; z<=320; z+=8)
        {
            var left = layout.StandAt(x-1,z);
            Assert.AreEqual(left,reload.StandAt(x-1,z));
            stands.Add(left);
            if (left == layout.StandAt(x+1,z)) matching++;
            if (left != other.StandAt(x-1,z)) changed++;
            samples++;
        }
        Assert.AreEqual(4,stands.Count);
        Assert.Greater(matching,samples*.80f);
        Assert.Greater(changed,samples*.40f);
        Assert.AreEqual(WoodlandStand.Spruce,layout.StandAt(-9,layout.ClearingZ-9));
        Assert.AreEqual(WoodlandStand.Birch,layout.StandAt(9,layout.ClearingZ-9));
    }

    [TestCase(1000)]
    [TestCase(2000)]
    [TestCase(4000)]
    public void ForestContinuesPastAllEdgesAndCorners(int size)
    {
        var layout = new WoodlandLayout(2031,size);
        Assert.That(layout.TerrainSize, Is.GreaterThan(size + 2*100));
        foreach (int x in new[] {-1,0,1})
        foreach (int z in new[] {-1,0,1})
        {
            if (x == 0 && z == 0) continue;
            var direction = new Vector3(x,0,z);
            var start = direction * (size*.5f-1);
            var end = start + layout.LimitStep(start, direction*10, .31f);
            Assert.That(layout.EdgeDistance(end.x,end.z),Is.EqualTo(.31f).Within(.001f));
            Assert.That(layout.LimitStep(end, -direction, .31f),Is.EqualTo(-direction));
            Assert.That(layout.EdgeDistance(x*size*.5f,z*size*.5f),Is.Zero);
        }
    }

    [TestCase(2031,1000)]
    [TestCase(4062,4000)]
    public void TerrainIsFlatThroughTheForestMargin(int seed, int size)
    {
        var map = new WoodlandLayout(seed,size).Heights(out _);
        float level = map[0,0];
        Assert.That(level,Is.InRange(.01f,1f));
        foreach (float sample in map)
            if (sample != level) Assert.Fail($"Expected flat terrain at {level}, got {sample}");
    }

    [Test]
    public void BoundaryAllowsWalkingAlongIt()
    {
        var layout = new WoodlandLayout(2031,2000);
        var step = layout.LimitStep(new Vector3(999.7f,20,0),new Vector3(1,0,1),.3f);
        Assert.That(step,Is.EqualTo(Vector3.forward));
    }

    [Test]
    public void FinishedBuildingsCoverLooseFindsOnTheirFootprint()
    {
        var flag = new SiteData { Kind = SiteKind.Flag, Point = new Vector3(0,32.12f,0), Rotation = 0 };
        var fire = new SiteData { Kind = SiteKind.Fire, Point = new Vector3(4,32,0) };
        var wall = new SiteData { Kind = SiteKind.Wall, Point = new Vector3(0,32.12f,2), Rotation = 0 };
        Assert.IsTrue(flag.Covers(new Vector3(.4f,32f,.4f)));
        Assert.IsFalse(flag.Covers(new Vector3(.8f,32f,0)));
        Assert.IsFalse(flag.Covers(new Vector3(0,35.2f,0)));
        Assert.IsTrue(fire.Covers(new Vector3(4.4f,32f,.3f)));
        Assert.IsFalse(fire.Covers(new Vector3(5.2f,32f,0)));
        Assert.IsTrue(wall.Covers(new Vector3(.4f,32.12f,2.05f)));
        Assert.IsFalse(wall.Covers(new Vector3(.4f,32.12f,2.3f)));
        wall.Point = new Vector3(0,32.12f,WoodlandGrid.Half);
        Assert.IsTrue(wall.Covers(new Vector3(.4f,32.12f,WoodlandGrid.Half+.05f)));
        Assert.IsFalse(wall.Covers(new Vector3(.4f,32.12f,WoodlandGrid.Half+.3f)));
        Assert.IsFalse(new SiteData { Kind = SiteKind.TurnStair, Point = flag.Point }.Covers(flag.Point));
    }

    [Test]
    public void TreesAndRocksBlockOnlyWhenTheyStandOnTheNewPiece()
    {
        var floor = new SiteData { Kind = SiteKind.Floor, Point = new Vector3(4,32.12f,0), Rotation = 0 };
        var wall = new SiteData { Kind = SiteKind.Wall, Point = new Vector3(0,32.12f,2), Rotation = 0 };
        Assert.IsTrue(floor.ObstacleBlocks(new Vector3(4.4f,32f,.4f)));
        Assert.IsFalse(floor.ObstacleBlocks(new Vector3(1.7f,32f,0)));
        wall.Point = new Vector3(0,32.12f,WoodlandGrid.Half);
        Assert.IsTrue(wall.ObstacleBlocks(new Vector3(.4f,32.12f,WoodlandGrid.Half+.1f)));
        Assert.IsFalse(wall.ObstacleBlocks(new Vector3(.4f,32.12f,WoodlandGrid.Half+.6f)));
    }

    [Test]
    public void DayCycleKeepsFortyMinuteDayAndTwentyMinuteNight()
    {
        Assert.AreEqual(2400,WoodlandClock.DaySeconds);
        Assert.AreEqual(1200,WoodlandClock.NightSeconds);
        Assert.AreEqual(0,WoodlandClock.NightAmount(WoodlandClock.StartSeconds));
        Assert.AreEqual("Tag",WoodlandClock.Phase(WoodlandClock.StartSeconds));
        Assert.AreEqual(1,WoodlandClock.NightAmount(WoodlandClock.FullNightSeconds));
        Assert.AreEqual("Nacht",WoodlandClock.Phase(WoodlandClock.FullNightSeconds));
        Assert.Greater(WoodlandClock.NightAmount(WoodlandClock.DaySeconds-WoodlandClock.DawnSeconds/2),0);
        Assert.Less(WoodlandClock.NightAmount(WoodlandClock.DaySeconds-WoodlandClock.DawnSeconds/2),1);
        Assert.AreEqual(WoodlandClock.StartSeconds,WoodlandClock.Wrap(WoodlandClock.StartSeconds+WoodlandClock.CycleSeconds));
        Assert.AreEqual("01:30",WoodlandClock.Stamp(WoodlandClock.StartSeconds));
        Assert.AreEqual("40:00",WoodlandClock.Stamp(WoodlandClock.DaySeconds));
        Assert.AreEqual("00:00",WoodlandClock.Stamp(WoodlandClock.CycleSeconds));
        Assert.IsFalse(WoodlandClock.Night(WoodlandClock.StartSeconds));
        Assert.IsTrue(WoodlandClock.Night(WoodlandClock.FullNightSeconds));
    }

    [Test]
    public void FreeBuildingCompletesWithoutMaterialsAndKeepsPaidPiecesStanding()
    {
        bool charged = WoodlandBuildCatalog.ChargeMaterials;
        try
        {
            WoodlandBuildCatalog.ChargeMaterials = false;
            var sites = new WoodlandSites((_,_) => Assert.Fail());
            var empty = new WoodlandInventory();
            Assert.AreEqual(SiteResult.Planned,sites.Place(1,Vector3.zero,SiteKind.Flag,Vector3.zero,0));
            Assert.AreEqual(SiteResult.Completed,sites.Interact(1,Vector3.zero,1,SiteAction.Pay,empty));
            Assert.IsTrue(sites.Get(1).Data.Complete);
            Assert.AreEqual(7,sites.Get(1).Data.Wood);
            Assert.AreEqual(3,sites.Get(1).Data.Other);
            Assert.AreEqual(0,empty.Count(Item.Wood));
            WoodlandBuildCatalog.ChargeMaterials = true;
            Assert.IsTrue(sites.Get(1).Data.Complete);
            var paid = Materials();
            Assert.AreEqual(SiteResult.Planned,sites.Place(1,Vector3.right*4,SiteKind.Floor,Vector3.right*4,0));
            Assert.AreEqual(SiteResult.Completed,sites.Interact(1,Vector3.right*4,2,SiteAction.Pay,paid));
            Assert.AreEqual(15,paid.Count(Item.Wood));
        }
        finally { WoodlandBuildCatalog.ChargeMaterials = charged; }
    }

    [Test]
    public void FreeCraftingCompletesWithoutMaterialsAndKeepsRequiredTools()
    {
        bool charged = WoodlandBuildCatalog.ChargeMaterials;
        try
        {
            WoodlandBuildCatalog.ChargeMaterials = false;
            var recipes = WoodlandRecipes.Load();
            var bag = new WoodlandInventory();
            var craft = new WoodlandCraft();
            Assert.AreEqual(BagResult.Missing,craft.Start(bag,recipes.Find((int)Item.Handle),0));
            bag.Receive(new ItemStack(Item.StoneTool,1));
            Assert.AreEqual(BagResult.Ok,craft.Start(bag,recipes.Find((int)Item.Handle),0));
            Assert.IsTrue(craft.Complete(bag,10,out var result,out var made));
            Assert.AreEqual(BagResult.Ok,result);
            Assert.AreEqual(Item.Handle,made.Kind);
            Assert.AreEqual(1,bag.Count(Item.Handle));
            Assert.AreEqual(1,bag.Count(Item.StoneTool));
            Assert.AreEqual(0,bag.Count(Item.Branch));
        }
        finally { WoodlandBuildCatalog.ChargeMaterials = charged; }
    }

    [Test]
    public void DebugSpawnFillsAFullStackAndALoadedMagazine()
    {
        var bag = new WoodlandInventory();
        Assert.AreEqual(BagResult.Ok,bag.Spawn(Item.Wood));
        Assert.AreEqual(ItemStack.Limit(Item.Wood),bag.Count(Item.Wood));
        Assert.AreEqual(BagResult.Ok,bag.Spawn(Item.Axe));
        Assert.AreEqual(1,bag.Count(Item.Axe));
        Assert.AreEqual(BagResult.Ok,bag.Spawn(Item.MagPistol));
        Assert.AreEqual(WoodlandArms.Capacity(Item.MagPistol),bag.Rounds(Item.MagPistol));
        Assert.AreEqual(BagResult.Missing,bag.Spawn(Item.None));
        Assert.AreEqual(BagResult.Missing,bag.Spawn(Item.Pebble));
    }

    [TestCase(1000)]
    [TestCase(2000)]
    [TestCase(4000)]
    public void DebugMapPlacesTheSouthClearingTenPercentInFromTheEdge(int size)
    {
        var layout = new WoodlandLayout(2031,size);
        Assert.AreEqual(-size*.4f,layout.ClearingZ,.0001f);
        var spawn = layout.MapUv(0,layout.ClearingZ);
        var south = layout.MapUv(0,-layout.size*.5f);
        var north = layout.MapUv(0,layout.size*.5f);
        Assert.AreEqual(.5f,spawn.x,.0001f);
        Assert.AreEqual(Mathf.Lerp(south.y,north.y,.1f),spawn.y,.0001f);
        Assert.Less(layout.MapUv(-layout.size*.5f,0).x,.5f);
        Assert.Greater(layout.MapUv(layout.size*.5f,0).x,.5f);
    }

    [TestCase(2000)]
    [TestCase(4000)]
    public void DebugMapFillsASurvivalOverviewWithinHalfASecond(int size)
    {
        var layout = new WoodlandLayout(2031,size);
        WoodlandSurvivalMap.Bind(layout,true);
        try
        {
            WoodlandMeadow.CanopyAt(layout,0,layout.ClearingZ);
            WoodlandPlains.CanopyAt(layout,0,layout.ClearingZ);
            var pixels = new Color32[WoodlandDebugMap.Pixels*WoodlandDebugMap.Pixels];
            var watch = System.Diagnostics.Stopwatch.StartNew();
            WoodlandDebugMap.Fill(layout,false,false,true,true,false,pixels);
            watch.Stop();
            Assert.Less(watch.Elapsed.TotalMilliseconds,500);
            float step = layout.TerrainSize/(float)WoodlandDebugMap.Pixels;
            int px = Mathf.Clamp(Mathf.FloorToInt((0f+layout.TerrainSize*.5f)/step),0,WoodlandDebugMap.Pixels-1);
            int py = Mathf.Clamp(Mathf.FloorToInt((layout.ClearingZ+layout.TerrainSize*.5f)/step),0,WoodlandDebugMap.Pixels-1);
            var mark = pixels[py*WoodlandDebugMap.Pixels+px];
            Assert.Greater(mark.r,180);
            Assert.Greater(mark.g,140);
        }
        finally { WoodlandSurvivalMap.Bind(layout,false); }
    }

    [TestCase(0f,"Norden")]
    [TestCase(45f,"Nordosten")]
    [TestCase(90f,"Osten")]
    [TestCase(154f,"Südosten")]
    [TestCase(180f,"Süden")]
    [TestCase(225f,"Südwesten")]
    [TestCase(270f,"Westen")]
    [TestCase(315f,"Nordwesten")]
    [TestCase(360f,"Norden")]
    [TestCase(-90f,"Westen")]
    public void CameraYawMapsToCompassPoints(float yaw, string point)
    {
        Assert.AreEqual(point,WoodlandCompass.Point(yaw));
        Assert.AreEqual(Mathf.Repeat(yaw,360f),WoodlandCompass.Heading(yaw),.001f);
    }

    [Test]
    public void NightSightHidesUnlitTargetsAndKeepsLitOnes()
    {
        var from = Vector3.zero;
        var near = new Vector3(20,0,0);
        var mid = new Vector3(30,0,0);
        var far = new Vector3(50,0,0);
        Assert.IsTrue(WoodlandSight.Seen(from,mid,WoodlandSight.PlayerDayRange,0,false));
        Assert.IsTrue(WoodlandSight.Seen(from,near,WoodlandSight.PlayerDayRange,1,false));
        Assert.IsFalse(WoodlandSight.Seen(from,mid,WoodlandSight.PlayerDayRange,1,false));
        Assert.IsTrue(WoodlandSight.Seen(from,mid,WoodlandSight.PlayerDayRange,1,true));
        Assert.IsFalse(WoodlandSight.Seen(from,far,WoodlandSight.PlayerDayRange,1,true));
        Assert.AreEqual(22.5f,WoodlandSight.NightRange(WoodlandSight.PlayerDayRange,1));
        Assert.IsTrue(WoodlandSight.Watched(from,new Vector3(0,0,-12),WoodlandSight.PlayerDayRange,0,false,true));
        Assert.IsTrue(WoodlandSight.Watched(from,new Vector3(0,0,12),WoodlandSight.PlayerDayRange,0,false,true));
        Assert.IsFalse(WoodlandSight.Watched(from,new Vector3(0,0,12),WoodlandSight.PlayerDayRange,0,false,false));
        Assert.AreEqual(WoodlandSight.LeanWalk,WoodlandSight.Pace(false,false,false,1));
        Assert.AreEqual(3.7f,WoodlandSight.Pace(false,false,false,0));
        Assert.AreEqual(WoodlandSight.DrawWalk,WoodlandSight.Pace(false,false,false,0,true));
        Assert.Greater(WoodlandSight.LeanShift(0,1).x,.5f);
        var feetMark = WoodlandSight.ClearMark(Vector3.zero,new Vector3(.1f,0,.05f),0);
        var feetFlat = feetMark; feetFlat.y = 0;
        Assert.Greater(feetFlat.magnitude,WoodlandSight.MinMark-.01f);
        Assert.Greater(feetMark.y,WoodlandSight.EyeHeight(false)-.01f);
        Assert.IsFalse(WoodlandSight.FarMark(Vector3.zero,new Vector3(.2f,0,.1f)));
        var farMark = new Vector3(4.5f,1.55f,12f);
        Assert.AreEqual(farMark,WoodlandSight.ClearMark(Vector3.zero,farMark,0));
        Assert.IsTrue(WoodlandSight.FarMark(Vector3.zero,farMark));
        Assert.AreEqual(21f,WoodlandSight.Turn(0,90,.1f),1e-3);
        Assert.AreEqual(0f,WoodlandSight.Fade(0,false,.1f));
        Assert.AreEqual(.1f/WoodlandSight.FadeTime,WoodlandSight.Fade(0,true,.1f),1e-4);
        Assert.IsTrue(WoodlandSight.Lit(new Vector3(3,0,0),Vector3.zero,WoodlandSight.TorchLight));
        Assert.IsFalse(WoodlandSight.Lit(new Vector3(13,0,0),Vector3.zero,WoodlandSight.FireLight));
        var lamp = new SiteData { Kind = SiteKind.LampA, Point = Vector3.zero, Rotation = 0 };
        var origin = WoodlandSight.LampOrigin(lamp);
        var beam = WoodlandSight.LampBeam(lamp);
        Assert.IsTrue(WoodlandSight.Covers(origin+beam*6,origin,WoodlandSight.LampLight,beam,WoodlandSight.LampCone));
        Assert.IsFalse(WoodlandSight.Covers(origin-beam*6,origin,WoodlandSight.LampLight,beam,WoodlandSight.LampCone));
        Assert.IsTrue(WoodlandSight.Covers(origin+Vector3.back,origin,WoodlandSight.LampLight,beam,WoodlandSight.LampCone));
        Assert.IsFalse(WoodlandSight.Covers(origin+beam*(WoodlandSight.LampLight+1),origin,WoodlandSight.LampLight,beam,WoodlandSight.LampCone));
    }

    [Test]
    public void TorchRecipeUsesBranchAndFibre()
    {
        var recipes = WoodlandRecipes.Load();
        var recipe = recipes.Find((int)Item.Torch);
        Assert.IsNotNull(recipe);
        Assert.AreEqual(2,recipe.Seconds);
        Assert.AreEqual(Item.None,recipe.RequiredTool);
        var bag = new WoodlandInventory();
        var craft = new WoodlandCraft();
        Assert.AreEqual(BagResult.Missing,craft.Start(bag,recipe,0));
        bag.Receive(new ItemStack(Item.Branch,1));
        bag.Receive(new ItemStack(Item.Fibre,1));
        Assert.AreEqual(BagResult.Ok,craft.Start(bag,recipe,0));
        Assert.IsTrue(craft.Complete(bag,3,out var result,out var made));
        Assert.AreEqual(BagResult.Ok,result);
        Assert.AreEqual(Item.Torch,made.Kind);
        Assert.AreEqual(5,ItemStack.Limit(Item.Torch));
    }

    [Test]
    public void WallTorchRecipePlacesOnAFinishedWallAndLights()
    {
        var recipes = WoodlandRecipes.Load();
        var recipe = recipes.Find((int)Item.WallTorch);
        Assert.IsNotNull(recipe);
        Assert.AreEqual(2,recipe.Seconds);
        Assert.AreEqual(Item.Torch,recipe.Costs[0].Kind);
        Assert.AreEqual(1,recipe.Costs[0].Amount);
        Assert.AreEqual(Item.Wood,recipe.Costs[1].Kind);
        Assert.AreEqual(2,recipe.Costs[1].Amount);
        Assert.AreEqual(5,ItemStack.Limit(Item.WallTorch));
        Assert.AreEqual("Wandfackel",WoodlandBuildCatalog.Get(SiteKind.WallTorch).Title);
        Assert.IsTrue(WoodlandBuildCatalog.Light(SiteKind.WallTorch));
        Assert.AreEqual(WoodlandSight.TorchLight,WoodlandBuildCatalog.Get(SiteKind.WallTorch).Light);

        var bag = new WoodlandInventory();
        var craft = new WoodlandCraft();
        bag.Receive(new ItemStack(Item.Torch,1));
        bag.Receive(new ItemStack(Item.Wood,2));
        Assert.AreEqual(BagResult.Ok,craft.Start(bag,recipe,0));
        Assert.IsTrue(craft.Complete(bag,3,out var result,out var made));
        Assert.AreEqual(BagResult.Ok,result);
        Assert.AreEqual(Item.WallTorch,made.Kind);

        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        var wallAt = new Vector3(0,0,WoodlandGrid.Half);
        Construct(sites,SiteKind.Wall,wallAt);
        Assert.AreEqual(SiteResult.NeedWall,WoodlandSites.Layout(sites.All,1,SiteKind.WallTorch,Vector3.right*4,0,out _));
        var aim = wallAt+Vector3.forward*.2f;
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.WallTorch,aim,0,out var preview));
        Assert.AreEqual(1,preview.OtherCost);
        Assert.AreEqual(Item.WallTorch,preview.Material);
        Assert.Less(Mathf.Abs(preview.Point.z-wallAt.z),.4f);
        int id = 0;
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,aim,SiteKind.WallTorch,aim,0));
        foreach (var site in sites.All) id = Mathf.Max(id,site.Data.Id);
        var pay = new WoodlandInventory();
        Assert.AreEqual(SiteResult.Missing,sites.Interact(1,aim,id,SiteAction.Pay,pay));
        pay.Receive(new ItemStack(Item.WallTorch,1));
        Assert.AreEqual(SiteResult.Completed,sites.Interact(1,aim,id,SiteAction.Pay,pay));
        Assert.AreEqual(0,pay.Count(Item.WallTorch));
        Assert.IsTrue(WoodlandBuildCatalog.Lit(sites.Get(id).Data));
        Assert.IsTrue(WoodlandGrid.HostWall(sites.All,sites.Get(id).Data,out _));
    }

    [Test]
    public void SeedAndVersionSurviveRestart()
    {
        string path = Path.Combine(Application.temporaryCachePath,System.Guid.NewGuid()+".json");
        try
        {
            var first = WoodlandLayout.Open(path,2031,2000);
            first.Heights(out uint signature);
            WoodlandLayout.Open(path,2031,2000).Heights(out uint reloaded);
            new WoodlandLayout(4062,2000).Heights(out uint other);
            Assert.AreEqual(signature,reloaded);
            Assert.AreNotEqual(signature,other);
            Assert.Throws<InvalidDataException>(() => WoodlandLayout.Open(path,1,2000));
            first.version--;
            File.WriteAllText(path,JsonUtility.ToJson(first));
            Assert.Throws<InvalidDataException>(() => WoodlandLayout.Open(path,2031,2000));
        }
        finally { File.Delete(path); }
    }

    [Test]
    public void BuildBarFitsNumberKeysAndHasAnIconForEveryPlan()
    {
        var tabs = (BuildTab[])System.Enum.GetValues(typeof(BuildTab));
        Assert.LessOrEqual(tabs.Length,10);
        var counts = new int[tabs.Length];
        var names = new System.Collections.Generic.HashSet<string>();
        foreach (var piece in WoodlandBuildCatalog.Pieces)
        {
            Assert.IsTrue(names.Add(piece.Title),piece.Title);
            Assert.NotNull(Resources.Load<Texture2D>("WoodlandBuild/"+piece.Kind),piece.Title);
            counts[(int)piece.Tab]++;
        }
        foreach (var action in (SiteAction[])System.Enum.GetValues(typeof(SiteAction)))
        {
            if (action < SiteAction.CutDoor || action is SiteAction.Mark or SiteAction.Demolish or SiteAction.Upgrade) continue;
            Assert.NotNull(Resources.Load<Texture2D>("WoodlandBuild/"+action),action.ToString());
            counts[(int)BuildTab.Walls]++;
        }
        Assert.NotNull(Resources.Load<Texture2D>("WoodlandBuild/Demolish"));
        Assert.NotNull(Resources.Load<Texture2D>("WoodlandBuild/Upgrade"));
        Assert.LessOrEqual(tabs.Length+2,10);
        foreach (var tab in tabs)
            Assert.That(counts[(int)tab],Is.InRange(1,9),tab+" (0 is reserved for back)");
        Assert.IsTrue(WoodlandBuildCatalog.Listed(SiteKind.Flag,false));
        Assert.IsFalse(WoodlandBuildCatalog.Listed(SiteKind.Floor,false));
        Assert.IsFalse(WoodlandBuildCatalog.Listed(SiteKind.Wall,false));
        int listed = 0;
        foreach (var piece in WoodlandBuildCatalog.Pieces)
        {
            Assert.AreEqual(piece.Kind != SiteKind.Flag,WoodlandBuildCatalog.Listed(piece.Kind,true),piece.Title);
            if (WoodlandBuildCatalog.Listed(piece.Kind,true) && piece.Tab == BuildTab.Parts) listed++;
        }
        Assert.That(listed,Is.InRange(1,9));
    }

    [Test]
    public void ApprovedPackPiecesPlaceAndStorageOpensLikeAChest()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        var bag = Materials();
        Assert.IsTrue(WoodlandBuildCatalog.Known(SiteKind.WorkbenchA));
        Assert.AreEqual("SM_Wood_Workbench",WoodlandBuildCatalog.Get(SiteKind.WorkbenchA).Mesh);
        Assert.IsTrue(WoodlandBuildCatalog.Known(SiteKind.WoodBarrel));
        Assert.IsTrue(WoodlandBuildCatalog.Storage(SiteKind.WoodBarrel));
        Assert.AreEqual("Fass",WoodlandBuildCatalog.Get(SiteKind.WoodBarrel).Title);
        Assert.AreEqual("SM_Wood_Barrel",WoodlandBuildCatalog.Get(SiteKind.WoodBarrel).Mesh);
        Assert.AreEqual("Fundament",WoodlandBuildCatalog.Get(SiteKind.Floor).Title);
        Assert.IsTrue(WoodlandBuildCatalog.Storage(SiteKind.WoodCrate));
        Assert.AreEqual("Lange Lagerkiste",WoodlandBuildCatalog.Get(SiteKind.WoodCrate).Title);
        Assert.AreEqual("SM_Wood_Crate",WoodlandBuildCatalog.Get(SiteKind.WoodCrate).Mesh);
        Assert.IsTrue(WoodlandBuildCatalog.Bed(SiteKind.BedB));
        Assert.IsFalse(WoodlandBuildCatalog.Known(SiteKind.Chest));
        Assert.IsFalse(WoodlandBuildCatalog.Known(SiteKind.BoxA));
        Assert.IsFalse(WoodlandBuildCatalog.Known(SiteKind.BarrelA));
        Assert.IsFalse(WoodlandBuildCatalog.Known(SiteKind.FoodShelfB));
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,Vector3.right*8,SiteKind.BoxA,Vector3.right*8,0));
        Assert.IsFalse(WoodlandBuildCatalog.Known(SiteKind.Fire));
        Assert.IsFalse(WoodlandBuildCatalog.Known(SiteKind.BedA));
        Assert.IsFalse(WoodlandBuildCatalog.Known(SiteKind.BedC));
        Assert.IsFalse(WoodlandBuildCatalog.Known(SiteKind.Cabinet));
        Assert.IsFalse(WoodlandBuildCatalog.Known(SiteKind.Cupboard));
        Assert.IsFalse(WoodlandBuildCatalog.Known(SiteKind.DresserA));
        Assert.IsFalse(WoodlandBuildCatalog.Known(SiteKind.FloorCabinetA));
        Assert.IsFalse(WoodlandBuildCatalog.Known(SiteKind.WoodFence));
        Assert.IsFalse(WoodlandBuildCatalog.Known(SiteKind.Gate));
        Assert.AreEqual("Zaun",WoodlandBuildCatalog.Get(SiteKind.WoodFenceA).Title);
        Assert.AreEqual("Wehrgang",WoodlandBuildCatalog.Get(SiteKind.Walkway).Title);
        Assert.IsTrue(WoodlandBuildCatalog.Known(SiteKind.Walkway));
        Assert.IsFalse(WoodlandBuildCatalog.Known(SiteKind.Ladder));
        Assert.AreEqual("Treppe",WoodlandBuildCatalog.Get(SiteKind.StraightStair).Title);
        Assert.AreEqual(4f,WoodlandBuildCatalog.Get(SiteKind.Walkway).Footprint.x*2,.001f);
        Assert.AreEqual(1.5f,WoodlandBuildCatalog.Get(SiteKind.Walkway).Footprint.y*2,.001f);
        Assert.AreEqual(2f,WoodlandBuildCatalog.Get(SiteKind.Walkway).Height,.001f);
        Assert.AreEqual(4f,WoodlandBuildCatalog.Get(SiteKind.WoodFenceA).Footprint.x*2,.001f);
        Assert.AreEqual(2f,WoodlandBuildCatalog.Get(SiteKind.WoodFence).Footprint.x*2,.001f);
        Assert.IsFalse(WoodlandBuildCatalog.Known(SiteKind.Barricade07));
        Assert.IsFalse(WoodlandBuildCatalog.Known(SiteKind.SandbagsB));
        Assert.AreEqual("SM_Sleeping_Bag",WoodlandBuildCatalog.Get(SiteKind.Bed).Mesh);
        Assert.AreEqual("Grill",WoodlandBuildCatalog.Get(SiteKind.Brazier).Title);
        Assert.AreEqual("Palisadentor",WoodlandBuildCatalog.Get(SiteKind.Gate).Title);
        Assert.AreEqual("Wandschrank",WoodlandBuildCatalog.Get(SiteKind.FloorCabinetA).Title);
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,Vector3.right*8,SiteKind.Chest,Vector3.right*8,0));
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,Vector3.left*8,SiteKind.Fire,Vector3.left*8,0));
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,Vector3.right*8,SiteKind.Gate,Vector3.right*8,0));
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,Vector3.forward*8,SiteKind.BedA,Vector3.forward*8,0));
        var bench = Vector3.right*6;
        var woodBarrel = Vector3.back*6;
        var woodCrate = new Vector3(6,0,4);
        var bed = Vector3.forward*6;
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,bench,SiteKind.WorkbenchA,bench,0));
        Assert.AreEqual(SiteResult.Completed,sites.Interact(1,bench,2,SiteAction.Pay,bag));
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,Vector3.left*6,SiteKind.BarrelA,Vector3.left*6,0));
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,Vector3.left*8,SiteKind.FoodShelfB,Vector3.left*8,0));
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,woodBarrel,SiteKind.WoodBarrel,woodBarrel,0));
        Assert.AreEqual(SiteResult.Completed,sites.Interact(1,woodBarrel,3,SiteAction.Pay,bag));
        Assert.NotNull(sites.Get(3).Chest);
        Assert.AreEqual(SiteResult.ChestOpened,sites.Interact(2,woodBarrel,3,SiteAction.Use,bag));
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,woodCrate,SiteKind.WoodCrate,woodCrate,0));
        Assert.AreEqual(SiteResult.Completed,sites.Interact(1,woodCrate,4,SiteAction.Pay,bag));
        Assert.NotNull(sites.Get(4).Chest);
        Assert.AreEqual(SiteResult.ChestOpened,sites.Interact(2,woodCrate,4,SiteAction.Use,bag));
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,bed,SiteKind.BedB,bed,0));
        Assert.AreEqual(SiteResult.Completed,sites.Interact(1,bed,5,SiteAction.Pay,bag));
        Assert.AreEqual(5,sites.ActiveBed(1));
        Assert.AreEqual(3,sites.Get(2).Data.WoodCost);
    }

    [Test]
    public void SpikeBarricadesHurtOnContactAndCrossSpikesOnlyFromTheFront()
    {
        var small = new SiteData { Kind = SiteKind.Barricade05, Point = Vector3.zero, Wood = 3 };
        var cross = new SiteData { Kind = SiteKind.Barricade06, Point = Vector3.zero, Wood = 3 };
        var turned = new SiteData { Kind = SiteKind.Barricade06, Point = Vector3.zero, Rotation = 2, Wood = 3 };
        const float radius = .31f, height = 1.85f;
        float smallZ = small.Footprint.y+radius, smallX = small.Footprint.x+radius;
        Assert.IsTrue(WoodlandSpikes.Contacts(small,new Vector3(0,0,smallZ),radius,height));
        Assert.IsTrue(WoodlandSpikes.Contacts(small,new Vector3(0,0,-smallZ),radius,height));
        Assert.IsTrue(WoodlandSpikes.Contacts(small,new Vector3(smallX,0,0),radius,height));
        Assert.IsTrue(WoodlandSpikes.Contacts(small,new Vector3(-smallX,0,0),radius,height));
        Assert.IsFalse(WoodlandSpikes.Contacts(small,new Vector3(0,0,smallZ+.4f),radius,height));
        float front = cross.Footprint.y+radius;
        Assert.IsTrue(WoodlandSpikes.Contacts(cross,new Vector3(0,0,front),radius,height));
        Assert.IsFalse(WoodlandSpikes.Contacts(cross,new Vector3(0,0,-front),radius,height));
        Assert.IsFalse(WoodlandSpikes.Contacts(cross,new Vector3(cross.Footprint.x+radius,0,0),radius,height));
        Assert.IsFalse(WoodlandSpikes.Contacts(cross,new Vector3(-(cross.Footprint.x+radius),0,0),radius,height));
        // A quarter turn swings the spiked face from +Z onto +X.
        Assert.IsTrue(WoodlandSpikes.Contacts(turned,new Vector3(front,0,0),radius,height));
        Assert.IsFalse(WoodlandSpikes.Contacts(turned,new Vector3(-front,0,0),radius,height));
        Assert.IsFalse(WoodlandSpikes.Contacts(turned,new Vector3(0,0,front),radius,height));
        var life = new WoodlandSurvival();
        Assert.IsTrue(life.Hurt(WoodlandSpikes.Hit));
        Assert.AreEqual(1-WoodlandSpikes.Hit,life.Health,1e-6);
        for (int i=0; i<20 && life.Alive; i++) life.Hurt(WoodlandSpikes.Hit);
        Assert.IsFalse(life.Alive);
        Assert.IsFalse(life.Hurt(WoodlandSpikes.Hit));
    }

    [Test]
    public void MarkedWallTurnsDemolishableAndReturnsHalfTheListedWood()
    {
        var drops = new System.Collections.Generic.List<ItemStack>();
        var sites = new WoodlandSites((_,stack) => drops.Add(stack));
        var p = Vector3.zero;
        int flag = Construct(sites,SiteKind.Flag,p);
        int wall = Construct(sites,SiteKind.Wall,Vector3.back*2);
        var bag = new WoodlandInventory();
        Assert.AreEqual(SiteResult.NeedMark,sites.Interact(1,Vector3.back*2,wall,SiteAction.Demolish,bag));
        Assert.AreEqual(SiteResult.NotOwner,sites.Interact(2,Vector3.back*2,wall,SiteAction.Mark,bag));
        Assert.AreEqual(SiteResult.TooFar,sites.Interact(1,Vector3.back*12,wall,SiteAction.Mark,bag));
        Assert.AreEqual(SiteResult.Marked,sites.Interact(1,Vector3.back*2,wall,SiteAction.Mark,bag));
        Assert.AreEqual(1,sites.Get(wall).Data.Mark);
        Assert.AreEqual(WallState.Solid,sites.Get(wall).Data.Wall);
        Assert.AreEqual(SiteResult.Unmarked,sites.Interact(1,Vector3.back*2,wall,SiteAction.Mark,bag));
        Assert.AreEqual(0,sites.Get(wall).Data.Mark);
        Assert.AreEqual(SiteResult.Marked,sites.Interact(1,Vector3.back*2,wall,SiteAction.Mark,bag));
        Assert.AreEqual(SiteResult.Demolished,sites.Interact(1,Vector3.back*2,wall,SiteAction.Demolish,bag));
        Assert.IsNull(sites.Get(wall));
        Assert.AreEqual(1,bag[0].Count);
        Assert.AreEqual(Item.Wood,bag[0].Kind);
        Assert.AreEqual(0,drops.Count);

        foreach (var side in new[] { Vector3.left,Vector3.right,Vector3.forward })
            Construct(sites,SiteKind.Wall,side*2);
        int last = Construct(sites,SiteKind.Wall,Vector3.back*2);
        Assert.AreNotEqual(0,sites.Get(flag).Data.Room);
        Assert.AreEqual(SiteKind.Deck,sites.Get(-1).Data.Kind);
        int upper = Construct(sites,SiteKind.Wall,Vector3.up*3+Vector3.left*2);
        Assert.AreEqual(SiteResult.Marked,sites.Interact(1,Vector3.back*2,last,SiteAction.Mark,bag));
        Assert.AreEqual(SiteResult.Demolished,sites.Interact(1,Vector3.back*2,last,SiteAction.Demolish,bag));
        Assert.AreEqual(0,sites.Get(flag).Data.Room);
        Assert.IsNull(sites.Get(-1));
        Assert.IsNull(sites.Get(upper));
        Assert.AreEqual(2,bag[0].Count);
        Assert.AreEqual(1,drops.Count);
        Assert.AreEqual(Item.Wood,drops[0].Kind);
        Assert.AreEqual(1,drops[0].Count);
    }

    [Test]
    public void OwnerCanDemolishEveryFinishedPieceOnTheClaim()
    {
        var drops = new System.Collections.Generic.List<ItemStack>();
        var sites = new WoodlandSites((_,stack) => drops.Add(stack));
        var bag = new WoodlandInventory();
        int flag = Construct(sites,SiteKind.Flag,Vector3.zero);
        EncloseTurn(sites,Vector3.zero);
        int wing = Construct(sites,SiteKind.Floor,Tile(2,0));
        int shared = 0;
        var sharedAt = Tile(1,0)+Vector3.right*WoodlandGrid.Half;
        foreach (var site in sites.All)
            if (site.Data.Edge && (site.Data.Point-sharedAt).sqrMagnitude < .04f) shared = site.Data.Id;
        if (shared == 0) shared = Construct(sites,SiteKind.Wall,sharedAt);
        int outer = Construct(sites,SiteKind.Wall,Tile(2,0)+Vector3.right*WoodlandGrid.Half);
        foreach (var side in new[] { Vector3.forward,Vector3.back })
            Construct(sites,SiteKind.Wall,Tile(2,0)+side*WoodlandGrid.Half);
        int deck = 0;
        foreach (var site in sites.All)
            if (site.Data.Kind == SiteKind.Deck && site.Data.Cell == Vector2Int.zero) deck = site.Data.Id;
        Assert.AreEqual(SiteKind.Deck,sites.Get(deck).Data.Kind);
        Assert.IsFalse(sites.Get(deck).Data.Demolishable);
        Assert.AreEqual(SiteResult.Gone,sites.Interact(1,sites.Get(deck).Data.Point,deck,SiteAction.Mark,bag));
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,Tile(-2,0),SiteKind.Floor,Tile(-2,0),0));
        Assert.AreEqual(SiteResult.Gone,sites.Interact(1,Tile(-2,0),sites.LastPlaced,SiteAction.Mark,bag));

        int Dropped(Item kind)
        {
            int count = 0;
            foreach (var stack in drops)
                if (stack.Kind == kind) count += stack.Count;
            return count;
        }
        void Tear(int id, int wood, int other = 0, Item material = Item.None)
        {
            var point = sites.Get(id).Data.Point;
            int woodBefore = Total(bag,Item.Wood), otherBefore = Total(bag,material);
            Assert.AreEqual(SiteResult.NeedMark,sites.Interact(1,point,id,SiteAction.Demolish,bag));
            Assert.AreEqual(SiteResult.Marked,sites.Interact(1,point,id,SiteAction.Mark,bag));
            Assert.AreEqual(SiteResult.Demolished,sites.Interact(1,point,id,SiteAction.Demolish,bag));
            Assert.IsNull(sites.Get(id));
            Assert.AreEqual(woodBefore+wood,Total(bag,Item.Wood));
            if (material != Item.None) Assert.AreEqual(otherBefore+other,Total(bag,material));
        }

        var spot = new Vector3(1f,0,1f);
        int stair = Construct(sites,SiteKind.TurnStair,Vector3.zero);
        Tear(stair,2);
        int box = Construct(sites,SiteKind.WoodBarrel,spot);
        var holder = new WoodlandInventory();
        holder.Receive(new ItemStack(Item.Stone,4));
        Assert.AreEqual(BagResult.Ok,holder.Exchange(sites.Get(box).Chest,BagAction.Transfer,0,default));
        Assert.AreEqual(SiteResult.NotOwner,sites.Interact(2,spot,box,SiteAction.Mark,bag));
        Tear(box,1);
        Assert.AreEqual(4,Dropped(Item.Stone));
        int bed = Construct(sites,SiteKind.Bed,spot);
        Assert.AreEqual(bed,sites.ActiveBed(1));
        Tear(bed,1,3,Item.Fibre);
        Assert.AreEqual(0,sites.ActiveBed(1));
        Tear(Construct(sites,SiteKind.BonfireA,spot),1);
        Tear(Construct(sites,SiteKind.WoodFenceA,new Vector3(0,0,-6f)),1);
        Tear(Construct(sites,SiteKind.Barricade05,Vector3.right*8),1);

        int fallen = Dropped(Item.Wood);
        Tear(wing,2);
        Assert.IsNull(sites.Get(outer));
        Assert.NotNull(sites.Get(shared));
        Assert.AreEqual(fallen+3,Dropped(Item.Wood));
        var pads = new System.Collections.Generic.List<int>();
        foreach (var site in sites.All)
            if (site.Data.Kind == SiteKind.Floor && site.Data.Complete) pads.Add(site.Data.Id);
        foreach (int pad in pads)
            if (sites.Get(pad) != null) Tear(pad,2);
        Assert.IsNull(sites.Get(shared));
        fallen = Dropped(Item.Wood);
        int fibre = Total(bag,Item.Fibre);
        Tear(flag,3,1,Item.Fibre);
        Assert.AreEqual(fibre+1,Total(bag,Item.Fibre));
        Assert.IsNull(sites.Get(-1));
        Assert.GreaterOrEqual(Dropped(Item.Wood),fallen);
    }

    [Test]
    public void DemolishAimReachesFloorsPolesAndFurnitureWithoutSwallowingWalls()
    {
        var floor = new SiteData { Kind = SiteKind.Floor, Point = Vector3.zero, Wood = 5 };
        Assert.IsTrue(WoodlandSites.DemolishHit(floor,new Ray(new Vector3(0,4,0),Vector3.down),out _));
        var wall = new SiteData { Kind = SiteKind.Wall, Point = Vector3.forward*WoodlandGrid.Half, Wood = 3 };
        var atWall = new Ray(new Vector3(0,1.4f,4),Vector3.back);
        Assert.IsTrue(WoodlandSites.DemolishHit(wall,atWall,out _));
        Assert.IsFalse(WoodlandSites.DemolishHit(floor,atWall,out _));
        var box = new SiteData { Kind = SiteKind.BarrelA, Point = new Vector3(1,0,1), Wood = 3 };
        var atBox = new Ray(new Vector3(1,.5f,3),Vector3.back);
        Assert.IsTrue(WoodlandSites.DemolishHit(box,atBox,out _));
        Assert.IsFalse(WoodlandSites.DemolishHit(floor,atBox,out _));
        var flag = new SiteData { Kind = SiteKind.Flag, Point = Vector3.zero, Wood = 7, Other = 3 };
        Assert.IsTrue(WoodlandSites.DemolishHit(flag,new Ray(new Vector3(0,2,3),Vector3.back),out _));
        Assert.IsFalse(new SiteData { Kind = SiteKind.Deck, Point = Vector3.up*3 }.Demolishable);
        Assert.IsFalse(WoodlandSites.DemolishHit(new SiteData { Kind = SiteKind.Floor },new Ray(Vector3.up*4,Vector3.down),out _));
    }

    [Test]
    public void WorkbenchOpensForAnyoneInReachAndKeepsHandRecipesSeparate()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        var bag = Materials();
        var bench = Vector3.right*6;
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,bench,SiteKind.WorkbenchA,bench,0));
        Assert.AreEqual(SiteResult.Completed,sites.Interact(1,bench,2,SiteAction.Pay,bag));
        Assert.AreEqual(SiteResult.BenchOpened,sites.Interact(2,bench,2,SiteAction.Use,bag));
        Assert.AreEqual(SiteResult.TooFar,sites.Interact(2,Vector3.zero,2,SiteAction.Use,bag));
        var recipes = WoodlandRecipes.Load();
        Assert.IsNull(recipes.Find((int)Item.Bandage));
        var recipe = recipes.FindBench((int)Item.Bandage);
        Assert.IsNotNull(recipe);
        Assert.AreEqual(4,recipe.Costs[0].Amount);
        var craft = new WoodlandCraft();
        var hands = new WoodlandInventory();
        Assert.AreEqual(BagResult.Missing,craft.Start(hands,recipe,0));
        hands.Receive(new ItemStack(Item.Fibre,4));
        Assert.AreEqual(BagResult.Ok,craft.Start(hands,recipe,0));
        Assert.IsTrue(craft.Complete(hands,4,out var result,out var made));
        Assert.AreEqual(BagResult.Ok,result);
        Assert.AreEqual(Item.Bandage,made.Kind);
        Assert.AreEqual(5,ItemStack.Limit(Item.Bandage));
        hands.Receive(new ItemStack(Item.Fibre,4));
        Assert.AreEqual(BagResult.Ok,craft.Start(hands,recipe,4));
        Assert.IsTrue(craft.Complete(hands,8,out result,out made));
        Assert.AreEqual(BagResult.Ok,result);
        Assert.AreEqual(2,Total(hands,Item.Bandage));
        Assert.AreEqual(2,hands[Slot(hands,Item.Bandage)].Count);
    }

    [Test]
    public void WorkbenchCraftsBowFromWoodAndFibre()
    {
        var recipes = WoodlandRecipes.Load();
        Assert.IsNull(recipes.Find((int)Item.Bow));
        var recipe = recipes.FindBench((int)Item.Bow);
        Assert.IsNotNull(recipe);
        Assert.AreEqual(4,recipe.Seconds);
        Assert.AreEqual(Item.Wood,recipe.Costs[0].Kind);
        Assert.AreEqual(2,recipe.Costs[0].Amount);
        Assert.AreEqual(Item.Fibre,recipe.Costs[1].Kind);
        Assert.AreEqual(2,recipe.Costs[1].Amount);
        Assert.AreEqual(1,ItemStack.Limit(Item.Bow));
        var craft = new WoodlandCraft();
        var hands = new WoodlandInventory();
        Assert.AreEqual(BagResult.Missing,craft.Start(hands,recipe,0));
        hands.Receive(new ItemStack(Item.Wood,2));
        hands.Receive(new ItemStack(Item.Fibre,2));
        Assert.AreEqual(BagResult.Ok,craft.Start(hands,recipe,0));
        Assert.IsTrue(craft.Complete(hands,5,out var result,out var made));
        Assert.AreEqual(BagResult.Ok,result);
        Assert.AreEqual(Item.Bow,made.Kind);
        Assert.AreEqual(1,Total(hands,Item.Bow));
        Assert.AreEqual(0,Total(hands,Item.Wood));
        Assert.AreEqual(0,Total(hands,Item.Fibre));
    }

    [Test]
    public void SpearAndArrowsCraftFromTheirParts()
    {
        var recipes = WoodlandRecipes.Load();
        var spear = recipes.Find((int)Item.Spear);
        Assert.IsNotNull(spear);
        Assert.IsNull(recipes.FindBench((int)Item.Spear));
        Assert.AreEqual(Item.StoneTool,spear.Costs[0].Kind);
        Assert.AreEqual(Item.Handle,spear.Costs[1].Kind);
        var arrows = recipes.FindBench((int)Item.Arrow);
        Assert.IsNotNull(arrows);
        Assert.IsNull(recipes.Find((int)Item.Arrow));
        Assert.AreEqual(3,arrows.Yield);
        var craft = new WoodlandCraft();
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.StoneTool,1));
        bag.Receive(new ItemStack(Item.Handle,1));
        Assert.AreEqual(BagResult.Ok,craft.Start(bag,spear,0));
        Assert.IsTrue(craft.Complete(bag,4,out var result,out var made));
        Assert.AreEqual(BagResult.Ok,result);
        Assert.AreEqual(Item.Spear,made.Kind);
        Assert.AreEqual(0,Total(bag,Item.StoneTool));
        Assert.AreEqual(0,Total(bag,Item.Handle));
        bag.Receive(new ItemStack(Item.Wood,1));
        bag.Receive(new ItemStack(Item.Fibre,1));
        Assert.AreEqual(BagResult.Ok,craft.Start(bag,arrows,4));
        Assert.IsTrue(craft.Complete(bag,7,out result,out made));
        Assert.AreEqual(BagResult.Ok,result);
        Assert.AreEqual(Item.Arrow,made.Kind);
        Assert.AreEqual(3,made.Count);
        Assert.AreEqual(3,Total(bag,Item.Arrow));
        Assert.AreEqual(20,ItemStack.Limit(Item.Arrow));
        Assert.AreEqual(1,ItemStack.Limit(Item.Spear));
    }

    [Test]
    public void BandageHealsOnlyWhileStandingStill()
    {
        var life = new WoodlandSurvival();
        var bag = new WoodlandInventory();
        life.Hurt(.5);
        bag.Receive(new ItemStack(Item.Bandage,2));
        bag.Edit(BagAction.Swap,0,0);
        Assert.AreEqual(BagResult.NeedStill,life.Activate(bag,0,true));
        Assert.AreEqual(2,Total(bag,Item.Bandage));
        Assert.AreEqual(BagResult.Healed,life.Activate(bag,0));
        Assert.AreEqual(.75,life.Health,1e-6);
        Assert.AreEqual(1,Total(bag,Item.Bandage));
        Assert.AreEqual(BagResult.Healed,life.Activate(bag,0));
        Assert.AreEqual(1,life.Health,1e-6);
        Assert.AreEqual(0,Total(bag,Item.Bandage));
        bag.Receive(new ItemStack(Item.Bandage,1));
        bag.Edit(BagAction.Swap,Slot(bag,Item.Bandage),0);
        Assert.AreEqual(BagResult.Healthy,life.Activate(bag,0));
        Assert.AreEqual(1,Total(bag,Item.Bandage));
    }

    [Test]
    public void CampfireBurnsWoodCooksBerriesAndGoesOutWithoutFuel()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        var bag = Materials();
        var fire = Vector3.right*6;
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,fire,SiteKind.BonfireA,fire,0));
        Assert.AreEqual(SiteResult.Completed,sites.Interact(1,fire,2,SiteAction.Pay,bag));
        Assert.IsFalse(WoodlandBuildCatalog.Lit(sites.Get(2).Data));
        Assert.AreEqual(SiteResult.HearthOpened,sites.Interact(2,fire,2,SiteAction.Use,bag));
        Assert.AreEqual(SiteResult.Missing,sites.Interact(2,fire,2,SiteAction.Toggle,bag));
        var hearth = sites.Get(2).Hearth;
        var load = new WoodlandInventory();
        load.Receive(new ItemStack(Item.Wood,2));
        load.Receive(new ItemStack(Item.Berries,2));
        Assert.AreEqual(BagResult.Ok,load.Exchange(hearth,BagAction.Transfer,Slot(load,Item.Wood),default));
        Assert.AreEqual(BagResult.Ok,load.Exchange(hearth,BagAction.Transfer,Slot(load,Item.Berries),default));
        Assert.AreEqual(Item.Wood,hearth[WoodlandHearth.Fuel].Kind);
        Assert.AreEqual(Item.Berries,hearth[WoodlandHearth.Input].Kind);
        Assert.AreEqual(SiteResult.Lit,sites.Interact(1,fire,2,SiteAction.Toggle,bag));
        Assert.IsTrue(WoodlandBuildCatalog.Lit(sites.Get(2).Data));
        Assert.AreEqual(1,hearth[WoodlandHearth.Fuel].Count);
        hearth.Tick(WoodlandHearth.CookSeconds);
        Assert.AreEqual(1,hearth[WoodlandHearth.Output].Count);
        Assert.AreEqual(Item.CookedBerries,hearth[WoodlandHearth.Output].Kind);
        Assert.AreEqual(1,hearth[WoodlandHearth.Input].Count);
        hearth.Tick(WoodlandHearth.WoodSeconds);
        Assert.AreEqual(0,hearth[WoodlandHearth.Fuel].Count);
        Assert.IsTrue(hearth.Lit);
        hearth.Tick(WoodlandHearth.WoodSeconds);
        Assert.IsFalse(hearth.Lit);
        sites.Get(2).Data.Open = 0;
        Assert.IsFalse(WoodlandBuildCatalog.Lit(sites.Get(2).Data));
        var life = new WoodlandSurvival();
        life.Tick(1860,true,false);
        load.Receive(new ItemStack(Item.CookedBerries,1));
        load.Edit(BagAction.Swap,Slot(load,Item.CookedBerries),1);
        bag = load;
        Assert.AreEqual(BagResult.Ate,life.Activate(bag,1));
        Assert.AreEqual(300,life.Food);
    }

    [Test]
    public void DemolishedCampfireDropsItsFuelAndFood()
    {
        int drops = 0;
        var sites = new WoodlandSites((_,stack) => drops += stack.Count);
        Construct(sites,SiteKind.Flag,Vector3.zero);
        var bag = Materials();
        var fire = Vector3.right*6;
        Construct(sites,SiteKind.BonfireA,fire);
        var hearth = sites.Get(2).Hearth;
        var load = new WoodlandInventory();
        load.Receive(new ItemStack(Item.Wood,3));
        load.Receive(new ItemStack(Item.Berries,2));
        load.Exchange(hearth,BagAction.Transfer,Slot(load,Item.Wood),default);
        load.Exchange(hearth,BagAction.Transfer,Slot(load,Item.Berries),default);
        Assert.AreEqual(SiteResult.Marked,sites.Interact(1,fire,2,SiteAction.Mark,bag));
        Assert.AreEqual(SiteResult.Demolished,sites.Interact(1,fire,2,SiteAction.Demolish,bag));
        Assert.AreEqual(5,drops);
        Assert.IsNull(sites.Get(2));
    }

    [Test]
    public void DeerFleeWhenAPlayerApproaches()
    {
        var layout = new WoodlandLayout(2031,2000);
        var herd = new WoodlandHerd(layout);
        float Ground(float x, float z) => 32;
        herd.Reveal(new Vector3(0,32,layout.ClearingZ),Ground);
        Assert.Greater(herd.Deer.Count,0);
        WoodlandDeer deer = null;
        foreach (var candidate in herd.Deer.Values) { deer = candidate; break; }
        var start = deer.Position;
        var threats = new List<(Vector3 point, bool crouch)> { (start+Vector3.back*8,false) };
        for (int i=0; i<20; i++)
            herd.Tick(.1f,threats,Ground,null,null);
        Assert.Greater(deer.FleeLeft,0);
        Assert.Greater((deer.Position-start).sqrMagnitude,4);
        Assert.Greater(Vector3.Distance(deer.Position,threats[0].point),8);
        threats[0] = (deer.Position+Vector3.back*8,false);
        for (int i=0; i<80; i++)
        {
            herd.Tick(.1f,threats,Ground,null,null);
            threats[0] = (deer.Position+Vector3.back*8,false);
        }
        Assert.AreEqual(0,deer.FleeLeft);
        Assert.Greater(deer.RestLeft,0);
    }

    [Test]
    public void AxeHuntKillsDeerAndYieldsMeat()
    {
        var deer = new WoodlandDeer { Id = 1, Position = Vector3.forward*2, Health = 1 };
        var herd = new WoodlandHerd(new WoodlandLayout(2031,2000));
        herd.Deer[1] = deer;
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Axe,1));
        bag.Edit(BagAction.Swap,Slot(bag,Item.Axe),0);
        Assert.AreEqual(BagResult.Busy,herd.Strike(bag,1,Vector3.zero,0,true,0));
        Assert.AreEqual(BagResult.Ok,herd.Strike(bag,1,Vector3.zero,0,false,0));
        Assert.AreEqual(.66f,deer.Health,1e-4);
        Assert.AreEqual(BagResult.Busy,herd.Strike(bag,1,Vector3.zero,0,false,.2));
        Assert.AreEqual(BagResult.Ok,herd.Strike(bag,1,Vector3.zero,0,false,1));
        Assert.AreEqual(BagResult.Ok,herd.Strike(bag,1,Vector3.zero,0,false,2));
        Assert.IsTrue(deer.Dead);
        Assert.AreEqual(BagResult.Missing,herd.Butcher(bag,1,Vector3.zero,3,out _));
        bag.Receive(new ItemStack(Item.StoneTool,1));
        bag.Edit(BagAction.Swap,Slot(bag,Item.StoneTool),0);
        for (int i=1; i<=WoodlandDeer.Meat; i++)
        {
            Assert.AreEqual(BagResult.Ok,herd.Butcher(bag,1,Vector3.zero,3+i,out var meat));
            Assert.AreEqual(Item.Meat,meat.Kind);
            Assert.AreEqual(1,meat.Count);
            Assert.AreEqual(i,Total(bag,Item.Meat));
        }
        Assert.IsNull(herd.Get(1));
    }

    [Test]
    public void BunnySprintsThreeTimesThenFleesSlowly()
    {
        float Ground(float x, float z) => 32;
        var bunny = new WoodlandBunny { Id = 20001, Position = new Vector3(0,32,0) };
        var warren = new WoodlandWarren(new WoodlandLayout(2031,2000));
        warren.Bunnies[bunny.Id] = bunny;
        var threats = new List<(Vector3 point, bool crouch)> { (new Vector3(0,32,-6),false) };

        void Follow() => threats[0] = (bunny.Position+Vector3.back*6,false);

        for (int burst=1; burst<=WoodlandBunny.SprintLimit; burst++)
        {
            float wait = 0;
            while (bunny.SprintLeft <= 0 && wait < 3f)
            {
                warren.Tick(.1f,threats,Ground,null,null);
                wait += .1f;
                Follow();
            }
            Assert.Greater(bunny.SprintLeft,0);
            Assert.AreEqual(WoodlandBunny.SprintLimit-burst,bunny.SprintsLeft);
            var start = bunny.Position;
            float elapsed = 0;
            while (bunny.SprintLeft > 0 && elapsed < 3f)
            {
                warren.Tick(.1f,threats,Ground,null,null);
                elapsed += .1f;
                Follow();
            }
            Assert.Greater(elapsed,.5f);
            Assert.Greater(Vector3.Distance(start,bunny.Position)/elapsed,6.4f);
            for (int i=0; i<10; i++)
            {
                warren.Tick(.1f,threats,Ground,null,null);
                Follow();
            }
        }

        float untilSlow = 0;
        while (bunny.FleeLeft <= 0 && untilSlow < 3f)
        {
            warren.Tick(.1f,threats,Ground,null,null);
            untilSlow += .1f;
            Follow();
        }
        Assert.AreEqual(0,bunny.SprintsLeft);
        Assert.AreEqual(0,bunny.SprintLeft);
        Assert.Greater(bunny.FleeLeft,0);
        var slowStart = bunny.Position;
        float slowTime = 0;
        for (int i=0; i<15; i++)
        {
            warren.Tick(.1f,threats,Ground,null,null);
            slowTime += .1f;
            Follow();
        }
        float slowSpeed = Vector3.Distance(slowStart,bunny.Position)/slowTime;
        Assert.Less(slowSpeed,3.7f);
        Assert.Greater(slowSpeed,1.5f);
        Assert.Greater(WoodlandBunny.SprintSpeed,6.4f);
        Assert.Less(WoodlandBunny.SlowSpeed,3.7f);
    }

    [Test]
    public void AxeHuntKillsBunnyAndYieldsMeat()
    {
        var bunny = new WoodlandBunny { Id = 20001, Position = Vector3.forward*2 };
        var warren = new WoodlandWarren(new WoodlandLayout(2031,2000));
        warren.Bunnies[bunny.Id] = bunny;
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Axe,1));
        bag.Edit(BagAction.Swap,Slot(bag,Item.Axe),0);
        Assert.AreEqual(BagResult.Busy,warren.Strike(bag,bunny.Id,Vector3.zero,0,true,0));
        Assert.AreEqual(BagResult.Ok,warren.Strike(bag,bunny.Id,Vector3.zero,0,false,0));
        Assert.AreEqual(.16f,bunny.Health,1e-4);
        Assert.Greater(bunny.SprintLeft,0);
        Assert.AreEqual(BagResult.Ok,warren.Strike(bag,bunny.Id,Vector3.zero,0,false,1));
        Assert.IsTrue(bunny.Dead);
        bag.Receive(new ItemStack(Item.StoneTool,1));
        bag.Edit(BagAction.Swap,Slot(bag,Item.StoneTool),0);
        for (int i=1; i<=WoodlandBunny.Meat; i++)
        {
            Assert.AreEqual(BagResult.Ok,warren.Butcher(bag,bunny.Id,Vector3.zero,2+i,out var meat));
            Assert.AreEqual(Item.Meat,meat.Kind);
            Assert.AreEqual(i,Total(bag,Item.Meat));
        }
        Assert.IsNull(warren.Get(bunny.Id));
    }

    [Test]
    public void BowShotSpendsAnArrowAndWoundsDeer()
    {
        float Ground(float x, float z) => 0;
        var deer = new WoodlandDeer { Id = 1, Position = Vector3.forward*12, Health = 1 };
        var herd = new WoodlandHerd(new WoodlandLayout(2031,2000));
        herd.Deer[1] = deer;
        var volley = new WoodlandVolley();
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Bow,1));
        bag.Receive(new ItemStack(Item.Arrow,2));
        bag.Edit(BagAction.Swap,Slot(bag,Item.Bow),0);
        Assert.AreEqual(BagResult.Busy,volley.Fire(bag,0,Vector3.zero,0,true,0,out _));
        var muzzle = Vector3.up*WoodlandBow.SpawnHeight+Vector3.forward*WoodlandBow.Muzzle;
        var aim = deer.Position+Vector3.up*.62f-muzzle;
        float pitch = Mathf.Atan2(aim.y,new Vector3(aim.x,0,aim.z).magnitude)*Mathf.Rad2Deg;
        Assert.AreEqual(BagResult.Ok,volley.Fire(bag,0,Vector3.zero,0,pitch,Vector3.zero,false,false,0,out var first));
        Assert.AreEqual(1,Total(bag,Item.Arrow));
        float startY = first.Position.y, startVy = first.Velocity.y;
        for (int i=0; i<24 && deer.Health > .5f; i++)
            volley.Tick(1f/30,Ground,null,herd,null);
        Assert.AreEqual(.5f,deer.Health,1e-4);
        Assert.AreEqual(startVy,first.Velocity.y,1e-4);
        Assert.AreEqual(BagResult.Ok,volley.Fire(bag,0,Vector3.zero,0,pitch,Vector3.zero,false,false,1,out _));
        for (int i=0; i<24 && !deer.Dead; i++)
            volley.Tick(1f/30,Ground,null,herd,null);
        Assert.IsTrue(deer.Dead);
        Assert.AreEqual(0,Total(bag,Item.Arrow));
        Assert.AreEqual(BagResult.Missing,volley.Fire(bag,0,Vector3.zero,0,false,2,out _));
        Assert.Greater(startY,1);
    }

    [Test]
    public void ArrowFliesStraightWithoutDrop()
    {
        float Ground(float x, float z) => 0;
        var volley = new WoodlandVolley();
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Bow,1));
        bag.Receive(new ItemStack(Item.Arrow,1));
        bag.Edit(BagAction.Swap,Slot(bag,Item.Bow),0);
        Assert.AreEqual(BagResult.Ok,volley.Fire(bag,0,Vector3.zero,0,false,0,out var arrow));
        Assert.AreEqual(0,arrow.Velocity.y,1e-4);
        float height = arrow.Position.y;
        for (int i=0; i<12 && volley.Get(arrow.Id) != null; i++)
        {
            volley.Tick(1f/30,Ground,null,null,null);
            var flying = volley.Get(arrow.Id);
            if (flying == null) break;
            Assert.AreEqual(height,flying.Position.y,1e-3);
            Assert.AreEqual(0,flying.Velocity.y,1e-4);
        }
        Assert.Greater(arrow.Position.z,8);
        Assert.AreEqual(0,WoodlandBow.Gravity);
        Assert.AreEqual(0,WoodlandGun.Gravity);
        Assert.AreEqual(0,WoodlandRifle.Gravity);
    }

    [Test]
    public void ShotFliesTowardTheCursorPoint()
    {
        float Ground(float x, float z) => 0;
        var volley = new WoodlandVolley();
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Bow,1));
        bag.Receive(new ItemStack(Item.Arrow,1));
        bag.Edit(BagAction.Swap,Slot(bag,Item.Bow),0);
        var mark = new Vector3(4.5f,1.55f,12f);
        Assert.AreEqual(BagResult.Ok,volley.Fire(bag,0,Vector3.zero,0,0,Vector3.zero,false,false,0,1,mark,true,out var arrow));
        var close = WoodlandSight.ClearMark(Vector3.zero,Vector3.zero,0);
        var closeBag = new WoodlandInventory();
        closeBag.Receive(new ItemStack(Item.Bow,1));
        closeBag.Receive(new ItemStack(Item.Arrow,1));
        closeBag.Edit(BagAction.Swap,Slot(closeBag,Item.Bow),0);
        Assert.Greater(close.y,WoodlandSight.EyeHeight(false)-.01f);
        Assert.AreEqual(BagResult.Ok,new WoodlandVolley().Fire(closeBag,0,Vector3.zero,0,0,Vector3.zero,false,false,0,1,close,true,out var ahead));
        Assert.Greater(ahead.Velocity.z,20);
        Assert.Greater(ahead.Velocity.z,Mathf.Abs(ahead.Velocity.y)+10);
        var toMark = (mark-arrow.Position).normalized;
        Assert.Greater(Vector3.Dot(arrow.Velocity.normalized,toMark),.999f);
        float best = Vector3.Distance(arrow.Position,mark);
        for (int i=0; i<40 && volley.Get(arrow.Id) != null; i++)
        {
            volley.Tick(1f/30,Ground,null,null,null);
            best = Mathf.Min(best,Vector3.Distance(arrow.Position,mark));
        }
        Assert.Less(best,.35f);
        var from = WoodlandGun.Muzzle(Vector3.zero,0,0,0,false);
        var dir = WoodlandGun.Toward(from,mark,0,0);
        var round = volley.Launch(0,from,dir);
        Assert.Greater(Vector3.Dot(round.Velocity.normalized,(mark-from).normalized),.999f);
        var barrel = WoodlandGun.BarrelMuzzle(Vector3.zero,0,0,0,false,false);
        var barrelDir = WoodlandGun.AimDir(0,0);
        Assert.Greater(barrel.z,from.z);
        Assert.Greater(barrel.x,.1f);
        Assert.Greater(Vector3.Dot(barrelDir,Vector3.forward),.999f);
        var cursorDir = WoodlandGun.Toward(barrel,mark,0,0);
        Assert.Less(Vector3.Dot(barrelDir,cursorDir),.999f);
        var alongBarrel = volley.Launch(0,barrel,barrelDir);
        Assert.Greater(Vector3.Dot(alongBarrel.Velocity.normalized,barrelDir),.999f);
        Assert.Greater(alongBarrel.Velocity.z,Mathf.Abs(alongBarrel.Velocity.x)+40);
    }

    [Test]
    public void PitchedLeanShotLeavesFromThePeekingMuzzle()
    {
        var volley = new WoodlandVolley();
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Bow,1));
        bag.Receive(new ItemStack(Item.Arrow,1));
        bag.Edit(BagAction.Swap,Slot(bag,Item.Bow),0);
        var lean = WoodlandSight.LeanShift(0,1);
        Assert.AreEqual(BagResult.Ok,volley.Fire(bag,0,Vector3.zero,0,18,lean,false,false,0,out var arrow));
        Assert.Greater(arrow.Position.x,.4f);
        Assert.Greater(arrow.Velocity.y,8);
        Assert.Greater(arrow.Velocity.z,30);
    }

    [Test]
    public void ShortBowDrawFliesAShorterPath()
    {
        float Ground(float x, float z) => 0;
        float Flight(float draw)
        {
            var volley = new WoodlandVolley();
            var bag = new WoodlandInventory();
            bag.Receive(new ItemStack(Item.Bow,1));
            bag.Receive(new ItemStack(Item.Arrow,1));
            bag.Edit(BagAction.Swap,Slot(bag,Item.Bow),0);
            Assert.AreEqual(BagResult.Ok,volley.Fire(bag,0,Vector3.zero,0,WoodlandBow.Loft,Vector3.zero,false,false,0,draw,out var arrow));
            for (int i=0; i<80 && volley.Get(arrow.Id) != null; i++)
                volley.Tick(1f/30,Ground,null,null,null);
            Assert.IsNull(volley.Get(arrow.Id));
            return arrow.Position.z;
        }
        Assert.AreEqual(BagResult.Missing,new WoodlandVolley().Fire(new WoodlandInventory(),0,Vector3.zero,0,false,0,out _));
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Bow,1));
        bag.Receive(new ItemStack(Item.Arrow,1));
        bag.Edit(BagAction.Swap,Slot(bag,Item.Bow),0);
        Assert.AreEqual(BagResult.Missing,new WoodlandVolley().Fire(bag,0,Vector3.zero,0,WoodlandBow.Loft,Vector3.zero,false,false,0,.1f,out _));
        Assert.Less(WoodlandBow.LaunchSpeed(.35f),WoodlandBow.LaunchSpeed(1));
        float brief = Flight(.32f);
        float full = Flight(1);
        Assert.Greater(brief,3);
        Assert.Greater(full,brief+6);
    }

    [Test]
    public void PistolRoundTravelsThenWoundsDeer()
    {
        float Ground(float x, float z) => 0;
        var deer = new WoodlandDeer { Id = 1, Position = Vector3.forward*12, Health = 1 };
        var herd = new WoodlandHerd(new WoodlandLayout(2031,2000));
        herd.Deer[1] = deer;
        var volley = new WoodlandVolley();
        var from = WoodlandGun.Muzzle(Vector3.zero,0,0,0,false);
        var aim = deer.Position+Vector3.up*.62f-from;
        var round = volley.Launch(0,from,aim);
        Assert.IsTrue(round.Bullet);
        Assert.Greater(round.Velocity.magnitude,WoodlandBow.Speed+40);
        volley.Tick(1f/30,Ground,null,herd,null);
        Assert.AreEqual(1,deer.Health,1e-4);
        Assert.IsNotNull(volley.Get(round.Id));
        for (int i=0; i<12 && deer.Health > .5f; i++)
            volley.Tick(1f/30,Ground,null,herd,null);
        Assert.AreEqual(1-WoodlandGun.Damage,deer.Health,1e-4);
        Assert.IsNull(volley.Get(round.Id));
        Assert.IsTrue(round.Flesh);
    }

    [Test]
    public void SwingCastHitsAColliderInFrontAndMissesBehind()
    {
        var front = new GameObject("front");
        var back = new GameObject("back");
        try
        {
            var near = front.AddComponent<CapsuleCollider>();
            near.height = 1.2f;
            near.radius = .28f;
            near.center = new Vector3(0,.6f,0);
            front.transform.position = Vector3.forward*1.6f;
            var rear = back.AddComponent<CapsuleCollider>();
            rear.height = 1.2f;
            rear.radius = .28f;
            rear.center = new Vector3(0,.6f,0);
            back.transform.position = Vector3.back*1.6f;
            Physics.SyncTransforms();
            Assert.IsTrue(WoodlandSwing.Cast(Vector3.zero,0,2.6f,out var hit));
            Assert.AreEqual(near,hit);
            Assert.IsFalse(WoodlandSwing.Cast(Vector3.zero,90,1.1f,out _));
        }
        finally
        {
            Object.DestroyImmediate(front);
            Object.DestroyImmediate(back);
        }
    }

    [Test]
    public void SwingCastReachesALowRootVolume()
    {
        var root = new GameObject("root");
        try
        {
            var hitbox = root.AddComponent<CapsuleCollider>();
            hitbox.isTrigger = true;
            hitbox.height = .4f;
            hitbox.radius = .3f;
            hitbox.center = new Vector3(0,.2f,0);
            root.transform.position = Vector3.forward*1.5f;
            Physics.SyncTransforms();
            Assert.IsTrue(WoodlandSwing.Cast(Vector3.zero,0,2.6f,out var hit));
            Assert.AreEqual(hitbox,hit);
        }
        finally { Object.DestroyImmediate(root); }
    }

    [Test]
    public void SpearHitsDeerBeyondAxeReach()
    {
        var deer = new WoodlandDeer { Id = 1, Position = Vector3.forward*3.1f, Health = 1 };
        var herd = new WoodlandHerd(new WoodlandLayout(2031,2000));
        herd.Deer[1] = deer;
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Axe,1));
        bag.Edit(BagAction.Swap,Slot(bag,Item.Axe),0);
        Assert.AreEqual(BagResult.TooFar,herd.Strike(bag,1,Vector3.zero,0,false,0));
        bag.Receive(new ItemStack(Item.Spear,1));
        bag.Edit(BagAction.Swap,Slot(bag,Item.Spear),0);
        Assert.AreEqual(BagResult.Ok,herd.Strike(bag,1,Vector3.zero,0,false,0));
        Assert.AreEqual(.72f,deer.Health,1e-4);
        Assert.AreEqual(3.4f,WoodlandMelee.Hold(Item.Spear));
    }

    [Test]
    public void ArrowHitsAnotherPlayerAndSkipsTheOwner()
    {
        float Ground(float x, float z) => 0;
        var volley = new WoodlandVolley();
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Bow,1));
        bag.Receive(new ItemStack(Item.Arrow,1));
        bag.Edit(BagAction.Swap,Slot(bag,Item.Bow),0);
        Assert.AreEqual(BagResult.Ok,volley.Fire(bag,0,Vector3.zero,0,false,0,out var arrow));
        var victim = new WoodlandSurvival();
        bool Wound(int owner, Vector3 from, Vector3 to, float damage)
        {
            if (owner == 1) return false;
            if (!WoodlandVolley.Hits(from,to,Vector3.forward*8,WoodlandBow.PlayerRadius,WoodlandBow.PlayerHeight))
                return false;
            victim.Hurt(damage);
            return true;
        }
        for (int i=0; i<20 && victim.Health > .5f; i++)
            volley.Tick(1f/30,Ground,null,null,null,Wound);
        Assert.AreEqual(.5f,victim.Health,1e-4);
        Assert.IsNull(volley.Get(arrow.Id));
        Assert.IsTrue(WoodlandVolley.Hits(Vector3.up*1.2f,Vector3.up*1.2f+Vector3.forward,Vector3.forward*.4f,
            WoodlandBow.PlayerRadius,WoodlandBow.PlayerHeight));
    }

    [Test]
    public void WorkbenchCraftsPistolAndRounds()
    {
        var recipes = WoodlandRecipes.Load();
        Assert.IsNull(recipes.Find((int)Item.Pistol));
        var pistol = recipes.FindBench((int)Item.Pistol);
        var rounds = recipes.FindBench((int)Item.Bullet);
        Assert.IsNotNull(pistol);
        Assert.IsNotNull(rounds);
        Assert.AreEqual(4,rounds.Yield);
        Assert.AreEqual(1,ItemStack.Limit(Item.Pistol));
        Assert.AreEqual(60,ItemStack.Limit(Item.Bullet));
        var craft = new WoodlandCraft();
        var hands = new WoodlandInventory();
        hands.Receive(new ItemStack(Item.Stone,6));
        hands.Receive(new ItemStack(Item.Wood,2));
        hands.Receive(new ItemStack(Item.Handle,1));
        hands.Receive(new ItemStack(Item.Fibre,2));
        Assert.AreEqual(BagResult.Ok,craft.Start(hands,pistol,0));
        Assert.IsTrue(craft.Complete(hands,7,out var result,out var made));
        Assert.AreEqual(BagResult.Ok,result);
        Assert.AreEqual(Item.Pistol,made.Kind);
        var magRecipe = recipes.FindBench((int)Item.MagPistol);
        Assert.IsNotNull(magRecipe);
        hands.Receive(new ItemStack(Item.Stone,2));
        hands.Receive(new ItemStack(Item.Fibre,1));
        Assert.AreEqual(BagResult.Ok,craft.Start(hands,magRecipe,7.2));
        Assert.IsTrue(craft.Complete(hands,11,out result,out made));
        Assert.AreEqual(Item.MagPistol,made.Kind);
        Assert.AreEqual(0,made.Fill);
        hands.Receive(new ItemStack(Item.Stone,1));
        hands.Receive(new ItemStack(Item.Fibre,1));
        Assert.AreEqual(BagResult.Ok,craft.Start(hands,rounds,11.2));
        Assert.IsTrue(craft.Complete(hands,14,out result,out made));
        Assert.AreEqual(Item.Bullet,made.Kind);
        Assert.AreEqual(4,made.Count);
        hands.Edit(BagAction.Click,Slot(hands,Item.Bullet));
        hands.Edit(BagAction.Click,Slot(hands,Item.MagPistol));
        Assert.AreEqual(4,hands.Rounds(Item.MagPistol));
        Assert.AreEqual(0,Total(hands,Item.Bullet));
        var gun = new WoodlandPistol();
        hands.Edit(BagAction.Swap,Slot(hands,Item.Pistol),0);
        Assert.AreEqual(BagResult.Ok,gun.Reload(hands,15));
        Assert.AreEqual(4,gun.Loaded);
        Assert.AreEqual(0,hands.Holds(Item.MagPistol));
        gun.ReloadUntil = 0;
        Assert.AreEqual(BagResult.Ok,gun.Fire(hands,false,17));
        Assert.AreEqual(3,gun.Loaded);
        Assert.AreEqual(WoodlandGun.Damage,.55f);
    }

    [Test]
    public void EmptyPistolClicksWithoutMissingAmmo()
    {
        var hands = new WoodlandInventory();
        hands.Receive(new ItemStack(Item.Pistol,1));
        hands.Edit(BagAction.Swap,Slot(hands,Item.Pistol),0);
        var gun = new WoodlandPistol();
        Assert.AreEqual(0,gun.Loaded);
        Assert.AreEqual(BagResult.Busy,gun.Fire(hands,false,1));
        Assert.AreEqual(0,gun.Loaded);
        hands.Receive(WoodlandArms.Packed(Item.MagPistol,2));
        Assert.AreEqual(BagResult.Ok,gun.Fire(hands,false,2));
        Assert.AreEqual(2,gun.Loaded);
    }

    [Test]
    public void ReloadReturnsTheEmptyMagazine()
    {
        var hands = new WoodlandInventory();
        hands.Receive(new ItemStack(Item.Pistol,1));
        hands.Receive(WoodlandArms.Packed(Item.MagPistol,2));
        hands.Receive(WoodlandArms.Packed(Item.MagPistol,2));
        hands.Edit(BagAction.Swap,Slot(hands,Item.Pistol),0);
        var gun = new WoodlandPistol();
        Assert.AreEqual(BagResult.Ok,gun.Reload(hands,1));
        Assert.AreEqual(2,gun.Loaded);
        Assert.IsTrue(gun.Seated);
        Assert.AreEqual(1,hands.Holds(Item.MagPistol));
        gun.ReloadUntil = 0;
        Assert.AreEqual(BagResult.Ok,gun.Fire(hands,false,3));
        gun.NextShot = 0;
        Assert.AreEqual(BagResult.Ok,gun.Fire(hands,false,4));
        Assert.AreEqual(0,gun.Loaded);
        Assert.IsTrue(gun.Seated);
        gun.ReloadUntil = 0;
        Assert.AreEqual(BagResult.Ok,gun.Reload(hands,5));
        Assert.AreEqual(2,gun.Loaded);
        Assert.AreEqual(1,hands.Holds(Item.MagPistol));
        Assert.AreEqual(0,hands[Slot(hands,Item.MagPistol)].Fill);

        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.ArmySmg,1));
        bag.Receive(WoodlandArms.Packed(Item.MagArmySmg,1));
        bag.Receive(WoodlandArms.Packed(Item.MagArmySmg,1));
        bag.Edit(BagAction.Swap,Slot(bag,Item.ArmySmg),0);
        var rack = new WoodlandRack();
        Assert.AreEqual(BagResult.Ok,rack.Reload(bag,1));
        Assert.AreEqual(1,rack.Loaded(Item.ArmySmg));
        Assert.IsTrue(rack.Seated(Item.ArmySmg));
        rack.ReloadUntil = 0;
        rack.NextShot = 0;
        Assert.AreEqual(BagResult.Ok,rack.Fire(bag,false,3));
        Assert.AreEqual(0,rack.Loaded(Item.ArmySmg));
        rack.ReloadUntil = 0;
        Assert.AreEqual(BagResult.Ok,rack.Reload(bag,4));
        Assert.AreEqual(1,rack.Loaded(Item.ArmySmg));
        Assert.AreEqual(1,bag.Holds(Item.MagArmySmg));
        Assert.AreEqual(0,bag[Slot(bag,Item.MagArmySmg)].Fill);
    }

    [Test]
    public void WorkbenchCraftsRifleAndRounds()
    {
        var recipes = WoodlandRecipes.Load();
        Assert.IsNull(recipes.Find((int)Item.Rifle));
        var rifle = recipes.FindBench((int)Item.Rifle);
        var rounds = recipes.FindBench((int)Item.RifleRound);
        Assert.IsNotNull(rifle);
        Assert.IsNotNull(rounds);
        Assert.AreEqual(3,rounds.Yield);
        Assert.AreEqual(1,ItemStack.Limit(Item.Rifle));
        Assert.AreEqual(60,ItemStack.Limit(Item.RifleRound));
        var craft = new WoodlandCraft();
        var hands = new WoodlandInventory();
        hands.Receive(new ItemStack(Item.Stone,8));
        hands.Receive(new ItemStack(Item.Wood,4));
        hands.Receive(new ItemStack(Item.Handle,1));
        hands.Receive(new ItemStack(Item.Fibre,3));
        Assert.AreEqual(BagResult.Ok,craft.Start(hands,rifle,0));
        Assert.IsTrue(craft.Complete(hands,9,out var result,out var made));
        Assert.AreEqual(BagResult.Ok,result);
        Assert.AreEqual(Item.Rifle,made.Kind);
        var magRecipe = recipes.FindBench((int)Item.MagRifle);
        Assert.IsNotNull(magRecipe);
        hands.Receive(new ItemStack(Item.Stone,3));
        hands.Receive(new ItemStack(Item.Fibre,1));
        Assert.AreEqual(BagResult.Ok,craft.Start(hands,magRecipe,9.2));
        Assert.IsTrue(craft.Complete(hands,14,out result,out made));
        Assert.AreEqual(Item.MagRifle,made.Kind);
        hands.Receive(new ItemStack(Item.Stone,2));
        hands.Receive(new ItemStack(Item.Fibre,1));
        Assert.AreEqual(BagResult.Ok,craft.Start(hands,rounds,14.2));
        Assert.IsTrue(craft.Complete(hands,18,out result,out made));
        Assert.AreEqual(Item.RifleRound,made.Kind);
        Assert.AreEqual(3,made.Count);
        hands.Edit(BagAction.Click,Slot(hands,Item.RifleRound));
        hands.Edit(BagAction.Click,Slot(hands,Item.MagRifle));
        Assert.AreEqual(3,hands.Rounds(Item.MagRifle));
        var gun = new WoodlandCarbine();
        hands.Edit(BagAction.Swap,Slot(hands,Item.Rifle),0);
        Assert.AreEqual(BagResult.Ok,gun.Reload(hands,19));
        Assert.AreEqual(3,gun.Loaded);
        Assert.AreEqual(0,hands.Holds(Item.MagRifle));
        gun.ReloadUntil = 0;
        Assert.AreEqual(BagResult.Ok,gun.Fire(hands,false,22));
        Assert.AreEqual(2,gun.Loaded);
        Assert.AreEqual(WoodlandRifle.Damage,.92f);
        Assert.Greater(WoodlandRifle.Speed,WoodlandGun.Speed);
        Assert.Greater(WoodlandRifle.FireInterval,WoodlandGun.FireInterval);
    }

    [Test]
    public void EmptyRifleClicksWithoutMissingAmmo()
    {
        var hands = new WoodlandInventory();
        hands.Receive(new ItemStack(Item.Rifle,1));
        hands.Edit(BagAction.Swap,Slot(hands,Item.Rifle),0);
        var gun = new WoodlandCarbine();
        Assert.AreEqual(0,gun.Loaded);
        Assert.AreEqual(BagResult.Busy,gun.Fire(hands,false,1));
        Assert.AreEqual(0,gun.Loaded);
        hands.Receive(WoodlandArms.Packed(Item.MagRifle,2));
        Assert.AreEqual(BagResult.Ok,gun.Fire(hands,false,3));
        Assert.AreEqual(2,gun.Loaded);
    }

    [Test]
    public void RifleRoundTravelsFartherThanPistol()
    {
        float Ground(float x, float z) => 0;
        var volley = new WoodlandVolley();
        var from = WoodlandGun.Muzzle(Vector3.zero,0,0,0,false);
        var pistol = volley.Launch(0,from,Vector3.forward);
        var rifle = volley.Launch(0,from,Vector3.forward,WoodlandRifle.Speed,WoodlandRifle.Damage,WoodlandRifle.Gravity,WoodlandRifle.Life);
        for (int i=0; i<6; i++)
            volley.Tick(1f/30,Ground,null,null,null);
        Assert.Greater(rifle.Position.z,pistol.Position.z+8);
        Assert.AreEqual(WoodlandRifle.Damage,rifle.Damage);
        Assert.IsTrue(pistol.Bullet);
        Assert.IsFalse(pistol.Rifle);
        Assert.IsTrue(rifle.Bullet);
        Assert.IsTrue(rifle.Rifle);
    }

    [Test]
    public void RangeTargetsKnockDownAndReset()
    {
        var targets = new WoodlandTargets();
        var plate = targets.Add(Vector3.forward*10,.28f,1.55f,false);
        Assert.IsTrue(targets.Hit(new Vector3(0,1.4f,9),new Vector3(0,1.4f,11),.55f));
        Assert.IsTrue(plate.Down);
        Assert.AreEqual(1,plate.Hits);
        Assert.IsFalse(targets.Hit(new Vector3(0,1.4f,9),new Vector3(0,1.4f,11),.55f));
        targets.Tick(plate.ResetAt+.01f);
        Assert.IsFalse(plate.Down);
        Assert.IsTrue(targets.Hit(new Vector3(0,1.4f,9),new Vector3(0,1.4f,11),.92f));
        Assert.AreEqual(2,plate.Hits);
    }

    [Test]
    public void RangeAmmoCrateStartsFullAndOpens()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        var crate = sites.PlantAmmoCrate(new Vector3(0,0,-9.4f));
        Assert.AreEqual(SiteKind.WoodCrate,crate.Data.Kind);
        Assert.IsTrue(crate.Data.Complete);
        Assert.AreEqual(0,crate.Owner);
        Assert.NotNull(crate.Chest);
        int used = 0;
        var seen = new System.Collections.Generic.HashSet<Item>();
        for (int i=0; i<WoodlandChest.Size; i++)
        {
            var stack = crate.Chest[i];
            if (stack.Count == 0) continue;
            used++;
            if (System.Array.IndexOf(WoodlandArms.RangeAmmo,stack.Kind) < 0)
                Assert.Fail("Ammo crate holds a non-ammo stack.");
            seen.Add(stack.Kind);
        }
        Assert.AreEqual(WoodlandChest.Size,used);
        foreach (var kind in WoodlandArms.RangeAmmo) Assert.IsTrue(seen.Contains(kind),kind.ToString());
        Assert.AreEqual(SiteResult.ChestOpened,sites.Interact(1,crate.Data.Point,crate.Data.Id,SiteAction.Use,new WoodlandInventory()));
        Assert.AreEqual(SiteResult.NotOwner,sites.Interact(1,crate.Data.Point,crate.Data.Id,SiteAction.Mark,new WoodlandInventory()));
        crate.Chest.Load(new ItemStack[WoodlandChest.Size]);
        Assert.IsTrue(crate.Chest.Empty);
        crate.Chest.FillAmmo();
        Assert.IsFalse(crate.Chest.Empty);
        Assert.AreEqual(Item.Arrow,crate.Chest[0].Kind);
        var rocket = sites.PlantAmmoCrate(new Vector3(-7.7f,0,-11.55f),0,new[] { Item.Rocket });
        for (int i=0; i<WoodlandChest.Size; i++)
        {
            Assert.AreEqual(Item.Rocket,rocket.Chest[i].Kind);
            Assert.Greater(rocket.Chest[i].Count,0);
        }
    }

    [Test]
    public void RangeKitGivesEachFirearmItsOwnFeelAndCaliber()
    {
        Assert.IsTrue(WoodlandArms.Try(Item.CivilianPistol,out var compact));
        Assert.AreEqual(Item.Ammo380,compact.Ammo);
        Assert.AreEqual(FireMode.Semi,compact.Mode);
        Assert.IsTrue(WoodlandArms.Try(Item.TacticalSmg,out var smg));
        Assert.AreEqual(Item.Ammo57,smg.Ammo);
        Assert.IsTrue(smg.Automatic);
        Assert.Greater(smg.Magazine,compact.Magazine);
        Assert.Less(smg.Damage,compact.Damage);
        Assert.IsTrue(WoodlandArms.Try(Item.PumpShotgun,out var pump));
        Assert.AreEqual(Item.Buckshot,pump.Ammo);
        Assert.Greater(pump.Pellets,1);
        Assert.AreEqual(FireMode.Pump,pump.Mode);
        Assert.IsTrue(WoodlandArms.Try(Item.HeavySniper,out var heavy));
        Assert.AreEqual(Item.Ammo50,heavy.Ammo);
        Assert.AreEqual(FireMode.Bolt,heavy.Mode);
        Assert.Greater(heavy.Damage,smg.Damage);
        Assert.Greater(heavy.Interval,smg.Interval);
        Assert.IsTrue(WoodlandArms.Try(Item.Revolver,out var revolver));
        Assert.AreEqual(Item.Ammo357,revolver.Ammo);
        Assert.Greater(revolver.Kick,compact.Kick);
        Assert.AreEqual(46,WoodlandArms.RangeWeapons.Length);
        Assert.AreEqual("5,56 mm",WoodlandArms.CrateTitle(WoodlandArms.CrateKit(Item.Ammo556)));
        Assert.AreEqual("Patrone",WoodlandArms.CrateTitle(WoodlandArms.CrateKit(Item.Bullet)));
        Assert.AreEqual("Pfeil",WoodlandArms.CrateTitle(WoodlandArms.CrateKit(Item.Arrow)));
        var recipes = WoodlandRecipes.Load();
        var ammo = new System.Collections.Generic.HashSet<Item>(WoodlandArms.RangeAmmo);
        foreach (var weapon in WoodlandArms.RangeWeapons)
        {
            Assert.IsTrue(WoodlandArms.Try(weapon,out var spec),weapon.ToString());
            Assert.IsFalse(string.IsNullOrEmpty(spec.Mesh),weapon.ToString());
            if (spec.Firearm) Assert.IsTrue(ammo.Contains(spec.Ammo),weapon.ToString());
            if (spec.UsesMagazine) Assert.AreEqual(spec.Magazine+1,ItemStack.Limit(spec.MagItem),weapon.ToString());
            if (spec.Firearm) Assert.AreEqual(spec.Fx == ShotFx.Rocket ? 3 : 60,ItemStack.Limit(spec.Ammo),weapon.ToString());
            Assert.Greater(WoodlandArms.Held(weapon),0.05f,weapon.ToString());
            if (weapon is Item.ArmyPistol or Item.CivilianPistol or Item.PolicePistol)
                Assert.Less(WoodlandArms.Held(weapon),.25f,weapon.ToString());
            if (weapon is Item.Pistol or Item.Rifle) continue;
            Assert.IsNull(recipes.Find((int)weapon));
            Assert.IsNull(recipes.FindBench((int)weapon));
            if (WoodlandArms.Thrown(weapon) || WoodlandArms.Mine(weapon)) Assert.Greater(ItemStack.Limit(weapon),1);
            else Assert.AreEqual(1,ItemStack.Limit(weapon));
        }
        var rack = new WoodlandRack();
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.ArmySmg,1));
        bag.Receive(WoodlandArms.Packed(Item.MagArmySmg,24));
        bag.Edit(BagAction.Swap,Slot(bag,Item.ArmySmg),0);
        Assert.AreEqual(BagResult.Ok,rack.Reload(bag,1));
        Assert.AreEqual(24,rack.Loaded(Item.ArmySmg));
        rack.ReloadUntil = 0;
        rack.NextShot = 0;
        Assert.AreEqual(BagResult.Ok,rack.Fire(bag,false,2));
        Assert.AreEqual(23,rack.Loaded(Item.ArmySmg));
        Assert.AreEqual(BagResult.Busy,rack.Fire(bag,false,2.01));
    }

    [Test]
    public void RangeWallsHoldTwoOrThreePiecesAndSeparateMagazines()
    {
        var seen = new HashSet<Item>();
        foreach (var board in WoodlandArms.RangeBoards)
        {
            Assert.That(board.Length, Is.InRange(2,3));
            bool mag = WoodlandArms.MagItem(board[0]);
            foreach (var item in board)
            {
                Assert.AreEqual(mag,WoodlandArms.MagItem(item),item.ToString());
                Assert.IsTrue(seen.Add(item),item.ToString());
                if (mag) Assert.AreEqual(WoodlandArms.Capacity(item)+1,
                    WoodlandArms.Packed(item,WoodlandArms.Capacity(item)).Count,item.ToString());
            }
        }
        foreach (var weapon in WoodlandArms.RangeWeapons)
            Assert.IsTrue(seen.Contains(weapon),weapon.ToString());
        foreach (var mag in WoodlandArms.RangeMags)
            Assert.IsTrue(seen.Contains(mag),mag.ToString());
        Assert.AreEqual(WoodlandArms.RangeWeapons.Length+WoodlandArms.RangeMags.Length,seen.Count);
    }

    [Test]
    public void RangeCratesStandInTwoReachableSideRows()
    {
        Assert.AreEqual(16,WoodlandArms.RangeAmmo.Length);
        int innerCount = 0, outerCount = 0;
        for (int i=0; i<WoodlandArms.RangeAmmo.Length; i++)
        {
            var point = WoodlandArms.RangeCratePoint(i);
            Assert.Less(point.x,-15f);
            if (Mathf.Abs(point.x-WoodlandArms.RangeCrateInner) < .01f) innerCount++;
            if (Mathf.Abs(point.x-WoodlandArms.RangeCrateOuter) < .01f) outerCount++;
            for (int j=i+1; j<WoodlandArms.RangeAmmo.Length; j++)
                Assert.Greater((point-WoodlandArms.RangeCratePoint(j)).sqrMagnitude,1.8f*1.8f);
        }
        Assert.AreEqual(8,innerCount);
        Assert.AreEqual(8,outerCount);
        Assert.Greater(WoodlandArms.RangeCrateInner-WoodlandArms.RangeCrateOuter,2.4f);
        Assert.AreEqual(2,WoodlandArms.RangeCrateTurn);
    }

    [Test]
    public void RangeHungerStaysFrozenWhileMoving()
    {
        var life = new WoodlandSurvival();
        double food = life.Food;
        life.Tick(12,true,false,true);
        Assert.AreEqual(food,life.Food);
        Assert.AreEqual(1,life.Health);
    }

    [Test]
    public void FaunaPlantPlacesDeerBoarAndBunnyWithoutCanopy()
    {
        var layout = new WoodlandLayout(2031,1000);
        var herd = new WoodlandHerd(layout);
        var sounder = new WoodlandSounder(layout);
        var warren = new WoodlandWarren(layout);
        herd.Plant(new Vector3(-12,32,18),160);
        sounder.Plant(new Vector3(0,32,20),180);
        warren.Plant(new Vector3(12,32,16),200);
        Assert.AreEqual(1,herd.Deer.Count);
        Assert.AreEqual(1,sounder.Boars.Count);
        Assert.AreEqual(1,warren.Bunnies.Count);
        Assert.IsTrue(herd.StarterPlaced);
        Assert.IsTrue(sounder.StarterPlaced);
        Assert.IsTrue(warren.StarterPlaced);
        Assert.AreEqual(160,herd.Get(1).Yaw);
        Assert.AreEqual(180,sounder.Get(WoodlandBoar.IdBase+1).Yaw);
        Assert.AreEqual(200,warren.Get(WoodlandBunny.IdBase+1).Yaw);
    }

    [Test]
    public void MeadowKeepsSpawnOpenAndPlacesSparseOakCopses()
    {
        var layout = new WoodlandLayout(2031,1000);
        var spawn = WoodlandMeadow.Spawn(0);
        Assert.AreEqual(0f,WoodlandMeadow.CanopyAt(layout,spawn.x,spawn.z));
        var showcase = WoodlandMeadow.Showcase(layout);
        Assert.Greater(WoodlandMeadow.CanopyAt(layout,showcase.x,showcase.y),.55f);

        int samples = 0, open = 0, groves = 0;
        for (int z=-480; z<=480; z+=16)
        for (int x=-480; x<=480; x+=16)
        {
            float cover = WoodlandMeadow.CanopyAt(layout,x,z);
            samples++;
            if (cover < .08f) open++;
            if (cover > .45f) groves++;
        }
        Assert.Greater(open,samples*.68f);
        Assert.Greater(groves,samples*.008f);
        Assert.Less(groves,samples*.22f);

        int trees = 0, oaks = 0, birches = 0;
        var ids = new HashSet<int>();
        int cells = Mathf.CeilToInt(layout.TerrainSize/32f);
        int origin = -cells/2;
        for (int cz=origin; cz<=origin+cells; cz++)
        for (int cx=origin; cx<=origin+cells; cx++)
            WoodlandMeadow.Each(layout,cx,cz,32,(id,x,z,_,_,_,oak) =>
            {
                Assert.IsTrue(ids.Add(id));
                float dx = x-spawn.x, dz = z-spawn.z;
                Assert.Greater(dx*dx+dz*dz,WoodlandMeadow.SpawnKeep*WoodlandMeadow.SpawnKeep);
                trees++;
                if (oak) oaks++; else birches++;
            });
        Assert.Greater(trees,40);
        Assert.Less(trees,720);
        int lone = 0;
        foreach (int id in ids) if (id <= -500000) lone++;
        Assert.Greater(lone,8);
        Assert.Less(lone,220);
        Assert.AreEqual(trees,oaks);
        Assert.AreEqual(0,birches);
        int oasisTrees = 0, nearPond = 0;
        foreach (int id in ids) if (id > -500000 && id <= -200000) oasisTrees++;
        for (int cz=origin; cz<=origin+cells; cz++)
        for (int cx=origin; cx<=origin+cells; cx++)
            WoodlandMeadow.Each(layout,cx,cz,32,(id,x,z,_,_,_,_) =>
            {
                if (id <= -500000 || id > -200000) return;
                bool besidePond = false;
                WoodlandMeadow.EachPond(layout,(cxPond,czPond,radius,_) =>
                {
                    float dx = x-cxPond, dz = z-czPond;
                    if (dx*dx+dz*dz < (radius+16f)*(radius+16f)) besidePond = true;
                });
                if (besidePond) nearPond++;
            });
        Assert.Greater(oasisTrees,16);
        Assert.AreEqual(oasisTrees,nearPond);

        var again = new HashSet<int>();
        for (int cz=origin; cz<=origin+cells; cz++)
        for (int cx=origin; cx<=origin+cells; cx++)
            WoodlandMeadow.Each(layout,cx,cz,32,(id,_,_,_,_,_,_) => again.Add(id));
        Assert.AreEqual(ids.Count,again.Count);
        var other = new WoodlandLayout(77,1000);
        int changed = 0;
        for (int z=-480; z<=480; z+=24)
        for (int x=-480; x<=480; x+=24)
            if (Mathf.Abs(WoodlandMeadow.CanopyAt(layout,x,z)-WoodlandMeadow.CanopyAt(other,x,z)) > .2f)
                changed++;
        Assert.Greater(changed,8);
    }

    [Test]
    public void MeadowPlacesRocksAndPondsAwayFromSpawn()
    {
        var layout = new WoodlandLayout(2031,1000);
        var spawn = WoodlandMeadow.Spawn(0);
        Assert.AreEqual(0f,WoodlandMeadow.PondAt(layout,spawn.x,spawn.z));
        Assert.IsFalse(WoodlandMeadow.NearRock(layout,spawn.x,spawn.z,1.2f));

        int rocks = 0, standing = 0;
        var ids = new HashSet<int>();
        int cells = Mathf.CeilToInt(layout.TerrainSize/32f);
        int origin = -cells/2;
        for (int cz=origin; cz<=origin+cells; cz++)
        for (int cx=origin; cx<=origin+cells; cx++)
            WoodlandMeadow.EachRock(layout,cx,cz,32,(id,x,z,_,_,form) =>
            {
                Assert.IsTrue(ids.Add(id));
                float dx = x-spawn.x, dz = z-spawn.z;
                Assert.Greater(dx*dx+dz*dz,WoodlandMeadow.SpawnKeep*WoodlandMeadow.SpawnKeep);
                Assert.Less(WoodlandMeadow.PondAt(layout,x,z),.08f);
                rocks++;
                if (form is 2 or 3 or 4 or 5) standing++;
            });
        Assert.Greater(rocks,28);
        Assert.Less(rocks,700);
        Assert.Greater(standing,4);

        int ponds = 0;
        var showcasePond = WoodlandMeadow.Showcase(layout);
        WoodlandMeadow.EachPond(layout,(x,z,radius,depth) =>
        {
            float dx = x-spawn.x, dz = z-spawn.z;
            float sx = x-showcasePond.x, sz = z-showcasePond.y;
            if (sx*sx+sz*sz > 1f) Assert.Greater(dx*dx+dz*dz,70f*70f);
            Assert.Greater(radius,6f);
            Assert.Greater(depth,.5f);
            ponds++;
        });
        Assert.Greater(ponds,3);
        Assert.Less(ponds,40);
        Assert.Greater(WoodlandMeadow.PondAt(layout,showcasePond.x,showcasePond.y),.7f);

        int tall = 0, samples = 0;
        for (int z=-480; z<=480; z+=16)
        for (int x=-480; x<=480; x+=16)
        {
            if (WoodlandMeadow.PondAt(layout,x,z) > .10f) continue;
            samples++;
            if (WoodlandMeadow.TallGrassAt(layout,x,z) > .35f) tall++;
        }
        Assert.Greater(tall,samples*.92f);

        var heights = layout.Heights(out uint signature);
        float flat = heights[0,0];
        WoodlandMeadow.Carve(layout,heights,ref signature);
        int hx = Mathf.RoundToInt((showcasePond.x/layout.TerrainSize+.5f)*(WoodlandLayout.Resolution-1));
        int hz = Mathf.RoundToInt((showcasePond.y/layout.TerrainSize+.5f)*(WoodlandLayout.Resolution-1));
        Assert.Less(heights[hz,hx],flat-.002f);
        int sx = Mathf.RoundToInt((spawn.x/layout.TerrainSize+.5f)*(WoodlandLayout.Resolution-1));
        int sz = Mathf.RoundToInt((spawn.z/layout.TerrainSize+.5f)*(WoodlandLayout.Resolution-1));
        Assert.AreEqual(flat,heights[sz,sx]);
    }

    [Test]
    public void PlainsKeepsSpawnOpenAndPlacesBirchCopses()
    {
        var layout = new WoodlandLayout(2031,1000);
        var spawn = WoodlandPlains.Spawn(0);
        Assert.AreEqual(0f,WoodlandPlains.CanopyAt(layout,spawn.x,spawn.z));

        int samples = 0, open = 0, groves = 0;
        for (int z=-480; z<=480; z+=16)
        for (int x=-480; x<=480; x+=16)
        {
            float cover = WoodlandPlains.CanopyAt(layout,x,z);
            samples++;
            if (cover < .08f) open++;
            if (cover > .45f) groves++;
        }
        Assert.Greater(open,samples*.62f);
        Assert.Greater(groves,samples*.01f);
        Assert.Less(groves,samples*.28f);

        int trees = 0;
        var ids = new HashSet<int>();
        int cells = Mathf.CeilToInt(layout.TerrainSize/32f);
        int origin = -cells/2;
        for (int cz=origin; cz<=origin+cells; cz++)
        for (int cx=origin; cx<=origin+cells; cx++)
            WoodlandPlains.Each(layout,cx,cz,32,(id,x,z,_,_,_) =>
            {
                Assert.IsTrue(ids.Add(id));
                float dx = x-spawn.x, dz = z-spawn.z;
                Assert.Greater(dx*dx+dz*dz,WoodlandPlains.SpawnKeep*WoodlandPlains.SpawnKeep);
                trees++;
            });
        Assert.Greater(trees,36);
        Assert.Less(trees,900);
        int lone = 0;
        foreach (int id in ids) if (id <= -500000) lone++;
        Assert.Greater(lone,10);
        Assert.Less(lone,280);

        var again = new HashSet<int>();
        for (int cz=origin; cz<=origin+cells; cz++)
        for (int cx=origin; cx<=origin+cells; cx++)
            WoodlandPlains.Each(layout,cx,cz,32,(id,_,_,_,_,_) => again.Add(id));
        Assert.AreEqual(ids.Count,again.Count);
    }

    [Test]
    public void PlainsPlacesMoreRocksAndDeeperLakesThanMeadow()
    {
        var layout = new WoodlandLayout(2031,1000);
        var spawn = WoodlandPlains.Spawn(0);
        Assert.AreEqual(0f,WoodlandPlains.LakeAt(layout,spawn.x,spawn.z));
        Assert.IsFalse(WoodlandPlains.NearRock(layout,spawn.x,spawn.z,1.2f));

        int rocks = 0, standing = 0;
        var ids = new HashSet<int>();
        int cells = Mathf.CeilToInt(layout.TerrainSize/32f);
        int origin = -cells/2;
        for (int cz=origin; cz<=origin+cells; cz++)
        for (int cx=origin; cx<=origin+cells; cx++)
            WoodlandPlains.EachRock(layout,cx,cz,32,(id,x,z,_,_,form) =>
            {
                Assert.IsTrue(ids.Add(id));
                float dx = x-spawn.x, dz = z-spawn.z;
                Assert.Greater(dx*dx+dz*dz,WoodlandPlains.SpawnKeep*WoodlandPlains.SpawnKeep);
                Assert.Less(WoodlandPlains.LakeAt(layout,x,z),.08f);
                rocks++;
                if (form is 2 or 3 or 4 or 5) standing++;
            });
        Assert.Greater(rocks,70);
        Assert.Less(rocks,2800);
        Assert.Greater(standing,8);

        int lakes = 0;
        var showcase = WoodlandPlains.Showcase(layout);
        WoodlandPlains.EachLake(layout,(x,z,radius,depth) =>
        {
            float dx = x-spawn.x, dz = z-spawn.z;
            float sx = x-showcase.x, sz = z-showcase.y;
            if (sx*sx+sz*sz > 1f) Assert.Greater(dx*dx+dz*dz,110f*110f);
            Assert.Greater(radius,32f);
            Assert.Greater(depth,2.4f);
            lakes++;
        });
        Assert.Greater(lakes,1);
        Assert.Less(lakes,16);
        Assert.Greater(WoodlandPlains.ShowcaseRadius,WoodlandMeadowPondRadius()*4.5f);
        Assert.Greater(WoodlandPlains.LakeDepth,WoodlandMeadow.PondDepth*3f);
        Assert.Greater(WoodlandPlains.LakeAt(layout,showcase.x,showcase.y),.7f);

        WoodlandMeadow.RockBody(6,.50f,out float slabRadius,out float slabHeight,out _);
        WoodlandMeadow.RockBody(7,.50f,out float shelfRadius,out float shelfHeight,out _);
        Assert.Less(slabHeight,slabRadius*2f);
        Assert.Less(shelfHeight,shelfRadius*2f);

        var heights = layout.Heights(out uint signature);
        float flat = heights[0,0];
        WoodlandPlains.Carve(layout,heights,ref signature);
        int hx = Mathf.RoundToInt((showcase.x/layout.TerrainSize+.5f)*(WoodlandLayout.Resolution-1));
        int hz = Mathf.RoundToInt((showcase.y/layout.TerrainSize+.5f)*(WoodlandLayout.Resolution-1));
        Assert.Less(heights[hz,hx],flat-.02f);
        int sx0 = Mathf.RoundToInt((spawn.x/layout.TerrainSize+.5f)*(WoodlandLayout.Resolution-1));
        int sz0 = Mathf.RoundToInt((spawn.z/layout.TerrainSize+.5f)*(WoodlandLayout.Resolution-1));
        Assert.AreEqual(flat,heights[sz0,sx0]);
    }

    static float WoodlandMeadowPondRadius() => 9.4f;

    [Test]
    public void SurvivalMapKeepsForestStartAndPlacesEveryBiome()
    {
        var layout = new WoodlandLayout(2031,2000);
        WoodlandSurvivalMap.Bind(layout,true);
        try
        {
            Assert.AreEqual(WoodlandSurvivalMap.Biome.Forest,WoodlandSurvivalMap.At(layout,0,layout.ClearingZ));
            var hut = WoodlandPoi.HutCentre(layout);
            var camp = WoodlandPoi.CampCentre(layout);
            Assert.AreEqual(WoodlandSurvivalMap.Biome.Forest,WoodlandSurvivalMap.At(layout,hut.x,hut.y));
            Assert.AreEqual(WoodlandSurvivalMap.Biome.Forest,WoodlandSurvivalMap.At(layout,camp.x,camp.y));
            Assert.AreEqual(WoodlandSurvivalMap.Biome.Forest,WoodlandSurvivalMap.At(layout,layout.size*.5f+20f,0));
            Assert.IsFalse(WoodlandSurvivalMap.HidesPickups(layout,0,layout.ClearingZ));
            Assert.IsTrue(WoodlandSurvivalMap.FitsBerries(layout,0,layout.ClearingZ));

            int forest = 0, meadow = 0, plains = 0, ponds = 0, lakes = 0;
            for (int z=-900; z<=900; z+=20)
            for (int x=-900; x<=900; x+=20)
            {
                switch (WoodlandSurvivalMap.At(layout,x,z))
                {
                    case WoodlandSurvivalMap.Biome.Meadow: meadow++; break;
                    case WoodlandSurvivalMap.Biome.Plains: plains++; break;
                    default: forest++; break;
                }
                if (WoodlandMeadow.PondAt(layout,x,z) > .4f) ponds++;
                if (WoodlandPlains.LakeAt(layout,x,z) > .4f) lakes++;
                bool hidden = WoodlandSurvivalMap.HidesPickups(layout,x,z);
                if (WoodlandSurvivalMap.Meadow(layout,x,z)) Assert.IsTrue(hidden);
                else Assert.IsFalse(hidden);
                bool berries = WoodlandSurvivalMap.FitsBerries(layout,x,z);
                if (WoodlandSurvivalMap.Forest(layout,x,z)) Assert.IsTrue(berries);
                else Assert.IsFalse(berries);
            }
            Assert.Greater(forest,80);
            Assert.Greater(meadow,80);
            Assert.Greater(plains,80);
            Assert.Greater(ponds,0);
            Assert.Greater(lakes,0);

            var other = new WoodlandLayout(2031,2000);
            WoodlandSurvivalMap.Bind(other,true);
            Assert.AreEqual(WoodlandSurvivalMap.At(layout,240,180),WoodlandSurvivalMap.At(other,240,180));
            WoodlandSurvivalMap.Bind(new WoodlandLayout(77,2000),true);
            bool changed = false;
            for (int z=-800; z<=800 && !changed; z+=40)
            for (int x=-800; x<=800 && !changed; x+=40)
                if (WoodlandSurvivalMap.At(layout,x,z) != WoodlandSurvivalMap.At(new WoodlandLayout(77,2000),x,z))
                    changed = true;
            Assert.IsTrue(changed);
        }
        finally
        {
            WoodlandSurvivalMap.Bind(layout,false);
        }
    }

    [Test]
    public void SurvivalKeepsMeadowPondsAndPlainsLakesInsideTheirBiomes()
    {
        var layout = new WoodlandLayout(2031,2000);
        WoodlandSurvivalMap.Bind(layout,true);
        try
        {
            int meadowTrees = 0, plainsTrees = 0, strayPonds = 0, strayLakes = 0;
            int cells = Mathf.CeilToInt(layout.TerrainSize/32f);
            int origin = -cells/2;
            for (int cz=origin; cz<=origin+cells; cz++)
            for (int cx=origin; cx<=origin+cells; cx++)
            {
                WoodlandMeadow.Each(layout,cx,cz,32,(_,x,z,_,_,_,_) =>
                {
                    if (WoodlandSurvivalMap.Meadow(layout,x,z)) meadowTrees++;
                });
                WoodlandPlains.Each(layout,cx,cz,32,(_,x,z,_,_,_) =>
                {
                    if (WoodlandSurvivalMap.Plains(layout,x,z)) plainsTrees++;
                });
            }
            WoodlandMeadow.EachPond(layout,(x,z,_,_) =>
            {
                if (!WoodlandSurvivalMap.Meadow(layout,x,z)) strayPonds++;
            });
            WoodlandPlains.EachLake(layout,(x,z,_,_) =>
            {
                if (!WoodlandSurvivalMap.Plains(layout,x,z)) strayLakes++;
            });
            Assert.Greater(meadowTrees,8);
            Assert.Greater(plainsTrees,8);
            Assert.AreEqual(0,strayPonds);
            Assert.AreEqual(0,strayLakes);
            Assert.IsFalse(WoodlandSurvivalMap.FaunaFits(layout,0,layout.ClearingZ,.35f));
            Assert.IsFalse(WoodlandMushrooms.Fits(layout,0,layout.ClearingZ));

            WoodlandSurvivalMap.Weights(layout,0,layout.ClearingZ,out float spawnForest,out float spawnMeadow,out float spawnPlains);
            Assert.Greater(spawnForest,.98f);
            Assert.Less(spawnMeadow,.02f);
            Assert.Less(spawnPlains,.02f);

            bool blended = false;
            for (int z=-900; z<=900 && !blended; z+=10)
            for (int x=-900; x<=900 && !blended; x+=10)
            {
                WoodlandSurvivalMap.Weights(layout,x,z,out float fw,out float mw,out float pw);
                int mixed = (fw > .18f ? 1 : 0)+(mw > .18f ? 1 : 0)+(pw > .18f ? 1 : 0);
                if (mixed >= 2) blended = true;
            }
            Assert.IsTrue(blended);

            bool rimClearing = false, interiorWoods = false;
            for (int z=-900; z<=900; z+=20)
            for (int x=-900; x<=900; x+=20)
            {
                if (!WoodlandSurvivalMap.Forest(layout,x,z)) continue;
                float canopy = WoodlandSurvivalMap.ForestCanopy(layout,x,z);
                WoodlandSurvivalMap.Weights(layout,x,z,out float fw,out _,out _);
                if (fw > .92f && canopy > .7f) interiorWoods = true;
                if (fw < .55f && canopy < .2f) rimClearing = true;
            }
            Assert.IsTrue(interiorWoods);
            Assert.IsTrue(rimClearing);

            int longestStraight = 0;
            for (int x=-860; x<=860; x+=8)
            {
                int run = 0;
                for (int z=-860; z<=860; z+=8)
                {
                    bool edge = WoodlandSurvivalMap.At(layout,x,z) != WoodlandSurvivalMap.At(layout,x+8,z);
                    if (!edge) { run = 0; continue; }
                    run += 8;
                    if (run > longestStraight) longestStraight = run;
                }
            }
            for (int z=-860; z<=860; z+=8)
            {
                int run = 0;
                for (int x=-860; x<=860; x+=8)
                {
                    bool edge = WoodlandSurvivalMap.At(layout,x,z) != WoodlandSurvivalMap.At(layout,x,z+8);
                    if (!edge) { run = 0; continue; }
                    run += 8;
                    if (run > longestStraight) longestStraight = run;
                }
            }
            Assert.Less(longestStraight,168);
        }
        finally
        {
            WoodlandSurvivalMap.Bind(layout,false);
        }
    }

    [Test]
    public void CampfireCooksMeatAndCookedMeatFeedsLonger()
    {
        var hearth = new WoodlandHearth();
        var load = new WoodlandInventory();
        load.Receive(new ItemStack(Item.Wood,1));
        load.Receive(new ItemStack(Item.Meat,2));
        Assert.AreEqual(BagResult.Ok,load.Exchange(hearth,BagAction.Transfer,Slot(load,Item.Wood),default));
        Assert.AreEqual(BagResult.Ok,load.Exchange(hearth,BagAction.Transfer,Slot(load,Item.Meat),default));
        Assert.IsTrue(hearth.Toggle());
        hearth.Tick(WoodlandHearth.CookSeconds);
        Assert.AreEqual(Item.CookedMeat,hearth[WoodlandHearth.Output].Kind);
        Assert.AreEqual(1,hearth[WoodlandHearth.Output].Count);
        Assert.AreEqual(BagResult.Ok,load.Exchange(hearth,BagAction.Transfer,
            WoodlandChest.Start+WoodlandHearth.Output,hearth[WoodlandHearth.Output]));
        var life = new WoodlandSurvival();
        life.Tick(1860,true,false);
        load.Receive(new ItemStack(Item.Meat,1));
        load.Edit(BagAction.Swap,Slot(load,Item.Meat),0);
        Assert.AreEqual(BagResult.Ate,life.Activate(load,0));
        Assert.AreEqual(WoodlandSurvival.MeatSeconds,life.Food,1e-3);
        life.Tick(400,true,false);
        load.Edit(BagAction.Swap,Slot(load,Item.CookedMeat),1);
        Assert.AreEqual(BagResult.Ate,life.Activate(load,1));
        Assert.AreEqual(WoodlandSurvival.CookedMeatSeconds,life.Food,1e-3);
    }

    [Test]
    public void CampfireCooksMushroomsAndCookedMushroomsFeedLonger()
    {
        var hearth = new WoodlandHearth();
        var load = new WoodlandInventory();
        load.Receive(new ItemStack(Item.Wood,1));
        load.Receive(new ItemStack(Item.Mushrooms,2));
        Assert.AreEqual(BagResult.Ok,load.Exchange(hearth,BagAction.Transfer,Slot(load,Item.Wood),default));
        Assert.AreEqual(BagResult.Ok,load.Exchange(hearth,BagAction.Transfer,Slot(load,Item.Mushrooms),default));
        Assert.IsTrue(hearth.Toggle());
        hearth.Tick(WoodlandHearth.CookSeconds);
        Assert.AreEqual(Item.CookedMushrooms,hearth[WoodlandHearth.Output].Kind);
        Assert.AreEqual(1,hearth[WoodlandHearth.Output].Count);
        Assert.AreEqual(BagResult.Ok,load.Exchange(hearth,BagAction.Transfer,
            WoodlandChest.Start+WoodlandHearth.Output,hearth[WoodlandHearth.Output]));
        var life = new WoodlandSurvival();
        life.Tick(1860,true,false);
        load.Receive(new ItemStack(Item.Mushrooms,1));
        load.Edit(BagAction.Swap,Slot(load,Item.Mushrooms),0);
        Assert.AreEqual(BagResult.Ate,life.Activate(load,0));
        Assert.AreEqual(WoodlandSurvival.MushroomSeconds,life.Food,1e-3);
        Assert.AreEqual(.5,life.Health,1e-6);
        life.Tick(240,true,false);
        load.Edit(BagAction.Swap,Slot(load,Item.CookedMushrooms),1);
        Assert.AreEqual(BagResult.Ate,life.Activate(load,1));
        Assert.AreEqual(WoodlandSurvival.CookedMushroomSeconds,life.Food,1e-3);
        Assert.AreEqual(.5,life.Health,1e-6);
    }

    [Test]
    public void WorldSaveSurvivesRestartAndKeepsTheLastGoodBackup()
    {
        string folder = Path.Combine(Application.temporaryCachePath,"woodland-save-test");
        if (Directory.Exists(folder)) Directory.Delete(folder,true);
        Directory.CreateDirectory(folder);
        var layout = new WoodlandLayout(2031,2000);
        var sites = new WoodlandSites((_,_) => {});
        var bag = Materials();
        int flag = Construct(sites,SiteKind.Flag,Vector3.zero);
        var chestSite = sites.Get(flag);
        var save = new WoodlandSave {
            version = WoodlandSave.Version, seed = 2031, size = 2000, clock = 123.5f, freeBuild = 1,
            nextOwner = 2, nextSite = sites.NextId, nextDeck = sites.NextDeck,
            Sites = new[] {
                new SavedSite { Owner = 1, Revision = chestSite.Revision, Data = chestSite.Data }
            },
            Beds = System.Array.Empty<SavedBed>(),
            Players = new[] {
                new SavedPlayer {
                    TokenA = 11, TokenB = 22, Slot = 0, Owner = 1, Selected = WoodlandInventory.Bar,
                    Position = new Vector3(1,0,2), Food = 90, Health = 1, Stamina = 1,
                    Bag = SavedStack.Pack(bag.Dump())
                }
            }
        };
        WoodlandSave.Write(folder,save);
        save.clock = 180f;
        WoodlandSave.Write(folder,save);
        var loaded = WoodlandSave.Read(folder,layout);
        Assert.AreEqual(180f,loaded.clock);
        Assert.AreEqual(1,loaded.freeBuild);
        Assert.AreEqual(1,loaded.Players.Length);
        Assert.AreEqual(11ul,loaded.Players[0].TokenA);
        Assert.AreEqual(SiteKind.Flag,loaded.Sites[0].Data.Kind);
        File.WriteAllText(WoodlandSave.PathFor(folder),"{");
        var recovered = WoodlandSave.Read(folder,layout);
        Assert.AreEqual(123.5f,recovered.clock);
        var restored = new WoodlandSites((_,_) => {});
        restored.RestoreIds(loaded.nextSite,loaded.nextDeck);
        restored.RestoreSite(loaded.Sites[0].Owner,loaded.Sites[0].Data,loaded.Sites[0].Revision,null,null);
        Assert.IsTrue(restored.Get(flag).Data.Complete);
        Assert.AreEqual(1,restored.Get(flag).Owner);
        var copy = new WoodlandInventory();
        copy.Load(SavedStack.Unpack(loaded.Players[0].Bag),loaded.Players[0].Selected);
        Assert.AreEqual(bag.Count(Item.Wood),copy.Count(Item.Wood));
        WoodlandSave.Token("local-0",out var a,out var b);
        WoodlandSave.Token("local-0",out var againA,out var againB);
        Assert.AreEqual(a,againA);
        Assert.AreEqual(b,againB);
        WoodlandSave.Token("local-1",out var otherA,out var otherB);
        Assert.IsFalse(a == otherA && b == otherB);
        Directory.Delete(folder,true);
    }

    [Test]
    public void SavedLootKeepsRemainingStacksAndLifetime()
    {
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Wood,4));
        bag.Receive(new ItemStack(Item.Pistol,1));
        var loot = new WoodlandLoot(bag,10);
        var restored = new WoodlandLoot(loot.Contents,100,loot.Remaining(16));
        Assert.AreEqual(loot.Remaining(16),restored.Remaining(100),1e-3);
        Assert.AreEqual(2,restored.Contents.Length);
        var taker = new WoodlandInventory();
        Assert.AreEqual(BagResult.Looted,restored.Take(taker,100));
        Assert.AreEqual(4,taker.Count(Item.Wood));
        Assert.AreEqual(1,taker.Count(Item.Pistol));
    }

    [Test]
    public void FinishedWoodWallsUpgradeToStoneAndKeepTheirOpenings()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        int wall = Construct(sites,SiteKind.Wall,Vector3.back*2);
        int door = Construct(sites,SiteKind.WallDoor,Vector3.left*2);
        var bag = new WoodlandInventory();
        Assert.AreEqual(SiteResult.Missing,sites.Interact(1,Vector3.back*2,wall,SiteAction.Upgrade,bag));
        Assert.AreEqual(0,sites.Get(wall).Data.Grade);
        bag.Receive(new ItemStack(Item.Stone,WoodlandBuildCatalog.WallUpgradeStone));
        Assert.AreEqual(SiteResult.NotOwner,sites.Interact(2,Vector3.back*2,wall,SiteAction.Upgrade,bag));
        Assert.AreEqual(SiteResult.TooFar,sites.Interact(1,Vector3.back*12,wall,SiteAction.Upgrade,bag));
        Assert.AreEqual(SiteResult.Upgraded,sites.Interact(1,Vector3.back*2,wall,SiteAction.Upgrade,bag));
        Assert.AreEqual(1,sites.Get(wall).Data.Grade);
        Assert.AreEqual(WallState.Solid,sites.Get(wall).Data.Wall);
        Assert.AreEqual(0,bag.Count(Item.Stone));
        Assert.AreEqual(SiteResult.AlreadyUpgraded,sites.Interact(1,Vector3.back*2,wall,SiteAction.Upgrade,bag));
        bag.Receive(new ItemStack(Item.Stone,WoodlandBuildCatalog.WallUpgradeStone));
        Assert.AreEqual(SiteResult.Upgraded,sites.Interact(1,Vector3.left*2,door,SiteAction.Upgrade,bag));
        Assert.AreEqual(1,sites.Get(door).Data.Grade);
        Assert.AreEqual(WallState.Doorway,sites.Get(door).Data.Wall);
        Assert.AreEqual(SiteResult.WallChanged,sites.Interact(1,Vector3.left*2,door,SiteAction.FitDoor,bag));
        Assert.AreEqual(1,sites.Get(door).Data.Grade);
        Assert.AreEqual(WallState.Door,sites.Get(door).Data.Wall);
        Assert.AreEqual(SiteResult.WallChanged,sites.Place(1,Vector3.back*2,SiteKind.WallWindow,Vector3.back*2,0));
        Assert.AreEqual(SiteKind.WallWindow,sites.Get(wall).Data.Kind);
        Assert.AreEqual(1,sites.Get(wall).Data.Grade);
        Assert.AreEqual(WallState.Window,sites.Get(wall).Data.Wall);
        var salvage = new WoodlandInventory();
        Assert.AreEqual(SiteResult.Marked,sites.Interact(1,Vector3.back*2,wall,SiteAction.Mark,salvage));
        Assert.AreEqual(SiteResult.Demolished,sites.Interact(1,Vector3.back*2,wall,SiteAction.Demolish,salvage));
        Assert.AreEqual(1,salvage.Count(Item.Wood));
        Assert.AreEqual(WoodlandBuildCatalog.WallUpgradeStone/2,salvage.Count(Item.Stone));
    }

    [Test]
    public void FinishedWoodFloorsUpgradeToStoneAndKeepTheFlag()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        int flag = Construct(sites,SiteKind.Flag,Vector3.zero);
        int floor = Construct(sites,SiteKind.Floor,Vector3.right*4);
        var bag = new WoodlandInventory();
        Assert.AreEqual(SiteResult.Missing,sites.Interact(1,Vector3.zero,flag,SiteAction.Upgrade,bag));
        Assert.AreEqual(0,sites.Get(flag).Data.Grade);
        bag.Receive(new ItemStack(Item.Stone,WoodlandBuildCatalog.FloorUpgradeStone));
        Assert.AreEqual(SiteResult.NotOwner,sites.Interact(2,Vector3.zero,flag,SiteAction.Upgrade,bag));
        Assert.AreEqual(SiteResult.TooFar,sites.Interact(1,Vector3.right*12,flag,SiteAction.Upgrade,bag));
        Assert.AreEqual(SiteResult.Upgraded,sites.Interact(1,Vector3.zero,flag,SiteAction.Upgrade,bag));
        Assert.AreEqual(1,sites.Get(flag).Data.Grade);
        Assert.AreEqual(SiteKind.Flag,sites.Get(flag).Data.Kind);
        Assert.IsTrue(sites.Get(flag).Data.Stone);
        Assert.AreEqual(0,bag.Count(Item.Stone));
        Assert.AreEqual(SiteResult.AlreadyUpgraded,sites.Interact(1,Vector3.zero,flag,SiteAction.Upgrade,bag));
        bag.Receive(new ItemStack(Item.Stone,WoodlandBuildCatalog.FloorUpgradeStone));
        Assert.AreEqual(SiteResult.Upgraded,sites.Interact(1,Vector3.right*4,floor,SiteAction.Upgrade,bag));
        Assert.AreEqual(1,sites.Get(floor).Data.Grade);
        Assert.AreEqual(SiteKind.Floor,sites.Get(floor).Data.Kind);
        Enclose(sites,Vector3.zero);
        int deck = 0;
        foreach (var site in sites.All)
            if (site.Data.Kind == SiteKind.Deck) deck = site.Data.Id;
        Assert.AreNotEqual(0,deck);
        bag.Receive(new ItemStack(Item.Stone,WoodlandBuildCatalog.FloorUpgradeStone));
        Assert.AreEqual(SiteResult.NeedUpgrade,sites.Interact(1,Vector3.zero,deck,SiteAction.Upgrade,bag));
        Assert.AreEqual(0,sites.Get(deck).Data.Grade);
        var salvage = new WoodlandInventory();
        Assert.AreEqual(SiteResult.Marked,sites.Interact(1,Vector3.right*4,floor,SiteAction.Mark,salvage));
        Assert.AreEqual(SiteResult.Demolished,sites.Interact(1,Vector3.right*4,floor,SiteAction.Demolish,salvage));
        Assert.AreEqual(2,salvage.Count(Item.Wood));
        Assert.AreEqual(WoodlandBuildCatalog.FloorUpgradeStone/2,salvage.Count(Item.Stone));
    }

    [Test]
    public void FinishedFenceUpgradesToPalisadeAndKeepsItsRun()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        int fence = Construct(sites,SiteKind.WoodFenceA,new Vector3(0,0,-2));
        var plan = sites.Get(fence).Data;
        Assert.AreEqual(4f,plan.Footprint.x*2,.001f);
        Assert.AreEqual(WoodlandBuildCatalog.Get(SiteKind.WoodFenceA).Height,WoodlandBuildCatalog.Height(plan),.001f);
        var bag = new WoodlandInventory();
        Assert.AreEqual(SiteResult.Missing,sites.Interact(1,plan.Point,fence,SiteAction.Upgrade,bag));
        Assert.AreEqual(0,sites.Get(fence).Data.Grade);
        bag.Receive(new ItemStack(Item.Wood,WoodlandBuildCatalog.FenceUpgradeWood));
        Assert.AreEqual(SiteResult.NotOwner,sites.Interact(2,plan.Point,fence,SiteAction.Upgrade,bag));
        Assert.AreEqual(SiteResult.TooFar,sites.Interact(1,plan.Point+Vector3.back*12,fence,SiteAction.Upgrade,bag));
        Assert.AreEqual(SiteResult.Upgraded,sites.Interact(1,plan.Point,fence,SiteAction.Upgrade,bag));
        var raised = sites.Get(fence).Data;
        Assert.AreEqual(1,raised.Grade);
        Assert.AreEqual(SiteKind.WoodFenceA,raised.Kind);
        Assert.IsTrue(raised.Palisade);
        Assert.IsFalse(raised.Stone);
        Assert.AreEqual(plan.Point,raised.Point);
        Assert.AreEqual(plan.Footprint,raised.Footprint);
        Assert.AreEqual(WoodlandBuildCatalog.Get(SiteKind.WoodFence).Height,WoodlandBuildCatalog.Height(raised),.001f);
        Assert.AreEqual(0,bag.Count(Item.Wood));
        Assert.AreEqual(SiteResult.AlreadyUpgraded,sites.Interact(1,plan.Point,fence,SiteAction.Upgrade,bag));
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,plan.Point,SiteKind.WoodFence,plan.Point,0));
        var salvage = new WoodlandInventory();
        Assert.AreEqual(SiteResult.Marked,sites.Interact(1,plan.Point,fence,SiteAction.Mark,salvage));
        Assert.AreEqual(SiteResult.Demolished,sites.Interact(1,plan.Point,fence,SiteAction.Demolish,salvage));
        Assert.AreEqual(plan.ListedWood/2+WoodlandBuildCatalog.FenceUpgradeWood/2,salvage.Count(Item.Wood));
    }

    [Test]
    public void WalkwaySnapsBehindAFinishedFenceAndDropsWithIt()
    {
        int dropped = 0;
        var sites = new WoodlandSites((_,stack) => dropped += stack.Count);
        Construct(sites,SiteKind.Flag,Vector3.zero);
        Assert.AreEqual(SiteResult.NeedFence,WoodlandSites.Layout(sites.All,1,SiteKind.Walkway,
            new Vector3(0,0,-1),0,out _));
        int fence = Construct(sites,SiteKind.WoodFenceA,new Vector3(0,0,-2));
        var host = sites.Get(fence).Data;
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.Walkway,
            host.Point+Vector3.forward,0,out var inner));
        Assert.AreEqual(SiteKind.Walkway,inner.Kind);
        Assert.AreEqual(5,inner.ListedWood);
        Assert.AreEqual(WoodlandWalkway.Deck,WoodlandBuildCatalog.Get(SiteKind.Walkway).Height,.001f);
        Assert.AreEqual(1.5f,inner.Footprint.y*2,.001f);
        Assert.Less(Vector3.Distance(inner.Point,host.Point+host.Basis*Vector3.forward*WoodlandWalkway.Offset),.001f);
        Assert.AreEqual(0,inner.Rotation);
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.Walkway,
            host.Point+Vector3.back,0,out var outer));
        Assert.AreEqual(4,outer.Rotation);
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.Walkway,
            host.Point+Vector3.forward,4,out var flipped));
        Assert.AreEqual(outer.Point,flipped.Point);
        Assert.AreEqual(SiteResult.NeedFence,WoodlandSites.Layout(sites.All,2,SiteKind.Walkway,
            host.Point+Vector3.forward,0,out _));

        int walk = Construct(sites,SiteKind.Walkway,inner.Point);
        var built = sites.Get(walk).Data;
        Assert.IsTrue(built.Complete);
        Assert.AreEqual(5,built.WoodCost);
        Assert.IsTrue(WoodlandWalkway.Hosts(host,built));
        Assert.AreEqual(SiteResult.Blocked,sites.Place(1,inner.Point,SiteKind.Walkway,inner.Point,0));
        int other = Construct(sites,SiteKind.Walkway,outer.Point);
        Assert.AreNotEqual(walk,other);
        Assert.AreEqual(Footing.Wood,WoodlandFooting.At(sites.All,built.Point+Vector3.up*WoodlandWalkway.Deck));
        Assert.AreEqual(Footing.Grass,WoodlandFooting.At(sites.All,Vector3.right*8));
        Assert.IsFalse(WoodlandWalkway.TryClimb(sites.All,built.Point,built.Basis*Vector3.forward*.2f,.1f,out _));

        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.Wood,WoodlandBuildCatalog.FenceUpgradeWood));
        Assert.AreEqual(SiteResult.Upgraded,sites.Interact(1,host.Point,fence,SiteAction.Upgrade,bag));
        Assert.IsTrue(WoodlandWalkway.Hosts(sites.Get(fence).Data,sites.Get(walk).Data));

        Assert.AreEqual(SiteResult.NeedFloor,WoodlandSites.Layout(sites.All,1,SiteKind.StraightStair,
            built.Point+Vector3.right*8,0,out _));
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.StraightStair,
            built.Point,0,out var stairPlan));
        Assert.IsTrue(stairPlan.WalkStair);
        Assert.AreEqual(2,stairPlan.Lane);
        Assert.Less(WoodlandWalkway.StairRun/2,WoodlandBuildCatalog.Get(SiteKind.StraightStair).Footprint.x);
        Assert.GreaterOrEqual(stairPlan.Footprint.x,WoodlandWalkway.StairRun/2+WoodlandWalkway.LandingLength);
        Assert.Less(WoodlandWalkway.StairWidth,WoodlandStairs.Width);
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.StraightStair,
            built.Point,4,out var flippedStair));
        Assert.AreEqual(3,flippedStair.Lane);
        var far = sites.Get(other).Data;
        var outerAim = far.Point+far.Basis*Vector3.forward*
            (WoodlandWalkway.StairShift+WoodlandWalkway.StairWidth/2);
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.StraightStair,
            outerAim,far.Rotation,out var outerStair));
        Assert.IsTrue(outerStair.WalkStair);
        int stair = Construct(sites,SiteKind.StraightStair,stairPlan.Point);
        var steps = sites.Get(stair).Data;
        Assert.AreEqual(5,steps.ListedWood);
        Assert.IsTrue(WoodlandWalkway.HostsStair(sites.Get(walk).Data,steps));
        var flight = WoodlandWalkway.StairFlights(steps)[0];
        var mid = steps.Point+steps.Basis*((flight.Start+flight.End)/2);
        Assert.AreEqual(Footing.Wood,WoodlandFooting.At(sites.All,mid));
        var pad = WoodlandWalkway.StairLanding(steps);
        var landing = steps.Point+steps.Basis*pad.center;
        Assert.Greater(Vector3.Dot(landing-built.Point,built.Basis*Vector3.forward),WoodlandWalkway.HalfWidth);
        var lip = steps.Point+steps.Basis*new Vector3(pad.center.x,0,pad.center.z-pad.extents.z);
        Assert.AreEqual(WoodlandWalkway.BoardHalf,Vector3.Dot(lip-built.Point,built.Basis*Vector3.forward),.02f);
        Assert.AreEqual(WoodlandWalkway.LandingLength,pad.size.x,.001f);
        Assert.AreEqual(WoodlandWalkway.LandingDepth,pad.size.z,.001f);
        float dir = WoodlandWalkway.Reverse(steps) ? -1 : 1;
        Assert.AreEqual(dir*WoodlandWalkway.StairRun/2,pad.center.x-dir*pad.extents.x,.001f);
        var rear = steps.Point+steps.Basis*new Vector3(pad.center.x,0,pad.center.z+pad.extents.z);
        Assert.AreEqual(WoodlandWalkway.BoardHalf+pad.size.z,Vector3.Dot(rear-built.Point,built.Basis*Vector3.forward),.02f);
        Assert.AreEqual(WoodlandWalkway.Deck,pad.center.y+pad.extents.y,.001f);
        Assert.LessOrEqual(Mathf.Abs(flight.End.z-pad.center.z),pad.extents.z+.001f);
        var top = steps.Point+steps.Basis*flight.End;
        Assert.AreEqual(Footing.Wood,WoodlandFooting.At(sites.All,top));
        var stand = landing;
        stand.y = steps.Point.y+WoodlandWalkway.Deck;
        Assert.AreEqual(Footing.Wood,WoodlandFooting.At(sites.All,stand));

        var salvage = new WoodlandInventory();
        Assert.AreEqual(SiteResult.Marked,sites.Interact(1,host.Point,fence,SiteAction.Mark,salvage));
        Assert.AreEqual(SiteResult.Demolished,sites.Interact(1,host.Point,fence,SiteAction.Demolish,salvage));
        Assert.IsNull(sites.Get(walk));
        Assert.IsNull(sites.Get(other));
        Assert.IsNull(sites.Get(stair));
        Assert.GreaterOrEqual(dropped,built.ListedWood/2);
        Assert.AreEqual(host.ListedWood/2+WoodlandBuildCatalog.FenceUpgradeWood/2,salvage.Count(Item.Wood));
    }

    [Test]
    public void WalkwayStairLeavesTheHouseDeckClosed()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        Enclose(sites,Vector3.zero);
        SiteData Roof()
        {
            foreach (var site in sites.All)
                if (site.Data.Kind == SiteKind.Deck && site.Data.Cell == Vector2Int.zero && site.Data.Level == 1)
                    return site.Data;
            Assert.Fail();
            return default;
        }
        Assert.AreEqual(SiteKind.None,Roof().Opening);
        int fence = Construct(sites,SiteKind.WoodFenceA,new Vector3(0,0,-6));
        var host = sites.Get(fence).Data;
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.Walkway,
            host.Point+Vector3.back,0,out var walkPlan));
        int walk = Construct(sites,SiteKind.Walkway,walkPlan.Point);
        var built = sites.Get(walk).Data;
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.StraightStair,
            built.Point,0,out var stairPlan));
        Assert.IsTrue(stairPlan.WalkStair);
        Construct(sites,SiteKind.StraightStair,stairPlan.Point);
        Assert.AreEqual(SiteKind.None,Roof().Opening);
        Assert.AreEqual(0,Roof().Lane);
        sites.RestoreSite(1,new SiteData {
            Id = Roof().Id, Kind = SiteKind.Deck, Grid = Roof().Grid, Cell = Roof().Cell,
            Point = Roof().Point, Level = 1, Rotation = Roof().Rotation,
            Opening = SiteKind.StraightStair, Lane = 2
        },1,null,null);
        sites.RepairDeckOpenings();
        Assert.AreEqual(SiteKind.None,Roof().Opening);
        Assert.AreEqual(0,Roof().Lane);
    }

    [Test]
    public void WalkwayStairsSnapBesideFencesOffTheFoundationGrid()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        // Fence centres sit on the claim metre grid, one metre off the 4 m foundation lines.
        int fence = Construct(sites,SiteKind.WoodFenceA,new Vector3(1,0,-10));
        var host = sites.Get(fence).Data;
        Assert.AreEqual(1f,host.Point.x,.001f);
        Assert.AreEqual(-10f,host.Point.z,.001f);
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.Walkway,
            host.Point+Vector3.forward,0,out var walkPlan));
        int walk = Construct(sites,SiteKind.Walkway,walkPlan.Point);
        var built = sites.Get(walk).Data;
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.StraightStair,
            built.Point,0,out var stairPlan));
        Assert.IsTrue(stairPlan.WalkStair);
        Assert.IsTrue(WoodlandWalkway.HostsStair(built,stairPlan));
        int stair = Construct(sites,SiteKind.StraightStair,built.Point);
        Assert.IsTrue(WoodlandWalkway.HostsStair(sites.Get(walk).Data,sites.Get(stair).Data));

        int nextFence = Construct(sites,SiteKind.WoodFenceA,new Vector3(5,0,-10));
        var nextHost = sites.Get(nextFence).Data;
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.Walkway,
            nextHost.Point+Vector3.forward,0,out var nextWalkPlan));
        int nextWalk = Construct(sites,SiteKind.Walkway,nextWalkPlan.Point);
        var beside = sites.Get(nextWalk).Data;
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.StraightStair,
            beside.Point,0,out var nextStair));
        Assert.IsTrue(nextStair.WalkStair);
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,beside.Point,SiteKind.StraightStair,beside.Point,0));

        var run = new WoodlandSites((_,_) => Assert.Fail());
        Construct(run,SiteKind.Flag,Vector3.zero);
        Construct(run,SiteKind.WoodFenceA,new Vector3(1,0,-10));
        Construct(run,SiteKind.WoodFenceA,new Vector3(5,0,-10));
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(run.All,1,SiteKind.Walkway,
            new Vector3(1,0,-9),0,out var firstWalk));
        Construct(run,SiteKind.Walkway,firstWalk.Point);
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(run.All,1,SiteKind.Walkway,
            new Vector3(5,0,-9),0,out var secondWalk));
        Construct(run,SiteKind.Walkway,secondWalk.Point);
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(run.All,1,SiteKind.StraightStair,
            firstWalk.Point,0,out var runStair));
        Assert.IsTrue(runStair.WalkStair);
        Assert.AreEqual(SiteResult.Planned,run.Place(1,firstWalk.Point,SiteKind.StraightStair,firstWalk.Point,0));
        Assert.AreEqual(SiteResult.Planned,run.Place(1,secondWalk.Point,SiteKind.StraightStair,secondWalk.Point,0));
    }

    [Test]
    public void DraggingWalkwaysFollowsAFenceRun()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        Construct(sites,SiteKind.WoodFenceA,new Vector3(0,0,-2));
        Construct(sites,SiteKind.WoodFenceA,new Vector3(4,0,-2));
        Construct(sites,SiteKind.WoodFenceA,new Vector3(8,0,-2));
        var marks = new List<WoodlandSites.FenceMark>();
        WoodlandWalkway.Stroke(sites.All,1,new Vector3(0,0,-1),new Vector3(8,0,-1),0,new Vector3(0,0,-1),
            new List<WoodlandSites.Site>(),marks);
        Assert.AreEqual(3,marks.Count);
        for (int i=0; i<marks.Count; i++)
        {
            Assert.AreEqual(SiteResult.Planned,marks[i].Result);
            Assert.AreEqual(0,marks[i].Plan.Rotation);
            if (i == 0) continue;
            Assert.AreEqual(4f,marks[i].Plan.Point.x-marks[i-1].Plan.Point.x,.001f);
            Assert.AreEqual(marks[0].Plan.Point.z,marks[i].Plan.Point.z,.001f);
        }
    }

    [Test]
    public void FinishedWoodStairsUpgradeToStoneAndKeepTheirPlace()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        Construct(sites,SiteKind.Flag,Vector3.zero);
        EncloseTurn(sites,Vector3.zero);
        int stair = Construct(sites,SiteKind.TurnStair,Vector3.zero);
        var bag = new WoodlandInventory();
        Assert.AreEqual(SiteResult.Missing,sites.Interact(1,Vector3.zero,stair,SiteAction.Upgrade,bag));
        Assert.AreEqual(0,sites.Get(stair).Data.Grade);
        bag.Receive(new ItemStack(Item.Stone,WoodlandBuildCatalog.StairUpgradeStone));
        Assert.AreEqual(SiteResult.NotOwner,sites.Interact(2,Vector3.zero,stair,SiteAction.Upgrade,bag));
        Assert.AreEqual(SiteResult.TooFar,sites.Interact(1,Vector3.right*12,stair,SiteAction.Upgrade,bag));
        Assert.AreEqual(SiteResult.Upgraded,sites.Interact(1,Vector3.zero,stair,SiteAction.Upgrade,bag));
        Assert.AreEqual(1,sites.Get(stair).Data.Grade);
        Assert.AreEqual(SiteKind.TurnStair,sites.Get(stair).Data.Kind);
        Assert.IsTrue(sites.Get(stair).Data.Stone);
        Assert.AreEqual(0,bag.Count(Item.Stone));
        Assert.AreEqual(SiteResult.AlreadyUpgraded,sites.Interact(1,Vector3.zero,stair,SiteAction.Upgrade,bag));
        var salvage = new WoodlandInventory();
        Assert.AreEqual(SiteResult.Marked,sites.Interact(1,Vector3.zero,stair,SiteAction.Mark,salvage));
        Assert.AreEqual(SiteResult.Demolished,sites.Interact(1,Vector3.zero,stair,SiteAction.Demolish,salvage));
        Assert.AreEqual(2,salvage.Count(Item.Wood));
        Assert.AreEqual(WoodlandBuildCatalog.StairUpgradeStone/2,salvage.Count(Item.Stone));
    }

    [Test]
    public void FurnaceSnapsOutdoorsHoldsNineSlotsAndStaysCold()
    {
        Assert.IsTrue(WoodlandBuildCatalog.Known(SiteKind.Furnace));
        Assert.IsTrue(WoodlandBuildCatalog.Furnace(SiteKind.Furnace));
        Assert.IsFalse(WoodlandBuildCatalog.Hearth(SiteKind.Furnace));
        Assert.AreEqual("Hochofen",WoodlandBuildCatalog.Get(SiteKind.Furnace).Title);
        Assert.AreEqual("SM_Furnace",WoodlandBuildCatalog.Get(SiteKind.Furnace).Mesh);
        Assert.AreEqual(new Vector2Int(3,3),WoodlandBuildCatalog.Get(SiteKind.Furnace).Cells);
        Assert.AreEqual(9,WoodlandFurnace.Size);
        Assert.AreEqual(50,ItemStack.Limit(Item.Charcoal));

        var sites = new WoodlandSites((_,_) => Assert.Fail());
        var origin = new Vector3(17,2,-42);
        var basis = Quaternion.Euler(0,45,0);
        Construct(sites,SiteKind.Flag,origin,1);
        var outdoor = origin+basis*new Vector3(6.1f,0,-.1f);
        Assert.AreEqual(SiteResult.NeedOpen,sites.Place(1,origin,SiteKind.Furnace,origin,0));
        Assert.AreEqual(SiteResult.Planned,WoodlandSites.Layout(sites.All,1,SiteKind.Furnace,outdoor,0,out var plan));
        Assert.Less(Vector3.Distance(origin+basis*new Vector3(6.5f,0,-.5f),plan.Point),.001f);
        Assert.AreEqual(1,plan.Rotation);
        int id = Construct(sites,SiteKind.Furnace,outdoor);
        var site = sites.Get(id);
        Assert.AreEqual(0,site.Data.WoodCost);
        Assert.AreEqual(8,site.Data.OtherCost);
        Assert.AreEqual(Item.Stone,site.Data.Material);
        Assert.NotNull(site.Furnace);
        Assert.AreEqual(SiteResult.FurnaceOpened,sites.Interact(2,site.Data.Point,id,SiteAction.Use,new WoodlandInventory()));
        Assert.AreEqual(SiteResult.Gone,sites.Interact(1,site.Data.Point,id,SiteAction.Toggle,new WoodlandInventory()));
        Assert.IsFalse(WoodlandBuildCatalog.Lit(site.Data));

        var load = new WoodlandInventory();
        load.Receive(new ItemStack(Item.Stone,3));
        load.Receive(new ItemStack(Item.Wood,3));
        load.Receive(new ItemStack(Item.Berries,2));
        load.Receive(new ItemStack(Item.Branch,2));
        Assert.AreEqual(BagResult.Gone,load.Exchange(site.Furnace,BagAction.Transfer,Slot(load,Item.Stone),default));
        Assert.AreEqual(BagResult.Gone,load.Exchange(site.Furnace,BagAction.Transfer,Slot(load,Item.Berries),default));
        Assert.AreEqual(BagResult.Ok,load.Exchange(site.Furnace,BagAction.Transfer,Slot(load,Item.Branch),default));
        Assert.AreEqual(BagResult.Ok,load.Exchange(site.Furnace,BagAction.Transfer,Slot(load,Item.Wood),default));
        Assert.AreEqual(Item.Branch,site.Furnace[WoodlandFurnace.Fuel].Kind);
        Assert.AreEqual(2,site.Furnace[WoodlandFurnace.Fuel].Count);
        Assert.AreEqual(Item.Wood,site.Furnace[WoodlandFurnace.Input].Kind);
        Assert.AreEqual(3,site.Furnace[WoodlandFurnace.Input].Count);
        load.Receive(new ItemStack(Item.Berries,1));
        load.Edit(BagAction.Click,Slot(load,Item.Berries));
        Assert.AreEqual(BagResult.Gone,load.Exchange(site.Furnace,BagAction.Click,WoodlandChest.Start+WoodlandFurnace.Fuel,
            site.Furnace[WoodlandFurnace.Fuel]));
        Assert.AreEqual(BagResult.Gone,load.Exchange(site.Furnace,BagAction.Click,WoodlandChest.Start+1,site.Furnace[1]));
        Assert.AreEqual(Item.Branch,site.Furnace[WoodlandFurnace.Fuel].Kind);
        Assert.AreEqual(2,site.Furnace[WoodlandFurnace.Fuel].Count);
        Assert.IsFalse(site.Furnace.Lit);
        Assert.IsFalse(WoodlandBuildCatalog.Lit(site.Data));
    }

    [Test]
    public void FurnaceCharsWoodWithWoodCharcoalOrBranches()
    {
        var furnace = new WoodlandFurnace();
        var load = new WoodlandInventory();
        load.Receive(new ItemStack(Item.Branch,1));
        load.Receive(new ItemStack(Item.Wood,2));
        Assert.AreEqual(BagResult.Ok,load.Exchange(furnace,BagAction.Transfer,Slot(load,Item.Branch),default));
        Assert.AreEqual(BagResult.Ok,load.Exchange(furnace,BagAction.Transfer,Slot(load,Item.Wood),default));
        Assert.IsTrue(furnace.Tick(.01f));
        Assert.IsTrue(furnace.Lit);
        Assert.AreEqual(0,furnace[WoodlandFurnace.Fuel].Count);
        furnace.Tick(WoodlandFurnace.CharSeconds);
        Assert.AreEqual(Item.Charcoal,furnace[WoodlandFurnace.Output].Kind);
        Assert.AreEqual(1,furnace[WoodlandFurnace.Output].Count);
        Assert.AreEqual(1,furnace[WoodlandFurnace.Input].Count);
        furnace.Tick(WoodlandFurnace.CharSeconds);
        Assert.AreEqual(2,furnace[WoodlandFurnace.Output].Count);
        Assert.AreEqual(0,furnace[WoodlandFurnace.Input].Count);
        Assert.IsFalse(furnace.Lit);

        furnace = new WoodlandFurnace();
        load = new WoodlandInventory();
        load.Receive(new ItemStack(Item.Wood,1));
        Assert.AreEqual(BagResult.Ok,load.Exchange(furnace,BagAction.Transfer,Slot(load,Item.Wood),default));
        Assert.AreEqual(Item.Wood,furnace[WoodlandFurnace.Input].Kind);
        load.Receive(new ItemStack(Item.Wood,1));
        load.Edit(BagAction.Click,Slot(load,Item.Wood));
        Assert.AreEqual(BagResult.Ok,load.Exchange(furnace,BagAction.Click,WoodlandChest.Start+WoodlandFurnace.Fuel,
            furnace[WoodlandFurnace.Fuel]));
        Assert.AreEqual(Item.Wood,furnace[WoodlandFurnace.Fuel].Kind);
        furnace.Tick(WoodlandFurnace.CharSeconds);
        Assert.AreEqual(1,furnace[WoodlandFurnace.Output].Count);
        Assert.AreEqual(Item.Charcoal,furnace[WoodlandFurnace.Output].Kind);

        furnace = new WoodlandFurnace();
        load = new WoodlandInventory();
        load.Receive(new ItemStack(Item.Charcoal,1));
        load.Receive(new ItemStack(Item.Wood,1));
        Assert.AreEqual(BagResult.Ok,load.Exchange(furnace,BagAction.Transfer,Slot(load,Item.Charcoal),default));
        Assert.AreEqual(BagResult.Ok,load.Exchange(furnace,BagAction.Transfer,Slot(load,Item.Wood),default));
        furnace.Tick(WoodlandFurnace.CharSeconds);
        Assert.AreEqual(1,furnace[WoodlandFurnace.Output].Count);
        Assert.Greater(furnace.Burn,WoodlandFurnace.WoodSeconds);

        var old = new ItemStack[8];
        old[0] = new ItemStack(Item.Wood,1);
        old[4] = new ItemStack(Item.Branch,2);
        old[5] = new ItemStack(Item.Charcoal,1);
        furnace = new WoodlandFurnace();
        furnace.Restore(old);
        Assert.AreEqual(Item.Wood,furnace[WoodlandFurnace.Input].Kind);
        Assert.AreEqual(Item.Branch,furnace[WoodlandFurnace.Fuel].Kind);
        Assert.AreEqual(2,furnace[WoodlandFurnace.Fuel].Count);
        Assert.AreEqual(Item.Charcoal,furnace[WoodlandFurnace.Output].Kind);
    }

    [Test]
    public void DemolishedFurnaceDropsItsSlots()
    {
        int drops = 0;
        var sites = new WoodlandSites((_,stack) => drops += stack.Count);
        Construct(sites,SiteKind.Flag,Vector3.zero);
        var bag = Materials();
        var spot = Vector3.right*6;
        Construct(sites,SiteKind.Furnace,spot);
        var furnace = sites.Get(2).Furnace;
        var load = new WoodlandInventory();
        load.Receive(new ItemStack(Item.Wood,2));
        load.Receive(new ItemStack(Item.Branch,3));
        load.Exchange(furnace,BagAction.Transfer,Slot(load,Item.Branch),default);
        load.Exchange(furnace,BagAction.Transfer,Slot(load,Item.Wood),default);
        Assert.AreEqual(SiteResult.Marked,sites.Interact(1,spot,2,SiteAction.Mark,bag));
        Assert.AreEqual(SiteResult.Demolished,sites.Interact(1,spot,2,SiteAction.Demolish,bag));
        Assert.AreEqual(5,drops);
        Assert.IsNull(sites.Get(2));
    }

    [Test]
    public void FootstepsFollowWoodStoneStairsAndGrass()
    {
        var sites = new WoodlandSites((_,_) => Assert.Fail());
        int flag = Construct(sites,SiteKind.Flag,Vector3.zero);
        var stand = sites.Get(flag).Data.Point;
        Assert.AreEqual(Footing.Wood,WoodlandFooting.At(sites.All,stand));
        Assert.AreEqual(Footing.Grass,WoodlandFooting.At(sites.All,stand+Vector3.right*3.2f));
        Assert.AreEqual(SiteResult.Planned,sites.Place(1,Vector3.right*4,SiteKind.Floor,Vector3.right*4,0));
        Assert.AreEqual(Footing.Grass,WoodlandFooting.At(sites.All,Vector3.right*4));
        int floor = 0;
        foreach (var site in sites.All) if (site.Data.Kind == SiteKind.Floor) floor = site.Data.Id;
        var bag = Materials();
        bag.Receive(new ItemStack(Item.Wood,5));
        Assert.AreEqual(SiteResult.Completed,sites.Interact(1,Vector3.right*4,floor,SiteAction.Pay,bag));
        Assert.AreEqual(Footing.Wood,WoodlandFooting.At(sites.All,sites.Get(floor).Data.Point));
        EncloseTurn(sites,Vector3.zero);
        int deck = 0;
        foreach (var site in sites.All)
            if (site.Data.Kind == SiteKind.Deck && site.Data.Cell == Vector2Int.zero) deck = site.Data.Id;
        Assert.AreNotEqual(0,deck);
        Assert.AreEqual(Footing.Wood,WoodlandFooting.At(sites.All,sites.Get(deck).Data.Point));
        int stair = Construct(sites,SiteKind.TurnStair,Vector3.zero);
        var tread = sites.Get(stair).Data.Point+sites.Get(stair).Data.Basis*new Vector3(-1.3f,.75f,-.12f);
        Assert.AreEqual(Footing.Wood,WoodlandFooting.At(sites.All,tread));
        bag.Receive(new ItemStack(Item.Stone,WoodlandBuildCatalog.FloorUpgradeStone));
        Assert.AreEqual(SiteResult.Upgraded,sites.Interact(1,stand,flag,SiteAction.Upgrade,bag));
        Assert.AreEqual(Footing.Stone,WoodlandFooting.At(sites.All,stand));
        Assert.AreEqual(Footing.Stone,WoodlandFooting.At(sites.All,sites.Get(deck).Data.Point));
        Assert.AreEqual(Footing.Wood,WoodlandFooting.At(sites.All,tread));
        bag.Receive(new ItemStack(Item.Stone,WoodlandBuildCatalog.StairUpgradeStone));
        Assert.AreEqual(SiteResult.Upgraded,sites.Interact(1,stand,stair,SiteAction.Upgrade,bag));
        Assert.AreEqual(Footing.Stone,WoodlandFooting.At(sites.All,tread));
        Assert.AreEqual("WoodStep",WoodlandFooting.Cue(Footing.Wood,false,false));
        Assert.AreEqual("WoodRun",WoodlandFooting.Cue(Footing.Wood,false,true));
        Assert.AreEqual("StoneCrouch",WoodlandFooting.Cue(Footing.Stone,true,false));
        Assert.AreEqual("Walk",WoodlandFooting.Cue(Footing.Grass,false,false));
    }

    [Test]
    public void WildRegrowthTakesLongerForTimberThanLooseFinds()
    {
        Assert.Greater(WoodlandRegrowth.TimberSeconds,WoodlandRegrowth.LooseSeconds);
        Assert.Greater(WoodlandRegrowth.MushroomSeconds,WoodlandRegrowth.LooseSeconds);
        Assert.AreEqual(WoodlandRegrowth.LooseSeconds,WoodlandRegrowth.Delay(3,Item.None,Item.Berries));
        Assert.AreEqual(WoodlandRegrowth.MushroomSeconds,WoodlandRegrowth.Delay(3,Item.None,Item.Mushrooms));
        Assert.AreEqual(WoodlandRegrowth.TimberSeconds,WoodlandRegrowth.Delay(-12,Item.Axe,Item.Wood));
        Assert.AreEqual(5,WoodlandRegrowth.FullYield(-12,Item.Axe,new ItemStack(Item.Wood,0)).Count);
        Assert.AreEqual(4,WoodlandRegrowth.FullYield(-12,Item.Pick,new ItemStack(Item.Stone,0)).Count);
    }

    [Test]
    public void FinishedFlagClaimsBlockWildRegrowth()
    {
        var sites = new WoodlandSites((_,_) => {});
        int flag = Construct(sites,SiteKind.Flag,Vector3.zero);
        Assert.IsTrue(sites.Get(flag).Data.Complete);
        Assert.IsTrue(sites.Claimed(new Vector3(8,0,8)));
        Assert.IsFalse(sites.Claimed(new Vector3(40,0,0)));
        var open = new WoodlandSites((_,_) => {});
        var bag = Materials();
        Assert.AreEqual(SiteResult.Planned,open.Place(1,Vector3.zero,SiteKind.Flag,Vector3.zero,0));
        int plan = 0;
        foreach (var site in open.All) plan = site.Data.Id;
        Assert.IsFalse(open.Claimed(Vector3.zero));
        Assert.AreEqual(SiteResult.Completed,open.Interact(1,Vector3.zero,plan,SiteAction.Pay,bag));
        Assert.IsTrue(open.Claimed(Vector3.zero));
    }

    [Test]
    public void HarvestedDeerReturnOutsideClaimsAndStayGoneInsideThem()
    {
        var layout = new WoodlandLayout(2031,2000);
        float Ground(float x, float z) => 32;
        var herd = new WoodlandHerd(layout);
        herd.Reveal(new Vector3(0,32,layout.ClearingZ),Ground);
        Assert.Greater(herd.Deer.Count,0);
        WoodlandDeer deer = null;
        foreach (var candidate in herd.Deer.Values) { deer = candidate; break; }
        deer.Health = 0;
        deer.Position = new Vector3(0,32,layout.ClearingZ+52);
        var bag = new WoodlandInventory();
        bag.Receive(new ItemStack(Item.StoneTool,1));
        bag.Edit(BagAction.Swap,Slot(bag,Item.StoneTool),0);
        for (int i=1; i<=WoodlandDeer.Meat; i++)
            Assert.AreEqual(BagResult.Ok,herd.Butcher(bag,deer.Id,deer.Position,i,out _));
        Assert.IsTrue(deer.Harvested);
        Assert.AreEqual(WoodlandRegrowth.FaunaSeconds,deer.RestockLeft);
        herd.Restock(WoodlandRegrowth.FaunaSeconds-1,null);
        Assert.IsTrue(herd.Deer.ContainsKey(deer.Id));
        herd.Restock(2,_ => true);
        Assert.IsTrue(herd.Deer.ContainsKey(deer.Id));
        herd.Restock(0.1f,null);
        Assert.IsFalse(herd.Deer.ContainsKey(deer.Id));
        int before = herd.Deer.Count;
        herd.Reveal(new Vector3(0,32,layout.ClearingZ),Ground);
        Assert.Greater(herd.Deer.Count,before);

        var claimed = new WoodlandHerd(layout);
        claimed.Reveal(new Vector3(0,32,layout.ClearingZ),Ground,null,_ => true);
        Assert.AreEqual(0,claimed.Deer.Count);
    }
}
