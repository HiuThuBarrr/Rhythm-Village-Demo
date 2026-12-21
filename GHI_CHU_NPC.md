# Ghi chú cho coder • Rhythm Village

## NPC và nhiệm vụ

- `Assets/Scripts/Village/NPCInteract.cs` cho phép nhấn E với mọi NPC. `DialogueManager.cs` chọn lời chào khi chưa đến lượt và trả quyền điều khiển khi hết thoại.
- `Assets/RVInterface/RVOrder.cs` vẫn kiểm tra thứ tự trong mảng `quests`. NPC đã hoàn thành vẫn cho chơi lại. `PreRhythmController` và `SaveManager` giữ chốt kiểm tra trước khi bắt đầu và phát thưởng.
- `RVInterface.world.cs` không thay material NPC theo tiến độ. `RVInterface.village.cs` bỏ thanh gợi ý dưới HUD và vùng bấm ẩn. Giữ E ở gần NPC và phím tắt cũ.
- Cấu hình import tám FBX và `NPCIdleBounce.cs` khôi phục từ `6477c5a`. `PlayerMovement25D.cs` để Animator điều khiển xương. Không thay mesh, prefab hay clip.

## Chỉnh lời thoại

Mở `Assets/Resources/Data/game_database.json`, tìm `npcs` theo `id`. Cấu trúc dữ liệu ở `Assets/Scripts/Data/DataModels.cs`.

| Trường | Khi sử dụng |
| --- | --- |
| `dialogueLocked` | Gặp trước lượt. Giữ `{next}` để hiện tên NPC cần gặp. |
| `dialogueBefore`, `dialogueAfter` | Hội thoại gốc trước và sau chiến thắng. |
| `rhythmDialogue.sections` | Bốn câu theo thứ tự các mốc `opponentEvents` của chart Normal và Hard. Thiếu câu sẽ dùng lời thoại trong chart. |
| `rhythmDialogue.perfect` | Đạt 5 Perfect liên tiếp. Nốt giữ chỉ tính ở đầu nốt. |
| `rhythmDialogue.fever` | Vừa vào Fever. Giữ mặt ngạc nhiên khi Fever còn hiệu lực, trừ phản ứng tạm thời. |
| `rhythmDialogue.miss` | Từ lần trượt thứ 3 liên tiếp. Bẫy cũng được tính trượt. |
| `rhythmDialogue.trap` | Bấm trúng bẫy. |

`Assets/Scripts/Rhythm/RhythmManager.cs` ưu tiên phản ứng trong 2,2 giây theo đồng hồ bài hát. Mốc thoại đến trong lúc đó sẽ được cập nhật khi phản ứng kết thúc. Tạm dừng cũng dừng thời gian phản ứng. Chỉnh ngưỡng trong `RegisterHit`, `RecordMistake` và thời gian trong `React`.

Không cần tách ảnh. Giữ 5 sprite ở `Resources/Icons/avt_*` theo chiều trái sang phải, đánh số từ 0. Cảnh chơi dùng 0 bình thường, 1 cười, 2 nhếch miệng và 3 há hốc. Màn thử lại dùng 4 động viên. Màu và biểu cảm cũ trong chart không ép đổi mặt theo thời gian nữa.

## Camera và chạy thử

`Assets/Scripts/VillageCameraControl.cs` đặt góc mặc định khi chơi là 35°. Chuột phải xoay trong khoảng nghiêng 20–60°, cuộn để zoom, nhấn nút giữa để về mặc định. Đang thử nghiệm, chờ nhóm chốt trước khi sửa GDD và README.

Mở `Assets/Scenes/TitleScene.unity` bằng Unity 6000.3.22f1. Kiểm tra nhân vật dưới ánh sáng của làng, dừng chạy, gặp NPC trước lượt, chơi lại màn đã qua, thử Fever, Miss và tạm dừng giữa câu thoại. Test logic không thay thế kiểm tra hình ảnh trong Play Mode.
