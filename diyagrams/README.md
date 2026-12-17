# Diyagramlar

Her diyagram üç biçimde bulunur:

- `.mmd`: Mermaid kaynağı (düzenlenebilir metin)
- `.svg`: vektör görüntü (büyütünce bozulmaz)
- `.png`: rapor ve sunumlara eklemek için görüntü

`.mmd` dosyaları https://mermaid.live adresine yapıştırılarak düzenlenebilir. Mermaid eklentisi kurulu
Visual Studio Code ile de önizlenebilir.

| No | Diyagram | Türü | Ne gösterir |
|---|---|---|---|
| 01 | [Mimari](01_mimari.png) | Bileşen / katman | İstemciler, sunum katmanı (MVC, REST API, MCP), kimlik doğrulama, servis katmanı, EF Core, PostgreSQL |
| 02 | [ER diyagramı](02_er_diyagrami.png) | Varlık-ilişki | Veritabanı tabloları, alanlar, PK/FK/UK ve ilişkiler (Identity tabloları dahil) |
| 03 | [Sınıf diyagramı](03_sinif_diyagrami.png) | UML sınıf | Domain modelleri, enum'lar, kalıtım ve çokluklar |
| 04 | [Kullanım durumu](04_kullanim_durumu.png) | UML use case | Ziyaretçi, Üye, Veteriner, Admin ve yapay zeka asistanının yapabildikleri |
| 05 | [Randevu durumları](05_randevu_durum_diyagrami.png) | UML durum | Bekliyor → Onaylandı / Reddedildi / İptal / Tamamlandı geçişleri ve kimin yapabildiği |
| 06 | [Randevu oluşturma](06_randevu_olusturma_sirali.png) | UML sıralı (sequence) | Uygun saat sorgusu, doğrulama, Serializable transaction ve çakışma kontrolü |
| 07 | [MCP araç çağrısı](07_mcp_arac_cagrisi_sirali.png) | UML sıralı (sequence) | Bearer anahtar doğrulama, rol politikası, aracın servis katmanını çağırması |
| 08 | [Uygun saat hesaplama](08_uygun_saat_hesaplama_aktivite.png) | Aktivite | 15 dakikalık ızgara, müsaitlik ve klinik saati kesişimi, çakışma kontrolü |
| 09 | [Servis katmanı](09_servis_katmani_sinif_diyagrami.png) | UML sınıf | Controller, API ve MCP araçlarının aynı servis arayüzlerini kullanması |
| 10 | [Dağıtım](10_dagitim_diyagrami.png) | Dağıtım (deployment) | Tarayıcı, MCP istemcisi, Kestrel uygulaması, PostgreSQL ve portlar |

## 01 - Mimari

![Mimari](01_mimari.png)

## 02 - ER diyagramı

![ER diyagramı](02_er_diyagrami.png)

## 03 - Sınıf diyagramı

![Sınıf diyagramı](03_sinif_diyagrami.png)

## 04 - Kullanım durumu diyagramı

![Kullanım durumu](04_kullanim_durumu.png)

## 05 - Randevu durum diyagramı

![Randevu durumları](05_randevu_durum_diyagrami.png)

## 06 - Randevu oluşturma (sıralı diyagram)

![Randevu oluşturma](06_randevu_olusturma_sirali.png)

## 07 - MCP araç çağrısı (sıralı diyagram)

![MCP araç çağrısı](07_mcp_arac_cagrisi_sirali.png)

## 08 - Uygun saat hesaplama (aktivite diyagramı)

![Uygun saat hesaplama](08_uygun_saat_hesaplama_aktivite.png)

## 09 - Servis katmanı sınıf diyagramı

![Servis katmanı](09_servis_katmani_sinif_diyagrami.png)

## 10 - Dağıtım diyagramı

![Dağıtım](10_dagitim_diyagrami.png)
