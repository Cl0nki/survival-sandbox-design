using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static WoodlandBagUI;
using static WoodlandWire;

sealed class WoodlandCraftUI
{
    enum Tab { Tools, Parts, Light, Care, Weapons, Farming }

    sealed class Card
    {
        public VisualElement Slot;
        public WoodlandRecipes.Recipe Recipe;
        public Tab Group;
        public bool Station, Enabled;
    }

    sealed class Need
    {
        public VisualElement Root;
        public Image Icon;
        public Label Count;
    }

    const int QueueSlots = 6, NeedSlots = 4;
    static readonly Color Enough = new(0.956f,0.961f,0.953f);
    static readonly Color Short = new(1f,0.478f,0.439f);
    static readonly Color Kept = new(0.843f,0.765f,0.604f);

    readonly WoodlandRecipes recipes = WoodlandRecipes.Load();
    readonly Texture2D[] pictures;
    readonly List<Card> cards = new();
    readonly Need[] needs = new Need[NeedSlots];
    readonly int[] have = new int[System.Enum.GetValues(typeof(Item)).Length];
    readonly VisualElement panel, progress, fill, queueFill, craftButton;
    readonly VisualElement[] queueSlots = new VisualElement[QueueSlots];
    readonly Image[] queueIcons = new Image[QueueSlots];
    readonly List<Item> queue = new();
    readonly Label minus, plus, amount, craftLabel;
    readonly VisualElement[] tabs = new VisualElement[6];
    readonly Image preview;
    readonly Label working, itemName, blurb, title;
    Card selected;
    bool bench;
    Tab tab = Tab.Tools;
    Item tracked, pending;
    int batch = 1;
    float finish, duration;
    bool open, crafting, handsFree, awaiting, canCraft;

    public WoodlandCraftUI(VisualElement layer, VisualElement inventory, Texture2D[] pictures)
    {
        this.pictures = pictures;
        panel = Add<VisualElement>(inventory,"recipes");
        panel.AddToClassList("craft-bench");
        var head = Add<VisualElement>(panel,"craft-head");
        title = Add<Label>(head,"title");
        title.text = "Herstellung";
        var queue = Add<VisualElement>(head,"craft-queue");
        var slots = Add<VisualElement>(queue,"craft-queue-slots");
        for (int i=0; i<QueueSlots; i++)
        {
            queueSlots[i] = Add<VisualElement>(slots,"craft-queue-slot");
            queueIcons[i] = Add<Image>(queueSlots[i],"craft-queue-icon");
            Show(queueIcons[i],false);
        }
        queueFill = Add<VisualElement>(Add<VisualElement>(queue,"craft-queue-track"),"craft-queue-fill");

        var tabRow = Add<VisualElement>(panel,"craft-tabs");
        for (int i=0; i<tabs.Length; i++)
        {
            var button = Add<Label>(tabRow,"craft-tab");
            button.text = TabName((Tab)i);
            tabs[i] = button;
            Show(button,(Tab)i is not (Tab.Care or Tab.Farming));
        }

        var body = Add<VisualElement>(panel,"craft-body");
        var grid = Add<VisualElement>(body,"craft-grid");
        AddRecipes(grid,recipes.Hand,false);
        AddRecipes(grid,recipes.Bench,true);

        var detail = Add<VisualElement>(body,"craft-detail");
        itemName = Add<Label>(detail,"craft-name");
        blurb = Add<Label>(detail,"craft-blurb");
        var lower = Add<VisualElement>(detail,"craft-lower");
        var column = Add<VisualElement>(lower,"craft-needs-col");
        var block = Add<VisualElement>(column,"craft-needs-block");
        Add<Label>(block,"craft-needs-label").text = "Benötigt";
        var row = Add<VisualElement>(block,"craft-needs");
        for (int i=0; i<needs.Length; i++)
        {
            var root = Add<VisualElement>(row,"craft-need");
            needs[i] = new Need {
                Root = root, Icon = Add<Image>(root,"craft-need-icon"), Count = Add<Label>(root,"craft-need-count")
            };
            Show(root,false);
        }
        var qty = Add<VisualElement>(column,"craft-qty");
        minus = Add<Label>(qty,"craft-step");
        minus.text = "–";
        amount = Add<Label>(qty,"craft-amount");
        plus = Add<Label>(qty,"craft-step");
        plus.text = "+";

        var side = Add<VisualElement>(lower,"craft-side");
        var frame = Add<VisualElement>(side,"craft-preview");
        preview = Add<Image>(frame,"craft-preview-icon");
        craftButton = Add<VisualElement>(side,"craft-go");
        craftLabel = Add<Label>(craftButton,"craft-go-label");

        progress = Add<VisualElement>(layer,"craft-progress");
        working = Add<Label>(progress,"craft-name");
        fill = Add<VisualElement>(Add<VisualElement>(progress,"meter-track"),"meter-fill");
        fill.AddToClassList("food");
        Show(progress,false);
        ShowTab(Tab.Tools);
        Show(panel,false);
    }

