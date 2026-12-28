namespace Afrishop.Payments.Gateways;

/// <summary>
///     Turns what a buyer types into the international number mobile money APIs expect (digits only, no "+").
///     "0971234567", "971234567", "+260 97 123 4567" and "260971234567" all become "260971234567" for Zambia.
/// </summary>
public static class PhoneNumbers
{
    /// <summary>
    ///     Calling code and national number length (without the trunk 0) per country.
    /// </summary>
    private static readonly Dictionary<string, (string CallingCode, int NationalLength)> Countries =
        new(StringComparer.OrdinalIgnoreCase) {
            ["zm"] = ("260", 9), //Zambia
            ["mw"] = ("265", 9), //Malawi
            ["zw"] = ("263", 9), //Zimbabwe
            ["tz"] = ("255", 9), //Tanzania
            ["ke"] = ("254", 9), //Kenya
            ["ug"] = ("256", 9), //Uganda
            ["rw"] = ("250", 9), //Rwanda
            ["gh"] = ("233", 9), //Ghana
            ["ng"] = ("234", 10), //Nigeria
            ["za"] = ("27", 9), //South Africa
            ["bw"] = ("267", 8), //Botswana
            ["na"] = ("264", 9), //Namibia
            ["mz"] = ("258", 9), //Mozambique
            ["cd"] = ("243", 9), //DR Congo
            ["cm"] = ("237", 9), //Cameroon
            ["ci"] = ("225", 10), //Côte d'Ivoire
            ["sn"] = ("221", 9) //Senegal
        };

    public static bool IsSupportedCountry(string? countryCode) =>
        countryCode != null && Countries.ContainsKey(countryCode);

    /// <summary>
    ///     The international number, or null when it cannot be a valid number for the country. Never guesses: a
    ///     number with a digit missing is rejected instead of being sent to a stranger's phone.
    /// </summary>
    public static string? Normalize(string? input, string countryCode)
    {
        if (string.IsNullOrWhiteSpace(input) || !Countries.TryGetValue(countryCode, out var country))
            return null;

        var digits = new string(input.Where(char.IsDigit).ToArray());
        if (input.TrimStart().StartsWith("00"))
            digits = digits[2..];

        string national;
        if (digits.StartsWith(country.CallingCode) && digits.Length == country.CallingCode.Length + country.NationalLength)
            national = digits[country.CallingCode.Length..];
        else if (digits.Length == country.NationalLength + 1 && digits[0] == '0')
            national = digits[1..];
        else if (digits.Length == country.NationalLength)
            national = digits;
        else
            return null;

        //a national number never starts with the trunk 0
        return national[0] == '0' ? null : country.CallingCode + national;
    }

    /// <summary>
    ///     For logs and support screens: only the last 3 digits, e.g. "*******567".
    /// </summary>
    public static string Mask(string? phone)
    {
        if (string.IsNullOrEmpty(phone)) return string.Empty;
        return phone.Length <= 3 ? new string('*', phone.Length) : new string('*', phone.Length - 3) + phone[^3..];
    }
}
