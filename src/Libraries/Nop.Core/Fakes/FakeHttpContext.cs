using System;
using System.Collections;
using System.Collections.Specialized;
using System.Security.Principal;

using Microsoft.AspNetCore.Http;


namespace Nop.Core.Fakes
{
    public class FakeHttpContext
    {
        private readonly NameValueCollection _cookies;
        private readonly NameValueCollection _formParams;
        private IPrincipal _principal;
        private readonly NameValueCollection _queryStringParams;
        private readonly string _relativeUrl;
        private readonly string _method;
        private readonly NameValueCollection _sessionItems;
        private readonly NameValueCollection _serverVariables;
        private HttpResponse _response;
        private HttpRequest _request;
        private readonly IDictionary _items;
        private readonly HttpContext _httpContext = new DefaultHttpContext();

        public static FakeHttpContext Root()
        {
            return new FakeHttpContext("~/");
        }

        public FakeHttpContext(string relativeUrl, string method)
            : this(relativeUrl, method, null, null, null, null, null, null)
        {
        }

        public FakeHttpContext(string relativeUrl)
            : this(relativeUrl, null, null, null, null, null, null)
        {
        }

        public FakeHttpContext(string relativeUrl,
            IPrincipal principal, NameValueCollection formParams,
            NameValueCollection queryStringParams, NameValueCollection cookies,
            NameValueCollection sessionItems, NameValueCollection serverVariables)
            : this(relativeUrl, null, principal, formParams, queryStringParams, cookies, sessionItems, serverVariables)
        {
        }

        public FakeHttpContext(string relativeUrl, string method,
            IPrincipal principal, NameValueCollection formParams,
            NameValueCollection queryStringParams, NameValueCollection cookies,
            NameValueCollection sessionItems, NameValueCollection serverVariables)
        {
            _relativeUrl = relativeUrl;
            _method = method;
            _principal = principal;
            _formParams = formParams;
            _queryStringParams = queryStringParams;
            _cookies = cookies;
            _sessionItems = sessionItems;
            _serverVariables = serverVariables;

            _items = new Hashtable();
        }

        public HttpRequest Request
        {
            get
            {
                return _request ??
                       new FakeHttpRequest(_relativeUrl, _method, _formParams, _queryStringParams, _cookies, _serverVariables);
            }
        }

        public void SetRequest(HttpRequest request)
        {
            _request = request;
        }

        public HttpResponse Response
        {
            get
            {
                return _response ?? new FakeHttpResponse();
            }
        }

        public void SetResponse(HttpResponse response)
        {
            _response = response;
        }

        public IPrincipal User
        {
            get => _principal;
            set => _principal = value;
        }

        public NameValueCollection Session
        {
            get => _sessionItems;
        }

        public IDictionary Items
        {
            get => _items;
        }

        public bool SkipAuthorization { get; set; }

        public object GetService(Type serviceType)
        {
            return null;
        }

        // Forwarding properties to underlying HttpContext
        public HttpContext Context => _httpContext;
    }
}
