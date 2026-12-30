# Phòng thực hành Vật lí ảo · KHTN 8, Bài 25

**Đo cường độ dòng điện và hiệu điện thế** · Nhóm 4 · Kết nối tri thức với cuộc sống

Trong phòng học 3D, em lắp mạch điện, đọc đồng hồ, ghi 10 số đo, sửa bốn mạch bị lỗi và trả lời ba câu trắc nghiệm. **WebGL và Meta Quest dùng chung [LabLesson25.unity](Assets/Scenes/LabLesson25.unity)**, cùng cách tính số đo, ghi phiếu và chấm điểm. Cả hai đều vào thẳng màn hình **Cấu hình tham số thí nghiệm**.

[![Chơi trực tuyến](https://img.shields.io/badge/%E2%96%B6_Ch%C6%A1i_tr%E1%BB%B1c_tuy%E1%BA%BFn-006D65?style=for-the-badge)](https://hunt2044.github.io/VR_Project/)

Mở trên máy tính, dùng chuột và bàn phím rồi chọn **Bắt đầu thí nghiệm**. Lần đầu tải khoảng 40 MB.

[Tải bản phát hành](https://github.com/hunt2044/VR_Project/releases/latest) để lấy bản WebGL, APK cho Meta Quest hoặc mã nguồn Unity đã có đủ tài nguyên.

## Chọn cách chơi

| Muốn thử | Cách mở |
| --- | --- |
| Bàn phím và chuột | Mở scene trong Unity khi không kết nối kính rồi nhấn **Play**, hoặc chạy bản WebGL. |
| Giả lập trong Unity | Dừng Play, chọn **Tools → VR → XR Device Simulator** rồi nhấn **Play**. Nhấp vào cửa sổ **Game**, nhấn **2** chọn tay phải, rê tia vào **Bắt đầu thí nghiệm** và nhấp chuột trái. |
| Kính Meta Quest | Cài APK theo [hướng dẫn bên dưới](#meta-quest). Khi mở trên kính, ứng dụng tự dùng điều khiển VR. |

Để trở lại chế độ chuột và bàn phím, dừng Play rồi bỏ dấu chọn **XR Device Simulator**. Unity chỉ nhớ tùy chọn này trong phiên Editor hiện tại. Có thể đổi chế độ ngay trong cùng scene.

## Điều khiển

| Thao tác | WebGL / Unity mặc định | Giả lập Quest | Kính Quest |
| --- | --- | --- | --- |
| Di chuyển | WASD, giữ Shift để đi nhanh | WASD | Cần trái |
| Nhìn và ngắm | Di chuột | Nhấn 3 để xoay người, giữ Space để nhìn riêng bằng đầu, nhấn 2 để ngắm bằng tay phải | Quay đầu, xoay bằng cần phải, trỏ tay cầm |
| Dùng đồ vật, lắp pin, đóng hoặc mở K | E | Chuột trái | Trigger |
| Cầm và đặt vật | Giữ chuột trái rồi thả | Giữ G hoặc chuột giữa rồi thả | Giữ Grip rồi thả |
| Xem dụng cụ, chỉnh điện áp pin | Nhấp nhanh chuột trái | E | A |
| Đảo cực đồng hồ | R | R | B |
| Kéo con chạy biến trở hoặc viết phấn | Giữ chuột trái rồi kéo | Giữ chuột trái rồi kéo | Giữ Trigger rồi kéo |
| Xem hướng dẫn khi ngắm bảng đen | E | E | A |
| Mở phiếu kết quả | P hoặc nhấp tờ phiếu | Tab rồi chọn phiếu | Menu bên trái rồi chọn phiếu |
| Bật hoặc tắt nhạc nền | Phím B | Phím B hoặc Tab rồi chọn **Nhạc nền** | Menu bên trái rồi chọn **Nhạc nền** |

- **Trên Web**, nhấp vào vùng 3D để khóa chuột. Nhấn Esc để thả chuột. H ẩn hoặc hiện bảng tìm lỗi. F3 bật thống kê, F4 đổi giữa Web Low và Web High.
- **Trong giả lập**, nhấn 1 hoặc 2 để chọn tay trái hoặc phải. Rê chuột để xoay tay, giữ chuột phải để di chuyển tay và lăn bánh xe để chỉnh khoảng cách. Dùng H để đưa bảng lại gần và L để khóa hoặc thả chuột.
- **Âm thanh** gồm tiếng bước chân, tiếng phấn, tiếng lau bảng và tiếng đồng hồ khi đứng gần. Trên Web và giả lập, nhấn M để tắt hoặc bật cả nhạc nền và hiệu ứng. Nút B trên tay cầm Quest vẫn dùng để đảo cực đồng hồ đo.
- **Trong lớp học**, em có thể đọc và cầm sách, bật đèn, chỉnh quạt, kéo rèm, viết và lau bảng trong lúc làm bài. Đóng hộp thoại trước khi tương tác với đồ vật. Tờ phiếu cạnh mạch và tờ phiếu trên bàn giáo viên đều mở cùng một bảng kết quả.

## Làm bài thực hành

Chọn **Khôi phục mặc định** rồi **Bắt đầu thí nghiệm** để dùng các giá trị dưới đây. Giữ đèn ở 12 Ω và biến trở ở 0 Ω. **Mở công tắc K trước khi thay pin, tháo lắp dụng cụ hoặc đảo cực.**

1. **Đo dòng điện với pin 1,5 V.** Lắp pin, đặt ampe kế vào A (1) và dây nối vào A (2). Đóng K, đợi kim ổn định rồi mở phiếu. Nhập `0,13` vào **Số đọc** và chọn **Ghi số đo**. Mở K, đổi chỗ ampe kế với dây nối rồi đo lần nữa.
2. **Hoàn thành Bảng 25.1.** Chọn **Tiếp tục chặng 2**. Đo ở cả hai vị trí với pin 3 V rồi 6 V. Tháo vôn kế khi đo dòng điện.
3. **Hoàn thành Bảng 25.2.** Với từng pin 1,5 V và 3 V, đặt vôn kế vào **V • NGUỒN** khi K mở và ghi số đo. Chuyển sang **V • ĐÈN**, nối đủ hai ô A, đóng K rồi ghi riêng số đo trên đèn.
4. **Tìm lỗi và trắc nghiệm.** Khi phiếu đủ 10/10 ô, chọn nguyên nhân, sửa từng mạch rồi nhấn **Xác nhận sửa**. Trả lời ba câu hỏi ngẫu nhiên để xem điểm, số sao, sơ đồ và lời giải từng bước. Có thể chơi lại hoặc đổi tham số.

Khi so sánh hai vị trí đặt ampe kế, hãy giữ nguyên điện áp pin và biến trở. Khi đo nguồn và đèn, hãy dùng cùng điện áp cho hai ô của mỗi cột. Nếu bỏ qua mạch lỗi, em sẽ không được cộng điểm tự lực và tốc độ.

Trên Quest, dùng Trigger chọn từng chữ số và dấu phẩy trên bàn phím ảo. Nút **C** xóa số đang nhập. Nếu **Ghi số đo** bị mờ, hãy đọc thông báo trên phiếu và kiểm tra vị trí đồng hồ, chiều cực, dây nối và công tắc K.

<details>
<summary>Đối chiếu 10 số đo với cấu hình mặc định</summary>

| Bảng 25.1 | 1,5 V | 3,0 V | 6,0 V |
| --- | --- | --- | --- |
| A (1) | 0,13 A | 0,25 A | 0,50 A |
| A (2) | 0,13 A | 0,25 A | 0,50 A |

| Bảng 25.2 | 1,5 V | 3,0 V |
| --- | --- | --- |
| U nguồn | 1,5 V | 3,0 V |
| U đèn | 1,5 V | 3,0 V |

Với pin 1,5 V, dòng điện tính được là 1,5 / 12 = 0,125 A. Đồng hồ làm tròn thành 0,13 A. Khi thay đổi điện áp pin hoặc điện trở, hãy đọc lại đồng hồ.

</details>

## Project setup

Use the Unity Editor version pinned in [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt). Install Git LFS and the build modules for your target. From a terminal, run the following commands for a fresh checkout.

```sh
git lfs install
git clone --branch main https://github.com/hunt2044/VR_Project.git
cd VR_Project
git lfs pull
```

Add the project folder in Unity Hub and open **Assets → Scenes → LabLesson25.unity**. The saved scene is ready to play. **Tools → Build Lab Scene** regenerates and overwrites it.

### Build profiles

Open **File → Build Profiles**, select a [profile](Assets/Settings/Build%20Profiles/) and click **Switch Profile**. Wait for the platform switch to finish, then select **Build** or **Build And Run**. All profiles use the shared scene list with only `Assets/Scenes/LabLesson25.unity` enabled. Choose separate output locations for release and development builds.

| Profile | Purpose | Suggested output |
| --- | --- | --- |
| Web - Desktop - Release | Browser release with uncompressed files for static hosting | `Builds/WebGL-Release/` |
| Web - Desktop - Development | Browser debugging | `Builds/WebGL-Development/` |
| Meta Quest | Android ARM64 APK with OpenXR | `Builds/Quest/Bai25_MetaQuest.apk` |

### WebGL

Install **Web Build Support** and build the Release profile. From the project root, serve the files over HTTP and open [the local player](http://127.0.0.1:8000/). For a debug build, change the directory to `Builds/WebGL-Development`.

```sh
python3 -m http.server 8000 --bind 127.0.0.1 --directory Builds/WebGL-Release
```

### Meta Quest

Install **Android Build Support** with the Android SDK, NDK and OpenJDK. Build the **Meta Quest** profile and save the APK at the path above.

To test on a headset, enable Developer Mode, connect over USB and approve USB debugging in the headset. With Android platform tools on your PATH, check that the intended headset is listed as `device` and install the APK from the project root.

```sh
adb devices
adb install -r Builds/Quest/Bai25_MetaQuest.apk
```

Launch the installed app from the headset's app library. The Editor preview works without an APK or a headset.

## Verification

Run **Window → General → Test Runner → EditMode → Bai25.Tests**. The [project tests](Assets/Tests/) cover the circuit, board geometry, panel placement and a complete XR Device Simulator run. [DeviceSimulatorTests](Assets/Tests/DeviceSimulatorTests.cs) uses Input System events to operate the simulated controllers. Disconnect any active headset before running this fixture. A real headset takes priority.

See the [latest release](https://github.com/hunt2044/VR_Project/releases/latest) for the tested Unity source archive, browser player, APK, checksums and platform-specific results. Verify tracking, controller bindings and frame rate on a physical Quest separately.

## Source and references

- [LabPlatform](Assets/Scripts/Player/LabPlatform.cs) selects the active controls. [Interaction](Assets/Scripts/Interaction/) and [VR](Assets/Scripts/VR/) handle input and classroom objects.
- [Lab](Assets/Scripts/Lab/) contains circuit and scoring rules. [UI](Assets/Scripts/UI/) handles the report, device inspector and lesson dialogs.
- [Build profiles](#build-profiles) select the target. [Web storage sync](Assets/Editor/WebStorageSync.cs) enables browser persistence in Unity’s default Web template. The [XR Device Simulator menu](Assets/Editor/XRDeviceSimulatorMenu.cs) controls Editor play mode.
- [Contributor guide](AGENTS.md) · [Circuit design](Docs/AdjustableCircuit.md) · [Change log](docs/change.md) · [Issue notes](docs/ISSUES.md) · [Credits and licenses](docs/CREDITS.md)
