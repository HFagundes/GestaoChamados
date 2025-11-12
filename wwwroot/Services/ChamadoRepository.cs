using Dapper;
using Npgsql;

namespace GestaoChamados.Web.Services
{
    public record ChamadoRow(
        int Id, string Nome, string Urgencia, string Assunto, string Descricao, string Situacao, DateTime DataCriacao);

    public record ChamadoDetalhe(
        int Id, string Nome, string Email, string Usuario,
        string Urgencia, string Assunto, string Descricao, string Situacao,
        DateTime DataCriacao, string? Anexo_Caminho);

    public class ChamadoRepository
    {
        private readonly string _connStr;
        public ChamadoRepository(string connStr) => _connStr = connStr;

        public async Task<int> CriarAsync(
            string assunto,
            string descricao,
            string urgencia,
            string situacao,
            string? id_usuario,
            string nome,
            string email,
            string usuario,
            string? anexo_caminho)
        {
            const string sql = @"
INSERT INTO chamados
(assunto, descricao, urgencia, situacao, datacriacao, id_usuario, nome, email, usuario, anexo_caminho)
VALUES
(@assunto, @descricao, @urgencia, @situacao, NOW(), @id_usuario, @nome, @email, @usuario, @anexo_caminho)
RETURNING id;";
            await using var conn = new NpgsqlConnection(_connStr);
            return await conn.ExecuteScalarAsync<int>(sql, new
            {
                assunto,
                descricao,
                urgencia,
                situacao,
                id_usuario,
                nome,
                email,
                usuario,
                anexo_caminho
            });
        }

        public async Task<IEnumerable<ChamadoRow>> ListarPorUsuarioAsync(string idUsuario, string? status)
        {
            var where = "WHERE id_usuario = @idUsuario";
            if (!string.IsNullOrWhiteSpace(status))
                where += " AND situacao = @status";

            var sql = $@"
SELECT id, nome, urgencia, assunto, descricao, situacao, datacriacao
FROM chamados
{where}
ORDER BY datacriacao DESC;";
            await using var conn = new NpgsqlConnection(_connStr);
            return await conn.QueryAsync<ChamadoRow>(sql, new { idUsuario, status });
        }

        public async Task<ChamadoDetalhe?> ObterAsync(int id, string idUsuario)
        {
            const string sql = @"
SELECT id, nome, email, usuario, urgencia, assunto, descricao, situacao, datacriacao, anexo_caminho
FROM chamados
WHERE id = @id AND id_usuario = @idUsuario
LIMIT 1;";
            await using var conn = new NpgsqlConnection(_connStr);
            return await conn.QueryFirstOrDefaultAsync<ChamadoDetalhe>(sql, new { id, idUsuario });
        }

        public async Task<int> ExcluirAsync(int id, string idUsuario)
        {
            const string sql = @"DELETE FROM chamados WHERE id = @id AND id_usuario = @idUsuario;";
            await using var conn = new NpgsqlConnection(_connStr);
            return await conn.ExecuteAsync(sql, new { id, idUsuario });
        }
    }
}
