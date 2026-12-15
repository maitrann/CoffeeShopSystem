using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Policy;
using System.Web;
using WebAPI_CoffeeShop.Interface;
using WebAPI_CoffeeShop.Models.ModelView;
using WebAPI_CoffeeShop.Utilities;

namespace WebAPI_CoffeeShop.Repositories
{
    public class SupplierRepository : ISupplierRepository
    {
        /// <summary>
        /// Registers a new shop. It starts as Pending (isActive = 0): hidden from buyers and unable to sign in
        /// until Cafena approves it. The shop sets its own password through a one-time link sent after approval;
        /// the random password stored here is never shown to anyone.
        /// </summary>
        public Supplier RegiterSupplier(Supplier model)
        {
            model.avatar = "BLANK";
            model.image = "No Image";
            model.title = ConvertToUnSign.convert(model.title);
            model.address = ConvertToUnSign.convert(model.address);
            model.username = "BLANK";
            model.password = PasswordHasher.HashPassword(SupplierPasswordTokens.NewToken());
            model.requestDate = DateTime.Now;
            model.createDate = DateTime.Now;
            model.isActive = SupplierStatus.Pending;
            model.saltKey = "BLANK";
            using (var context = new CoffeeShopSystemEntities())
            {
                context.Suppliers.Add(model);
                context.SaveChanges();
            }
            return new Supplier { id = model.id, title = model.title, email = model.email, isActive = model.isActive };
        }

        /// <summary>
        /// Creates a one-time password link token for an ACTIVE shop ("setup" after approval, "reset" for forgot password).
        /// Older unused tokens of the shop are voided. Returns null when there is no active shop with that e-mail.
        /// </summary>
        public PasswordTokenResult CreatePasswordToken(string email, string purpose)
        {
            if (string.IsNullOrWhiteSpace(email) || !SupplierPasswordTokens.IsPurpose(purpose))
            {
                return null;
            }
            using (var context = new CoffeeShopSystemEntities())
            {
                var supplier = context.Suppliers.FirstOrDefault(s => s.email == email && s.isActive == SupplierStatus.Active);
                if (supplier == null)
                {
                    return null;
                }
                string token = SupplierPasswordTokens.NewToken();
                DateTime expiresAt = DateTime.UtcNow.Add(SupplierPasswordTokens.Lifetime(purpose));
                using (var tx = context.Database.BeginTransaction())
                {
                    context.Database.ExecuteSqlCommand(
                        "UPDATE dbo.SupplierPasswordToken SET usedAt = SYSUTCDATETIME() WHERE idSupplier = @p0 AND usedAt IS NULL",
                        supplier.id);
                    context.Database.ExecuteSqlCommand(
                        "INSERT INTO dbo.SupplierPasswordToken (idSupplier, tokenHash, purpose, expiresAt) VALUES (@p0, @p1, @p2, @p3)",
                        supplier.id, SupplierPasswordTokens.Hash(token), purpose, expiresAt);
                    tx.Commit();
                }
                return new PasswordTokenResult { token = token, email = supplier.email, title = supplier.title, expiresAtUtc = expiresAt };
            }
        }

        /// <summary>Sets a new password from a valid, unused, unexpired token of an active shop. The token is used up.</summary>
        public bool ResetPassword(string token, string newPassword)
        {
            if (string.IsNullOrWhiteSpace(token) || !SupplierPasswordTokens.IsStrongEnough(newPassword))
            {
                return false;
            }
            string hash = SupplierPasswordTokens.Hash(token);
            using (var context = new CoffeeShopSystemEntities())
            using (var tx = context.Database.BeginTransaction())
            {
                int? idSupplier = context.Database.SqlQuery<int?>(
                    "SELECT t.idSupplier FROM dbo.SupplierPasswordToken t WITH (UPDLOCK) " +
                    "JOIN dbo.Supplier s ON s.id = t.idSupplier " +
                    "WHERE t.tokenHash = @p0 AND t.usedAt IS NULL AND t.expiresAt > SYSUTCDATETIME() AND s.isActive = 1",
                    hash).FirstOrDefault();
                if (idSupplier == null)
                {
                    return false;
                }
                context.Database.ExecuteSqlCommand(
                    "UPDATE dbo.SupplierPasswordToken SET usedAt = SYSUTCDATETIME() WHERE tokenHash = @p0", hash);
                var supplier = context.Suppliers.First(s => s.id == idSupplier.Value);
                supplier.password = PasswordHasher.HashPassword(newPassword);
                context.SaveChanges();
                tx.Commit();
                return true;
            }
        }

