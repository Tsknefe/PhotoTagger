# PhotoTagger

[![CI - Build & Test](https://github.com/Tsknefe/PhotoTagger/actions/workflows/ci.yml/badge.svg)](https://github.com/Tsknefe/PhotoTagger/actions/workflows/ci.yml)

**PhotoTagger**, yüklenen fotoğrafları **Azure AI Vision** kullanarak otomatik olarak etiketleyen, PostgreSQL üzerinde saklayan ve etiket bazlı hızlı filtreleme sunan tam yığın (full-stack) bir web uygulamasıdır.

## Öne Çıkan Özellikler

- **Otomatik Görsel Etiketleme:** Azure AI Vision (`ITagger` / `AzureVisionTagger`) ile %70+ güven eşiğine sahip etiketlerin otomatik çıkarılması.
- **Güvenlik ve Dayanıklılık:**
  - **Magic Bytes Doğrulaması:** Dosya uzantısına ek olarak ikili dosya imzası kontrolü (`.jpg`, `.png`, `.gif`, `.bmp`, `.webp`) ve **10 MB** boyut sınırı.
  - **Path Traversal Koruması:** `LocalStorageService` ile güvenli dosya adlandırma ve yol doğrulaması.
  - **Rate Limiting:** Yükleme uç noktası için ASP.NET Core hız sınırlaması (`429 Too Many Requests`).
  - **Global Hata Yönetimi:** `GlobalExceptionHandler` ile standart RFC 7807 `ProblemDetails` yanıtları.
- **Temiz Katmanlı Mimari:** Controller katmanından ayrıştırılmış `IPhotoService`, `IStorageService` ve `ITagger` servisleri.
- **Modern Frontend:** React 19, Vite 7, Tailwind CSS v4 ve **TanStack Query** ile önbellekleme, iyimser (optimistic) silme, sürükle-bırak yükleme, bellek sızıntısız önizleme ve tıklanabilir etiket filtreleme.
- **Test ve CI/CD:** `PhotoTagger.Tests` (xUnit + EF Core InMemory) birim testleri ve her push/PR'da çalışan GitHub Actions iş akışı.

## Teknoloji Yığını

| Katman | Teknolojiler |
| :--- | :--- |
| **Backend** | ASP.NET Core (.NET 8), Entity Framework Core 9, PostgreSQL (`Npgsql`) |
| **AI Servisi** | Azure AI Vision (`Azure.AI.Vision.ImageAnalysis`) |
| **Frontend** | React 19, Vite 7, Tailwind CSS v4, TanStack Query, React Router |
| **Test** | xUnit, Microsoft.EntityFrameworkCore.InMemory |
| **DevOps** | Multi-stage Docker, Docker Compose, GitHub Actions |

## Hızlı Başlangıç (Docker — Önerilen)

1. Ortam değişkenleri dosyasını oluşturun ve Azure AI Vision bilgilerinizi girin:
   ~~~bash
   cp .env.example .env
   ~~~
2. Uygulamayı ve PostgreSQL veritabanını tek komutla ayağa kaldırın:
   ~~~bash
   docker compose up --build
   ~~~
3. Tarayıcıdan `http://localhost:8080` adresine gidin.

## Yerel Geliştirme Ortamı

### Gereksinimler
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 20+](https://nodejs.org/)
- PostgreSQL 16+

### Backend
~~~bash
dotnet restore PhotoTagger.sln
dotnet test PhotoTagger.sln
dotnet run --project PhotoTagger/PhotoTagger.csproj
~~~

### Frontend
~~~bash
cd PhotoTagger/ClientApp
npm ci
npm run dev
~~~

## API Uç Noktaları

| Metod | Yol | Açıklama |
| :--- | :--- | :--- |
| `POST` | `/api/Photos/upload` | Görsel yükler, doğrular, Azure Vision ile etiketler ve kaydeder (`multipart/form-data`, alan adı: `file`). |
| `GET` | `/api/Photos/search?q={etiket}` | Etikete göre büyük/küçük harf duyarsız (`ILike`) arama yapar; `q` boşsa tüm fotoğrafları döner. |
| `DELETE` | `/api/Photos/{id}` | Fotoğrafı veritabanından ve diskten siler. |

## Proje Yapısı

~~~text
PhotoTagger/
├── .github/workflows/ci.yml   # .NET 8 test & Vite build CI iş akışı
├── PhotoTagger/               # ASP.NET Core API & statik SPA sunumu
│   ├── ClientApp/             # React + Vite + TanStack Query frontend
│   ├── Controllers/           # İnce API controller katmanı
│   ├── Data/                  # EF Core AppDbContext
│   ├── DTOs/                  # API veri aktarım nesneleri
│   ├── Middleware/            # GlobalExceptionHandler (ProblemDetails)
│   ├── Models/                # Photo, Tag, PhotoTag varlıkları
│   └── Services/              # Photos, Storage ve Taggers servis katmanları
├── PhotoTagger.Tests/         # xUnit birim test projesi
├── Dockerfile                 # Multi-stage (Node -> .NET SDK -> Runtime)
└── docker-compose.yml         # Uygulama + PostgreSQL 16
~~~