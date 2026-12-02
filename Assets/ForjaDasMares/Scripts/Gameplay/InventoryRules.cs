using UnityEngine;
namespace ForjaDasMares
{
    public static class InventoryRules
    {
        public static bool Equipped(PlayerProfile profile,string id)
        {if(string.IsNullOrEmpty(id))return false;foreach(var set in profile.loadouts)foreach(var value in set.items)if(value==id)return true;return false;}
        public static bool EquippedBy(PlayerProfile profile,string heroId,string id)
        {
            if(profile==null||string.IsNullOrEmpty(id))return false;var set=profile.Loadout(heroId);
            if(set!=null)foreach(var value in set.items)if(value==id)return true;return false;
        }
        public static int BagCount(PlayerProfile profile)
        {int count=0;foreach(var item in profile.inventory)if(!Equipped(profile,item.instanceId))count++;return count;}
        // Dismantling a piece (recycling) gives refine crystals (02/12/2026; it used to give gold).
        public static int Cristais(ProgressionCatalog catalog,ItemInstance item)=>item==null?0:Atributos.CristaisDoItem(catalog.Find(item.definitionId),item);
    }
}
