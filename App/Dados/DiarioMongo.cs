using App.Models;
using MongoDB.Bson;
using MongoDB.Driver;
using VendaERP.Core;
using VendaERP.Core.Models;

namespace App.Dados
{
    /// <summary>
    /// O diário no banco do ERP. As garantias valem com vários aparelhos e várias cópias
    /// do app, porque estão nas condições de cada gravação, e não em travas de memória.
    /// </summary>
    public class DiarioMongo : IDiario
    {
        private readonly DBAccess _db;
        private readonly IMongoCollection<ObraDoc> _obras;
        private readonly IMongoCollection<ContadorDoc> _contadores;
        private readonly IMongoCollection<DiaDoc> _dias;
        private readonly IMongoCollection<FotoDoc> _fotos;

        private static FilterDefinitionBuilder<DiaDoc> Onde => Builders<DiaDoc>.Filter;
        private static UpdateDefinitionBuilder<DiaDoc> Mude => Builders<DiaDoc>.Update;

        private const int ClientesNaBusca = 20;
        private const int DiasNoMes = 31;

        public DiarioMongo(DBAccess db)
        {
            _db = db;
            _obras = db.GetCollection<ObraDoc>("DiarioObra");
            _contadores = db.GetCollection<ContadorDoc>("DiarioObraContador");
            _dias = db.GetCollection<DiaDoc>("DiarioObraDia");
            _fotos = db.GetCollection<FotoDoc>("DiarioObraFoto");
        }

        // ---------- Clientes do ERP: só leitura ----------

        public IReadOnlyList<ClienteErp> Clientes(string busca)
        {
            var f = Builders<DtoPessoa>.Filter;
            var filtro = f.Eq(p => p.Cliente, true);
            // BuscaTexto limita o tamanho do texto e trata os caracteres especiais. Texto vazio não filtra.
            filtro &= BuscaTexto.Filtro<DtoPessoa>(busca, p => p.NomeFantasia, p => p.RazaoSocial);

            return Pessoas(filtro, ClientesNaBusca);
        }

        public ClienteErp? Cliente(string id)
        {
            if (!ObjectId.TryParse(id, out _)) return null;

            var f = Builders<DtoPessoa>.Filter;
            return Pessoas(f.Eq(p => p.Id, id) & f.Eq(p => p.Cliente, true), 1).FirstOrDefault();
        }

        /// <summary>Traz só o nome e a cidade: documentos e contatos não saem do ERP.</summary>
        private List<ClienteErp> Pessoas(FilterDefinition<DtoPessoa> filtro, int limite)
        {
            return _db._repositoryPessoa.Collection
                .Find(filtro)
                .SortBy(p => p.NomeFantasia)
                .Limit(limite)
                .Project(p => new { p.Id, p.NomeFantasia, p.RazaoSocial, p.Cidade })
                .ToList()
                .Select(p => new ClienteErp(
                    p.Id,
                    string.IsNullOrWhiteSpace(p.NomeFantasia) ? p.RazaoSocial ?? "" : p.NomeFantasia,
                    p.Cidade ?? ""))
                .ToList();
        }

        // ---------- Obras ----------

        /// <summary>
        /// As obras mais novas, até o teto, na ordem do cadastro. A tela desenha o prédio de cada uma,
        /// por isso os pavimentos e os avanços vêm junto.
        /// </summary>
        public IReadOnlyList<Obra> Obras() => _obras
            .Find(Builders<ObraDoc>.Filter.Empty)
            .SortByDescending(o => o.Id)
            .Limit(Limites.ObrasNaLista)
            .ToList()
            .OrderBy(o => o.Id)
            .Select(ParaObra)
            .ToList();

        public Obra? Obra(int id)
        {
            var doc = Buscar(id);
            return doc == null ? null : ParaObra(doc);
        }

