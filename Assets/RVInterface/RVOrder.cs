public static class RVOrder {
    public static QuestData Next {
        get{
            var save=SaveManager.Current;
            foreach(var q in GameDatabase.Data.quests)if(!save.completedQuests.Contains(q.id))return q;
            return null;
        }
    }
    public static bool Allowed(string id){
        if(string.IsNullOrEmpty(id))return false;
        foreach(var q in GameDatabase.Data.quests){
            if(q.targetNpcId==id)return true;
            if(!SaveManager.Current.completedQuests.Contains(q.id))return false;
        }
        return false;
    }
    public static void Align(){
        var q=Next;SaveManager.Current.currentQuestId=q?.id??"";
        if(q!=null)SaveManager.Current.currentLocationId=q.mapLocationId;
    }
}
