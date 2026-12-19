# Pampam Web Server

**Web server portable untuk Windows** — satu folder berisi Nginx + PHP + MySQL + Control Center (GUI) yang bisa dijalankan, dipindah, dan di-copy ke komputer lain tanpa instalasi.

| | |
|---|---|
| **Aplikasi** | Pampam Control Center v1.0.1 |
| **Pembuat** | **Agus Wijiyanto** — aguswijiyanto.my.id |
| **Platform** | Windows 10 / 11 (64-bit) |
| **Ukuran paket** | ± 323 MB (MySQL 216 MB · PHP 99 MB · Nginx 7,8 MB) |
| **Bundled** | Nginx 1.31.8 · PHP 8.5.12 (TS, VC++ 2022 x64) · MySQL 26.10.0 Community (GPL) · Adminer |

---
## SC

<img width="570" height="410" alt="Cuplikan layar 2026-12-19 091704" src="https://github.com/user-attachments/assets/65d8758f-8def-4b5e-bd9c-1fedaf80e293" />

<img width="501" height="379" alt="Cuplikan layar 2026-12-19 091714" src="https://github.com/user-attachments/assets/161c19df-0c57-4d99-b230-cc949eeaa49c" />

<img width="1067" height="759" alt="Cuplikan layar 2026-12-19 091749" src="https://github.com/user-attachments/assets/7e106107-eb2d-45bb-8231-45572f1d2c2f" />

## Daftar Isi

