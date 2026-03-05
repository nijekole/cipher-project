# 📋 About the Project

**Cipher-project** is a **C# WinForms application** developed as part of the **Information Security** course.
The application enables **secure file exchange between computers** using cryptographic algorithms.

## Core Features

* ✅ Encryption and decryption of **any file type**
* ✅ **Automatic detection of new files** using FileSystemWatcher
* ✅ **TCP communication with hash verification**
* ✅ **JSON metadata header** for every file
* ✅ **Real-time logging** of all operations

---

# 🔐 Implemented Cryptographic Algorithms

## Foursquare Cipher

* Classical cipher using **two 16×16 substitution squares**
* Generates a **256-position matrix (0x00–0xFF)** from a key
* Processes **bytes in pairs**
* **Symmetric encryption**

## LEA-128 (Lightweight Encryption Algorithm)

* South Korean **block cipher** (128-bit block, 128-bit key)
* **24 rounds** of ARX operations (**Addition, Rotation, XOR**)
* Key schedule generates **144 round keys**
* Optimized for **software implementations**

## PCBC Mode (Propagating Cipher Block Chaining)

* Mode of operation applied to the **LEA cipher**
* XOR with the **previous plaintext and ciphertext**
* **IV (Initialization Vector)** derived from the shared key
* **Error propagation across blocks**

---

# 🏗️ Architecture and Structure

## Project Organization

```
ProjekatZastita/
│
├── Models/
│   ├── AppSettings.cs              # Configuration (paths, TCP port)
│   ├── FileMetadataHeader.cs       # JSON metadata structure
│   └── EncodedFileInfo.cs          # Wrapper object
│
├── Services/
│   ├── CryptoPipeline.cs           # Main service - encryption/decryption flow
│   ├── FileHeaderService.cs        # Reading/writing .pze header
│   ├── TcpFileTransferService.cs   # TCP server/client communication
│   ├── FswService.cs               # FileSystemWatcher wrapper
│   └── Logger.cs                   # Asynchronous logging
│
├── Services/Crypto/
│   ├── ICipher.cs                  # Cipher interface
│   ├── FoursquareCipher.cs         # Foursquare implementation
│   ├── LeaCipher.cs                # LEA-128 implementation
│   └── PcbcModeCipher.cs           # PCBC mode wrapper
│
└── Form1.cs                        # GUI (WinForms)
```

---

# 🛠️ Technologies Used

* **C# / .NET 8.0**
* **WinForms** – Desktop GUI
* **System.Net.Sockets** – TCP communication
* **System.IO.FileSystemWatcher** – Automatic file detection
* **System.Security.Cryptography** – SHA-256 hashing
* **System.Text.Json** – JSON metadata serialization
* **Async/Await pattern** – Asynchronous operations
* **Event-driven architecture** – FSW and TCP eventing

---

# 📊 Supported File Types

The application supports **all file types**:

* **Text files:** `.txt`, `.md`, `.csv`, `.json`, `.xml`
* **Documents:** `.docx`, `.pdf`, `.xlsx`, `.pptx`
* **Images:** `.jpg`, `.png`, `.gif`, `.bmp`, `.webp`
* **Video:** `.mp4`, `.avi`, `.mkv`, `.mov`
* **Audio:** `.mp3`, `.wav`, `.flac`
* **Binary files:** `.exe`, `.dll`, `.bin`, `.zip`

**Streaming processing** allows working with **large files** (tested up to **500 MB**).

---

# 👨‍💻 Author

Project created as part of the **Information Security** course
**Faculty of Electronic Engineering, University of Niš**
Petar Kostić

---

# 📄 Note

The implemented cryptographic algorithms were developed for **educational purposes** and have **not been tested for production use**.
For real security applications, use **well-established cryptographic libraries**.
