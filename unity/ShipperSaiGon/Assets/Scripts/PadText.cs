// Câu hướng dẫn khi chơi bằng cảm ứng: câu gốc (nhắc phím) -> (tiếng Việt, tiếng Anh). Không dùng Lang.T ở đây (Lang.T gọi vào đây).
using System.Collections.Generic;

namespace Shipper
{
    public static class PadText
    {
        static readonly Dictionary<string, (string vi, string en)> map = new Dictionary<string, (string, string)>
        {
            ["Kéo món đồ tới chỗ mới, thả vô thùng để cất · Tab, phím hướng: nhích"] = ("Kéo món đồ tới chỗ mới, thả vô thùng để cất", "Drag furniture to a new spot, or into the box to put it away"),
            ["Thả ra để đặt · X: cất vô thùng · Esc: để lại chỗ cũ"] = ("Thả ngón tay ra để đặt", "Let go to put it down"),
            ["Chạm bất kỳ đâu (hoặc E) để quăng câu. Đi chỗ khác là thu cần. Phím B: xem sổ cá."] = ("Chạm chỗ trống hoặc nút CÂU để quăng câu. Đi chỗ khác là thu cần.", "Tap anywhere or the CAST button to cast. Walk away to reel in."),
            ["Chạm bất kỳ đâu để quăng câu · B: sổ cá"] = ("Chạm chỗ trống hoặc nút CÂU để quăng câu", "Tap anywhere or the CAST button to cast"),
            ["Space: thả gạch xuống cho khớp lớp dưới"] = ("Chạm: thả gạch xuống cho khớp lớp dưới", "Tap: drop the bricks to line up with the layer below"),
            ["Mũi tên: chạy · SPACE: chộp · ENTER: rải lúa nhử gà. Nó xổng là đi tong 500 ngàn!"] = ("Cần lái: chạy · SPACE: chộp · ENTER: rải lúa nhử gà. Nó xổng là đi tong 500 ngàn!", "Stick: run · SPACE: pounce · ENTER: scatter rice to lure it. If it escapes, that's 500k gone!"),
            ["Mũi tên hoặc WASD: bấm khi mũi tên rơi đúng vạch"] = ("Bấm nút mũi tên khi nó rơi đúng vạch", "Tap the arrow buttons as they reach the line"),
            ["Gắn lên xe, bấm H nghe thử. Đổi rồi thì tháo ra gắn vô thoải mái ở quầy này."] = ("Gắn lên xe, bấm nút Còi nghe thử. Đổi rồi thì tháo ra gắn vô thoải mái ở quầy này.", "Fits on your bike, tap Horn to hear it. Once traded, swap it at this counter whenever you like."),
            ["Space: chọn hướng"] = ("Chạm: chọn hướng", "Tap: pick direction"),
            ["Space: chọn lực, vạch xanh là vừa"] = ("Chạm: chọn lực, vạch xanh là vừa", "Tap: pick power, green is just right"),
            ["Mũi tên hoặc chuột: nhắm · Space hoặc click: phóng"] = ("Chạm vào bong bóng để phóng", "Tap a balloon to throw"),
            ["Đưa vợt: mũi tên · giữ Space (hoặc chuột): nhúng · thả: nhấc lên"] = ("Đè ngón tay: nhúng vợt · nhấc tay: vớt lên", "Hold: dip the scoop · let go: lift it"),
            ["Đưa qua lại để nhắm, giữ Space cho vòng đi xa, thả ra là ném"] = ("Đè lên bàn để nhắm, đè càng lâu vòng đi càng xa, nhấc tay là ném", "Press on the table to aim, hold longer to throw farther, let go to toss"),
            ["Kéo cành cắm vô bình, chạm bình để đổi màu, hoặc ← → chọn, Space cắm, ↓ gỡ"] = ("Kéo cành cắm vô bình, chạm vô bình để đổi màu", "Drag stems into the vase, tap the vase to change it"),
            ["Kéo bông cắm vô giỏ, chạm giỏ để đổi màu, hoặc ← → chọn, Space cắm, ↓ gỡ"] = ("Kéo bông cắm vô giỏ, chạm giỏ để đổi màu", "Drag flowers into the basket, tap the basket to change its color"),
            ["Kéo từng món đặt lên đất, chạm chậu để đổi màu, hoặc ← → chọn, Space đặt, ↓ gỡ"] = ("Kéo từng món đặt lên đất, chạm chậu để đổi màu", "Drag pieces onto the soil, tap the pot to change its color"),
            ["Kéo từng món đặt lên bánh, chạm bánh để đổi màu, hoặc ← → chọn, Space đặt, ↓ gỡ"] = ("Kéo từng món đặt lên bánh, chạm bánh để đổi màu", "Drag pieces onto the cake, tap the cake to change its color"),
            ["Kéo từng món đặt lên mâm, chạm mâm để đổi màu, hoặc ← → chọn, Space đặt, ↓ gỡ"] = ("Kéo từng món đặt lên mâm, chạm mâm để đổi màu", "Drag pieces onto the tray, tap the tray to change its color"),
            ["Kéo từng món treo lên cây, chạm cây để đổi màu, hoặc ← → chọn, Space treo, ↓ gỡ"] = ("Kéo từng món treo lên cây, chạm cây để đổi màu", "Drag pieces onto the tree, tap the tree to change its color"),
            ["Kéo từng món đặt lên cát, chạm khay để đổi màu, hoặc ← → chọn, Space đặt, ↓ gỡ"] = ("Kéo từng món đặt lên cát, chạm khay để đổi màu", "Drag pieces onto the sand, tap the tray to change its color"),
            ["Kéo từng miếng dán lên giấy, chạm giấy để đổi màu, hoặc ← → chọn, Space dán, ↓ gỡ"] = ("Kéo từng miếng dán lên giấy, chạm giấy để đổi màu", "Drag pieces onto the paper, tap the paper to change its color"),
            ["Kéo từng món gắn lên bảng, chạm bảng để đổi màu, hoặc ← → chọn, Space gắn, ↓ gỡ"] = ("Kéo từng món gắn lên bảng, chạm bảng để đổi màu", "Drag pieces onto the sign, tap the sign to change its color"),
            ["Kéo từng món đặt lên bàn, chạm bàn để đổi màu, hoặc ← → chọn, Space đặt, ↓ gỡ"] = ("Kéo từng món đặt lên bàn, chạm bàn để đổi màu", "Drag dishes onto the table, tap the table to change its color"),
            ["Kéo từng món vô đúng chỗ có bóng mờ, hoặc ← → chọn, Space treo"] = ("Kéo từng món vô đúng chỗ có bóng mờ", "Drag each piece to its outline"),
            ["← →: chọn phần · Space: lật, gắp ra"] = ("Chạm vô phần thịt để lật, chạm lần nữa để gắp ra", "Tap a portion to flip it, tap again to serve"),
            ["← →: chọn · Space: lấy bông, đổi giấy · ↓: rút bớt một bông · Enter: cột nơ"] = ("Chạm xô: lấy bông · chạm giấy: đổi giấy · chạm bó bông: rút bớt một bông", "Tap a bucket: add a flower · tap paper: change it · tap the bouquet: remove one"),
            ["Mũi tên, chuột: rê máy · Enter: kêu nhìn máy · Space: chụp"] = ("Kéo ngón tay để rê máy, đợi mọi người nhìn máy rồi chụp", "Drag to move the camera, shoot when everyone looks"),
            ["Giữ chuột hoặc Space: hát · rê lên xuống theo nốt"] = ("Đè tay: hát · kéo lên xuống theo nốt · nhấc tay: lấy hơi", "Hold: sing · drag up and down to follow the notes · lift: breathe"),
            ["Space: đứng dậy"] = ("Chạm màn hình: đứng dậy", "Tap: get up"),
            ["Mũi tên, giữ chuột: chạy tới vòng tròn · Space: nhảy đập"] = ("Cần bên trái: chạy tới vòng tròn · banh tới thì bấm Đập", "Left stick: run to the ring · tap Smash as the ball lands"),
            ["← →, chuột: đưa dao · Space: cắt"] = ("Kéo ngón tay qua lại để đưa dao, canh vừa rồi bấm Cắt", "Drag to move the knife, then tap Cut"),
            ["Đè Space: hạ que xuống gần lửa · thả ra: nhấc lên"] = ("Đè ngón tay: hạ que xuống gần lửa · nhấc tay: đưa lên", "Hold to lower the stick · let go to raise it"),
            ["← →: đi qua lại · Space: đập"] = ("Bấm mũi tên để đi, tới chỗ thì bấm Đập", "Use the arrows to walk, then tap Smash"),
            ["Space: bấm máy"] = ("Bấm Chụp lúc nào cũng được", "Tap Shoot whenever you like"),
            ["Nằm yên. Còng bò tới sát mặt thì bấm Space để thổi."] = ("Nằm yên. Còng bò tới sát mặt thì bấm Thổi.", "Lie still. When a crab gets right up to your face, tap Blow."),
            ["Kéo lá phiếu vô ô của món đó, hoặc bấm 1, 2, 3"] = ("Kéo lá phiếu vô ô của món đó", "Drag each ballot to its dish"),
            ["Gió lùa! Bấm Space lúc ngọn đèn chao mạnh nhất"] = ("Gió lùa! Chạm lúc ngọn đèn chao mạnh nhất", "Wind! Tap when the flame leans the most"),
            ["← → (hoặc chuột): rọi đèn, giữ ánh sáng trên con ma"] = ("Đè và kéo ngón tay để rọi đèn, giữ ánh sáng trên con ma", "Drag to aim the light, keep it on the ghost"),
            ["Mũi tên: nhắm · giữ Space: xịt. Dập đám to trước!"] = ("Cần lái: nhắm · giữ SPACE: xịt. Dập đám to trước!", "Stick: aim · hold SPACE: spray. Big fires first!"),
            ["Đã dựng xe. Đi bộ bằng phím hướng; lại gần xe bấm F để lên lại"] = ("Đã dựng xe. Lại gần xe bấm nút Lên xe để chạy tiếp", "Bike parked. Go near it and tap Get on to ride again"),
            ["Xe đang dựng chỗ khác, đi bộ lại gần xe (chấm xanh trên bản đồ) rồi bấm F"] = ("Xe đang dựng chỗ khác, đi bộ lại gần xe (chấm xanh trên bản đồ) rồi bấm Lên xe", "Your bike is parked elsewhere, walk to it (green dot on the map) and tap Get on"),
            ["F: lên xe"] = ("Lên xe", "Get on"),
            [" · B: về hàng của tiệm"] = ("", ""),
            [" · bấm đồ (hoặc B) để bán"] = (" · chạm vào đồ để bán", " · tap an item to sell"),
            [" (Tab: vạch đỏ trên bản đồ)"] = (" (vạch đỏ trên bản đồ)", " (red line on the map)"),
            ["Click (hoặc mũi tên + Space) để bỏ vô nồi"] = ("Chạm để bỏ vô nồi", "Tap to put in the pot"),
            ["Click (hoặc Space) khi kim vào ô xanh"] = ("Chạm khi kim vào ô xanh", "Tap when the needle is in the green"),
            ["Bấm R để đổi cả bảng đơn mới (mỗi ngày 1 lần). Thắng gấp đổ ít hơn 15%."] = ("Nút Đổi đơn: đổi cả bảng đơn mới (mỗi ngày 1 lần). Thắng gấp đổ ít hơn 15%.", "Reroll button: swap the whole order board (once a day). Hard braking spills 15% less."),
            [" vật phẩm. Trong ca bấm Q để mở nhanh."] = (" vật phẩm.", " items."),
            [": Enter lần nữa"] = (": bấm lần nữa", ": tap again"),
            ["Bấm lần nữa để xoá bản lưu"] = ("Bấm lần nữa để xoá bản lưu", "Tap again to erase your save"),
            ["W A S D / mũi tên: lái xe · Space: thắng gấp"] = ("Cần lái bên trái: chạy xe · nút THẮNG: thắng gấp", "Stick on the left: ride · BRAKE button: hard brake"),
            ["Click đơn hoặc 1 2 3: nhận đơn · Tab: điện thoại, bản đồ nhỏ"] = ("Chạm vào đơn để nhận · nút Máy: điện thoại, bản đồ nhỏ", "Tap an order to accept it · Phone button: phone and minimap"),
            ["Dừng gần quán thấy mũi tên vàng: Enter, E hoặc click mũi tên để vào quán, cây xăng · chạy xe vào cửa nhà là về phòng · Q: túi đồ · H: còi · F: xuống xe đi bộ / lên lại xe (xe dựng chỗ nào nằm yên chỗ đó, có chấm xanh trên bản đồ) · Esc/P: tạm dừng"] =
                ("Dừng gần quán thấy mũi tên vàng: bấm nút VÀO để vào quán, cây xăng · chạy xe vào cửa nhà là về phòng · Xuống xe để đi bộ (xe dựng chỗ nào nằm yên chỗ đó, có chấm xanh trên bản đồ)",
                 "Stop near a shop and a yellow arrow appears: tap GO IN for shops and gas stations · ride into your front door to go to your room · Get off to walk (the bike stays where you park it, shown as a green dot on the map)"),
            ["Cấp cao nhất là 6. Cấp 4: bấm R đổi bảng đơn mỗi ngày một lần. Cấp 5, 6: có đơn VIP, giao đạt 5 sao thì tiền ship nhân đôi."] = ("Cấp cao nhất là 6. Cấp 4: nút Đổi đơn, mỗi ngày một lần. Cấp 5, 6: có đơn VIP, giao đạt 5 sao thì tiền ship nhân đôi.", "The max level is 6. Level 4: the Reroll button swaps the order board once a day. Levels 5 and 6: VIP orders, where a 5-star delivery doubles the pay."),
            ["Bán đồ: vô tiệm nào cũng được, bấm đồ trong khung túi (hoặc B). Món tự nấu bán đủ giá, nấu ngon thì giá còn cao hơn; đồ khác bán lại 80%."] = ("Bán đồ: vô tiệm nào cũng được, chạm vào đồ trong khung túi. Món tự nấu bán đủ giá, nấu ngon thì giá còn cao hơn; đồ khác bán lại 80%.", "Selling: go into any shop and tap an item in the bag panel. Home-cooked dishes sell at full value, tasty ones fetch more; other items resell at 80%."),
            ["Đoán tính người ta qua câu nói rồi chọn 1-4 (hoặc mũi tên + Enter). Đừng dùng một chiêu hai lần liền!"] = ("Đoán tính người ta qua câu nói rồi chạm một câu. Đừng dùng một chiêu hai lần liền!", "Read the person's personality from what they say, then tap a line. Don't use the same trick twice in a row!"),
            ["Bấm SPACE đúng lúc chữ chạm vạch · chữ to là nhịp nhấn"] = ("Chạm đúng lúc chữ chạm vạch · chữ to là nhịp nhấn", "Tap right when the word hits the line · big words are the beats"),
            ["Xăng tụt dần: dừng ở cây xăng (chấm đỏ trên bản đồ) rồi bấm nút Vào."] = ("Xăng tụt dần: dừng ở cây xăng (chấm đỏ trên bản đồ) rồi bấm nút VÀO.", "Gas runs down: stop at a gas station (red dot on the map) and tap GO IN."),
            ["H: bấm còi nhẹ một cái · dừng sát bên: tập ké"] = ("Còi: bấm nhẹ một cái · dừng sát bên: tập ké", "Horn: a light honk · stop beside them: join in"),
            ["Dừng coi một lát · hoặc bấm H đúng nhịp trống 3 lần"] = ("Dừng coi một lát · hoặc bấm Còi đúng nhịp trống 3 lần", "Stop and watch · or tap Horn on the drum beat 3 times"),
            [", quen đủ 5 người và có sẵn 15 vé hội chợ. Bản lưu thật không bị đụng tới, chơi xong bấm Esc rồi Về menu chính."] = (", quen đủ 5 người và có sẵn 15 vé hội chợ. Bản lưu thật không bị đụng tới, chơi xong bấm nút tạm dừng rồi Về menu chính.", ", knowing all 5 friends, with 15 fair tickets. Your real save is not touched. When you're done, tap pause and choose Main menu."),
            ["Quăng câu... phao chìm thì bấm E (hoặc click) để giật"] = ("Quăng câu... phao chìm thì chạm để giật", "Cast the line... when the float sinks, tap to strike"),
            ["Space: xé một túi (35k)"] = ("Xé một túi (35k)", "Open one bag (35k)"),
            ["← → luân phiên để bước · đứng yên cho tim hạ · gặp vật chắn bấm SPACE bước qua"] = ("Bấm hai nút mũi tên luân phiên để bước · đứng yên cho tim hạ · gặp vật chắn bấm SPACE bước qua", "Tap the two arrows in turn to step · stand still to calm your heart · SPACE to step over obstacles"),
            ["Đứng gần bấm E: xem ngày đóng trọ, đóng sớm được."] = ("Chạm vào: xem ngày đóng trọ, đóng sớm được.", "Tap it: see when rent is due and pay early."),
            ["Click đơn mới để nhận"] = ("Chạm đơn mới để nhận", "Tap a new order to accept"),
            ["Đơn mới hiện ở cột bên phải. Click vào đơn để nhận."] = ("Đơn mới hiện ở cột bên phải. Chạm vào đơn để nhận.", "New orders show up in the right column. Tap an order to accept it."),
            ["Enter / Esc / B: đóng · đủ mỗi chỗ +100k, đủ sổ +300k"] = ("Đủ mỗi chỗ +100k, đủ sổ +300k", "Each spot complete +100k, whole book +300k"),
            ["Enter / Esc: đóng · loại mới +30k, đủ bộ +300k"] = ("Loại mới +30k, đủ bộ +300k", "New kind +30k, full set +300k"),
            ["Bấm hoặc Esc: quay lại"] = ("Chạm để quay lại", "Tap to go back"),
            [" · ←/→: lật trang · bấm ảnh: xem lớn · Esc: đóng"] = (" · chạm ảnh: xem lớn", " · tap a photo to enlarge"),
            ["Nghĩa trang: ma chui lên thì bấm E"] = ("Nghĩa trang: ma chui lên thì chạm mũi tên", "Graveyard: when a ghost pops up, tap the arrow"),
            ["Ma bay ngang màn hình: bấm E"] = ("Ma bay ngang màn hình: chạm mũi tên", "When a ghost flies across the screen, tap the arrow"),
            ["Có ma! Lại gần bấm E (hoặc chạm mũi tên) để chụp hình"] = ("Có ma! Lại gần rồi chạm mũi tên để chụp hình", "There's a ghost! Get close and tap the arrow to take a photo"),
            ["Ca đoàn ma đang tập hát. Ngồi xuống ghế mà nghe (E)"] = ("Ca đoàn ma đang tập hát. Ngồi xuống ghế mà nghe", "The ghost choir is rehearsing. Sit on a pew and listen"),
            ["Nhà nguyện vắng. Thắp đèn cầy ở bàn thờ, hoặc thử đánh đàn (E)"] = ("Nhà nguyện vắng. Thắp đèn cầy ở bàn thờ, hoặc thử đánh đàn", "The chapel is empty. Light a candle at the altar, or try the organ"),
            ["Mũi tên: đi · E / Enter: xem đồ, nói chuyện · đi ra cửa dưới để về"] = ("Cần lái: đi · nút bên phải: xem đồ, nói chuyện · đi ra cửa dưới để về", "Stick: walk · button on the right: look, talk · use the door at the bottom to leave"),
            ["↑ ↓ chạy thang · SPACE mở cửa giao cơm · có người bấm thang thì phải dừng"] = ("↑ ↓ chạy thang · nút Mở cửa: giao cơm · có người bấm thang thì phải dừng", "↑ ↓ move the elevator · Open: hand out lunch · stop when someone presses a button"),
            ["SPACE: ném khi kim nằm trong vùng xanh"] = ("Chạm: ném khi kim nằm trong vùng xanh", "Tap to throw when the needle is in the green zone"),
            ["Lên xuồng! Phím mũi tên để chèo, thấy đồ trôi thì chèo lại vớt. Về sát cầu ván để cập bờ."] = ("Lên xuồng! Cần lái để chèo, thấy đồ trôi thì chèo lại vớt. Về sát cầu ván để cập bờ.", "All aboard! Stick to row. If you see something floating, row over and fish it out. Come back to the boardwalk to dock."),
            ["Mở cầu vượt biển sang Phố Mới Sao Mai: tiền ship +45%. Bấm R để đổi cả bảng đơn mới (mỗi ngày 1 lần). Thắng gấp đổ ít hơn 15%."] = ("Mở cầu vượt biển sang Phố Mới Sao Mai: tiền ship +45%. Nút Đổi đơn: đổi cả bảng đơn mới (mỗi ngày 1 lần). Thắng gấp đổ ít hơn 15%.", "Opens the sea bridge to Sao Mai New Town: delivery pay +45%. The New orders button swaps the whole order list (once a day). Hard braking spills 15% less."),
            [". Dùng trong ca bằng phím Q."] = (". Dùng trong ca bằng nút Túi.", ". Use it on the job with the Bag button."),
            ["Cô dúi cho chai nước tăng lực (Q)."] = ("Cô dúi cho chai nước tăng lực, xem trong Túi.", "She slips you an energy drink. Check your Bag."),
            ["Mỗi khu có một đường đua, tìm lá cờ caro trên bản đồ điện thoại (Tab)"] = ("Mỗi khu có một đường đua, tìm lá cờ caro trên bản đồ trong Máy", "Every district has a race track, look for the checkered flag on your phone map"),
            ["Phím điều khiển xem trong Hướng dẫn ở menu."] = ("Cách điều khiển xem trong Hướng dẫn ở menu.", "See the controls under Help in the menu."),
            ["Enter hoặc phím số: chơi · Esc: quay lại (đang chơi cũng thoát được)"] = ("Chạm vào trò để chơi", "Tap a game to play it"),
            ["Space đúng lúc nốt chạm vạch"] = ("Chạm đúng lúc nốt chạm vạch", "Tap when the note hits the line"),
            ["Space: thả chồng gạch"] = ("Chạm: thả chồng gạch", "Tap: drop the bricks"),
            ["Space: chọn hướng, rồi chọn lực"] = ("Chạm: chọn hướng, rồi chọn lực", "Tap: pick direction, then power"),
            ["Mũi tên: nhắm · Space: phóng"] = ("Chạm vào bong bóng để phóng", "Tap a balloon to throw"),
            ["Mũi tên: đưa vợt · giữ Space: nhúng"] = ("Đè ngón tay: nhúng vợt · nhấc tay: vớt lên", "Hold: dip the scoop · let go: lift it"),
            ["↑ ↓: chạy thang · Space: mở cửa giao cơm"] = ("↑ ↓: chạy thang · Mở cửa: giao cơm", "↑ ↓: move the elevator · Open: hand out lunch"),
            ["Space: ném khi kim nằm trong vùng xanh"] = ("Chạm: ném khi kim nằm trong vùng xanh", "Tap to throw when the needle is in the green zone"),
            ["← → đổi tab"] = ("", ""), ["↑↓ chọn · Enter: mua"] = ("Chạm để mua", "Tap to buy"),
            ["Click vào đơn để nhận."] = ("Chạm vào đơn để nhận.", "Tap an order to accept it."),
        };

        public static string Fix(string key, string cur)
        {
            if (key == null) return cur;
            if (map.TryGetValue(key, out var w)) return !Pad.Arrows ? Lang.En ? w.en : w.vi
                : Lang.En ? w.en.Replace("Stick", "Arrows") : w.vi.Replace("Cần lái", "Mũi tên");
            if (key.IndexOf('(') >= 0) // "Tiếp tục (Enter)" -> "Tiếp tục"
            {
                cur = cur.Replace(" (Enter)", "").Replace(" (Esc)", "").Replace(" (Space)", "");
            }
            return cur;
        }
    }
}
