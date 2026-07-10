using System;
using System.Collections.Generic;
using SaaSPlatform.Core.Entities;

namespace SaaSPlatform.Core.Helpers
{
    public static class CalculationHelper
    {
        public static void RecalculateInvoice(Invoice invoice, string region, List<TaxConfiguration> taxConfigs)
        {
            decimal subTotal = 0;
            decimal totalItemDiscounts = 0;
            decimal totalTaxAmount = 0;

            foreach (var item in invoice.Items)
            {
                if (item.Product == null) continue;
                if (item.UnitPrice == 0)
                {
                    item.UnitPrice = invoice.SaleType == "Wholesale" ? item.Product.WholesalePrice : item.Product.UnitPrice;
                }
                if (item.ItemDiscountPercentage > 0 && item.ItemDiscountAmount == 0)
                {
                    item.ItemDiscountAmount = item.UnitPrice * (item.ItemDiscountPercentage / 100m);
                }
                decimal lineDiscount = item.ItemDiscountAmount * item.Quantity;
                totalItemDiscounts += lineDiscount;
                decimal rawLineTotal = item.UnitPrice * item.Quantity;
                subTotal += rawLineTotal;
                decimal taxableAmount = rawLineTotal - lineDiscount;

                decimal taxRate = 0;
                var taxConfig = taxConfigs.Find(tc => tc.Region.Equals(region, StringComparison.OrdinalIgnoreCase) && tc.ProductCategory.Equals(item.Product.Category, StringComparison.OrdinalIgnoreCase));
                if (taxConfig == null) taxConfig = taxConfigs.Find(tc => tc.ProductCategory.Equals(item.Product.Category, StringComparison.OrdinalIgnoreCase));
                if (taxConfig == null) taxConfig = taxConfigs.Find(tc => tc.Region.Equals(region, StringComparison.OrdinalIgnoreCase));
                if (taxConfig != null) taxRate = taxConfig.TaxRatePercentage;

                item.TaxRatePercentage = taxRate;
                item.TaxAmount = Math.Round(taxableAmount * (taxRate / 100m), 2);
                item.LineTotal = Math.Round(taxableAmount + item.TaxAmount, 2);
                totalTaxAmount += item.TaxAmount;
            }

            invoice.SubTotal = subTotal;
            invoice.TotalItemDiscounts = totalItemDiscounts;
            decimal overallTaxableSubtotal = subTotal - totalItemDiscounts;
            if (invoice.BillLevelDiscountPercentage > 0 && invoice.BillLevelDiscountAmount == 0)
            {
                invoice.BillLevelDiscountAmount = overallTaxableSubtotal * (invoice.BillLevelDiscountPercentage / 100m);
            }
            invoice.BillDiscountValue = invoice.BillLevelDiscountAmount;
            invoice.TotalTaxAmount = totalTaxAmount;
            invoice.NetTotal = Math.Round(overallTaxableSubtotal - invoice.BillDiscountValue + totalTaxAmount, 2);
        }
    }
}