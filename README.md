# Phòng Thực Hành Vật Lí Ảo – KHTN 8, Bài 25

**Đo cường độ dòng điện và hiệu điện thế** (chương trình Khoa học tự nhiên 8 – *Kết nối tri thức với cuộc sống*).

Ứng dụng mô phỏng 3D chạy trên **Unity `6000.6.7f1` (URP)** và xuất bản **WebGL** (điều khiển bằng chuột và bàn phím), giúp học sinh tự lắp mạch, đọc kim đồng hồ, ghi Bảng 25.1 & 25.2, tìm lỗi mạch hỏng và làm trắc nghiệm củng cố.

- **Link bản chơi thử (WebGL online):** *(chưa có – điền sau)*
- **Video demo:** *(chưa có – điền sau)*
- **Tài liệu báo cáo:** *(chưa có – điền sau)*

---

## Nhóm thực hiện – Nhóm 4

| STT | Họ và tên | MSSV | Vai trò |
| :-: | --- | --- | --- |
| 1 | | | |
| 2 | | | |
| 3 | | | |

*(Bổ sung thông tin thành viên và phân công cụ thể trước khi nộp bài.)*

---

## Cấu trúc cây thư mục

```text
VR_Project/
├── Assets/
│   ├── Editor/                         # Script công cụ chạy trong Unity Editor
│   │   ├── ProceduralMeshFactory.cs    # Sinh mesh thiết bị bằng code
│   │   ├── ProceduralTextureFactory.cs # Sinh texture đồng hồ, nhãn pin, gỗ, sàn
│   │   ├── SceneBuilder.cs             # Dựng scene LabLesson25 (có hộp thoại xác nhận ghi đè)
│   │   ├── Stage1ClassroomUpgrader.cs  # Nâng cấp vật liệu, poster, đạo cụ phòng học
│   │   ├── VietnameseFontSetup.cs      # Thiết lập font NotoSans-Regular SDF tiếng Việt
│   │   └── WebBuildConfigurator.cs     # Cấu hình & build WebGL (Builds/WebGL)
│   ├── Fonts/                          # Font Noto Sans & atlas SDF (Git LFS)
│   ├── Materials/                      # Vật liệu URP/Lit cho phòng, bàn và thiết bị
│   ├── Meshes/                         # Mesh procedural đã sinh
│   ├── Resources/
│   │   └── Posters/                    # Ảnh sơ đồ Hình 25.1 & 25.2 nạp runtime (màn Kết quả)
│   ├── Scenes/
│   │   ├── LabLesson25.unity           # Scene chính của bài thực hành
│   │   ├── LabLesson25/                # Lightmap & Reflection Probe đã bake
│   │   └── SampleScene.unity           # Scene mẫu mặc định
│   ├── Scripts/
│   │   ├── Bai25.Runtime.asmdef
│   │   ├── Interaction/
│   │   │   ├── InteractableObject.cs   # Metadata thiết bị, highlight, đảo cực
│   │   │   └── PlayerInteractor.cs     # Raycast, dùng [E], xoay cực [R], kéo/thả/snap
│   │   ├── Lab/
│   │   │   ├── AdjustableBoard.cs      # Bảng mạch nghiêng 16° điều chỉnh được
│   │   │   ├── BatteryItem.cs          # Điện áp nguồn pin
│   │   │   ├── CircuitMath.cs          # Tính toán mạch điện C# thuần & làm tròn nửa lên
│   │   │   ├── LabBenchController.cs   # Điều phối bàn thí nghiệm, khe lắp, công tắc, đèn
│   │   │   ├── LessonContracts.cs      # Kiểu dữ liệu cảnh học, tham số, bảng điểm
│   │   │   ├── Lesson25Simulation.cs   # Máy trạng thái 8 cảnh, đánh giá điều kiện ghi, kiểm tra sai số
│   │   │   ├── LessonPresets.cs        # 4 mạch hỏng & ngân hàng 6 câu trắc nghiệm
│   │   │   ├── LessonScoring.cs        # Chấm điểm & tạo lời giải 3 dòng
│   │   │   └── MeterNeedle3D.cs        # Kim đồng hồ giảm chấn, rung khi quá thang
│   │   ├── Player/
│   │   │   └── FirstPersonController.cs # Di chuyển WASD, xoay camera, khóa/mở chuột
│   │   ├── UI/
│   │   │   ├── ChalkboardStyle.cs      # Bảng màu bảng phấn, sprite 9-slice, helper UI
│   │   │   ├── CrosshairHUD.cs         # Tâm ngắm, gợi ý thao tác, khởi tạo HUD
│   │   │   ├── DeviceInspector.cs      # Xem cận cảnh thiết bị
│   │   │   ├── DevicePreview.cs        # Preview thiết bị trong popup
│   │   │   ├── FpsCounterHUD.cs        # Hiển thị FPS (F3) & đổi chất lượng (F4)
│   │   │   ├── InspectorLayout.cs      # Hằng số layout & màu cho inspector
│   │   │   ├── LessonHUDController.cs  # Panel phải bảng phấn, ô nhập Số đọc, tiến độ, [H]/[N]
│   │   │   ├── LessonModals.cs         # Popup Cảnh 0, 2, 6, 7 & 2 sơ đồ mạch mẫu
│   │   │   └── LessonReportTables.cs   # Bảng 25.1 & Bảng 25.2
│   │   └── Visuals/
│   │       └── LabVisualEffects.cs     # Quầng sáng đèn, pad ô lắp, mũi tên 3D, chớp lỗi, dây nối
│   ├── Settings/                       # URP Asset (Web Low/High) & Volume Profile
│   ├── Tests/                          # Kiểm thử EditMode (NUnit)
│   │   ├── Bai25.Tests.asmdef
│   │   ├── BoardGeometryTests.cs
│   │   ├── CircuitMathTests.cs
│   │   └── Lesson25SimulationTests.cs
│   ├── TextMesh Pro/                   # Cấu hình TMP & shader mặc định
│   └── Textures/
│       ├── Graphics/                   # Texture phòng học, poster, normal map nhẹ
│       └── Procedural/                 # Texture mặt đồng hồ, nhãn pin, gỗ, gạch
├── docs/                           # Tài liệu dự án
│   ├── AdjustableCircuit.md        # Thiết kế bảng mạch nghiêng điều chỉnh được
│   ├── change.md                   # Nhật ký thay đổi code & logic
│   ├── CREDITS.md                  # Nguồn tài nguyên & giấy phép
│   └── ISSUES.md                   # Danh sách vấn đề còn tồn đọng
├── Packages/                       # Danh sách package & lockfile
├── ProjectSettings/                # Cấu hình Unity 6000.6.7f1 & Player Settings
├── AGENTS.md                       # Quy ước đóng góp & yêu cầu bài học
└── README.md
```

