namespace App.Models
{
    public static class Jpeg
    {
        /// <summary>
        /// Lê largura e altura pelo conteúdo do arquivo. Devolve falso se não for um JPEG.
        /// </summary>
        public static bool LerTamanho(byte[] b, out int largura, out int altura)
        {
            largura = altura = 0;

            // Começa com FF D8 e termina com FF D9.
            if (b.Length < 4 || b[0] != 0xFF || b[1] != 0xD8 || b[^2] != 0xFF || b[^1] != 0xD9)
                return false;

            int i = 2;
            while (i + 9 < b.Length)
            {
                if (b[i] != 0xFF)
                    return false;

                byte marca = b[i + 1];
                if (marca == 0xFF) { i++; continue; }
                if (marca == 0x01 || (marca >= 0xD0 && marca <= 0xD7)) { i += 2; continue; }
                if (marca == 0xDA || marca == 0xD9)
                    return false;

                int tamanho = (b[i + 2] << 8) | b[i + 3];
                bool quadro = marca >= 0xC0 && marca <= 0xCF
                    && marca != 0xC4 && marca != 0xC8 && marca != 0xCC;

                if (quadro)
                {
                    altura = (b[i + 5] << 8) | b[i + 6];
                    largura = (b[i + 7] << 8) | b[i + 8];
                    return largura > 0 && altura > 0;
                }

                i += 2 + tamanho;
            }

            return false;
        }
    }
}
