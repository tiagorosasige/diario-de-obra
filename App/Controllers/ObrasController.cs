using App.Dados;
using App.Models;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers
{
    /// <summary>O que a pessoa preenche no cadastro.</summary>
    public record DadosObra(
        string Nome, string Endereco, string ClienteId, string? Responsavel,
        int Andares, string Inicio, string Entrega);

    [ApiController]
    [Route("api")]
    public class ObrasController : ControllerBase
    {
        private const int AndaresMaximo = 60;

        private readonly IDiario _diario;

        public ObrasController(IDiario diario)
        {
            _diario = diario;
        }

        /// <summary>Clientes do ERP, para escolher no cadastro. Só leitura.</summary>
        [HttpGet("clientes")]
        public IEnumerable<ClienteErp> Clientes(string? busca)
        {
            var trecho = (busca ?? "").Trim();
            return _diario.Clientes(trecho.Length > 60 ? trecho[..60] : trecho);
        }

        [HttpGet("obras")]
        public IEnumerable<Obra> Listar()
        {
            return _diario.Obras();
        }

        [HttpGet("obras/{id:int}/andar-minimo")]
        public ActionResult<object> AndarMinimo(int id)
        {
            if (_diario.Obra(id) == null)
                return NotFound();

            return new { minimo = _diario.AndarMinimo(id) };
        }

        [HttpPost("obras")]
        public ActionResult<Obra> Criar(DadosObra dados)
        {
            var erro = Conferir(dados);
            var cliente = _diario.Cliente(dados.ClienteId);
            if (erro != null || cliente == null)
                return Problem(erro ?? "Escolha um cliente do cadastro.", statusCode: 400);

            var nova = new Obra(
                0, dados.Nome.Trim(), "Edificação", dados.Endereco.Trim(), cliente.Nome,
                dados.Responsavel?.Trim() ?? "", dados.Inicio, dados.Entrega,
                dados.Andares, 0, 3.0, 16, "laje", Pavimentos.Ajustar(Array.Empty<int[]>(), dados.Andares))
            { ClienteId = cliente.Id };

            return _diario.Criar(nova);
        }

        [HttpPut("obras/{id:int}")]
        public ActionResult<Obra> Editar(int id, DadosObra dados)
        {
            var atual = _diario.Obra(id);
            if (atual == null)
                return NotFound();

            var erro = Conferir(dados);
            var cliente = _diario.Cliente(dados.ClienteId);
            if (erro != null || cliente == null)
                return Problem(erro ?? "Escolha um cliente do cadastro.", statusCode: 400);

            var resultado = _diario.Editar(atual with
            {
                Nome = dados.Nome.Trim(),
                Endereco = dados.Endereco.Trim(),
                ClienteId = cliente.Id,
                Cliente = cliente.Nome,
                Responsavel = dados.Responsavel?.Trim() ?? "",
                Inicio = dados.Inicio,
                Entrega = dados.Entrega,
                Andares = dados.Andares,
            });

            return resultado switch
            {
                Resultado.Ok => _diario.Obra(id)!,
                Resultado.Andar => Problem(
                    $"A obra já tem serviço até o pavimento {_diario.AndarMinimo(id)}. Não dá para ter menos que isso.",
                    statusCode: 409),
                Resultado.Conflito => Problem(
                    "A obra mudou em outro aparelho. Recarregue e tente de novo.", statusCode: 409),
                _ => NotFound(),
            };
        }

        /// <summary>Gravar o percentual das quatro etapas de um pavimento, de 0 a 100.</summary>
        [HttpPut("obras/{id:int}/pavimentos/{andar:int}")]
        public IActionResult Gravar(int id, int andar, [FromBody] int[] etapas)
        {
            if (etapas.Length != 4 || etapas.Any(e => e < 0 || e > 100))
                return BadRequest();

            return _diario.GravarEtapas(id, andar, etapas) == Resultado.Ok ? NoContent() : NotFound();
        }

        private static string? Conferir(DadosObra d)
        {
            if (string.IsNullOrWhiteSpace(d.Nome) || d.Nome.Length > 80)
                return "Informe o nome, com até 80 letras.";
            if (string.IsNullOrWhiteSpace(d.Endereco) || d.Endereco.Length > 160)
                return "Informe o endereço, com até 160 letras.";
            if ((d.Responsavel?.Length ?? 0) > 80)
                return "O responsável passa de 80 letras.";
            if (d.Andares < 1 || d.Andares > AndaresMaximo)
                return $"Os andares vão de 1 a {AndaresMaximo}.";
            if (!Relogio.Ler(d.Inicio, out var inicio) || !Relogio.Ler(d.Entrega, out var entrega))
                return "Informe as datas de início e de entrega.";
            if (inicio.Year < 2000 || inicio.Year > 2100)
                return "O início precisa ficar entre os anos 2000 e 2100.";
            if (entrega <= inicio || entrega > inicio.AddYears(20))
                return "A entrega precisa ser depois do início, em até 20 anos.";

            return null;
        }
    }
}
