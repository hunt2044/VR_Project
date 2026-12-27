# Nhật ký thay đổi Code & Logic (`change.md`)

Tài liệu này ghi lại toàn bộ thay đổi về code, kiến trúc và logic của bản nâng cấp **Phòng thực hành ảo Bài 25 (KHTN 8 – Kết nối tri thức)** trên nhánh `main` (commit `8100378`, dựa trên nền `c66cd97`).

---

## 1. Tổng quan kiến trúc

Giữ nguyên toàn bộ nền tảng có sẵn từ `c66cd97` (bảng mạch nghiêng 16°, `AdjustableBoard`, `DeviceInspector`, `CircuitMath.Solve` 3 tham số, `BoardGeometryTests`, `CircuitMathTests`) và bổ sung lớp **quản lý tiết học 8 cảnh**, **cấu hình tham số động**, **xoay cực & đo `U nguồn`**, **4 mạch hỏng**, **3 câu hỏi trắc nghiệm** và **bảng điểm**.

---

## 2. Thay đổi về Logic & Mô phỏng (C# thuần)

### 2.1. `Assets/Scripts/Lab/LessonContracts.cs` (mới)
- **`LessonStage` (8 cảnh)**: `EnterClass` (0), `InspectEquipment` (1), `ConfigureParams` (2), `Stage1Guided` (3), `Stage2Independent` (4), `Stage3FaultFinding` (5), `Quiz` (6), `Results` (7).
- **`LessonParams`**:
  - `BatteryVolts`: mặc định `{ 1.5m, 3.0m, 6.0m }` (`1,5–9,0 V`, tăng dần `U1 < U2 < U3`).
  - `LampResistanceOhms`: mặc định `12m` (`6–24 Ω`).
  - `AmmeterMaxAmps`: `0.6m` hoặc `3.0m` (mặc định `0.6m`).
  - `VoltmeterMaxVolts`: `7.5m` hoặc `15.0m` (mặc định `7.5m`).
  - `VoltageBatteryIndexA` / `VoltageBatteryIndexB`: chọn 2 trong 3 mức pin cho Bảng 25.2 (mặc định `0` và `1`).
  - `SolutionMode`: `AfterEachCell` hoặc `AtEnd`.
  - `Validate(out string error)` kiểm tra toàn bộ ràng buộc đầu vào; `ResetDefaults()` khôi phục mặc định.
- **`ReportCellId`**: 10 ô báo cáo (`I_B0_Pos1`..`I_B2_Pos2` cho Bảng 25.1; `U_A_Source`, `U_A_Lamp`, `U_B_Source`, `U_B_Lamp` cho Bảng 25.2).
- **`MeasurementEligibilityReason`**: `None`, `EmptySlot`, `SwitchOpen`, `MissingAmmeter`, `MissingVoltmeter`, `MissingLamp`, `OverScale`, `WrongBatteryForStage1`, `VoltageBatteryNotSelected`, `ReversedPolarity`.
- **`SolutionEntry`**, **`FaultCircuitPreset`**, **`QuizQuestion`**, **`LessonScoreBreakdown`**, **`LessonFormat`** (`vi-VN`).

### 2.2. `Assets/Scripts/Lab/Lesson25Simulation.cs` (mới)
- **Máy trạng thái 8 cảnh**:
  - `StartClass()` chuyển Cảnh 0 → Cảnh 1.
  - `MarkEquipmentInspected(LabDeviceKind)` ghi nhận đủ 5 loại (`Battery`, `Switch`, `Ammeter`, `Voltmeter`, `Lamp`) để chuyển Cảnh 1 → Cảnh 2.
  - `ApplyParameters(...)` & `StartExperiment(...)`: khóa tham số từ Cảnh 3 trở đi (`AreParamsLocked`).
  - `SkipToNextStage(...)`: hỗ trợ phím `N` nhảy nhanh qua các chặng khi demo.
