# Rhythm Village

**Cả làng đã đồng ý giữ im lặng. Vậy sao người đầu tiên bạn gặp lại thách bạn đấu nhạc?**

Trường “mini” ở nhà 66B quả quyết rằng mình chẳng nhớ tiếng nhạc chút nào. Cậu định chứng minh điều đó bằng một trận đấu lo-fi.

Trong **Rhythm Village**, bạn vào vai một lữ khách đi tìm lời giải cho **Hiệp ước Im Lặng**. Hãy theo dấu những giai điệu bị phong ấn, từ cối xay gió qua cây cầu gỗ đến tận đỉnh đồi tuyết. Trên sân khấu trung tâm, vị nhạc trưởng vẫn tin rằng im lặng là cách duy nhất để bảo vệ ngôi làng.

<p align="center">
  <img src="Assets/Art/UI/VillageMapIllustration.png" width="620" alt="Bản đồ minh họa Rhythm Village với cối xay gió, cầu gỗ, đỉnh tuyết và sân khấu giữa làng">
</p>

<p align="center">
  <strong>Phiêu lưu 2.5D · Đấu nhịp điệu 4 phím · Chơi đơn · Windows</strong><br>
  <a href="#chay-game">Chạy game bằng Unity</a> · <a href="#phim">Phím điều khiển</a> · <a href="#bai-hat">Danh sách màn chơi</a>
</p>

<a id="chay-game"></a>
## Chạy game bằng Unity

Bản demo sử dụng **Unity 6.3 LTS (`6000.3.22f1`)**, C# và Universal Render Pipeline (URP). Bạn cần Unity Hub và Unity Editor để chạy từ mã nguồn.

> [!IMPORTANT]
> **Tải bản đồ 3D trước khi mở dự án lần đầu.** Tệp `Map_Island_NoNPC.fbx` (khoảng 150 MB) được lưu riêng. Trong kho mã nguồn chỉ có tệp `.fbx.meta` để Unity nhận diện bản đồ.

