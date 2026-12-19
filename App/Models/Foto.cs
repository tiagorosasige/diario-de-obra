namespace App.Models
{
    /// <param name="X">Posição na largura da foto, de 0 a 1.</param>
    /// <param name="Y">Posição na altura da foto, de 0 a 1.</param>
    public record Marcador(double X, double Y, string? Texto);

    public record Foto(string Id, List<Marcador> Marcadores);

    public record Imagem(byte[] Conteudo, string Tipo);
}
