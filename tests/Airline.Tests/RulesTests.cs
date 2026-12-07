using Airline.Web.Models;
using Airline.Web.Services;

namespace Airline.Tests;

public sealed class RulesTests
{
    [Theory]
    [InlineData(9, 11, true)]
    [InlineData(10, 12, true)]
    [InlineData(12, 14, false)]
    [InlineData(8, 10, false)]
    [InlineData(8, 15, true)]
    public void OverlapUsesHalfOpenIntervals(int otherStart, int otherEnd, bool expected)
    {
        var day = new DateTime(2026, 12, 7);
        Assert.Equal(expected, Rules.Overlaps(day.AddHours(10), day.AddHours(12),
            day.AddHours(otherStart), day.AddHours(otherEnd)));
    }

    [Fact]
    public void SeatMapHandlesPartialRowsAndPreservesClassBoundaries()
    {
        var aircraft = new Aircraft { BusinessSeats = 5, EconomySeats = 7 };
        var seats = Rules.SeatMap(aircraft, new HashSet<string> { "3F" });

        Assert.Equal(12, seats.Count);
        Assert.Equal(12, seats.Select(s => s.Code).Distinct().Count());
        Assert.Equal(new[] { "1A", "1C", "1D", "1F", "2A" },
            seats.Where(s => s.Class == CabinClass.Business).Select(s => s.Code));
        Assert.Equal("4A", seats.Last().Code);
        Assert.Equal("3F", Assert.Single(seats, s => s.Occupied).Code);
    }

    [Theory]
    [InlineData(CabinClass.Economy, false, false, 5000)]
    [InlineData(CabinClass.Economy, true, false, 6500)]
    [InlineData(CabinClass.Business, false, true, 10600)]
    [InlineData(CabinClass.Business, true, true, 12100)]
    public void PriceIncludesCabinAndSelectedExtras(CabinClass cabin, bool baggage, bool meal, int amount)
        => Assert.Equal(amount, Rules.Price(5000, cabin, baggage, meal));

    [Fact]
    public void CrewMemberNeedsMedicalApprovalAndAvailability()
    {
        var day = new DateOnly(2026, 12, 7);
        var employee = new Employee { Name = "Сотрудник", MedicalValidThrough = day };
        Rules.ValidateCrewMember(employee, day, true, false);

        Assert.Contains("меддопуск", Assert.Throws<RuleException>(() =>
            Rules.ValidateCrewMember(employee, day.AddDays(1), true, false)).Message);
        Assert.Contains("модели", Assert.Throws<RuleException>(() =>
            Rules.ValidateCrewMember(employee, day, false, false)).Message);
        Assert.Contains("пересекающийся", Assert.Throws<RuleException>(() =>
            Rules.ValidateCrewMember(employee, day, true, true)).Message);
    }

    [Fact]
    public void AirportDayCanBeTwentyThreeOrTwentyFiveHours()
    {
        const string zone = "Europe/Berlin";
        var spring = new DateOnly(2026, 3, 29);
        var autumn = new DateOnly(2026, 10, 25);
        Assert.Equal(23, (Rules.DayStartUtc(spring.AddDays(1), zone) - Rules.DayStartUtc(spring, zone)).TotalHours);
        Assert.Equal(25, (Rules.DayStartUtc(autumn.AddDays(1), zone) - Rules.DayStartUtc(autumn, zone)).TotalHours);
        Assert.Throws<RuleException>(() => Rules.ToUtc(spring, new TimeOnly(2, 30), zone));
        Assert.Throws<RuleException>(() => Rules.ToUtc(autumn, new TimeOnly(2, 30), zone));
    }
}