- **Đánh giá mạch (`EvaluateBoard(BoardSnapshot)`)**:
  - Tính `IsMainSeriesClosed` (đủ pin, bóng đèn, công tắc `K` đóng, và hai vị trí `A(1)` / `A(2)` có ampe kế hoặc dây nối).
  - Tính `RawCurrentAmps = U / (R + RheostatOhms)` và làm tròn nửa lên `0,01 A` (`CircuitMath.RoundCurrent`); độ sáng đèn dùng dòng **chưa làm tròn** chia dòng định mức `6 V / R` (cảnh báo `IsOverLampRating` nếu `U > 6 V`).
  - `VoltmeterAtSource` đọc hiệu điện thế nguồn kể cả khi `K` mở; `VoltmeterAtLamp` yêu cầu `K` đóng và mạch kín.
  - Phát hiện quá thang đo (`IsAmmeterOverScale`, `IsVoltmeterOverScale`) và ngược cực (`AmmeterReversed`, `VoltmeterReversed`) để chặn `CanRecord`.
- **Ghi số đo & Lời giải động (`CommitCurrentMeasurement`)**:
  - Lưu vào `_recordedValues`, sinh `SolutionEntry` 3 dòng (`Em đã đo`, `Cách tính`, `Kết luận`) theo đúng tham số hiện tại.
  - Tự chuyển Chặng 1 → Chặng 2 khi đủ 2 ô của pin thấp nhất; tự chuyển Chặng 2 → Chặng 3 khi đủ 10 ô.
- **4 mạch hỏng preset (`RebuildPresetsAndQuiz`)**:
  1. `K` đang mở.
  2. Ampe kế đặt ngược cực khi `K` đóng.
  3. Vôn kế mắc hai đầu đèn nhưng ngược cực khi `K` đóng.
  4. Ô đèn trống khi `K` đã đóng.
  - Hỗ trợ `IsCurrentFaultFixed(...)`, `ConfirmFaultFixed(...)` (+6 điểm/mạch) và `SkipCurrentFault()`.
- **Trắc nghiệm & Chấm điểm (`CalculateScore`)**:
  - 3 câu trắc nghiệm tính số liệu động theo `R` và 3 mức pin.
  - Thang 100 điểm: Bảng (`40`), Tìm lỗi (`24`), Trắc nghiệm (`18`), Không dùng gợi ý (`10`), Hoàn thành dưới 8 phút (`8`). `≥ 85`: 3 sao; `60–84`: 2 sao; `< 60`: 1 sao.

### 2.3. `Assets/Scripts/Lab/CircuitMath.cs` & `Assets/Scripts/Lab/BatteryItem.cs` (cập nhật)
- **`CircuitMath`**: Thêm overload `Solve(sourceVolts, lampResistanceOhms, rheostatOhms, closed, ratedLampVolts)` và `CalculateRawCurrent(sourceVolts, lampResistanceOhms, rheostatOhms)` cùng `CalculateLampBrightness(..., ratedCurrentAmps)`. Overload 3 tham số cũ giữ nguyên kiểm tra `VoltmeterMaxScaleVolts` để bảo toàn `CircuitMathTests`.
- **`BatteryItem` & `LabDeviceKind`**: Thêm `LabDeviceKind.Blackboard = 8`; mở rộng giới hạn điện áp cấu hình của `BatteryItem.Configure` lên `LessonParams.MaxBatteryVolts` (`9,0 V`).

---

## 3. Thay đổi về Bảng mạch & Tương tác

- **`Assets/Scripts/Lab/LabBenchController.cs`**:
  - Tạo bổ sung `Slot_Voltmeter_Source` (đo `U nguồn` trên bảng mạch) và `Slot_Lamp` (cho phép tháo/lắp bóng đèn ở mạch hỏng 4) ngay trong `Awake()` nếu scene chưa có sẵn.
  - Kết nối `Lesson25Simulation` (`Lesson`), phát event `EvaluationUpdated`.
  - Chặn lắp Ampe kế / Vôn kế ngược cực ở các chặng đo bình thường; cho phép tồn tại ở Chặng 3 để học sinh tự sửa.
  - Thêm `ApplyLessonParameters(LessonParams)` và `ApplyFaultPreset(FaultCircuitPreset)`.
- **`Assets/Scripts/Lab/MeterNeedle3D.cs`**:
  - Thêm `SetMaxScale(float)` cập nhật thang đo động.
  - Cập nhật `SetValue(rawValue, reversedPolarity, overScale)`: kim lệch ngược (`zeroAngleDeg + 18°`) và hiện `"NGƯỢC"` khi ngược cực; hiện `"QUÁ THANG"` khi vượt thang.
