using App.Models;

namespace App.Dados
{
    /// <summary>Tudo na memória, para desenvolvimento. Uma trava só: um de cada vez.</summary>
    public class DiarioMemoria : IDiario
    {
        private class Folha
        {
            public RegistroDia Registro = RegistroDia.Vazio;
            public List<Foto> Fotos = new();
            public Assinatura? Assinatura;
            public int Revisao;
        }

        private static readonly ClienteErp[] ClientesFicticios =
        {
            new ClienteErp("c1", "Construtora Horizonte", "Exemplo"),
            new ClienteErp("c2", "Grupo Meridiano", "Exemplo"),
            new ClienteErp("c3", "Rota Sul Logística", "Exemplo"),
            new ClienteErp("c4", "Família Moreira", "Exemplo"),
        };

        private readonly object _trava = new();
        private readonly List<Obra> _obras;
        private readonly Dictionary<(int, string), Folha> _dias = new();
        private readonly Dictionary<string, Imagem> _imagens = new();

        public DiarioMemoria()
        {
            _obras = ObrasDeExemplo.Criar();
            foreach (var (obra, data, registro) in RegistrosDeExemplo.Criar(_obras))
                _dias[(obra, data)] = new Folha { Registro = registro };
        }

        public IReadOnlyList<ClienteErp> Clientes(string busca) => ClientesFicticios
            .Where(c => c.Nome.Contains(busca, StringComparison.CurrentCultureIgnoreCase))
            .ToList();

        public ClienteErp? Cliente(string id) => ClientesFicticios.FirstOrDefault(c => c.Id == id);

        public IReadOnlyList<Obra> Obras()
        {
            lock (_trava) return _obras.ToList();
        }

        public Obra? Obra(int id)
        {
            lock (_trava) return _obras.FirstOrDefault(o => o.Id == id);
        }

        public int AndarMinimo(int obra)
        {
            lock (_trava)
            {
                var atual = Obra(obra);
                if (atual == null) return 0;

                int noCorte = Array.FindLastIndex(atual.Pavimentos, p => p.Any(e => e > 0));
                int noDiario = _dias
                    .Where(d => d.Key.Item1 == obra)
                    .SelectMany(d => d.Value.Registro.Servicos)
                    .Select(s => s.Andar)
                    .DefaultIfEmpty(-1)
                    .Max();
                return Math.Max(noCorte, noDiario) + 1;
            }
        }

        public Obra Criar(Obra nova)
        {
            lock (_trava)
            {
                var obra = nova with { Id = _obras.Select(o => o.Id).DefaultIfEmpty().Max() + 1 };
                _obras.Add(obra);
                return obra;
            }
        }

        public Resultado Editar(Obra dados)
        {
            lock (_trava)
            {
                int posicao = _obras.FindIndex(o => o.Id == dados.Id);
                if (posicao < 0) return Resultado.NaoEncontrado;
                if (dados.Andares < AndarMinimo(dados.Id)) return Resultado.Andar;

                var atual = _obras[posicao];
                _obras[posicao] = dados with
                {
                    Pavimentos = Pavimentos.Ajustar(atual.Pavimentos, dados.Andares),
                    FeitoPorSemana = dados.Inicio == atual.Inicio
                        ? atual.FeitoPorSemana
                        : Array.Empty<double?>(),
                };
                return Resultado.Ok;
            }
        }

        public Resultado GravarEtapas(int obra, int andar, int[] etapas)
        {
            lock (_trava)
            {
                var atual = Obra(obra);
                if (atual == null || andar < 0 || andar >= atual.Pavimentos.Length)
                    return Resultado.NaoEncontrado;

                atual.Pavimentos[andar] = etapas;
                return Resultado.Ok;
            }
        }

        public Dia Ler(int obra, string data)
        {
            lock (_trava)
            {
                var f = Abrir(obra, data);
                return new Dia(f.Registro, f.Fotos.ToList(), f.Assinatura, f.Revisao);
            }
        }

        public IReadOnlyList<ResumoDia> Mes(int obra, string mes)
        {
            lock (_trava)
            {
                return _dias
                    .Where(d => d.Key.Item1 == obra && d.Key.Item2.StartsWith(mes + "-")
                        && d.Value.Registro.Preenchido())
                    .Select(d => new ResumoDia(d.Key.Item2, d.Value.Registro.Manha,
                        d.Value.Registro.Tarde, d.Value.Registro.Parado))
                    .OrderBy(r => r.Data)
                    .ToList();
            }
        }

