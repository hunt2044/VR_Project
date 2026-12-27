# Danh sách vấn đề còn tồn đọng – Phòng thực hành ảo Bài 25

Cập nhật lần cuối: `2026-12-27` (nhánh `codex/graphics-upgrade`)

Tài liệu này tổng hợp các điểm còn hạn chế, rủi ro và công việc cần làm tiếp trước khi nộp / bảo vệ **Phòng thực hành vật lí ảo – KHTN 8, Bài 25**.

---

## 1. Ưu tiên cao – Chưa kiểm chứng thực tế & Build WebGL

- [x] **Đã cài Web Build Support và build WebGL mới trên Unity `6000.6.7f1`**
  - Đã xuất bản build mới ra `Builds/WebGL` (`Succeeded`, `0` lỗi, tổng **`35,10 MB`**: `WebGL.wasm` `21,16 MB`, `WebGL.data` `13,63 MB`, `WebGL.framework.js` `0,27 MB`; `Compression Disabled`, `Disk Size`, `WebGL2`).
  - Vẫn cần mở thử trên trình duyệt Chrome để kiểm tra thực tế và đo FPS (`F3` / `F4`).
- [ ] **Chưa kiểm tra trực quan trong Play Mode sau 3 giai đoạn đồ họa**
  - Các giai đoạn 1–3 mới được kiểm tra bằng `-batchmode -nographics` (`ExitCode: 0`, `16/16` EditMode tests Passed), chưa có ảnh chụp thật.
  - **Các điểm cần rà mắt**:
    - Panel phải rộng **24%** ở Giai đoạn 3: kiểm tra không tràn chữ/cắt nút ở bảng 25.1 (4 cột) và cụm 3 nút chẩn đoán Chặng 3.
    - Lightmap sau Giai đoạn 1: kiểm tra không có vệt tối/lọt sáng quanh góc tường, cửa sổ và 3 đèn tuýp trần.
    - Hiệu ứng Giai đoạn 2 trên bàn nghiêng 16°: độ lớn và vị trí `LampGlowHalo`, `Stage1GuideArrow`, và các pad `SlotGlow_*`.
    - `UpdateInspectPulse()` ở Cảnh 1: kiểm tra khi rời tâm ngắm khỏi vật, màu emission có luôn khôi phục đúng trạng thái gốc cho mọi thiết bị hay không.
- [ ] **Chưa đo FPS thật trên trình duyệt Chrome (WebGL)**
  - Cần test bản WebGL mới trên laptop tầm trung với cả `Web High` và `Web Low` (phím `F3` xem FPS, `F4` đổi chất lượng) để lấy số liệu thực tế đưa vào báo cáo.

---

## 2. Ưu tiên trung bình – Quản lý Git & Cấu trúc dự án

- [ ] **Còn 12 file thay đổi cục bộ chưa commit**
  - Gồm: `Assets/Editor/HubForceResolve.cs(.meta)` (bị xóa), `Assets/Materials/Mat_LampGlass.mat`, các file lightmap/reflection probe trong `Assets/Scenes/LabLesson25/`, `Assets/Textures/Procedural/Tex_AmmeterDial.png`, `Tex_VoltmeterDial.png`, `ProjectSettings/ProjectSettings.asset`.
  - **Rủi ro**: dễ xung đột hoặc lệch ánh sáng khi chuyển máy / merge nhánh.
  - **Cần làm**: rà soát từng nhóm file để commit có chủ đích hoặc hoàn tác file không cần thiết.
- [x] **Đã thêm hộp thoại cảnh báo ghi đè cho `SceneBuilder.cs`**
  - `Tools → Build Lab Scene` hiện hỏi xác nhận trước khi ghi đè `LabLesson25.unity` (khi không chạy batchmode). Vẫn cần đồng bộ code dựng nếu muốn tái sinh scene giống hệt bản hiện tại.
- [ ] **Nhánh `codex/graphics-upgrade` chưa push / mở PR về `main`**
  - Hiện gồm 3 commit riêng biệt: `ec72e70` (Giai đoạn 1), `aa7a133` (Giai đoạn 2), `8cddd22` (Giai đoạn 3).
- [x] **Đã đồng bộ `AGENTS.md` với cấu trúc code thực tế (`6000.6.7f1`, `Assets/Scripts/{Lab,Interaction,Player,UI,Visuals,Audio}/`)**