---

## Hướng dẫn cài đặt

### 1. Chạy trong Unity Editor (dành cho thành viên nhóm)

1. Cài **Unity `6000.6.7f1`** qua Unity Hub. Cài thêm module **Web Build Support** nếu cần build WebGL.
2. Clone repository và tải đầy đủ file nhị phân (Git LFS):
   ```powershell
   git lfs install
   git lfs pull
   ```
3. Mở thư mục dự án bằng Unity Hub (`6000.6.7f1`).
4. Mở scene `Assets/Scenes/LabLesson25.unity` và nhấn **Play**.

### 2. Build & chạy thử bản WebGL trên máy cá nhân

1. Trong Unity Editor, chọn menu **Tools → Build WebGL (Builds/WebGL)** (tự áp cấu hình WebGL2, `Compression Disabled`, `Code Optimization: Disk Size`, xuất ra `Builds/WebGL`).
   - *Lưu ý:* lần build WebGL đầu tiên trên máy mới có thể mất lâu để biên dịch shader/IL2CPP; các lần sau nhanh hơn.
2. Chạy server HTTP cục bộ tại thư mục gốc dự án:
   ```powershell
   python -m http.server 8080 --directory Builds/WebGL
   ```
3. Mở trình duyệt Chrome truy cập `http://localhost:8080`.

### 3. Bản triển khai online (không cần cài Unity)

- *(Chưa cấu hình – có thể triển khai `Builds/WebGL` lên GitHub Pages, Netlify hoặc đính kèm file `.zip` ở GitHub Releases.)*

