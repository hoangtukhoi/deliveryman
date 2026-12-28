# Art Bible — Shipper Sài Gòn

> Mọi asset trong game **phải** theo tài liệu này. Có asset nào không khớp thì sửa asset, không sửa luật.
> Muốn đổi luật thì đổi ở đây trước, rồi làm lại những asset bị ảnh hưởng.
> Cập nhật: 2026-12-14 (thêm mục 12: cảnh phóng to)

---

## 1. Phong cách tổng thể

- **Pixel art top-down**, kiểu 16-bit: pixel rõ ràng, viền tối, đổ bóng 3 tông, không có gradient mượt.
- **Không khí:** Sài Gòn ấm áp, đông đúc, hơi hỗn loạn nhưng dễ thương. Màu ấm, tường vàng, mái tôn, biển hiệu đỏ, cây xanh.
- **Đọc được là trên hết:** ở kích thước thật trên màn hình, người chơi phải nhận ra ngay đâu là xe mình, đâu là xe khác, đâu là chướng ngại vật.

---

## 2. Màn hình và tỉ lệ pixel

| Thông số | Giá trị |
|---|---|
| Độ phân giải logic | **640 × 360** |
| Phóng to khi hiển thị | **×3 → 1920 × 1080** (chỉ phóng theo bội số nguyên, lọc *nearest*) |
| Kích thước tile | **16 × 16 px** |
| Một làn đường | **2 tile = 32 px** |

Không bao giờ thu phóng pixel art theo tỉ lệ lẻ (×1.5, ×2.5…).

---

## 3. Góc nhìn

| Loại | Góc nhìn | Lý do |
|---|---|---|
| **Xe cộ** | **Nhìn thẳng từ trên xuống**, đầu xe hướng về **cạnh TRÊN** của ảnh | Engine xoay sprite theo hướng chạy, nên chỉ cần vẽ 1 hướng |
| **Người đi bộ** | Thẳng từ trên xuống (thấy đầu và vai) | Cũng xoay được như xe |
| **Nhà, quán, cây xăng** | **3/4 nhẹ**: thấy mái và một dải **mặt tiền quay về cạnh DƯỚI** (cao 24–32 px, thấy tầng trệt và ban công) | Nhận ra quán nào là quán nào nhờ mặt tiền và biển hiệu |
| **Cây** | Thẳng từ trên xuống (thấy tán cây) | |
| **Đường, vỉa hè, vạch kẻ** | Thẳng từ trên xuống, phẳng | |

---

## 4. Ánh sáng, bóng đổ, viền

- **Ánh sáng chiếu từ TRÊN-TRÁI.** Mặt quay lên trên hoặc sang trái sáng hơn, mặt dưới và phải tối hơn.
- **Không vẽ bóng đổ trong sprite.** Engine tự thêm bóng chung: một hình elip tối, lệch xuống-phải 2 px, độ mờ 35%. Nhờ vậy bóng của mọi thứ đều giống nhau.
- **Viền:** 1 px, dùng màu `outline` chung cho **mọi** sprite. Đường kẻ, vỉa hè và các tile mặt đất thì **không viền**.
- **Đổ bóng 3 tông** cho mỗi chất liệu: sáng / gốc / tối. Thêm tông thứ 4 nếu là kim loại hoặc kính.

---

## 5. Kích thước chuẩn (pixel ở ×1)

**Mốc chuẩn: xe máy shipper cao 32 px** (chốt 2026-12-11, đã so h24 / h32 / h48). Mọi asset khác tính tỉ lệ theo mốc này.
Xe cộ được **phóng to hơn tỉ lệ thật** so với đường để dễ nhìn. Xe máy rộng khoảng nửa làn đường (16 / 32 px), còn chỗ để len lỏi.

| Asset | Rộng × Dài (px) | Ghi chú |
|---|---|---|
| Xe máy (shipper và NPC) | **16 × 32** | Gồm cả người lái. Thùng hàng của shipper nằm sau yên. Canvas xuất 18 × 34 (thêm viền và lề 1 px) |
| Ô tô con | **28 × 52** | |
| Xe tải nhỏ | **32 × 68** | |
| Xe buýt | **36 × 116** | |
| Xe đạp, xe đẩy hàng rong | **14 × 26** | |
| Người đi bộ | **14 × 14** | Nhìn từ trên: đầu, vai, có thể có nón lá hoặc mũ |
| Con chó | **10 × 16** | |
| Nhà ống | rộng **48–64**, sâu **64–112** | Mặt tiền 24–32 px quay xuống dưới. Chuẩn: `art/final/buildings/tube-house-a/b.png` (2026-12-11) |
| Quán, cửa hàng | rộng **64–96**, sâu **64–112** (ngang nhà ống để dãy phố đều) | Mặt tiền có biển hiệu (biển không có chữ, xem mục 8) |
| Cây xanh | **~48 × 48** (cây non ~43) | Tán tròn, nhìn thẳng từ trên. Chuẩn: `art/final/props/tree-*.png` (2026-12-11) |
| Icon hàng hóa (trong game) | **16 × 16** | Trà sữa, hộp cơm, phở, bánh, thùng hàng… |
| Icon trên điện thoại (UI) | **32 × 32** | Cùng hình với icon 16 px nhưng chi tiết hơn |