- **`Assets/Scripts/Interaction/InteractableObject.cs`**:
  - Thêm `IsReversedPolarity`, `SetReversedPolarity`, `TogglePolarity`, và gợi ý `[R]` / bảng đen trong `RefreshPrompt()`.
- **`Assets/Scripts/Interaction/PlayerInteractor.cs`**:
  - Thêm phím **`R`** xoay chiều cực khi đang cầm hoặc khi trỏ vào Ampe kế / Vôn kế lúc `K` mở.
  - Ghi nhận kiểm kê 5 loại thiết bị ở Cảnh 1 khi trỏ tới; phát event `BlackboardInteracted` khi bấm `E` hoặc click bảng đen.
- **`Assets/Scripts/Player/FirstPersonController.cs`**:
  - Thêm phím **`Tab`** bật/tắt khóa con trỏ chuột để bấm UI, và kiểm tra `EventSystem.current.IsPointerOverGameObject()` để không khóa nhầm con trỏ khi click nút giao diện.

---

## 4. Thay đổi về Giao diện (UI)

- **`Assets/Scripts/UI/LessonHUDController.cs`** (mới):
  - Panel bên phải: tên cảnh, hướng dẫn cô giáo, trạng thái hợp lệ/cảnh báo vượt định mức, nút **Ghi số đo**, nút **Gợi ý** (3 mức), nút **Tham số**, cụm nút **Xác nhận đã sửa / Bỏ qua** (Chặng 3), **Bảng 25.1** (6 ô) & **Bảng 25.2** (4 ô) cập nhật header động và cho phép bấm từng ô để xem lại **Lời giải**.
  - **Khung Lời giải** (`SolutionCard`) hiển thị 3 dòng.
  - **Modal Overlay** cho Cảnh 0 (Vào lớp), Cảnh 2 (Cấu hình tham số + kiểm tra hợp lệ + Khôi phục mặc định), Cảnh 6 (3 câu trắc nghiệm), Cảnh 7 (Tổng điểm, sao, 2 nhận xét, xem lời giải từng bước, Chơi lại).
  - Phím **`N`** nhảy chặng phục vụ demo.
- **`Assets/Scripts/UI/CrosshairHUD.cs`** (cập nhật):
  - Tự khởi tạo `LessonHUDController` trên `HUDCanvas` trong `Start()` để hoạt động ngay với `LabLesson25.unity`.

---

## 5. Kiểm thử (`Assets/Tests/`)

- **`Assets/Tests/Lesson25SimulationTests.cs`** (mới):
  - `ParameterChange_R15Ohms_UpdatesCurrentAndQuizValues`: kiểm tra đổi `R = 15 Ω` cho `1,5 V → 0,10 A` và cập nhật đáp án trắc nghiệm.
  - `ParameterValidation_RejectsNonIncreasingBatteries_AndOutOfRangeR`: kiểm tra từ chối pin không tăng dần và `R` ngoài `6–24 Ω`.
  - `OverScale_BlocksRecordingWithReason`: kiểm tra báo quá thang đo và chặn ghi.
  - `FullFlow_Stages0To7_Records10Cells_Fixes4Faults_Answers3Quiz_Scores100`: kiểm tra trọn luồng Cảnh 0 → 7 đạt `100/100` điểm, `3` sao.
- **Kết quả chạy EditMode (`Bai25.Tests`)**: **14/14 tests Passed** (`BoardGeometryTests`: 2/2, `CircuitMathTests`: 8/8, `Lesson25SimulationTests`: 4/4).

---

## 6. Thiết lập Font tiếng Việt & nâng Unity lên `6000.6.7f1`

- **`Assets/Editor/VietnameseFontSetup.cs`** (mới):
  - Thêm menu **Tools → Setup Vietnamese Font** và **Tools → Verify Vietnamese Font** (kèm `VerifyBatch()` trả exit code `2` nếu thiếu glyph).
  - Chép `NotoSans-Regular.ttf` vào `Assets/Fonts/` (Git LFS), tạo `Assets/Fonts/NotoSans-Regular SDF.asset` (SDFAA `1024×1024`, `Dynamic`) và nạp sẵn 241 ký tự (toàn bộ bảng chữ cái tiếng Việt hoa/thường + ký hiệu `Ω ² · → × • – — ≈ ≥ ≤ °`).
  - Đăng ký `NotoSans-Regular SDF` vào `m_fallbackFontAssets` trong `Assets/TextMesh Pro/Resources/TMP Settings.asset` và đặt `m_ClearDynamicDataOnBuild = false` để không mất glyph khi build WebGL.
