using System.Security.Cryptography;

namespace CleanArch.SharedKernel.Extensions;

public static class StringExtensions
{

    static private string[] passwordChars = new[] {
    "ABCDEFGHJKLMNOPQRSTUVWXYZ",
    "abcdefghijkmnopqrstuvwxyz",
    "0123456789",
    "!@$?_-"
};
    public static string ToSnakeCase(this string input)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        var stringBuilder = new System.Text.StringBuilder();
        for (int i = 0; i < input.Length; i++)
        {
            var character = input[i];
            if (char.IsUpper(character) && i > 0)
            {
                stringBuilder.Append('_');
            }
            stringBuilder.Append(char.ToLower(character));
        }

        return stringBuilder.ToString();
    }

    public static string ToPascalCase(this string snakeCase)
    {
        if (string.IsNullOrWhiteSpace(snakeCase))
            return snakeCase;

        var words = snakeCase.Split('_', StringSplitOptions.RemoveEmptyEntries);
        var pascalCase = string.Concat(words.Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1)));
        return pascalCase;
    }

    public static string GenerateRandomToken()
    {
        var randomNumber = new byte[128];
        RandomNumberGenerator random = RandomNumberGenerator.Create();
        random.GetBytes(randomNumber);
        return Convert.ToBase64String(randomNumber);
    }
    public static string GenerateRandomKey(int length)
    {
        string[] NumericChars = new string[] { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };
        Random rnd = new Random(Guid.NewGuid().GetHashCode());

        string code = string.Empty;

        for (int i = 0; i < length; i++)
            code += NumericChars[rnd.Next(0, NumericChars.Length)];

        return code;
    }
    public static string GeneratePassword()
    {
        int length = 8;
        //Random Rand
        RandomNumberGenerator.GetInt32(1, 1000000);

        List<char> password = new List<char>();

        //uppper
        password.Insert(RandomNumberGenerator.GetInt32(0, password.Count == 0 ? 1 : password.Count),
            passwordChars[0][RandomNumberGenerator.GetInt32(0, passwordChars[0].Length)]);

        //lower
        password.Insert(RandomNumberGenerator.GetInt32(0, password.Count == 0 ? 1 : password.Count),
            passwordChars[1][RandomNumberGenerator.GetInt32(0, passwordChars[1].Length)]);

        //number
        password.Insert(RandomNumberGenerator.GetInt32(0, password.Count == 0 ? 1 : password.Count),
           passwordChars[2][RandomNumberGenerator.GetInt32(0, passwordChars[2].Length)]);

        password.Insert(RandomNumberGenerator.GetInt32(0, password.Count == 0 ? 1 : password.Count),
            passwordChars[3][RandomNumberGenerator.GetInt32(0, passwordChars[3].Length)]);

        for (int i = password.Count; i < length; i++)
        {
            string rcs = passwordChars[RandomNumberGenerator.GetInt32(0, passwordChars.Length)];

            password.Insert(RandomNumberGenerator.GetInt32(0, password.Count),
                rcs[RandomNumberGenerator.GetInt32(0, rcs.Length)]);
        }

        return new string(password.ToArray());
    }

    public static string GenerateSecret(int length)
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
        var result = new char[length];

        using (var rng = RandomNumberGenerator.Create())
        {
            var buffer = new byte[length];
            rng.GetBytes(buffer);

            for (int i = 0; i < length; i++)
            {
                // Map each random byte to a character in the chars array
                result[i] = chars[buffer[i] % chars.Length];
            }
        }

        return new string(result);
    }

}
