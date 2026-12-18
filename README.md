# StudioKarya ARVR — Object Recognition (AR) + Hand Tracking (VR)

Proyek Unity 6 (`6000.6.9f1`) dengan konsep **Warm Architectural Studio Workbench** menggunakan **PTC Vuforia Engine 11.4.4** (Runtime Instant Image Targets) dan **Google MediaPipe HandLandmarker 0.16.3** (21-landmark hand tracking + *Adaptive One-Euro Filter*).

## 5 Objek & Kartu Target Baru
Berkas kartu target siap cetak/tampil berada di `PrintableTargets/Cetak_Semua_Target.html` dan `Assets/StreamingAssets/VuforiaTargets/`:
1. `Atlas_Geologi_Bumi` — **Atlas Geologi & Tektonik Bumi** (sampul keras + peta relief topografi 3D + kompas kuningan)
2. `Kamera_Analog_SLR` — **Kamera Analog SLR Vintage** (bodi rangefinder + lensa 50mm terpisah + pentaprisma)
3. `Multimeter_Digital` — **Multimeter Digital Presisi** (holster karet + layar LCD + selektor putar + probe merah/hitam)
4. `Mikroskop_Monokuler` — **Mikroskop Optik Monokuler Lab** (meja preparat + turret 3 lensa + okuler miring + cermin)
5. `Speaker_Audio_Silinder` — **Speaker Akustik Silinder 360°** (kisi luar + kumparan tembaga + cincin LED + radiator bass)

## Fitur Utama UI & UX
- **Layout Workbench Landscape (`1920x1080`)**: Pill Telemetri Kiri-Atas, Rail Pemilih 5 Objek di Kiri, Kartu Langkah Interaktif di Kanan (*Step-by-Step 1/3..3/3* dengan Callout Beacon 3D), serta Dock Alat di Bawah.
- **3 Mode Alat Manipulasi**:
  - `ORBIT` — Putar objek 360° mengikuti gerak tangan atau sentuhan.
  - `SKALA` — Perbesar/perkecil objek (`0.55x`–`2.2x`).
  - `BEDAH 3D` (*Exploded View*) — Pisahkan komponen internal model secara halus melalui slider maupun gestur *Pinch*.
- **4 Gestur MediaPipe**:
  - **Open Palm**: Putar / kendalikan objek
  - **Pinch** (Jempol + Telunjuk): Kendali presisi / Skala / Bedah 3D
  - **Peace Sign** (2 jari): Pindah ke langkah instruksi berikutnya
  - **Fist** (Genggam 0.7 detik): Reset posisi & bedah objek
- **Mode VR Studio & VR 2-Lensa**: Lingkungan Galeri Arsitektural Terrazzo + Kuningan dengan giroskop & pembelahan layar stereoskopik (*Split-Screen*).

## Cara Menjalankan & Build APK
1. Buka folder proyek di **Unity Hub** dengan **Unity 6 (`6000.6.9f1`)**.
2. Buka `Assets/Scenes/MainStudio.unity` lalu tekan **Play**.
   - Di Editor: gunakan `Left Alt + Drag Kiri` untuk simulasi *Open Palm*, `Left Alt + Drag Kanan` untuk *Pinch*, `Spasi` untuk langkah berikutnya, `Panah Kiri/Kanan` ganti objek, `V` untuk masuk VR Studio.
   - Atau arahkan kamera ke kartu target pada `PrintableTargets/Cetak_Semua_Target.html`.
3. Untuk build Android APK: menu atas **`StudioKarya` -> `2. Build Android APK (StudioKarya_ARVR.apk)`**.
