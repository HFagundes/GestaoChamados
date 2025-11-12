using Dapper;
using Npgsql;

namespace GestaoChamados.Web.Services
{
    // DTOs exclusivos do módulo de Funcionário (evita conflito com o módulo do Usuário)
    public record FuncChamadoRow(
        int Id, string Nome, string Urgencia, string Assunto, string Descricao, string Situacao, DateTime DataCriacao);

    public record FuncChamadoDetalhe(
        int Id, string Nome, string Email, string Usuario,
        string Urgencia, string Assunto, string Descricao, string Situacao,
        DateTime DataCriacao, string? Anexo_Caminho);

    public class FuncionarioChamadoRepository
    {
        private readonly string _connStr;
        public FuncionarioChamadoRepository(string connStr) => _connStr = connStr;

        // Lista TODOS os chamados (sem filtrar por id_usuario)
        public async Task<IEnumerable<FuncChamadoRow>> ListarTodosPorSituacaoAsync(string? situacao)
        {
            var where = string.IsNullOrWhiteSpace(situacao) ? "" : "WHERE situacao = @situacao";
            var sql = $@"
SELECT id, nome, urgencia, assunto, descricao, situacao, datacriacao
FROM chamados
{where}
ORDER BY datacriacao DESC;";
            await using var conn = new NpgsqlConnection(_connStr);
            return await conn.QueryAsync<FuncChamadoRow>(sql, new { situacao });
        }

        // Detalhe SEM filtrar dono
        public async Task<FuncChamadoDetalhe?> ObterByIdAsync(int id)
        {
            const string sql = @"
SELECT id, nome, email, usuario, urgencia, assunto, descricao, situacao, datacriacao, anexo_caminho
FROM chamados
WHERE id = @id
LIMIT 1;";
            await using var conn = new NpgsqlConnection(_connStr);
            return await conn.QueryFirstOrDefaultAsync<FuncChamadoDetalhe>(sql, new { id });
        }

        // Atualiza situação (aberto → em andamento → fechado)
        public async Task<int> AtualizarSituacaoAsync(int id, string novaSituacao)
        {
            const string sql = @"UPDATE chamados SET situacao = @novaSituacao WHERE id = @id;";
            await using var conn = new NpgsqlConnection(_connStr);
            return await conn.ExecuteAsync(sql, new { id, novaSituacao });
        }

        // Excluir qualquer chamado por ID (se sua regra permitir)
        public async Task<int> ExcluirByIdAsync(int id)
        {
            const string sql = @"DELETE FROM chamados WHERE id = @id;";
            await using var conn = new NpgsqlConnection(_connStr);
            return await conn.ExecuteAsync(sql, new { id });
        }
    }
}
