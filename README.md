# VETERİNER KLİNİĞİ RANDEVU VE HASTA TAKİP SİSTEMİ

**Öğrenci Numarası:** B241200048
**Adı Soyadı:** FEYZA NUR ÖZDOĞAN
**Ders Grubu:** A Grubu
**GitHub:** https://github.com/feyza-ozdn/VeterinerKlinigi

---

# 1. PROJE TANITIMI

## 1.1. Projenin Amacı

Veteriner Kliniği Randevu ve Hasta Takip Sistemi, veteriner kliniklerinde gerçekleştirilen günlük işlemlerin dijital ortamda yönetilmesini sağlamak amacıyla geliştirilmiş web tabanlı bir uygulamadır.

Projenin temel amacı; veteriner hekimlerin, klinik üyelerinin ve evcil hayvan sahiplerinin işlemlerini daha düzenli, hızlı ve güvenli bir şekilde gerçekleştirebilecekleri bir sistem oluşturmaktır.

Uygulama üzerinden kullanıcıların sisteme kayıt olması, giriş yapması, evcil hayvan bilgilerini yönetmesi, veteriner hekim ve hizmet bilgilerine erişmesi ve randevu işlemlerini gerçekleştirmesi hedeflenmiştir. Ayrıca randevu müsaitliklerinin kontrol edilmesi ve aşı takibinin yapılması için ilgili işlevler geliştirilmiştir.

Sistemde kullanıcı yetkilendirmesi ve rol yönetimi de bulunmaktadır. Böylece farklı kullanıcıların yetkilerine uygun işlemleri gerçekleştirmesi sağlanmaktadır.

## 1.2. Kullanılan Teknolojiler

| Teknoloji | Kullanım Amacı |
|---|---|
| C# | Uygulamanın temel programlama dili |
| ASP.NET Core MVC | Web uygulamasının geliştirilmesi |
| .NET 10 | Uygulama çalışma ortamı |
| Entity Framework Core | Veritabanı işlemleri ve ORM |
| SQLite | İlişkisel veritabanı |
| ASP.NET Core Identity | Kullanıcı kayıt ve giriş işlemleri |
| Razor Views | Kullanıcı arayüzlerinin oluşturulması |
| HTML / CSS / JavaScript | Web arayüzünün geliştirilmesi |
| REST API | Uygulama verilerine HTTP üzerinden erişim |
| MCP (Model Context Protocol) | Yapay zekâ istemcilerinin uygulama araçlarını kullanabilmesi |

## 1.3. Uygulamanın Temel Özellikleri

- Kullanıcı kayıt ve giriş işlemleri.
- Rol tabanlı kullanıcı yetkilendirmesi.
- Yönetici paneli.
- Evcil hayvan bilgilerinin yönetilmesi.
- Veteriner hekim ve hizmet bilgilerinin yönetilmesi.
- Randevu oluşturma ve randevu takibi.
- Randevu saatlerinin müsaitlik kontrolü.
- Aşı takvimi sorgulama.
- REST API üzerinden müsaitlik bilgilerine erişim.
- MCP araçları aracılığıyla randevu ve aşı işlemlerinin gerçekleştirilmesi.

## 1.4. Projenin Genel Mimarisi

Proje, ASP.NET Core MVC mimarisi kullanılarak geliştirilmiştir.

Uygulama içerisinde Controller katmanı gelen istekleri karşılamakta, Model katmanı verileri temsil etmekte, Service katmanı iş mantığını yürütmekte ve Data katmanı veritabanı işlemlerini gerçekleştirmektedir.

ViewModels klasörü, kullanıcı arayüzüne aktarılacak verilerin düzenlenmesinde kullanılmaktadır. MCP klasörü ise Model Context Protocol kapsamında tanımlanan araçları içermektedir.

## 1.5. Data Transfer Objects (DTO)

Projede REST API üzerinden veri aktarımını daha düzenli ve kontrollü gerçekleştirmek amacıyla Data Transfer Object (DTO) yapısı kullanılmıştır.

DTO sınıfları, veritabanı modellerinden API aracılığıyla dışarıya aktarılacak verileri ayırmakta ve yalnızca gerekli alanların istemcilere gönderilmesini sağlamaktadır.

Bu kapsamda klinik, hizmet, veteriner, uzmanlık ve randevu müsaitlik bilgileri için ayrı DTO sınıfları oluşturulmuştur.

