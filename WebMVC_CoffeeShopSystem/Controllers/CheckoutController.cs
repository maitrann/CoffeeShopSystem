using PayPal.Api;
using PayPal.Api.OpenIdConnect;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.WebPages;
using WebAPI_CoffeeShop.Models;
using WebAPI_CoffeeShop.Utilities;
using WebGrease.Activities;
using WebMVC_CoffeeShopSystem.Dao;
using WebMVC_CoffeeShopSystem.Repositories;
using WebMVC_CoffeeShopSystem.Utilities;

namespace WebMVC_CoffeeShopSystem.Controllers
{
    public class CheckoutController : Controller
    {
        dynamic callCartDao = CartDao.Instance;
        dynamic callVoucherDao = VoucherDao.Instance;
        dynamic callInvoiceDao = InvoiceDao.Instance;
        private Payment payment;

        // GET: Checkout
        public ActionResult Index(string lsCartCheckout, string lsIdVoucherSupp, string idVoucherCafe, string priceTotal)
        {
            HttpCookie reqCookies = Request.Cookies["userInfo"];
            if (reqCookies != null)
            {
                if (lsCartCheckout != null)
                {
                    int idAccount = reqCookies["userId"].ToString().AsInt();
                    // priceTotal from the URL is ignored: the server prices the order itself.
                    List<WebAPI_CoffeeShop.Models.ModelView.CartView> groups;
                    var price = PriceCheckout(idAccount, lsCartCheckout, lsIdVoucherSupp, idVoucherCafe, out groups);
                    if (price == null)
                    {
                        return Redirect("/Cart");
                    }
                    ViewBag.lsCartCheckout = groups;
                    ViewBag.lsVoucherOfSupp = callVoucherDao.GetVoucherByMulIdVoucher(price.SupplierVoucherIds);
                    ViewBag.voucherCafe = callVoucherDao.GetVoucherByMulIdVoucher(price.CafenaVoucherId ?? "");
                    ViewBag.strIdCart = price.CartIdList;
                    ViewBag.priceTotal = CheckoutPrice.Money(price.Total);
                    ViewBag.pricing = price;
                    ViewBag.delivery = AccountDao.Instance.GetDeliveryInfo(idAccount);
                    return View();
                }
                else
                {
                    return Redirect("/Cart");
                }
            }
            else
            {
                return RedirectToAction("Index", "Signin");
            }

        }
        /// <summary>
        /// Loads the requested carts of this account and prices them on the server.
        /// Returns null when the list is malformed or any cart is not an open cart of this account.
        /// </summary>
        private CheckoutPrice PriceCheckout(int idAccount, string lsIdCart, string supplierVoucherIds, string cafenaVoucherId,
            out List<WebAPI_CoffeeShop.Models.ModelView.CartView> groups)
        {
            groups = null;
            var requested = CheckoutPricing.ParseIds(lsIdCart);
            if (idAccount <= 0 || requested == null || requested.Count == 0)
            {
                return null;
            }
            List<WebAPI_CoffeeShop.Models.ModelView.CartView> loaded = callCartDao.GetCartCheckout(idAccount, string.Join(",", requested));
            groups = loaded ?? new List<WebAPI_CoffeeShop.Models.ModelView.CartView>();
            // GetCartCheckout matches ids by substring, so keep only exactly requested carts.
            foreach (var group in groups)
            {
                group.cartViews = (group.cartViews ?? new List<WebAPI_CoffeeShop.Models.ModelView.CartView>())
                    .Where(c => requested.Contains(c.idCart)).ToList();
            }
            groups = groups.Where(g => g.cartViews.Count > 0).ToList();
            var found = groups.SelectMany(g => g.cartViews).Select(c => c.idCart).Distinct().Count();
            if (found != requested.Count)
            {
                return null;
            }
            var voucherIds = string.Join(",", new[] { supplierVoucherIds, cafenaVoucherId }.Where(s => !string.IsNullOrWhiteSpace(s)));
            List<Voucher> vouchers = callVoucherDao.GetVoucherByMulIdVoucher(voucherIds);
            return CheckoutPricing.Calculate(groups, vouchers, cafenaVoucherId, DateTime.Today);
        }

