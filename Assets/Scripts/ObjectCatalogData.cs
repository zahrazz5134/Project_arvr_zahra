using System;
using System.Collections.Generic;
using UnityEngine;

namespace StudioKarya.ARVR
{
    [Serializable]
    public class InstructionStep
    {
        public string stepTitle;
        public string focusPartName;
        public string instructionText;
        public Vector3 calloutLocalPos;
    }

    [Serializable]
    public class ObjectSpec
    {
        public string targetId;
        public string shortCode;
        public string shortLabel;
        public string title;
        public string category;
        public string techSpecs;
        public Color accentColor;
        public float targetWidthMeters;
        public InstructionStep[] steps;
    }

    /// <summary>
    /// Katalog 5 aset & perangkat kerja PT Kaltim Nusa Etika (KNE) berdasarkan lini layanan resmi
    /// (Manpower Supply & HR Services, Industrial Support, serta Perdagangan Umum & Pengadaan).
    /// </summary>
    public static class ObjectCatalogData
    {
        public static readonly List<ObjectSpec> Items = new List<ObjectSpec>
        {
            new ObjectSpec
            {
                targetId = "Atlas_Geologi_Bumi",
                shortCode = "01",
                shortLabel = "Pedoman KNE",
                title = "Pedoman Layanan & Peta Mitra KNE",
                category = "Profil & Tata Kelola PT Kaltim Nusa Etika",
                techSpecs = "Manpower Supply | Industrial Support | Perdagangan Umum (Bontang)",
                accentColor = new Color(0.85f, 0.42f, 0.15f),
                targetWidthMeters = 0.20f,
                steps = new[]
                {
                    new InstructionStep
                    {
                        stepTitle = "Pengenalan Profil & Ekosistem PT KNE",
                        focusPartName = "Sampul Pedoman & Kompas Wilayah",
                        instructionText = "PT Kaltim Nusa Etika (berdiri 1987 di Bontang) merupakan bagian dari ekosistem PT Pupuk Kalimantan Timur yang bergerak di bidang jasa tenaga kerja dan penunjang industri.",
                        calloutLocalPos = new Vector3(0f, 0.038f, 0.02f)
                    },
                    new InstructionStep
                    {
                        stepTitle = "Pemetaan Sektor Mitra Industri KNE",
                        focusPartName = "Peta Area Operasional Mitra",
                        instructionText = "Putar model 360° dengan telapak tangan untuk melihat jangkauan layanan PT KNE pada sektor kimia, energi, pertambangan, manufaktur, dan jasa.",
                        calloutLocalPos = new Vector3(0.01f, 0.025f, 0f)
                    },
                    new InstructionStep
                    {
                        stepTitle = "Struktur Pedoman Kepatuhan & GCG",
                        focusPartName = "Blok Halaman Pedoman Kerja",
                        instructionText = "Aktifkan mode BEDAH 3D atau VR Studio untuk memeriksa lapisan sampul, peta operasional, dan isi pedoman etika kerja karyawan PT KNE.",
                        calloutLocalPos = new Vector3(-0.065f, 0.014f, 0f)
                    }
                }
            },
            new ObjectSpec
            {
                targetId = "Kamera_Analog_SLR",
                shortCode = "02",
                shortLabel = "Kamera Inspeksi",
                title = "Kamera Dokumentasi Layanan & Pengadaan",
                category = "Pengadaan Barang & Jasa Pengamanan KNE",
                techSpecs = "Lensa 50mm | Dokumentasi Serah Terima Barang & Patroli Security",
                accentColor = new Color(0.18f, 0.44f, 0.58f),
                targetWidthMeters = 0.16f,
                steps = new[]
                {
                    new InstructionStep
                    {
                        stepTitle = "Fokus Lensa untuk Bukti Serah Terima",
                        focusPartName = "Tabung Lensa 50mm",
                        instructionText = "Digunakan tim pengadaan dan pengamanan (security) PT KNE untuk memotret kondisi barang consumables atau area kerja mitra secara jelas.",
                        calloutLocalPos = new Vector3(0f, 0.032f, 0.055f)
                    },
                    new InstructionStep
                    {
                        stepTitle = "Pengaturan Kecepatan Rana di Lapangan",
                        focusPartName = "Dial Atas & Tuas Rana",
                        instructionText = "Sesuaikan dial kecepatan rana saat mendokumentasikan serah terima armada rental atau pemeriksaan aset operasional agar gambar tidak buram.",
                        calloutLocalPos = new Vector3(0.038f, 0.062f, 0.005f)
                    },
                    new InstructionStep
                    {
                        stepTitle = "Pemeriksaan Bingkai & Komponen Optik",
                        focusPartName = "Jendela Viewfinder Pentaprisma",
                        instructionText = "Aktifkan BEDAH 3D untuk memisahkan bodi, lensa, dan pentaprisma guna mempelajari bagian kamera sebelum bertugas di lapangan.",
                        calloutLocalPos = new Vector3(0f, 0.068f, -0.005f)
                    }
                }
            },
            new ObjectSpec
            {
                targetId = "Multimeter_Digital",
                shortCode = "03",
                shortLabel = "Multimeter Teknis",
                title = "Multimeter Pemeliharaan Industrial Support",
                category = "Layanan Pemeliharaan Teknis PT KNE",
                techSpecs = "DC/AC 600V | Pelindung Karet K3 | Inspeksi Panel & Peralatan",
                accentColor = new Color(0.79f, 0.54f, 0.09f),
                targetWidthMeters = 0.16f,
                steps = new[]
                {
                    new InstructionStep
                    {
                        stepTitle = "Pilih Mode Pengukuran Sebelum Inspeksi",
                        focusPartName = "Selektor Putar 12-Posisi",
                        instructionText = "Pada layanan Industrial Support (pemeliharaan teknis), putar selektor ke mode tegangan yang sesuai sebelum memeriksa panel listrik fasilitas mitra.",
                        calloutLocalPos = new Vector3(0f, 0.032f, -0.006f)
                    },
                    new InstructionStep
                    {
                        stepTitle = "Pemasangan Kabel Probe Sesuai Standar Aman",
                        focusPartName = "Terminal COM & +VΩmA",
                        instructionText = "Pastikan kabel hitam terpasang di port COM dan merah di port VΩmA. Gunakan BEDAH 3D untuk melihat soket dan pelindung karetnya.",
                        calloutLocalPos = new Vector3(0.02f, 0.022f, -0.058f)
                    },
                    new InstructionStep
                    {
                        stepTitle = "Pembacaan Hasil Ukur pada Layar LCD",
                        focusPartName = "Panel Layar LCD Digital",
                        instructionText = "Periksa angka tegangan dan polaritas pada layar LCD. Gunakan mode SKALA dan cubit (Pinch) untuk memperbesar tampilan layar.",
                        calloutLocalPos = new Vector3(0f, 0.032f, 0.044f)
                    }
                }
            },
            new ObjectSpec
            {
                targetId = "Mikroskop_Monokuler",
                shortCode = "04",
                shortLabel = "Mikroskop Uji",
                title = "Mikroskop Pemeriksaan Material & Kebersihan",
                category = "Industrial Support & Perdagangan Umum KNE",
                techSpecs = "Okuler 10x | Lensa 4x / 10x / 40x | Uji Kualitas Sampel",
                accentColor = new Color(0.16f, 0.55f, 0.43f),
                targetWidthMeters = 0.18f,
                steps = new[]
                {
                    new InstructionStep
                    {
                        stepTitle = "Penempatan Sampel Uji pada Meja Preparat",
                        focusPartName = "Meja Preparat & Cermin Cahaya",
                        instructionText = "Digunakan untuk memeriksa kualitas sampel material consumables maupun standar kebersihan/higienitas area kerja industri mitra PT KNE.",
                        calloutLocalPos = new Vector3(0f, 0.054f, 0.022f)
                    },
                    new InstructionStep
                    {
                        stepTitle = "Pemilihan Perbesaran Lensa Objektif",
                        focusPartName = "Turret Lensa (4x / 10x / 40x)",
                        instructionText = "Mulai dari lensa 4x sebelum beralih ke 10x atau 40x agar kaca sampel tidak menyentuh lensa secara langsung.",
                        calloutLocalPos = new Vector3(0f, 0.088f, 0.022f)
                    },
                    new InstructionStep
                    {
                        stepTitle = "Inspeksi Struktur Optik Secara Menyeluruh",
                        focusPartName = "Tabung Okuler & Rangka Penopang",
                        instructionText = "Aktifkan BEDAH 3D untuk memisahkan tabung okuler, turret lensa, meja preparat, dan kaki penopang sebagai bahan orientasi alat.",
                        calloutLocalPos = new Vector3(0f, 0.148f, 0.008f)
                    }
                }
            },
            new ObjectSpec
            {
                targetId = "Speaker_Audio_Silinder",
                shortCode = "05",
                shortLabel = "Audio Briefing",
                title = "Perangkat Audio Briefing Tenaga Kerja KNE",
                category = "Manpower Supply & HR Services PT KNE",
                techSpecs = "Audio 360° | Pembekalan Tenaga Kerja & Koordinasi Tim",
                accentColor = new Color(0.62f, 0.23f, 0.32f),
                targetWidthMeters = 0.16f,
                steps = new[]
                {
                    new InstructionStep
                    {
                        stepTitle = "Kontrol Suara Saat Pembekalan Tenaga Kerja",
                        focusPartName = "Panel Kontrol Atas & Indikator LED",
                        instructionText = "Mendukung layanan Manpower Supply & HR Services PT KNE saat sesi orientasi, safety briefing, dan koordinasi tim operasional.",
                        calloutLocalPos = new Vector3(0f, 0.132f, 0f)
                    },
                    new InstructionStep
                    {
                        stepTitle = "Struktur Speaker & Kisi Pelindung 360°",
                        focusPartName = "Driver Koaksial & Kumparan Tembaga",
                        instructionText = "Aktifkan BEDAH 3D untuk melihat bagian dalam speaker mulai dari kisi pelindung, konus suara, hingga kumparan tembaga.",
                        calloutLocalPos = new Vector3(0f, 0.068f, 0f)
                    },
                    new InstructionStep
                    {
                        stepTitle = "Penempatan Stabil di Meja Ruang Rapat",
                        focusPartName = "Alas Karet Anti-Getar",
                        instructionText = "Letakkan di permukaan datar agar karet peredam bawah menjaga kualitas suara tetap jernih selama pengarahan.",
                        calloutLocalPos = new Vector3(0f, 0.012f, 0f)
                    }
                }
            }
        };

        public static ObjectSpec GetById(string targetId)
        {
            if (string.IsNullOrEmpty(targetId)) return Items[0];
            for (int i = 0; i < Items.Count; i++)
            {
                if (string.Equals(Items[i].targetId, targetId, StringComparison.OrdinalIgnoreCase))
                {
                    return Items[i];
                }
            }
            return Items[0];
        }

        public static int IndexOf(string targetId)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                if (string.Equals(Items[i].targetId, targetId, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return 0;
        }
    }
}
