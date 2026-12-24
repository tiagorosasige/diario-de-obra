using App.Dados;
using App.Models;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers
{
    [ApiController]
    [Route("api/obras/{id:int}/dias/{data}/fotos")]
    public class FotosController : ControllerBase
    {
        private const int TamanhoMaximo = 1_500_000;
        private const int LadoMaximo = 1600;

        private readonly IDiario _diario;

        public FotosController(IDiario diario)
        {
            _diario = diario;
        }

        [HttpGet]
        public ActionResult<List<Foto>> Listar(int id, string data)
        {
            if (!Vale(id, data))
                return NotFound();

            return _diario.Ler(id, data).Fotos;
        }

        [HttpPost]
        [RequestSizeLimit(TamanhoMaximo + 50_000)]
        public async Task<ActionResult<Foto>> Enviar(int id, string data, IFormFile arquivo)
        {
            if (!Vale(id, data))
                return NotFound();

            if (arquivo.Length > TamanhoMaximo)
                return Problem("A foto passa de 1,5 MB.", statusCode: 413);

            using var memoria = new MemoryStream();
            await arquivo.CopyToAsync(memoria);
            var conteudo = memoria.ToArray();

            // O tipo é conferido pelo conteúdo, não pelo nome nem pelo cabeçalho.
            if (!Jpeg.LerTamanho(conteudo, out int largura, out int altura))
                return Problem("A foto precisa ser um JPEG.", statusCode: 415);

            if (largura > LadoMaximo || altura > LadoMaximo)
                return Problem($"A foto passa de {LadoMaximo} pixels.", statusCode: 400);

            var resultado = _diario.IncluirFoto(id, data, new Imagem(conteudo, "image/jpeg"), out var foto);
            if (resultado != Resultado.Ok)
                return Recusa(resultado);

            return foto!;
        }

        [HttpGet("{fotoId}/imagem")]
        public IActionResult Ver(int id, string data, string fotoId)
        {
            var imagem = Vale(id, data) ? _diario.LerImagem(id, data, fotoId) : null;
            if (imagem == null)
                return NotFound();

            Response.Headers["X-Content-Type-Options"] = "nosniff";
            return File(imagem.Conteudo, imagem.Tipo);
        }

        [HttpPut("{fotoId}/marcadores")]
        public IActionResult Marcar(int id, string data, string fotoId, List<Marcador> marcadores)
        {
            if (!Vale(id, data))
                return NotFound();

            bool valido = marcadores.Count <= 20
                && marcadores.All(m => m != null && m.X >= 0 && m.X <= 1 && m.Y >= 0 && m.Y <= 1
                    && (m.Texto?.Length ?? 0) <= 200);

            if (!valido)
                return BadRequest();

            var resultado = _diario.Marcar(id, data, fotoId, marcadores);
            return resultado == Resultado.Ok ? NoContent() : Recusa(resultado);
        }

        [HttpDelete("{fotoId}")]
        public IActionResult Excluir(int id, string data, string fotoId)
        {
            if (!Vale(id, data))
                return NotFound();

            var resultado = _diario.ExcluirFoto(id, data, fotoId);
            return resultado == Resultado.Ok ? NoContent() : Recusa(resultado);
        }

        private ObjectResult Recusa(Resultado resultado) => resultado switch
        {
            Resultado.Assinado => Problem("O dia já foi assinado e não muda mais.", statusCode: 409),
            Resultado.Limite => Problem("Limite de fotos atingido.", statusCode: 409),
            _ => Problem("Foto não encontrada.", statusCode: 404),
        };

        private bool Vale(int id, string data)
        {
            return Relogio.Ler(data, out _) && _diario.Obra(id) != null;
        }
    }
}
