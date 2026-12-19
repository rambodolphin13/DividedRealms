using System.Collections.Generic;
using DOL.Database;

namespace DOL.GS
{
    /// <summary>
    /// Item class restrictions. The Death Knight shares every Necromancer item, so an item listing the Necromancer
    /// is usable by both.
    /// </summary>
    public static class ClassItemRules
    {
        public static int ItemClass(int classId) => classId == (int)eCharacterClass.DeathKnight ? (int)eCharacterClass.Necromancer : classId;

        public static eCharacterClass ItemClass(eCharacterClass characterClass) => (eCharacterClass)ItemClass((int)characterClass);

        /// <summary>
        /// Whether the item's class list stops other classes from equipping it. Champion weapons keep their list as
        /// "made for" (the Weaponmaster, loot and bots read it), but live has no class lock on them (DR-571, owner 12-18).
        /// </summary>
        public static bool LocksClasses(DbItemTemplate template) =>
            template != null && !string.IsNullOrEmpty(template.AllowedClasses) && !ChampionWeapons.IsChampionWeapon(template);

        public static bool Allows(string allowedClasses, int classId)
        {
            if (string.IsNullOrWhiteSpace(allowedClasses))
                return true;

            List<string> allowed = Util.SplitCSV(allowedClasses, true);
            return allowed.Contains(classId.ToString()) || allowed.Contains(ItemClass(classId).ToString());
        }
    }
}
