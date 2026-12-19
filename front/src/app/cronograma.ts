import { Component, computed, input, linkedSignal } from '@angular/core';
import { hojeEmBrasilia } from './brasilia';
import { Obra, avancoDaObra, diferencaEmDias, percentualInteiro, situacaoDaObra } from './obra';

// Área do gráfico, em unidades do viewBox (600 x 300).
const ESQUERDA = 48;
const DIREITA = 584;
const TOPO = 20;
const BASE = 260;
const DIA = 86_400_000;

// As datas viram dias em UTC, para o fuso e o horário de verão não atrapalharem.
function emDias(data: string): number {
  return Date.parse(data) / DIA;
}

const formatoData = new Intl.DateTimeFormat('pt-BR', { timeZone: 'UTC' });
const formatoMes = new Intl.DateTimeFormat('pt-BR', {
  timeZone: 'UTC',
  month: '2-digit',
  year: '2-digit',
});
const formatoNumero = new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 0 });

const porcento = (v: number) => `${formatoNumero.format(percentualInteiro(v))}%`;

/** Previsto e feito, semana a semana. O previsto é um ritmo constante. */
@Component({
  selector: 'app-cronograma',
  templateUrl: './cronograma.html',
  styleUrl: './cronograma.css',
})
export class Cronograma {
  readonly obra = input.required<Obra>();

  protected readonly dados = computed(() => {
    const o = this.obra();
    const inicio = emDias(o.inicio);
    const total = emDias(o.entrega) - inicio;
    const hoje = emDias(hojeEmBrasilia()) - inicio;
    const decorridos = Math.max(0, hoje);

    const atual = avancoDaObra(o);
    const fimDoEixo = Math.max(total, decorridos);

    const x = (dias: number) => ESQUERDA + (dias / fimDoEixo) * (DIREITA - ESQUERDA);
    const y = (valor: number) => BASE - (valor / 100) * (BASE - TOPO);
    const previstoEm = (dias: number) => Math.max(0, Math.min(1, dias / total)) * 100;

    // Um ponto por semana; a semana em curso usa o avanço de agora.
    const semanas = Array.from({ length: Math.ceil(fimDoEixo / 7) }, (_, i) => {
      const numero = i + 1;
      const dias = Math.min(numero * 7, fimDoEixo);
      const emCurso = dias >= decorridos && (i * 7 < decorridos || i === 0);
      const feito = emCurso ? atual : dias < decorridos ? (o.feitoPorSemana[i] ?? null) : null;
      const diaDoPonto = emCurso ? decorridos : dias;
      return {
        numero,
        data: formatoData.format((inicio + diaDoPonto) * DIA),
        previsto: previstoEm(diaDoPonto),
        feito,
        x: x(diaDoPonto),
      };
    });

    const diferenca = diferencaEmDias(o.inicio, o.entrega, hojeEmBrasilia(), atual);

    const feitos = semanas.filter((s) => s.feito !== null);
    const linha = (pontos: [number, number][]) =>
      pontos.map(([px, py], i) => `${i ? 'L' : 'M'}${px.toFixed(1)} ${py.toFixed(1)}`).join('');

    return {
      semanas,
      atualizada: Math.max(0, semanas.indexOf(feitos[feitos.length - 1])),
      situacao: situacaoDaObra(atual, diferenca),
      concluida: atual >= 100,
      atrasada: atual < 100 && diferenca < 0,
      resumo:
        atual >= 100
          ? 'Todas as etapas estão feitas.'
          : `Hoje: ${porcento(atual)} feito, ${porcento(previstoEm(decorridos))} previsto.`,
      previsto: linha([
        [x(0), y(0)],
        [x(total), y(100)],
        [x(fimDoEixo), y(100)],
      ]),
      feito: linha([[x(0), y(0)], ...feitos.map((s): [number, number] => [s.x, y(s.feito!)])]),
      hojeX: x(decorridos),
      // Vai do avanço de hoje até onde o previsto teve ou terá o mesmo valor.
      diferenca: linha([
        [x(decorridos), y(atual)],
        [x((atual / 100) * total), y(atual)],
      ]),
      grade: [0, 25, 50, 75, 100].map((v) => ({ y: y(v), texto: porcento(v) })),
      meses: [0, 0.5, 1].map((parte) => ({
        x: x(fimDoEixo * parte),
        texto: formatoMes.format((inicio + fimDoEixo * parte) * DIA),
        ancora: parte === 0 ? 'start' : parte === 1 ? 'end' : 'middle',
      })),
      y,
    };
  });

  /** Semana lida abaixo do gráfico; começa na atual. */
  protected readonly semana = linkedSignal(() => this.dados().atualizada);
  protected readonly lida = computed(() => this.dados().semanas[this.semana()]);
  protected readonly porcento = porcento;
  protected readonly topo = TOPO;
  protected readonly base = BASE;
  protected readonly esquerda = ESQUERDA;
  protected readonly direita = DIREITA;

  /** Passar o mouse ou tocar escolhe a semana mais próxima. */
  protected apontar(evento: PointerEvent): void {
    const quadro = (evento.currentTarget as Element).getBoundingClientRect();
    const px = ((evento.clientX - quadro.left) / quadro.width) * 600;
    const semanas = this.dados().semanas;
    let perto = 0;
    semanas.forEach((s, i) => {
      if (Math.abs(s.x - px) < Math.abs(semanas[perto].x - px)) perto = i;
    });
    this.semana.set(perto);
  }

  protected escolher(evento: Event): void {
    this.semana.set((evento.target as HTMLInputElement).valueAsNumber);
  }
}
