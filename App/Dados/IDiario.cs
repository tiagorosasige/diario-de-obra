using App.Models;

namespace App.Dados
{
    /// <summary>Um cliente do cadastro do ERP. O diário só lê.</summary>
    public record ClienteErp(string Id, string Nome, string Cidade);

    public enum Resultado
    {
        Ok,
        NaoEncontrado,
        /// <summary>O dia já foi assinado.</summary>
        Assinado,
        /// <summary>Outro aparelho mudou o dado antes.</summary>
        Conflito,
        Limite,
        /// <summary>Tiraria um andar que tem serviço, ou usa um andar que não existe mais.</summary>
        Andar,
        Vazio,
    }

    public record DiaRegistrado(int Obra, string Data);

    public static class Limites
    {
        public const int FotosPorDia = 12;

        /// <summary>Teto da lista de obras: passou disso, a tela mostra as mais novas.</summary>
        public const int ObrasNaLista = 200;
    }

    /// <summary>Onde o diário é guardado: na memória (exemplo) ou no banco do ERP.</summary>
    public interface IDiario
    {
        IReadOnlyList<ClienteErp> Clientes(string busca);
        ClienteErp? Cliente(string id);

        IReadOnlyList<Obra> Obras();
        Obra? Obra(int id);
        /// <summary>Quantos pavimentos a obra precisa manter, por já terem serviço.</summary>
        int AndarMinimo(int obra);
        /// <summary>O número da obra é dado aqui.</summary>
        Obra Criar(Obra nova);
        /// <summary>Muda o cadastro. Os pavimentos que continuam mantêm o avanço.</summary>
        Resultado Editar(Obra dados);
        Resultado GravarEtapas(int obra, int andar, int[] etapas);

        Dia Ler(int obra, string data);
        IReadOnlyList<ResumoDia> Mes(int obra, string mes);
        /// <summary>
        /// O dia preenchido mais recente até hoje, de uma obra ou de todas (obra nula).
        /// Com empate na data, vale a obra de número menor.
        /// </summary>
        DiaRegistrado? UltimoDia(int? obra);
        Resultado Gravar(int obra, string data, RegistroDia registro, out int versao);
        /// <summary>Só assina se o dia ainda estiver na revisão que a pessoa viu.</summary>
        Resultado Assinar(int obra, string data, int revisao, Assinatura assinatura);

        Resultado IncluirFoto(int obra, string data, Imagem imagem, out Foto? foto);
        Imagem? LerImagem(int obra, string data, string foto);
        Resultado Marcar(int obra, string data, string foto, List<Marcador> marcadores);
        Resultado ExcluirFoto(int obra, string data, string foto);
    }
}
