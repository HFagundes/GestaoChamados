using System;
using Microsoft.AspNetCore.Http;

namespace GestaoChamados.Web.Helpers
{
    public class UsuarioLayoutHelper
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public UsuarioLayoutHelper(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private HttpContext? HttpContext => _httpContextAccessor.HttpContext;

        public string CurrentController =>
            HttpContext?.Request?.RouteValues["controller"]?.ToString() ?? string.Empty;

        public string CurrentAction =>
            HttpContext?.Request?.RouteValues["action"]?.ToString() ?? string.Empty;

        public bool IsCurrent(string controller, string action)
        {
            if (string.IsNullOrEmpty(controller) || string.IsNullOrEmpty(action))
                return false;

            return string.Equals(CurrentController, controller, StringComparison.OrdinalIgnoreCase)
                && string.Equals(CurrentAction, action, StringComparison.OrdinalIgnoreCase);
        }
    }
}