DTO kullanımı sayesinde Controller katmanında verilerin aktarımı daha düzenli hâle getirilmiş ve veritabanı modellerinin doğrudan API yanıtı olarak kullanılmasının önüne geçilmiştir.

---

# 2. VERİTABANI TASARIMI VE ER DİYAGRAMI

## 2.1. Veritabanı Hakkında

Projede SQLite ilişkisel veritabanı kullanılmıştır. Veritabanı işlemleri Entity Framework Core aracılığıyla gerçekleştirilmektedir.

Uygulamanın veritabanı bağlantısı `ApplicationDbContext` sınıfı üzerinden yönetilmektedir. ASP.NET Core Identity entegrasyonu sayesinde kullanıcı hesapları ve rol bilgileri de veritabanında saklanmaktadır.

Veritabanı şemasının oluşturulması ve güncellenmesi için Entity Framework Core Migration yapısından yararlanılmıştır.

Projede kullanılan başlıca migration işlemleri:

- `CreateIdentitySchema`
- `VeterinerKlinigiTablolari`

## 2.2. ER Diyagramı

Projenin veritabanı yapısı, tablolar ve bu tablolar arasındaki ilişkiler dikkate alınarak tasarlanmıştır. Veritabanında kullanıcılar, veteriner hekimler, klinikler, evcil hayvanlar, hizmetler, randevular ve aşı kayıtları gibi temel tablolar bulunmaktadır.

Tablolar arasındaki ilişkiler, birincil anahtar (PK) ve yabancı anahtar (FK) yapıları kullanılarak oluşturulmuştur. Böylece verilerin tutarlı ve ilişkisel bir yapıda saklanması sağlanmıştır.

Aşağıdaki şekilde projenin veritabanına ait ER (Entity Relationship) diyagramı gösterilmektedir.

**Şekil 1. Veteriner Kliniği Veritabanı ER Diyagramı**

![Veteriner Kliniği ER Diyagramı](docs/gorseller/er-diyagrami.png)

## 2.3. Veritabanı İlişkileri

Bu bölümde uygulamada bulunan temel tabloların görevleri ve ilişkileri açıklanmaktadır.

- **Kullanıcılar:** Sisteme kayıt olan kullanıcıların kimlik ve hesap bilgilerini tutar.
- **Evcil Hayvanlar:** Kullanıcılara ait evcil hayvanların bilgilerini tutar.
- **Veterinerler:** Klinik bünyesinde görev yapan veteriner hekimlerin bilgilerini tutar.
- **Hizmetler:** Klinik tarafından sunulan hizmetleri ve ilgili bilgileri tutar.
- **Randevular:** Evcil hayvan, hizmet, veteriner ve randevu zamanına ilişkin bilgileri tutar.

Ayrıca aşı kayıtları, veteriner müsaitlikleri, veteriner uzmanlık ve hizmet eşleştirmeleri ile muayene kayıtları da ayrı tablolar üzerinden modellenmiştir.

---

# 3. UYGULAMA EKRAN GÖRÜNTÜLERİ

Bu bölümde geliştirilen uygulamanın kullanıcı arayüzünden alınan ekran görüntüleri sunulmaktadır.

## 3.1. Ana Sayfa

Uygulamanın ana sayfasında veteriner kliniğinin tanıtımı, kullanıcıların randevu işlemlerine yönlendirilmesi ve sunulan hizmetler hakkında bilgilendirme yapılmaktadır.

Ana sayfada ayrıca sistemin çalışma mantığı ve kullanıcıların üç adımda nasıl randevu oluşturabilecekleri açıklanmaktadır.

**Şekil 2. Ana Sayfa ve Tanıtım Alanı**

![Ana Sayfa](docs/gorseller/01-ana-sayfa-ust.png)

**Şekil 3. Klinik Hizmetleri**

![Klinik Hizmetleri](docs/gorseller/02-ana-sayfa-hizmetler.png)

**Şekil 4. Randevu Süreci ve Akıllı Klinik Tanıtımı**

![Nasıl Çalışır](docs/gorseller/03-ana-sayfa-nasil-calisir.png)

## 3.2. Kullanıcı Giriş Ekranı

Kullanıcıların e-posta adresleri ve şifreleriyle sisteme
giriş yapmasını sağlayan arayüzdür. Ayrıca şifre sıfırlama,
e-posta doğrulama ve yeni hesap oluşturma seçenekleri
de bu ekran üzerinden sunulmaktadır.

**Şekil 5. Kullanıcı Giriş Ekranı**

![Kullanıcı Giriş Ekranı](docs/gorseller/04-giris.png)

