using App.Dados;
using App.Models;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers
{
    [ApiController]
    [Route("api/obras/{id:int}/dias/{data}")]
    public class DiasController : ControllerBase
    {
        private static readonly string?[] Climas = { null, "sol", "nuvem", "chuva" };

        private readonly IDiario _diario;

        public DiasController(IDiario diario)
        {
            _diario = diario;
        }

        /// <summary>Os dias com registro em um mês ("yyyy-MM"), para o calendário.</summary>
        [HttpGet("~/api/obras/{id:int}/dias")]
        public ActionResult<IEnumerable<ResumoDia>> Mes(int id, string mes)
        {
            if (!Vale(id, mes + "-01"))
                return NotFound();

            return Ok(_diario.Mes(id, mes));
        }

        /// <summary>Para abrir a folha sem escolher o dia.</summary>
        [HttpGet("~/api/ultimo-dia")]
        public ActionResult<DiaRegistrado> Ultimo(int? obra = null)
        {
            var dia = _diario.UltimoDia(obra);
            return dia == null ? NotFound() : dia;
        }

        [HttpGet]
        public ActionResult<RegistroDia> Ler(int id, string data)
        {
            if (!Vale(id, data))
                return NotFound();

            return _diario.Ler(id, data).Registro;
        }

        [HttpGet("folha")]
        public ActionResult<Dia> Folha(int id, string data)
        {
            if (!Vale(id, data))
                return NotFound();

            return _diario.Ler(id, data);
        }

        [HttpPut]
        public IActionResult Gravar(int id, string data, RegistroDia registro)
        {
            var obra = _diario.Obra(id);
            if (obra == null || !Relogio.Ler(data, out _))
                return NotFound();

            bool valido = Climas.Contains(registro.Manha)
                && Climas.Contains(registro.Tarde)
                && registro.Equipe.Count <= 30
                && registro.Equipe.All(e => e.Key.Length <= 40 && e.Value >= 0 && e.Value <= 999)
                && registro.Servicos.Count <= 500
                && registro.Servicos.All(s => s.Andar >= 0 && s.Andar < obra.Andares
                    && s.Etapa >= 0 && s.Etapa <= 3)
                && (registro.Ocorrencias?.Length ?? 0) <= 2000
                && (!registro.Parado || (registro.Manha == "chuva" && registro.Tarde == "chuva"));

            if (!valido)
                return BadRequest();

            return _diario.Gravar(id, data, registro, out int versao) switch
            {
                Resultado.Ok => Ok(new { versao }),
                Resultado.Assinado => Problem("O dia já foi assinado e não muda mais.", statusCode: 409),
                Resultado.Andar => Problem("Um dos andares não existe mais nesta obra.", statusCode: 409),
                _ => Problem("Outro aparelho mudou este dia.", statusCode: 409),
            };
        }

        public record SituacaoAssinatura(Assinatura? Assinatura);

        /// <param name="Revisao">A revisão do dia que a pessoa viu antes de assinar.</param>
        public record PedidoAssinatura(string Imagem, int Revisao);

        [HttpGet("assinatura")]
        public ActionResult<SituacaoAssinatura> LerAssinatura(int id, string data)
        {
            if (!Vale(id, data))
                return NotFound();

            return new SituacaoAssinatura(_diario.Ler(id, data).Assinatura);
        }

        /// <summary>Assina e fecha o dia. Não há como desfazer.</summary>
        [HttpPost("assinatura")]
        [RequestSizeLimit(300_000)]
        public IActionResult Assinar(int id, string data, PedidoAssinatura pedido)
        {
            var obra = _diario.Obra(id);
            if (obra == null || !Relogio.Ler(data, out var dia))
                return NotFound();

            // Não se assina um dia que ainda não chegou em Brasília.
            if (dia > Relogio.Hoje || !Assinaturas.ImagemValida(pedido.Imagem))
                return BadRequest();

            var assinatura = new Assinatura(
                obra.Responsavel, pedido.Imagem, Relogio.HoraDeBrasilia(DateTime.UtcNow), Carimbo.De(obra));

            return _diario.Assinar(id, data, pedido.Revisao, assinatura) switch
            {
                Resultado.Ok => NoContent(),
                Resultado.Assinado => Problem("Este dia já estava assinado.", statusCode: 409),
                Resultado.Conflito => Problem(
                    "O dia mudou em outro aparelho. Confira a folha e assine de novo.", statusCode: 409),
                _ => BadRequest(),
            };
        }

        private bool Vale(int id, string data)
        {
            return Relogio.Ler(data, out _) && _diario.Obra(id) != null;
        }
    }
}