    void AddRecipes(VisualElement grid, WoodlandRecipes.Recipe[] list, bool station)
    {
        if (list == null) return;
        foreach (var recipe in list)
        {
            var slot = Add<VisualElement>(grid,"craft-slot");
            Add<Image>(slot,"icon").image = pictures[(int)recipe.Output];
            cards.Add(new Card { Slot = slot, Recipe = recipe, Group = station ? BenchGroup(recipe.Output) : Group(recipe.Output), Station = station });
            Show(slot,!station);
        }
    }

    public void UseBench(bool station)
    {
        if (bench == station) return;
        bench = station;
        title.text = bench ? "Werkbank" : "Herstellung";
        for (int i=0; i<tabs.Length; i++)
            Show(tabs[i],bench ? (Tab)i is Tab.Care or Tab.Weapons or Tab.Farming : (Tab)i is not (Tab.Care or Tab.Farming));
        ShowTab(bench ? Tab.Care : Tab.Tools);
    }

    public void SetOpen(bool open)
    {
        this.open = open;
        Show(panel,open);
        Show(progress,crafting && !open);
        if (open) return;
        foreach (var card in cards) card.Slot.RemoveFromClassList("hovered");
        craftButton.RemoveFromClassList("hovered");
    }

    public void Accept(BagState state)
    {
        var current = recipes.FindAny((int)state.Crafting);
        crafting = current != null;
        Show(progress,crafting && !open);
        if (crafting)
        {
            duration = current.Seconds;
            finish = Time.unscaledTime+state.SecondsLeft;
            working.text = $"{Name(current.Output)} wird hergestellt";
            awaiting = false;
            if (queue.Count == 0) queue.Add(current.Output);
            else if (queue[0] != current.Output) queue.Insert(0,current.Output);
        }
        else if (tracked != Item.None)
        {
            awaiting = false;
            if (queue.Count > 0) queue.RemoveAt(0);
        }
        else if (awaiting && state.Result is BagResult.Missing or BagResult.Full or BagResult.PutAway
            or BagResult.Gone or BagResult.Busy)
        {
            queue.Clear();
            awaiting = false;
            pending = Item.None;
        }
        tracked = crafting ? current.Output : Item.None;
        System.Array.Clear(have,0,have.Length);
        for (int i=0; i<WoodlandInventory.Size; i++)
            if (state.Slots[i].Kind != Item.None) have[(int)state.Slots[i].Kind] += state.Slots[i].Count;
        handsFree = state.Slots[WoodlandInventory.Cursor].Count == 0;
        foreach (var card in cards)
        {
            card.Enabled = handsFree && Room(card.Recipe) > 0;
            card.Slot.EnableInClassList("available",card.Enabled);
        }
        PaintQueue();
        if (selected != null) Paint(selected);
        if (!crafting) Arm();
    }

    public Item Pull()
    {
        var item = pending;
        pending = Item.None;
        return item;
    }

    public void UpdateProgress()
    {
        float span = duration > 0 ? duration : 1;
        float ratio = crafting ? Mathf.Clamp01(1-(finish-Time.unscaledTime)/span) : 0;
        var width = Length.Percent(100*ratio);
        fill.style.width = width;
        queueFill.style.width = width;
    }

    public void Hover(Vector2 pointer)
    {
        foreach (var card in cards)
            card.Slot.EnableInClassList("hovered",card.Group == tab && card.Station == bench && Hit(card.Slot,pointer));
        for (int i=0; i<tabs.Length; i++)
            tabs[i].EnableInClassList("hovered",(Tab)i != tab && Hit(tabs[i],pointer));
        craftButton.EnableInClassList("hovered",canCraft && Hit(craftButton,pointer));
    }

