using Dapper;
using Npgsql;

namespace GestaoChamados.Web.Services
{
    public record ChatMsg(
        long Id,
        int ChamadoId,
        string RemetenteTipo,
        string? RemetenteId,
        string Mensagem,
        DateTime CriadoEm
    );

    public class ChatRepository
    {
        private readonly string _connStr;
        public ChatRepository(string connStr) => _connStr = connStr;

        public async Task<IEnumerable<ChatMsg>> ListarAsync(int chamadoId, DateTime? desde = null, int limit = 200)
        {
            var filtroTempo = desde.HasValue ? "AND criado_em > @desde" : "";
            var sql = $@"
SELECT id,
       chamado_id     AS ChamadoId,
       remetente_tipo AS RemetenteTipo,
       remetente_id   AS RemetenteId,
       mensagem,
       criado_em      AS CriadoEm
FROM chat_mensagens
WHERE chamado_id = @chamadoId {filtroTempo}
ORDER BY criado_em ASC
LIMIT @limit;";
            await using var conn = new NpgsqlConnection(_connStr);
            return await conn.QueryAsync<ChatMsg>(sql, new { chamadoId, desde, limit });
        }

        public async Task<long> EnviarAsync(int chamadoId, string remetenteTipo, string? remetenteId, string mensagem)
        {
            const string sql = @"
INSERT INTO chat_mensagens (chamado_id, remetente_tipo, remetente_id, mensagem, criado_em)
VALUES (@chamadoId, @remetenteTipo, @remetenteId, @mensagem, NOW())
RETURNING id;";
            await using var conn = new NpgsqlConnection(_connStr);
            return await conn.ExecuteScalarAsync<long>(sql, new { chamadoId, remetenteTipo, remetenteId, mensagem });
        }
    }
}