        public int AndarMinimo(int obra)
        {
            var doc = Buscar(obra);
            return doc == null ? 0 : Math.Max(MinimoNoCorte(doc), MinimoNoDiario(obra));
        }

        public Obra Criar(Obra nova)
        {
            // $inc com upsert: dois cadastros ao mesmo tempo recebem números diferentes.
            var contador = _contadores.FindOneAndUpdate(
                Builders<ContadorDoc>.Filter.Eq(c => c.Id, "obra"),
                Builders<ContadorDoc>.Update.Inc(c => c.Valor, 1),
                new FindOneAndUpdateOptions<ContadorDoc>
                {
                    IsUpsert = true,
                    ReturnDocument = ReturnDocument.After,
                });

            var doc = ParaDoc(nova with { Id = contador.Valor });
            _obras.InsertOne(doc);
            return ParaObra(doc);
        }

        public Resultado Editar(Obra dados)
        {
            var antes = Buscar(dados.Id);
            if (antes == null) return Resultado.NaoEncontrado;
            if (dados.Andares < Math.Max(MinimoNoCorte(antes), MinimoNoDiario(dados.Id)))
                return Resultado.Andar;

            var depois = ParaDoc(dados with
            {
                Pavimentos = Pavimentos.Ajustar(antes.Pavimentos, dados.Andares),
            });
            depois.Versao = antes.Versao + 1;
            depois.Avancos = antes.Avancos;

            if (!Trocar(depois, antes.Versao)) return Resultado.Conflito;

            // Um serviço pode ter sido gravado entre a conferência e a troca. Gravar()
            // confere a obra depois de escrever, e aqui confere o diário depois de trocar:
            // pelo menos um dos dois enxerga o outro e desfaz.
            if (depois.Andares < antes.Andares && MinimoNoDiario(dados.Id) > depois.Andares)
            {
                antes.Versao = depois.Versao + 1;
                Trocar(antes, depois.Versao);
                return Resultado.Andar;
            }

            return Resultado.Ok;
        }

        public Resultado GravarEtapas(int obra, int andar, int[] etapas)
        {
            if (andar < 0) return Resultado.NaoEncontrado;

            var f = Builders<ObraDoc>.Filter;
            var doc = _obras.FindOneAndUpdate(
                f.Eq(o => o.Id, obra) & f.Exists($"Pavimentos.{andar}"),
                Builders<ObraDoc>.Update.Set($"Pavimentos.{andar}", etapas).Inc(o => o.Versao, 1),
                new FindOneAndUpdateOptions<ObraDoc> { ReturnDocument = ReturnDocument.After });
            if (doc == null) return Resultado.NaoEncontrado;

            // Guarda o avanço de hoje, para o gráfico semana a semana.
            double feito = Math.Round(Avanco.Percentual(doc.Pavimentos, doc.Andares), 1);
            _obras.UpdateOne(
                f.Eq(o => o.Id, obra),
                Builders<ObraDoc>.Update.Set($"Avancos.{Relogio.Texto(Relogio.Hoje)}", feito));
            return Resultado.Ok;
        }

        // ---------- Dias ----------

        public Dia Ler(int obra, string data)
        {
            var doc = BuscarDia(obra, data);
            if (doc == null) return new Dia(RegistroDia.Vazio, new(), null, 0);

            var a = doc.Assinatura;
            return new Dia(
                doc.Registro(),
                (doc.Fotos ?? new()).Select(ParaFoto).ToList(),
                a == null ? null : new Assinatura(a.Nome, a.Imagem, Relogio.HoraDeBrasilia(a.Em),
                    new Carimbo(a.Obra.Nome, a.Obra.Tipo, a.Obra.Endereco, a.Obra.Cliente,
                        a.Obra.Responsavel, a.Obra.Inicio, a.Obra.Entrega)),
                doc.Revisao);
        }