    public bool Press(Vector2 pointer, out Item output)
    {
        output = Item.None;
        for (int i=0; i<tabs.Length; i++)
            if (Hit(tabs[i],pointer)) { WoodlandAudio.Current?.Play("UiClick"); ShowTab((Tab)i); return true; }
        foreach (var card in cards)
            if (card.Group == tab && card.Station == bench && Hit(card.Slot,pointer)) { WoodlandAudio.Current?.Play("UiClick"); Choose(card); return true; }
        if (Hit(minus,pointer)) { WoodlandAudio.Current?.Play("UiClick"); if (batch > 1) batch--; RefreshQty(); return true; }
        if (Hit(plus,pointer))
        {
            WoodlandAudio.Current?.Play("UiClick");
            if (selected != null && batch < Room(selected.Recipe)) batch++;
            RefreshQty();
            return true;
        }
        if (!Hit(craftButton,pointer)) return false;
        WoodlandAudio.Current?.Play(canCraft && selected != null ? "UiClick" : "CraftFail");
        if (canCraft && selected != null) Enqueue(selected.Recipe.Output,batch);
        return true;
    }

    void ShowTab(Tab next)
    {
        tab = next;
        for (int i=0; i<tabs.Length; i++) tabs[i].EnableInClassList("active",(Tab)i == next);
        Card first = null;
        bool keep = false;
        foreach (var card in cards)
        {
            bool shown = card.Group == next && card.Station == bench;
            Show(card.Slot,shown);
            if (!shown) continue;
            if (first == null) first = card;
            if (card == selected) keep = true;
        }
        if (!keep && first != null) Choose(first);
    }

    void Choose(Card card)
    {
        selected = card;
        foreach (var other in cards) other.Slot.EnableInClassList("selected",other == card);
        itemName.text = Name(card.Recipe.Output);
        blurb.text = Blurb(card.Recipe.Output);
        preview.image = pictures[(int)card.Recipe.Output];
        Paint(card);
    }

    void Paint(Card card)
    {
        int used = 0;
        void Put(Item kind, int needed, bool keep)
        {
            var need = needs[used++];
            Show(need.Root,true);
            need.Icon.image = pictures[(int)kind];
            int owned = have[(int)kind];
            bool free = !keep && !WoodlandBuildCatalog.ChargeMaterials;
            bool ok = free || owned >= needed;
            need.Count.text = keep && ok ? "bleibt" : free ? "kostenlos" : $"{owned}/{needed}";
            need.Count.style.color = keep && ok ? Kept : ok ? Enough : Short;
        }
        foreach (var cost in card.Recipe.Costs) Put(cost.Kind,cost.Amount,false);
        if (card.Recipe.RequiredTool != Item.None) Put(card.Recipe.RequiredTool,1,true);
        for (int i=used; i<needs.Length; i++) Show(needs[i].Root,false);
        RefreshQty();
    }

    void RefreshQty()
    {
        int room = selected == null ? 0 : Room(selected.Recipe);
        if (room < 1) batch = 1;
        else batch = Mathf.Clamp(batch,1,room);
        amount.text = batch.ToString();
        craftLabel.text = $"Herstellen ×{batch}";
        minus.EnableInClassList("off",batch <= 1);
        plus.EnableInClassList("off",room <= batch);
        canCraft = handsFree && room >= batch;
        craftButton.EnableInClassList("blocked",!canCraft);
        if (!canCraft) craftButton.RemoveFromClassList("hovered");
    }

    int Room(WoodlandRecipes.Recipe recipe)
    {
        if (recipe.RequiredTool != Item.None && have[(int)recipe.RequiredTool] == 0) return 0;
        int yield = recipe.Yield;
        int stack = ItemStack.Limit(recipe.Output)-have[(int)recipe.Output];
        foreach (var item in queue)
        {
            var queued = recipes.FindAny((int)item);
            if (item == recipe.Output) stack -= queued?.Yield ?? 1;
            if (queued == null || !WoodlandBuildCatalog.ChargeMaterials) continue;
            foreach (var part in queued.Costs)
                if (part.Kind == recipe.Output) stack += part.Amount;
        }
        int room = Mathf.Min(stack/yield,QueueSlots-queue.Count);
        if (WoodlandBuildCatalog.ChargeMaterials)
        foreach (var cost in recipe.Costs)
        {
            int left = have[(int)cost.Kind];
            foreach (var item in queue)
            {
                var queued = recipes.FindAny((int)item);
                if (queued == null) continue;
                if (queued.Output == cost.Kind) left += queued.Yield;
                foreach (var part in queued.Costs)
                    if (part.Kind == cost.Kind) left -= part.Amount;
            }
            room = Mathf.Min(room,Mathf.Max(0,left)/cost.Amount);
        }
        return Mathf.Max(0,room);
    }