## 3.3. Kullanıcı Kayıt Ekranı

Yeni kullanıcıların e-posta adresi ve şifre bilgilerini girerek sisteme üye olmasını sağlayan arayüzdür. Kayıt formunda şifre tekrarı alanı ve güvenli şifre kullanımına yönelik bilgilendirme de bulunmaktadır.

**Şekil 6. Kullanıcı Kayıt Ekranı**

![Kullanıcı Kayıt Ekranı](docs/gorseller/05-kayit.png)

## 3.4. Yönetici Paneli

Yönetici paneli, klinikte gerçekleştirilen yönetim işlemlerinin
tek bir merkez üzerinden yürütülmesini sağlamaktadır.

Panel üzerinden klinik ve hizmet bilgileri, veteriner
yönetimi, randevu işlemleri ve kullanıcı yönetimi
gerçekleştirilebilmektedir. Ayrıca sistemdeki güncel
kayıtlar, randevu durumları ve klinik istatistikleri
görüntülenebilmektedir.

**Şekil 7. Yönetici Paneli Genel Görünümü**

![Yönetici Paneli](docs/gorseller/06-admin-paneli-genel.png)

**Şekil 8. Randevu İstatistikleri ve Son Randevular**

![Randevu Özeti](docs/gorseller/07-admin-paneli-randevu-ozeti.png)

**Şekil 9. Operasyon ve Raporlama Alanı**

![Operasyon ve Raporlama](docs/gorseller/08-admin-paneli-operasyon.png)

## 3.5. Üye Paneli

Üye paneli, kullanıcıların evcil hayvanlarına ait bilgileri,
randevuları ve sağlık kayıtlarını tek bir merkezden
yönetebilmelerini sağlamaktadır.

Panel üzerinde toplam evcil hayvan ve randevu sayıları,
yaklaşan randevular, aşı takvimi ve sağlık geçmişi
görüntülenebilmektedir. Ayrıca MCP entegrasyonu sayesinde
yapay zekâ destekli işlemlere erişim sağlanmaktadır.

**Şekil 10. Üye Paneli Genel Görünümü**

![Üye Paneli](docs/gorseller/09-uye-paneli-genel.png)

**Şekil 11. Üye Paneli Sağlık Takibi ve MCP Entegrasyonu**

![Üye Paneli Sağlık Takibi](docs/gorseller/10-uye-paneli-saglik-mcp.png)

## 3.6. Evcil Hayvan İşlemleri

Kullanıcılar bu bölüm üzerinden kendilerine ait evcil
hayvanları görüntüleyebilir, yeni hayvan ekleyebilir
ve mevcut hayvan bilgilerini düzenleyebilir veya silebilir.

Ayrıca hayvanlara ait aşı ve muayene geçmişlerine
de erişilebilmektedir.

**Şekil 12. Evcil Hayvan Yönetimi**

![Evcil Hayvanlar](docs/gorseller/11-evcil-hayvanlar.png)

## 3.7. Randevu İşlemleri

Kullanıcılar bu bölüm üzerinden evcil hayvanlarına ait randevuları görüntüleyebilir ve randevu durumlarını takip edebilir.

Randevu ekranında bekleyen, onaylanan, tamamlanan, reddedilen ve iptal edilen randevular listelenmektedir. Her randevu için ilgili evcil hayvan, hizmet, veteriner, tarih, saat, süre ve ücret bilgileri görüntülenebilmektedir. Ayrıca yeni randevu oluşturma işlemi de bu ekran üzerinden gerçekleştirilebilmektedir.

**Şekil 13. Randevu Yönetimi ve Randevu Geçmişi**

![Randevularım](docs/gorseller/12-randevular.png)

## 3.8. Aşı Geçmişi

Bu bölümde kullanıcılar, evcil hayvanlarına ait aşı kayıtlarını ve sonraki doz tarihlerini görüntüleyebilmektedir.

Aşı ekranında toplam aşı kaydı, tarihi geçmiş doz planları ve yaklaşan doz bilgileri gösterilmektedir. Ayrıca her aşı kaydı için evcil hayvan adı, aşı adı, uygulama tarihi, sonraki doz tarihi, durum ve açıklama bilgileri listelenmektedir.

**Şekil 14. Aşı Geçmişi Ekranı**

![Aşı Geçmişi](docs/gorseller/13-asi-gecmisi.png)

## 3.9. Veteriner Paneli