- **`Assets/Scripts/UI/LessonHUDController.cs`** (cập nhật):
  - Qua kiểm tra `VerifyBatch()`, phát hiện 4 ký hiệu `✓`, `✗`, `★`, `☆` không có glyph ở cả `LiberationSans SDF` lẫn `NotoSans-Regular SDF` → thay bằng `[Đúng]`, `[Chưa đúng]`, và `{score.Stars}/3 sao`.
- **Phiên bản Unity & Packages**:
  - Nâng `ProjectSettings/ProjectVersion.txt` từ `6000.6.4f1` lên `6000.6.7f1 (b22767f04f04)` cùng `Packages/manifest.json` và `Packages/packages-lock.json`.
- **Kết quả kiểm tra font (`VietnameseFontSetup.VerifyBatch` trên `6000.6.7f1`)**: `ExitCode: 0` — đủ glyph cho toàn bộ `241/241` ký tự (`0` glyph thiếu).

---

## 7. Chặn kẹt game ở Cảnh 2 & cải thiện luồng học tập

- **`Assets/Scripts/Lab/LessonContracts.cs`** (cập nhật):
  - `LessonParams.Validate`: bổ sung kiểm tra `U[i] ≤ VoltmeterMaxVolts` và `U[i] / R ≤ AmmeterMaxAmps` cho **cả 3 mức pin**, báo lỗi đỏ rõ ràng và gợi ý đổi sang thang `15 V` / `3 A` để tránh kẹt ở Chặng 2.
  - Bổ sung `DiagnosisOptions` / `CorrectDiagnosisIndex` cho `FaultCircuitPreset`, và `ElapsedSeconds` / `HintCount` cho `LessonScoreBreakdown`.
- **`Assets/Scripts/Lab/Lesson25Simulation.cs`** (cập nhật):
  - `MarkEquipmentInspected`: chỉ đếm khi đang ở `LessonStage.InspectEquipment`, phát event `EquipmentInspected` để cập nhật `1/5..5/5`.
  - `CommitCurrentMeasurement(..., autoAdvance)`: hỗ trợ dừng chờ nút **Tiếp tục → Chặng 2** (`IsStage1PendingAdvance`, `ConfirmAdvanceToStage2()`) để người chơi kịp đọc lời giải cuối Chặng 1.
  - `AnswerFaultDiagnosis`: kiểm tra chẩn đoán lỗi ở Chặng 3.
  - `RegisterHintUsed(int level)`: mức 1 miễn phí; mức 2 và 3 trừ `3` điểm/lần (tối đa `10` điểm).
  - Mở rộng ngân hàng trắc nghiệm từ **3 lên 6 câu** động, bốc ngẫu nhiên 3 câu và xáo trộn thứ tự đáp án khi `ResetAll` / `Replay`.
  - Thêm `Replay(bool keepParams)`: bỏ qua Cảnh 0 & 1 (vào thẳng Chặng 1 hoặc Cảnh 2).
- **`Assets/Scripts/UI/LessonHUDController.cs`** (cập nhật):
  - Cảnh 2: hiển thị dòng **I dự kiến (`I = U / R`)** cho cả 3 mức pin (tô đỏ nếu vượt thang ampe kế).
  - Cảnh 4: sửa mô tả thành *"Đo 8 ô còn lại (4 ô Bảng 25.1 + 4 ô Bảng 25.2), tổng 10/10"*.
  - Cảnh 3: thêm nút **Tiếp tục → Chặng 2** kèm lời giải tổng kết `I tại A(1) = I tại A(2)`.
  - Cảnh 5: thêm cụm 3 nút chẩn đoán *"Theo em lỗi là gì?"* cho từng mạch hỏng.
  - Cảnh 7: hiện chi tiết từng mục điểm, **thời gian (`mm:ss`)**, **số lần dùng gợi ý**, và 2 nút **Chơi lại (giữ tham số)** / **Đổi tham số**.
