using Grand.Domain.Catalog;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Grand.Domain.Tests.Catalog;

[TestClass]
public class CreatorKindExtensionsTests
{
    [TestMethod]
    [DataRow(CreatorKind.File, true, false)]
    [DataRow(CreatorKind.Content, false, false)]
    [DataRow(CreatorKind.Physical, false, true)]
    public void ApplyCreatorKind_SetsDownloadAndShipping(CreatorKind kind, bool download, bool shipped)
    {
        var product = new Product { CreatorKind = kind, IsDownload = !download, IsShipEnabled = !shipped };

        product.ApplyCreatorKind();

        Assert.AreEqual(download, product.IsDownload);
        Assert.AreEqual(shipped, product.IsShipEnabled);
    }

    [TestMethod]
    public void ApplyCreatorKind_Ticket_SellsItsSeatsUntilTheEventStarts()
    {
        var startsOn = new DateTime(2027, 2, 14, 16, 0, 0, DateTimeKind.Utc);
        var product = new Product {
            CreatorKind = CreatorKind.Ticket,
            EventStartsOnUtc = startsOn,
            EventVenue = "Lusaka Playhouse",
            BackorderModeId = BackorderMode.AllowQtyBelowZero
        };

        product.ApplyCreatorKind();

        Assert.AreEqual(ManageInventoryMethod.ManageStock, product.ManageInventoryMethodId);
        Assert.AreEqual(BackorderMode.NoBackorders, product.BackorderModeId);
        Assert.AreEqual(startsOn, product.AvailableEndDateTimeUtc);
        Assert.IsFalse(product.IsShipEnabled);
        Assert.IsFalse(product.IsDownload);
        Assert.AreEqual("Lusaka Playhouse", product.EventVenue);
    }

    [TestMethod]
    public void ApplyCreatorKind_OnlineTicket_HasNoVenue()
    {
        var product = new Product { CreatorKind = CreatorKind.Ticket, EventIsOnline = true, EventVenue = "Old hall" };

        product.ApplyCreatorKind();

        Assert.IsNull(product.EventVenue);
    }

    [TestMethod]
    public void ApplyCreatorKind_NotATicket_LeavesStockAndSaleDatesAlone()
    {
        var product = new Product {
            CreatorKind = CreatorKind.File,
            ManageInventoryMethodId = ManageInventoryMethod.DontManageStock,
            EventStartsOnUtc = DateTime.UtcNow
        };

        product.ApplyCreatorKind();

        Assert.AreEqual(ManageInventoryMethod.DontManageStock, product.ManageInventoryMethodId);
        Assert.IsNull(product.AvailableEndDateTimeUtc);
    }

    [TestMethod]
    public void ApplyCreatorKind_Membership_IsBilledEveryMonthUntilCancelled()
    {
        var product = new Product {
            CreatorKind = CreatorKind.Membership, RecurringCycleLength = 3,
            RecurringCyclePeriodId = RecurringCyclePeriod.Years, RecurringTotalCycles = 5
        };

        product.ApplyCreatorKind();

        Assert.IsTrue(product.IsRecurring);
        Assert.AreEqual(1, product.RecurringCycleLength);
        Assert.AreEqual(RecurringCyclePeriod.Months, product.RecurringCyclePeriodId);
        Assert.AreEqual(0, product.RecurringTotalCycles);
        Assert.IsFalse(product.IsDownload);
        Assert.IsFalse(product.IsShipEnabled);
    }

    [TestMethod]
    public void ApplyCreatorKind_OtherKinds_AreChargedOnce()
    {
        var product = new Product { CreatorKind = CreatorKind.Content, IsRecurring = true };

        product.ApplyCreatorKind();

        Assert.IsFalse(product.IsRecurring);
    }

    [TestMethod]
    public void ApplyCreatorKind_Booking_IsSoldBySlots()
    {
        var product = new Product { CreatorKind = CreatorKind.Booking, Interval = 30, IntervalUnitId = IntervalUnit.Minute };

        product.ApplyCreatorKind();

        Assert.AreEqual(ProductType.Reservation, product.ProductTypeId);
        Assert.AreEqual(30, product.Interval);
        Assert.IsFalse(product.IsShipEnabled);
        Assert.IsFalse(product.IsDownload);
    }

    [TestMethod]
    public void ApplyCreatorKind_BookingWithoutALength_LastsOneUnit()
    {
        var product = new Product { CreatorKind = CreatorKind.Booking, Interval = 0 };

        product.ApplyCreatorKind();

        Assert.AreEqual(1, product.Interval);
    }

    [TestMethod]
    public void EveryKindHasAProfile()
    {
        foreach (var kind in Enum.GetValues<CreatorKind>())
            Assert.AreEqual(kind, kind.Profile().Kind);
    }

    [TestMethod]
    public void OnlyKindsWithWhatTheyDeliverBuiltCanBePicked()
    {
        CollectionAssert.AreEqual(new[] { CreatorKind.File, CreatorKind.Content, CreatorKind.Physical, CreatorKind.Course, CreatorKind.Ticket, CreatorKind.Booking, CreatorKind.Membership },
            CreatorKindExtensions.Available.ToArray());
        Assert.IsFalse(((CreatorKind)999).IsAvailable());
    }

    [TestMethod]
    [DataRow(CreatorKind.Content, false, false, ProductType.SimpleProduct, CreatorKind.Content)]
    [DataRow(CreatorKind.File, true, false, ProductType.SimpleProduct, CreatorKind.File)]
    [DataRow(CreatorKind.File, false, true, ProductType.SimpleProduct, CreatorKind.Physical)]
    [DataRow(CreatorKind.File, false, false, ProductType.GroupedProduct, CreatorKind.Physical)]
    public void ShownKind_TellsWhatAProductIs(CreatorKind kind, bool download, bool shipped, ProductType type,
        CreatorKind expected)
    {
        var product = new Product { CreatorKind = kind, IsDownload = download, IsShipEnabled = shipped, ProductTypeId = type };

        Assert.AreEqual(expected, product.ShownKind());
    }

    [TestMethod]
    public void ShownKind_SavedBeforeKindsAndNeitherDownloadedNorShipped_IsUnknown()
    {
        Assert.IsNull(new Product { CreatorKind = CreatorKind.File }.ShownKind());
    }
}
