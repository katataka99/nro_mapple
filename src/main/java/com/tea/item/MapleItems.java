package com.tea.item;

import com.tea.convert.Converter;
import com.tea.map.zones.FujukaSanctuary;
import com.tea.model.Char;
import com.tea.store.ItemStore;
import com.tea.store.StoreManager;
import java.util.concurrent.ThreadLocalRandom;

/** Adapts the local Maple catalog to the existing slots, class rules and save format. */
public final class MapleItems {
    private MapleItems() {}

    static int tier(int[] levels, int level) {
        int t = levels.length - 1;
        while (t > 0 && levels[t] > level) --t;
        return t;
    }

    public static int potionDrop(boolean mana, int level) {
        return MapleData.POTION_IDS[mana ? 1 : 0][tier(MapleData.LEVELS, level)];
    }

    static int recovery(int id, boolean mana) {
        int type = mana ? 1 : 0;
        for (int i = 0; i < MapleData.LEVELS.length; i++) {
            if (MapleData.POTION_IDS[type][i] == id) return MapleData.RECOVERY[type][i];
        }
        return 0;
    }

    static int restored(int current, int max, int amount) {
        return current >= max ? current : (int) Math.min(max, (long) current + amount);
    }

    /** Called under the character inventory lock after validating the slot and level. */
    public static void drink(Char c, Item item) {
        if (c.isDead || c.hp <= 0 || !item.has()) return;
        if (c.hieuChien >= 10) {
            c.serverDialog("Điểm hiếu chiến quá cao.");
            return;
        }
        boolean mana = item.template.type == ItemTemplate.TYPE_MP;
        int amount = recovery(item.id, mana);
        if (amount == 0) return;
        int current = mana ? c.mp : c.hp;
        int next = restored(current, mana ? c.maxMP : c.maxHP, amount);
        if (current == next) {
            c.serverMessage(mana ? "MP đã đầy." : "HP đã đầy.");
            return;
        }
        if (mana) c.mp = next;
        else c.hp = next;
        c.removeItem(item.index, 1, true);
        if (mana) {
            c.getService().updateMp();
        } else {
            c.getService().updateHp();
            if (c.zone != null) c.zone.getService().refreshHP(c);
            // Fujuka links the escort to player healing. Preserve that rule for instant potions.
            if (c.zone instanceof FujukaSanctuary && c.getRoom() != null) {
                var ally = c.getRoom().getBot();
                if (ally != null && !ally.isDead && ally.hp > 0 && ally.zone == c.zone) {
                    ally.hp = restored(ally.hp, ally.maxHP, amount);
                    c.zone.getService().refreshHP(ally);
                }
            }
        }
    }

    public static boolean gear(ItemTemplate template) {
        return template != null && template.type >= 0 && template.type <= 9 && template.fashion == -1
                && template.icon >= 28000 && template.icon < 28335;
    }

    /** Equipment only. Each physical slot counts once and no bonus is serialized onto the item. */
    public static int applySets(Char c) {
        int[] counts = new int[MapleData.SETS.length];
        for (int slot = 0; slot < Math.min(c.equipment.length, 10); slot++) {
            Equip e = c.equipment[slot];
            if (e != null && gear(e.template) && e.template.type == slot && !e.isExpired()) {
                counts[tier(MapleData.SET_LEVELS, e.template.level)]++;
            }
        }
        int mpPercent = 0;
        for (int i = 0; i < counts.length; i++) {
            for (int[] bonus : MapleData.BONUS[i]) {
                if (counts[i] < bonus[0]) continue;
                add(c, 6, bonus[1]);
                add(c, 7, bonus[2]);
                add(c, 73, bonus[3]);
                add(c, 10, bonus[4]);
                add(c, 5, bonus[5]);
                add(c, 128, bonus[6]);
                mpPercent += bonus[7];
            }
        }
        return mpPercent;
    }

    private static void add(Char c, int option, int amount) {
        if (amount == 0) return;
        c.options[option] += amount;
        c.haveOptions[option] = true;
    }

    static boolean usable(ItemStore offer, int level, int gender, int job) {
        ItemTemplate t = offer.getTemplate();
        if (!gear(t) || t.level > level || (t.gender != 2 && t.gender != gender)) return false;
        if (t.isTypeWeapon()) return t.isStarterArm() || t.checkSys(job);
        return offer.getSys() == 0 || job == 0 || offer.getSys() == (job + 1) / 2;
    }

    // Shop inventory ends at 85. Higher field tiers have their own native option tables.
    // Exclude 120+ boss sets, cosmetics, quest pieces and event rewards.
    private static final int[][] FIELD_RANGES = {{618,637},{1095,1108},{1129,1134},{1148,1162}};

    static ItemTemplate fieldUpgrade(int slot, int level, int gender, int job) {
        if (level < 90) return null;
        ItemTemplate best = null;
        for (int[] range : FIELD_RANGES) {
            for (int id = range[0]; id <= range[1]; id++) {
                ItemTemplate t = ItemManager.getInstance().getItemTemplate(id);
                if (t.type != slot || !gear(t) || t.level > level || (t.gender != 2 && t.gender != gender)) continue;
                if (t.isTypeWeapon() && !t.checkSys(job)) continue;
                if (best == null || t.level > best.level) best = t;
            }
        }
        return best;
    }

    /** One best eligible offer per slot so the store's elemental variants do not skew the drop. */
    public static Item equipmentDrop(Char owner, int monsterLevel) {
        int level = Math.min(owner.level, monsterLevel);
        if (level < 1) return null;
        var random = ThreadLocalRandom.current();
        ItemStore[] best = new ItemStore[10];
        int[] ties = new int[10];
        for (ItemStore offer : StoreManager.getInstance().getListEquipmentWithLevelRange(1, level)) {
            if (!usable(offer, level, owner.gender, owner.classId)) continue;
            int slot = offer.getTemplate().type;
            int old = best[slot] == null ? 0 : best[slot].getTemplate().level;
            int candidate = offer.getTemplate().level;
            if (candidate < old) continue;
            if (candidate > old) ties[slot] = 0;
            if (random.nextInt(++ties[slot]) == 0) best[slot] = offer;
        }
        ItemStore selected = null;
        int available = 0;
        for (ItemStore offer : best) {
            if (offer != null && random.nextInt(++available) == 0) selected = offer;
        }
        if (selected == null) return null;
        ItemTemplate field = fieldUpgrade(selected.getTemplate().type, level, owner.gender, owner.classId);
        Item item = field == null ? Converter.getInstance().toItem(selected, Converter.RANDOM_OPTION)
                : ItemFactory.getInstance().newItem9X(field.id);
        if (item.options.isEmpty()) item = Converter.getInstance().toItem(selected, Converter.RANDOM_OPTION);
        // A local 10 percent roll uses the same Rare pool and persistence as the workshop.
        if (random.nextInt(10) == 0) item.forge = new MapleForge.State(0, MapleForge.roll(item, 0), null);
        return item;
    }
}
