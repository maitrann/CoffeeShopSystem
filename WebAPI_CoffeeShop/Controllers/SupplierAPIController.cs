using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using WebAPI_CoffeeShop.Interface;
using WebAPI_CoffeeShop.Models.ModelView;
using WebAPI_CoffeeShop.Repositories;
using WebAPI_CoffeeShop.Utilities;

namespace WebAPI_CoffeeShop.Controllers
{
    public class SupplierAPIController : ApiController
    {
		ISupplierRepository _supplierRepository = new SupplierRepository();
		[HttpPost]
		public Supplier RegiterSupplier(Supplier model)
		{
			return _supplierRepository.RegiterSupplier(model);
		}
		[HttpGet]
		public bool checkExistEmail(string emailRegis)
		{
			return _supplierRepository.checkExistEmail(emailRegis);
		}
		[HttpGet]
		public bool checkExistPhone(string phoneRegis)
		{
			return _supplierRepository.checkExistPhone(phoneRegis);
		}
        [HttpGet]
        public bool checkPasswordWithEmail(string email, string password)
        {
            return _supplierRepository.checkPasswordWithEmail(email,password);
        }
		[HttpGet]
        public SupplierView getSupplierLog(string email, string password)
		{
			return _supplierRepository.getSupplierLog(email,password);
		}
        [HttpGet]
        public SupplierView GetSupplierById(int idSupplier)
        {
            return _supplierRepository.GetSupplierById(idSupplier);
        }
        /// <summary>Returns a one-time link token (or null). Only the MVC site calls this (API key); it never reaches a browser.</summary>
        [HttpPost]
        public PasswordTokenResult CreatePasswordToken(PasswordTokenRequest request)
        {
            return request == null ? null : _supplierRepository.CreatePasswordToken(request.email, request.purpose);
        }
        [HttpPost]
        public bool ResetPassword(ResetPasswordRequest request)
        {
            return request != null && _supplierRepository.ResetPassword(request.token, request.password);
        }
        [HttpGet]
        public bool IsPasswordTokenValid(string token)
        {
            return _supplierRepository.IsPasswordTokenValid(token);
        }
    }
}
