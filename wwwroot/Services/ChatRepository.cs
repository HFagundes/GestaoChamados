using Dapper;
using Npgsql;

namespace GestaoChamados.Web.Services
{
    public record ChatMsg(
        long Id,
        int ChamadoId,
        string? IdFuncionario,
        string Mensagem,
        DateTime DataAcao
    );

    public class ChatRepository
    {
        private readonly string _connStr;

        public ChatRepository(string connStr)
        {
            _connStr = connStr;
        }

        // Lista o histórico de mensagens do chamado
        public async Task<IEnumerable<ChatMsg>> ListarAsync(int chamadoId, DateTime? desde = null, int limit = 200)
        {
            var filtroTempo = desde.HasValue ? "AND data_acao > @desde" : "";
            var sql = $@"
SELECT 
    id,
    id_funcionario AS IdFuncionario,
    data_acao AS Data
    @chamadoId AS ChamadoId
FROM historico_chamados
WHERE id = @chamadoId {filtroTempo}
ORDER BY data_acao ASC
LIMIT @limit;";

            await using var conn = new NpgsqlConnection(_connStr);
            return await conn.QueryAsync<ChatMsg>(sql, new { chamadoId, desde, limit });
        }

        // Insere nova mensagem no histórico
        public async Task<long> EnviarAsync(int chamadoId, string remetenteTipo, string? idFuncionario, string mensagem)
        {
            const string sql = @"
INSERT INTO historico_chamados (id_funcionario, mensagem, data_acao)
VALUES (@idFuncionario, @mensagem, NOW())
RETURNING id;";

            await using var conn = new NpgsqlConnection(_connStr);
            return await conn.ExecuteScalarAsync<long>(sql, new { idFuncionario, mensagem });
        }
    }
}
