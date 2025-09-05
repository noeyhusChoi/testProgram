using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;

namespace MoneyBoxLib
{
    public class AES
    {        
        public AES()
        {

        }
                        
        public string DecryptString(string encryptedBase64, string key, string iv)
        {
            byte[] encryptedBytes = Convert.FromBase64String(encryptedBase64);
            byte[] keyBytes = Encoding.UTF8.GetBytes(key);
            byte[] ivBytes = Encoding.UTF8.GetBytes(iv);

            using (Aes aes = Aes.Create())
            {
                aes.Key = keyBytes;
                aes.IV = ivBytes;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7; // Java의 PKCS5Padding과 동일

                using (ICryptoTransform decryptor = aes.CreateDecryptor())
                {
                    byte[] decryptedBytes = decryptor.TransformFinalBlock(encryptedBytes, 0, encryptedBytes.Length);
                    return Encoding.UTF8.GetString(decryptedBytes);
                }
            }
        }

        // Base64 문자열을 16진수 문자열로 변환
        public string Base64ToHexString(string base64String)
        {
            byte[] bytes = Convert.FromBase64String(base64String);
            return ByteArrayToHexString(bytes);
        }

        // 16진수 문자열을 Base64 문자열로 변환
        public string HexStringToBase64(string hexString)
        {
            byte[] bytes = HexStringToByteArray(hexString);
            return Convert.ToBase64String(bytes);
        }

        // 바이트 배열을 16진수 문자열로 변환
        public string ByteArrayToHexString(byte[] bytes)
        {
            StringBuilder hex = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes)
            {
                hex.AppendFormat("{0:x2}", b);
            }
            return hex.ToString();
        }

        // 16진수 문자열을 바이트 배열로 변환
        public byte[] HexStringToByteArray(string hex)
        {
            int length = hex.Length / 2;
            byte[] bytes = new byte[length];
            for (int i = 0; i < length; i++)
            {
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            }
            return bytes;
        }
    }
}