        public IReadOnlyList<ResumoDia> Mes(int obra, string mes)
        {
            return _dias
                .Find(Onde.Eq(d => d.Obra, obra) & Onde.Gte(d => d.Data, mes + "-01")
                    & Onde.Lte(d => d.Data, mes + "-31"))
                .SortBy(d => d.Data)
                .Limit(DiasNoMes)
                .ToList()
                .Where(d => d.Registro().Preenchido())
                .Select(d => new ResumoDia(d.Data, d.Manha, d.Tarde, d.Parado))
                .ToList();
        }

        public DiaRegistrado? UltimoDia(int? obra)
        {
            var filtro = Onde.Lte(d => d.Data, Relogio.Texto(Relogio.Hoje));
            if (obra != null) filtro &= Onde.Eq(d => d.Obra, obra.Value);

            // Lê do mais novo para o mais antigo e para no primeiro preenchido.
            var doc = _dias
                .Find(filtro)
                .Sort(Builders<DiaDoc>.Sort.Descending(d => d.Data).Ascending(d => d.Obra))
                .ToEnumerable()
                .FirstOrDefault(d => d.Registro().Preenchido());
            return doc == null ? null : new DiaRegistrado(doc.Obra, doc.Data);
        }

        public Resultado Gravar(int obra, string data, RegistroDia registro, out int versao)
        {
            versao = registro.Versao;
            int maior = registro.Servicos.Select(s => s.Andar).DefaultIfEmpty(-1).Max();
            if (!TemAndar(obra, maior)) return Resultado.Andar;

            var antes = BuscarDia(obra, data);
            var resultado = Escrever(
                obra, data,
                Onde.Eq(d => d.Versao, registro.Versao),
                Conteudo(registro).Inc(d => d.Versao, 1),
                criar: registro.Versao == 0);
            if (resultado != Resultado.Ok) return resultado;

            versao = registro.Versao + 1;

            // Ver Editar(): se o andar saiu enquanto gravava, volta o que era.
            if (!TemAndar(obra, maior))
            {
                Escrever(obra, data, Onde.Eq(d => d.Versao, versao),
                    Conteudo(antes?.Registro() ?? RegistroDia.Vazio).Inc(d => d.Versao, 1), criar: false);
                return Resultado.Andar;
            }

            return Resultado.Ok;
        }

        public Resultado Assinar(int obra, string data, int revisao, Assinatura assinatura)
        {
            var doc = BuscarDia(obra, data);
            if (doc?.Assinatura != null) return Resultado.Assinado;
            if (doc == null || !doc.Registro().Preenchido()) return Resultado.Vazio;

            var c = assinatura.Obra;
            var gravada = new AssinaturaDoc
            {
                Nome = assinatura.Nome,
                Imagem = assinatura.Imagem,
                Em = DateTime.UtcNow,
                Obra = new CarimboDoc
                {
                    Nome = c.Nome,
                    Tipo = c.Tipo,
                    Endereco = c.Endereco,
                    Cliente = c.Cliente,
                    Responsavel = c.Responsavel,
                    Inicio = c.Inicio,
                    Entrega = c.Entrega,
                },
            };

            // Só assina se ninguém mudou nem assinou desde que a pessoa leu.
            var feito = _dias.UpdateOne(
                Onde.Eq(d => d.Id, Chave(obra, data)) & Onde.Eq(d => d.Assinatura, null)
                    & Onde.Eq(d => d.Revisao, revisao),
                Mude.Set(d => d.Assinatura, gravada));
            if (feito.MatchedCount > 0) return Resultado.Ok;

            return BuscarDia(obra, data)?.Assinatura != null ? Resultado.Assinado : Resultado.Conflito;
        }

        // ---------- Fotos ----------

