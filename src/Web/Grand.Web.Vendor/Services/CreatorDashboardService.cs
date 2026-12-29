using Grand.Business.Core.Interfaces.Catalog.Prices;
using Grand.Business.Core.Interfaces.Checkout.Orders;
using Grand.Business.Core.Interfaces.Common.Directory;
using Grand.Data;
using Grand.Domain.Catalog;
using Grand.Domain.Directory;
using Grand.Domain.Orders;
using Grand.Domain.Payments;
using Grand.Infrastructure;
using Grand.Web.Vendor.Models.Dashboard;

namespace Grand.Web.Vendor.Services;

/// <summary>
///     What a creator sees first: what they earned, what sold and what to do next. Orders keep their amounts in
///     the currency they were paid in, so a creator selling in kwacha and dollars sees both.
/// </summary>
public class CreatorDashboardService
{
    private const int RecentSalesShown = 8;
    private const int TopProductsShown = 5;

    private readonly IOrderService _orderService;
    private readonly IRepository<Product> _productRepository;
    private readonly ICurrencyService _currencyService;
    private readonly IPriceFormatter _priceFormatter;
    private readonly IDateTimeService _dateTimeService;
    private readonly IContextAccessor _contextAccessor;

    public CreatorDashboardService(IOrderService orderService, IRepository<Product> productRepository,
        ICurrencyService currencyService, IPriceFormatter priceFormatter, IDateTimeService dateTimeService,
        IContextAccessor contextAccessor)
    {
        _orderService = orderService;
        _productRepository = productRepository;
        _currencyService = currencyService;
        _priceFormatter = priceFormatter;
        _dateTimeService = dateTimeService;
        _contextAccessor = contextAccessor;
    }

    public async Task<CreatorDashboardModel> Build(Domain.Vendors.Vendor vendor, int days)
    {
        var model = new CreatorDashboardModel {
            VendorName = vendor.Name ?? "",
            Days = days,
            HasDescription = !string.IsNullOrWhiteSpace(vendor.Description),
            HasPicture = !string.IsNullOrEmpty(vendor.PictureId),
            PageUrl = PageUrl(vendor)
        };

        var products = _productRepository.Table.Where(x => x.VendorId == vendor.Id);
        model.ProductsCount = products.Count();
        model.PublishedProductsCount = products.Count(x => x.Published);

        var paid = await _orderService.SearchOrders(vendorId: vendor.Id, ps: PaymentStatus.Paid,
            createdFromUtc: DateTime.UtcNow.AddDays(-days));
        model.HasEverSold = paid.Count > 0 ||
                            (await _orderService.SearchOrders(vendorId: vendor.Id, ps: PaymentStatus.Paid,
                                pageSize: 1)).Count > 0;

        var currencies = new Dictionary<string, Currency?>();
        var earnings = new Dictionary<string, double>();
        var byProduct = new Dictionary<string, (string Name, int Quantity, Dictionary<string, double> Amounts)>();

        foreach (var order in paid)
        {
            var code = order.CustomerCurrencyCode ?? order.PrimaryCurrencyCode ?? "";
            var items = order.OrderItems.Where(x => x.VendorId == vendor.Id).ToList();
            if (items.Count == 0) continue;
            model.OrdersCount++;

            foreach (var item in items)
            {
                var amount = item.PriceInclTax;
                earnings[code] = earnings.GetValueOrDefault(code) + amount;
                model.SalesCount += item.Quantity;

                var line = byProduct.TryGetValue(item.ProductId, out var existing)
                    ? existing
                    : (Name: item.ProductId, Quantity: 0, Amounts: new Dictionary<string, double>());
                line.Quantity += item.Quantity;
                line.Amounts[code] = line.Amounts.GetValueOrDefault(code) + amount;
                byProduct[item.ProductId] = line;
            }
        }

        foreach (var (code, amount) in earnings.OrderByDescending(x => x.Value))
            model.Earnings.Add(await Format(amount, code, currencies));

        var names = ProductNames(byProduct.Keys.Concat(paid.Take(RecentSalesShown)
            .SelectMany(o => o.OrderItems.Where(i => i.VendorId == vendor.Id).Select(i => i.ProductId))));

        foreach (var (productId, line) in byProduct.OrderByDescending(x => x.Value.Quantity).Take(TopProductsShown))
            model.TopProducts.Add(new CreatorDashboardModel.TopProduct {
                ProductId = productId,
                Name = names.GetValueOrDefault(productId) ?? line.Name,
                Quantity = line.Quantity,
                Earnings = string.Join(" · ", await Task.WhenAll(line.Amounts.Select(a => Format(a.Value, a.Key, currencies))))
            });

        foreach (var order in paid.OrderByDescending(x => x.CreatedOnUtc).Take(RecentSalesShown))
        {
            var items = order.OrderItems.Where(x => x.VendorId == vendor.Id).ToList();
            if (items.Count == 0) continue;
            model.RecentSales.Add(new CreatorDashboardModel.RecentSale {
                OrderId = order.Id,
                OrderCode = order.Code,
                CreatedOn = _dateTimeService.ConvertToUserTime(order.CreatedOnUtc, DateTimeKind.Utc),
                Products = string.Join(", ", items.Select(i => names.GetValueOrDefault(i.ProductId) ?? "")),
                Amount = await Format(items.Sum(i => i.PriceInclTax),
                    order.CustomerCurrencyCode ?? order.PrimaryCurrencyCode ?? "", currencies)
            });
        }

        return model;
    }

    private string? PageUrl(Domain.Vendors.Vendor vendor)
    {
        if (string.IsNullOrEmpty(vendor.SeName)) return null;
        var host = _contextAccessor.StoreContext.CurrentHost?.Url ?? _contextAccessor.StoreContext.CurrentStore?.Url;
        return string.IsNullOrEmpty(host) ? $"/{vendor.SeName}" : $"{host.TrimEnd('/')}/{vendor.SeName}";
    }

    private Dictionary<string, string> ProductNames(IEnumerable<string> ids)
    {
        var wanted = ids.Distinct().ToList();
        return _productRepository.Table.Where(x => wanted.Contains(x.Id))
            .Select(x => new { x.Id, x.Name }).ToList().ToDictionary(x => x.Id, x => x.Name ?? "");
    }

    private async Task<string> Format(double amount, string code, Dictionary<string, Currency?> currencies)
    {
        if (!currencies.TryGetValue(code, out var currency))
            currencies[code] = currency = await _currencyService.GetCurrencyByCode(code);
        return currency != null ? _priceFormatter.FormatPrice(amount, currency) : $"{code} {amount:N2}";
    }
}