1. Clone kho mã nguồn hoặc chọn **Code → Download ZIP** trên GitHub rồi giải nén.
2. Tải [Map_Island_NoNPC.fbx từ Google Drive](https://drive.google.com/drive/folders/1NFfVNpWCS-U9LluNi53VzkN6aE0sms7E?usp=sharing). Chép tệp vào `Assets/Resources/Models/`, cạnh `Map_Island_NoNPC.fbx.meta`. **Giữ nguyên tệp `.meta` có sẵn.**
3. Trong Unity Hub, chọn **Projects → Add → Add project from disk**. Chọn thư mục chứa cả `Assets`, `Packages` và `ProjectSettings`.
4. Mở dự án bằng Editor `6000.3.22f1`. Chờ Unity tải các gói phụ thuộc và nhập tài nguyên.
5. Trong cửa sổ **Project**, mở [Assets/Scenes/TitleScene.unity](Assets/Scenes/TitleScene.unity), nhấn **▶ Play** rồi chọn **Chơi mới**. Nếu đã có bản lưu, chọn **Tiếp tục** vì **Chơi mới** sẽ đặt lại tiến trình.

<details>
<summary>Đã mở Unity trước khi tải bản đồ hoặc vào làng bị mất địa hình?</summary>

Đóng Unity và kiểm tra thư mục `Assets/Resources/Models/`. Nếu tệp `Map_Island_NoNPC.fbx.meta` bị xóa hoặc Unity đã tạo lại tệp này, hãy khôi phục đúng bản gốc từ Git hoặc ZIP vừa tải. Đặt tệp FBX cạnh tệp `.meta` rồi mở lại dự án. Xem [hướng dẫn bản đồ](HUONG_DAN_TAI_MAP.txt).

</details>

## Trận đấu đầu tiên

Tìm **Trường “mini”** ở nhà **66B** gần cổng làng. Nhấn **E** để trò chuyện, chọn **Normal** hoặc **Hard** rồi xem điểm mục tiêu. Ở Normal, bạn cần **34.500 điểm** để qua màn đầu tiên và nhận cây đàn ukulele.

Khi nốt chạm vạch đích, bấm phím tương ứng với làn của nó. Bốn làn từ trái sang phải là <kbd>D</kbd> <kbd>F</kbd> <kbd>J</kbd> <kbd>K</kbd>.

| Loại nốt | Cách xử lý |
| --- | --- |
| **Tap** | Bấm một lần khi nốt chạm vạch. |
| **Hold** | Bấm khi đầu nốt chạm vạch và giữ đến hết đuôi. Nhả sớm sẽ bị tính trượt. |
| **Trap** | Để nốt đi qua. Bấm trúng bẫy sẽ mất tối đa 250 điểm, đứt combo và kết thúc Fever nếu đang kích hoạt. |

Các cú **Perfect** và **Good** giúp bạn tích combo và làm đầy thanh **Fever**. Khi thanh đầy, điểm nhận được **nhân đôi trong tối đa 8 giây**. Lần đầu vượt qua mỗi đối thủ, bạn nhận một kỷ vật và tiến trình được lưu lại.

<a id="phim"></a>
## Phím điều khiển

| Khi nào | Phím | Thao tác |
| --- | --- | --- |
| Trong làng | `W A S D` hoặc các phím mũi tên | Di chuyển |
| Gần nhân vật | `E` | Bắt chuyện |
| Trong hội thoại | `E`, `Space` hoặc chuột trái | Đọc câu tiếp theo |
| Trong làng | `M` | Mở hoặc đóng bản đồ |
| Trong làng | `Tab` hoặc `Esc` | Mở bộ sưu tập hoặc đóng menu |
| Trong làng | `N` | Bật hoặc tắt điệu nhảy và góc máy xoay. Di chuyển để dừng. |
| Đấu nhạc | `D` `F` `J` `K` | Bấm hoặc giữ nốt trên bốn làn |
| Đấu nhạc | `Esc` | Tạm dừng hoặc tiếp tục |

**Nếu nghe nhạc và thấy nốt lệch nhau**, vào **Cài đặt** và điều chỉnh độ lệch âm thanh từng bước 5 ms. Thử lại cùng một đoạn nhạc sau mỗi lần chỉnh.

<a id="bai-hat"></a>
## Sáu màn chơi

Mỗi nhân vật có một bài riêng. Hai cột cuối là điểm tối thiểu để qua màn ở từng độ khó.

| Địa điểm | Bài nhạc | Thể loại | Normal | Hard |
| --- | --- | --- | ---: | ---: |
| Nhà 66B | Vũ Điệu Cổng Làng | Lofi Chill | 34.500 | 75.000 |
| Cối xay gió | Nhịp Chân Bất Động | Funk / Disco | 45.000 | 136.500 |
| Bên kia cầu gỗ | Phá Xiềng Đam Mê | Classic Rock | 49.000 | 136.500 |
| Hồ nước nóng | Khúc Tự Tình Suối Ấm | Soul / Ballad | 38.000 | 103.000 |
| Đỉnh đồi tuyết | Tiếng Vọng Đỉnh Tuyết | Neo-Classical | 20.000 | 52.000 |
| Sân khấu trung tâm | Đại Hợp Xướng Tâm Thức | Symphonic Rock | 36.500 | 113.500 |

## Dành cho người phát triển

Luồng chính bắt đầu ở [TitleScene](Assets/Scenes/TitleScene.unity), chuyển sang [VillageScene](Assets/Scenes/VillageScene.unity) để khám phá và vào [RhythmScene](Assets/Scenes/RhythmScene.unity) khi người chơi nhận thử thách.

| Thành phần | Nơi chỉnh sửa |
| --- | --- |
| Nhân vật, hội thoại, nhiệm vụ, phần thưởng và điểm qua màn | [game_database.json](Assets/Resources/Data/game_database.json) |
| Nhạc nền và hiệu ứng | [Assets/Resources/Audio](Assets/Resources/Audio) |
| Chart quy định thời điểm, làn, loại và độ dài từng nốt | [Assets/Resources/Data/Charts](Assets/Resources/Data/Charts) |
| Chấm điểm, combo và Fever | [RhythmManager.cs](Assets/Scripts/Rhythm/RhythmManager.cs) |
| Lưu tiến trình và mở khóa phần thưởng | [SaveManager.cs](Assets/Scripts/Core/SaveManager.cs) |

Khi thay bài nhạc, đối chiếu `songId` của nhân vật với `id` trong danh sách `songs`. Các trường `audioPath`, `chartPathNormal` và `chartPathHard` dùng đường dẫn tính từ `Assets/Resources/` và bỏ phần mở rộng. Nếu cắt đoạn mở đầu của tệp nhạc, hãy kiểm tra lại thời điểm nốt ở cả hai độ khó.
