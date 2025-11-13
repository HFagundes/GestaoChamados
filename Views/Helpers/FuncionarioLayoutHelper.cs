using System;
using Microsoft.AspNetCore.Http;

namespace GestaoChamados.Web.Helpers
{
    public class FuncionarioLayoutHelper
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public FuncionarioLayoutHelper(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public string CurrentPath
        {
            get
            {
                var ctx = _httpContextAccessor.HttpContext;
                return ctx?.Request?.Path.Value?.TrimEnd('/') ?? string.Empty;
            }
        }
        public bool IsMenu()
        {
            return string.Equals(CurrentPath, "/Funcionario", StringComparison.OrdinalIgnoreCase)
                || string.Equals(CurrentPath, "/FuncionarioChamados", StringComparison.OrdinalIgnoreCase)
                || string.Equals(CurrentPath, "/FuncionarioChamados/Index", StringComparison.OrdinalIgnoreCase);
        }

        public bool IsActive(string part)
        {
            if (string.IsNullOrEmpty(part))
                return false;

            return CurrentPath.Contains(part, StringComparison.OrdinalIgnoreCase);
        }
    }
}
