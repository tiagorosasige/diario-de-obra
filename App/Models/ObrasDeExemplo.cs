namespace App.Models
{
    /// <param name="Andares">Pavimentos acima do solo, contando o térreo.</param>
    /// <param name="PeDireito">Altura de um pavimento, em metros.</param>
    /// <param name="Largura">Largura do corte, em metros.</param>
    /// <param name="Cobertura">"laje", "telhado" ou "galpao".</param>
    /// <param name="Pavimentos">
    /// Do térreo para cima. Cada um tem o percentual de estrutura, alvenaria,
    /// instalações e acabamento, nesta ordem.
    /// </param>
    public record Obra(
        int Id, string Nome, string Tipo, string Endereco, string Cliente, string Responsavel,
        string Inicio, string Entrega,
        int Andares, int Subsolos,
        double PeDireito, double Largura, string Cobertura,
        int[][] Pavimentos)
    {
        /// <summary>A pessoa no cadastro do ERP.</summary>
        public string ClienteId { get; init; } = "";

        /// <summary>Percentual feito ao fim de cada semana já passada; nulo se não se sabe.</summary>
        public double?[] FeitoPorSemana { get; init; } = Array.Empty<double?>();
    }

    public static class Pavimentos
    {
        /// <summary>Mantém o avanço dos pavimentos que continuam; os novos começam em zero.</summary>
        public static int[][] Ajustar(int[][] atuais, int andares) => Enumerable.Range(0, andares)
            .Select(i => i < atuais.Length ? atuais[i] : new int[4])
            .ToArray();
    }

    public static class Avanco
    {
        /// <summary>De 0 a 100: a média das etapas de cada pavimento, sobre o total de andares.</summary>
        public static double Percentual(int[][] pavimentos, int andares) =>
            andares <= 0 ? 0 : pavimentos.Sum(p => p.Average()) / andares;
    }

    /// <summary>As quatro obras fictícias do modo de exemplo.</summary>
    public static class ObrasDeExemplo
    {
        /// <summary>Só elas ganham registros e fotos de exemplo.</summary>
        public const int UltimaFicticia = 4;

        public static List<Obra> Criar() => new()
        {
            Completar(new(1, "Residencial Ipê", "Edifício residencial", "Jardim das Flores",
                "Construtora Horizonte", "Eng. Marina Duarte", "2025-08-04", "2027-06-30",
                18, 1, 3.0, 22, "laje", Etapas(18, 11.5))),
            Completar(new(2, "Torre Meridiano", "Torre comercial", "Centro",
                "Grupo Meridiano", "Eng. Rafael Nogueira", "2026-05-11", "2029-03-30",
                32, 3, 3.2, 26, "laje", Etapas(32, 4.4))),
            Completar(new(3, "Galpão Rota Sul", "Galpão logístico", "Distrito Industrial",
                "Rota Sul Logística", "Eng. Paulo Teixeira", "2026-07-20", "2027-02-26",
                1, 0, 11.0, 60, "galpao", Etapas(1, 0.7))),
            Completar(new(4, "Casa Alameda", "Sobrado residencial", "Vila Serena",
                "Família Moreira", "Eng. Lúcia Prado", "2026-03-02", "2027-01-29",
                2, 0, 3.0, 11, "telhado", Etapas(2, 1.6))),
        };

        /// <summary>
        /// Monta um avanço plausível: a estrutura vai na frente e o acabamento
        /// vem atrás, com a média perto de <paramref name="feitos"/> pavimentos.
        /// </summary>
        private static int[][] Etapas(int andares, double feitos)
        {
            double folga = Math.Min(3, Math.Min(feitos, andares - feitos));

            return Enumerable.Range(0, andares)
                .Select(andar => Enumerable.Range(0, 4)
                    .Select(etapa =>
                    {
                        double frente = feitos + folga * (1 - 2 * etapa / 3.0);
                        return (int)Math.Round(Math.Clamp(frente - andar, 0, 1) * 20) * 5;
                    })
                    .ToArray())
                .ToArray();
        }

        /// <summary>O cliente fictício e um histórico inventado, que sobe até o avanço atual.</summary>
        private static Obra Completar(Obra obra)
        {
            double atual = Avanco.Percentual(obra.Pavimentos, obra.Andares);
            int semanas = Math.Max(0, (Relogio.Hoje - DateTime.Parse(obra.Inicio)).Days / 7);

            var historico = Enumerable.Range(1, semanas)
                .Select(s =>
                {
                    double t = s / (semanas + 1.0);
                    // Começa devagar, como uma obra.
                    return (double?)Math.Round(atual * (t + t * t * (3 - 2 * t)) / 2, 1);
                })
                .ToArray();

            return obra with { ClienteId = "c" + obra.Id, FeitoPorSemana = historico };
        }
    }
}