---

## 3. Cải thiện giáo dục & Trải nghiệm người học

- [x] **Đã thêm bước học sinh tự đọc kim & nhập số ở Chặng 1–2**
  - Ô nhập **Số đọc** trong panel phải chấp nhận dấu `,` hoặc `.`, kiểm tra sai số (`±0,02 A` cho ampe kế, `±0,1 V` cho vôn kế) trước khi ghi vào bảng (`Lesson25Simulation.CommitWithStudentReading`).
- [x] **Đã hiển thị 2 sơ đồ mạch mẫu ngay trong màn Kết quả (Cảnh 7)**
  - Nạp runtime từ `Assets/Resources/Posters/Tex_Poster_25_1.png` và `Tex_Poster_25_2.png` (hoạt động cả trên WebGL). Bấm `Lời giải từng bước` sẽ ẩn ảnh để xem danh sách lời giải.
- [x] **Đã thêm âm thanh phản hồi procedural WebGL-safe (`LabAudioFeedback.cs`)**
  - Tự tổng hợp tiếng click (công tắc `K`, xoay cực `[R]`, nhấc/thả), tiếng chuông khi ghi đúng ô/chuyển cảnh, và âm cảnh báo khi thao tác bị từ chối. Bấm phím `M` để tắt/bật tiếng. Không dùng file âm thanh ngoài.
- [x] **Đã sửa lỗi khôi phục emission ở `LabVisualEffects.UpdateInspectPulse()`**
  - Lưu và khôi phục `_EmissionColor` gốc mỗi khi rời tâm ngắm hoặc rời khỏi Cảnh 1; mũi tên 3D căn theo pháp tuyến `targetSlot.up` của bảng nghiêng 16°.
- [x] **Đã nâng cấp tối đa ánh sáng, đổ bóng, phản chiếu & hậu kỳ (`Stage4LightingAndPolishUpgrader.cs`)**
  - Sửa lỗi `LabVolumeProfile.asset` bị 3 sub-asset `{fileID: 0}` bằng `AssetDatabase.AddObjectToAsset`: bật ACES Tonemapping, ColorAdjustments, Bloom ngưỡng cao (`1.15`, `intensity 0.24`, 3 iterations) và Vignette nhẹ (`0.16`).
  - Nâng `Web High` lên HDR + 4 shadow cascades + Soft Shadow High (`2048`) + Additional Light Shadows (`1024`), thêm `BenchKeySpot`, `WindowCoolFill`, `BenchReflectionProbe` (box projection `256`), `AmbientMode.Trilight`, và bật `ShadowCastingMode.On` cho thiết bị trên bàn.
- [ ] **Cân chỉnh lại mốc thưởng tốc độ (`≤ 8 phút`)**
  - Chưa đo thời gian hoàn thành thực tế của người chơi mới khi phải thao tác `WASD` + `Tab` + click UI liên tục.

---

## 4. Phạm vi "Bài tập lớn VR" (nếu yêu cầu đeo kính thật)

- [ ] **Chưa tích hợp VR/XR (Meta Quest)**
  - Project chưa cài `OpenXR`, `XR Interaction Toolkit`, chưa có XR Rig và Android Build Profile.
  - **Hướng xử lý**: khi bảo vệ, nêu rõ đây là bản prototype WebGL dùng chung lõi mô phỏng cho VR tương lai; hoặc bổ sung layer XR tương tác tay cầm nếu bắt buộc chạy trên Quest.

---

## 5. Thứ tự xử lý đề xuất

1. Mở `Assets/Scenes/LabLesson25.unity` trong Unity `6000.6.7f1`, chạy Play Mode từ Cảnh 0 → 7 để rà và chụp ảnh các lỗi hiển thị (HUD 24%, quầng đèn, mũi tên 3D, lightmap).
2. Xử lý 12 file thay đổi cục bộ chưa commit và cảnh báo/đồng bộ `SceneBuilder.cs`.
3. Cài **Web Build Support** cho `6000.6.7f1` → build WebGL mới → đo dung lượng build và FPS thực tế trên Chrome.
4. Push nhánh `codex/graphics-upgrade` và merge về `main` sau khi duyệt.
5. *(Nếu còn thời gian)* Bổ sung bước **học sinh tự đọc kim / nhập số** ở Chặng 1–2 và hiển thị sơ đồ mạch mẫu ở Cảnh 7.
