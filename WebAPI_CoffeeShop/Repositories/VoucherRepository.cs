using System;
using System.Collections.Generic;
using System.Linq;
using WebAPI_CoffeeShop.Interface;
using WebAPI_CoffeeShop.Utilities;

namespace WebAPI_CoffeeShop.Repositories
{
    public class VoucherRepository : IVoucherRepository
    {
        /// <summary>
        /// Vouchers of one owner (0 = Cafena, otherwise the supplier id) that can be used today:
        /// active and inside their start/end dates (the end date is inclusive).
        /// </summary>
        private static IQueryable<Voucher> UsableVouchers(CoffeeShopSystemEntities context, int userCreate)
        {
            var today = DateTime.Today;
            var owner = userCreate.ToString();
            return context.Vouchers.Where(v => v.isActive == 1 && v.usercreate == owner
                && (v.startDate == null || v.startDate <= today)
                && (v.endDate == null || v.endDate >= today));
        }

        public List<Voucher> CartGetVoucherToSelect(int userCreate, decimal? priceCartSupp)
        {
            using (var context = new CoffeeShopSystemEntities())
            {
                var usable = UsableVouchers(context, userCreate).OrderByDescending(v => v.discount).ToList();
                // Vouchers whose minimum is met come first, then the others (shown disabled).
                var canApply = usable.Where(v => priceCartSupp >= v.condition).Select(Copy);
                var noCanApply = usable.Where(v => !(priceCartSupp >= v.condition)).Select(Copy);
                return canApply.Concat(noCanApply).ToList();
            }
        }

        public Voucher CartAutoOneVoucherToSelect(int userCreate, decimal? priceCartSupp)
        {
            using (var context = new CoffeeShopSystemEntities())
            {
                return UsableVouchers(context, userCreate)
                    .Where(v => v.condition <= priceCartSupp)
                    .OrderByDescending(v => v.discount).ThenBy(v => v.condition)
                    .FirstOrDefault();
            }
        }

        public Voucher CartIntroVoucherToSelect(int userCreate, decimal? priceCartSupp)
        {
            using (var context = new CoffeeShopSystemEntities())
            {
                return UsableVouchers(context, userCreate)
                    .Where(v => v.condition > priceCartSupp)
                    .OrderBy(v => v.discount).ThenBy(v => v.condition)
                    .FirstOrDefault();
            }
        }

        /// <summary>Looks vouchers up by exact id from a comma-separated list (no date filter: callers validate).</summary>
        public List<Voucher> GetVoucherByMulIdVoucher(string idVoucher)
        {
            var ids = (idVoucher ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim()).Where(s => s.Length > 0).Distinct().ToList();
            if (ids.Count == 0)
            {
                return new List<Voucher>();
            }
            using (var context = new CoffeeShopSystemEntities())
            {
                return context.Vouchers.Where(v => ids.Contains(v.id)).ToList();
            }
        }

        private static Voucher Copy(Voucher item)
        {
            return new Voucher
            {
                id = item.id,
                condition = item.condition,
                discount = item.discount,
                usercreate = item.usercreate,
                startDate = item.startDate,
                endDate = item.endDate,
                isActive = item.isActive,
                used = item.used,
                idenVou = item.idenVou,
            };
        }
    }
}
