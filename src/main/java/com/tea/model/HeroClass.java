package com.tea.model;

/** Stable job IDs for the 23 playable classes. The old class byte is an equipment/quest compatibility key only. */
public final class HeroClass {

    public static final byte NONE = 0;
    public static final byte ARCHMAGE_IL = 1;
    public static final byte HERO = 2;
    public static final byte PALADIN = 3;
    public static final byte SOULMASTER = 4;
    public static final byte HAYATO = 5;
    public static final byte ADELE = 6;
    public static final byte NIGHTLORD = 7;
    public static final byte DUALBLADE = 8;
    public static final byte SHADOWER = 9;
    public static final byte CADENA = 10;
    public static final byte BOWMASTER = 11;
    public static final byte MARKSMAN = 12;
    public static final byte WILDHUNTER = 13;
    public static final byte WINDBREAKER = 14;
    public static final byte DARKKNIGHT = 15;
    public static final byte ARAN = 16;
    public static final byte EUNWOL = 17;
    public static final byte HOYOUNG = 18;
    public static final byte ARCHMAGEFP = 19;
    public static final byte BISHOP = 20;
    public static final byte LUMINOUS = 21;
    public static final byte KANNA = 22;
    public static final byte EVAN = 23;

    private static final String[] NAMES = {"", "Archmage Băng-Sét", "Hero Kiếm Thánh", "Paladin Thánh Kỵ", "Soul Master Nhật Nguyệt", "Hayato Kiếm Khách", "Adele Thánh Kiếm", "Night Lord Ám Tiêu", "Dual Blade Song Đao", "Shadower Ảnh Sát", "Cadena Xích Ảnh", "Bow Master Thần Tiễn", "Marksman Xạ Thủ", "Wild Hunter Báo Kỵ", "Wind Breaker Phong Tiễn", "Dark Knight Hắc Kỵ", "Aran Băng Kích", "Eunwol Hồ Ly Quyền", "Hoyoung Đạo Sĩ", "Archmage Lửa-Độc", "Bishop Thánh Sư", "Luminous Quang Ám", "Kanna Âm Dương Sư", "Evan Long Sư"};
    private static final byte[] BASE = {0, 6, 1, 1, 1, 1, 1, 2, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 6, 6, 6, 6, 6};
    private static final String[] FLAVOR = {"",
        "Con vẫn dùng quạt, nhưng chiêu thức sẽ mang sức mạnh băng và sét.",
        "Con vẫn dùng kiếm, nhưng mỗi đường kiếm sẽ bùng cháy khí thế của bậc anh hùng.",
        "Con vẫn dùng kiếm, nhưng mỗi đòn đánh sẽ mang ánh sáng thần thánh.",
        "Con vẫn dùng kiếm, nhưng lưỡi kiếm sẽ mang sức mạnh của mặt trời và mặt trăng.",
        "Con vẫn dùng kiếm, nhưng sẽ rút kiếm nhanh như chớp theo lối bạt đao.",
        "Con vẫn dùng kiếm, nhưng sẽ điều khiển cả những thanh kiếm ether bay quanh mình.",
        "Con vẫn dùng tiêu, nhưng từng phi tiêu sẽ mang dấu ấn của bóng đêm.",
        "Con vẫn dùng kunai, nhưng sẽ múa song đao nhanh như gió.",
        "Con vẫn dùng kunai, nhưng sẽ ẩn mình trong bóng tối và kết liễu bằng một đòn.",
        "Con vẫn dùng kunai, nhưng sẽ kết hợp xích và đủ loại vũ khí bất ngờ.",
        "Con vẫn dùng cung, nhưng mỗi mũi tên sẽ nhanh như gió bão.",
        "Con vẫn dùng cung, nhưng sẽ bắn tỉa chính xác từ rất xa.",
        "Con vẫn dùng cung, nhưng sẽ chiến đấu cùng một con báo hoang.",
        "Con vẫn dùng cung, nhưng sẽ điều khiển những cơn gió.",
        "Con vẫn dùng đao, nhưng sẽ mượn sức mạnh bóng tối để chiến đấu.",
        "Con vẫn dùng đao, nhưng mỗi đòn sẽ mang sức mạnh của thần thú Maha.",
        "Con vẫn dùng đao, nhưng sẽ gọi hồn hồ ly cùng chiến đấu.",
        "Con vẫn dùng đao, nhưng sẽ hòa hợp thiên, địa, nhân trong từng chiêu.",
        "Con vẫn dùng quạt, nhưng chiêu thức sẽ mang sức mạnh lửa và độc.",
        "Con vẫn dùng quạt, nhưng sẽ dùng ánh sáng thánh để chữa lành và trừng phạt.",
        "Con vẫn dùng quạt, nhưng sẽ cân bằng ánh sáng và bóng tối.",
        "Con vẫn dùng quạt, nhưng sẽ sai khiến thức thần và yêu quái.",
        "Con vẫn dùng quạt, nhưng sẽ chiến đấu cùng rồng Mir."
    };
    private static final String[] WEAPONS = {"", "Kiếm", "Tiêu", "Kunai", "Cung", "Đao", "Quạt"};

