# blue

Unity **6000.0.23f1** ile yazılmış, sahnesi **%100 kodla** üretilen minimal bir
arena oyunu: parçaları topla, avcılardan kaçın, dalışla avcı devir.

Repoda `.unity`, prefab, materyal veya doku dosyası **yoktur** — arena, oyuncu,
toplanabilirler ve düşmanlar çalışma zamanında scriptlerle kurulur. Derleme
**GitHub Actions (GameCI)** üzerinden WebGL olarak yapılır.

## Kontroller

| Tuş | Eylem |
|---|---|
| `W A S D` / Ok tuşları | Hareket |
| `BOŞLUK` | Dalış (kısa dokunulmazlık, avcıyı devirir +50) |
| `ESC` | Duraklat / devam |
| `R` veya `BOŞLUK` | Oyun bitince yeniden başlat |

Parça toplama +10. Avcıya dokunmak oyunu bitirir; avcılar zamanla artar.

## Proje yapısı

- `Assets/Scripts/` — oyunun tamamı (`ArenaBootstrap` sahneyi kod kurar)
- `Assets/Resources/Shaders/FlatLit.shader` — gömülü render pipeline'ı için shader
- `Assets/Editor/BuildScript.cs` — WebGL derleme girişi (yerel menü + CI)
- `Packages/manifest.json` — yalnızca yerleşim modülleri (hızlı CI)
- `ProjectSettings/ProjectVersion.txt` — Unity sürümü (CI `unityVersion: auto` ile buradan okur)

---

## 1) Yerel yol — bilgisayarda çalıştır / derle (varsa)

1. Unity Hub ile **6000.0.23f1** kurun (Editörler → Install).
2. Hub'dan **Add** ile bu klasörü seçip açın (ilk açılışta Unity `Library/` ve `.meta` dosyalarını üretir).
3. Herhangi bir boş sahnede **Play** — oyun kodla kurulur, menü açılır.
4. Yerel WebGL çıktısı için menü: **Blue → Build WebGL** → çıktı `build/WebGL/`.
   Tarayıcıda görmek için: `python3 -m http.server -d build/WebGL 8080` → `http://localhost:8080`.

## 2) GitHub yolu — derleme (ana yol, **PC gerekmez**)

> **Bilgisayarınız yoksa** endişelenmeyin: derleme GitHub sunucularında
> çalışır. Telefondan yalnızca **iki secret** eklemeniz yeterli; `.alf`/`.ulf`
> üretimi, lisanslama ve derleme dahil gerisini CI kendisi yapar.

### Adım A — Unity hesabı + secret'lar (telefon yeterli)

**Tek zorunlu hazırlık:** bir Unity hesabınızın olması. Yoksa
<https://unity.com/play> adresinden telefondan ücretsiz açın.

Depoda: **Settings → Secrets and variables → Actions → New repository secret**.

**Önerilen yol — 2 secret (en kolay):**

| Secret | Değer |
|---|---|
| `UNITY_EMAIL` | Unity hesap e-postanız |
| `UNITY_PASSWORD` | Unity hesap şifreniz |

Bu ikisini eklediğinizde CI sırayla şunları **otomatik** yapar:

1. GameCI docker imajında Unity'yi başlatıp aktivasyon dosyasını (`.alf`) üretir,
2. `unity-license-activate` ile Unity hesabınızla <https://license.unity3d.com/manual>
   sayfasından lisans dosyasını (`.ulf`) alır,
3. WebGL'i derler, `blue-webgl` artifact'ini yükler.

`.ulf` dosyasıyla elle uğraşmanız gerekmez; her koşuda taze lisans alınır.

- Hesabınızda **doğrulayıcı uygulaması (TOTP) 2FA** açıksa üçüncü secret olarak
  `UNITY_TOTP_KEY` de ekleyin (uygulamanızdaki gizli anahtar / base32 kod).
- **E-posta ile 2FA** kullanıyorsanız CI kodu otomatik çekmeyi deneyebilir;
  çalışmazsa manuel yola (aşağıda) geçin veya CI için 2FA'yı kapatın.
- Şifreniz GitHub'ın şifreli secret alanında saklanır, loglara yazılmaz.

**Yedek yol — manuel `.ulf` (otomatik lisans tutmazsa):**

1. Depoya `[alf-test]` ibaresi içeren bir commit push edin (mesajda tam olarak
   `[alf-test]` yazsın) → koşu `unity-activation` artifact'ini üretir; içinde
   `Unity_v6000.0.23f1.alf` vardır, telefondan indirilir.
2. <https://license.unity3d.com/manual> adresinden `.alf`'i yükleyin, gelen
   `.ulf` dosyasını indirin.
3. `.ulf` içeriğini metin editörüyle açıp **tamamını** kopyalayın →
   `UNITY_LICENSE` secret'ı olarak yapıştırın (yanına `UNITY_EMAIL` ve
   `UNITY_PASSWORD` de ekleyin).

**Unity Plus/Pro:** `UNITY_SERIAL` + `UNITY_EMAIL` + `UNITY_PASSWORD` yeterlidir.

> ⚠️ Secret'lar tanımlı değilse akış **yine yeşil kalır**: "Lisans kontrolü"
> job'u bir notice basar ve WebGL derlemesini atlar. Secret'ları ekledikten
> sonra yeni bir push (veya birleştirme sonrası **Actions → Unity CI → Run
> workflow**) ile çalışır.

### Adım B — Derlemeyi çalıştırın

- Push veya PR'da otomatik tetiklenir; elle: **Actions → Unity CI → Run workflow**
  (workflow `main`'deyken).
- Günlük zamanlanmış koşu da vardır: `auto` modda lisans her gün tazelenir.
- Adımlar: lisans kontrolü → (auto ise `.alf` + `.ulf`) → `game-ci/unity-builder@v4`
  (WebGL docker imajı, `Library` önbelleği) → `Blue.EditorTools.BuildScript.PerformBuild` → artifact.
- **Yeşilse:** Actions sekmesinden `blue-webgl` artifact'ini indirin; içinde
  `WebGL/index.html`. Statik sunucu ile açın (adım 1.4'teki gibi).

### Adım C — Sorun giderme

| Belirti | Çözüm |
|---|---|
| "Otomatik lisans alınamadı" hatası | `UNITY_TOTP_KEY` ekleyin; olmazsa manuel `.ulf` yoluna geçin (üretilen `.alf` artifact'te) veya CI için 2FA'yı kapatın. Hata detayı için koşunun `unity-activation` artifact'ine bakın. |
| Job "atlandı" / notice çıktı | Secret'lar eksik — Adım A'ya dönün (`UNITY_EMAIL` + `UNITY_PASSWORD`). |
| `.alf` üretilemedi | Image etiketi (`ubuntu-6000.0.23f1-base-3`) hatalı olabilir — `unity-ci.yml` içindeki etiketi kontrol edin. |
| C# derleme hatası | Bir bilgisayarda **Blue → Build WebGL** ile aynı hatayı üretin, logdan düzeltin. |
| Sürüm uyuşmazlığı | Editor farklıysa `ProjectSettings/ProjectVersion.txt`'yi kendi sürümünüzle aynı yapın (harf dahil, örn. `6000.0.23f1`). |

## Derleme yolları (özet)

1. **GitHub Actions + GameCI** — push/PR ile WebGL derlemesi ve artifact (yukarıda; PC gerekmez).
2. **Yerel editör menüsü** — `Blue → Build WebGL` (bilgisayar varsa).
3. **Manuel aktivasyon** — `[alf-test]` → `.alf` artifact → license.unity3d.com → `.ulf` secret (Adım A yedek yol).
