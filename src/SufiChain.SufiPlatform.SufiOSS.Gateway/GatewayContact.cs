namespace SufiChain.SufiPlatform.SufiOSS.Gateway;

public static class GatewayContact
{
    public static string NormalizeEmail(string? email) => (email ?? string.Empty).Trim().ToUpperInvariant();

    public static string NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return string.Empty;
        }

        var chars = phone.Where(ch => char.IsDigit(ch) || ch == '+').ToArray();
        return new string(chars);
    }

    public static bool SameEmail(string? left, string? right) =>
        NormalizeEmail(left).Length > 0 && NormalizeEmail(left) == NormalizeEmail(right);

    public static bool SamePhone(string? left, string? right)
    {
        var a = CanonicalPhone(left);
        var b = CanonicalPhone(right);
        return a.Length > 0 && a == b;
    }

    public static bool Matches(string? email, string? phone, string? otherEmail, string? otherPhone) =>
        SameEmail(email, otherEmail) && SamePhone(phone, otherPhone);

    public static string CanonicalPhone(string? phone)
    {
        var digits = Digits(phone);
        if (digits.StartsWith("0098", StringComparison.Ordinal))
        {
            digits = digits[4..];
        }
        else if (digits.StartsWith("98", StringComparison.Ordinal) && digits.Length == 12)
        {
            digits = digits[2..];
        }
        else if (digits.StartsWith("0", StringComparison.Ordinal) && digits.Length == 11)
        {
            digits = digits[1..];
        }

        if (digits.Length == 10 && digits[0] == '9')
        {
            return "98" + digits;
        }

        return Digits(phone);
    }

    private static string Digits(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return string.Empty;
        }

        var chars = new char[phone.Length];
        var count = 0;
        foreach (var ch in phone)
        {
            if (ch >= '0' && ch <= '9')
            {
                chars[count++] = ch;
            }
            else if (ch >= '\u06F0' && ch <= '\u06F9')
            {
                chars[count++] = (char)('0' + (ch - '\u06F0'));
            }
            else if (ch >= '\u0660' && ch <= '\u0669')
            {
                chars[count++] = (char)('0' + (ch - '\u0660'));
            }
        }

        return new string(chars, 0, count);
    }
}
