namespace App.Models
{
    /// <summary>Registros fictícios dos últimos meses, de segunda a sábado.</summary>
    public static class RegistrosDeExemplo
    {
        public static IEnumerable<(int Obra, string Data, RegistroDia Registro)> Criar(IEnumerable<Obra> obras)
        {
            foreach (var obra in obras)
            {
                var inicio = DateTime.Parse(obra.Inicio);
                var desde = Relogio.Hoje.AddDays(-120);

                for (var dia = inicio > desde ? inicio : desde; dia < Relogio.Hoje; dia = dia.AddDays(1))
                {
                    // Conta fixa, para o exemplo ser o mesmo a cada vez.
                    int n = (dia.DayOfYear * 7 + obra.Id * 13) % 29;

                    // Domingo não tem obra, e alguns dias ficam sem registro.
                    if (dia.DayOfWeek == DayOfWeek.Sunday || n == 5)
                        continue;

                    string manha = n % 9 == 0 ? "chuva" : n % 4 == 0 ? "nuvem" : "sol";
                    string tarde = n % 9 == 0 ? "chuva" : n % 5 == 0 ? "nuvem" : "sol";
                    bool parado = manha == "chuva" && tarde == "chuva";

                    var equipe = parado
                        ? new Dictionary<string, int>()
                        : new Dictionary<string, int> { ["Pedreiro"] = 2 + n % 4, ["Servente"] = 1 + n % 3 };

                    yield return (obra.Id, Relogio.Texto(dia),
                        new RegistroDia(manha, tarde, equipe, new(), "", parado));
                }
            }
        }
    }
}