- **`Assets/Tests/Lesson25SimulationTests.cs`** (cập nhật):
  - Thay test cũ bằng `Stage2Validation_RejectsParamsExceedingAmmeterOrVoltmeterScale`, thêm `Stage1_DeferredAdvance_HintScoring_AndReplayModes` và `FaultDiagnosis_AcceptsCorrectChoice`.

---

## 8. Nâng cấp đồ họa – Giai đoạn 1 (Phòng học, nhánh `codex/graphics-upgrade`, commit `ec72e70`)

Không thay đổi logic game, chỉ nâng cấp vật liệu, texture và chi tiết môi trường phòng học:
- **`Assets/Editor/Stage1ClassroomUpgrader.cs`** (mới): Menu `Tools/Apply Stage 1 Classroom Graphics`, sinh 8 texture nén (`≤ 1024×1024`, ~551 KB) tại `Assets/Textures/Graphics/`: `Tex_Wood_Warm`, `Tex_Wall_Soft`, `Tex_Floor_Warm`, `Tex_Floor_Normal`, `Tex_Table_Normal`, `Tex_Poster_25_1`, `Tex_Poster_25_2`, `Tex_ClockFace`.
- **Material & Phòng học**: Thêm 6 material (`Mat_AccentRed`, `Mat_CeilingTube`, `Mat_ClockFace`, `Mat_Poster_25_1`, `Mat_Poster_25_2`, `Mat_WindowSky`); cập nhật các material phòng hiện có; bổ sung `Room/Stage1_ClassroomDetails` vào `Assets/Scenes/LabLesson25.unity` (len chân tường, khung cửa, cửa sổ phát sáng trời, 3 đèn tuýp trần, 2 poster Hình 25.1 & 25.2 tiếng Việt, đồng hồ treo tường, hộp dụng cụ, ổ cắm).
- **Post-processing nhẹ**: `Assets/Settings/LabVolumeProfile.asset` dùng `Tonemapping (Neutral)`, `ColorAdjustments`, `Vignette (0.14)` — không dùng Bloom/DoF/SSAO.
- **`CREDITS.md`** (mới): Ghi nguồn giấy phép OFL-1.1 cho Noto Sans và asset procedural tự sinh bằng code.

---

## 9. Nâng cấp đồ họa – Giai đoạn 2 (Phản hồi thị giác ở bàn thí nghiệm)

Không thay đổi logic mạch, quy tắc lắp, tính điểm hay máy trạng thái 8 cảnh; chỉ bổ sung lớp hiển thị và các thuộc tính/sự kiện chỉ đọc tối thiểu:
- **`Assets/Scripts/Lab/MeterNeedle3D.cs`** (cập nhật): Thêm chuyển động lò xo giảm chấn (`stiffness = 140`, `damping = 13.5`) cho kim đồng hồ và rung nhẹ khi `QUÁ THANG`. Giá trị đọc/ghi vẫn dùng giá trị chính xác từ `CircuitMath`.
- **`Assets/Scripts/Visuals/LabVisualEffects.cs`** (mới):
  - Quầng sáng billboard trên bóng đèn tỉ lệ độ sáng chưa làm tròn (tắt hẳn khi `brightness ≤ 0.001`).
  - Pad sáng xanh/đỏ tại các ô lắp khi đang cầm dụng cụ.
  - Mũi tên 3D nhấp nhô chỉ ô cần lắp ở Chặng 1.
  - Chớp đỏ nhẹ ~`0,3 s` trên dụng cụ khi bị từ chối thao tác.
  - Hiệu ứng nhấn nảy nhẹ (punch scale) khi bật/tắt công tắc `K` hoặc xoay cực `[R]`.
  - Dây nối dương màu đỏ / âm màu đen có độ võng nhẹ.
  - Pulse phát sáng nhẹ khi trỏ tới dụng cụ ở Cảnh 1 (kiểm kê).
- **Sự kiện/thuộc tính chỉ đọc tối thiểu**:
  - `Assets/Scripts/Lab/LabBenchController.cs`: thêm `LampBulbTransform`, `BatterySlotTransform`, `FirstAmmeterSlotTransform`, `SecondAmmeterSlotTransform`, `AllSlotTransforms`, `DoesSlotAccept(kind, slot)` (tái sử dụng trong `TryPlaceEquipment`).
  - `Assets/Scripts/Interaction/PlayerInteractor.cs`: thêm `HoveredObject`, `HeldDeviceChanged`, `ErrorFeedbackTriggered`, `DevicePunched`.
  - `Assets/Scripts/UI/CrosshairHUD.cs`: tự gắn và khởi tạo `LabVisualEffects` trên `LabBenchController` khi chạy.