        public Resultado IncluirFoto(int obra, string data, Imagem imagem, out Foto? foto)
        {
            foto = null;
            var id = Guid.NewGuid().ToString("N");

            // Primeiro o arquivo; depois ele entra no dia, se o dia deixar.
            _fotos.InsertOne(new FotoDoc
            {
                Id = id, Obra = obra, Data = data, Tipo = imagem.Tipo, Conteudo = imagem.Conteudo,
            });

            var resultado = Escrever(
                obra, data,
                Onde.Exists($"Fotos.{Limites.FotosPorDia - 1}", false),
                // Se a foto criar o dia, a versão precisa existir para o registro gravar depois.
                Mude.Push(d => d.Fotos, new FotoDoDiaDoc { Id = id }).SetOnInsert(d => d.Versao, 0),
                criar: true);

            if (resultado != Resultado.Ok)
            {
                _fotos.DeleteOne(f => f.Id == id);
                return resultado == Resultado.Conflito ? Resultado.Limite : resultado;
            }

            foto = new Foto(id, new());
            return Resultado.Ok;
        }

        public Imagem? LerImagem(int obra, string data, string foto)
        {
            var doc = _fotos.Find(f => f.Id == foto && f.Obra == obra && f.Data == data).FirstOrDefault();
            return doc == null ? null : new Imagem(doc.Conteudo, doc.Tipo);
        }

        public Resultado Marcar(int obra, string data, string foto, List<Marcador> marcadores)
        {
            var novos = marcadores.Select(m => new MarcadorDoc { X = m.X, Y = m.Y, Texto = m.Texto }).ToList();
            var resultado = Escrever(
                obra, data,
                Onde.ElemMatch(d => d.Fotos, f => f.Id == foto),
                Mude.Set(d => d.Fotos[-1].Marcadores, novos),
                criar: false);
            return resultado == Resultado.Conflito ? Resultado.NaoEncontrado : resultado;
        }

        public Resultado ExcluirFoto(int obra, string data, string foto)
        {
            var resultado = Escrever(
                obra, data,
                Onde.ElemMatch(d => d.Fotos, f => f.Id == foto),
                Mude.PullFilter(d => d.Fotos, f => f.Id == foto),
                criar: false);
            if (resultado == Resultado.Conflito) return Resultado.NaoEncontrado;

            if (resultado == Resultado.Ok) _fotos.DeleteOne(f => f.Id == foto);
            return resultado;
        }

        // ---------- Apoio ----------

        /// <summary>
        /// A única porta de escrita de um dia: nunca passa se ele estiver assinado.
        /// </summary>
        private Resultado Escrever(
            int obra, string data, FilterDefinition<DiaDoc> condicao,
            UpdateDefinition<DiaDoc> mudanca, bool criar)
        {
            var filtro = Onde.Eq(d => d.Id, Chave(obra, data)) & Onde.Eq(d => d.Assinatura, null) & condicao;
            var completa = mudanca
                .Inc(d => d.Revisao, 1)
                .SetOnInsert(d => d.Obra, obra)
                .SetOnInsert(d => d.Data, data);

            try
            {
                var r = _dias.UpdateOne(filtro, completa, new UpdateOptions { IsUpsert = criar });
                if (r.MatchedCount > 0 || r.UpsertedId != null) return Resultado.Ok;
            }
            catch (MongoWriteException e) when (e.WriteError.Category == ServerErrorCategory.DuplicateKey)
            {
                // O dia já existe: ou outro aparelho acabou de criar, ou a condição não vale.
                if (_dias.UpdateOne(filtro, completa).MatchedCount > 0) return Resultado.Ok;
            }

            return BuscarDia(obra, data)?.Assinatura != null ? Resultado.Assinado : Resultado.Conflito;
        }

        private static UpdateDefinition<DiaDoc> Conteudo(RegistroDia r) => Mude
            .Set(d => d.Manha, r.Manha)
            .Set(d => d.Tarde, r.Tarde)
            .Set(d => d.Equipe, r.Equipe.Select(e => new EquipeDoc { Funcao = e.Key, Total = e.Value }).ToList())
            .Set(d => d.Servicos, r.Servicos.Select(s => new ServicoDoc { Andar = s.Andar, Etapa = s.Etapa }).ToList())
            .Set(d => d.Ocorrencias, r.Ocorrencias)
            .Set(d => d.Parado, r.Parado);