        /// <summary>
        /// Returns the address to ship to: a saved address of this account, or the typed one after saving it.
        /// Null when nothing usable was given. The invoice keeps the text of the address.
        /// </summary>
        private string ResolveDeliveryAddress(int idAccount, string requested)
        {
            var text = (requested ?? "").Trim();
            if (text.Length == 0)
            {
                return null;
            }
            var info = AccountDao.Instance.GetDeliveryInfo(idAccount);
            var saved = info?.addresses?.FirstOrDefault(a => a.address == text);
            if (saved != null)
            {
                return saved.address;
            }
            var added = AccountDao.Instance.AddAddress(idAccount, text);
            return added?.address;
        }

        // Amount fields (priceTotal, priceSupp, priceAdmin, fee, quantity, lsIdSupplier) are still accepted so old
        // links do not break, but they are ignored: the order is priced again on the server from the cart ids and vouchers.
        public ActionResult PaymentWithPaypal(string priceTotal, string address, string idVoucherS, string idVoucherA, string quantity, string lsIdCart,
            string lsIdSupplier, string priceSupp, string priceAdmin, string fee, string Cancel = null)
        {
            string guid;
            APIContext apiContext;
            try
            {
                //A resource representing a Payer that funds a payment Payment Method as paypal
                //Payer Id will be returned when payment proceeds or click to pay
                string payerId = Request.Params["PayerID"];

                if (string.IsNullOrEmpty(payerId))
                {
                    //this section will be executed first because PayerID doesn't exist
                    //it is returned by the create function call of the payment class

                    // Creating a payment
                    // baseURL is the url on which paypal sendsback the data.
                    string baseURI = Request.Url.Scheme + "://" + Request.Url.Authority +
                                "/CheckOut/PaymentWithPayPal?";

                    //here we are generating guid for storing the paymentID received in session
                    //which will be used in the payment execution

                    HttpCookie payCookie = Request.Cookies["userInfo"];
                    if (payCookie == null)
                    {
                        return RedirectToAction("Index", "Signin");
                    }
                    List<WebAPI_CoffeeShop.Models.ModelView.CartView> payGroups;
                    var price = PriceCheckout(payCookie["userId"].ToString().AsInt(), lsIdCart, idVoucherS, idVoucherA, out payGroups);
                    if (price == null)
                    {
                        return Redirect("/Cart");
                    }
                    // The delivery address must be one of the account's saved addresses, or a new one that is saved now.
                    var deliveryAddress = ResolveDeliveryAddress(payCookie["userId"].ToString().AsInt(), address);
                    if (deliveryAddress == null)
                    {
                        TempData["checkoutError"] = "Please enter a delivery address.";
                        return Redirect("/CheckOut?lsCartCheckout=" + Url.Encode(lsIdCart ?? "") + "&lsIdVoucherSupp=" + Url.Encode(idVoucherS ?? "") + "&idVoucherCafe=" + Url.Encode(idVoucherA ?? ""));
                    }
                    address = deliveryAddress;
                    // Everything stored for the invoice comes from the server-side price, never from the query string.
                    priceTotal = CheckoutPrice.Money(price.Total);
                    idVoucherS = price.SupplierVoucherIds;
                    idVoucherA = price.CafenaVoucherId ?? "";
                    quantity = price.Quantity.ToString();
                    lsIdCart = price.CartIdList;
                    lsIdSupplier = price.SupplierIds;
                    priceSupp = price.SupplierPayouts;
                    priceAdmin = CheckoutPrice.Money(price.PriceAdmin);
                    fee = CheckoutPrice.Money(price.Fee);

                    apiContext = PaypalConfiguration.GetAPIContext();
                    guid = Convert.ToString((new Random()).Next(100000));

                    //CreatePayment function gives us the payment approval url
                    //on which payer is redirected for paypal account payment

                    //var createdPayment = this.CreatePayment(apiContext, baseURI + "guid=" + guid, priceTotal);
                    var createdPayment = this.CreatePayment(apiContext, baseURI + "guid=" + guid, priceTotal);
                    //get links returned from paypal in response to Create function call

                    var links = createdPayment.links.GetEnumerator();

                    string paypalRedirectUrl = null;

                    while (links.MoveNext())
                    {
                        Links lnk = links.Current;

                        if (lnk.rel.ToLower().Trim().Equals("approval_url"))
                        {
                            //saving the payapalredirect URL to which user will be redirected for payment
                            paypalRedirectUrl = lnk.href;
                        }
                    }

                    // saving the paymentID in the key guid
                    Session.Add(guid, createdPayment.id);
                    Session.Add("priceTotalSs", priceTotal);
                    Session.Add("addressSs", address);
                    Session.Add("idVoucherSSs", idVoucherS);
                    Session.Add("idVoucherASs", idVoucherA);
                    Session.Add("quantitySs", quantity);
                    Session.Add("lsIdCartSs", lsIdCart);
                    Session.Add("lsIdSupplierSs", lsIdSupplier);
                    Session.Add("priceSuppSs", priceSupp);
                    Session.Add("priceAdminSs", priceAdmin);
                    Session.Add("feeSs", fee);
                    return Redirect(paypalRedirectUrl);
                }
                else
                {
                    // This function exectues after receving all parameters for the payment
                    guid = Request.Params["guid"];

                    apiContext = PaypalConfiguration.GetAPIContext();
                    var executedPayment = ExecutePayment(apiContext, payerId, Session[guid] as string);

                    //callHandle.modelInvoice.idPayment = Session[guid] as string;

                    //If executed payment failed then we will show payment failure message to user
                    if (executedPayment.state.ToLower() != "approved")
                    {
                        return RedirectToAction("Index", "Home");
                    }
                    // The paid amount must be the amount this server asked for.
                    var paidTotal = executedPayment.transactions?.FirstOrDefault()?.amount?.total;
                    if (paidTotal == null || paidTotal != Session.Contents["priceTotalSs"] as string)
                    {
                        return RedirectToAction("Index", "Home");
                    }
                }
            }
            catch (Exception)
            {
                return RedirectToAction("Index", "Home");
            }
            //on successful payment, show success page to user.
            var priceTotalSs = Session.Contents["priceTotalSs"] as string;
            var addressSs = Session.Contents["addressSs"] as string;
            var idVoucherSSs = Session.Contents["idVoucherSSs"] as string;
            var idVoucherASs = Session.Contents["idVoucherASs"] as string;
            var quantitySs = Session.Contents["quantitySs"] as string;
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            var stringChars = new char[6];
            var random = new Random();
            for (int i = 0; i < stringChars.Length; i++)
            {
                stringChars[i] = chars[random.Next(chars.Length)];
            }
            var finalString = new String(stringChars);

            var codeInvoice = "IV" + DateTime.Now.ToString("yyyyMMdd") + finalString;
            var lsIdCartSs = Session.Contents["lsIdCartSs"] as string;
            var lsIdSupplierSs = Session.Contents["lsIdSupplierSs"] as string;
            var priceSuppSs = Session.Contents["priceSuppSs"] as string;
            var priceAdminSs = Session.Contents["priceAdminSs"] as string;
            var feeSs = Session.Contents["feeSs"] as string;
            ObjectInvoice callHandle = handleObjectInvoice(priceTotalSs, addressSs, idVoucherSSs, idVoucherASs, quantitySs,
                                   lsIdCartSs, lsIdSupplierSs, priceSuppSs, priceAdminSs, feeSs);
            callHandle.modelInvoice.idPayment = Session[guid] as string;
            callHandle.modelInvoice.codeInvoice = codeInvoice;
            callInvoiceDao.InsertInvoice(callHandle);
            callCartDao.UpdateCartCheckout(lsIdCartSs);
            return RedirectToAction("Index", "Orders", new { checkout = "done" });
        }
        private Payment ExecutePayment(APIContext apiContext, string payerId, string paymentId)
        {
            var paymentExecution = new PaymentExecution() { payer_id = payerId };
            this.payment = new Payment() { id = paymentId };
            return this.payment.Execute(apiContext, paymentExecution);
        }
        private ObjectInvoice handleObjectInvoice(string priceTotal, string address, string idVoucherS, string idVoucherA, string quantity, string lsIdCart,
            string lsIdSupplier, string priceSupp, string priceAdmin, string fee)
        {
            HttpCookie reqCookies = Request.Cookies["userInfo"];
            ObjectInvoice objectInvoice = new ObjectInvoice();
            objectInvoice.modelInvoice.idAccount = reqCookies["userId"].ToString().AsInt();
            objectInvoice.modelInvoice.address = address;
            objectInvoice.modelInvoice.totalPrice = priceTotal.AsDecimal();
            objectInvoice.modelInvoice.idVoucherS = idVoucherS;
            objectInvoice.modelInvoice.idVoucherA = idVoucherA;
            objectInvoice.modelInvoice.createDate = DateTime.Now;
            objectInvoice.modelInvoice.Quantity = quantity.AsInt();
            objectInvoice.modelInvoice.isStatus = 0;

            string[] strIdCart = lsIdCart.Split(',');
            foreach (var idCart in strIdCart)
            {
                InvoiceDetail detail = new InvoiceDetail();
                detail.idCart = (idCart.AsInt());
                detail.isStatus = 0;
                objectInvoice.modelInvoiceDetail.Add(detail);
            }

            string[] strIdSupp = lsIdSupplier.Split(',');
            string[] strPriceSupp = priceSupp.Split(',');
            for (int i = 0; i < strIdSupp.Length; i++)
            {
                InvoiceSupplier invoiceSupplier = new InvoiceSupplier();
                invoiceSupplier.idSupplier = strIdSupp[i].AsInt();
                for (global::System.Int32 j = i; j < strPriceSupp.Length;)
                {
                    invoiceSupplier.price = strPriceSupp[j].AsDecimal();
                    break;
                }
                invoiceSupplier.createDate = DateTime.Now;
                invoiceSupplier.status = 0;
                objectInvoice.modelInvoiceSupplier.Add(invoiceSupplier);
            }

            objectInvoice.modelInvoiceAdmin.price = priceAdmin.AsDecimal();
            objectInvoice.modelInvoiceAdmin.createDate = DateTime.Now;
            objectInvoice.modelInvoiceAdmin.status = 0;
            objectInvoice.modelInvoiceAdmin.feeService = fee.AsDecimal();
            return objectInvoice;
        }
        private Payment CreatePayment(APIContext apiContext, string redirectUrl, string priceTotal)
        {
            //create itemlist and add item objects to it
            //var itemList = new ItemList() { items = new List<Item>() };

            //itemList.items.Add(new Item()
            //{
            //    name = item2.titleProd,
            //    currency = "USD",
            //    price = item2.UnitPrice.ToString(),
            //    quantity = item2.Amount.ToString(),
            //    sku = "sku"
            //});

            var payer = new Payer() { payment_method = "paypal" };

            // Configure Redirect Urls here with RedirectUrls object
            var redirUrls = new RedirectUrls()
            {
                cancel_url = redirectUrl + "&Cancel=true",
                return_url = redirectUrl
            };

            // Adding Tax, shipping and Subtotal details
            //var calcSubTotal = 0;
            //foreach (var item in lstCheckout)
            //{
            //    foreach (var item2 in item.cartViews)
            //    {
            //        calcSubTotal += (Convert.ToInt16(item2.UnitPrice) * Convert.ToInt16(item2.Amount));
            //    }
            //}
            var details = new Details()
            {
                //tax = fee,
                //subtotal = itemList.items.Sum(s => Convert.ToInt16(s.price) * Convert.ToInt16(s.quantity)).ToString(),
                //subtotal = calcSubTotal.ToString(),
            };

            //Final amount with details
            var amount = new Amount()
            {
                currency = "USD",
                //total = (Convert.ToDouble(details.tax) + Convert.ToDouble(details.subtotal)).ToString(), // Total must be equal to sum of tax, shipping and subtotal.
                total = priceTotal,
                details = details
            };

            var transactionList = new List<Transaction>();
            // Adding description about the transaction
            transactionList.Add(new Transaction()
            {
                description = "Transaction Payment Cafena with Paypal",
                invoice_number = Convert.ToString((new Random()).Next(100000)), //Generate an Invoice No
                amount = amount,
                //item_list = itemList
            });
            this.payment = new Payment()
            {
                intent = "sale",
                payer = payer,
                transactions = transactionList,
                redirect_urls = redirUrls
            };

            // Create a payment using a APIContext
            return this.payment.Create(apiContext);
        }

    }
}