Veteriner paneli, veteriner hekimlerin kendilerine ait
randevu, hasta ve çalışma programı işlemlerini
yönetebilmelerini sağlamaktadır.

Panel üzerinden toplam randevu sayısı, günlük randevular,
tamamlanan randevular ve muayene kayıtları görüntülenebilmektedir.

Ayrıca veteriner hekimler haftalık çalışma programlarını,
kendilerine ait uzmanlık alanlarını ve verebildikleri
klinik hizmetlerini inceleyebilmektedir.

**Şekil 15. Veteriner Paneli Genel Görünümü**

![Veteriner Paneli](docs/gorseller/14-veteriner-paneli-genel.png)

**Şekil 16. Veteriner Çalışma Programı ve İşlem Alanları**

![Veteriner İşlemleri](docs/gorseller/15-veteriner-paneli-islemler.png)

---

## 4. REST API

### 4.1. REST API Hakkında

Projede, uygulamanın temel verilerine HTTP istekleri aracılığıyla erişilebilmesini sağlamak amacıyla REST API uç noktaları geliştirilmiştir.

API yapısı sayesinde klinik, hizmet, uzmanlık ve veteriner bilgileri dış istemciler tarafından JSON formatında sorgulanabilmektedir. Ayrıca randevu oluşturma sürecinde kullanılmak üzere müsait veterinerlerin sorgulanmasını sağlayan bir API de bulunmaktadır.

API yanıtlarının oluşturulmasında DTO sınıflarından yararlanılmıştır. Böylece her endpoint için gerekli veri alanları belirlenmiş, veritabanı modelleri ile API yanıtları birbirinden ayrılmıştır. API uç noktaları yapılan testlerde başarılı şekilde çalışmış ve HTTP 200 OK yanıtları alınmıştır.

### 4.2. API Uç Noktaları

| HTTP Metodu | Endpoint | Açıklama |
|---|---|---|
| GET | `/api/klinikler` | Klinik listesini getirir. |
| GET | `/api/klinikler/{id}` | Klinik detaylarını getirir. |
| GET | `/api/klinikler/{id}/calisma-saatleri` | Klinik çalışma saatlerini getirir. |
| GET | `/api/hizmetler` | Aktif hizmetleri listeler. |
| GET | `/api/hizmetler/{id}` | Hizmet detaylarını getirir. |
| GET | `/api/uzmanliklar` | Uzmanlık alanlarını listeler. |
| GET | `/api/veterinerler` | Veterinerleri listeler. |
| GET | `/api/veterinerler/{id}` | Veteriner detaylarını getirir. |
| GET | `/api/musaitlik` | Belirtilen tarih ve saatte müsait veterinerleri sorgular. |

### 4.3. Örnek API İsteği ve Yanıtı

Projede hizmet bilgilerini listelemek için GET metodu kullanılmaktadır.

**İstek adresi:**

```http
GET http://localhost:5029/api/hizmetler
```

**Yanıt:**

API isteği başarılı olduğunda HTTP 200 OK durum kodu ile hizmet bilgileri JSON formatında döndürülmektedir.

Örnek yanıtta hizmetin kimlik numarası, adı, açıklaması, süresi, ücreti ve bağlı olduğu klinik bilgileri bulunmaktadır.

**Şekil 17. REST API Hizmet Listeleme Testi**

![REST API Hizmet Testi](docs/gorseller/16-rest-api-hizmetler.png)

### 4.4. Randevu Müsaitlik Sorgulama

Projede bulunan müsaitlik API'si, belirli bir hizmet için seçilen tarih ve saatte uygun veteriner hekimlerin sorgulanmasını sağlamaktadır.

API'ye hizmet kimliği, tarih ve saat parametreleri gönderilmektedir. Sistem; kliniğin çalışma saatlerini, hizmet süresini ve veterinerlerin mevcut randevularını kontrol ederek uygun veterinerleri JSON formatında döndürmektedir.

**Örnek API İsteği:**

```http
GET http://localhost:5029/api/musaitlik?hizmetId=1&tarih=2026-12-18&saat=10:00
```

**Örnek API Yanıtı:**

```json
{
  "hizmetId": 1,
  "hizmetAdi": "Genel Muayene",
  "baslangic": "2026-12-18T10:00:00",
  "bitis": "2026-12-18T10:30:00",
  "sureDakika": 30,
  "ucret": 750.0,
  "musaitVeterinerSayisi": 2,
  "veterinerler": [
    {
      "id": 2,
      "ad": "Cemre",
      "soyad": "Ezer",
      "klinikId": 1,
      "klinikAdi": "Pati Veteriner Kliniği"
    },
    {
      "id": 1,
      "ad": "Şevval",
      "soyad": "Kuru",
      "klinikId": 1,
      "klinikAdi": "Pati Veteriner Kliniği"
    }
  ],
  "mesaj": "Müsait veterinerler bulundu."
}
```