1. [Tentang Pampam Web Server](#1-tentang-pampam-web-server)
2. [Struktur Folder](#2-struktur-folder)
3. [Persyaratan Sistem](#3-persyaratan-sistem)
4. [Instalasi & Menjalankan Pertama Kali](#4-instalasi--menjalankan-pertama-kali)
5. [Tutorial Penggunaan](#5-tutorial-penggunaan)
6. [Konfigurasi](#6-konfigurasi)
7. [Menaruh Project PHP](#7-menaruh-project-php)
8. [Mengelola Database MySQL](#8-mengelola-database-mysql)
9. [Backup, Restore & Memindahkan Stack](#9-backup-restore--memindahkan-stack)
10. [Cara Update Setiap Komponen](#10-cara-update-setiap-komponen)
11. [Troubleshooting](#11-troubleshooting)
12. [Catatan Versi Ringkas (Trimmed)](#12-catatan-versi-ringkas-trimmed)
13. [Syarat & Ketentuan](#13-syarat--ketentuan)
14. [Lisensi & Kredit](#14-lisensi--kredit)
15. [Kontak](#15-kontak)
16. [Publikasi ke GitHub](#16-publikasi-ke-github-repo-publik)

---

## 1. Tentang Pampam Web Server

Pampam Web Server adalah paket **portable** (tidak perlu installer) yang membungkus tiga service web klasik dalam satu folder, dijalankan lewat aplikasi desktop **Pampam Control Center** (`pampam.exe`):

- **Nginx** — web server + reverse proxy (default port **80**)
- **PHP FastCGI** — pemroses kode PHP (`php-cgi.exe`, default port **9000**)
- **MySQL** — database server InnoDB (default port **3306**)

### Fitur Control Center

- Start / Stop / Restart **semua service sekaligus** atau **satu per satu**
- Monitoring real-time: status, **PID**, **CPU**, **RAM**, **uptime**, dan status port tiap service (diperbarui setiap 1 detik)
- **Activity & Monitoring Log** dengan filter (All / System / Nginx / PHP / MySQL), auto-scroll, copy, dan clear
- Tombol cepat: **Open Web** (`http://localhost`), **DB Admin** (Adminer), buka **file konfigurasi** (nginx.conf / php.ini / my.ini) di Notepad, buka **folder** tiap komponen
- **Settings**: ubah port, auto-start service saat aplikasi dibuka, minimize to tray, stop service saat keluar
- **System tray**: aplikasi tetap jalan di background, klik ganda untuk membuka kembali
- **Auto-initialize**: kalau folder `mysql\data` kosong, database akan diinisialisasi otomatis saat pertama dijalankan
- **Auto-create folder kerja**: folder `nginx\logs` dan `nginx\temp` dibuat otomatis saat Nginx dijalankan, jadi paket tetap jalan walau folder runtime itu tidak ikut ter-copy/clone

### Halaman bawaan

| URL | Isi |
|---|---|
| `http://localhost/` | Dashboard Pampam (`index.php`) — status PHP, ekstensi, dan koneksi MySQL |
| `http://localhost/adminer.php` | **Adminer** — kelola database lewat browser |
| `http://localhost/phpinfo.php` | Informasi konfigurasi PHP |

---

## 2. Struktur Folder

```
pampam_web_server\
├─ pampam.exe              Aplikasi Control Center (butuh .NET Desktop Runtime 10)
├─ pampam.ini              Konfigurasi aplikasi (port, autostart, tray)
├─ pampam.ico              Ikon aplikasi
├─ readme.md               File ini
├─ .gitignore              Daftar file yang tidak di-commit ke Git (lihat bagian 16)
├─ src\                    Kode sumber Control Center (C# / .NET 10)
│  ├─ build.ps1            Script build → publish pampam.exe
│  ├─ test_stack.ps1       Script uji stack (nginx + php + mysql)
│  └─ pampam\              Project WPF (MainWindow.xaml, Services\, Models\)
├─ nginx\
│  ├─ nginx.exe
│  ├─ conf\nginx.conf      Konfigurasi web server
│  ├─ html\                ← DOCUMENT ROOT (taruh project PHP di sini)
│  │  ├─ index.php         Dashboard Pampam
│  │  ├─ adminer.php       Adminer
│  │  ├─ phpinfo.php
│  │  └─ index.html
│  ├─ logs\                access.log, error.log
│  └─ temp\
├─ php\
│  ├─ php-cgi.exe          Dipakai Nginx lewat FastCGI
│  ├─ php.exe              CLI (untuk artisan, composer, dsb.)
│  ├─ php.ini              Konfigurasi PHP
│  ├─ ext\                 Extension PHP
│  └─ php8ts.dll, *.dll
└─ mysql\
   ├─ bin\                 mysqld.exe, mysql.exe, mysqladmin.exe, mysqldump.exe, mysqlcheck.exe, mysqlimport.exe
   ├─ data\                ← DATA DATABASE (semua database ada di sini)
   ├─ lib\plugin\          Plugin MySQL
   ├─ share\               Charset + pesan error (english)
   └─ my.ini               Konfigurasi MySQL
```

> **Semua path di dalam `my.ini` bersifat relatif** (`basedir="."`, `datadir="./data"`), jadi folder ini aman dipindah ke drive atau komputer lain.

---

## 3. Persyaratan Sistem

**Wajib**

- Windows 10 atau Windows 11, **64-bit**
- **.NET Desktop Runtime 10 (x64)** — dibutuhkan `pampam.exe`
  Unduh: <https://dotnet.microsoft.com/download/dotnet/10.0> → pilih *.NET Desktop Runtime 10.0.x — Windows x64*
- **Microsoft Visual C++ Redistributable 2015–2022 (x64)** — dibutuhkan Nginx/PHP/MySQL
  Unduh: <https://aka.ms/vs/17/release/vc_redist.x64.exe>
- Ruang disk minimal ± 400 MB (bertambah sesuai besar database)
- Port **80, 9000, 3306** tidak dipakai aplikasi lain

**Disarankan**

- Prosesor 2 core, RAM 4 GB (MySQL memakai ± 64 MB buffer pool)
- Letakkan di path pendek tanpa karakter khusus, mis. `D:\WebServer\pampam_web_server`
- Jalankan sebagai user biasa (tidak wajib Administrator). Jika Windows Firewall bertanya, izinkan **Private network**.

**Cek cepat versi runtime yang sudah terpasang**

```powershell
dotnet --list-runtimes | findstr WindowsDesktop
```

Harus ada `Microsoft.WindowsDesktop.App 10.x`.

---

## 4. Instalasi & Menjalankan Pertama Kali

### 4.1 Instalasi

1. Copy seluruh folder `pampam_web_server` ke komputer/drive tujuan (boleh di-extract dari ZIP).
2. Pastikan tidak ada MySQL/Nginx/Apache lain yang sedang berjalan di port yang sama.
3. Klik ganda **`pampam.exe`**.
   - Jika muncul pesan butuh .NET / runtime tidak ditemukan → pasang **.NET Desktop Runtime 10 (x64)** lalu buka lagi.
   - Jika Windows Firewall muncul → **Allow access** (Private network).

### 4.2 Menjalankan service

1. Di jendela Pampam, klik **Start All**.
   - Urutan otomatis: **MySQL → PHP → Nginx**.
2. Tunggu sampai badge kanan atas berubah menjadi **`3 OF 3 ACTIVE`** (hijau).
3. Klik **Open Web** → browser membuka `http://localhost/` dan dashboard menampilkan **MySQL Connected**.
4. Untuk mengelola database, klik **DB Admin** → Adminer terbuka.
   - Server: `localhost` (atau `127.0.0.1`) · User: `root` · Password: **(kosong)** · Database: (kosongkan)

### 4.3 Menghentikan

- **Stop All** → mematikan Nginx, PHP, lalu MySQL dengan urutan yang benar.
- Menutup jendela (X) → aplikasi **minimize ke system tray** (default). Untuk benar-benar keluar: klik kanan ikon tray → **Exit Pampam**.
- Saat keluar, semua service otomatis dihentikan (opsi **Stop all services when Pampam exits** aktif secara default).

### 4.4 Ingin jalan otomatis saat Windows menyala?

1. Buat shortcut `pampam.exe` → tekan `Win + R` → ketik `shell:startup` → Enter → letakkan shortcut di folder tersebut.
2. Aktifkan **Auto-start all services on Pampam launch** di menu Settings agar service ikut naik.

---

## 5. Tutorial Penggunaan

### 5.1 Tampilan utama

| Bagian | Fungsi |
|---|---|
| **Header** | Status keseluruhan (`3 OF 3 ACTIVE` / `SERVICES STOPPED`), **STACK CPU** & **STACK RAM** total, tombol Settings, minimize, minimize-to-tray, maximize, close |
| **Start All / Stop All / Restart All** | Kontrol master ketiga service |
| **Kartu service** (Nginx / PHP / MySQL) | Status, tombol **Start/Stop** & **Restart** per service, **PID**, **PORT**, **CPU / RAM**, **UPTIME**, ikon roda gigi (buka file konfigurasi di Notepad), ikon folder (buka folder service) |
| **SERVICE PORTS** | Ringkasan port yang dipakai |
| **Quick access** | **Open Web** → `http://localhost`, **DB Admin** → `http://localhost/adminer.php` |
| **ACTIVITY & MONITORING LOG** | Log real-time; filter **All / System / Nginx / PHP / MySQL**, checkbox **Auto-scroll**, tombol **Clear** dan **Copy** |
| **Server Directory** | Folder kerja aplikasi (mis. `D:\WebServer\pampam_web_server\`) |

### 5.2 System tray

Klik kanan ikon Pampam di tray:

- **Open Pampam** — tampilkan jendela
- **Start All Services** / **Stop All Services**
- **Open Localhost** — buka browser
- **Exit Pampam** — keluar total (service dimatikan)

### 5.3 Settings

Klik ikon **⚙ Settings**, lalu:

| Opsi | Keterangan |
|---|---|
| Nginx Web Server Port | Port web server (default 80) |
| PHP FastCGI Port | Port PHP-CGI (default 9000) — **dipakai langsung** oleh `php-cgi.exe -b 127.0.0.1:<port>` |
| MySQL Database Port | Port MySQL (default 3306) |
| Auto-start all services on Pampam launch | Nyalakan semua service saat aplikasi dibuka |
| Minimize to system tray on close | Tombol X menyembunyikan ke tray |
| Stop all services when Pampam exits | Matikan service saat aplikasi ditutup |

> ⚠️ **Penting saat mengubah port.** Pengaturan port di Pampam hanya menyimpan angka + memeriksa ketersediaan port. Agar benar-benar berubah, sesuaikan juga file konfigurasi komponennya:
> - **Nginx** → ubah `listen 80;` di `nginx\conf\nginx.conf`
> - **PHP** → ubah `fastcgi_pass 127.0.0.1:9000;` di `nginx\conf\nginx.conf` agar sama dengan port PHP
> - **MySQL** → ubah `port=3306` di `mysql\my.ini`
>
> Setelah itu klik **Restart All**.

### 5.4 Melihat log

- Log aplikasi (start/stop/error) ada di panel **ACTIVITY & MONITORING LOG** (bisa di-copy untuk laporan bug).
- Log Nginx: `nginx\logs\error.log` dan `nginx\logs\access.log`.
- Log MySQL: `mysql\data\<NAMA-KOMPUTER>.err` (mis. `AGUS-HOME.err`).
- Log PHP: tampil di panel log dengan tag `PHP` (atau aktifkan `display_errors = On` di `php.ini` untuk error di halaman).

---

## 6. Konfigurasi

### 6.1 `pampam.ini`

```ini
# Pampam Control Center Configuration
[General]
NginxPort=80
PhpPort=9000
MysqlPort=3306
AutoStartServices=false
MinimizeToTray=true
StopServicesOnExit=true
```

### 6.2 `nginx\conf\nginx.conf` (ringkas)

```nginx
worker_processes  1;
events { worker_connections 1024; }

http {
    include       mime.types;
    default_type  application/octet-stream;
    sendfile      on;
    keepalive_timeout 65;

    server {
        listen       80;
        server_name  localhost;

        location / {
            root   html;                 # relatif terhadap folder nginx\
            index  index.php index.html index.htm;
            autoindex on;                # daftar file aktif
        }

        location ~ \.php$ {
            root           html;
            fastcgi_pass   127.0.0.1:9000;
            fastcgi_index  index.php;
            fastcgi_param  SCRIPT_FILENAME  $document_root$fastcgi_script_name;
            include        fastcgi_params;
        }
    }
}
```

Uji konfigurasi tanpa menjalankan service (dari folder `nginx`):

```powershell
cd nginx
.\nginx.exe -t
```

### 6.3 `php\php.ini` (nilai aktif saat ini)

| Direktif | Nilai | Keterangan |
|---|---|---|
| `extension_dir` | `ext` | relatif terhadap folder `php\` |
| `memory_limit` | `128M` | naikkan bila perlu (mis. `512M`) |
| `upload_max_filesize` | `2M` | naikkan untuk upload besar |
| `post_max_size` | `8M` | harus ≥ `upload_max_filesize` |
| `max_execution_time` | `30` | detik |
| `max_input_time` | `60` | detik |
| `display_errors` | `On` | **matikan (`Off`) untuk produksi** |
| `error_reporting` | `E_ALL` | |
| `default_charset` | `UTF-8` | |
| `short_open_tag` | `Off` | |

**Extension aktif:** `curl`, `fileinfo`, `gd`, `intl`, `mbstring`, `mysqli`, `openssl`, `pdo_mysql`, `pdo_sqlite`, `zip`.
Menambah extension: hapus tanda `;` pada baris `;extension=nama` di `php.ini`, pastikan `php\ext\php_nama.dll` ada, lalu **Restart PHP**.

### 6.4 `mysql\my.ini`

```ini
[mysqld]
port=3306
bind-address=127.0.0.1        # hanya menerima koneksi dari komputer sendiri
basedir="."
datadir="./data"
plugin_dir="./lib/plugin"
default_storage_engine=InnoDB
max_connections=100
character-set-server=utf8mb4
collation-server=utf8mb4_unicode_ci

skip-log-bin                  # binlog dimatikan (hemat disk)
innodb_redo_log_capacity=16M  # redo log 16 MB (default 100 MB)
innodb_buffer_pool_size=64M   # naikkan bila RAM cukup, mis. 256M
```

> ⚠️ Jangan hapus folder `mysql\data` atau file `ibdata1`, `mysql.ibd`, `undo_*`, `#innodb_redo` — itu isi database Anda.

---

## 7. Menaruh Project PHP

### 7.1 Cara paling mudah

Copy folder project ke **`nginx\html\`**, mis. `nginx\html\toko\`, lalu buka `http://localhost/toko/`.
Untuk mengganti dashboard sebagai halaman utama, ganti nama `nginx\html\index.php`.

### 7.2 Virtual host (domain lokal)

Contoh menambahkan `proyek.test` → `nginx\html\proyek`:

1. Tambahkan di **`C:\Windows\System32\drivers\etc\hosts`** (butuh Administrator):
   ```
   127.0.0.1   proyek.test
   ```
2. Tambahkan blok `server` baru di `nginx\conf\nginx.conf` **di dalam** `http { ... }`:
   ```nginx
   server {
       listen       80;
       server_name  proyek.test;
       root         html/proyek;
       index        index.php index.html;

       location / {
           try_files $uri $uri/ /index.php?$query_string;
       }

       location ~ \.php$ {
           fastcgi_pass   127.0.0.1:9000;
           fastcgi_index  index.php;
           fastcgi_param  SCRIPT_FILENAME  $document_root$fastcgi_script_name;
           include        fastcgi_params;
       }
   }
   ```
3. Uji dengan `nginx.exe -t`, lalu **Restart Nginx** (atau **Restart All**).

### 7.3 Laravel / framework lain

- Arahkan `root` ke folder `public` project, mis. `root html/proyek/public;`
- Pakai `try_files $uri $uri/ /index.php?$query_string;` seperti contoh di atas.
- Untuk `artisan`, `composer`, atau `php -S`, gunakan CLI: `php\php.exe artisan ...` (jalankan dari folder project).
- Pastikan ekstensi yang dibutuhkan framework aktif di `php.ini` (umumnya `mbstring`, `openssl`, `pdo_mysql`, `curl`, `fileinfo`, `zip` — semuanya sudah aktif).

---

## 8. Mengelola Database MySQL

### 8.1 Kredensial awal

| Item | Nilai |
|---|---|
| Host | `127.0.0.1` (hanya lokal) |
| Port | `3306` |
| User | `root` |
| Password | **kosong** (hasil `--initialize-insecure`) |
| Charset | `utf8mb4` / `utf8mb4_unicode_ci` |

### 8.2 Segera pasang password root (disarankan)

Dari folder `mysql`:

```powershell
cd mysql
.\bin\mysql.exe -u root -e "ALTER USER 'root'@'localhost' IDENTIFIED BY 'passwordAnda';"
```

Setelah itu jangan lupa perbarui kredensial di aplikasi Anda.

### 8.3 Lewat Adminer (browser)

Klik **DB Admin** di Pampam (atau buka `http://localhost/adminer.php`) → isi *Server* `127.0.0.1`, *Username* `root`, *Password* (kosong / password Anda) → **Login**.
Dari Adminer Anda bisa: membuat database, membuat/mengubah tabel, menjalankan SQL, import `.sql`, dan export.

### 8.4 Lewat CLI

```powershell
cd mysql

# masuk ke shell MySQL
.\bin\mysql.exe -u root

# buat database
.\bin\mysql.exe -u root -e "CREATE DATABASE toko CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;"

# import file .sql
.\bin\mysql.exe -u root toko < D:\backup\toko.sql

# export / backup
.\bin\mysqldump.exe -u root --databases toko > D:\backup\toko.sql

# backup semua database
.\bin\mysqldump.exe -u root --all-databases > D:\backup\semua.sql

# cek / perbaiki tabel
.\bin\mysqlcheck.exe -u root --all-databases

# matikan MySQL dengan rapi
.\bin\mysqladmin.exe -u root shutdown
```

### 8.5 Akses dari aplikasi (contoh)

```php
$pdo = new PDO('mysql:host=127.0.0.1;port=3306;dbname=toko;charset=utf8mb4', 'root', 'passwordAnda', [
    PDO::ATTR_ERRMODE => PDO::ERRMODE_EXCEPTION,
]);
```

`.env` Laravel: `DB_CONNECTION=mysql`, `DB_HOST=127.0.0.1`, `DB_PORT=3306`, `DB_DATABASE=toko`, `DB_USERNAME=root`, `DB_PASSWORD=passwordAnda`.

---

## 9. Backup, Restore & Memindahkan Stack

### 9.1 Backup

1. **Stop All** di Pampam (penting — jangan copy folder `data` saat MySQL jalan).
2. Copy folder **`mysql\data`** (cara paling aman & lengkap), **atau** gunakan `mysqldump` (lihat 8.4) untuk backup logis.
3. Simpan juga `nginx\html`, `nginx\conf\nginx.conf`, `php\php.ini`, `mysql\my.ini`, `pampam.ini`.

### 9.2 Restore

1. **Stop All**.
2. Timpa folder `mysql\data` dengan hasil backup (atau import file `.sql` lewat `mysql.exe`/Adminer).
3. **Start All**.

### 9.3 Memindahkan ke komputer lain / flashdisk

1. **Stop All** lalu **Exit Pampam**.
2. Copy **seluruh folder** `pampam_web_server` ke tujuan.
3. Di komputer baru: pastikan .NET Desktop Runtime 10 + VC++ 2015–2022 (x64) terpasang, lalu jalankan `pampam.exe` → **Start All**.

> Jangan menjalankan dua salinan stack dari folder yang sama secara bersamaan (port 80/3306 akan bentrok).

---

## 10. Cara Update Setiap Komponen

> **Aturan umum:** backup dulu seluruh folder → **Stop All** → ganti file → **Start All** → uji `http://localhost`. Update satu komponen per satu waktu, jangan sekaligus.

### 10.1 Cek versi terpasang

```powershell
.\nginx\nginx.exe -v
.\php\php.exe -v
.\mysql\bin\mysqld.exe --version
```

Versi juga tampil pada subjudul kartu service di jendela Pampam (`Port 80 • Reverse Proxy`, `Port 9000 • PHP 8.5.12`, `Port 3306 • MySQL 26.10`) — label ini bersifat statis sebagai informasi paket, jadi setelah update tetap cek versi sebenarnya dengan perintah di atas.

### 10.2 Update Nginx

1. Unduh **nginx/Windows** (stable) dari <https://nginx.org/en/download.html> → ekstrak `nginx-x.y.z.zip`.
2. **Stop Nginx** (atau **Stop All**).
3. Backup `nginx\conf\nginx.conf` dan folder `nginx\html`.
4. Copy **`nginx.exe`** baru ke `nginx\`, timpa yang lama.
5. Bandingkan file bawaan baru (`conf\nginx.conf`, `conf\mime.types`, `conf\fastcgi_params`) dengan milik Anda — **pertahankan `nginx.conf` Anda**, ambil perubahan penting (mis. direktif baru) secara manual.
6. Uji: `cd nginx` → `.\nginx.exe -t` → **Start Nginx**.
7. Cek `nginx\logs\error.log` bila gagal.

### 10.3 Update PHP

1. Unduh PHP 8.x untuk Windows dari <https://windows.php.net/download/> → pilih **Thread Safe (TS) x64** ZIP.
2. **Stop PHP** (atau **Stop All**).
3. Backup `php\php.ini` dan folder `php\ext`.
4. Copy file-file baru ke folder `php\`: `php-cgi.exe`, `php.exe`, `php8ts.dll`, semua `*.dll`, folder `ext\`, `dev\` (opsional).
5. **Pertahankan `php.ini` Anda.** Bandingkan dengan `php.ini-development` bawaan baru untuk melihat direktif baru/berubah, lalu sesuaikan.
6. Cek ekstensi yang Anda pakai masih ada di `php\ext\` dan barisnya tidak dikomentari.
7. **Start PHP** → buka `http://localhost/phpinfo.php` untuk memastikan versi & ekstensi benar.

### 10.4 Update MySQL

1. Unduh **MySQL Community Server** (Windows x64, **ZIP Archive**) dari <https://dev.mysql.com/downloads/mysql/>.
2. **Stop MySQL** (atau **Stop All**).
3. **Backup folder `mysql\data`** — downgrade tidak didukung, jadi backup wajib.
4. Backup `mysql\my.ini`.
5. Copy dari arsip baru: isi folder **`bin\`**, **`lib\`**, **`share\`** ke folder `mysql\` (timpa).
6. **Pertahankan `my.ini` dan `data\` Anda.**
7. Jalankan sekali untuk proses upgrade internal MySQL:
   ```powershell
   cd mysql
   .\bin\mysqld.exe --defaults-file=my.ini --console
   ```
   Perhatikan log sampai muncul `ready for connections`, lalu hentikan dengan `Ctrl + C` (atau `mysqladmin -u root shutdown`).
8. Cek log `mysql\data\<NAMA-KOMPUTER>.err` — pastikan tidak ada error upgrade.
9. **Start All** dan uji koneksi database.

**Setelah update MySQL, pangkas lagi file yang tidak perlu** (agar tetap ringkas):

| Hapus | Keterangan |
|---|---|
| `bin\*.pdb` | debug symbols (bisa > 600 MB) |
| `bin\*-debug.dll`, `lib\plugin\debug\` | build debug |
| `bin\*.lib`, `lib\*.lib` | linker library |
| `lib\mecab\` | kamus fulltext Jepang |
| plugin yang tidak dipakai (group_replication, rest_service, telemetry, authentication_kerberos/ldap/oci/webauthn, semisync, ha_example, dll) + DLL pendukungnya (krb5, gssapi, fido2, libsasl, libprotobuf, libmecab) | |
| `share\` bahasa selain `english`, `share\messages_to_*.txt` | |
| `docs\`, `include\` | header & dokumentasi |

> Yang **wajib dipertahankan**: `mysqld.exe`, `mysql.exe`, `mysqladmin.exe`, `mysqldump.exe`, `mysqlcheck.exe`, `mysqlimport.exe`, `libssl-3-x64.dll`, `libcrypto-3-x64.dll`, `libprotobuf-lite.dll`, `abseil_dll.dll`, `jemalloc.dll`, `lib\private\` (data ICU untuk collation/regexp), `share\english\` + `share\charsets\`. Folder `lib\plugin\` bersifat opsional — hanya dipakai bila fitur terkait (validate_password, keyring, thread_pool, dll) diaktifkan.

### 10.5 Update Adminer

1. Unduh satu file dari <https://www.adminer.org/> (`adminer-x.y.z.php`).
2. Ganti nama menjadi **`adminer.php`** dan timpa `nginx\html\adminer.php`.
3. Tidak perlu restart.

### 10.6 Update Pampam Control Center (`pampam.exe`)

**Dari source (disarankan untuk pengembang):**

```powershell
cd D:\WebServer\src
.\build.ps1
```

Script menjalankan `dotnet publish -c Release -r win-x64 --no-self-contained -p:PublishSingleFile=true` di folder `src\pampam` dan menyalin `pampam.exe` hasil build ke folder utama. Syarat build: **.NET SDK 10** terpasang.

**Manual:** timpa `pampam.exe` dengan versi baru (pastikan `pampam.ico` ada di folder yang sama bila ikon tray ingin tetap tampil).

### 10.7 Update dashboard (`index.php`)

Dashboard adalah halaman internal (`nginx\html\index.php`). Untuk menggantinya cukup timpa file tersebut — tidak perlu restart service.

---

## 11. Troubleshooting

| Gejala | Penyebab umum & solusi |
|---|---|
| `pampam.exe` tidak mau jalan / muncul pesan butuh runtime | **.NET Desktop Runtime 10 (x64)** belum terpasang → install dari <https://dotnet.microsoft.com/download/dotnet/10.0> |
| Pesan *"Port 80 is already in use by another application!"* | Port dipakai IIS / Skype / Apache / Nginx lain. Jalankan `netstat -ano \| findstr :80` lalu `tasklist \| findstr <PID>`, hentikan aplikasi itu, **atau** ubah port di `nginx.conf` **dan** `pampam.ini` |
| Nginx gagal start | Cek `nginx\logs\error.log`. Uji konfigurasi: `cd nginx` → `.\nginx.exe -t`. Kesalahan umum: titik koma hilang, kurung kurawal tidak seimbang, path `root` salah |
| Halaman **502 Bad Gateway** | PHP tidak jalan atau port salah. Pastikan PHP **Running** dan `fastcgi_pass 127.0.0.1:9000;` sama dengan port PHP |
| Halaman **403 Forbidden** / **404 Not Found** | `root` di `nginx.conf` salah, atau `index.php` tidak ada di folder tersebut |
| Halaman **putih kosong** | Error PHP tidak tampil. Cek `php.ini` → `display_errors = On`, `error_reporting = E_ALL`, lalu lihat log |
| MySQL gagal start | Lihat `mysql\data\<NAMA-KOMPUTER>.err`. Umumnya: port 3306 dipakai service MySQL lain (matikan lewat `services.msc`, mis. *MySQL80*), atau folder `data` rusak/hasil copy saat MySQL masih jalan |
| `Access denied for user 'root'@'localhost'` | Password root sudah pernah diubah → pakai `-p`, atau reset (lihat catatan di bawah) |
| Tidak bisa connect dari PHP (`SQLSTATE[HY000] [2002]`) | MySQL belum Running, atau host bukan `127.0.0.1` |
| `mysqld.exe` muncul **dua proses** di Task Manager | Normal pada MySQL 8.4+/26.x — satu proses induk + satu server |
| Ukuran `mysql\data` membesar terus | Binlog sudah dimatikan (`skip-log-bin`). Pertumbuhan berasal dari data/undo. Jalankan `mysqldump` + buat ulang database bila perlu |
| Firewall Windows minta izin | Izinkan untuk **Private network**; stack ini hanya bind ke `127.0.0.1` kecuali Nginx di port 80 |
| Perubahan `my.ini`/`php.ini`/`nginx.conf` tidak berefek | Service belum di-restart → klik **Restart** pada service terkait |
| Setelah `git clone`: Nginx gagal start, log berisi `CreateFile() "...\nginx/logs/error.log" failed` atau `CreateDirectory() "...\temp/client_body_temp" failed` | Hanya terjadi pada build lama (sebelum v1.0.1). Sejak **v1.0.1** `pampam.exe` membuat `nginx\logs` & `nginx\temp` otomatis → cukup **Start** Nginx lagi. Kalau masih error, buat manual kedua folder itu (atau sertakan `.gitkeep`, lihat bagian 16.2) |
| Setelah `git clone`: MySQL langsung siap tanpa error | Normal — `pampam.exe` menjalankan `mysqld --initialize-insecure` otomatis saat pertama start, membuat database kosong dengan `root@localhost` tanpa password |

**Reset password root (lupa password):** stop MySQL, jalankan sementara
`.\bin\mysqld.exe --defaults-file=my.ini --console --skip-grant-tables`, buka jendela lain dan jalankan
`.\bin\mysql.exe -u root -e "FLUSH PRIVILEGES; ALTER USER 'root'@'localhost' IDENTIFIED BY 'passwordBaru';"`, lalu hentikan dan start normal.

**Mencari siapa yang memakai port:**

```powershell
netstat -ano | findstr :3306
tasklist /FI "PID eq <PID>"
```

---

## 12. Catatan Versi Ringkas (Trimmed)

Paket ini sudah **dipangkas** dari ± 1,7 GB menjadi ± 323 MB. Yang dihapus dan dampaknya:

| Dihapus | Dampak |
|---|---|
| Debug symbols (`*.pdb`), build debug plugin, linker library (`*.lib`) | Tidak ada — hanya untuk debugging/compile |
| Tools MySQL yang jarang dipakai (`myisamchk`, `mysqlbinlog`, `mysqlslap`, `perror`, `ibd2sdi`, `innochecksum`, `mysql_secure_installation`, `mysqlshow`) | Tidak ada untuk pemakaian normal. Tersisa: `mysqld`, `mysql`, `mysqladmin`, `mysqldump`, `mysqlcheck`, `mysqlimport` |
| Kamus `lib\mecab\` | Parser fulltext **MeCab (bahasa Jepang)** tidak tersedia |
| Plugin replikasi (`group_replication`, `semisync_*`), `component_mysql_rest_service`, telemetry | Tidak bisa memakai replikasi / REST service / telemetry |
| Plugin autentikasi kerberos, LDAP, OCI, WebAuthn + DLL pendukungnya | Login MySQL hanya lewat password lokal (`caching_sha2_password`) |
| Pesan error 25 bahasa lain | Pesan error MySQL **hanya bahasa Inggris** |
| `docs\`, `include\` | Tidak ada header C untuk kompilasi program klien |

**Pengaturan hemat disk yang aktif:** `skip-log-bin` (binlog nonaktif → **tidak ada point-in-time recovery**, andalkan `mysqldump`), `innodb_redo_log_capacity=16M`, `innodb_buffer_pool_size=64M`.

**Fitur yang tetap berfungsi normal:** InnoDB, utf8mb4 + collation, `REGEXP`, view, stored procedure, trigger, event, user & grant, backup/restore (`mysqldump`), Adminer.

> ℹ️ **Kompatibilitas autentikasi:** MySQL 26.10 hanya memakai `caching_sha2_password`. Plugin lama `mysql_native_password` sudah tidak didukung (percobaan `INSTALL PLUGIN mysql_native_password` gagal: *Can't find symbol '_mysql_plugin_interface_version_'*). Aplikasi/klien lama yang belum mendukung `caching_sha2_password` perlu di-update driver-nya (PHP `mysqli`/`pdo_mysql` 8.5 sudah mendukung penuh).

---

## 13. Syarat & Ketentuan

Dengan mengunduh, menyalin, atau menggunakan **Pampam Web Server** ("Perangkat Lunak"), Anda dianggap telah membaca dan menyetujui ketentuan berikut.

### 13.1 Lisensi penggunaan

1. Perangkat Lunak ini dibuat dan dimiliki oleh **Agus Wijiyanto**.
2. Anda **boleh** menggunakan, menyalin, dan mendistribusikan Perangkat Lunak ini secara **gratis**, baik untuk keperluan pribadi, pendidikan, maupun komersial.
3. Anda **boleh** memodifikasi konfigurasi dan isi folder sesuai kebutuhan.
4. Anda **tidak boleh** menghapus atau menyembunyikan keterangan pembuat (nama dan alamat kontak) dari Perangkat Lunak ini, serta tidak boleh mengklaim Perangkat Lunak ini sebagai karya sendiri.
5. Perangkat Lunak ini **tidak boleh** dijual sebagai produk tunggal (mis. dijual sebagai paket instalasi berbayar) tanpa izin tertulis dari pembuat.
6. Komponen pihak ketiga di dalamnya (**Nginx, PHP, MySQL, Adminer**) tetap tunduk pada lisensi masing-masing (lihat bagian 14) dan **tidak** diubah lisensinya oleh ketentuan ini.

### 13.2 Penggunaan yang diizinkan

Perangkat Lunak boleh digunakan untuk pengembangan, pengujian, pembelajaran, hosting lokal, maupun produksi **dengan risiko dan tanggung jawab pengguna**.

### 13.3 Penggunaan yang dilarang

Anda dilarang menggunakan Perangkat Lunak ini untuk:

1. Aktivitas yang melanggar hukum, termasuk peretasan, penyebaran malware, penipuan, perjudian ilegal, dan pelanggaran hak kekayaan intelektual;
2. Menyimpan atau memproses data yang melanggar hukum atau tanpa izin pemilik data;
3. Mengeksploitasi kelemahan keamanan pada sistem milik pihak lain;
4. Menyediakan layanan publik tanpa pengamanan yang memadai (lihat 13.5).

### 13.4 Tanpa jaminan (as is)

1. Perangkat Lunak disediakan **"sebagaimana adanya" (as is)** tanpa jaminan apa pun, baik tersurat maupun tersirat, termasuk jaminan kelayakan jual, kesesuaian untuk tujuan tertentu, dan bebas dari cacat.
2. Pembuat **tidak menjamin** Perangkat Lunak bebas dari kesalahan (bug), aman dari serangan, atau cocok untuk beban produksi tertentu.
3. Pembuat tidak berkewajiban memberikan dukungan teknis, pembaruan, atau perbaikan.

### 13.5 Keamanan & tanggung jawab pengguna

1. Bawaan instalasi memakai **password root kosong** dan `display_errors = On` — **pengguna wajib** mengubah password root dan menonaktifkan `display_errors` sebelum dipakai di lingkungan produksi atau jaringan publik.
2. `adminer.php` dan `phpinfo.php` disertakan untuk kemudahan pengembangan. **Hapus atau lindungi** keduanya di lingkungan produksi.
3. MySQL hanya mendengarkan `127.0.0.1` (lokal). Jika Anda mengubahnya agar dapat diakses dari jaringan lain, seluruh risiko keamanan menjadi tanggung jawab Anda.
4. **Backup data adalah tanggung jawab pengguna.** Binlog dinonaktifkan, sehingga pemulihan ke titik waktu tertentu (point-in-time recovery) tidak tersedia.

### 13.6 Batasan tanggung jawab

1. Pembuat **tidak bertanggung jawab** atas kerusakan apa pun — termasuk kehilangan data, kehilangan keuntungan, kerusakan perangkat, atau gangguan layanan — yang timbul dari penggunaan atau ketidakmampuan menggunakan Perangkat Lunak.
2. Pengguna menanggung sendiri seluruh risiko penggunaan Perangkat Lunak.

### 13.7 Perubahan ketentuan

Pembuat dapat memperbarui ketentuan ini sewaktu-waktu. Versi terbaru berlaku sejak dituliskan dalam file ini. Penggunaan berkelanjutan setelah perubahan berarti Anda menyetujui ketentuan yang diperbarui.

### 13.8 Hukum yang berlaku

Ketentuan ini tunduk pada hukum yang berlaku di Republik Indonesia.

---

## 14. Lisensi & Kredit

| Komponen | Lisensi | Keterangan |
|---|---|---|
| **Pampam Control Center** | © Agus Wijiyanto | Aplikasi GUI WPF (.NET 10) |
| **Nginx** | BSD-2-Clause | <https://nginx.org/> (file lisensi tidak disertakan pada arsip Windows) |
| **PHP** | PHP License 3.01 | <https://www.php.net/> — `php/license.txt` |
| **MySQL Community Server** | GPLv2 | <https://dev.mysql.com/> — `mysql/LICENSE` |
| **Adminer** | Apache 2.0 / GPL 2 | <https://www.adminer.org/> |

Terima kasih kepada seluruh pengembang Nginx, PHP, MySQL, dan Adminer atas karya luar biasa mereka.

---

## 15. Kontak

**Agus Wijiyanto**
✉️ <wijiyan@gmail.com>

Saran, laporan bug, atau permintaan fitur silakan kirim ke alamat email di atas. Sertakan bila memungkinkan: versi komponen (dari jendela Pampam), langkah reproduksi, dan potongan **Activity Log** (tombol **Copy**).

---

## 16. Publikasi ke GitHub (Repo Publik)

Panduan mengunggah Pampam Web Server sebagai repositori **publik** di GitHub.

### 16.1 Checklist sebelum upload — wajib dibaca

| Jangan di-commit | Alasan |
|---|---|
| `mysql\data\` (± 106 MB) | berisi seluruh isi database **dan kunci privat TLS** (`ca-key.pem`, `server-key.pem`, `client-key.pem`, `private_key.pem`) — tidak boleh publik dan membuat repo bengkak |
| `nginx\logs\`, `nginx\temp\` | log & file sementara |
| `src\pampam\bin\`, `src\pampam\obj\` | hasil build .NET (bisa dibuat ulang dengan `src\build.ps1`) |
| `*.log`, `*.err`, `*.pem`, `*.key`, `.env`, `.vs\`, `Thumbs.db` | data sensitif / sampah OS & editor |
| Password atau kredensial di project Anda | ganti dengan placeholder sebelum di-commit |

Yang **aman dan dianjurkan** di-commit: `pampam.exe`, `pampam.ico`, `pampam.ini`, `readme.md`, `src\` (kode sumber C#), `nginx\conf\nginx.conf`, `nginx\html\`, `php\php.ini`, `mysql\my.ini`, serta folder biner komponen (`nginx\`, `php\`, `mysql\` **tanpa** `data`).

> **Semua yang di-ignore dibuat ulang otomatis** sehingga repo tetap jalan normal setelah di-clone: `pampam.exe` (v1.0.1) membuat folder `nginx\logs` & `nginx\temp` lalu menjalankan `mysqld --initialize-insecure` untuk membuat `mysql\data` baru (root@localhost, password kosong). **Sudah diuji**: clone dari daftar file yang di-commit (241 file, 217,4 MB) → `pampam.exe` dijalankan → ketiga folder dibuat sendiri → dashboard HTTP 200 `Connected` (MySQL 26.10.0, PHP 8.5.12).
>
> File `.gitignore` **sudah tersedia** di root paket — lihat [16.2](#162-file-gitignore).

### 16.2 File `.gitignore`

File **`.gitignore`** sudah dibuat di root paket (`D:\WebServer\pampam_web_server\.gitignore`) — Anda **tidak perlu** membuatnya lagi. Isinya:

```gitignore
# ============================================================================
#  Pampam Web Server — .gitignore
#  ---------------------------------------------------------------------------
#  Yang di-ignore di sini adalah file RUNTIME / RAHASIA / HASIL BUILD.
#  Semuanya dibuat ulang otomatis, jadi repo tetap jalan normal setelah
#  di-clone orang lain:
#    - mysql\data\   -> dibuat oleh `mysqld --initialize-insecure` (pampam.exe)
#    - nginx\logs\   -> dibuat oleh pampam.exe (sejak v1.0.1)
#    - nginx\temp\   -> dibuat oleh pampam.exe (sejak v1.0.1)
#    - src\...\bin & obj -> hasil `dotnet publish` (src\build.ps1)
# ============================================================================

# ---------------------------------------------------------------------------
# 1. DATABASE MYSQL — WAJIB di-ignore
#    Berisi seluruh data database + KUNCI PRIVAT TLS:
#    ca-key.pem, server-key.pem, client-key.pem, private_key.pem
#    Ukuran ± 104 MB. Jangan pernah di-commit ke repo publik.
# ---------------------------------------------------------------------------
mysql/data/
mysql/*.err
mysql/*.log

# ---------------------------------------------------------------------------
# 2. LOG & FILE SEMENTARA NGINX
#    Isi folder diabaikan, tapi .gitkeep dipertahankan supaya foldernya
#    tetap ikut ter-clone (Git tidak menyimpan folder kosong).
# ---------------------------------------------------------------------------
nginx/logs/*
!nginx/logs/.gitkeep
nginx/temp/*
!nginx/temp/.gitkeep

# Log / error di mana pun
*.log
*.err

# ---------------------------------------------------------------------------
# 3. HASIL BUILD .NET  (dibuat ulang: src\build.ps1  atau  dotnet publish)
# ---------------------------------------------------------------------------
src/**/bin/
src/**/obj/
.vs/
*.user
*.suo
*.pdb

# ---------------------------------------------------------------------------
# 4. SAMPAH OS / EDITOR
# ---------------------------------------------------------------------------
Thumbs.db
desktop.ini
.DS_Store
*.swp
*~
*.tmp
*.bak

# ---------------------------------------------------------------------------
# 5. RAHASIA
# ---------------------------------------------------------------------------
.env
.env.*
*.key
*.pfx
*.pem
```

**Arti tiap aturan & apa yang terjadi setelah orang lain `git clone`:**

| Di-ignore | Alasan | Setelah di-clone |
|---|---|---|
| `mysql/data/` | ± 104 MB; berisi seluruh database **dan kunci privat TLS** (`ca-key.pem`, `server-key.pem`, `client-key.pem`, `private_key.pem`) | Dibuat otomatis oleh `pampam.exe` lewat `mysqld --initialize-insecure` → database kosong, user `root@localhost` tanpa password (langsung disarankan pasang password, lihat 8.2) |
| `mysql/*.err`, `mysql/*.log`, `*.log`, `*.err` | file log/error runtime | Dibuat ulang saat service dijalankan |
| `nginx/logs/*` kecuali `.gitkeep` | `access.log`, `error.log`, `nginx.pid` | Folder tetap ada karena `.gitkeep`; isinya dibuat ulang saat Nginx jalan |
| `nginx/temp/*` kecuali `.gitkeep` | buffer upload & FastCGI | Folder tetap ada; subfolder `client_body_temp` dll. dibuat otomatis |
| `src/**/bin/`, `src/**/obj/`, `*.pdb` | hasil build .NET (± 2,6 MB) | Tidak diperlukan untuk menjalankan aplikasi; hanya perlu bila mau build ulang (`src\build.ps1`) |
| `.vs/`, `*.user`, `*.suo`, `Thumbs.db`, `desktop.ini`, `.DS_Store`, `*.swp`, `*~`, `*.tmp`, `*.bak` | sampah OS / editor | Tidak relevan |
| `.env`, `.env.*`, `*.key`, `*.pfx`, `*.pem` | rahasia / sertifikat | Isi sendiri bila suatu saat dibutuhkan |

> **Soal `.gitkeep`:** Git tidak menyimpan folder kosong, jadi file 0 byte `nginx\logs\.gitkeep` dan `nginx\temp\.gitkeep` sengaja **di-commit** agar kedua folder itu ikut ter-clone. Sejak **v1.0.1** `pampam.exe` juga membuat folder tersebut otomatis, jadi `.gitkeep` hanya berfungsi sebagai jaring pengaman.
>
> **Hasil nyata `git add -A` dengan aturan di atas: 241 file, 217,4 MB** (dari 577 file / 325,6 MB di folder kerja). Tidak ada satu pun file `mysql\data\`, `*.pem`, `*.log`, `*.pdb`, `src\pampam\bin\`, atau `src\pampam\obj\` yang ikut ter-commit. Uji clone dari daftar file tersebut → `pampam.exe` jalan normal → dashboard HTTP 200 `Connected`.


### 16.3 Langkah upload pertama kali

1. Buat repositori baru di <https://github.com/new>:
   - **Repository name:** `pampam-web-server`
   - **Visibility:** `Public`
   - **Jangan** centang *Add a README file* (karena `readme.md` sudah ada)
   - Klik **Create repository**
2. Buka **PowerShell** di folder paket, lalu jalankan:

```powershell
cd D:\WebServer\pampam_web_server

git init
git branch -M main
git config user.name  "Agus Wijiyanto"
git config user.email "wijiyan@gmail.com"

git add .
git status          # periksa: mysql/data, nginx/logs, bin, obj TIDAK boleh muncul
git commit -m "Pampam Web Server v1.0.1 - portable Nginx + PHP + MySQL untuk Windows"

git remote add origin https://github.com/<USERNAME>/pampam-web-server.git
git push -u origin main
```

3. Saat `git push`, GitHub meminta autentikasi:
   - **Cara termudah:** pilih *Sign in with your browser* (Git Credential Manager) yang muncul otomatis.
   - **Alternatif:** buat **Personal Access Token (classic)** dengan scope `repo` di *GitHub → Settings → Developer settings → Personal access tokens → Generate new token*, lalu pakai token itu sebagai password saat diminta.
4. Buka `https://github.com/<USERNAME>/pampam-web-server` dan pastikan `readme.md` tampil sebagai halaman depan.

### 16.4 Batas ukuran & strategi repo

- GitHub **menolak file > 100 MB** dan memberi peringatan untuk file > 50 MB. File terbesar paket ini: `mysql\bin\mysqld.exe` **51,3 MB**, `php\icudt77.dll` 30,4 MB, `php\php8ts.dll` 13,7 MB — semuanya masih lolos.
- Total repo sebaiknya **< 1 GB**. Paket ini ± 220 MB tanpa `mysql\data`, jadi aman.
- **Ingin repo lebih ringan?** Commit hanya kode + konfigurasi (`src\`, `readme.md`, `pampam.ini`, `*.conf`, `*.ini`), lalu unggah paket portable lengkap sebagai **ZIP di GitHub Releases** (batas 2 GB per file).
- Alternatif untuk biner besar: **Git LFS** (`git lfs install` lalu `git lfs track "*.exe" "*.dll"`), tetapi kuota gratisnya terbatas (1 GB storage / 1 GB bandwidth per bulan).

### 16.5 Merilis versi (Releases)

```powershell
# setelah ada perubahan
git add .
git commit -m "Perbaikan: ..."
git push

# tandai rilis
git tag -a v1.0.0 -m "Pampam Web Server v1.0.0"
git push origin v1.0.0
```

Lalu di GitHub: **Releases → Draft a new release** → pilih tag `v1.0.0` → isi catatan rilis → unggah `pampam-web-server-v1.0.0.zip` → **Publish release**.

Contoh catatan rilis:

```markdown
### Pampam Web Server v1.0.0
- Nginx 1.31.8, PHP 8.5.12, MySQL 26.10.0 (Community, GPL)
- Control Center: start/stop/restart, monitor CPU/RAM, log real-time, tray, settings
- Paket ringkas ± 323 MB (tanpa data database)
- Kebutuhan: Windows 10/11 x64, .NET Desktop Runtime 10, VC++ 2015-2022 x64
```

### 16.6 Melengkapi halaman repo

- **Description** (kanan atas repo): `Web server portable untuk Windows: Nginx + PHP + MySQL + Control Center GUI.`
- **Topics**: `windows`, `portable`, `nginx`, `php`, `mysql`, `web-server`, `wpf`, `dotnet`
- **License**: bila ingin terbuka penuh, pilih **MIT** saat membuat repo. Bila ingin memakai ketentuan pada [bagian 13](#13-syarat--ketentuan), tambahkan file `LICENSE` berisi ringkasan ketentuan tersebut dan biarkan GitHub mendeteksinya sebagai *Other*.
- (Opsional) badge di bagian atas `readme.md`:

```markdown
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6?logo=windows)
![Nginx](https://img.shields.io/badge/nginx-1.31.8-009639?logo=nginx)
![PHP](https://img.shields.io/badge/PHP-8.5.12-777BB4?logo=php)
![MySQL](https://img.shields.io/badge/MySQL-26.10.0-4479A1?logo=mysql)
![Size](https://img.shields.io/badge/size-323%20MB-brightgreen)
```

### 16.7 Update berikutnya

```powershell
cd D:\WebServer\pampam_web_server
git status
git add .
git commit -m "Update: ..."
git push
```

### 16.8 Keamanan repo publik

1. **Jangan pernah** men-commit `mysql\data` (berisi kunci privat), `.env`, atau password.
2. Bila terlanjur ter-commit: hapus filenya, commit ulang, **dan ganti/rotasi kunci atau password tersebut** — menghapus di commit berikutnya tidak menghilangkan data dari riwayat Git.
3. Aktifkan **Secret scanning** dan **Dependabot alerts** di *Settings → Code security*.
4. Sebelum `git push` pertama, pastikan tidak ada file sensitif yang ikut terdaftar di Git:

```powershell
git ls-files | Select-String -Pattern "mysql/data|\.pem$|\.key$|\.env$|/logs/|/bin/|/obj/"
```

Hasilnya harus **kosong**. Jika ada yang muncul, tambahkan polanya ke `.gitignore`, lalu jalankan `git rm -r --cached <path>` dan commit ulang.

---

*Pampam Web Server — dibuat untuk memudahkan pengelolaan web server lokal di Windows.*