        /// <summary>True when the token can still be used (for showing the reset form).</summary>
        public bool IsPasswordTokenValid(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return false;
            }
            using (var context = new CoffeeShopSystemEntities())
            {
                return context.Database.SqlQuery<int>(
                    "SELECT COUNT(*) FROM dbo.SupplierPasswordToken t JOIN dbo.Supplier s ON s.id = t.idSupplier " +
                    "WHERE t.tokenHash = @p0 AND t.usedAt IS NULL AND t.expiresAt > SYSUTCDATETIME() AND s.isActive = 1",
                    SupplierPasswordTokens.Hash(token)).First() > 0;
            }
        }
        public bool checkExistEmail(string emailRegis)
        {
            using (var context = new CoffeeShopSystemEntities())
            {
                var supplier = context.Suppliers.Where(s => s.email == emailRegis).FirstOrDefault();
                if (supplier != null)
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
        }
        public bool checkExistPhone(string phoneRegis)
        {
            using (var context = new CoffeeShopSystemEntities())
            {
                var supplier = context.Suppliers.Where(s => s.phone == phoneRegis).FirstOrDefault();
                if (supplier != null)
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
        }
        public bool checkPasswordWithEmail(string email, string password)
        {
            using (var context = new CoffeeShopSystemEntities())
            {
                var supplier = context.Suppliers.FirstOrDefault(s => s.email == email);
                if (supplier != null && PasswordHasher.VerifyPassword(password, supplier.password))
                {
                    if (!PasswordHasher.IsHashed(supplier.password))
                    {
                        supplier.password = PasswordHasher.HashPassword(password);
                        context.SaveChanges();
                    }
                    return true;
                }
                else
                {
                    return false;
                }
            }
        }

        public SupplierView getSupplierLog(string email, string password)
        {
            SupplierView supplier = new SupplierView();
            using (var context = new CoffeeShopSystemEntities())
            {
                var supplierEntity = context.Suppliers.FirstOrDefault(s => s.email == email & s.isActive == 1);
                if (supplierEntity == null || !PasswordHasher.VerifyPassword(password, supplierEntity.password))
                {
                    return null;
                }

                if (!PasswordHasher.IsHashed(supplierEntity.password))
                {
                    supplierEntity.password = PasswordHasher.HashPassword(password);
                    context.SaveChanges();
                }

                supplier = new SupplierView()
                    {
                        id = supplierEntity.id,
                        avatar = supplierEntity.avatar,
                        image = supplierEntity.image,
                        title = supplierEntity.title,
                        phone = supplierEntity.phone,
                        email = supplierEntity.email,
                        address = supplierEntity.address,
                        username = supplierEntity.username,
                        password = string.Empty,
                        createDate = supplierEntity.createDate,
                        isActive = supplierEntity.isActive,
                    };
            }
            return supplier;
        }
        public SupplierView GetSupplierById(int idSupplier)
        {
            using (var context = new CoffeeShopSystemEntities())
            {
                return context.Suppliers.Where(s => s.id == idSupplier && s.isActive == 1)
                    .Select(s => new SupplierView()
                    {
                        id = s.id,
                        avatar = s.avatar,
                        image = s.image,
                        title = s.title,
                        phone = s.phone,
                        email = s.email,
                        address = s.address,
                        username = s.username,
                        password = string.Empty,
                        createDate = s.createDate,
                        isActive = s.isActive,
                        productCount = s.Products.Count(p => p.isActive == 1)
                    }).FirstOrDefault();
            }
        }
    }
}
