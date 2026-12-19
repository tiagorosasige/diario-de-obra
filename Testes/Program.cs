using App.Controllers;
using App.Dados;
using App.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using System.Text;

int falhas = 0, total = 0;

// Um dia antigo, sem os registros nem as fotos de exemplo.
var data = Relogio.Texto(Relogio.Hoje.AddDays(-400));
const int obra = 1;

var servicos = new ServiceCollection();
servicos.AddLogging();
servicos.AddControllers();
var provedor = servicos.BuildServiceProvider();

T Controlador<T>(T controlador) where T : ControllerBase
{
    controlador.ControllerContext = new ControllerContext
    {
        HttpContext = new DefaultHttpContext { RequestServices = provedor },
    };
    return controlador;
}

async Task Testar(string nome, Func<Task> teste)
{
    total++;
    try
    {
        await teste();
        Console.WriteLine($"  ok      {nome}");
    }
    catch (Exception e)
    {
        falhas++;
        Console.WriteLine($"  FALHOU  {nome}: {e.Message}");
    }
}

Task Teste(string nome, Action teste) => Testar(nome, () => { teste(); return Task.CompletedTask; });

void Igual<T>(T esperado, T obtido, string oque)
{
    if (!EqualityComparer<T>.Default.Equals(esperado, obtido))
        throw new Exception($"{oque}: esperado {esperado}, veio {obtido}");
}

static RegistroDia Registro(int pedreiros, int versao = 0) =>
    new("sol", "sol", new() { ["Pedreiro"] = pedreiros }, new(), "", false) { Versao = versao };

static int? Status(IActionResult? resultado) => (resultado as IStatusCodeActionResult)?.StatusCode;

// Um PNG só com o cabeçalho, o suficiente para a assinatura ser aceita.
var png = new byte[40];
new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 73, 72, 68, 82 }.CopyTo(png, 0);
png[19] = 100;
png[23] = 50;
var traco = "data:image/png;base64," + Convert.ToBase64String(png);

// JPEG mínimo: início, quadro com as medidas e fim.
static byte[] Jpg(int largura, int altura) => new byte[]
{
    0xFF, 0xD8, 0xFF, 0xC0, 0x00, 0x11, 0x08,
    (byte)(altura >> 8), (byte)altura, (byte)(largura >> 8), (byte)largura,
    0x03, 1, 0x22, 0, 2, 0x11, 1, 3, 0x11, 1,
    0xFF, 0xD9,
};

Console.WriteLine("Dois registros no mesmo dia");

await Teste("a segunda gravação feita sem ver a primeira é recusada", () =>
{
    var d = new DiarioMemoria();
    Igual(Resultado.Ok, d.Gravar(obra, data, Registro(1), out _), "primeira");
    Igual(Resultado.Conflito, d.Gravar(obra, data, Registro(2), out _), "segunda");
    Igual(1, d.Ler(obra, data).Registro.Equipe["Pedreiro"], "pedreiros gravados");
});

await Teste("50 aparelhos ao mesmo tempo: um grava, e sobra um registro", () =>
{
    var d = new DiarioMemoria();
    var resultados = new Resultado[50];
    Parallel.For(0, 50, i => resultados[i] = d.Gravar(obra, data, Registro(i + 1), out _));
    Igual(1, resultados.Count(r => r == Resultado.Ok), "gravações aceitas");
    Igual(49, resultados.Count(r => r == Resultado.Conflito), "gravações recusadas");
    Igual(1, d.Mes(obra, data[..7]).Count(r => r.Data == data), "registros do dia");
});

await Teste("a API responde 409 à gravação atrasada", () =>
{
    var api = Controlador(new DiasController(new DiarioMemoria()));
    Igual(200, Status(api.Gravar(obra, data, Registro(1))), "primeira");
    Igual(409, Status(api.Gravar(obra, data, Registro(2))), "segunda");
});

Console.WriteLine("Mudança em dia assinado");

(DiarioMemoria, Foto) Assinado()
{
    var d = new DiarioMemoria();
    d.Gravar(obra, data, Registro(3), out _);
    d.IncluirFoto(obra, data, new Imagem(Jpg(800, 600), "image/jpeg"), out var foto);
    var api = Controlador(new DiasController(d));
    var pedido = new DiasController.PedidoAssinatura(traco, d.Ler(obra, data).Revisao);
    Igual(204, Status(api.Assinar(obra, data, pedido)), "assinatura");
    return (d, foto!);
}