---

## 10. Nâng cấp đồ họa – Giai đoạn 3 (Giao diện HUD bảng phấn)

Không thay đổi logic bài học, tính điểm hay máy trạng thái 8 cảnh; chỉ nâng cấp giao diện trong `Assets/Scripts/UI/LessonHUDController.cs`:
- **Phong cách bảng phấn**: tự sinh bằng code sprite bo góc 9-slice nền xanh đậm + viền gỗ (`_boardSprite`, `_cardSprite`, `_btnSprite`), chữ trắng phấn/vàng phấn, màu ngữ nghĩa rõ ràng (đỏ = lỗi, xanh lá = đúng, vàng = cảnh báo).
- **Panel phải gọn hơn**: thu còn **24% chiều rộng** (`x = 0.75..0.99`), thêm nút & phím **`H`** để thu gọn/mở rộng và nhớ trạng thái bằng `PlayerPrefs` (`Bai25_HudCollapsed`).
- **Biểu tượng bước & thanh tiến độ**:
  - 3 bước (`Kiểm kê`, `Đo 10 ô`, `Tìm lỗi`) dùng badge/vòng tròn sinh bằng code (không dùng glyph `✓` bị thiếu trong font TMP).
  - Thanh tiến độ hiển thị `"Kiểm kê: x/5 dụng cụ"` ở Cảnh 1 và `"Đã ghi x/10 ô"` ở Chặng 1–2.
- **Popup & Khung lời giải**: đồng bộ phong cách bảng phấn bo góc + viền gỗ cho Cảnh 0, 2, 6, 7 và `SolutionCard`.

---

## 11. Tái cấu trúc module (không đổi logic game)

Tách hai file lớn nhất trong runtime thành các module ngắn, rõ trách nhiệm, bỏ các comment hiển nhiên:
- **Từ `Lesson25Simulation.cs` (`888 → 496` dòng)**:
  - `Assets/Scripts/Lab/LessonPresets.cs` (`258` dòng): 4 mạch hỏng và ngân hàng 6 câu trắc nghiệm + xáo trộn.
  - `Assets/Scripts/Lab/LessonScoring.cs` (`82` dòng): tính điểm và tạo lời giải 3 dòng cho từng ô.
  - `Assets/Scripts/Lab/Lesson25Simulation.cs` (`496` dòng): máy trạng thái 8 cảnh, `EvaluateBoard`, `EvaluateVoltmeterEligibility`, `EvaluateAmmeterEligibility`.
- **Từ `LessonHUDController.cs` (`1.139 → 496` dòng)**:
  - `Assets/Scripts/UI/ChalkboardStyle.cs` (`198` dòng): bảng màu, sinh sprite 9-slice/badge bằng code, helper dựng UI.
  - `Assets/Scripts/UI/LessonReportTables.cs` (`107` dòng): Bảng 25.1 và Bảng 25.2.
  - `Assets/Scripts/UI/LessonModals.cs` (`268` dòng): popup Cảnh 0, 2, 6, 7 và popup nhiệm vụ nhanh.
  - `Assets/Scripts/UI/LessonHUDController.cs` (`496` dòng): điều phối panel phải, phím `H`/`N`, thanh tiến độ, chẩn đoán lỗi và gắn sự kiện.
- **Kiểm tra**: Unity `6000.6.7f1` biên dịch sạch (`ExitCode: 0`), `Bai25.Tests` đạt **16/16 Passed**.

---

## 12. Hoàn thiện các mục làm được trong phần 5 (`ISSUES.md`)

