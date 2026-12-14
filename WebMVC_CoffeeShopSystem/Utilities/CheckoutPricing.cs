using System;
using System.Collections.Generic;
using System.Linq;
using WebAPI_CoffeeShop.Models.ModelView;
using WebAPI_CoffeeShop.Utilities;

namespace WebMVC_CoffeeShopSystem.Utilities
{
    /// <summary>One supplier's part of an order, as priced by the server.</summary>
    public class SupplierPrice
    {
        public int IdSupplier { get; set; }
        public string TitleSupplier { get; set; }
        public decimal Subtotal { get; set; }
        public string VoucherId { get; set; }
        public decimal VoucherDiscount { get; set; }
        public decimal AfterVoucher { get { return Subtotal - VoucherDiscount; } }
        public decimal Fee { get; set; }
        /// <summary>Amount owed to the supplier: what the customer pays for this shop minus Cafena's 10% commission.</summary>
        public decimal SupplierPayout { get; set; }
        public int Quantity { get; set; }
    }

    /// <summary>Server-side price of a checkout. The browser never sends amounts; it only chooses carts and vouchers.</summary>
    public class CheckoutPrice
    {
        public List<SupplierPrice> Suppliers { get; set; } = new List<SupplierPrice>();
        public List<int> CartIds { get; set; } = new List<int>();
        public decimal Subtotal { get; set; }
        public decimal SupplierDiscounts { get; set; }
        public string CafenaVoucherId { get; set; }
        public decimal CafenaDiscount { get; set; }
        public decimal Fee { get; set; }
        public decimal Total { get; set; }
        public int Quantity { get; set; }
        /// <summary>Same meaning as the old client-side "priceAdmin": the sum of the supplier payouts.</summary>
        public decimal PriceAdmin { get; set; }

        public string SupplierVoucherIds { get { return string.Join(",", Suppliers.Where(s => s.VoucherId != null).Select(s => s.VoucherId)); } }
        public string SupplierIds { get { return string.Join(",", Suppliers.Select(s => s.IdSupplier)); } }
        public string SupplierPayouts { get { return string.Join(",", Suppliers.Select(s => Money(s.SupplierPayout))); } }
        public string CartIdList { get { return string.Join(",", CartIds); } }

        public static string Money(decimal value)
        {
            return value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    public static class CheckoutPricing
    {
        public const decimal FeeRate = 0.02m;        // service fee on each shop's amount after its voucher
        public const decimal CommissionRate = 0.10m; // Cafena's share of each shop's subtotal
        public const string CafenaOwner = "0";

        /// <summary>Parses "49,48" into distinct positive cart ids. Returns null when the list is malformed.</summary>
        public static List<int> ParseIds(string list)
        {
            var ids = new List<int>();
            foreach (var part in (list ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int id;
                if (!int.TryParse(part.Trim(), out id) || id <= 0)
                {
                    return null;
                }
                if (!ids.Contains(id))
                {
                    ids.Add(id);
                }
            }
            return ids;
        }

        /// <summary>A voucher may be used today by this owner for an amount of at least its minimum.</summary>
        public static bool IsUsable(Voucher v, string owner, decimal amount, DateTime today)
        {
            return v != null
                && v.isActive == 1
                && v.usercreate == owner
                && (v.startDate == null || v.startDate.Value.Date <= today)
                && (v.endDate == null || v.endDate.Value.Date >= today)
                && amount >= (v.condition ?? 0m)
                && (v.discount ?? 0) > 0;
        }

        /// <summary>
        /// Prices the given cart groups (already loaded for the signed-in account) with the requested vouchers.
        /// A requested voucher that is unknown, expired, of another owner or below its minimum is ignored.
        /// </summary>
        public static CheckoutPrice Calculate(IEnumerable<CartView> supplierGroups, IEnumerable<Voucher> requestedVouchers,
            string requestedCafenaVoucherId, DateTime today)
        {
            var vouchers = (requestedVouchers ?? Enumerable.Empty<Voucher>()).Where(v => v != null).ToList();
            var result = new CheckoutPrice();

            foreach (var group in supplierGroups ?? Enumerable.Empty<CartView>())
            {
                var lines = group.cartViews ?? new List<CartView>();
                var supplier = new SupplierPrice
                {
                    IdSupplier = group.idSupplier ?? 0,
                    TitleSupplier = group.titleSupplier,
                    Subtotal = lines.Sum(l => l.Price ?? 0m),
                    Quantity = lines.Sum(l => l.Amount ?? 0),
                };
                result.CartIds.AddRange(lines.Select(l => l.idCart));

                var owner = supplier.IdSupplier.ToString();
                var best = vouchers.Where(v => IsUsable(v, owner, supplier.Subtotal, today))
                    .OrderByDescending(v => v.discount).FirstOrDefault();
                if (best != null)
                {
                    supplier.VoucherId = best.id;
                    supplier.VoucherDiscount = Math.Min(best.discount.Value, supplier.Subtotal);
                }
                supplier.Fee = FeeRate * supplier.AfterVoucher;
                supplier.SupplierPayout = supplier.AfterVoucher - CommissionRate * supplier.Subtotal;
                result.Suppliers.Add(supplier);
            }

            result.Subtotal = result.Suppliers.Sum(s => s.Subtotal);
            result.SupplierDiscounts = result.Suppliers.Sum(s => s.VoucherDiscount);
            result.Quantity = result.Suppliers.Sum(s => s.Quantity);
            // Rounded once on the total, like the checkout page did.
            result.Fee = Math.Round(result.Suppliers.Sum(s => s.Fee), 2, MidpointRounding.AwayFromZero);
            result.PriceAdmin = result.Suppliers.Sum(s => s.SupplierPayout);

            // The Cafena voucher's minimum is compared with the selected subtotal, as on the cart page.
            var cafena = vouchers.FirstOrDefault(v => v.id == requestedCafenaVoucherId);
            if (IsUsable(cafena, CafenaOwner, result.Subtotal, today))
            {
                result.CafenaVoucherId = cafena.id;
                result.CafenaDiscount = Math.Min(cafena.discount.Value, result.Subtotal - result.SupplierDiscounts);
            }

            result.Total = result.Subtotal - result.SupplierDiscounts - result.CafenaDiscount + result.Fee;
            return result;
        }
    }
}