---

## 6. Bảng màu

- Bảng màu chính nằm trong [palette.json](palette.json), 44 màu chia theo chất liệu (2026-12-11: thêm 3 tông hồng pastel cho biển quán trà sữa, tường hồng nhạt).
- **Mọi sprite sau khi xử lý đều bị ép về đúng bảng màu này.** Plugin làm việc này tự động.
- **Không đưa mã màu hex vào prompt tạo ảnh.** AI không làm theo mã màu; màu được ép lại ở khâu xử lý. Trong prompt chỉ tả màu bằng chữ: "teal jacket", "warm yellow wall".
- **Ban đêm:** không vẽ phiên bản đêm riêng. Engine phủ một lớp màu tím-xanh và thêm ánh đèn, như vậy vẫn giữ nguyên bảng màu.

### Màu thương hiệu trong game
- App giao hàng trong game là app hư cấu (tên tạm **"Giao Lẹ"**). Màu nhận diện: **xanh ngọc (teal)**, nhấn **cam**.
- ⚠️ **Không dùng màu nhận diện của app có thật**: xanh lá kiểu Grab, cam kiểu Shopee, vàng kiểu Be. Shipper NPC của "hãng khác" dùng **tím** hoặc **đỏ đô**.
- ⚠️ **Teal (`teal-dark`, `teal`, `teal-light`) chỉ dành cho shipper của người chơi** (xe, áo, thùng hàng) và giao diện app "Giao Lẹ".
  Xe NPC, người đi bộ, nhà cửa **không được có teal**, để người chơi luôn nhận ra xe mình ngay. Khi xử lý ảnh AI của những thứ đó:
  `python art/src/process_ai_sprite.py <raw> <out> --exclude teal-dark,teal,teal-light` (màu teal bị đẩy sang màu gần nhất khác, thường là `glass` / `blue`).

---

## 7. Chất liệu và màu đặc trưng Sài Gòn

| Thứ | Cách vẽ |
|---|---|
| Đường nhựa | Xám tối, có vài đốm sáng li ti. Có ổ gà (vũng tối) và vết vá |
| Vỉa hè | Gạch vuông màu đỏ gạch hoặc xám |
| Hẻm | Hẹp hơn, xi măng xám sáng, có dây điện chằng chịt (lớp phủ phía trên) |
| Nhà ống | Tường vàng, kem, xanh nhạt, hồng nhạt. Mái tôn xám-xanh hoặc mái ngói đỏ. Cửa sắt kéo |
| Quán | Bàn ghế nhựa đỏ, xanh dương thấp; dù hoặc mái che bạt sọc |
| Cây | Tán xanh đậm 3 tông |
| Dây điện | Lớp riêng nằm trên cùng, màu outline, mảnh 1 px |

---

## 8. Chữ và biển hiệu

- **Ảnh tạo bằng AI không được có chữ.** AI hay viết chữ sai hoặc vô nghĩa.
- Biển hiệu chỉ là **hình khối màu trơn**, có thể kèm biểu tượng đơn giản (ly trà sữa, tô phở).
- Chữ (tên quán, số nhà) được **engine vẽ đè lên** bằng font pixel **Fusion Pixel** (10 / 12 px, tiêu đề 24 px). Như vậy chữ luôn đúng tiếng Việt và dễ đổi tên. (2026-12-14: bỏ chữ mịn Be Vietnam Pro, người chơi thấy font pixel đẹp hơn; đổi lại bằng `PIXEL = False` trong `export_unity.py`.)

---

## 9. Quy trình làm asset

```
1. Tạo ảnh gốc (Gemini web hoặc vẽ bằng code)
2. Lưu vào art/raw/<loại>/<tên>_v1.png
3. Claude xử lý bằng plugin: tách nền → đưa về lưới pixel → ép bảng màu → viền → đúng kích thước
4. Kiểm tra: đặt cạnh asset chuẩn và ghép thử vào cảnh mẫu
5. Đạt thì lưu vào art/final/, không đạt thì tạo lại (không sửa tay)
```

### Asset chuẩn
- **Xe máy shipper** là asset chuẩn số 1, phải làm và duyệt **đầu tiên**.
- Mọi asset sau đều tạo bằng cách **đính kèm ảnh asset chuẩn** làm tham chiếu phong cách.
- Khi có thêm asset được duyệt (ô tô, nhà ống), chúng cũng thành tham chiếu cho các asset cùng loại.

