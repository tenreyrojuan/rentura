using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rentura.Domain.Common;
using Rentura.Persistence.Converters;

namespace Rentura.Persistence.Configurations;

internal static class ValueObjectMappingExtensions
{
    public static void ConfigureAddress<TEntity>(
        this EntityTypeBuilder<TEntity> builder,
        Expression<Func<TEntity, Address?>> navigationExpression,
        bool useOwnedTypesForInMemory)
        where TEntity : class
    {
        if (useOwnedTypesForInMemory)
        {
            builder.OwnsOne(navigationExpression, address =>
            {
                address.Property(a => a.Street)
                    .HasColumnName("address")
                    .HasMaxLength(Address.MaxStreetLength)
                    .IsRequired();

                address.Property(a => a.City)
                    .HasColumnName("city")
                    .HasMaxLength(Address.MaxCityLength)
                    .IsRequired();
            });

            return;
        }

        builder.ComplexProperty(navigationExpression, address =>
        {
            address.Property(a => a.Street)
                .HasColumnName("address")
                .HasMaxLength(Address.MaxStreetLength)
                .IsRequired();

            address.Property(a => a.City)
                .HasColumnName("city")
                .HasMaxLength(Address.MaxCityLength)
                .IsRequired();
        });
    }

    public static void ConfigureMoney<TEntity>(
        this EntityTypeBuilder<TEntity> builder,
        Expression<Func<TEntity, Money?>> navigationExpression,
        string amountColumnName,
        string currencyColumnName,
        bool useOwnedTypesForInMemory)
        where TEntity : class
    {
        if (useOwnedTypesForInMemory)
        {
            builder.OwnsOne(navigationExpression, money =>
            {
                money.Property(m => m.Amount)
                    .HasColumnName(amountColumnName)
                    .HasPrecision(12, 2)
                    .IsRequired();

                money.Property(m => m.Currency)
                    .HasColumnName(currencyColumnName)
                    .HasConversion<CurrencyConverter>()
                    .HasMaxLength(Currency.CodeLength)
                    .IsRequired();
            });

            return;
        }

        builder.ComplexProperty(navigationExpression, money =>
        {
            money.Property(m => m.Amount)
                .HasColumnName(amountColumnName)
                .HasPrecision(12, 2)
                .IsRequired();

            money.Property(m => m.Currency)
                .HasColumnName(currencyColumnName)
                .HasConversion<CurrencyConverter>()
                .HasMaxLength(Currency.CodeLength)
                .IsRequired();
        });
    }
}
