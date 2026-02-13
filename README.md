## 📋 O projektu

**ProjekatZastita** je C# WinForms aplikacija razvijena kao deo kursa **Zaštita Informacija**. Aplikacija omogućava potpuno sigurnu razmenu fajlova između računara korišćenjem kriptografskih algoritama.

### Osnovne funkcionalnosti:

- ✅ Enkripcija i dekripcija bilo kog tipa fajla
- ✅ Automatska detekcija novih fajlova (FileSystemWatcher)
- ✅ TCP komunikacija sa hash verifikacijom
- ✅ JSON metadata header za svaki fajl
- ✅ Real-time logging svih operacija

---

## 🔐 Implementirani Kriptografski Algoritmi

### **Foursquare Cipher**
- Klasična šifra sa dva 16×16 substituciona kvadrata
- Generiše matricu od 256 pozicija (0x00-0xFF) iz ključa
- Procesira bajtove u parovima
- Simetrična enkripcija

### **LEA-128 (Lightweight Encryption Algorithm)**
- Južnokorejski blok cipher (128-bit blok, 128-bit ključ)
- 24 runde ARX operacija (Addition, Rotation, XOR)
- Key schedule generiše 144 round keys
- Optimizovan za softverske implementacije

### **PCBC Mode (Propagating Cipher Block Chaining)**
- Mod rada primenjen na LEA cipher
- XOR sa prethodnim plaintext-om i ciphertext-om
- IV (Initialization Vector) iz shared key-a
- Propagacija grešaka kroz blokove

## 🏗️ Arhitektura i Struktura

### **Organizacija Projekta:**
```
ProjekatZastita/
│
├── Models/
│   ├── AppSettings.cs              # Konfiguracija (putanje, TCP port)
│   ├── FileMetadataHeader.cs       # JSON struktura za metadata
│   └── EncodedFileInfo.cs          # Wrapper objekat
│
├── Services/
│   ├── CryptoPipeline.cs           # Glavni servis - enkripcija/dekripcija flow
│   ├── FileHeaderService.cs        # Čitanje/pisanje .pze header-a
│   ├── TcpFileTransferService.cs   # TCP server/client komunikacija
│   ├── FswService.cs               # FileSystemWatcher wrapper
│   └── Logger.cs                   # Asinhron logging
│
├── Services/Crypto/
│   ├── ICipher.cs                  # Interface za šifre
│   ├── FoursquareCipher.cs         # Foursquare implementacija
│   ├── LeaCipher.cs                # LEA-128 implementacija
│   └── PcbcModeCipher.cs           # PCBC mod wrapper
│
└── Form1.cs                        # GUI (WinForms)
```

## 🛠️ Korišćene Tehnologije

- **C#** / **.NET 8.0**
- **WinForms** - Desktop GUI
- **System.Net.Sockets** - TCP komunikacija
- **System.IO.FileSystemWatcher** - Automatska detekcija fajlova
- **System.Security.Cryptography** - SHA-256 hash-ing
- **System.Text.Json** - JSON serijalizacija metadata
- **Async/Await pattern** - Asinhrone operacije
- **Event-driven architecture** - FSW i TCP eventing

---

## 📊 Podržani Tipovi Fajlova

Aplikacija podržava **sve tipove** fajlova:

- **Tekstualni**: `.txt`, `.md`, `.csv`, `.json`, `.xml`
- **Dokumenti**: `.docx`, `.pdf`, `.xlsx`, `.pptx`
- **Slike**: `.jpg`, `.png`, `.gif`, `.bmp`, `.webp`
- **Video**: `.mp4`, `.avi`, `.mkv`, `.mov`
- **Audio**: `.mp3`, `.wav`, `.flac`
- **Binarni**: `.exe`, `.dll`, `.bin`, `.zip`

**Streaming obrada** omogućava rad sa velikim fajlovima (testiran do 500 MB).

---

## 👨‍💻 Autor

Projekat kreiran u sklopu kursa **Zaštita Informacija**  
Elektronski fakultet, Univerzitet u Nišu  
Petar Kostić

---

## 📄 Napomena

Implementirani kriptografski algoritmi su razvijeni u **edukativne svrhe** i nisu testirani za produkcijsku upotrebu. Za realne sigurnosne potrebe koristite etablirane kriptografske biblioteke.

---
