using System.Collections.Generic;

public static class GameSessionState
{
    public static string villageSceneName = "Hub_Prototype"; // Đổi thành tên Scene ngôi làng của bạn
    public static string currentNpcId = "NPC_Astra";                 // ID của NPC đang đấu cùng
    public static bool isReturningFromBattle = false;       // Cờ báo hiệu vừa đánh xong quay về
    public static HashSet<string> completedNpcs = new HashSet<string>(); // Danh sách NPC đã thắng
}