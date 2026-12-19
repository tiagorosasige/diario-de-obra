namespace App.Models
{
    /// <summary>Os dados da obra na hora da assinatura, para a folha não mudar se ela for editada.</summary>
    public record Carimbo(
        string Nome, string Tipo, string Endereco, string Cliente, string Responsavel,
        string Inicio, string Entrega)
    {
        public static Carimbo De(Obra o) =>
            new(o.Nome, o.Tipo, o.Endereco, o.Cliente, o.Responsavel, o.Inicio, o.Entrega);
    }

    /// <param name="Imagem">PNG do traço, como "data:image/png;base64,...".</param>
    /// <param name="Em">Data e hora de Brasília.</param>
    public record Assinatura(string Nome, string Imagem, string Em, Carimbo Obra);

    public static class Assinaturas
    {
        private const string Prefixo = "data:image/png;base64,";

        /// <summary>Confere pelo conteúdo se é um PNG pequeno, de até 1200 x 600.</summary>
        public static bool ImagemValida(string imagem)
        {
            if (imagem.Length > 270_000 || !imagem.StartsWith(Prefixo, StringComparison.Ordinal))
                return false;

            var bytes = new byte[imagem.Length];
            if (!Convert.TryFromBase64String(imagem[Prefixo.Length..], bytes, out int total) || total < 33)
                return false;

            byte[] cabecalho = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            if (!bytes.Take(8).SequenceEqual(cabecalho))
                return false;

            int Numero(int i) => (bytes[i] << 24) | (bytes[i + 1] << 16) | (bytes[i + 2] << 8) | bytes[i + 3];
            int largura = Numero(16), altura = Numero(20);
            return largura > 0 && largura <= 1200 && altura > 0 && altura <= 600;
        }
    }
}
