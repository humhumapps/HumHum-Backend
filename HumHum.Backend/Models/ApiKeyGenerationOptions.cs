using System;

namespace HumHum.Backend.Models
{
    public class ApiKeyGenerationOptions
    {
        public string KeyPrefix { get; set; }

        public int LengthOfKey { get; set; }

        public bool GenerateUrlSafeKeys { get; set; }

        public void Validate()
        {
            KeyPrefix ??= "";

            if (LengthOfKey < 1)
            {
                throw new InvalidOperationException("A positive, non-zero length of key is required.");
            }

            if (LengthOfKey < KeyPrefix.Length)
            {
                throw new InvalidOperationException("The length of the key must be bigger than the key prefix.");
            }
        }
    }
}
