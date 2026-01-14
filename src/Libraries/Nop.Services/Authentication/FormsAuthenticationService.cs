using System;
using System.Text;
using Nop.Core.Domain.Customers;
using Nop.Services.Customers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.DataProtection;

#if !NETFRAMEWORK
// Compatibility shim for .NET 10 – provides the members used from System.Web.Security.FormsAuthenticationTicket
internal class FormsAuthenticationTicket
{
    public int Version { get; set; }
    public string Name { get; set; }
    public DateTime Expiration { get; set; }
    public bool IsPersistent { get; set; }
    public string UserData { get; set; }
}
#endif


namespace Nop.Services.Authentication
{
    /// <summary>
    /// Authentication service
    /// </summary>
    public partial class FormsAuthenticationService : IAuthenticationService
    {
        #region Fields

        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ICustomerService _customerService;
        private readonly CustomerSettings _customerSettings;
        private readonly IDataProtectionProvider _dataProtectionProvider;
        private readonly TimeSpan _expirationTimeSpan;
        private const string AuthCookieName = ".NOPCOMMERCE.AUTH";
        private const string CookiePath = "/";

        private Customer _cachedCustomer;

        #endregion

        #region Ctor

        /// <summary>
        /// Ctor
        /// </summary>
        /// <param name="httpContextAccessor">HTTP context accessor</param>
        /// <param name="customerService">Customer service</param>
        /// <param name="customerSettings">Customer settings</param>
        /// <param name="dataProtectionProvider">Data protection provider</param>
        public FormsAuthenticationService(IHttpContextAccessor httpContextAccessor,
            ICustomerService customerService, CustomerSettings customerSettings,
            IDataProtectionProvider dataProtectionProvider)
        {
            this._httpContextAccessor = httpContextAccessor;
            this._customerService = customerService;
            this._customerSettings = customerSettings;
            this._dataProtectionProvider = dataProtectionProvider;
            this._expirationTimeSpan = TimeSpan.FromMinutes(30);
        }

        #endregion

        #region Utilities

        /// <summary>
        /// Get authenticated customer
        /// </summary>
        /// <param name="usernameOrEmail">Username or email</param>
        /// <returns>Customer</returns>
        protected virtual Customer GetAuthenticatedCustomerFromIdentifier(string usernameOrEmail)
        {
            if (String.IsNullOrWhiteSpace(usernameOrEmail))
                return null;
            var customer = _customerSettings.UsernamesEnabled
                ? _customerService.GetCustomerByUsername(usernameOrEmail)
                : _customerService.GetCustomerByEmail(usernameOrEmail);
            return customer;
        }

        /// <summary>
        /// Decrypt authentication ticket
        /// </summary>
        /// <param name="encryptedTicket">Encrypted ticket</param>
        /// <returns>Decrypted ticket data</returns>
        protected virtual string DecryptTicket(string encryptedTicket)
        {
            try
            {
                var protector = _dataProtectionProvider.CreateProtector("Authentication");
                var decryptedBytes = protector.Unprotect(Convert.FromBase64String(encryptedTicket));
                return Encoding.UTF8.GetString(decryptedBytes);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Encrypt authentication ticket
        /// </summary>
        /// <param name="ticketData">Ticket data</param>
        /// <returns>Encrypted ticket</returns>
        protected virtual string EncryptTicket(string ticketData)
        {
            var protector = _dataProtectionProvider.CreateProtector("Authentication");
            var dataBytes = Encoding.UTF8.GetBytes(ticketData);
            var encryptedBytes = protector.Protect(dataBytes);
            return Convert.ToBase64String(encryptedBytes);
        }

        #endregion

        #region Methods

        /// <summary>
        /// Sign in
        /// </summary>
        /// <param name="customer">Customer</param>
        /// <param name="createPersistentCookie">A value indicating whether to create a persistent cookie</param>
        public virtual void SignIn(Customer customer, bool createPersistentCookie)
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null)
                return;

            var now = DateTime.UtcNow.ToLocalTime();
            var usernameOrEmail = _customerSettings.UsernamesEnabled ? customer.Username : customer.Email;

            var ticketData = usernameOrEmail;
            var encryptedTicket = EncryptTicket(ticketData);

            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = httpContext.Request.IsHttps,
                Path = CookiePath
            };

            if (createPersistentCookie)
            {
                cookieOptions.Expires = now.Add(_expirationTimeSpan);
            }

            httpContext.Response.Cookies.Append(AuthCookieName, encryptedTicket, cookieOptions);
            _cachedCustomer = customer;
        }

        /// <summary>
        /// Sign out
        /// </summary>
        public virtual void SignOut()
        {
            _cachedCustomer = null;
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext != null)
            {
                httpContext.Response.Cookies.Delete(AuthCookieName);
            }
        }

        /// <summary>
        /// Get authenticated customer
        /// </summary>
        /// <returns>Customer</returns>
        public virtual Customer GetAuthenticatedCustomer()
        {
            if (_cachedCustomer != null)
                return _cachedCustomer;

            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null || httpContext.Request == null)
                return null;

            if (!httpContext.Request.Cookies.TryGetValue(AuthCookieName, out var encryptedTicket))
                return null;

            var usernameOrEmail = DecryptTicket(encryptedTicket);
            if (string.IsNullOrWhiteSpace(usernameOrEmail))
                return null;

            var customer = GetAuthenticatedCustomerFromIdentifier(usernameOrEmail);
            if (customer != null && customer.Active && !customer.RequireReLogin && !customer.Deleted && customer.IsRegistered())
                _cachedCustomer = customer;
            return _cachedCustomer;
        }

        #endregion

    }
}
