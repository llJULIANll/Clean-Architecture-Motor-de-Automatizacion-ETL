using System.Security.Cryptography;
using System.Text;

namespace ETL.Infrastructure.Common.Hashing
{
    public class Hasher
    {
        public static string CreateHash(string text)
        {
            var input = text.Trim().ToUpperInvariant();

            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));

            return Convert.ToHexString(bytes);
        }

        public static string CreateFileHash(FileInfo fileInfo)
        {
            using var stream = fileInfo.OpenRead();
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(stream);

            return Convert.ToHexString(bytes);
        }
    }
}