        public DiaRegistrado? UltimoDia(int? obra)
        {
            var hoje = Relogio.Texto(Relogio.Hoje);
            lock (_trava)
            {
                return _dias
                    .Where(d => (obra == null || d.Key.Item1 == obra)
                        && string.CompareOrdinal(d.Key.Item2, hoje) <= 0
                        && d.Value.Registro.Preenchido())
                    .OrderByDescending(d => d.Key.Item2, StringComparer.Ordinal)
                    .ThenBy(d => d.Key.Item1)
                    .Select(d => new DiaRegistrado(d.Key.Item1, d.Key.Item2))
                    .FirstOrDefault();
            }
        }

        public Resultado Gravar(int obra, string data, RegistroDia registro, out int versao)
        {
            lock (_trava)
            {
                var f = Abrir(obra, data);
                versao = f.Registro.Versao;
                if (f.Assinatura != null) return Resultado.Assinado;
                if (registro.Versao != versao) return Resultado.Conflito;
                if (registro.Servicos.Any(s => s.Andar >= (Obra(obra)?.Andares ?? 0)))
                    return Resultado.Andar;

                f.Registro = registro with { Versao = ++versao };
                f.Revisao++;
                return Resultado.Ok;
            }
        }

        public Resultado Assinar(int obra, string data, int revisao, Assinatura assinatura)
        {
            lock (_trava)
            {
                var f = Abrir(obra, data);
                if (f.Assinatura != null) return Resultado.Assinado;
                if (f.Revisao != revisao) return Resultado.Conflito;
                if (!f.Registro.Preenchido()) return Resultado.Vazio;

                f.Assinatura = assinatura;
                return Resultado.Ok;
            }
        }

        public Resultado IncluirFoto(int obra, string data, Imagem imagem, out Foto? foto)
        {
            lock (_trava)
            {
                foto = null;
                var f = Abrir(obra, data);
                if (f.Assinatura != null) return Resultado.Assinado;
                if (f.Fotos.Count >= Limites.FotosPorDia || _imagens.Count >= 100) return Resultado.Limite;

                foto = new Foto(Guid.NewGuid().ToString("N"), new());
                _imagens[foto.Id] = imagem;
                f.Fotos.Add(foto);
                f.Revisao++;
                return Resultado.Ok;
            }
        }

        public Imagem? LerImagem(int obra, string data, string foto)
        {
            lock (_trava)
            {
                return Abrir(obra, data).Fotos.Any(x => x.Id == foto) ? _imagens[foto] : null;
            }
        }

        public Resultado Marcar(int obra, string data, string foto, List<Marcador> marcadores)
        {
            lock (_trava)
            {
                var f = Abrir(obra, data);
                if (f.Assinatura != null) return Resultado.Assinado;
                int posicao = f.Fotos.FindIndex(x => x.Id == foto);
                if (posicao < 0) return Resultado.NaoEncontrado;

                f.Fotos[posicao] = f.Fotos[posicao] with { Marcadores = marcadores };
                f.Revisao++;
                return Resultado.Ok;
            }
        }

        public Resultado ExcluirFoto(int obra, string data, string foto)
        {
            lock (_trava)
            {
                var f = Abrir(obra, data);
                if (f.Assinatura != null) return Resultado.Assinado;
                if (f.Fotos.RemoveAll(x => x.Id == foto) == 0) return Resultado.NaoEncontrado;

                _imagens.Remove(foto);
                f.Revisao++;
                return Resultado.Ok;
            }
        }

        /// <summary>O dia de hoje das obras fictícias começa com fotos de exemplo.</summary>
        private Folha Abrir(int obra, string data)
        {
            if (_dias.TryGetValue((obra, data), out var folha))
                return folha;

            folha = _dias[(obra, data)] = new Folha();
            if (obra <= ObrasDeExemplo.UltimaFicticia && data == Relogio.Texto(Relogio.Hoje))
            {
                foreach (var (foto, imagem) in FotosDeExemplo.Criar())
                {
                    folha.Fotos.Add(foto);
                    _imagens[foto.Id] = imagem;
                }
            }

            return folha;
        }
    }
}
