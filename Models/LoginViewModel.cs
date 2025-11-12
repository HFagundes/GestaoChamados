namespace GestaoChamados.Web.Models
{
    public class LoginViewModel
    {
        public string? Usuario { get; set; }
        public string? Senha { get; set; }
        public bool LembrarMe { get; set; }
        public string? ReturnUrl { get; set; }
        public string? Erro { get; set; }
    }
}