Yapılan test sonucunda API, HTTP 200 OK durum koduyla yanıt vermiş ve belirtilen tarih ve saatte uygun olan iki veteriner hekimi listelemiştir.

**Şekil 18. Randevu Müsaitlik API Testi**

![Randevu Müsaitlik API Testi](docs/gorseller/17-rest-api-musaitlik.png)

---

# 5. MODEL CONTEXT PROTOCOL (MCP)

## 5.1. MCP Hakkında

Projede Model Context Protocol (MCP) kullanılarak uygulamanın belirli işlevlerinin yapay zekâ destekli istemciler tarafından araçlar aracılığıyla kullanılabilmesi sağlanmıştır.

MCP sunucusu ASP.NET Core uygulaması içerisinde yapılandırılmıştır. İstemcilerin sunucuya bağlanabilmesi için Streamable HTTP iletişim yöntemi kullanılmaktadır.

MCP entegrasyonu sayesinde kullanıcılar uygun randevu saatlerini sorgulayabilir, evcil hayvanlarına ait aşı geçmişini görüntüleyebilir ve randevu oluşturma işlemlerini gerçekleştirebilir.

## 5.2. MCP Sunucu Bağlantısı

Projede MCP sunucusu `/mcp` endpoint'i üzerinden hizmet vermektedir. Bağlantı için kullanıcıya özel Bearer Token tabanlı kimlik doğrulama kullanılmaktadır. Oluşturulan bağlantı anahtarı 30 dakika geçerlidir.

**MCP Sunucu Adresi:**

```text
http://127.0.0.1:5029/mcp
```

**İletişim Protokolü:** Streamable HTTP

**Şekil 19. MCP Sunucusu Bağlantı Ekranı**

![MCP Sunucu Bağlantısı](docs/gorseller/18-mcp-sunucu-baglanti.png)

## 5.3. Tanımlanan MCP Araçları

Projede üç adet MCP aracı geliştirilmiştir.

| Araç Adı | Açıklama |
|---|---|
| `uygun_saatler` | Belirtilen hizmet ve tarihe uygun randevu saatlerini ve müsait veterinerleri listeler. |
| `asi_takvimi` | Kullanıcının kendi evcil hayvanına ait aşı geçmişini ve sonraki doz tarihlerini getirir. |
| `randevu_olustur` | Kullanıcının açık onayıyla kendisine ait evcil hayvan için randevu oluşturur. |

**Şekil 20. MCP Araçlarının İstemci Üzerinde Listelenmesi**

![MCP Araç Listesi](docs/gorseller/19-mcp-arac-listesi.png)

## 5.4. MCP İstemcisi Üzerinden Araçların Çağrılması

MCP sunucusu, MCP Inspector isimli istemci uygulaması üzerinden test edilmiştir. Inspector aracılığıyla sunucu bağlantısı kurulmuş, tanımlanan araçlar listelenmiş ve araç çağrıları gerçekleştirilmiştir.

### 5.4.1. uygun_saatler Aracı

Bu araç, seçilen hizmet ve tarihe göre uygun randevu saatlerini ve müsait veterinerleri listelemektedir.

**Örnek parametreler:**

```json
{
  "hizmetId": 1,
  "tarih": "2026-12-08"
}
```

Gerçekleştirilen test sonucunda araç başarılı şekilde çalışmış ve Genel Muayene hizmeti için 16 uygun saat bilgisi döndürmüştür. Sonuçlarda uygun saatlere ait başlangıç ve bitiş zamanları ile müsait veteriner bilgileri listelenmiştir.

**Şekil 21. uygun_saatler Aracının Başarılı Çağrısı**

![Uygun Saatler MCP](docs/gorseller/20-mcp-uygun-saatler.png)

### 5.4.2. asi_takvimi Aracı

Bu araç, giriş yapan kullanıcının kendi evcil hayvanına ait aşı geçmişini ve sonraki doz tarihlerini sorgulamak amacıyla geliştirilmiştir.

Araç, `hayvanAdi` parametresini kullanarak ilgili evcil hayvanın aşı kayıtlarını getirir.

**Örnek parametre:**

```json
{
  "hayvanAdi": "Luna"
}
```

