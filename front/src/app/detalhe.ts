import { Component, ElementRef, computed, inject, input, linkedSignal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Calendario } from './calendario';
import { Cronograma } from './cronograma';
import {
  ETAPAS,
  Obra,
  andarEmObra,
  emMetros,
  estruturaCompleta,
  feitoDoAndar,
  nomeDoAndar,
  percentualDaObra,
} from './obra';
import { Obras } from './obras';

// Largura do viewBox e posição do eixo do prédio.
const LARGURA = 600;
const CENTRO = 290;

/** Corte grande de uma obra, com as etapas do pavimento escolhido. */
@Component({
  imports: [Calendario, Cronograma, RouterLink],
  templateUrl: './detalhe.html',
  styleUrl: './detalhe.css',
})
export class Detalhe {
  /** Vem da rota. */
  readonly id = input.required<string>();

  private readonly elemento = inject<ElementRef<HTMLElement>>(ElementRef);
  protected readonly obras = inject(Obras);
  protected readonly etapas = ETAPAS;
  protected readonly nome = nomeDoAndar;
  protected readonly percentual = percentualDaObra;
  protected readonly centro = CENTRO;

  protected readonly obra = computed(() =>
    this.obras.lista.hasValue()
      ? this.obras.lista.value().find((o) => o.id === Number(this.id()))
      : undefined,
  );

  // Começa no andar em obra e depois fica onde a pessoa escolher.
  protected readonly andar = linkedSignal<Obra | undefined, number>({
    source: this.obra,
    computation: (obra, anterior) => {
      if (obra && anterior?.source?.id === obra.id) return anterior.value;
      return obra ? Math.max(0, andarEmObra(obra)) : 0;
    },
  });

  protected readonly desenho = computed(() => {
    const o = this.obra();
    if (!o) return undefined;

    // A altura é esquemática, para todo andar ter tamanho de toque.
    const h = o.andares <= 2 ? 140 : 46;
    const w = Math.min(440, Math.max(240, o.largura * 16));
    const x = CENTRO - w / 2;
    const telhado = o.cobertura === 'telhado' ? w * 0.22 : o.cobertura === 'galpao' ? w * 0.08 : 24;
    const topo = telhado + 16;
    const solo = topo + o.andares * h;
    const hSub = 40;
    const fundo = solo + o.subsolos * hSub;
    const vaos = Math.max(2, Math.round(o.largura / 6));
    const vao = w / vaos;
    const colunas = Array.from({ length: vaos + 1 }, (_, i) => x + i * vao);

    // Lista de cima para baixo, na ordem em que a tecla Tab e o olho percorrem.
    const andares = o.pavimentos
      .map((etapas, i) => {
        const [estrutura, alvenaria, instalacoes, acabamento] = etapas.map((v) => v / 100);
        return {
          i,
          y: solo - (i + 1) * h,
          estrutura,
          alvenaria,
          instalacoes,
          acabamento,
          rotulo: `${nomeDoAndar(i)}, ${Math.round(feitoDoAndar(etapas) * 100)}% feito`,
        };
      })
      .reverse();

    return {
      w,
      h,
      x,
      topo,
      solo,
      hSub,
      fundo,
      vao,
      colunas,
      andares,
      subsolos: Array.from({ length: o.subsolos }, (_, i) => solo + i * hSub),
      sapatas: colunas,
      coberto: estruturaCompleta(o),
      laje: o.cobertura === 'laje',
      telhado: `${x},${topo} ${CENTRO},${topo - telhado} ${x + w},${topo}`,
      altura: fundo + 90,
      viewBox: `0 0 ${LARGURA} ${fundo + 90}`,
      cotaX: x + w + 30,
      cotaY: fundo + 60,
      textoAltura: emMetros(o.andares * o.peDireito),
      textoLargura: emMetros(o.largura),
    };
  });

  protected escolher(andar: number): void {
    const total = this.obra()?.andares ?? 1;
    this.andar.set(Math.max(0, Math.min(total - 1, andar)));
  }

  protected tecla(evento: KeyboardEvent, andar: number): void {
    const total = this.obra()?.andares ?? 1;
    const destinos: Record<string, number> = {
      ArrowUp: andar + 1,
      ArrowDown: andar - 1,
      Home: 0,
      End: total - 1,
      Enter: andar,
      ' ': andar,
    };
    if (!(evento.key in destinos)) return;

    evento.preventDefault();
    this.escolher(destinos[evento.key]);
    this.elemento.nativeElement
      .querySelector<SVGGElement>(`[data-andar="${this.andar()}"]`)
      ?.focus();
  }

  protected mudar(etapa: number, evento: Event): void {
    const valor = (evento.target as HTMLInputElement).valueAsNumber;
    this.obras.mudar(Number(this.id()), this.andar(), etapa, valor);
  }

  protected gravar(): void {
    this.obras.gravar(Number(this.id()), this.andar());
  }
}