        private static string Chave(int obra, string data) => $"{obra}:{data}";

        private DiaDoc? BuscarDia(int obra, string data) =>
            _dias.Find(Onde.Eq(d => d.Id, Chave(obra, data))).FirstOrDefault();

        private ObraDoc? Buscar(int id) => _obras.Find(o => o.Id == id).FirstOrDefault();

        private bool TemAndar(int obra, int andar) => andar < (Buscar(obra)?.Andares ?? 0);

        private bool Trocar(ObraDoc nova, int versaoEsperada) => _obras
            .ReplaceOne(o => o.Id == nova.Id && o.Versao == versaoEsperada, nova)
            .MatchedCount > 0;

        private static int MinimoNoCorte(ObraDoc o) =>
            Array.FindLastIndex(o.Pavimentos, p => p.Any(e => e > 0)) + 1;

        /// <summary>
        /// O andar mais alto com serviço no diário, mais um. O banco ordena pelo maior andar de cada dia
        /// e devolve um dia só: o diário inteiro não vem para a memória.
        /// </summary>
        private int MinimoNoDiario(int obra)
        {
            var servicos = _dias
                .Find(Onde.Eq(d => d.Obra, obra) & Onde.Exists("Servicos.0"))
                .Sort(Builders<DiaDoc>.Sort.Descending("Servicos.Andar"))
                .Limit(1)
                .Project(d => d.Servicos)
                .FirstOrDefault();

            return (servicos ?? new()).Select(s => s.Andar + 1).DefaultIfEmpty(0).Max();
        }

        private static Foto ParaFoto(FotoDoDiaDoc f) => new(
            f.Id, (f.Marcadores ?? new()).Select(m => new Marcador(m.X, m.Y, m.Texto)).ToList());

        private static Obra ParaObra(ObraDoc d) => new(
            d.Id, d.Nome, d.Tipo, d.Endereco, d.Cliente, d.Responsavel, d.Inicio, d.Entrega,
            d.Andares, d.Subsolos, d.PeDireito, d.Largura, d.Cobertura, d.Pavimentos)
        {
            ClienteId = d.ClienteId,
            FeitoPorSemana = PorSemana(d),
        };

        /// <summary>Em cada semana passada, o último avanço anotado até ali.</summary>
        private static double?[] PorSemana(ObraDoc d)
        {
            if (!Relogio.Ler(d.Inicio, out var inicio)) return Array.Empty<double?>();

            int semanas = Math.Max(0, (Relogio.Hoje - inicio).Days / 7);
            var anotados = (d.Avancos ?? new()).OrderBy(a => a.Key, StringComparer.Ordinal).ToList();

            return Enumerable.Range(1, semanas)
                .Select(s =>
                {
                    var fim = Relogio.Texto(inicio.AddDays(7 * s));
                    var ate = anotados.LastOrDefault(a => string.CompareOrdinal(a.Key, fim) <= 0);
                    return ate.Key == null ? (double?)null : ate.Value;
                })
                .ToArray();
        }

        private static ObraDoc ParaDoc(Obra o) => new()
        {
            Id = o.Id,
            Nome = o.Nome,
            Tipo = o.Tipo,
            Endereco = o.Endereco,
            ClienteId = o.ClienteId,
            Cliente = o.Cliente,
            Responsavel = o.Responsavel,
            Inicio = o.Inicio,
            Entrega = o.Entrega,
            Andares = o.Andares,
            Subsolos = o.Subsolos,
            PeDireito = o.PeDireito,
            Largura = o.Largura,
            Cobertura = o.Cobertura,
            Pavimentos = o.Pavimentos,
        };
    }
}