### Nguồn của từng loại asset
| Loại | Nguồn |
|---|---|
| Xe cộ, người, nhà, quán, cây, icon hàng hóa | **AI (Gemini web)**, rồi xử lý bằng plugin |
| Tile đường, vỉa hè, vạch kẻ, ổ gà, dây điện, UI khung điện thoại | **Vẽ bằng code** (codeart2d), dùng cùng bảng màu |
| Chữ, số nhà, tên quán | Chữ mịn trong engine: **Be Vietnam Pro** Medium (chữ thường), Bold (tiêu đề) ở `art/fonts/` (OFL), vẽ ở độ nét màn hình. Cỡ chữ: `SMOOTH` trong `art/src/export_unity.py`. Riêng logo menu giữ **Fusion Pixel** 12px |

---

## 10. Animation

| Thông số | Giá trị |
|---|---|
| Tốc độ mặc định | **8 fps** (125 ms/frame). Hiệu ứng nhanh (va chạm, nước bắn) dùng 12 fps |
| Số frame | Lặp lại: 4 frame. Hành động: 3–6 frame. Hiệu ứng: 4 frame |
| Nguồn | Sprite sheet tạo bằng AI, **luôn đính kèm asset tĩnh đã duyệt** ([PROMPTS_ANIM.md](PROMPTS_ANIM.md)) |
| Tỉ lệ | Mọi frame của một asset dùng **cùng tỉ lệ thu nhỏ** với asset tĩnh, cùng **điểm gốc** (tâm của xe hoặc người) |
| Hướng | Chỉ vẽ một hướng (đầu hướng lên). Rẽ phải = lật gương frame rẽ trái |
| Thân và hiệu ứng | Tách riêng: sheet thân không có khói hay bụi; hiệu ứng là sheet riêng, ghép lúc chạy |
| Hiệu ứng mờ dần | Không dùng pixel bán trong suốt. Mờ dần = vỡ thành mảnh nhỏ và chấm pixel thưa dần |
| Engine tự làm | Xoay, nảy, rung, bóng, đèn xi nhan, mưa, ánh sáng đêm, rung màn hình |

---

## 11. Checklist duyệt một asset

- [ ] Đúng kích thước ở mục 5
- [ ] Đúng góc nhìn ở mục 3 (xe thì đầu xe hướng lên trên)
- [ ] Ánh sáng từ trên-trái
- [ ] Viền 1 px đúng màu `outline`, không có viền đứt
- [ ] Chỉ dùng màu trong bảng màu
- [ ] Không có bóng đổ, không có chữ, không có pixel bán trong suốt
- [ ] Đặt cạnh asset chuẩn, nhìn ở ×1 và ×3: trông như cùng một game
- [ ] Đọc rõ trên cả nền đường tối lẫn nền vỉa hè sáng

---

## 12. Cảnh phóng to: phòng trọ, Bãi Sông Lau, minigame (2026-12-14)

Tham khảo: Stardew Valley (2016), Moonlighter (2018), Graveyard Keeper (2018), Eastward (2021), Sea of Stars (2023), các game nông trại pixel trên di động.
Điểm chung làm chúng trông "thật" và mình từng làm sai:

| Luật | Cách làm trong game |
|---|---|
| **Một cỡ điểm cho cả cảnh** | Vẽ ở 1x rồi phóng **đúng 2 lần** (người `TopView.Person` x2, nền x2, đồ vật x2). Không trộn điểm 1 px với 2 px, 3 px |
| **Không dùng tranh AI làm cả nền** | Ảnh Gemini cả cảnh có hàng chục nghìn màu, lưới điểm lệch, tỉ lệ đồ vật sai: trông "giả". Nền dựng từ **tile 16 px vẽ bằng code** (cỏ dùng lại `tiles-park`), đúng bảng màu |
| **Đồ vật là sprite riêng** | Gemini vẽ sheet nền magenta, kèm ảnh sprite đã duyệt làm mẫu → `process_ai_sprite` (lưới, bảng màu, viền). Kích thước theo mục 5 (cây ~48, lán ~58, lốp ~24) |
| **Sắp theo chiều sâu** | Đồ vật và người vẽ theo chân từ trên xuống: đi sau cây thì tán che người |
| **Tỉ lệ người / đồ** | Như map phố: cây cao ~2,3 lần người, giường dài hơn người, ô ruộng 16 px ~ bề ngang người |
| **Cảnh sống** | Nước lấp lánh chớp tắt, lau sậy lay theo gió, ánh sáng ngày đêm phủ màu (không vẽ bản đêm riêng) |
| **Giao diện** | Bảng gỗ cam có khung nổi khối (sáng trên-trái, tối dưới-phải), ô lõm, nút có đáy dày. Trắng chỉ cho khung chat và bong bóng NPC |

Nguồn: `art/src/make_river_world.py` (nền + bố cục Bãi Sông Lau), `make_river_props.py` (đồ vật), `make_home_room_v2.py` (phòng trọ 1x, đồ đạc `room2-*`), `pixelize.py` (đưa ảnh AI về lưới điểm thật).