Gerçekleştirilen test sonucunda araç başarılı şekilde çalışmış ve Luna isimli evcil hayvana ait bir aşı kaydı döndürmüştür. Sonuçta işlemin başarılı olduğu, hayvan bilgileri ve aşı kayıtları JSON formatında görüntülenmiştir.

**Şekil 22. asi_takvimi Aracının Başarılı Çağrısı**

![Aşı Takvimi MCP](docs/gorseller/21-mcp-asi-takvimi.png)

### 5.4.3. randevu_olustur Aracı

Bu araç, kullanıcının kendi evcil hayvanı için randevu talebi oluşturmasını sağlamaktadır.

İşlem öncesinde kullanıcıdan açık onay alınması gerekmektedir. Randevu oluşturma işlemi için evcil hayvan, hizmet, veteriner, tarih ve saat bilgileri kullanılmaktadır. Oluşturulan randevu talebi yönetici onayına sunulmaktadır.

Araç çağrısı sırasında kullanıcı onayı kontrol edilmiş, onay verilmeden gerçekleştirilen işlem güvenlik kontrolü nedeniyle reddedilmiştir. Bu test, randevu oluşturma sürecinde kullanıcı onayının zorunlu olduğunu göstermektedir.

**Şekil 23. randevu_olustur Aracının Çağrı ve Sonuç Ekranı**

![Randevu Oluşturma MCP](docs/gorseller/22-mcp-randevu-olustur.png)

## 5.5. Güvenlik ve Yetkilendirme Testleri

MCP araçlarında kullanıcı güvenliğini sağlamak amacıyla farklı yetkilendirme ve doğrulama senaryoları test edilmiştir.

### 5.5.1. Kullanıcı Onayı Kontrolü

Randevu oluşturma işlemi öncesinde kullanıcıdan açık onay alınması gerekmektedir. Onay bilgisi verilmeden yapılan çağrıda sistem işlemi reddetmiş ve kullanıcı onayı gerektiğini belirten bir yanıt döndürmüştür.

**Şekil 24. Kullanıcı Onayı Kontrolü**

![MCP Onay Kontrolü](docs/gorseller/23-mcp-onay-kontrolu.png)

### 5.5.2. Evcil Hayvan Sahipliği Kontrolü

Kullanıcıların yalnızca kendi hesaplarına kayıtlı evcil hayvanlar için işlem yapabilmesi amacıyla sahiplik kontrolü uygulanmıştır.

Gerçekleştirilen testte başka bir kullanıcıya ait evcil hayvan üzerinden randevu oluşturma girişimi reddedilmiş ve sistem tarafından yetkisiz işlem uyarısı döndürülmüştür.

**Şekil 25. Evcil Hayvan Sahipliği Kontrolü**

![MCP Hayvan Sahipliği](docs/gorseller/24-mcp-hayvan-sahipligi.png)

### 5.5.3. Kimlik Doğrulama Kontrolü

MCP sunucusuna Bearer Token olmadan erişim sağlanmaya çalışılmıştır. Gerçekleştirilen test sonucunda sistem HTTP 401 Unauthorized yanıtı döndürerek yetkisiz erişimi engellemiştir.

Bu kontrol sayesinde MCP araçlarına erişim için kimlik doğrulamanın gerekli olduğu gösterilmiştir.

**Şekil 26. Yetkisiz Erişim Testi**

![MCP Yetkisiz Erişim](docs/gorseller/25-mcp-yetkisiz-erisim.png)

---

# 6. SONUÇ

Bu proje kapsamında veteriner kliniklerinde gerçekleştirilen randevu ve hasta takip süreçlerini dijital ortamda yönetmeye yönelik bir web uygulaması geliştirilmiştir.

ASP.NET Core MVC mimarisi kullanılarak geliştirilen sistemde kullanıcı yönetimi, rol tabanlı yetkilendirme, veritabanı işlemleri, randevu yönetimi ve aşı takibi gibi işlevler bir araya getirilmiştir.

REST API desteği sayesinde uygulamanın belirli işlevlerine HTTP üzerinden erişim sağlanmış, MCP entegrasyonu ile de randevu ve aşı işlemlerinin yapay zekâ destekli istemciler aracılığıyla kullanılabilmesi mümkün hâle getirilmiştir.

Proje sonucunda web programlama, veritabanı yönetimi, API geliştirme, kimlik doğrulama ve MCP entegrasyonu konularında uygulamalı bir çalışma gerçekleştirilmiştir.