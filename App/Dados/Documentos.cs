using App.Models;

namespace App.Dados
{
    // O formato gravado no banco. As coleções são só do diário.

    public class ObraDoc
    {
        public int Id { get; set; }
        /// <summary>Sobe a cada mudança, para uma edição não apagar outra.</summary>
        public int Versao { get; set; }
        public string Nome { get; set; } = "";
        public string Tipo { get; set; } = "";
        public string Endereco { get; set; } = "";
        public string ClienteId { get; set; } = "";
        public string Cliente { get; set; } = "";
        public string Responsavel { get; set; } = "";
        public string Inicio { get; set; } = "";
        public string Entrega { get; set; } = "";
        public int Andares { get; set; }
        public int Subsolos { get; set; }
        public double PeDireito { get; set; }
        public double Largura { get; set; }
        public string Cobertura { get; set; } = "laje";
        public int[][] Pavimentos { get; set; } = Array.Empty<int[]>();
        /// <summary>Percentual feito em cada data ("yyyy-MM-dd") em que o avanço mudou.</summary>
        public Dictionary<string, double> Avancos { get; set; } = new();
    }

    public class ContadorDoc
    {
        public string Id { get; set; } = "";
        public int Valor { get; set; }
    }

    /// <summary>Um por obra e por dia: o Id é "obra:data", que o banco não deixa repetir.</summary>
    public class DiaDoc
    {
        public string Id { get; set; } = "";
        public int Obra { get; set; }
        public string Data { get; set; } = "";
        public int Versao { get; set; }
        public int Revisao { get; set; }
        public string? Manha { get; set; }
        public string? Tarde { get; set; }
        public List<EquipeDoc> Equipe { get; set; } = new();
        public List<ServicoDoc> Servicos { get; set; } = new();
        public string? Ocorrencias { get; set; }
        public bool Parado { get; set; }
        public List<FotoDoDiaDoc> Fotos { get; set; } = new();
        public AssinaturaDoc? Assinatura { get; set; }

        public RegistroDia Registro() => new(
            Manha, Tarde,
            (Equipe ?? new()).ToDictionary(e => e.Funcao, e => e.Total),
            (Servicos ?? new()).Select(s => new Servico(s.Andar, s.Etapa)).ToList(),
            Ocorrencias ?? "", Parado)
        { Versao = Versao };
    }

    public class EquipeDoc
    {
        public string Funcao { get; set; } = "";
        public int Total { get; set; }
    }

    public class ServicoDoc
    {
        public int Andar { get; set; }
        public int Etapa { get; set; }
    }

    public class FotoDoDiaDoc
    {
        public string Id { get; set; } = "";
        public List<MarcadorDoc> Marcadores { get; set; } = new();
    }

    public class MarcadorDoc
    {
        public double X { get; set; }
        public double Y { get; set; }
        public string? Texto { get; set; }
    }

    public class AssinaturaDoc
    {
        public string Nome { get; set; } = "";
        public string Imagem { get; set; } = "";
        /// <summary>Em UTC; a tela recebe no horário de Brasília.</summary>
        public DateTime Em { get; set; }
        public CarimboDoc Obra { get; set; } = new();
    }

    public class CarimboDoc
    {
        public string Nome { get; set; } = "";
        public string Tipo { get; set; } = "";
        public string Endereco { get; set; } = "";
        public string Cliente { get; set; } = "";
        public string Responsavel { get; set; } = "";
        public string Inicio { get; set; } = "";
        public string Entrega { get; set; } = "";
    }

    /// <summary>O arquivo da foto, em coleção própria.</summary>
    public class FotoDoc
    {
        public string Id { get; set; } = "";
        public int Obra { get; set; }
        public string Data { get; set; } = "";
        public string Tipo { get; set; } = "";
        public byte[] Conteudo { get; set; } = Array.Empty<byte>();
    }
}
