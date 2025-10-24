using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using UnityEngine;

public static class SecureSerializer
{
    // ====== 설정 ======
    // 반드시 프로젝트용 고유 값으로 교체하세요(빌드 분리/리버스 대비: 난독화 권장).
    private const string Passphrase = "w7#J2vM8^Q3fN6@rZ0k!t4LmXy$9pVbC1uD_eH+qR5sT8iG";
    private const int Pbkdf2Iterations = 100_000;
    private const int KeySizeBytes = 32;   // AES-256
    private const int IvSizeBytes = 16;   // AES 블록크기
    private const int SaltSizeBytes = 16;   // PBKDF2 솔트
    private const int HmacSizeBytes = 32;   // HMAC-SHA256

#if UNITY_EDITOR
    private const string PlainExt = ".json";
#else
    private const string EncExt   = ".sav";
#endif

    // 파일 헤더
    private static readonly byte[] Magic = Encoding.ASCII.GetBytes("NCSV"); // Night Castle Secure V?
    private const byte Version = 1;

    // ====== 외부 API ======
    public static void Save<T>(string filename, T data) where T : class
    {
        string basePath = Path.Combine(Application.persistentDataPath, filename);
        string json = JsonUtility.ToJson(data);

#if UNITY_EDITOR
        File.WriteAllText(basePath + PlainExt, json, Encoding.UTF8);
#else
        SaveEncrypted(basePath + EncExt, json);
#endif
    }

    public static T Load<T>(string filename) where T : class
    {
        string basePath = Path.Combine(Application.persistentDataPath, filename);

#if UNITY_EDITOR
        string path = basePath + PlainExt;
        if (!File.Exists(path)) return default;
        string json = File.ReadAllText(path, Encoding.UTF8);
        return JsonUtility.FromJson<T>(json);
#else
        string path = basePath + EncExt;
        if (!File.Exists(path)) return default;
        string json = LoadDecrypted(path);
        return JsonUtility.FromJson<T>(json);
#endif
    }

    // ====== 내부: 암호화 저장 ======
    private static void SaveEncrypted(string path, string json)
    {
        byte[] salt = RandomBytes(SaltSizeBytes);
        byte[] iv = RandomBytes(IvSizeBytes);

        // 하나의 PBKDF2에서 64바이트를 뽑아 32/32로 분할(Enc/Mac 키)
        byte[] kdf = DeriveKey(Passphrase, salt, Pbkdf2Iterations, KeySizeBytes * 2);
        byte[] encKey = new byte[KeySizeBytes];
        byte[] macKey = new byte[KeySizeBytes];
        Buffer.BlockCopy(kdf, 0, encKey, 0, KeySizeBytes);
        Buffer.BlockCopy(kdf, KeySizeBytes, macKey, 0, KeySizeBytes);

        byte[] plain = Encoding.UTF8.GetBytes(json);
        byte[] cipher = AesEncryptCbc(plain, encKey, iv);

        // 파일 구조: [Magic(4)] [Version(1)] [Salt(16)] [IV(16)] [Cipher(...)] [HMAC(32)]
        using (var ms = new MemoryStream())
        using (var bw = new BinaryWriter(ms))
        {
            bw.Write(Magic);
            bw.Write(Version);
            bw.Write(salt);
            bw.Write(iv);
            bw.Write(cipher);

            // HMAC은 (Magic+Version+Salt+IV+Cipher) 전체에 대해 계산
            byte[] toMac = ms.ToArray();
            byte[] hmac = ComputeHmac(macKey, toMac);
            bw.Write(hmac);

            File.WriteAllBytes(path, ms.ToArray());
        }
    }

    // ====== 내부: 복호화 로드 ======
    private static string LoadDecrypted(string path)
    {
        byte[] all = File.ReadAllBytes(path);
        using (var ms = new MemoryStream(all))
        using (var br = new BinaryReader(ms))
        {
            // Magic
            byte[] magic = br.ReadBytes(Magic.Length);
            if (!BytesEqual(magic, Magic))
                throw new Exception("Invalid save file (magic).");

            // Version
            byte ver = br.ReadByte();
            if (ver != Version)
                throw new Exception($"Unsupported save version: {ver}");

            // Salt, IV
            byte[] salt = br.ReadBytes(SaltSizeBytes);
            byte[] iv = br.ReadBytes(IvSizeBytes);

            // 남은 바이트 = cipher + hmac
            long remain = ms.Length - ms.Position;
            if (remain <= HmacSizeBytes)
                throw new Exception("Corrupted save file (length).");

            int cipherLen = (int)remain - HmacSizeBytes;
            byte[] cipher = br.ReadBytes(cipherLen);
            byte[] fileHmac = br.ReadBytes(HmacSizeBytes);

            // HMAC 검증
            int headerLen = (int)(ms.Length - HmacSizeBytes);
            byte[] macArea = new byte[headerLen];
            Buffer.BlockCopy(all, 0, macArea, 0, headerLen);

            // 키 파생
            byte[] kdf = DeriveKey(Passphrase, salt, Pbkdf2Iterations, KeySizeBytes * 2);
            byte[] encKey = new byte[KeySizeBytes];
            byte[] macKey = new byte[KeySizeBytes];
            Buffer.BlockCopy(kdf, 0, encKey, 0, KeySizeBytes);
            Buffer.BlockCopy(kdf, KeySizeBytes, macKey, 0, KeySizeBytes);

            byte[] calcHmac = ComputeHmac(macKey, macArea);
            if (!BytesEqual(calcHmac, fileHmac))
                throw new Exception("Save file HMAC mismatch (tampered or wrong key).");

            byte[] plain = AesDecryptCbc(cipher, encKey, iv);
            return Encoding.UTF8.GetString(plain);
        }
    }

    // ====== Crypto Utils ======
    private static byte[] RandomBytes(int size)
    {
        byte[] buf = new byte[size];
        RandomNumberGenerator.Fill(buf);
        return buf;
    }

    private static byte[] DeriveKey(string pass, byte[] salt, int iter, int size)
    {
        using var kdf = new Rfc2898DeriveBytes(pass, salt, iter, HashAlgorithmName.SHA256);
        return kdf.GetBytes(size);
    }

    private static byte[] AesEncryptCbc(byte[] plain, byte[] key, byte[] iv)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        aes.IV = iv;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        using var enc = aes.CreateEncryptor();
        return Transform(plain, enc);
    }

    private static byte[] AesDecryptCbc(byte[] cipher, byte[] key, byte[] iv)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        aes.IV = iv;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        using var dec = aes.CreateDecryptor();
        return Transform(cipher, dec);
    }

    private static byte[] Transform(byte[] input, ICryptoTransform t)
    {
        using var ms = new MemoryStream();
        using var cs = new CryptoStream(ms, t, CryptoStreamMode.Write);
        cs.Write(input, 0, input.Length);
        cs.FlushFinalBlock();
        return ms.ToArray();
    }

    private static byte[] ComputeHmac(byte[] key, byte[] data)
    {
        using var h = new HMACSHA256(key);
        return h.ComputeHash(data);
    }

    private static bool BytesEqual(ReadOnlySpan<byte> a, ReadOnlySpan<byte> b)
    {
        if (a.Length != b.Length) return false;
        // 타이밍 안전 비교
        int diff = 0;
        for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
        return diff == 0;
    }
}