    void Enqueue(Item output, int count)
    {
        count = Mathf.Min(count,selected == null ? 0 : Room(selected.Recipe));
        for (int i=0; i<count; i++) queue.Add(output);
        Arm();
        PaintQueue();
        if (selected != null) Paint(selected);
    }

    void Arm()
    {
        if (pending != Item.None || awaiting || crafting || queue.Count == 0) return;
        pending = queue[0];
        awaiting = true;
    }

    void PaintQueue()
    {
        for (int i=0; i<QueueSlots; i++)
        {
            bool show = i < queue.Count;
            Show(queueIcons[i],show);
            if (show) queueIcons[i].image = pictures[(int)queue[i]];
            queueSlots[i].EnableInClassList("active",show && i == 0 && crafting);
        }
    }

    static bool Hit(VisualElement element, Vector2 pointer) =>
        element.resolvedStyle.display != DisplayStyle.None && element.worldBound.Contains(pointer);

    static Tab Group(Item item) => item switch {
        Item.Handle => Tab.Parts, Item.Torch or Item.WallTorch => Tab.Light, Item.Bandage => Tab.Care,
        Item.Bow or Item.Spear or Item.Arrow or Item.Pistol or Item.Bullet or Item.Rifle or Item.RifleRound or Item.MagPistol or Item.MagRifle => Tab.Weapons, _ => Tab.Tools
    };

    static Tab BenchGroup(Item item) => item is Item.Planter or Item.Fertilizer ? Tab.Farming :
        item is Item.Bow or Item.Arrow or Item.Pistol or Item.Bullet or Item.Rifle or Item.RifleRound or Item.MagPistol or Item.MagRifle ? Tab.Weapons : Tab.Care;

    static string TabName(Tab group) => group switch {
        Tab.Tools => "Werkzeuge", Tab.Parts => "Teile", Tab.Light => "Licht", Tab.Weapons => "Waffen", Tab.Farming => "Anbau", _ => "Versorgung"
    };

    static string Blurb(Item item) => item switch {
        Item.Planter => "Beet herstellen, im Baumenü unter Einrichtung auswählen und mit F fertigstellen.",
        Item.Fertilizer => "Optional: einmal je Pflanze einsetzen, damit das Wachstum doppelt so schnell voranschreitet.",
        Item.StoneTool => "Scharfer Stein. Macht aus einem Ast einen Stiel.",
        Item.Handle => "Geglätteter Ast für Axt und Spitzhacke.",
        Item.Pick => "Steinkopf am Stiel. Bricht Stein.",
        Item.Axe => "Steinklinge am Stiel. Fällt Holz.",
        Item.Torch => "Gebundener Ast. Leuchtet, solange er in der Hand ist.",
        Item.WallTorch => "Fackel mit Holzhalter. Im Baumenü unter Feuer & Licht an eine fertige Wand setzen.",
        Item.Bandage => "Aus Pflanzenfasern. Heilt im Stillstand und wird dabei verbraucht.",
        Item.Bow => "Aus Holz und Pflanzenfasern. Länger zielen schießt weiter.",
        Item.Spear => "Steinwerkzeug auf einem Stiel. Beide Teile werden verbraucht.",
        Item.Arrow => "Drei Pfeile aus Holz und Pflanzenfasern.",
        Item.Pistol => "Jagdpistole aus Stein, Holz, Stiel und Fasern. Die Kugel fliegt sichtbar.",
        Item.Bullet => "Vier Patronen aus Stein und Pflanzenfasern.",
        Item.Rifle => "Jagdgewehr aus Stein, Holz, Stiel und Fasern. Fünf Schuss, langsamer Repetierer.",
        Item.RifleRound => "Drei Gewehrpatronen aus Stein und Pflanzenfasern.",
        Item.MagPistol => "Leeres Magazin für die Jagdpistole. Patronen darauf legen füllt es.",
        Item.MagRifle => "Leeres Magazin für das Jagdgewehr. Patronen darauf legen füllt es.",
        _ => ""
    };
}
