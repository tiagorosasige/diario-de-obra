using System.Text;

namespace App.Models
{
    /// <summary>Fotos fictícias, desenhadas em SVG.</summary>
    public static class FotosDeExemplo
    {
        public static List<(Foto, Imagem)> Criar() => new()
        {
            Desenho(Alvenaria(),
                new Marcador(0.62, 0.42, "Vão de janela com verga"),
                new Marcador(0.22, 0.66, "Parede no prumo, falta a última fiada")),
            Desenho(Armacao(),
                new Marcador(0.35, 0.55, "Armação da laje conferida"),
                new Marcador(0.82, 0.20, "Forma a escorar antes da concretagem")),
        };

        private static (Foto, Imagem) Desenho(string corpo, params Marcador[] marcadores) => (
            new Foto(Guid.NewGuid().ToString("N"), marcadores.ToList()),
            new Imagem(
                Encoding.UTF8.GetBytes(
                    "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 800 600' width='800' height='600'>"
                    + corpo + "</svg>"),
                "image/svg+xml"));

        private static string Alvenaria()
        {
            var svg = new StringBuilder("<path fill='#dce8f5' d='M0 0h800v600H0z'/>"
                + "<path fill='#b9b4aa' d='M0 520h800v80H0z'/>");

            // Tijolos em fiadas desencontradas.
            for (int fiada = 0; fiada < 9; fiada++)
                for (int x = fiada % 2 == 0 ? 40 : 0; x < 720; x += 80)
                    svg.Append($"<rect x='{x + 40}' y='{480 - fiada * 40}' width='76' height='36' fill='#c8694a'/>");

            svg.Append("<path fill='#dce8f5' stroke='#0f2a52' stroke-width='6' d='M420 220h180v160H420z'/>"
                + "<path fill='#8b8f99' d='M400 196h220v24H400z'/>"
                + "<path fill='#8b8f99' d='M20 140h36v380H20zM744 140h36v380h-36z'/>");
            return svg.ToString();
        }

        private static string Armacao()
        {
            var svg = new StringBuilder("<path fill='#a9a59b' d='M0 0h800v600H0z'/>"
                + "<path fill='#c9a26b' d='M0 0h800v70H0zM730 0h70v600h-70z'/>");

            for (int x = 40; x < 720; x += 70)
                svg.Append($"<path stroke='#5b3a2e' stroke-width='9' d='M{x} 90V580'/>");
            for (int y = 110; y < 580; y += 70)
                svg.Append($"<path stroke='#6d4636' stroke-width='9' d='M20 {y}H710'/>");

            svg.Append("<circle cx='560' cy='420' r='46' fill='#ffc400' stroke='#0f2a52' stroke-width='5'/>"
                + "<path stroke='#0f2a52' stroke-width='5' d='M514 420h92'/>");
            return svg.ToString();
        }
    }
}
