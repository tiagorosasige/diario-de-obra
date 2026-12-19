export interface Obra {
  id: number;
  nome: string;
  tipo: string;
  endereco: string;
  cliente: string;
  responsavel: string;
  inicio: string;
  entrega: string;
  andares: number;
  subsolos: number;
  peDireito: number;
  largura: number;
  cobertura: 'laje' | 'telhado' | 'galpao';
  /** Do térreo para cima, o percentual de cada uma das ETAPAS. */
  pavimentos: number[][];
  clienteId: string;
  /** Percentual feito ao fim de cada semana já passada; nulo se não se sabe. */
  feitoPorSemana: (number | null)[];
}

export const ETAPAS = ['Estrutura', 'Alvenaria', 'Instalações', 'Acabamento'];

/** Quanto do pavimento está feito, de 0 a 1. */
export function feitoDoAndar(etapas: number[]): number {
  return etapas.reduce((soma, e) => soma + e, 0) / (etapas.length * 100);
}

/** O avanço sem arredondar, de 0 a 100. */
export function avancoDaObra(obra: Pick<Obra, 'pavimentos' | 'andares'>): number {
  const soma = obra.pavimentos.reduce((total, p) => total + feitoDoAndar(p), 0);
  return (soma / obra.andares) * 100;
}

export function percentualDaObra(obra: Pick<Obra, 'pavimentos' | 'andares'>): number {
  return percentualInteiro(avancoDaObra(obra));
}

/** Sem casas decimais, e só mostra 100 quando não falta nada. */
export function percentualInteiro(avanco: number): number {
  return avanco < 100 ? Math.min(99, Math.round(avanco)) : 100;
}

export function concluida(obra: Pick<Obra, 'pavimentos' | 'andares'>): boolean {
  return avancoDaObra(obra) >= 100;
}

/** Obra concluída não tem atraso, mesmo depois da data de entrega. */
export function situacaoDaObra(avanco: number, diferenca: number): string {
  return avanco >= 100 ? 'Concluída' : textoDaDiferenca(diferenca);
}

/**
 * Dias entre hoje e o dia em que o previsto (ritmo constante) chega ao que já está
 * feito. Negativo é atraso. As datas são "yyyy-MM-dd".
 */
export function diferencaEmDias(
  inicio: string,
  entrega: string,
  hoje: string,
  avanco: number,
): number {
  const dias = (data: string) => Date.parse(data) / 86_400_000;
  const total = dias(entrega) - dias(inicio);
  const decorridos = Math.max(0, dias(hoje) - dias(inicio));
  return Math.round((avanco / 100) * total - decorridos);
}

export function textoDaDiferenca(diferenca: number): string {
  if (diferenca === 0) return 'No prazo';
  const dias = Math.abs(diferenca) === 1 ? '1 dia' : `${Math.abs(diferenca)} dias`;
  return diferenca < 0 ? `${dias} de atraso` : `${dias} adiantada`;
}

/** O pavimento mais alto já começado e não terminado, ou -1. */
export function andarEmObra(obra: Obra): number {
  return obra.pavimentos.reduce((achado, p, i) => {
    const feito = feitoDoAndar(p);
    return feito > 0 && feito < 1 ? i : achado;
  }, -1);
}

export function estruturaCompleta(obra: Obra): boolean {
  return obra.pavimentos.every((p) => p[0] === 100);
}

export function nomeDoAndar(andar: number): string {
  return andar === 0 ? 'Térreo' : `${andar}º pavimento`;
}

const metros = new Intl.NumberFormat('pt-BR', {
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
});

export function emMetros(valor: number): string {
  return `${metros.format(valor)} m`;
}