---

## Hướng dẫn sử dụng

### Phím tắt điều khiển

| Phím / Thao tác | Chức năng |
| --- | --- |
| **Click màn hình** | Khóa con trỏ chuột vào chế độ điều khiển 3D |
| **`WASD`** + **`Shift`** | Di chuyển trong phòng học (giữ `Shift` để chạy nhanh) |
| **Chuột** | Xoay góc nhìn |
| **`E`** | Tương tác: chọn pin, bật/tắt công tắc `K`, mở bảng đen |
| **Giữ chuột trái** | Nhấc dụng cụ, đưa vào ô trên bảng mạch và thả để lắp |
| **`R`** | Xoay/đảo chiều cực `+` / `−` của Ampe kế hoặc Vôn kế (khi `K` mở) |
| **`Tab`** / **`Esc`** | Mở khóa / khóa lại con trỏ chuột để bấm giao diện bên phải |
| **`H`** | Thu gọn / hiện lại bảng hướng dẫn bên phải |
| **`N`** | Nhảy nhanh sang cảnh kế tiếp (hỗ trợ demo) |
| **`F3`** | Bật/tắt bảng thống kê FPS |
| **`F4`** | Đổi mức đồ họa `Web High` / `Web Low` |

### Quy trình thực hành (8 cảnh)

1. **Cảnh 0 – Vào lớp**: Đi tới bảng đen (hoặc bấm nút trên popup) để bắt đầu.
2. **Cảnh 1 – Kiểm kê (0/5)**: Nhìn vào đủ 5 loại dụng cụ trên bàn (`Pin`, `Công tắc K`, `Ampe kế`, `Vôn kế`, `Đèn Đ`).
3. **Cảnh 2 – Cấu hình tham số**: Kiểm tra/chỉnh 3 mức pin, điện trở `R` của đèn, thang đo Ampe kế/Vôn kế (có kiểm tra chống vượt thang).
4. **Chặng 1 – Làm theo hướng dẫn**: Dùng mức pin thấp nhất, đo dòng điện `I` tại vị trí `A(1)` và `A(2)`, **đọc kim → nhập số vào ô `Số đọc`** → bấm **Ghi số đo**.
5. **Chặng 2 – Tự làm**: Đo đủ 8 ô còn lại (4 ô Bảng 25.1 + 4 ô Bảng 25.2, gồm `U nguồn` và `U đèn`), tổng `10/10` ô.
6. **Chặng 3 – Tìm lỗi (4 mạch hỏng)**: Chẩn đoán nguyên nhân, sửa mạch đúng rồi bấm **Xác nhận sửa**.
7. **Cảnh 6 – Trắc nghiệm**: Trả lời 3 câu hỏi lấy ngẫu nhiên từ ngân hàng 6 câu.
8. **Cảnh 7 – Kết quả**: Xem điểm/100, sao, thời gian, số lần gợi ý, đối chiếu 2 sơ đồ Hình 25.1 & 25.2, xem lời giải từng bước hoặc chơi lại.

---

## Kiểm thử (EditMode)

Mở **Window → General → Test Runner → EditMode**, chọn `Bai25.Tests` và bấm **Run All** (`17/17` test kiểm tra hình học bảng/công tắc, toán mạch `CircuitMath`, cấu hình thang đo, luồng 8 cảnh, chẩn đoán lỗi, sai số số đọc học sinh nhập và chấm điểm).

---

## Tài liệu liên quan

- [AGENTS.md](AGENTS.md) – Quy ước dự án, phân công và checklist nghiệm thu
- [docs/AdjustableCircuit.md](docs/AdjustableCircuit.md) – Thiết kế bảng mạch nghiêng điều chỉnh được
- [docs/change.md](docs/change.md) – Nhật ký chi tiết các thay đổi code, logic và đồ họa
- [docs/ISSUES.md](docs/ISSUES.md) – Các vấn đề còn tồn đọng và thứ tự ưu tiên xử lý
- [docs/CREDITS.md](docs/CREDITS.md) – Nguồn tài nguyên và giấy phép (OFL-1.1 / procedural)
