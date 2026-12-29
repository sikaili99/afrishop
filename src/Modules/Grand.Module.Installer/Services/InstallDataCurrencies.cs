using Grand.Domain.Directory;

namespace Grand.Module.Installer.Services;

public partial class InstallationService
{
    protected virtual Task InstallCurrencies()
    {
        //the store's currency menu; rates as of 2026-12-29, kept current by the daily exchange rate task
        var currencies = new List<Currency> {
            new() {
                Name = "Zambian Kwacha",
                CurrencyCode = "ZMW",
                Rate = 22.85,
                DisplayLocale = "",
                CustomFormatting = "K#,##0.00",
                NumberDecimal = 2,
                Published = true,
                DisplayOrder = 0,
                RoundingTypeId = RoundingType.Rounding001,
                MidpointRoundId = MidpointRounding.AwayFromZero
            },
            new() {
                Name = "US Dollar",
                CurrencyCode = "USD",
                Rate = 1,
                DisplayLocale = "",
                CustomFormatting = "$#,##0.00",
                NumberDecimal = 2,
                Published = true,
                DisplayOrder = 1,
                RoundingTypeId = RoundingType.Rounding001,
                MidpointRoundId = MidpointRounding.AwayFromZero
            },
            new() {
                Name = "British Pound",
                CurrencyCode = "GBP",
                Rate = 0.78,
                DisplayLocale = "",
                CustomFormatting = "\u00a3#,##0.00",
                NumberDecimal = 2,
                Published = true,
                DisplayOrder = 2,
                RoundingTypeId = RoundingType.Rounding001,
                MidpointRoundId = MidpointRounding.AwayFromZero
            },
            new() {
                Name = "Euro",
                CurrencyCode = "EUR",
                Rate = 0.94,
                DisplayLocale = "",
                CustomFormatting = "\u20ac#,##0.00",
                NumberDecimal = 2,
                Published = true,
                DisplayOrder = 3,
                RoundingTypeId = RoundingType.Rounding001,
                MidpointRoundId = MidpointRounding.AwayFromZero
            },
            new() {
                Name = "Nigerian Naira",
                CurrencyCode = "NGN",
                Rate = 1393.86,
                DisplayLocale = "",
                CustomFormatting = "\u20a6#,##0.00",
                NumberDecimal = 2,
                Published = true,
                DisplayOrder = 4,
                RoundingTypeId = RoundingType.Rounding001,
                MidpointRoundId = MidpointRounding.AwayFromZero
            },
            new() {
                Name = "Ghanaian Cedi",
                CurrencyCode = "GHS",
                Rate = 11.98,
                DisplayLocale = "",
                CustomFormatting = "GH\u20b5#,##0.00",
                NumberDecimal = 2,
                Published = true,
                DisplayOrder = 5,
                RoundingTypeId = RoundingType.Rounding001,
                MidpointRoundId = MidpointRounding.AwayFromZero
            },
            new() {
                Name = "Kenyan Shilling",
                CurrencyCode = "KES",
                Rate = 129.99,
                DisplayLocale = "",
                CustomFormatting = "KSh#,##0.00",
                NumberDecimal = 2,
                Published = true,
                DisplayOrder = 6,
                RoundingTypeId = RoundingType.Rounding001,
                MidpointRoundId = MidpointRounding.AwayFromZero
            },
            new() {
                Name = "South African Rand",
                CurrencyCode = "ZAR",
                Rate = 17.84,
                DisplayLocale = "",
                CustomFormatting = "R#,##0.00",
                NumberDecimal = 2,
                Published = true,
                DisplayOrder = 7,
                RoundingTypeId = RoundingType.Rounding001,
                MidpointRoundId = MidpointRounding.AwayFromZero
            },
            new() {
                Name = "Tanzanian Shilling",
                CurrencyCode = "TZS",
                Rate = 2810.35,
                DisplayLocale = "",
                CustomFormatting = "TSh#,##0",
                NumberDecimal = 0,
                Published = true,
                DisplayOrder = 8,
                RoundingTypeId = RoundingType.Rounding001,
                MidpointRoundId = MidpointRounding.AwayFromZero
            },
            new() {
                Name = "Ugandan Shilling",
                CurrencyCode = "UGX",
                Rate = 4315.1,
                DisplayLocale = "",
                CustomFormatting = "USh#,##0",
                NumberDecimal = 0,
                Published = true,
                DisplayOrder = 9,
                RoundingTypeId = RoundingType.Rounding001,
                MidpointRoundId = MidpointRounding.AwayFromZero
            },
            new() {
                Name = "Rwandan Franc",
                CurrencyCode = "RWF",
                Rate = 1477.85,
                DisplayLocale = "",
                CustomFormatting = "RF#,##0",
                NumberDecimal = 0,
                Published = true,
                DisplayOrder = 10,
                RoundingTypeId = RoundingType.Rounding001,
                MidpointRoundId = MidpointRounding.AwayFromZero
            },
            new() {
                Name = "Central African CFA Franc",
                CurrencyCode = "XAF",
                Rate = 615.01,
                DisplayLocale = "",
                CustomFormatting = "FCFA#,##0",
                NumberDecimal = 0,
                Published = true,
                DisplayOrder = 11,
                RoundingTypeId = RoundingType.Rounding001,
                MidpointRoundId = MidpointRounding.AwayFromZero
            },
            new() {
                Name = "West African CFA Franc",
                CurrencyCode = "XOF",
                Rate = 615.01,
                DisplayLocale = "",
                CustomFormatting = "CFA#,##0",
                NumberDecimal = 0,
                Published = true,
                DisplayOrder = 12,
                RoundingTypeId = RoundingType.Rounding001,
                MidpointRoundId = MidpointRounding.AwayFromZero
            },
            new() {
                Name = "Chinese Yuan Renminbi",
                CurrencyCode = "CNY",
                Rate = 6.93,
                DisplayLocale = "zh-CN",
                CustomFormatting = "",
                NumberDecimal = 2,
                Published = false,
                DisplayOrder = 13,
                RoundingTypeId = RoundingType.Rounding001,
                MidpointRoundId = MidpointRounding.AwayFromZero
            },
            new() {
                Name = "Indian Rupee",
                CurrencyCode = "INR",
                Rate = 68.17,
                DisplayLocale = "en-IN",
                CustomFormatting = "",
                NumberDecimal = 2,
                Published = false,
                DisplayOrder = 14,
                RoundingTypeId = RoundingType.Rounding001,
                MidpointRoundId = MidpointRounding.AwayFromZero
            },
            new() {
                Name = "Złoty",
                CurrencyCode = "PLN",
                Rate = 3.97,
                DisplayLocale = "pl-PL",
                CustomFormatting = "",
                NumberDecimal = 2,
                Published = false,
                DisplayOrder = 15,
                RoundingTypeId = RoundingType.Rounding001,
                MidpointRoundId = MidpointRounding.AwayFromZero
            }
        };
        currencies.ForEach(x => _currencyRepository.Insert(x));
        return Task.CompletedTask;
    }
}