await Teste("registro, fotos e marcadores não mudam", () =>
{
    var (d, foto) = Assinado();
    var antes = d.Ler(obra, data);

    Igual(Resultado.Assinado, d.Gravar(obra, data, Registro(9, antes.Registro.Versao), out _), "registro");
    Igual(Resultado.Assinado,
        d.IncluirFoto(obra, data, new Imagem(Jpg(10, 10), "image/jpeg"), out _), "nova foto");
    Igual(Resultado.Assinado,
        d.Marcar(obra, data, foto.Id, new() { new Marcador(0.5, 0.5, "x") }), "marcador");
    Igual(Resultado.Assinado, d.ExcluirFoto(obra, data, foto.Id), "exclusão");

    var depois = d.Ler(obra, data);
    Igual(3, depois.Registro.Equipe["Pedreiro"], "pedreiros");
    Igual(1, depois.Fotos.Count, "fotos");
    Igual(0, depois.Fotos[0].Marcadores.Count, "marcadores");
    Igual(antes.Revisao, depois.Revisao, "revisão");
});

await Teste("a API responde 409, inclusive a uma segunda assinatura", () =>
{
    var (d, foto) = Assinado();
    var dias = Controlador(new DiasController(d));
    var fotos = Controlador(new FotosController(d));
    var dia = d.Ler(obra, data);

    Igual(409, Status(dias.Gravar(obra, data, Registro(9, dia.Registro.Versao))), "registro");
    Igual(409, Status(fotos.Excluir(obra, data, foto.Id)), "exclusão");
    Igual(409, Status(dias.Assinar(obra, data, new(traco, dia.Revisao))), "segunda assinatura");
});

await Teste("não assina se o dia mudou depois de aberto", () =>
{
    var d = new DiarioMemoria();
    d.Gravar(obra, data, Registro(3), out int versao);
    int vista = d.Ler(obra, data).Revisao;
    d.Gravar(obra, data, Registro(4, versao), out _);

    var api = Controlador(new DiasController(d));
    Igual(409, Status(api.Assinar(obra, data, new(traco, vista))), "assinatura atrasada");
    Igual(true, d.Ler(obra, data).Assinatura == null, "continua sem assinatura");
});

Console.WriteLine("Último dia registrado");

await Teste("é o dia preenchido mais recente, sem contar o futuro", () =>
{
    var d = new DiarioMemoria();
    // Uma obra nova não tem os registros de exemplo.
    var nova = d.Criar(d.Obra(obra)!);
    Igual<DiaRegistrado?>(null, d.UltimoDia(nova.Id), "obra sem registro");

    d.Gravar(nova.Id, data, Registro(1), out _);
    d.Gravar(nova.Id, Relogio.Texto(Relogio.Hoje.AddDays(5)), Registro(1), out _);
    d.Ler(nova.Id, Relogio.Texto(Relogio.Hoje));

    Igual<DiaRegistrado?>(new(nova.Id, data), d.UltimoDia(nova.Id), "da obra");
    Igual(true, d.UltimoDia(null) != null, "de todas as obras");
});

Console.WriteLine("Cálculo do avanço da obra (servidor)");

await Teste("sem nada, tudo pronto e pela metade", () =>
{
    int[] nada = { 0, 0, 0, 0 }, tudo = { 100, 100, 100, 100 }, parte = { 100, 50, 0, 0 };
    Igual(0.0, Avanco.Percentual(new[] { nada, nada }, 2), "nada feito");
    Igual(100.0, Avanco.Percentual(new[] { tudo, tudo }, 2), "tudo feito");
    Igual(68.75, Avanco.Percentual(new[] { tudo, parte }, 2), "um andar e 3/8 de outro");
});

Console.WriteLine("Foto grande demais e arquivo que não é imagem");

async Task Envio(string nome, byte[] conteudo, int? statusEsperado)
{
    await Testar(nome, async () =>
    {
        var d = new DiarioMemoria();
        var api = Controlador(new FotosController(d));
        // Nome e tipo declarados de JPEG, para provar que o que vale é o conteúdo.
        var arquivo = new FormFile(new MemoryStream(conteudo), 0, conteudo.Length, "arquivo", "foto.jpg")
        {
            Headers = new HeaderDictionary(),
            ContentType = "image/jpeg",
        };

        var resposta = await api.Enviar(obra, data, arquivo);

        Igual(statusEsperado, Status(resposta.Result), "status");
        Igual(statusEsperado == null ? 1 : 0, d.Ler(obra, data).Fotos.Count, "fotos guardadas");
    });
}

var pesada = new byte[1_600_000];
Jpg(800, 600).CopyTo(pesada, 0);

await Envio("JPEG dentro dos limites é aceito (controle)", Jpg(1600, 1200), null);
await Envio("acima de 1,5 MB", pesada, 413);
await Envio("acima de 1600 pixels de largura", Jpg(2400, 1200), 400);
await Envio("acima de 1600 pixels de altura", Jpg(1200, 2400), 400);
await Envio("texto com nome de foto", Encoding.UTF8.GetBytes("isto não é uma imagem"), 415);
await Envio("SVG com nome de foto", Encoding.UTF8.GetBytes("<svg xmlns='http://www.w3.org/2000/svg'/>"), 415);
await Envio("PNG com nome de foto", png, 415);
await Envio("arquivo vazio", Array.Empty<byte>(), 415);

Console.WriteLine($"\n{total - falhas} de {total} passaram.");
return falhas == 0 ? 0 : 1;
