# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

* **Öğrenci Numarası:** b241210064
* **Adı Soyadı:** Elif Rana Doğan
* **Ders Grubu:** 2.Öğretim A Grubu
* **GitHub Bağlantısı:** https://github.com/elifranadogan/webProgramming

---

## 1. Proje Tanıtımı

Bu proje, **ASP.NET Core MVC (.NET 10 LTS)**, **Entity Framework Core (SQLite)** ve **ASP.NET Core Identity** kullanılarak geliştirilmiş bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Sistem kapsamında:
* **Rol Bazlı Yetkilendirme:** `Admin`, `Veteriner` ve `Uye` (hayvan sahibi) rolleri tanımlıdır. Her kullanıcı yalnızca yetkili olduğu kayıtları görüntüleyebilir ve düzenleyebilir.
* **Klinik, Hizmet ve Hekim Yönetimi:** Klinikler, çalışma saatleri, hizmet süre ve ücretleri ile veteriner hekimlerin uzmanlık alanları ve mesai saatleri yönetilir.
* **Evcil Hayvan ve Aşı Takibi:** Hayvan sahipleri birden fazla evcil hayvan kaydedebilir, fotoğraf yükleyebilir; veteriner hekimler aşı kayıtlarını ve muayene notlarını işleyebilir.
* **Çakışma Kontrollü Randevu Sistemi:** Randevu oluşturulurken kliniğin çalışma saatleri, hekimin mesai saatleri ve önceki randevuların hizmet süreleri kontrol edilir. Uygun randevular `"Bekliyor"` durumunda oluşturulur ve hekim/admin tarafından onaylanır, tamamlanır veya reddedilir.
* **REST API ve MCP Entegrasyonu:** Tüm iş kuralları ortak servis katmanında (`KlinikIsServisi`) toplanmış olup hem MVC arayüzü, hem LINQ tabanlı REST API uçları hem de yetkilendirmeli MCP sunucusu (`/api/mcp`) aynı servis katmanını kullanır.

---

## 2. Veritabanı Modeli (ER Diyagramı)

Uygulama Code First yaklaşımıyla temel tablolar (Identity kullanıcı/rol tabloları dahil) üzerine kuruludur:

```mermaid
erDiagram
    KLINIK ||--o{ HIZMET : "sunar"
    KLINIK ||--o{ VETERINER : "istihdam eder"
    UYGULAMA_KULLANICISI ||--o{ EVCIL_HAYVAN : "sahiptir"
    UYGULAMA_KULLANICISI ||--o| VETERINER : "hesabina bagli"
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : "icerir"
    EVCIL_HAYVAN ||--o{ RANDEVU : "konu olur"
    HIZMET ||--o{ RANDEVU : "kapsar"
    VETERINER ||--o{ RANDEVU : "bakar"

    KLINIK {
        int Id PK
        string Ad
        string Adres
        time AcilisSaati
        time KapanisSaati
    }

    HIZMET {
        int Id PK
        int KlinikId FK
        string Ad
        int SureDakika
        decimal Ucret
        string Aciklama
    }

    VETERINER {
        int Id PK
        int KlinikId FK
        string UygulamaKullaniciId FK
        string AdSoyad
        string UzmanlikAlani
        time MesaiBaslangic
        time MesaiBitis
    }

    EVCIL_HAYVAN {
        int Id PK
        string SahipKullaniciId FK
        string Ad
        string Tur
        string Irk
        datetime DogumTarihi
        double Kilo
        string FotografYolu
    }

    ASI_KAYDI {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        datetime YapildigiTarih
        datetime SonrakiDozTarihi
        string Notlar
    }

    RANDEVU {
        int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
        datetime BaslangicZamani
        int SureDakika
        decimal Ucret
        enum Durum
        string MuayeneNotu
    }
```

---

## 3. Uygulama Ekran Görüntüleri

### Ana Sayfa ve Özet Paneli
![Ana Sayfa](docs/screenshots/01-anasayfa.png)

### Evcil Hayvan Detay, Aşı Takvimi ve Muayene Geçmişi
![Evcil Hayvan Detay](docs/screenshots/02-evcil-hayvan-detay.png)

### Randevu Yönetimi, Onay Akışı ve Muayene Notu
![Randevular](docs/screenshots/03-randevular.png)

---

## 4. REST API Uçları ve Örnek İstek / Cevap

API uçları entity yerine DTO döndürür, LINQ ile filtreleme/raporlama yapar ve uygun HTTP durum kodlarını (`200`, `201`, `400`, `404`, `409`) üretir.

| Metot | Uç Nokta | Açıklama |
| :--- | :--- | :--- |
| `GET` | `/api/klinik/hizmetler` | Tüm klinik hizmetlerini DTO olarak listeler. |
| `GET` | `/api/klinik/veterinerler` | Tüm veteriner hekimleri uzmanlık ve mesai bilgisiyle listeler. |
| `GET` | `/api/klinik/uygun-veterinerler?hizmetId=1&tarih=2026-12-05` | Belirtilen tarih ve hizmet için müsait olan hekimleri filtreler. |
| `GET` | `/api/klinik/evcil-hayvan/{id}/asi-takvimi` | Hayvanın geçmiş ve yaklaşan/gecikmiş aşı kayıtlarını döndürür. |
| `GET` | `/api/klinik/rapor/hizmet-ciro` | Hizmet türüne göre randevu sayısı ve toplam ciro raporunu döndürür. |
| `POST` | `/api/klinik/musaitlik-kontrol` | Seçilen hekim, hizmet ve saat için çakışma ve mesai kontrolü yapar. |
| `POST` | `/api/klinik/randevu-olustur` | Uygun saat varsa `"Bekliyor"` durumunda randevu kaydı oluşturur. |

### Örnek İstek (`POST /api/klinik/musaitlik-kontrol`)
```json
{
  "veterinerId": 1,
  "hizmetId": 1,
  "baslangicZamani": "2026-12-05T14:00:00"
}
```

### Örnek Cevap (`200 OK`)
```json
{
  "uygunMu": true,
  "mesaj": "Randevu saati uygun.",
  "sureDakika": 30,
  "ucret": 750
}
```

---

## 5. Yapay Zekâ Entegrasyonu — MCP Sunucusu (`/api/mcp`)

Uygulama, JSON-RPC 2.0 protokolü ile çalışan ve yetkilendirme (`[Authorize]`) ile korunan bir MCP sunucusu barındırır. Araçlar `KlinikIsServisi` katmanını kullanır ve yalnızca oturum açmış kullanıcının yetkili olduğu veriler üzerinde işlem yapar:

1. `hizmetleri_listele`: Klinikte sunulan hizmetleri, süreleri ve ücretleri listeler.
2. `randevu_musaitlik_kontrol`: Belirtilen veteriner, hizmet ve zaman için müsaitlik kontrolü yapar.
3. `evcil_hayvan_asi_ozeti`: Kullanıcının erişim yetkisi olan evcil hayvanın geçmiş, yaklaşan ve gecikmiş aşı özetini döndürür.
4. `randevu_olustur` *(Yazma Aracı)*: Kullanıcının kendi evcil hayvanı için `"Bekliyor"` durumunda yeni randevu oluşturur; saat uygun değilse nedenini açıklar.

### MCP İstemcisi / Çağrı Ekran Görüntüsü
![MCP Çağrısı](docs/screenshots/04-mcp-cagrisi.png)

---
*Son güncelleme: Proje çalıştırma, ekran görüntüleri ve API uç noktaları doğrulandı.*
