# Vấn Tiên Ký · Máy chủ bản 95

Bản server Java chạy trên Linux với MySQL 8.0. Hồ sơ khởi động trong `deploy/linux/start.sh` bật bản đồ mới và chạy độc lập, không cần MongoDB, Socket.IO hay giao diện đồ họa. Server mặc định chỉ lắng nghe tại `127.0.0.1:14444` trên VPS. Máy khách hiện tại có thể dùng đường hầm SSH.

## 1. Chuẩn bị VPS

Các lệnh dưới đây dùng Ubuntu 24.04, tài khoản có `sudo` và một máy chủ MySQL mới. Không dùng `db/nso.sql` để cập nhật cơ sở dữ liệu đang có người chơi. Tệp này chỉ dành cho cơ sở dữ liệu trống. Hãy sao lưu riêng nếu bạn đã có dữ liệu.

```bash
sudo apt-get update
sudo apt-get install -y git openjdk-21-jdk-headless mysql-server ca-certificates openssl
sudo systemctl enable --now mysql
sudo useradd --system --user-group --no-create-home --home-dir /var/lib/vantienky --shell /usr/sbin/nologin vantienky
sudo install -d -o vantienky -g vantienky -m 750 /var/lib/vantienky
sudo install -d -o vantienky -g vantienky -m 755 /opt/van-tien-ky
sudo -u vantienky -H git clone --depth 1 --filter=blob:none --sparse https://github.com/katataka99/nro_mapple.git /opt/van-tien-ky
cd /opt/van-tien-ky
sudo -u vantienky -H git sparse-checkout set .mvn src Data db deploy
sudo -u vantienky -H java -version
sudo -u vantienky -H ./mvnw -B -ntp package
```

Cần JDK 21 và quyền tải Maven cùng thư viện trong lần build đầu. Nếu máy đã có nhiều JDK, kiểm tra `java -version` và `./mvnw -version` trước khi build. Bản chạy được tạo tại `target/Nso-jar-with-dependencies.jar`.

## 2. Tạo dữ liệu lần đầu

Chạy nguyên khối Bash sau từ thư mục `/opt/van-tien-ky`. Khối lệnh dừng nếu tên cơ sở dữ liệu, người dùng MySQL hoặc tệp cấu hình đã tồn tại. Nó tạo mật khẩu riêng trên VPS và không in mật khẩu ra màn hình. Nếu cài đặt bị gián đoạn, kiểm tra trạng thái trước khi tiếp tục. Không xóa dữ liệu hay chạy lại tệp SQL trên một hệ thống đang sử dụng.

```bash
(
  set -euo pipefail
  sudo test ! -e config.properties
  sudo mysql -e 'CREATE DATABASE nso CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci'
  sudo mysql --default-character-set=utf8mb4 nso < db/nso.sql
  dbpass=$(openssl rand -hex 32)
  sudo mysql <<SQL
CREATE USER 'vantienky'@'127.0.0.1' IDENTIFIED BY '$dbpass';
GRANT SELECT, INSERT, UPDATE, DELETE ON nso.* TO 'vantienky'@'127.0.0.1';
SQL
  sudo install -o vantienky -g vantienky -m 600 /dev/null config.properties
  { grep -v '^db\.password=' config.properties.example; printf 'db.password=%s\n' "$dbpass"; } | sudo -u vantienky tee config.properties >/dev/null
  unset dbpass
)
```

Trong cấu hình mặc định, MySQL chạy cục bộ trên cổng 3306. Các bảng người dùng và nhân vật bắt đầu trống. Kiểm tra trước khi cho phép đăng ký.

```bash
sudo mysql nso -e 'SELECT (SELECT COUNT(*) FROM users) AS accounts, (SELECT COUNT(*) FROM players) AS characters_created, (SELECT COUNT(*) FROM map) AS maps, (SELECT COUNT(*) FROM clazz) AS classes, (SELECT COUNT(*) FROM skill_template) AS templates, (SELECT COUNT(*) FROM skill) AS skill_levels;'
```

Kết quả mong đợi theo thứ tự là `0`, `0`, `200`, `30`, `1122`, `4760`. Bản khởi tạo gồm 68 bảng, 4 trigger và 1.464 vật phẩm. Biến `game.skill.version` phải là `95`.

## 3. Khởi động bằng systemd

```bash
sudo install -m 644 deploy/linux/van-tien-ky.service /etc/systemd/system/van-tien-ky.service
sudo systemctl daemon-reload
sudo systemctl enable --now van-tien-ky
sudo systemctl status van-tien-ky --no-pager
sudo journalctl -u van-tien-ky -n 30 --no-pager
sudo ss -ltnp 'sport = :14444'
```

Đợi dòng `Start server Success!` và xác nhận cổng 14444 đang lắng nghe. Nhật ký ứng dụng nằm trong `logs/nso.log`. Mặc định JVM được dùng tối đa 1.800 MB heap. Có thể chỉnh `NSO_HEAP` trong cấu hình dịch vụ. Tắt bằng `sudo systemctl stop van-tien-ky` để JVM chạy bước lưu dữ liệu.

## 4. Kết nối máy khách hiện tại

Trên máy chơi game, dùng địa chỉ SSH thực tế thay `USER@VPS`. Đảm bảo cổng 14444 trên máy chơi không bị server cục bộ chiếm. Không chạy `Start-NSO.cmd` trong chế độ kết nối VPS vì trình khởi động đó quản lý server Windows riêng.

```bash
ssh -N -o ExitOnForwardFailure=yes -L 127.0.0.1:14444:127.0.0.1:14444 USER@VPS
```

Giữ phiên SSH mở. Trên PC, mở `localrun/Player/ForestAdventure.exe` trong thư mục game đã cài trên Windows. Nếu chơi trên Android qua USB, bật gỡ lỗi USB, cho phép máy tính và chạy `adb -s SERIAL reverse tcp:14444 tcp:14444` trên máy đang mở đường hầm. Thay `SERIAL` bằng mã từ `adb devices`.

Cách này dành cho thử nghiệm riêng. Không cần mở MySQL hoặc cổng game ra Internet. Tệp APK, bộ cài PC, dữ liệu thật và `config.properties` không thuộc bộ cài server này.

## 5. Cập nhật mã nguồn

Sao lưu cơ sở dữ liệu và `config.properties` ở nơi riêng. Đối chiếu yêu cầu chuyển đổi dữ liệu của phiên bản đích trước khi nâng cấp. Đặt lịch bảo trì nếu đang có người chơi.

```bash
cd /opt/van-tien-ky
sudo -u vantienky -H git pull --ff-only
sudo -u vantienky -H ./mvnw -B -ntp package
sudo systemctl restart van-tien-ky
sudo journalctl -u van-tien-ky -n 30 --no-pager
```

Nếu đã từng dùng thông tin kết nối có trong bản cũ, hãy thu hồi hoặc thay thông tin đó trước khi triển khai. Các phiên bản Git cũ không phải nguồn dữ liệu cài đặt.
