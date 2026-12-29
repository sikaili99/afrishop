namespace ExchangeRate.McExchange;

public static class Constant
{
    public static string DefaultHttpClientName => "ExchangeRateHttpClient";
    public static string EcbUrl => "https://www.ecb.europa.eu/stats/eurofxref/eurofxref-daily.xml";
    public static string NbpUrl => "https://api.nbp.pl/api/exchangerates/tables/A/";
    public static string CurrencyApiUrl => "https://cdn.jsdelivr.net/npm/@fawazahmed0/currency-api@latest/v1/currencies/{0}.json";
    public static string CurrencyApiFallbackUrl => "https://latest.currency-api.pages.dev/v1/currencies/{0}.json";
}