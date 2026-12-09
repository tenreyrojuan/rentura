using Rentura.Domain.Common;
using Rentura.Domain.Leasing;

namespace Rentura.Domain.UnitTests.Common;

public sealed class ValueObjectsTests
{
    [Fact]
    public void Email_Create_ShouldTrimAndLowercaseValidAddress()
    {
        var result = Email.Create("  Propietario@Rentura.LOCAL  ");

        Assert.True(result.IsSuccess);
        Assert.Equal("propietario@rentura.local", result.Value.Value);
        Assert.Equal("propietario@rentura.local", result.Value.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("sin-arroba")]
    [InlineData("sin-dominio@")]
    [InlineData("@sin-usuario.com")]
    [InlineData("con espacio@dominio.com")]
    public void Email_Create_WhenInvalid_ShouldFail(string? raw)
    {
        var result = Email.Create(raw);

        Assert.True(result.IsFailure);
        Assert.Equal(CommonErrors.EmailInvalid, result.Error);
    }

    [Fact]
    public void Email_Create_WhenExceedsMaxLength_ShouldFail()
    {
        var tooLong = new string('a', 245) + "@rentura.io";
        var result = Email.Create(tooLong);

        Assert.True(result.IsFailure);
        Assert.Equal(CommonErrors.EmailInvalid, result.Error);
    }

    [Fact]
    public void PersonName_Create_ShouldTrimAndValidateBounds()
    {
        var valid = PersonName.Create("  Alex Propietario  ");
        Assert.True(valid.IsSuccess);
        Assert.Equal("Alex Propietario", valid.Value.Value);

        Assert.True(PersonName.Create("A").IsFailure);
        Assert.True(PersonName.Create("   ").IsFailure);
        Assert.True(PersonName.Create(new string('x', PersonName.MaxLength + 1)).IsFailure);
    }

    [Fact]
    public void Currency_Create_ShouldUppercaseAndValidateIsoCode()
    {
        var result = Currency.Create(" ars ");

        Assert.True(result.IsSuccess);
        Assert.Equal("ARS", result.Value.Code);
        Assert.Equal(Currency.Ars, result.Value);

        Assert.True(Currency.Create("AR").IsFailure);
        Assert.True(Currency.Create("AR1").IsFailure);
        Assert.True(Currency.Create("ARSS").IsFailure);
        Assert.True(Currency.Create(null).IsFailure);
    }

    [Fact]
    public void Money_CreateAddMultiplyAndRound_ShouldEnforceInvariants()
    {
        var negative = Money.Create(-1m);
        Assert.True(negative.IsFailure);
        Assert.Equal(CommonErrors.MoneyNegative, negative.Error);

        var baseAmount = Money.Create(1234.567m).Value;
        Assert.Equal(1234.57m, baseAmount.Amount);
        Assert.Equal(Currency.Ars, baseAmount.Currency);

        var otherArs = Money.Create(100.43m).Value;
        var sum = baseAmount.Add(otherArs);
        Assert.True(sum.IsSuccess);
        Assert.Equal(1335.00m, sum.Value.Amount);

        var usd = Money.Create(50m, Currency.Create("USD").Value).Value;
        Assert.Equal(CommonErrors.MoneyCurrencyMismatch, baseAmount.Add(usd).Error);

        var multiplied = baseAmount.Multiply(1.5m);
        Assert.True(multiplied.IsSuccess);
        Assert.Equal(1851.86m, multiplied.Value.Amount);
        Assert.True(baseAmount.Multiply(-0.5m).IsFailure);

        var amountToRound = Money.Create(1254.50m).Value;
        Assert.Equal(1254.50m, amountToRound.Round(RoundingRule.None).Amount);
        Assert.Equal(1255m, amountToRound.Round(RoundingRule.WholePeso).Amount);
        Assert.Equal(1250m, amountToRound.Round(RoundingRule.TenPesos).Amount);
        Assert.Equal(1300m, amountToRound.Round(RoundingRule.HundredPesos).Amount);
    }

    [Fact]
    public void Address_Create_ShouldNormalizeAndValidateStreetAndCity()
    {
        var result = Address.Create("  Av. Belgrano 1200  ", "  San Miguel de Tucumán  ");

        Assert.True(result.IsSuccess);
        Assert.Equal("Av. Belgrano 1200", result.Value.Street);
        Assert.Equal("San Miguel de Tucumán", result.Value.City);
        Assert.Equal("Av. Belgrano 1200, San Miguel de Tucumán", result.Value.ToString());

        Assert.True(Address.Create("", "Tucumán").IsFailure);
        Assert.True(Address.Create("Calle 1", "").IsFailure);
        Assert.True(Address.Create(new string('a', 256), "Tucumán").IsFailure);
        Assert.True(Address.Create("Calle 1", new string('a', 121)).IsFailure);
    }

    [Fact]
    public void Slug_Create_ShouldNormalizeAndValidatePattern()
    {
        var valid = Slug.Create("  Rentura-Demo-2026 ");
        Assert.True(valid.IsSuccess);
        Assert.Equal("rentura-demo-2026", valid.Value.Value);

        Assert.True(Slug.Create("a").IsFailure);
        Assert.True(Slug.Create("-invalido").IsFailure);
        Assert.True(Slug.Create("con espacios").IsFailure);
        Assert.True(Slug.Create("con--doble").IsFailure);
    }

    [Fact]
    public void CultureCode_Create_ShouldCanonicalizeKnownCulturesAndRejectInvalid()
    {
        var valid = CultureCode.Create("es-ar");
        Assert.True(valid.IsSuccess);
        Assert.Equal("es-AR", valid.Value.Value);
        Assert.Equal(CultureCode.Default, valid.Value);

        Assert.True(CultureCode.Create("").IsFailure);
        Assert.True(CultureCode.Create("xx-ZZ").IsFailure);
        Assert.True(CultureCode.Create("no-existe-cultura").IsFailure);
    }
}
