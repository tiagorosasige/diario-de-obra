namespace App.Models
{
    /// <param name="Andar">0 é o térreo.</param>
    /// <param name="Etapa">0 estrutura, 1 alvenaria, 2 instalações, 3 acabamento.</param>
    public record Servico(int Andar, int Etapa);

    public record ResumoDia(string Data, string? Manha, string? Tarde, bool Parado);

    /// <summary>O diário de uma obra em uma data.</summary>
    /// <param name="Manha">"sol", "nuvem", "chuva" ou nulo, se não informado.</param>
    /// <param name="Equipe">Quantidade de pessoas por função.</param>
    /// <param name="Parado">Dia parado por chuva de manhã e de tarde.</param>
    public record RegistroDia(
        string? Manha,
        string? Tarde,
        Dictionary<string, int> Equipe,
        List<Servico> Servicos,
        string? Ocorrencias,
        bool Parado)
    {
        /// <summary>
        /// Sobe a cada gravação do registro. Quem grava manda a que leu, para um
        /// aparelho não apagar sem ver o que o outro escreveu.
        /// </summary>
        public int Versao { get; init; }

        public static RegistroDia Vazio => new(null, null, new(), new(), "", false);

        public bool Preenchido() => Manha != null || Tarde != null || Equipe.Values.Any(v => v > 0)
            || Servicos.Count > 0 || !string.IsNullOrWhiteSpace(Ocorrencias);
    }

    /// <summary>Tudo de um dia, lido de uma vez.</summary>
    /// <param name="Revisao">Sobe a cada mudança no dia, inclusive nas fotos.</param>
    public record Dia(RegistroDia Registro, List<Foto> Fotos, Assinatura? Assinatura, int Revisao);
}