- **`Assets/Editor/SceneBuilder.cs`**: thêm hộp thoại xác nhận `EditorUtility.DisplayDialog` trước khi ghi đè `LabLesson25.unity` (bỏ qua khi chạy batchmode).
- **`Assets/Scripts/Lab/Lesson25Simulation.cs`**: thêm `CommitWithStudentReading(...)` kiểm tra sai số số đọc học sinh nhập (`±0,02 A` cho dòng điện, `±0,1 V` cho hiệu điện thế) trước khi ghi bảng; giữ nguyên `CommitCurrentMeasurement(...)` cũ.
- **`Assets/Scripts/UI/LessonHUDController.cs`**: thêm ô nhập **Số đọc** ở Chặng 1–2 (hỗ trợ cả dấu `,` và `.`), hiện phản hồi đúng/sai ngay dưới thanh tiến độ; hiển thị gợi ý vào `_statusText` khi ô nhập đang mở.
- **`Assets/Scripts/UI/LessonModals.cs` + `Assets/Resources/Posters/`**: chép 2 ảnh sơ đồ `Tex_Poster_25_1.png` và `Tex_Poster_25_2.png` (~18,7 KB) vào `Resources/Posters/` để nạp được cả trên WebGL, hiển thị trực tiếp trong popup Kết quả (Cảnh 7).
- **`Assets/Tests/Lesson25SimulationTests.cs`**: thêm test `CommitWithStudentReading_ValidatesToleranceAndRecords`.

---

## 13. Cài Web Build Support & Build WebGL mới (`6000.6.7f1`)

- Cài module **Web Build Support (`webgl`)** cho Unity `6000.6.7f1` qua Unity Hub CLI (`All Tasks Completed Successfully`).
- Chạy `Bai25.Editor.WebBuildConfigurator.BuildWebGl` xuất bản mới ra `Builds/WebGL`:
  - Kết quả: **`Succeeded`**, **`0` lỗi**.
  - Cấu hình: WebGL2, `Compression Disabled`, `Code Optimization: Disk Size`.
  - Tổng dung lượng: **`35,10 MB`** (`WebGL.wasm` `21,16 MB`, `WebGL.data` `13,63 MB`, `WebGL.framework.js` `0,27 MB`, `WebGL.loader.js` `0,02 MB`, `index.html` `0,01 MB`).
- Cập nhật trạng thái `[x]` tương ứng trong `ISSUES.md`.

---

## 14. Nâng cấp ánh sáng, đổ bóng, hậu kỳ ACES & âm thanh procedural (Giai đoạn 4)

- **`Assets/Scripts/Audio/LabAudioFeedback.cs`** (mới): tự tổng hợp âm thanh bằng `AudioClip.Create` (click công tắc/xoay cực, chuông ghi ô/chuyển cảnh, âm cảnh báo lỗi), phím **`M`** tắt/bật tiếng; tự khởi tạo trong `CrosshairHUD.Start()`.
- **`Assets/Scripts/Visuals/LabVisualEffects.cs`** (sửa lỗi): lưu & khôi phục `_EmissionColor` gốc ở `UpdateInspectPulse()` khi rời vật hoặc rời Cảnh 1; căn mũi tên 3D theo `targetSlot.up` của bảng nghiêng 16°.
- **`Assets/Editor/Stage4LightingAndPolishUpgrader.cs`** (mới) + **`Assets/Editor/WebBuildConfigurator.cs`**:
  - Sửa lỗi `Assets/Settings/LabVolumeProfile.asset` trước đây lưu 3 sub-asset rỗng `{fileID: 0}` → gắn đúng qua `AssetDatabase.AddObjectToAsset` (`Tonemapping ACES`, `ColorAdjustments`, `Bloom` ngưỡng `1.15` nhẹ, `Vignette 0.16`).
  - Nâng cấp `Web High` (`PC_RPAsset`): `HDR On`, `4 shadow cascades`, `SoftShadowQuality = High (2)`, `2048` main shadow + `1024` additional light shadows (`Web Low` vẫn nhẹ `HDR Off`, `2 cascades`, `1024`).
  - Thêm `Stage4_LightingRig` vào `LabLesson25.unity`: Directional key light ấm (`42°`), `BenchKeySpot` đổ bóng mềm xuống bảng mạch, `WindowCoolFill` tạo tương phản ấm/lạnh, `BenchReflectionProbe` (box projection `256`), `AmbientMode.Trilight`, tinh chỉnh PBR kim loại/gỗ/mặt bàn và bật đổ bóng cho thiết bị trên `LabTable`.
- **`AGENTS.md`**: đồng bộ phiên bản `6000.6.7f1` và sơ đồ thư mục `Assets/Scripts/{Lab,Interaction,Player,UI,Visuals,Audio}/`.