    public static final int CHARACTER_SLOTS = 23;
    public static final int ROSTER_MAGIC = 0x48323301;
    public static final int LEGACY_SLOTS = 3;
    private static final int[] WEAPON_IDS = {0, 94, 114, 99, 109, 104, 119};
    // First usable active template in each independent class. Passive and buff entries may come first.
    private static final int[] START_ATTACK = {0, 2100, 2200, 2300, 2402, 2500, 2600, 2700,
            2803, 2900, 3000, 3100, 3200, 3300, 3400, 3500, 3601, 3700, 3801, 3900, 4000, 4100, 4200, 4300};

    public static int jobId(int hero) {
        return valid(hero) ? 6 + hero : 0;
    }

    public static byte resolve(int hero, int jobId, int equipmentKey) {
        // A saved class always wins over a stale or missing equipment key.
        if (valid(hero)) return (byte) hero;
        if (valid(jobId - 6)) return (byte) (jobId - 6);
        if (valid(equipmentKey - 6)) return (byte) (equipmentKey - 6);
        return defaultFor(equipmentKey);
    }

    public static int starterAttack(int hero) {
        return valid(hero) ? START_ATTACK[hero] : -1;
    }

    public static int starterWeapon(int hero) {
        return valid(hero) ? WEAPON_IDS[baseClass(hero)] : -1;
    }

    public static int skillBudget(int level) {
        return Math.max(0, level - 9);
    }

    private HeroClass() {
    }

    public static boolean valid(int id) {
        return id > 0 && id < NAMES.length;
    }

    /** Base NSO class of a hệ phái, or -1 for "none" so it never matches a real class. */
    public static int baseClass(int id) {
        return valid(id) ? BASE[id] : (id == 0 ? -1 : -2);
    }

    public static String name(int id) {
        return valid(id) ? NAMES[id] : "";
    }

    public static String flavor(int id) {
        return valid(id) && id < FLAVOR.length ? FLAVOR[id] : "";
    }

    public static String weaponName(int base) {
        return base > 0 && base < WEAPONS.length ? WEAPONS[base] : "";
    }

    /** Hệ phái given to a character still on a plain ninja class (plain classes are no longer offered). */
    public static byte defaultFor(int base) {
        switch (base) {
            case 1: return HERO;
            case 2: return NIGHTLORD;
            case 3: return DUALBLADE;
            case 4: return BOWMASTER;
            case 5: return DARKKNIGHT;
            case 6: return ARCHMAGE_IL;
            default: return NONE;
        }
    }

    /** School NPC that teaches a base class: Hirosaki (9) Kiếm/Tiêu, Ookaza (10) Kunai/Cung, Haruna (11) Đao/Quạt. */
    public static short schoolNpc(int base) {
        return (short) (base == 1 || base == 2 ? 9 : base == 3 || base == 4 ? 10 : base == 5 || base == 6 ? 11 : -1);
    }
}
